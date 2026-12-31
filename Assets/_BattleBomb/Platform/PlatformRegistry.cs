using System;
using UnityEngine;

namespace BattleBomb.Platform
{
    /// <summary>
    /// Where the game gets its platform (docs/NETCODE.md §2). A platform assembly that is present — Steam's,
    /// when Steamworks.NET is installed — registers a factory before the first scene loads; nothing references it. The first
    /// caller brings it up, and if it cannot come up (Steam is not running) everyone gets <see cref="NullPlatformServices"/>
    /// and the game runs offline (rule 6). One live instance, because a storefront's API is one per process: it holds the
    /// connection to the platform, never game state.
    /// </summary>
    public static class PlatformRegistry
    {
        private static Func<IPlatformServices> _factory;
        private static IPlatformServices _current;
        private static bool _wouldNotStart;

        /// <summary>Called by a platform assembly before the first scene. The last registration wins.</summary>
        public static void Register(Func<IPlatformServices> factory) => _factory = factory;

        public static IPlatformServices Current => _current ?? (_current = Start(_factory));

        /// <summary>The platform, tried once more where it would not start: Steam may have been opened after the game.</summary>
        public static IPlatformServices AskAgain()
        {
            _current = _wouldNotStart ? null : _current;
            return Current;
        }

        /// <summary>The platform if something has already brought it up, or null. For drawing code (a banner, the development
        /// panel), which must never be what starts it: a banner drawn before a test pins the platform offline would otherwise
        /// start Steam under the test.</summary>
        public static IPlatformServices Started => _current;

        /// <summary>Tests and tools: this platform, already started, instead of whatever is registered.</summary>
        public static void Use(IPlatformServices platform) => (_current, _wouldNotStart) = (platform, false);

        /// <summary>A platform that has shut itself down (the game quitting, the editor leaving play) leaves the slot, so the
        /// next caller starts again rather than talking to a dead API.</summary>
        public static void Release(IPlatformServices platform)
        {
            if (ReferenceEquals(_current, platform))
            {
                _current = null;
            }
        }

        /// <summary>Tests only: forget the live platform and the registration.</summary>
        public static void ResetForTests()
        {
            Use(null);
            _factory = null;
        }

        private static IPlatformServices Start(Func<IPlatformServices> factory)
        {
            IPlatformServices platform = null;
            _wouldNotStart = false;
            try
            {
                platform = factory?.Invoke();
                if (platform != null && platform.Initialise())
                {
                    return platform;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Platform: {e.Message} — running offline.");
            }

            platform?.Shutdown();
            _wouldNotStart = platform != null;
            return new NullPlatformServices();
        }
    }
}
