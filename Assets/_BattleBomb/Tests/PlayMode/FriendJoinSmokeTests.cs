using System;
using System.Collections;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Session;
using BattleBomb.Platform;
using BattleBomb.Platform.Net;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// A friend's game that waits to be joined (D59, Task 111) — an accepted invite, a click on "Join game" — is joined at the
    /// front door, from this machine's own save; and never taken from under a guest already playing with this machine.
    /// </summary>
    public sealed class FriendJoinSmokeTests : SmokeFixture
    {
        private WaitingLobby _lobby;

        [UnitySetUp]
        public IEnumerator AtTheFrontDoor()
        {
            _lobby = new WaitingLobby();
            PlatformRegistry.Use(new LobbyPlatform(_lobby));
            yield return OpenFrontDoor("friend-join");
        }

        [UnityTearDown]
        public IEnumerator OfflineAgain()
        {
            PlatformRegistry.Use(new NullPlatformServices());
            yield return null;
        }

        [UnityTest]
        public IEnumerator A_friends_game_waiting_at_the_front_door_is_joined_there()
        {
            LoopbackTransport.CreatePair(out LoopbackTransport hostSide, out LoopbackTransport guestSide);
            hostSide.Listen();
            _lobby.Make = () => guestSide;
            _lobby.Waiting = "loopback";

            yield return UntilFrames(() => _lobby.Waiting == null, "The front door never took the waiting join.");

            NetSession net = GameSession.Find().Net;
            Assert.That(net, Is.Not.Null);
            Assert.That(net.Role, Is.EqualTo(NetRole.Guest), "Taking a friend's join must join their game.");
            hostSide.Dispose();
        }

        [UnityTest]
        public IEnumerator A_waiting_join_is_never_taken_from_under_our_own_guest()
        {
            LoopbackTransport.CreatePair(out LoopbackTransport hostSide, out LoopbackTransport guestSide);
            NetSession net = NetSession.FindOrCreate();
            net.Host(hostSide);
            HeadlessGuest guest = HeadlessGuest.Join(guestSide);
            yield return UntilFrames(() => net.IsConnected, "The headless guest never joined.");

            _lobby.Make = () =>
            {
                LoopbackTransport.CreatePair(out LoopbackTransport other, out LoopbackTransport _);
                return other;
            };
            _lobby.Waiting = "76561190000000002";
            for (int i = 0; i < 60; i++)
            {
                yield return null;
            }

            Assert.That(net.Role, Is.EqualTo(NetRole.Host), "Our own guest was dropped for someone else's game.");
            Assert.That(_lobby.HasJoinRequest, Is.True, "The join was spent instead of left waiting.");
            UnityEngine.Object.Destroy(guest.gameObject);
        }

        private sealed class WaitingLobby : ILobbyService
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

        private sealed class LobbyPlatform : IPlatformServices
        {
            private readonly NullPlatformServices _offline = new NullPlatformServices();

            internal LobbyPlatform(ILobbyService lobby) => Lobby = lobby;

            public bool IsAvailable => true;

            public IAchievements Achievements => _offline.Achievements;

            public IPlayerIdentity Identity => _offline.Identity;

            public ILeaderboards Leaderboards => _offline.Leaderboards;

            public ISaveStore Saves => _offline.Saves;

            public ILobbyService Lobby { get; }

            public bool Initialise() => true;

            public void Shutdown()
            {
            }
        }
    }
}
