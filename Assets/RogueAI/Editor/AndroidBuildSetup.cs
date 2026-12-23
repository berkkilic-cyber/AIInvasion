#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

namespace RogueAI.EditorTools
{
    /// <summary>
    /// Runs on every Android build, once Unity has written the Gradle project: adds the
    /// notification icon (Android draws it as a white shape) and the permission to vibrate.
    /// </summary>
    class AndroidBuildSetup : IPostGenerateGradleAndroidProject
    {
        const string Permission = "<uses-permission android:name=\"android.permission.VIBRATE\" />";

        const string NotifyIcon =
@"<vector xmlns:android=""http://schemas.android.com/apk/res/android""
    android:width=""24dp"" android:height=""24dp"" android:viewportWidth=""24"" android:viewportHeight=""24"">
    <path android:fillColor=""#FFFFFFFF"" android:fillType=""evenOdd""
        android:pathData=""M11,2h2v3h5a2,2 0 0 1 2,2v11a2,2 0 0 1 -2,2H6a2,2 0 0 1 -2,-2V7a2,2 0 0 1 2,-2h5z M7,9v3h3V9z M14,9v3h3V9z M7,15v2h10v-2z"" />
</vector>
";

        public int callbackOrder => 900;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string drawable = Path.Combine(path, "src/main/res/drawable");
            Directory.CreateDirectory(drawable);
            File.WriteAllText(Path.Combine(drawable, "robovore_notify.xml"), NotifyIcon);

            string manifest = Path.Combine(path, "src/main/AndroidManifest.xml");
            string xml = File.ReadAllText(manifest);
            if (xml.Contains("android.permission.VIBRATE")) return;
            int end = xml.LastIndexOf("</manifest>", System.StringComparison.Ordinal);
            if (end < 0) throw new UnityEditor.Build.BuildFailedException("AndroidManifest.xml has no closing tag: " + manifest);
            File.WriteAllText(manifest, xml.Insert(end, "  " + Permission + "\n"));
        }
    }
}
#endif
