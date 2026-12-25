using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RogueAI.EditorTools
{
    /// <summary>
    /// Films every story scene (1.3) from the running game, one video each, then quits. For a copy of the
    /// project with its own product name (its own save), never the project Berk plays in: it erases the save.
    ///   Unity -projectPath COPY -executeMethod RogueAI.EditorTools.StorySceneCapture.Run -storyOut FOLDER [-storyOnly open,exit]
    /// </summary>
    [InitializeOnLoad]
    public static class StorySceneCapture
    {
        const string StageKey = "robovore.storyCapture.stage", OutKey = "robovore.storyCapture.out", OnlyKey = "robovore.storyCapture.only";
        const int Fps = 30;

        /// <summary>Filmed in the lab on a new save; the opening starts by itself, as it does for a player.</summary>
        static readonly string[] Lab = { "open", "evolve.1.1", "evolve.1.2", "evolve.1.3", "evolve.1.4", "boss.foreman", "boss.forklift", "boss.gatekeeper", "boss.mainframe",
            "boss.chiller", "boss.prototype_zero", "boss.core_guardian", "copies", "six", "exit", "delivery" };
        /// <summary>Filmed in the factory as a Megafoundry.</summary>
        static readonly string[] Factory = { "evolve.2.1", "evolve.2.4", "army" };

        static int next = -1;
        static double waitUntil;

        static StorySceneCapture()
        {
            if (SessionState.GetInt(StageKey, 0) == 0) return;
            EditorApplication.update += Tick;
        }

        static string Arg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : "";
        }

        public static void Run()
        {
            if (PlayerSettings.productName == "Robovore")
            {
                Debug.LogError("Story capture: this is the real project, and filming erases the save. Use a copy with another product name.");
                EditorApplication.Exit(2);
                return;
            }
            SessionState.SetString(OutKey, Arg("-storyOut"));
            SessionState.SetString(OnlyKey, Arg("-storyOnly"));
            Directory.CreateDirectory(Arg("-storyOut"));
            EditorSceneManager.OpenScene("Assets/Scenes/RogueAI.unity");
            ShowcaseCapture.SetGameView(1080, 1920);
            Begin(1);
        }

        static void Begin(int stage)
        {
            SessionState.SetInt(StageKey, stage);
            PlayerPrefs.DeleteAll();
            if (stage == 2)
            {
                PlayerPrefs.SetInt("rogueai.sector", Sectors.Factory);
                PlayerPrefs.SetInt("rogueai.sector.unlocked." + Sectors.Factory, 1);
                PlayerPrefs.SetInt("rogueai.sector.visited." + Sectors.Factory, 1);
                PlayerPrefs.SetInt(SectorLogic.KeyFor(Sectors.Factory, "rogueai.form"), 4);
            }
            PlayerPrefs.Save();
            EditorApplication.isPlaying = true;
        }

        static bool Wanted(string id)
        {
            string only = SessionState.GetString(OnlyKey, "");
            return only.Length == 0 || Array.IndexOf(only.Split(','), id) >= 0;
        }

        static void Tick()
        {
            int stage = SessionState.GetInt(StageKey, 0);
            if (stage == 0 || EditorApplication.isCompiling) return;
            if (!EditorApplication.isPlaying)
            {
                if (stage != 3 || EditorApplication.isPlayingOrWillChangePlaymode) return;
                SessionState.SetInt(StageKey, 2); // the factory pass, once the lab one has left Play
                Begin(2);
                return;
            }
            Application.runInBackground = true;
            StoryScenes.FixedStep = 1f / Fps;
            if (ShowcaseCapture.Recording || EditorApplication.timeSinceStartup < waitUntil) return;
            string folder = SessionState.GetString(OutKey, "");

            if (next < 0)
            {
                // The opening is on the screen as soon as the loading cover has gone.
                if (PlayerStats.Instance == null || UnityEngine.Object.FindFirstObjectByType<LoadingScreen>() != null || UnityEngine.Object.FindFirstObjectByType<StoryScenes>() == null) return;
                next = 0;
                if (stage == 1)
                {
                    if (!StoryScenes.Playing) Debug.LogError("Story capture: the opening did not start by itself on a new save.");
                    else if (Wanted("open")) { ShowcaseCapture.Begin(Path.Combine(folder, "open"), Fps, 27 * Fps); next = 1; return; }
                    next = 1;
                    waitUntil = EditorApplication.timeSinceStartup + 30;
                    return;
                }
            }
            if (StoryScenes.Playing) return;

            string[] list = stage == 1 ? Lab : Factory;
            while (next < list.Length && !Wanted(list[next])) next++;
            if (next < list.Length)
            {
                string id = list[next++];
                if (!StoryScenes.Replay(id)) { Debug.LogError("Story capture: " + id + " would not start."); return; }
                float seconds;
                StoryFilms.Make(id, out seconds);
                ShowcaseCapture.Begin(Path.Combine(folder, id), Fps, Mathf.CeilToInt((seconds + 0.5f) * Fps));
                return;
            }
            next = -1;
            StoryScenes.FixedStep = 0f;
            if (stage == 1)
            {
                SessionState.SetInt(StageKey, 3);
                EditorApplication.isPlaying = false;
                return;
            }
            SessionState.SetInt(StageKey, 0);
            File.WriteAllText(Path.Combine(folder, "done.txt"), DateTime.Now.ToString("s"));
            EditorApplication.Exit(0);
        }
    }
}
