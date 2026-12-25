using BattleBomb.Core.Players;
using BattleBomb.Core.Simulation;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using UnityEngine;

namespace BattleBomb.Gameplay.Session
{
    /// <summary>
    /// A friend sits down on the couch in a checkpoint room (D59). While Player 1 is alone there, a press on a device they are not
    /// playing with holds the world and offers that device the knights Player 1 has not taken. Back gives it to Player 1. The
    /// binder adds it, and the menus draw it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CouchJoin : MonoBehaviour
    {
        private const int Seat = 1;
        private const int InviteSteps = 8 * SimulationClock.DefaultStepsPerSecond;

        private GameSession _session;
        private SimulationDriver _driver;
        private StageRunner _runner;
        private SessionBinder _binder;
        private InputSystemCommandSource _first;
        private InputSystemCommandSource _second;
        private SeatInput _hands;
        private MenuStick _stick;
        private bool _isHolding;
        private int _inviteStepsLeft;

        public bool IsAsking => _hands != null;

        /// <summary>For a while after the room opens or a controller is plugged in: somebody could sit down. The press works all the time.</summary>
        public bool IsInviting { get; private set; }

        /// <summary>Places in the session's roster: the knight being looked at, and Player 1's.</summary>
        public int Pick { get; private set; }

        public int Taken { get; private set; }

        public InputFamily Family => _hands != null ? _hands.Family : InputFamily.Gamepad;

        internal void Begin(GameSession session, SimulationDriver driver, SessionBinder binder, Component first, Component second)
        {
            _session = session;
            _driver = driver;
            _binder = binder;
            _first = first.GetComponent<InputSystemCommandSource>();
            _second = second.GetComponent<InputSystemCommandSource>();
            _runner = FindAnyObjectByType<StageRunner>();
            _driver.Stepped += OnStepped;
            _driver.MenuStepped += Tick;
        }

        private void OnDestroy()
        {
            _hands?.Dispose();
            if (_driver != null)
            {
                _driver.Stepped -= OnStepped;
                _driver.MenuStepped -= Tick;
            }
        }

        private void OnStepped(int frame) => Tick();

        private void Tick()
        {
            // Let go a step after the answer, so the press that gave it reaches no menu behind.
            if (_isHolding && !IsAsking)
            {
                _isHolding = false;
                _driver.HoldMenuPause(false);
            }

            if (_session == null)
            {
                return;
            }

            bool isOpen = IsSeatOpen(out Vector3 respawn);
            bool isFree = isOpen && !_driver.MenuPauseHeld;
            int asked = _first.AskForSeat(isOpen, isFree);
            _inviteStepsLeft = isOpen && _first.HasSpareController ? _inviteStepsLeft : InviteSteps;
            IsInviting = isFree && _first.HasSpareController && _inviteStepsLeft > 0 && !_driver.TryGetOpenScreen(0, out _);
            _inviteStepsLeft -= IsInviting ? 1 : 0;
            if (IsAsking)
            {
                Listen(isOpen, respawn);
            }
            else if (isFree && asked != SeatAssignment.NoDevice)
            {
                Ask(asked);
            }
        }

        private bool IsSeatOpen(out Vector3 respawn)
        {
            respawn = default;
            NetSession net = _session.Net;
            return _runner != null && _session.Roster.Length > 1 && _driver.Characters.Ordered.Count == 1
                && (net == null || net.Peer.IsNone) && _runner.TryDescribeForDropIn(Seat, out _, out _, out respawn);
        }

        /// <summary>That device leaves Player 1 and picks a knight.</summary>
        internal void Ask(int device)
        {
            Taken = System.Array.IndexOf(_session.Roster, _session.Characters[0]);
            Pick = Taken;
            Step(1);
            _session.Seats.StandIn(device);
            _hands = _second.NewInput();
            _stick = default;
            _isHolding = true;
            _driver.HoldMenuPause(true);
        }

        private void Listen(bool isOpen, Vector3 respawn)
        {
            _hands.Own(_session.Seats);
            _hands.Use(MachineButtons.Choices);
            PlayerCommand command = _hands.Sample(_driver.Frame);
            MenuPress press = MenuPress.From(command);
            Step(_stick.Step(command.Move).x);

            // Player 1 can call it off too: the other controller may be the one that went to sleep.
            MenuPress theirs = MenuPress.From(_driver.CommandFor(0));
            if (!isOpen || press.Back || press.Pause || theirs.Back || theirs.Pause)
            {
                _session.Seats.AllToTheFirst();
                PutDown();
            }
            else if (press.Confirm)
            {
                PutDown();
                _binder.SitDown(_session.Roster[Pick], respawn);
            }
        }

        private void PutDown()
        {
            _hands.Dispose();
            _hands = null;
        }

        /// <summary>One knight along, past Player 1's.</summary>
        public void Step(int by)
        {
            int count = _session.Roster.Length;
            for (Pick = (Pick + by + count) % count; by != 0 && Pick == Taken; Pick = (Pick + by + count) % count)
            {
            }
        }
    }
}
