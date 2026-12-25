using System.Collections.Generic;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Items;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Simulation;
using UnityEngine;

namespace BattleBomb.Gameplay.Session
{
    /// <summary>
    /// Applies the <see cref="GameSession"/> to the machine as it boots: which characters the
    /// player objects are, which of them exist at all, and — once every inventory is up — the
    /// saved sack, wallet, and per-character state (D51/D52). With no session, it does nothing
    /// and the scene runs as authored, so pressing Play here still works.
    /// </summary>
    /// <remarks>
    /// The couch is bound in <c>Awake</c>, not <c>OnEnable</c>, and the execution order is the
    /// reason: a slot nobody sits in has to be deactivated <em>before</em> its own components
    /// wake, or its command source registers with the driver and every forward gate waits
    /// forever for a player who has no device to walk with. The save is restored in
    /// <c>Start</c> instead, because it needs every <see cref="PlayerInventory"/> to have built
    /// its inventory over the shared sack first, and that happens in their <c>OnEnable</c>.
    /// </remarks>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class SessionBinder : MonoBehaviour
    {
        [Tooltip("The machine's player objects, in slot order.")]
        [SerializeField] private CharacterActor[] _players = new CharacterActor[0];

        [SerializeField] private SimulationDriver _driver;
        [SerializeField] private SharedStash _stash;

        private GameSession _session;

        /// <summary>The seat a connected guest plays from this machine, or -1.</summary>
        private int _remoteSeat = -1;

        /// <summary>The stash this binder made for the guest's own save, so it leaves with them — never the couch's.</summary>
        private SharedStash _guestStash;

        private void Awake()
        {
            _session = GameSession.Find();
            if (_session == null)
            {
                return;
            }

            _driver = SimulationDriver.Find(_driver);

            if (_session.Seeds.HasValue && _driver != null)
            {
                _driver.UseSeeds(_session.Seeds.Value);
            }

            if (_players.Length == 0)
            {
                Debug.LogError(
                    $"{name}: a session launched this scene but no player objects are wired — nobody " +
                    "will be who the front door chose, and an empty slot will still hold every gate shut.",
                    this);
                return;
            }

            NetSession net = _session.Net;
            bool hosting = net != null && net.Role == NetRole.Host && net.IsConnected;
            bool guesting = net != null && net.Role == NetRole.Guest && net.IsConnected;

            for (int i = 0; i < _players.Length; i++)
            {
                if (_players[i] == null)
                {
                    continue;
                }

                // A connected guest's seat is the hero they picked from their own save (D59) — over a
                // local Player 2, because a couch pair and an online guest are never both here. Chosen here and never
                // written into the session, which outlives the match and would seat it back at the front door.
                CharacterDefinition definition = hosting && i == net.GuestPlayerId.Value
                    ? _session.Roster[net.GuestPick]
                    : i < _session.Characters.Length ? _session.Characters[i] : null;
                if (definition == null)
                {
                    // Nobody sits here: the object never wakes, so the driver sees one player.
                    _players[i].gameObject.SetActive(false);
                    continue;
                }

                _players[i].gameObject.SetActive(true);
                _players[i].SetDefinition(definition);
            }

            if (hosting)
            {
                BindHost(net);
            }
            else if (net != null && net.Role != NetRole.Guest)
            {
                SeatIsTaken(_players.Length > 1 && _players[1] != null && _players[1].gameObject.activeSelf);
            }
            else if (guesting)
            {
                BindGuest(net);
            }

            if (!guesting && _players.Length > 1 && _players[0] != null && _players[1] != null)
            {
                gameObject.AddComponent<CouchJoin>().Begin(_session, _driver, this, _players[0], _players[1]);
            }
        }

        /// <summary>
        /// A couch Player 2 has the second seat, so the game is full, whatever the front door last said; or nobody has, and the host's
        /// half is up to bind a friend late, at a checkpoint room (D59). Offline too: the settings row can open a game launched closed, mid-run.
        /// </summary>
        private void SeatIsTaken(bool isTaken)
        {
            NetSession net = _session.Net;
            if (net == null)
            {
                return;
            }

            net.SetFull(isTaken);
            if (!isTaken && !TryGetComponent(out NetHost _))
            {
                gameObject.AddComponent<NetHost>().Begin(
                    net, _session, _driver, FindAnyObjectByType<World.StageRunner>(), null, this);
            }
        }

        private void Start()
        {
            if (_session == null)
            {
                return;
            }

            // The guest's gear is the host's to hold during a match (D61); nothing of this machine's
            // save is restored into a world it only draws.
            if (NetSession.RoleOf(_session) == NetRole.Guest)
            {
                return;
            }

            _driver = SimulationDriver.Find(_driver);

            if (_stash == null)
            {
                _stash = FindAnyObjectByType<SharedStash>();
            }

            // The guest's own save — what they brought in the lobby — into their stash and body (D61). Before the
            // host's: a host with no save yet still plays with a guest who has one.
            if (_remoteSeat >= 0 && _driver != null)
            {
                RestoreGuest(_players[_remoteSeat], _session.Net);
            }

            if (_session.LoadedSave == null)
            {
                return;
            }

            if (_driver == null || _stash == null)
            {
                // Loud rather than silent: a save that does not land looks exactly like a fresh
                // game until the first autosave writes the emptiness back over it.
                Debug.LogError(
                    $"{name}: no {(_driver == null ? "SimulationDriver" : "SharedStash")} in the scene — " +
                    "the save was read but nothing could be restored into.", this);
                return;
            }

            SaveGame save = _session.LoadedSave;
            SaveMapper.RestoreSack(save, _stash.Sack, _driver.ItemSpecs);

            // The same sack instance back in, deliberately: every PlayerInventory built its
            // Inventory over it at OnEnable, and handing back a different one would leave two
            // loadouts pointing at a bag nothing else can see. Restore raises Changed, which is
            // what makes both chest screens and both stat sheets redraw from the loaded state.
            _stash.Restore(_stash.Sack, SaveMapper.RestoreWallet(save));

            for (int i = 0; i < _players.Length; i++)
            {
                // The guest's seat wears the guest's own gear (RestoreGuest), never the host's.
                if (_players[i] != null && _players[i].gameObject.activeSelf && i != _remoteSeat)
                {
                    RestoreKnight(_players[i], save);
                }
            }
        }

        /// <summary>What the save has of this knight. One never played starts fresh.</summary>
        private void RestoreKnight(CharacterActor actor, SaveGame save)
        {
            if (actor.TryGetComponent(out PlayerInventory bag))
            {
                CharacterSave saved = save?.CharacterOf(actor.Element.Value) ?? new CharacterSave(actor.Element.Value, 1, 0f, 0, 0, 0, 0, 0, 0, null, 0, 0, 0);
                bag.SetLedger(SaveMapper.RestoreCharacter(saved, bag.Inventory, _driver.ItemSpecs));
            }
        }

        private void BindHost(NetSession net)
        {
            int slot = net.GuestPlayerId.Value;
            if (slot >= _players.Length || _players[slot] == null)
            {
                Debug.LogError($"{name}: a guest is connected but there is no player object for seat {slot}.", this);
                return;
            }

            // Every local device drives the host's own player now: the second seat is the guest's.
            // Without this, a couch Player 2 who joined at character select keeps their pad from Player 1.
            _session.Seats.AllToTheFirst();
            _remoteSeat = slot;

            // The guest plays from their own save (D61): a stash of their own, beside the
            // couch's one — which is the host's alone now, so it is pinned to the host's seats first: once a
            // second stash exists, a bag's own lookup could find either.
            if (_stash == null)
            {
                _stash = FindAnyObjectByType<SharedStash>();
            }

            for (int i = 0; i < _players.Length; i++)
            {
                PlayerInventory own = i != slot && _players[i] != null ? _players[i].GetComponent<PlayerInventory>() : null;
                if (own != null)
                {
                    own.UseStash(_stash);
                }
            }

            PlayerInventory guestBag = _players[slot].GetComponent<PlayerInventory>();
            if (guestBag != null)
            {
                _guestStash = new GameObject("Guest Stash").AddComponent<SharedStash>();
                guestBag.UseStash(_guestStash);
            }

            RemoteCommandSource remote = NetSeats.MakeRemote(_players[slot], net.GuestPlayerId);
            gameObject.AddComponent<NetHost>().Begin(
                net, _session, _driver, FindAnyObjectByType<World.StageRunner>(), remote, this);
        }

        private void BindGuest(NetSession net)
        {
            // This machine has one player, and every local device is theirs (D57's seat 0 rule with
            // nobody joining). The front door may have left seat 0 held to one device — the guest may
            // have joined from character select — so the seats start clean for the match.
            _session.Seats.AllToTheFirst();

            for (int i = 0; i < _players.Length; i++)
            {
                if (_players[i] == null || !_players[i].gameObject.activeSelf)
                {
                    continue;
                }

                if (i == net.GuestPlayerId.Value)
                {
                    NetSeats.MakeLocalGuest(_players[i], net.GuestPlayerId);
                }
                else
                {
                    NetSeats.MakeReplica(_players[i]);
                }
            }

            // Dropping into a run already going (D59): this machine's own player waits unseen — never standing in the
            // world defenceless — until the host's world has them. Deactivated before its components wake, as an empty
            // slot is, so nothing registers.
            CharacterActor hidden = null;
            int own = net.GuestPlayerId.Value;
            if (net.JoinedMidRun && own < _players.Length && _players[own] != null)
            {
                hidden = _players[own];
                hidden.gameObject.SetActive(false);
            }

            _driver.EnterReplicaMode();
            gameObject.AddComponent<NetGuest>().Begin(net, _driver, net.GuestPlayerId, hidden);
        }

        /// <summary>The guest's own save, brought in the lobby, laid into the stash and body the binder gave them
        /// (D61). A hero never played starts fresh; a guest who brought nothing starts with nothing.</summary>
        private void RestoreGuest(CharacterActor actor, NetSession net)
        {
            PlayerInventory bag = actor != null ? actor.GetComponent<PlayerInventory>() : null;
            SaveGame brought = net != null ? net.GuestBrought : null;
            if (bag == null || brought == null)
            {
                return;
            }

            SaveMapper.RestoreSack(brought, bag.Stash.Sack, _driver.ItemSpecs);
            bag.Stash.Restore(bag.Stash.Sack, SaveMapper.RestoreWallet(brought));
            RestoreKnight(actor, brought);
        }

        /// <summary>
        /// A guest dropping in at a checkpoint room (D59): the second player object wakes as the
        /// guest's hero, takes orders from the wire, gets a stash of its own and the guest's own save, and stands up at
        /// <paramref name="respawn"/> — at full health, with the room as home. Runs from the host's half in <c>Stepped</c>,
        /// after every phase of the step, or on a paused frame — never while a phase walks a registry (the TargetRegistry
        /// watch).
        /// </summary>
        internal RemoteCommandSource BindLate(NetSession net, Vector3 respawn)
        {
            int slot = net.GuestPlayerId.Value;
            if (slot >= _players.Length || _players[slot] == null || _players[slot].gameObject.activeSelf)
            {
                Debug.LogError($"{name}: a guest is dropping in but seat {slot} is missing or already taken.", this);
                return null;
            }

            CharacterActor actor = _players[slot];
            actor.SetDefinition(_session.Roster[net.GuestPick]);
            PlayerInventory bag = actor.GetComponent<PlayerInventory>();
            if (bag != null)
            {
                _guestStash = new GameObject("Guest Stash").AddComponent<SharedStash>();
                bag.UseStash(_guestStash);
                bag.SetLedger(XpLedger.Fresh);
            }

            // The wire's source is named before the object wakes, so the actor binds it and no device ever registers.
            RemoteCommandSource remote = NetSeats.MakeRemote(actor, net.GuestPlayerId);
            _remoteSeat = slot;
            actor.gameObject.SetActive(true);

            RestoreGuest(actor, net);
            actor.SetSpawnPoint(respawn);
            actor.ResetForAttempt();
            return remote;
        }

        /// <summary>
        /// A friend sits down on the couch in a checkpoint room (D59): the second player object wakes as their knight, as this machine's
        /// save has them, at full health with the room as home. Their seat is already theirs. Player 1's screen closes, since each
        /// has half the display now, and friends online are turned away. Runs when <see cref="BindLate"/> may.
        /// </summary>
        internal void SitDown(CharacterDefinition knight, Vector3 respawn)
        {
            CharacterActor actor = _players[1];
            _driver.CloseScreen(0);
            _session.Characters[1] = knight;
            actor.SetDefinition(knight);
            actor.GetComponent<PlayerInventory>().UseStash(_stash);
            NetSeats.MakeLocal(actor);
            actor.gameObject.SetActive(true);
            RestoreKnight(actor, _session.LoadedSave);
            actor.SetSpawnPoint(respawn);
            actor.ResetForAttempt();
            OnCouchChanged(isPair: true);
        }

        private void OnCouchChanged(bool isPair)
        {
            SeatIsTaken(isPair);
            if (_session.Net != null)
            {
                _session.Net.OpenToFriends(!isPair && !_session.ClosedToFriends);
            }

            World.StageRunner runner = FindAnyObjectByType<World.StageRunner>();
            if (runner != null)
            {
                runner.RefreshBounds();
            }
        }

        /// <summary>
        /// Somebody on the couch puts their controller down: what they have is saved, their knight leaves the world, and Player 1 has every
        /// device again. Solo's rules come back by themselves, as when a guest leaves.
        /// </summary>
        public void StopPlaying(PlayerId player)
        {
            CharacterActor leaving = _driver.Characters.ById(player.Value);
            if (leaving == null || _driver.Players.LocalCount < 2)
            {
                return;
            }

            SaveService saves = FindAnyObjectByType<SaveService>();
            if (saves != null)
            {
                saves.SaveNow();
            }

            _driver.CloseScreen(player.Value);
            leaving.gameObject.SetActive(false);
            if (_session != null)
            {
                _session.Characters[player.Value] = null;
                _session.Seats.AllToTheFirst();
                OnCouchChanged(isPair: false);
            }
        }

        /// <summary>
        /// The guest is gone (D61): their body leaves the world with them, so the host carries on solo — and solo's rules
        /// come back by themselves, because there is one player again; nothing lies at the exit line holding a gate shut.
        /// What the guest carried leaves with them: their own machine saved it at its last autosave. Runs from the
        /// session's pump, before the frame's steps.
        /// </summary>
        internal void Unbind(NetSession net)
        {
            if (_remoteSeat < 0 || _remoteSeat >= _players.Length || _players[_remoteSeat] == null)
            {
                _remoteSeat = -1;
                return;
            }

            _driver.CloseScreen(net.GuestPlayerId.Value);
            _players[_remoteSeat].gameObject.SetActive(false);
            if (_guestStash != null)
            {
                Destroy(_guestStash.gameObject);
                _guestStash = null;
            }

            _remoteSeat = -1;
        }
    }
}
