using System;
using BattleBomb.Gameplay.Net;
using BattleBomb.Platform;
using BattleBomb.Platform.Net;
using NUnit.Framework;

namespace BattleBomb.Tests.EditMode.Net
{
    /// <summary>Where "open to friends" gets its transport (D59, Task 111): the platform's network unless the development
    /// panel puts the local socket in its place.</summary>
    public sealed class FriendsTransportTests
    {
        [SetUp]
        public void Offline()
        {
            PlatformRegistry.ResetForTests();
            NetSession.FriendsTransport = null;
        }

        [TearDown]
        public void Forget()
        {
            NetSession.FriendsTransport = null;
            PlatformRegistry.ResetForTests();
        }

        [Test]
        public void With_no_platform_network_nothing_opens_to_friends()
        {
            PlatformRegistry.Use(new NullPlatformServices());
            Assert.That(NetSession.FriendsTransport, Is.Null, "Rule 6: without Steam nothing opens, and nothing is made to try.");
            Assert.That(NetSession.FriendJoinWaiting, Is.False);
        }

        [Test]
        public void The_platforms_network_is_the_default_and_the_panel_swaps_the_local_socket_in_and_out()
        {
            var lobby = new FakeLobby { Make = NewLoopback };
            PlatformRegistry.Use(new PlatformRegistryTests.FakePlatform(true, lobby: lobby));

            Assert.That(NetSession.FriendsTransport, Is.Not.Null);
            Assert.That(NetSession.FriendsTransport(), Is.InstanceOf<LoopbackTransport>(), "Not the platform's transport.");

            NetSession.UseLocalFriends(true, 0);
            INetTransport local = NetSession.FriendsTransport();
            Assert.That(local, Is.InstanceOf<LocalSocketTransport>(), "The panel's local socket did not take the slot.");
            local.Dispose();

            NetSession.UseLocalFriends(false, 0);
            Assert.That(NetSession.FriendsTransport(), Is.InstanceOf<LoopbackTransport>(),
                "Switching the panel off must hand friends back to the platform, not to nothing.");
        }

        [Test]
        public void A_friends_game_waiting_is_seen_but_never_started_by_drawing_code()
        {
            var lobby = new FakeLobby { Waiting = "76561190000000002" };
            PlatformRegistry.Register(() => new PlatformRegistryTests.FakePlatform(true, lobby: lobby));

            Assert.That(NetSession.FriendJoinWaiting, Is.False,
                "The banner asked before anything had started the platform — drawing code must never be what starts it.");

            Assert.That(PlatformRegistry.Current, Is.Not.Null);
            Assert.That(NetSession.FriendJoinWaiting, Is.True);
        }

        private static INetTransport NewLoopback()
        {
            LoopbackTransport.CreatePair(out LoopbackTransport one, out LoopbackTransport _);
            return one;
        }

        internal sealed class FakeLobby : ILobbyService
        {
            internal string Waiting;
            internal Func<INetTransport> Make;

            public bool CanHost => Make != null;

            public INetTransport CreateTransport() => Make?.Invoke();

            public bool HasJoinRequest => Waiting != null;

            public bool TryTakeJoinRequest(out string address)
            {
                address = Waiting;
                Waiting = null;
                return address != null;
            }
        }
    }
}
