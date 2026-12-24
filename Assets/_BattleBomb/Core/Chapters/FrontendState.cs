using UnityEngine;

namespace BattleBomb.Core.Chapters
{
    public enum FrontendScreen
    {
        Title = 0,
        Characters = 1,
        Chapters = 2,
        Launching = 3,
    }

    /// <summary>
    /// The front door's state (D51): title → characters → chapters. Two couch slots; slot 0 is
    /// always present, slot 1 joins with a press at character select, Castle Crashers style.
    /// The chapter picker's own truth is <see cref="StageSelection"/>; this only knows which
    /// screen is up and who is ready.
    /// </summary>
    public sealed class FrontendState
    {
        public const int Slots = 2;

        private readonly int _rosterCount;
        private readonly bool _canContinue;
        private readonly bool[] _joined = new bool[Slots];
        private readonly bool[] _ready = new bool[Slots];
        private readonly int[] _pick = new int[Slots];
        private readonly bool[] _remote = new bool[Slots];

        public FrontendState(int rosterCount, bool canContinue)
        {
            _rosterCount = Mathf.Max(1, rosterCount);
            _canContinue = canContinue;
            _joined[0] = true;
        }

        public FrontendScreen Screen { get; private set; } = FrontendScreen.Title;

        /// <summary>Continue (when offered), then Start.</summary>
        public int TitleOptions => _canContinue ? 2 : 1;

        public int TitleCursor { get; private set; }

        public bool ChoseContinue { get; private set; }

        public bool IsJoined(int slot) => slot >= 0 && slot < Slots && _joined[slot];

        public bool IsReady(int slot) => slot >= 0 && slot < Slots && _ready[slot];

        public int PickOf(int slot) => slot >= 0 && slot < Slots ? _pick[slot] : 0;

        /// <summary>This slot is an online guest's (D59): driven from their machine, never by a pad here.</summary>
        public bool IsRemote(int slot) => slot >= 0 && slot < Slots && _remote[slot];

        /// <summary>
        /// Seats an online guest in <paramref name="slot"/> with the pick and readiness their own machine sent, or
        /// unseats one (D59). Unseating clears only a remote slot: a couch Player 2 is never unseated by it. A guest
        /// readying while the host already is moves both on to the chapters, as a couch Player 2 readying would.
        /// Slot 0 is always this machine's own.
        /// </summary>
        public void SetRemote(int slot, bool present, int pick, bool ready)
        {
            if (slot <= 0 || slot >= Slots)
            {
                return;
            }

            if (!present)
            {
                if (_remote[slot])
                {
                    _remote[slot] = false;
                    _joined[slot] = false;
                    _ready[slot] = false;
                }

                return;
            }

            _remote[slot] = true;
            _joined[slot] = true;
            _pick[slot] = ((pick % _rosterCount) + _rosterCount) % _rosterCount;
            _ready[slot] = ready;
            if (Screen == FrontendScreen.Characters && EveryonePresentIsReady())
            {
                Screen = FrontendScreen.Chapters;
            }
            else if (Screen == FrontendScreen.Launching && !ready)
            {
                // A pointer's Launch can land between two looks at the guest: finding them unready now, the front door
                // goes back to the chapters before anything loads, and the guest is never restored from a pick taken back.
                Screen = FrontendScreen.Chapters;
            }
        }

        public void MoveTitle(int delta) => TitleCursor = Mathf.Clamp(TitleCursor + delta, 0, TitleOptions - 1);

        /// <summary>A step along the roster, over the hero the other player on this couch has: XP and gear are the
        /// hero's own in the one save they share (D51), so two of one hero would write over each other.</summary>
        public void MovePick(int slot, int delta)
        {
            if (Screen != FrontendScreen.Characters || !IsJoined(slot) || IsReady(slot) || IsRemote(slot))
            {
                return;
            }

            Step(slot, delta);
            if (IsTaken(slot))
            {
                Step(slot, delta);
            }
        }

        private void Step(int slot, int delta) => _pick[slot] = (_pick[slot] + delta + _rosterCount) % _rosterCount;

        private bool IsTaken(int slot)
        {
            int other = Slots - 1 - slot;
            return _joined[other] && !_remote[other] && _pick[other] == _pick[slot];
        }

        /// <summary>Light. On the title, the row under the cursor; at characters, join or
        /// ready; at chapters, nothing — launching is the picker's call (<see cref="Launch"/>).</summary>
        public void Confirm(int slot)
        {
            if (IsRemote(slot))
            {
                return;
            }

            switch (Screen)
            {
                case FrontendScreen.Title:
                    if (slot != 0)
                    {
                        return;
                    }

                    ChoseContinue = _canContinue && TitleCursor == 0;
                    Screen = FrontendScreen.Characters;
                    break;

                case FrontendScreen.Characters:
                    if (slot < 0 || slot >= Slots)
                    {
                        return;
                    }

                    if (!_joined[slot])
                    {
                        _joined[slot] = true;
                        if (IsTaken(slot))
                        {
                            Step(slot, 1);
                        }

                        return;
                    }

                    _ready[slot] = true;
                    if (EveryonePresentIsReady())
                    {
                        Screen = FrontendScreen.Chapters;
                    }

                    break;
            }
        }

        /// <summary>Heavy. Un-ready, then leave (slot 1) or go up a screen (slot 0).</summary>
        public void Back(int slot)
        {
            switch (Screen)
            {
                case FrontendScreen.Characters:
                    if (slot < 0 || slot >= Slots || !_joined[slot] || _remote[slot])
                    {
                        return;
                    }

                    if (_ready[slot])
                    {
                        _ready[slot] = false;
                    }
                    else if (slot == 0)
                    {
                        // The title forgets both seats (D57), so the couch re-forms from scratch — but a guest who is
                        // still connected keeps theirs: they are not on this couch to forget.
                        if (!_remote[1])
                        {
                            _joined[1] = false;
                            _ready[1] = false;
                        }

                        Screen = FrontendScreen.Title;
                    }
                    else
                    {
                        _joined[slot] = false;
                    }

                    break;

                case FrontendScreen.Chapters:
                    if (slot == 0)
                    {
                        for (int i = 0; i < Slots; i++)
                        {
                            _ready[i] = false;
                        }

                        Screen = FrontendScreen.Characters;
                    }

                    break;
            }
        }

        public void Launch(bool canLaunch)
        {
            // Everyone present, not only the couch: an online guest who un-readied at chapter select is still here.
            if (Screen == FrontendScreen.Chapters && canLaunch && EveryonePresentIsReady())
            {
                Screen = FrontendScreen.Launching;
            }
        }

        private bool EveryonePresentIsReady()
        {
            for (int i = 0; i < Slots; i++)
            {
                if (_joined[i] && !_ready[i])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
