using Steamworks;
using UnityEngine;

namespace BattleBomb.Platform.Steam
{
    /// <summary>
    /// Steam's callbacks, run once a frame ahead of the network session (order -400; <c>NetSession</c> is -300), so a
    /// connection's news is in before the transport is pumped. It also shuts Steam down when the game — or the editor's play
    /// session — ends.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    internal sealed class SteamCallbackPump : MonoBehaviour
    {
        private SteamPlatformServices _services;

        internal static SteamCallbackPump Create(SteamPlatformServices services)
        {
            var go = new GameObject("Steam");
            if (Application.isPlaying)
            {
                // Edit mode has no scenes to survive — and refuses the call (the Steam tests run there).
                DontDestroyOnLoad(go);
            }

            SteamCallbackPump pump = go.AddComponent<SteamCallbackPump>();
            pump._services = services;
            return pump;
        }

        private void Update() => SteamAPI.RunCallbacks();

        private void OnApplicationQuit() => _services?.Shutdown();
    }
}
