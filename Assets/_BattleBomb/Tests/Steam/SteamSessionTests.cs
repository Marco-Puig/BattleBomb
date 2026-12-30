using System.IO;
using BattleBomb.Platform;
using BattleBomb.Platform.Net;
using BattleBomb.Platform.Steam;
using NUnit.Framework;

namespace BattleBomb.Tests.Steam
{
    /// <summary>
    /// Steam itself, when the client is running on this PC (on the app steam_appid.txt at the project root names — Spacewar
    /// until the close-out). With Steam closed every test here is Ignored, not failed: the rest of the game must not depend
    /// on it (rule 6).
    /// </summary>
    public sealed class SteamSessionTests
    {
        private SteamPlatformServices _steam;
        private bool _started;

        [OneTimeSetUp]
        public void StartSteam()
        {
            _steam = new SteamPlatformServices();
            _started = _steam.Initialise();
        }

        [OneTimeTearDown]
        public void StopSteam() => _steam.Shutdown();

        [Test]
        public void Signed_in_the_player_is_their_Steam_ID_on_the_app_steam_appid_names()
        {
            if (!_started)
            {
                Assert.Ignore("The Steam client is not running on this PC.");
            }

            Assert.That(_steam.IsAvailable, Is.True);
            Assert.That(_steam.Identity.IsSignedIn, Is.True);
            Assert.That(ulong.TryParse(_steam.Identity.UserId, out ulong id) && id != 0UL, Is.True,
                "The save's name must be the Steam ID's digits.");
            Assert.That(_steam.Identity.DisplayName, Is.Not.Empty);

            uint named = uint.Parse(File.ReadAllText("steam_appid.txt").Trim());
            Assert.That(Steamworks.SteamUtils.GetAppID().m_AppId, Is.EqualTo(named),
                "Steam is running the game as a different app from the one steam_appid.txt names.");

            INetTransport hosting = _steam.CreateTransport();
            Assert.That(hosting.Listen(), Is.Null);
            _steam.Shutdown();
            Assert.DoesNotThrow(hosting.Dispose, "The session, which goes after Steam at a quit, hung up on a dead Steam.");
        }
    }
}
