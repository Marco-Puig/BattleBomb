using System.IO;
using System.Linq;
using BattleBomb.Gameplay.Data;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.Editor.Dev
{
    /// <summary>Makes the game a stranger can start: a Windows build in <c>Builds/Demo</c>, without the test chapter, that saves
    /// in a folder of its own and never in the real game's.</summary>
    internal sealed class DemoBuild : IProcessSceneWithReport
    {
        private const string Product = "BattleBomb Demo";
        private const string Folder = "Builds/Demo/";
        private const string TestChapter = "fixture";

        public int callbackOrder => 0;

        [MenuItem("BattleBomb/Dev/Make the demo build")]
        internal static void Make()
        {
            string real = PlayerSettings.productName;
            try
            {
                PlayerSettings.productName = Product;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Select(scene => scene.path).Where(path => !path.Contains("Fixture")).ToArray(),
                    locationPathName = Folder + Product + ".exe",
                    target = BuildTarget.StandaloneWindows64,
                });
                if (report.summary.result == BuildResult.Succeeded)
                {
                    File.Copy("steam_appid.txt", Folder + "steam_appid.txt", true);
                }

                Debug.Log($"Demo build: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize / 1048576} MB, {report.summary.totalTime.TotalSeconds:0} s.");
            }
            finally
            {
                PlayerSettings.productName = real;
                AssetDatabase.SaveAssets();
            }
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
