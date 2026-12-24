namespace BattleBomb.Core.Chapters
{
    /// <summary>
    /// The guest's front door while connected (D59): this machine's one player picks a hero from their own save and
    /// readies; the host chooses the chapter and launches both. Back un-readies, and from not-ready leaves the game.
    /// Built again from what it was when the front door comes back after a match. The host's hero is never this player's:
    /// their pick steps over it, and moves on with their ready taken back if the host got there first.
    /// </summary>
    public sealed class GuestLobby
    {
        private readonly int _rosterCount;
        private int _hostPick = -1;

        public GuestLobby(int rosterCount, int pick, bool ready)
        {
            _rosterCount = rosterCount < 1 ? 1 : rosterCount;
            Pick = FreePick(pick, _hostPick, _rosterCount);
            Ready = ready;
        }

        public int Pick { get; private set; }

        public bool Ready { get; private set; }

        /// <summary>Back from not-ready: the player wants out of the host's game.</summary>
        public bool LeaveRequested { get; private set; }

        public void MovePick(int delta)
        {
            if (Ready || delta == 0)
            {
                return;
            }

            Pick = FreePick(Pick + delta, _hostPick, _rosterCount, delta);
        }

        /// <summary>What the host last said they play.</summary>
        public void HearHost(int hostPick)
        {
            _hostPick = hostPick;
            int free = FreePick(Pick, hostPick, _rosterCount);
            Ready &= free == Pick;
            Pick = free;
        }

        /// <summary>
        /// The hero a guest who asks for <paramref name="wanted"/> gets: that one, or the next if the host has it. Both
        /// machines ask this, so they agree, and the host never takes the guest's word for it.
        /// </summary>
        public static int FreePick(int wanted, int hostPick, int rosterCount, int step = 1)
        {
            int pick = Wrap(wanted, rosterCount);
            return pick == hostPick ? Wrap(pick + step, rosterCount) : pick;
        }

        public void Confirm() => Ready = true;

        public void Back()
        {
            if (Ready)
            {
                Ready = false;
            }
            else
            {
                LeaveRequested = true;
            }
        }

        private static int Wrap(int pick, int rosterCount) => ((pick % rosterCount) + rosterCount) % rosterCount;
    }
}
