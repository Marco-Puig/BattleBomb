using System.IO;
using BattleBomb.Platform;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    public sealed class NullPlatformServicesTests
    {
        [Test]
        public void Reports_itself_unavailable_without_throwing()
        {
            IPlatformServices services = new NullPlatformServices();

            Assert.That(services.Initialise(), Is.False);
            Assert.That(services.IsAvailable, Is.False);
            Assert.That(services.Identity.IsSignedIn, Is.False);
            Assert.DoesNotThrow(services.Shutdown);
        }

        [Test]
        public void Offline_nobody_can_host_or_join_through_a_platform()
        {
            IPlatformServices services = new NullPlatformServices();

            Assert.That(services.Lobby.CanHost, Is.False);
            Assert.That(services.Lobby.CreateTransport(), Is.Null);
            Assert.That(services.Lobby.HasJoinRequest, Is.False);
            Assert.That(services.Lobby.TryTakeJoinRequest(out string address), Is.False);
            Assert.That(address, Is.Null);
        }

        [Test]
        public void Achievements_unlock_locally_so_UI_still_has_something_to_show()
        {
            IPlatformServices services = new NullPlatformServices();

            services.Achievements.Unlock("first_blood");
            services.Achievements.ReportProgress("centurion", current: 100, target: 100);
            services.Achievements.ReportProgress("marathon", current: 3, target: 100);

            Assert.That(services.Achievements.IsUnlocked("first_blood"), Is.True);
            Assert.That(services.Achievements.IsUnlocked("centurion"), Is.True);
            Assert.That(services.Achievements.IsUnlocked("marathon"), Is.False);
        }

        [Test]
        public void Leaderboard_calls_complete_with_a_clean_failure()
        {
            IPlatformServices services = new NullPlatformServices();
            bool? submitted = null;
            LeaderboardEntry[] fetched = null;

            services.Leaderboards.SubmitScore("endless", 5000, ok => submitted = ok);
            services.Leaderboards.FetchTop("endless", 10, entries => fetched = entries);

            Assert.That(submitted, Is.False, "Callers must be told it failed, not left waiting.");
            Assert.That(fetched, Is.Not.Null.And.Empty);
        }

        [Test]
        public void Saves_are_local_files_when_no_platform_is_present()
        {
            var services = new NullPlatformServices();

            Assert.That(services.Saves, Is.InstanceOf<FileSaveStore>(),
                "With Steamworks absent the game must still remember (D52).");
            Assert.That(NullPlatformServices.SaveFolder(new[] { "game.exe" }, "home"), Is.EqualTo(Path.Combine("home", "saves")));
            Assert.That(NullPlatformServices.SaveFolder(new[] { "game.exe", "-saves", "check" }, "home"), Is.EqualTo(Path.GetFullPath("check")));
            Assert.That(() => NullPlatformServices.SaveFolder(new[] { "game.exe", "-saves" }, "home"), Throws.Exception, "A build being checked fell back to the player's own saves.");
        }
    }
}
