using System.Collections;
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
        internal static Bounds DrawnBounds(Scene scene)
        {
            var drawn = new Bounds();
            bool any = false;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Renderer part in root.GetComponentsInChildren<Renderer>())
                {
                    if (any)
                    {
                        drawn.Encapsulate(part.bounds);
                    }
                    else
                    {
                        drawn = part.bounds;
                        any = true;
                    }
                }
            }

            return drawn;
        }

        internal static bool Shown(Bounds drawn)
        {
            var frustum = new Plane[6];
            GeometryUtility.CalculateFrustumPlanes(Camera.main, frustum);
            return GeometryUtility.TestPlanesAABB(frustum, drawn);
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

                Bounds drawn = DrawnBounds(scene);
                drawn.Expand(2f);
                if (Shown(drawn))
                {
                    yield break;
                }

                yield return null;
            }

            Assert.Fail(failure);
        }
    }
}
