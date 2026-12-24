using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// The stage the players walked out of stays drawn while this machine's camera still shows it,
    /// and goes once it has passed (D48: no loading screen, and no room vanishing on screen either).
    /// </summary>
    internal static class LeftStage
    {
        /// <summary>Each thing the scene draws: one box round them all would show long after they had gone.</summary>
        internal static Bounds[] Drawn(Scene scene, float widened = 0f) =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Renderer>())
                .Select(part => new Bounds(part.bounds.center, part.bounds.size + Vector3.one * widened)).ToArray();

        internal static bool Shown(Bounds[] drawn)
        {
            Plane[] frustum = GeometryUtility.CalculateFrustumPlanes(Camera.main);
            return drawn.Any(each => GeometryUtility.TestPlanesAABB(frustum, each));
        }

        /// <summary>Loaded only while the camera shows it, give or take a unit and the few frames an
        /// unload takes to land.</summary>
        internal static IEnumerator LoadedOnlyWhileShown(string sceneName, string failure)
        {
            for (int frame = 0; frame < 5; frame++)
            {
                Scene scene = SceneManager.GetSceneByName(sceneName);
                if (!scene.isLoaded)
                {
                    yield break;
                }

                if (Shown(Drawn(scene, widened: 2f)))
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail(failure);
        }
    }
}
