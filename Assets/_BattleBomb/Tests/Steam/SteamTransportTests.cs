using System;
using System.Collections.Generic;
using System.Threading;
using BattleBomb.Core.Net;
using BattleBomb.Platform.Net;
using BattleBomb.Platform.Steam;
using NUnit.Framework;
using Steamworks;

namespace BattleBomb.Tests.Steam
{
    /// <summary>
    /// The Steam transport over Steam's in-process socket pair: the real library, the real message path, one PC. Needs the
    /// Steam client running; Ignored otherwise. Two homes over the relay are Michael's pass (Task 113).
    /// </summary>
    public sealed class SteamTransportTests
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
        public void An_address_that_is_not_a_Steam_ID_is_refused_before_Steam_is_asked()
        {
            Assert.That(SteamP2PTransport.TryParseSteamId("76561197960287930", out ulong id), Is.True);
            Assert.That(id, Is.EqualTo(76561197960287930UL));
            Assert.That(SteamP2PTransport.TryParseSteamId("127.0.0.1:7777", out _), Is.False);
            Assert.That(SteamP2PTransport.TryParseSteamId("0", out _), Is.False);
            Assert.That(SteamP2PTransport.TryParseSteamId(null, out _), Is.False);
            Assert.Throws<ArgumentException>(() => new SteamP2PTransport().Connect("not a steam id"));
        }

        [Test]
        public void Reliable_and_unreliable_messages_cross_on_their_own_channels()
        {
            SteamP2PTransport host = Pair(out SteamP2PTransport guest);
            try
            {
                guest.Send(guest.Peer, NetChannel.Reliable, new byte[] { 1, 2, 3 }, 3);
                guest.Send(guest.Peer, NetChannel.Unreliable, new byte[] { 9, 8, 7, 6 }, 2);

                List<NetEvent> events = Pump(host, got => Data(got).Count >= 2);
                List<NetEvent> data = Data(events);
                Assert.That(data.Count, Is.EqualTo(2), "Not everything arrived.");
                Assert.That(data[0].Channel, Is.EqualTo(NetChannel.Reliable));
                Assert.That(data[0].Payload, Is.EqualTo(new byte[] { 1, 2, 3 }));
                Assert.That(data[1].Channel, Is.EqualTo(NetChannel.Unreliable));
                Assert.That(data[1].Payload, Is.EqualTo(new byte[] { 9, 8 }), "The length sent is the length that arrives.");
            }
            finally
            {
                host.Dispose();
                guest.Dispose();
            }
        }

        [Test]
        public void A_message_at_the_frame_limit_arrives_whole()
        {
            SteamP2PTransport host = Pair(out SteamP2PTransport guest);
            try
            {
                var big = new byte[NetProtocol.MaxMessageBytes];
                for (int i = 0; i < big.Length; i++)
                {
                    big[i] = (byte)(i * 31);
                }

                guest.Send(guest.Peer, NetChannel.Reliable, big, big.Length);
                List<NetEvent> data = Data(Pump(host, got => Data(got).Count >= 1));
                Assert.That(data.Count, Is.EqualTo(1));
                Assert.That(data[0].Payload, Is.EqualTo(big));
            }
            finally
            {
                host.Dispose();
                guest.Dispose();
            }
        }

        [Test]
        public void Leaving_is_heard_on_the_other_side()
        {
            SteamP2PTransport host = Pair(out SteamP2PTransport guest);
            try
            {
                guest.Disconnect(guest.Peer);
                List<NetEvent> events = Pump(host, got => got.Exists(e => e.Kind == NetEventKind.Disconnected));
                Assert.That(events.Exists(e => e.Kind == NetEventKind.Disconnected), Is.True,
                    "A peer that left was not an event — the session would wait out ten seconds of silence instead.");
                Assert.That(host.Peer.IsNone, Is.True);
            }
            finally
            {
                host.Dispose();
                guest.Dispose();
            }
        }

        /// <summary>The path two friends take, as far as one PC can: a listening game, a join by Steam ID, accept, a message each way,
        /// the same friend again before their first connection is known to be dead, a goodbye, and the seat free again. Steam joins a player to themselves without the relay.</summary>
        [Test]
        public void A_join_by_Steam_ID_is_accepted_heard_and_told_why_it_ended()
        {
            if (!_started)
            {
                Assert.Ignore("The Steam client is not running on this PC.");
            }

            var joinable = new List<bool>();
            var host = new SteamP2PTransport(joinable.Add);
            var guest = new SteamP2PTransport();
            var second = new SteamP2PTransport();
            var late = new SteamP2PTransport();
            try
            {
                Assert.That(host.Listen(), Is.Null);
                guest.Connect(_steam.UserId);
                Assert.That(Pump(guest, got => got.Count > 0)[0].Kind, Is.EqualTo(NetEventKind.Connected), NetTrail.Text);
                Assert.That(Pump(host, got => got.Count > 0)[0].Kind, Is.EqualTo(NetEventKind.Connected), NetTrail.Text);

                guest.Send(guest.Peer, NetChannel.Reliable, new byte[] { 1, 2 }, 2);
                Assert.That(Data(Pump(host, got => got.Count > 0))[0].Payload, Is.EqualTo(new byte[] { 1, 2 }));
                host.Send(host.Peer, NetChannel.Reliable, new byte[] { 3 }, 1);
                Assert.That(Data(Pump(guest, got => got.Count > 0))[0].Payload, Is.EqualTo(new byte[] { 3 }));

                second.Connect(_steam.UserId);
                Assert.That(Pump(host, got => got.Count > 1).ConvertAll(e => e.Kind), Is.EqualTo(new[] { NetEventKind.Disconnected, NetEventKind.Connected }),
                    "A friend who came back was kept out by their own dead connection.\n" + NetTrail.Text);

                second.Dispose();
                Assert.That(Pump(host, got => got.Count > 0)[0].Kind, Is.EqualTo(NetEventKind.Disconnected), NetTrail.Text);
                late.Connect(_steam.UserId);
                Assert.That(Pump(late, got => got.Count > 0)[0].Kind, Is.EqualTo(NetEventKind.Connected), "A second try after a first was not let in.\n" + NetTrail.Text);
                Assert.That(joinable, Does.Contain(true));
                Assert.That(NetTrail.Text, Does.Not.Contain(_steam.UserId));
                TestContext.WriteLine(NetTrail.Text);
            }
            finally
            {
                late.Dispose();
                second.Dispose();
                guest.Dispose();
                host.Dispose();
            }
        }

        private SteamP2PTransport Pair(out SteamP2PTransport guest)
        {
            if (!_started)
            {
                Assert.Ignore("The Steam client is not running on this PC.");
            }

            Assert.That(SteamP2PTransport.TryCreatePair(out SteamP2PTransport host, out guest), Is.True,
                "Steam would not make a socket pair.");
            return host;
        }

        private static List<NetEvent> Pump(SteamP2PTransport transport, Func<List<NetEvent>, bool> done)
        {
            var events = new List<NetEvent>();
            for (int i = 0; i < 400 && !done(events); i++)
            {
                SteamAPI.RunCallbacks();
                transport.Update(0.0);
                while (transport.TryReceive(out NetEvent e))
                {
                    events.Add(e);
                }

                if (!done(events))
                {
                    Thread.Sleep(5);
                }
            }

            return events;
        }

        private static List<NetEvent> Data(List<NetEvent> events) => events.FindAll(e => e.Kind == NetEventKind.Data);
    }
}
