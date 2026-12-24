using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;

namespace BattleBomb.Core.Net
{
    /// <summary>A guest's choice at character select (D59): a hero by roster index with its prestige, ready or not, and — once ready —
    /// their own save cut down to that hero (<see cref="SaveMapper.ParticipantFrom"/>).</summary>
    public readonly struct LobbyPick
    {
        public readonly int RosterIndex;
        public readonly bool Ready;
        public readonly SaveGame Brought;
        public readonly PrestigeBadge Badge;

        public LobbyPick(int rosterIndex, bool ready, SaveGame brought, PrestigeBadge badge = default)
        {
            Badge = badge;
            // Ready means brought (D61): the host restores the guest from it, and a guest restored from nothing would
            // have an empty stash saved over its real file.
            RosterIndex = rosterIndex;
            Ready = ready && brought != null;
            Brought = Ready ? brought : null;
        }
    }

    /// <summary>What the guest's lobby shows of the host (D59): where the host's front door is, the host's hero and
    /// readiness, and whether the host is already playing — a guest who joins then waits for a checkpoint room.</summary>
    public readonly struct LobbyState
    {
        public readonly Chapters.FrontendScreen HostScreen;
        public readonly int HostPick;
        public readonly bool HostReady;
        public readonly bool InMatch;
        public readonly PrestigeBadge HostBadge;

        public LobbyState(Chapters.FrontendScreen hostScreen, int hostPick, bool hostReady, bool inMatch, PrestigeBadge hostBadge = default)
        {
            HostBadge = hostBadge;
            HostScreen = hostScreen;
            HostPick = hostPick;
            HostReady = hostReady;
            InMatch = inMatch;
        }

        public bool Same(in LobbyState other) =>
            HostScreen == other.HostScreen && HostPick == other.HostPick
            && HostReady == other.HostReady && InMatch == other.InMatch && HostBadge.Equals(other.HostBadge);
    }

    /// <summary>The lobby's messages. Readers take a reader positioned after the kind byte.</summary>
    public static class LobbyCodec
    {
        public static void WritePick(NetWriter w, in LobbyPick pick)
        {
            w.WriteByte((byte)NetMessageKind.LobbyPick);
            w.WriteInt(pick.RosterIndex);
            WriteBadge(w, pick.Badge);
            w.WriteBool(pick.Ready);
            w.WriteBool(pick.Brought != null);
            if (pick.Brought != null)
            {
                ParticipantCodec.WriteState(w, pick.Brought);
            }
        }

        public static LobbyPick ReadPick(NetReader r)
        {
            int roster = r.ReadInt();
            PrestigeBadge badge = ReadBadge(r);
            bool ready = r.ReadBool();
            SaveGame brought = r.ReadBool() ? ParticipantCodec.ReadState(r) : null;
            return new LobbyPick(roster, ready, brought, badge);
        }

        public static void WriteLobby(NetWriter w, in LobbyState state)
        {
            w.WriteByte((byte)NetMessageKind.LobbyState);
            w.WriteByte((byte)state.HostScreen);
            w.WriteInt(state.HostPick);
            w.WriteBool(state.HostReady);
            w.WriteBool(state.InMatch);
            WriteBadge(w, state.HostBadge);
        }

        private static void WriteBadge(NetWriter w, in PrestigeBadge badge)
        {
            w.WriteInt(badge.Count);
            w.WriteInt(badge.Level);
        }

        private static PrestigeBadge ReadBadge(NetReader r) => new PrestigeBadge(r.ReadInt(), r.ReadInt());

        public static LobbyState ReadLobby(NetReader r)
        {
            var screen = (Chapters.FrontendScreen)r.ReadByte();
            if (screen > Chapters.FrontendScreen.Crawl)
            {
                throw new NetFormatException($"A front-door screen of {(byte)screen}.");
            }

            return new LobbyState(screen, r.ReadInt(), r.ReadBool(), r.ReadBool(), ReadBadge(r));
        }
    }
}
