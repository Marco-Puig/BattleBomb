using System;

namespace BattleBomb.Platform.Net
{
    /// <summary>
    /// Everything the game asks of a network. A host listens for
    /// one peer; a guest connects to an address the transport understands. Time is handed in, never
    /// read, so a lag simulator and a test can drive it. Implementations: <see cref="LoopbackTransport"/>
    /// (tests), <see cref="LocalSocketTransport"/> (two editors) and Steam's (in BattleBomb.Platform.Steam).
    /// </summary>
    public interface INetTransport : IDisposable
    {
        /// <summary>Starts listening for one peer. Null when listening; otherwise one readable sentence saying why not — "Port
        /// 7777 is busy.", "Steam would not open a listening socket." — for the development panel and the front door. Nothing
        /// above the seam catches a transport's exceptions (D58).</summary>
        string Listen();

        void Connect(string address);

        /// <summary>Sends <paramref name="length"/> bytes of <paramref name="payload"/>. The
        /// transport copies what it needs; the caller may reuse the buffer at once.</summary>
        void Send(NetPeer peer, NetChannel channel, byte[] payload, int length);

        /// <summary>Pumps the network. Call once per frame, before draining <see cref="TryReceive"/>.</summary>
        void Update(double nowSeconds);

        bool TryReceive(out NetEvent netEvent);

        void Disconnect(NetPeer peer);
    }
}
