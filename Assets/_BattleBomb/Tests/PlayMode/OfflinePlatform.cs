using BattleBomb.Platform;
using NUnit.Framework;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// Runs once before every PlayMode test in this assembly: the platform is the offline one, whatever is installed and
    /// whether or not the Steam client is open on this PC. The suite tests the game; Steam has its own tests
    /// (BattleBomb.Tests.Steam), and a suite that behaved differently with Steam open would be two suites.
    /// </summary>
    [SetUpFixture]
    public sealed class OfflinePlatform
    {
        [OneTimeSetUp]
        public void Offline() => PlatformRegistry.Use(new NullPlatformServices());
    }
}
