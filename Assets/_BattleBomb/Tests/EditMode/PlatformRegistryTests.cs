using BattleBomb.Platform;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    public sealed class PlatformRegistryTests
    {
        [SetUp]
        public void ForgetBefore() => PlatformRegistry.ResetForTests();

        [TearDown]
        public void ForgetAfter() => PlatformRegistry.ResetForTests();

        [Test]
        public void With_nothing_registered_the_game_runs_offline()
        {
            Assert.That(PlatformRegistry.Current, Is.InstanceOf<NullPlatformServices>());
            Assert.That(PlatformRegistry.Current.Lobby.CanHost, Is.False);
        }

        [Test]
        public void A_platform_that_will_not_start_leaves_the_game_offline()
        {
            var steamClosed = new FakePlatform(starts: false);
            PlatformRegistry.Register(() => steamClosed);

            Assert.That(PlatformRegistry.Current, Is.InstanceOf<NullPlatformServices>(),
                "Rule 6: with the platform unavailable the game still runs, on the null platform.");
            Assert.That(steamClosed.ShutDown, Is.True, "A platform that failed to start was left half up.");

            IPlatformServices pinned = new NullPlatformServices();
            PlatformRegistry.Use(pinned);
            Assert.That(PlatformRegistry.AskAgain(), Is.SameAs(pinned), "Offline on purpose, and it asked again.");
        }

        [Test]
        public void A_platform_that_starts_is_the_one_everybody_gets_and_it_starts_once()
        {
            int made = 0;
            var steam = new FakePlatform(starts: true);
            PlatformRegistry.Register(() =>
            {
                made++;
                return steam;
            });

            Assert.That(PlatformRegistry.Current, Is.SameAs(steam));
            Assert.That(PlatformRegistry.Current, Is.SameAs(steam));
            Assert.That(made, Is.EqualTo(1), "The platform's API is one per process: it must come up once.");
        }

        [Test]
        public void A_platform_that_shuts_down_leaves_the_slot_for_the_next_caller()
        {
            var steam = new FakePlatform(starts: true);
            PlatformRegistry.Register(() => steam);
            Assert.That(PlatformRegistry.Current, Is.SameAs(steam));

            PlatformRegistry.Release(steam);
            var again = new FakePlatform(starts: true);
            PlatformRegistry.Register(() => again);

            Assert.That(PlatformRegistry.Current, Is.SameAs(again));
        }

        internal sealed class FakePlatform : IPlatformServices
        {
            private readonly bool _starts;
            private readonly NullPlatformServices _offline = new NullPlatformServices();

            private readonly ILobbyService _lobby;

            internal FakePlatform(bool starts, ISaveStore saves = null, string userId = null, ILobbyService lobby = null)
            {
                _starts = starts;
                Saves = saves ?? new MemorySaveStore();
                UserId = userId;
                _lobby = lobby;
            }

            internal bool ShutDown { get; private set; }

            internal string UserId { get; }

            public bool IsAvailable => _starts;

            public IAchievements Achievements => _offline.Achievements;

            public IPlayerIdentity Identity => UserId != null ? new SignedIn(UserId) : _offline.Identity;

            public ILeaderboards Leaderboards => _offline.Leaderboards;

            public ISaveStore Saves { get; }

            public ILobbyService Lobby => _lobby ?? _offline.Lobby;

            public bool Initialise() => _starts;

            public void Shutdown() => ShutDown = true;

            private sealed class SignedIn : IPlayerIdentity
            {
                internal SignedIn(string id) => UserId = id;

                public bool IsSignedIn => true;

                public string UserId { get; }

                public string DisplayName => "Test";
            }
        }
    }
}
