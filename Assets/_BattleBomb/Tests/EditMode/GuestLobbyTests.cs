using BattleBomb.Core.Chapters;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>The guest's front door while connected (D59): pick, ready, un-ready, leave.</summary>
    public sealed class GuestLobbyTests
    {
        [Test]
        public void The_pick_wraps_and_holds_still_once_ready()
        {
            var lobby = new GuestLobby(3, 0, false);
            lobby.MovePick(-1);
            Assert.That(lobby.Pick, Is.EqualTo(2));

            lobby.Confirm();
            lobby.MovePick(1);
            Assert.That(lobby.Ready, Is.True);
            Assert.That(lobby.Pick, Is.EqualTo(2), "A ready guest's pick moved.");
        }

        [Test]
        public void The_hosts_hero_is_stepped_over_and_given_up_if_they_got_there_first()
        {
            var lobby = new GuestLobby(4, 0, false);
            lobby.HearHost(1);
            lobby.MovePick(1);
            Assert.That(lobby.Pick, Is.EqualTo(2));
            lobby.MovePick(-1);
            Assert.That(lobby.Pick, Is.Zero);

            lobby.Confirm();
            lobby.HearHost(3);
            Assert.That((lobby.Pick, lobby.Ready), Is.EqualTo((0, true)), "A host's other pick took the guest's ready back.");
            lobby.HearHost(0);
            Assert.That((lobby.Pick, lobby.Ready), Is.EqualTo((1, false)), "Both landed on one, and the guest did not move on.");
        }

        [Test]
        public void Back_unreadies_and_then_leaves()
        {
            var lobby = new GuestLobby(3, 1, true);
            lobby.Back();
            Assert.That(lobby.Ready, Is.False);
            Assert.That(lobby.LeaveRequested, Is.False);

            lobby.Back();
            Assert.That(lobby.LeaveRequested, Is.True);
        }

        [Test]
        public void It_comes_back_as_it_was_left()
        {
            var lobby = new GuestLobby(3, 7, true);
            Assert.That(lobby.Pick, Is.EqualTo(1), "A remembered pick past the roster wraps into it.");
            Assert.That(lobby.Ready, Is.True);
        }
    }
}
