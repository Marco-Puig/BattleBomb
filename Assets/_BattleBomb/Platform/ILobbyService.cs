using BattleBomb.Platform.Net;

namespace BattleBomb.Platform
{
    /// <summary>
    /// How platform friends find a game and join it (D59, HANDOFF-M8 planning decision 3) — platform-neutral, so nothing
    /// above the seam assumes Steam (D58). A game is joinable while its transport listens with a free seat, and the platform
    /// shows friends that by itself. A friend's "join" — an accepted invite, a click on "Join game" — waits here until the
    /// front door takes it.
    /// </summary>
    public interface ILobbyService
    {
        /// <summary>False when there is no platform network: nothing opens to friends, nothing is joined through it.</summary>
        bool CanHost { get; }

        /// <summary>A fresh transport over the platform's own network, or null when <see cref="CanHost"/> is false.</summary>
        INetTransport CreateTransport();

        /// <summary>A friend's game waits to be joined.</summary>
        bool HasJoinRequest { get; }

        /// <summary>Takes the waiting join, once: the address to hand <see cref="INetTransport.Connect"/>.</summary>
        bool TryTakeJoinRequest(out string address);
    }
}
