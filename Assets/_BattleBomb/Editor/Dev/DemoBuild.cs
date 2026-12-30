using System.Diagnostics;
using System.IO;
using System.Linq;
using BattleBomb.Gameplay.Data;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace BattleBomb.Editor.Dev
{
    /// <summary>Makes the game a stranger can start: a Windows build in <c>Builds/Demo-(version)</c>, without the test chapter,
    /// that saves in a folder of its own and never in the real game's. An older demo stays: two versions refuse each other online.</summary>
    internal sealed class DemoBuild : IProcessSceneWithReport
    {
        private const string Product = "BattleBomb Demo";
        private const string TestChapter = "fixture";

        public int callbackOrder => 0;

        [MenuItem("BattleBomb/Dev/Make the demo build")]
        internal static void Make()
        {
            (string real, string version) = (PlayerSettings.productName, PlayerSettings.bundleVersion);
            try
            {
                PlayerSettings.productName = Product;
                PlayerSettings.bundleVersion = $"{version.Substring(0, version.LastIndexOf('.'))}.{Git("rev-list --count HEAD")}-{Git("rev-parse --short HEAD")}{(Git("status --porcelain -uno -- Assets Packages ProjectSettings").Length > 0 ? "+" : string.Empty)}";
                string folder = $"Builds/Demo-{PlayerSettings.bundleVersion}/";
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Select(scene => scene.path).Where(path => !path.Contains("Fixture")).ToArray(),
                    locationPathName = folder + Product + ".exe",
                    target = BuildTarget.StandaloneWindows64,
                });
                if (report.summary.result == BuildResult.Succeeded)
                {
                    File.Copy("steam_appid.txt", folder + "steam_appid.txt", true);
                }

                Debug.Log($"Demo build {PlayerSettings.bundleVersion}: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / 1048576} MB, {report.summary.totalTime.TotalSeconds:0} s.");
            }
            finally
            {
                (PlayerSettings.productName, PlayerSettings.bundleVersion) = (real, version);
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>The count of commits numbers a build, so the older of two is known; a + says the game had changes not committed.</summary>
        private static string Git(string arguments)
        {
            using var git = Process.Start(new ProcessStartInfo("git", arguments) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true });
            string said = git.StandardOutput.ReadToEnd().Trim();
            git.WaitForExit();
            return git.ExitCode == 0 ? said : throw new BuildFailedException($"git {arguments} failed, so the build has no version.");
        }

        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null)
            {
                return;
            }

            foreach (MonoBehaviour behaviour in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>(true)).Where(each => each != null))
            {
                var data = new SerializedObject(behaviour);
                SerializedProperty chapters = data.FindProperty("_chapters");
                for (int i = chapters != null && chapters.isArray ? chapters.arraySize - 1 : -1; i >= 0; i--)
                {
                    if (chapters.GetArrayElementAtIndex(i).objectReferenceValue is ChapterDefinition chapter && chapter.Id == TestChapter)
                    {
                        chapters.DeleteArrayElementAtIndex(i);
                    }
                }

                data.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
