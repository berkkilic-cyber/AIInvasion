#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace RogueAI.EditorTools
{
    /// <summary>
    /// Runs after every iOS build: links the framework that RobovoreNative.mm needs for
    /// Apple's tracking prompt. The prompt's wording is set in
    /// Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.
    /// </summary>
    static class IosBuildSetup
    {
        [PostProcessBuild(900)]
        static void OnPostProcessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;

            string projectPath = PBXProject.GetPBXProjectPath(path);
            var project = new PBXProject();
            project.ReadFromString(File.ReadAllText(projectPath));
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), "AppTrackingTransparency.framework", false);
            File.WriteAllText(projectPath, project.WriteToString());
        }
    }
}
#endif
