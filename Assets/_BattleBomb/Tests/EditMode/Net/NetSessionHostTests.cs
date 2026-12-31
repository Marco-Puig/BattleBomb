using System.Net;
using System.Net.Sockets;
using System.Reflection;
using BattleBomb.Core.Net;
using BattleBomb.Gameplay.Net;
using BattleBomb.Platform.Net;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode.Net
{
    public sealed class NetSessionHostTests
    {
        /// <summary>A closed game stops listening once its guest has gone, and a session torn down with a guest still there tells
        /// nobody they left: the world they would leave is going too.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void A_closed_game_ends_with_its_guest_and_a_quit_is_not_a_leaving(bool guestLeaves)
        {
            var go = new GameObject("NetSessionHostTests");
            try
            {
                NetSession net = go.AddComponent<NetSession>();
                LoopbackTransport.CreatePair(out LoopbackTransport hostSide, out LoopbackTransport guestSide);
                net.Host(hostSide);
                guestSide.Connect("loopback");
                var writer = new NetWriter(64);
                HandshakeCodec.WriteHello(writer, new HelloMessage(NetProtocol.Version, Application.version));
                guestSide.Send(LoopbackTransport.HostPeer, NetChannel.Reliable, writer.Buffer, writer.Length);
                Run(net, "Update");
                net.OpenToFriends(false);
                Assert.That((net.IsConnected, net.Role), Is.EqualTo((true, NetRole.Host)), "Closing the game threw out the guest already here.");

                int left = 0;
                net.PeerLeft += () => left++;
                if (guestLeaves)
                {
                    guestSide.Send(LoopbackTransport.HostPeer, NetChannel.Reliable, new[] { (byte)NetMessageKind.Bye }, 1);
                }

                Run(net, guestLeaves ? "Update" : "OnDestroy");
                Assert.That((net.Role, left), Is.EqualTo((NetRole.Offline, guestLeaves ? 1 : 0)));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void Run(NetSession net, string message) =>
            typeof(NetSession).GetMethod(message, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(net, null);

        /// <summary>One guest at a time (D11), so a link left open to a stranger, or to a guest who has said goodbye, keeps
        /// the next friend out.</summary>
        [TestCase(false, NetMessageKind.LobbyPick)]
        [TestCase(false, NetMessageKind.KeepAlive)]
        [TestCase(false, NetMessageKind.Bye)]
        [TestCase(false, (NetMessageKind)250)]
        [TestCase(true, NetMessageKind.Bye)]
        public void A_host_closes_on_whoever_does_not_greet_it_first_and_on_goodbye(bool greets, NetMessageKind says)
        {
            var go = new GameObject("NetSessionHostTests");
            try
            {
                NetSession net = go.AddComponent<NetSession>();
                LoopbackTransport.CreatePair(out LoopbackTransport hostSide, out LoopbackTransport guestSide);
                net.Host(hostSide);
                guestSide.Connect("loopback");
                var writer = new NetWriter(64);
                if (greets)
                {
                    HandshakeCodec.WriteHello(writer, new HelloMessage(NetProtocol.Version, Application.version));
                    guestSide.Send(LoopbackTransport.HostPeer, NetChannel.Reliable, writer.Buffer, writer.Length);
                }

                guestSide.Send(LoopbackTransport.HostPeer, NetChannel.Reliable, new[] { (byte)says }, 1);
                Run(net, "Update");
                Assert.That(guestSide.IsConnected, Is.False, "The link is still open, and holds the only seat.");
                Run(net, "Update");
                Assert.That(net.TurnedAway == null, Is.EqualTo(greets), "Who played and left is told as one who could not join, or a stranger as nobody.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Hosting_on_a_busy_port_stays_offline_and_says_why()
        {
            var squatter = new TcpListener(IPAddress.Loopback, 0);
            squatter.Start();
            var go = new GameObject("NetSessionHostTests");
            try
            {
                NetSession net = go.AddComponent<NetSession>();
                var transport = new LocalSocketTransport(((IPEndPoint)squatter.LocalEndpoint).Port);

                Assert.DoesNotThrow(() => net.Host(transport), "A busy port escaped as an exception.");
                Assert.That(net.Role, Is.EqualTo(NetRole.Offline), "The session believes it is hosting with nothing listening.");
                Assert.That(net.IsConnected, Is.False);
                Assert.That(net.Status, Does.Contain("busy"));
            }
            finally
            {
                Object.DestroyImmediate(go);
                squatter.Stop();
            }
        }
    }
}
