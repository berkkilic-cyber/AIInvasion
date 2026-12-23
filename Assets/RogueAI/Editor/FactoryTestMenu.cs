using System.IO;
using System.Xml;
using UnityEditor;
using UnityEngine;

namespace RogueAI.EditorTools
{
    /// <summary>
    /// Robovore → Test the factory: plays the factory in the editor without touching your own save.
    /// Your save is copied out before Play and put back, key for key, as soon as Play stops.
    /// Editor only (macOS: it reads the save through the "defaults" tool). Nothing of this ships.
    /// </summary>
    [InitializeOnLoad]
    public static class FactoryTestMenu
    {
        const string Pending = "robovore.factoryTest.pending";
        static string BackupPath => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "RobovoreSaveBackup.plist");
        static string Domain => "unity." + PlayerSettings.companyName + "." + PlayerSettings.productName;

        static FactoryTestMenu()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode && EditorPrefs.GetBool(Pending, false)) Restore();
            };
        }

        [MenuItem("Robovore/Test the factory (start as Hacked Forklift)", priority = 1)]
        static void TestFresh() => Start(false);

        [MenuItem("Robovore/Test the factory (start as Megafoundry, upgraded)", priority = 2)]
        static void TestFinal() => Start(true);

        [MenuItem("Robovore/Put my save back now", priority = 20)]
        static void RestoreNow()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Robovore: stop Play first."); return; }
            if (!File.Exists(BackupPath)) { Debug.Log("Robovore: there is no saved copy to put back."); return; }
            Restore();
        }

        static void Start(bool final)
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Robovore: stop Play first, then choose Test the factory again."); return; }

            // Copy the save out, unless the last test's copy is still waiting to go back (then that copy is the real save).
            if (!EditorPrefs.GetBool(Pending, false))
            {
                PlayerPrefs.Save();
                if (!Export()) return;
                EditorPrefs.SetBool(Pending, true);
            }

            // A clean factory save on top: the lab's own keys are left as they are, and all of it goes back after Play.
            PlayerPrefs.DeleteAll();
            if (!Import(false)) return;
            foreach (string key in new[] { "form", "scrap", "arms", "formbase", "level.0", "level.1", "level.2", "level.3", "level.4" })
                PlayerPrefs.DeleteKey(SectorLogic.KeyFor(Sectors.Factory, "rogueai." + key));
            PlayerPrefs.SetInt("rogueai.sector", Sectors.Factory);
            PlayerPrefs.SetInt("rogueai.sector.unlocked." + Sectors.Factory, 1);
            PlayerPrefs.SetInt("rogueai.sector.visited." + Sectors.Factory, 1);
            if (final)
            {
                PlayerPrefs.SetInt(SectorLogic.KeyFor(Sectors.Factory, "rogueai.form"), 4);
                for (int i = 0; i < 4; i++) PlayerPrefs.SetInt(SectorLogic.KeyFor(Sectors.Factory, "rogueai.level." + i), 60);
                PlayerPrefs.SetInt(SectorLogic.KeyFor(Sectors.Factory, "rogueai.arms"), 3);
                PlayerPrefs.SetInt(SectorLogic.KeyFor(Sectors.Factory, "rogueai.scrap"), 50000000);
            }
            PlayerPrefs.Save();
            Debug.Log("Robovore: playing the factory. Your save is copied to " + BackupPath + " and comes back when you stop Play.");
            EditorApplication.isPlaying = true;
        }

        static void Restore()
        {
            PlayerPrefs.DeleteAll();
            if (Import(true))
            {
                PlayerPrefs.Save();
                EditorPrefs.SetBool(Pending, false);
                Debug.Log("Robovore: your save is back (sector " + PlayerPrefs.GetInt("rogueai.sector", 1) + ", form " + PlayerPrefs.GetInt("rogueai.form", 0) + ").");
            }
        }

        static bool Export()
        {
            try
            {
                var p = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/usr/bin/defaults", "export " + Domain + " \"" + BackupPath + "\"")
                    { UseShellExecute = false, CreateNoWindow = true });
                p.WaitForExit(10000);
                if (p.ExitCode == 0 && File.Exists(BackupPath))
                {
                    // Readable text for the restore, whichever format defaults wrote.
                    var x = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("/usr/bin/plutil", "-convert xml1 \"" + BackupPath + "\"")
                        { UseShellExecute = false, CreateNoWindow = true });
                    x.WaitForExit(10000);
                    if (x.ExitCode == 0) return true;
                }
            }
            catch (System.Exception e) { Debug.LogError("Robovore: could not copy the save: " + e.Message); return false; }
            Debug.LogError("Robovore: could not copy the save (defaults export " + Domain + "). Nothing was changed.");
            return false;
        }

        /// <summary>Puts every key of the copied save back. <paramref name="loud"/>: say so when there is no copy.</summary>
        static bool Import(bool loud)
        {
            if (!File.Exists(BackupPath))
            {
                if (loud) Debug.LogError("Robovore: the saved copy is missing at " + BackupPath + ".");
                return !loud;
            }
            var doc = new XmlDocument { XmlResolver = null };
            doc.Load(BackupPath);
            XmlNode dict = doc.SelectSingleNode("/plist/dict");
            if (dict == null) { Debug.LogError("Robovore: the saved copy can't be read."); return false; }
            string key = null;
            foreach (XmlNode n in dict.ChildNodes)
            {
                if (n.NodeType != XmlNodeType.Element) continue;
                if (n.Name == "key") { key = n.InnerText; continue; }
                if (key == null) continue;
                switch (n.Name)
                {
                    case "integer":
                        if (long.TryParse(n.InnerText, out long l)) PlayerPrefs.SetInt(key, (int)l);
                        break;
                    case "real":
                        if (float.TryParse(n.InnerText, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float f)) PlayerPrefs.SetFloat(key, f);
                        break;
                    case "string":
                        PlayerPrefs.SetString(key, n.InnerText);
                        break;
                    case "true": PlayerPrefs.SetInt(key, 1); break;
                    case "false": PlayerPrefs.SetInt(key, 0); break;
                    case "data":
                        // Unity keeps strings as UTF-8 data on macOS.
                        try { PlayerPrefs.SetString(key, System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(n.InnerText.Trim()))); } catch { }
                        break;
                }
                key = null;
            }
            return true;
        }
    }
}
