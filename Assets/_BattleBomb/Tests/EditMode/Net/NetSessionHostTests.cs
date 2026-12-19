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
                typeof(NetSession).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(net, null);
                Assert.That(guestSide.IsConnected, Is.False, "The link is still open, and holds the only seat.");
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
