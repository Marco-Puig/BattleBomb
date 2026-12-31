using System;
using System.IO;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Loot;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Players;
using BattleBomb.Platform;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleBomb.Gameplay.Session
{
    /// <summary>
    /// What the front door hands the machine, carried across the scene change on one object
    /// that survives it: the chapter, stage, tier, and checkpoint to launch; who is playing
    /// what; the loaded save and its store. A scene-crossing object rather than a static — it
    /// is found, never assumed, and the machine without one simply runs the fixture.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameSession : MonoBehaviour
    {
        public ChapterDefinition Chapter { get; set; }
        public int StageIndex { get; set; }
        public int TierIndex { get; set; }

        /// <summary>What this run is given, on a difficulty already beaten.</summary>
        public Twist Twist { get; set; }

        /// <summary>A beaten stage is being played again, or a chapter on another difficulty than the one it was left on, which leaves the player's place in the story alone.</summary>
        public bool IsReplay { get; set; }

        public int ResumeCheckpointArena { get; set; } = -1;

        /// <summary>Per couch slot; null means nobody sits there. Like <see cref="Seats"/> and
        /// <see cref="Seeds"/>, it does <em>not</em> survive a mid-play domain reload — the array re-initialises empty
        /// while Chapter, the indices, and the save come back intact — so anything reading it
        /// after a reload must check rather than assume. Nothing does today: the only readers run
        /// on a real scene load, which is the one thing a reload is not.</summary>
        public CharacterDefinition[] Characters { get; } = new CharacterDefinition[FrontendState.Slots];

        /// <summary>Which devices each couch seat owns (D57). Here because the front door hands
        /// the seats out and the machine plays on them. Like <see cref="Characters"/>, it does not
        /// survive a mid-play domain reload.</summary>
        public SeatAssignment Seats { get; } = new SeatAssignment();

        public ChapterDefinition[] Chapters { get; set; } = new ChapterDefinition[0];
        public TierDefinition[] Tiers { get; set; } = new TierDefinition[0];

        /// <summary>The front door's roster, so a hero can cross the wire as an index. Set by
        /// <c>FrontendFlow</c> alongside <see cref="Chapters"/> and <see cref="Tiers"/>.</summary>
        public CharacterDefinition[] Roster { get; set; } = new CharacterDefinition[0];

        /// <summary>This machine's connection, when there is one. It lives on this object because this
        /// is the object that survives every scene.</summary>
        public NetSession Net => GetComponent<NetSession>();

        public ISaveStore Store { get; set; }
        public string SaveName { get; set; } = "local";

        /// <summary>The save as last read or written; null when there is none yet.</summary>
        public SaveGame LoadedSave { get; set; }

        private SaveGame _unwritten;
        private string _unwrittenAs;

        /// <summary>The last save did not reach the disk. It is kept here, and tried again.</summary>
        public bool IsUnwritten => _unwritten != null;

        /// <summary>Writes a save, which is the one carried from here on whether the disk took it or not.</summary>
        public bool Keep(SaveGame save)
        {
            (LoadedSave, _unwritten, _unwrittenAs) = (save, save, SaveName);
            return WriteAgain();
        }

        private bool WriteAgain()
        {
            _unwritten = _unwritten == null || TryWrite(_unwrittenAs, SaveCodec.Encode(_unwritten)) ? null : _unwritten;
            return !IsUnwritten;
        }

        private void OnApplicationQuit() => WriteAgain();

        /// <summary>The prestige of this machine's own hero, by roster index.</summary>
        public PrestigeBadge BadgeOf(int rosterIndex)
        {
            CharacterDefinition hero = rosterIndex >= 0 && rosterIndex < Roster.Length ? Roster[rosterIndex] : null;
            CharacterSave saved = hero != null ? LoadedSave?.CharacterOf(hero.Element.Value) : null;
            return saved != null ? new PrestigeBadge(saved.PrestigeCount, saved.Level) : default;
        }

        /// <summary>
        /// How the last read of <see cref="SaveName"/> went. Carried rather than thrown away
        /// because <see cref="LoadedSave"/> is null for two very different reasons: no file yet,
        /// which is a fresh game and safe to write over; or a file this build refused — a save
        /// from a newer version, a corrupt one, or one the disk would not give (D52). Overwriting the second with an empty
        /// save is how a player who once opened the game with a newer build loses everything at
        /// the next checkpoint, so the autosave has to be able to tell them apart.
        /// <see cref="SaveLoadReason.Ok"/> means "nothing refused" — including "nothing there".
        /// </summary>
        public SaveLoadReason LoadOutcome { get; set; } = SaveLoadReason.Ok;

        /// <summary>This run's seeds, drawn at every launch so each run rolls its own; null
        /// before the first. Held here so the whole run — every stage, every wipe — uses one set.
        /// Like <see cref="Characters"/>, it does not survive a mid-play domain reload: after a
        /// script recompile in Play the run rolls the driver's authored constants. Editor only.</summary>
        public RunSeeds? Seeds { get; set; }

        /// <summary>Draws a fresh set for a launch. The one place a run's randomness comes from outside
        /// the game, and it is read once, before the run exists.</summary>
        public void DrawRunSeeds() => Seeds = RunSeeds.From(Fresh());

        /// <summary>True when nothing on disk was refused, so writing cannot destroy a file we
        /// merely failed to understand.</summary>
        public bool LoadedCleanly => LoadOutcome == SaveLoadReason.Ok;

        /// <summary>The save was damaged, and the one before it was opened instead.</summary>
        public bool OpenedPrevious { get; private set; }

        public StoryProgress Progress { get; set; } = new StoryProgress();

        /// <summary>The player closed their solo games to friends (D59) — read from the save, written with it.</summary>
        public bool ClosedToFriends { get; set; }

        /// <summary>This machine's own settings, read with the save.</summary>
        public LocalSettings Settings { get; private set; } = new LocalSettings();

        private static readonly LocalSettings Usual = new LocalSettings();
        private bool _wasShown;
        private bool _hasAdopted;
        private bool _keepsSettings = true;

        /// <summary>A session's settings to read, or the usual ones where there is no session.</summary>
        public static LocalSettings SettingsOf(GameSession session) => session != null ? session.Settings : Usual;

        /// <summary>Writes the settings as they stand and puts them to work.</summary>
        public void KeepSettings()
        {
            if (_keepsSettings)
            {
                TryWrite(LocalSettings.FileName, Settings.ToJson());
            }

            UseSettings();
        }

        /// <summary>A file another program holds, or a full disk: play goes on, and the next save tries again.</summary>
        internal bool TryWrite(string name, string text)
        {
            try
            {
                Store?.Write(name, text);
                return Store != null;
            }
            catch (Exception problem) when (IsOfTheDisk(problem))
            {
                Debug.LogWarning($"'{name}' could not be written, and the next save tries again: {problem.Message}", this);
                return false;
            }
        }

        internal static bool IsOfTheDisk(Exception problem) => problem is IOException || problem is UnauthorizedAccessException;

        private void UseSettings()
        {
            AudioListener.volume = Settings.Volume / 100f;
            DisplayModes.Pace(Settings);
            MachineButtons.Choices = Settings.Buttons;
        }

        /// <summary>The next line from a list somebody in the world says: a machine that skipped the front door keeps no count.</summary>
        internal static int NextLine(int count)
        {
            GameSession session = Find();
            int line = (session != null ? session.Settings : new LocalSettings()).NextLine(count, Fresh());
            session?.KeepSettings();
            return line;
        }

        private static uint Fresh() => unchecked((uint)Guid.NewGuid().GetHashCode());

        /// <summary>
        /// Reads this machine's one save (D51: one save, no profiles) and decodes it. Lives here
        /// rather than at the front door because the store is a Platform type and UI depends on
        /// Core and Gameplay only — and because the session, which outlives every scene, is the
        /// right owner of a file every scene shares. Safe to call again: a re-read is what the
        /// front door does when the player returns to it mid-run.
        /// </summary>
        public void LoadFromStore()
        {
            if (Store == null)
            {
                IPlatformServices platform = PlatformRegistry.Current;
                Store = platform.Saves;
                SaveName = platform.Identity.IsSignedIn ? platform.Identity.UserId : LocalSave;
            }

            ReadSettings();
            UseSettings();
            if (!_wasShown && Settings.Display.IsSet && !Settings.Display.Equals(DisplayModes.Now))
            {
                DisplayModes.Show(Settings.Display);
            }

            _wasShown = true;

            LoadedSave = null;
            LoadOutcome = SaveLoadReason.Ok;
            OpenedPrevious = false;
            Progress = new StoryProgress();
            ClosedToFriends = false;

            // Older than what is carried, the file would take back what was played since.
            bool isBehind = !WriteAgain() && _unwrittenAs == SaveName;
            SaveLoad load = isBehind ? new SaveLoad(_unwritten, SaveLoadReason.Ok) : default;
            if (!isBehind && !TryLoad(out load))
            {
                return;
            }

            if (load.Ok)
            {
                LoadedSave = load.Save;
                Progress = SaveMapper.RestoreProgress(load.Save);
                ClosedToFriends = load.Save.ClosedToFriends;
            }
            else
            {
                // It may say closed, and nobody can tell.
                LoadOutcome = load.Reason;
                ClosedToFriends = true;
            }
        }

        /// <summary>Asks for the platform again where it would not start before. True when it now names a player whose save is not the
        /// one read here, so the save has to be read again.</summary>
        public bool HasNewIdentity()
        {
            IPlayerIdentity player = PlatformRegistry.AskAgain().Identity;
            if (!player.IsSignedIn || player.UserId == SaveName)
            {
                return false;
            }

            Store = null;
            _hasAdopted = false;
            return true;
        }

        /// <summary>False only where there is no save. One that would not be read is a refused save, never a missing one.</summary>
        private bool TryLoad(out SaveLoad load)
        {
            load = default;
            try
            {
                AdoptLocalSave();
                if (Store == null || !Store.TryRead(SaveName, out string text))
                {
                    return false;
                }

                load = SaveCodec.Decode(text);
                if (load.Reason == SaveLoadReason.Corrupt && Store.TryReadPrevious(SaveName, out text) && SaveCodec.Decode(text) is { Ok: true } previous)
                {
                    load = previous;
                    OpenedPrevious = true;
                }
            }
            catch (Exception problem) when (IsOfTheDisk(problem))
            {
                Debug.LogWarning($"The save '{SaveName}' could not be read: {problem.Message}", this);
                load = new SaveLoad(null, SaveLoadReason.Unreadable);
            }

            return true;
        }

        /// <summary>Settings that could not be read are the usual ones until they can be, and are not written over.</summary>
        private void ReadSettings()
        {
            string settings = null;
            try
            {
                Store?.TryRead(LocalSettings.FileName, out settings);
                _keepsSettings = true;
            }
            catch (Exception problem) when (IsOfTheDisk(problem))
            {
                Debug.LogWarning($"The settings could not be read: {problem.Message}", this);
                _keepsSettings = false;
            }

            Settings = LocalSettings.FromJson(settings ?? "{}");
        }

        /// <summary>The one save a machine keeps when no platform names it (D51).</summary>
        public const string LocalSave = "local";

        /// <summary>
        /// The first time a platform identity names the save (Task 109: the Steam ID), the machine's existing save is copied
        /// under the new name, so signing in never looks like starting over. A copy, never a move — the old file stays — and
        /// never over a save the new name already has.
        /// </summary>
        private void AdoptLocalSave()
        {
            if (!_hasAdopted && SaveName != LocalSave && Store != null && !Store.Exists(SaveName) && Store.TryRead(LocalSave, out string text))
            {
                Store.Write(SaveName, text);
            }

            _hasAdopted = true;
        }

        /// <summary>
        /// The one session, or null before the front door has made it. Loud about a second one:
        /// <see cref="DisallowMultipleComponentAttribute"/> stops two on one object and nothing
        /// stops two on two objects, and <c>FindAnyObjectByType</c> would then hand back an
        /// arbitrary one of them. Everything downstream — the launch request, the loaded save,
        /// who is on the couch — reads whichever it got, so a duplicate is not a tie to be broken
        /// quietly but a bug that has already started returning different answers to different
        /// callers. The extras go and the fact is reported, the way every other bad assumption in
        /// this scene's boot is reported.
        /// </summary>
        public static GameSession Find()
        {
            GameSession[] found = FindObjectsByType<GameSession>();
            if (found.Length == 0)
            {
                return null;
            }

            for (int i = 1; i < found.Length; i++)
            {
                Debug.LogError(
                    $"{found[i].name}: a second GameSession. There is one session per machine (D51) " +
                    "and it carries the launch request and the loaded save across the scene change; " +
                    "two means callers disagree about both. Destroying this one and keeping " +
                    $"'{found[0].name}' — which of them survives is arbitrary, which is the point.",
                    found[i]);
                Destroy(found[i]);
            }

            return found[0];
        }


        public static GameSession FindOrCreate()
        {
            GameSession existing = Find();
            if (existing != null)
            {
                return existing;
            }

            var go = new GameObject("Game Session");
            DontDestroyOnLoad(go);
            return go.AddComponent<GameSession>();
        }

        /// <summary>Raised as this machine leaves for the match chosen above, by its own player or a host.</summary>
        public event Action Entering;

        public void EnterMatch()
        {
            Entering?.Invoke();
            SceneManager.LoadScene(NetSession.GameplayScene, LoadSceneMode.Single);
        }
    }
}
