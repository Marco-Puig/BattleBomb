using BattleBomb.Platform.Steam;
using NUnit.Framework;

namespace BattleBomb.Tests.Steam
{
    /// <summary>The connect string a Steam friend's "Join Game" carries (Task 111). Pure strings: no Steam needed.</summary>
    public sealed class JoinAddressTests
    {
        [Test]
        public void What_the_host_advertises_is_what_the_guest_reads()
        {
            string connect = JoinAddress.Format(76561197960287930UL);
            Assert.That(connect, Is.EqualTo("+battlebomb_join 76561197960287930"));
            Assert.That(JoinAddress.TryParse(connect, out string address), Is.True);
            Assert.That(address, Is.EqualTo("76561197960287930"));
        }

        [Test]
        public void A_join_accepted_while_the_game_was_closed_is_found_on_the_command_line()
        {
            string[] args = { "BattleBomb.exe", "-screen-fullscreen", "0", "+battlebomb_join", "76561197960287930", "-foo" };
            Assert.That(JoinAddress.TryParse(args, out string address), Is.True);
            Assert.That(address, Is.EqualTo("76561197960287930"));
        }

        [Test]
        public void Anything_else_is_not_a_join()
        {
            Assert.That(JoinAddress.TryParse("+connect_lobby 109775241000000000", out _), Is.False);
            Assert.That(JoinAddress.TryParse("+battlebomb_join", out _), Is.False);
            Assert.That(JoinAddress.TryParse("+battlebomb_join not-an-id", out _), Is.False);
            Assert.That(JoinAddress.TryParse(string.Empty, out _), Is.False);
            Assert.That(JoinAddress.TryParse((string)null, out _), Is.False);
            Assert.That(JoinAddress.TryParse(new[] { "BattleBomb.exe" }, out _), Is.False);
        }
    }
}
