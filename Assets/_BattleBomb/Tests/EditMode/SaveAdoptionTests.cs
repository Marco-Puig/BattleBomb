using BattleBomb.Core.Chapters;
using BattleBomb.Core.Items;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Session;
using BattleBomb.Platform;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>The first time a platform identity names the save (Task 109), the machine's old save comes with it.</summary>
    public sealed class SaveAdoptionTests
    {
        private GameObject _go;

        [SetUp]
        public void Make()
        {
            PlatformRegistry.ResetForTests();
            _go = new GameObject("SaveAdoptionTests");
        }

        [TearDown]
        public void Clean()
        {
            Object.DestroyImmediate(_go);
            PlatformRegistry.ResetForTests();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Signing_in_the_first_time_copies_the_local_save_under_the_new_name(bool isAfterTheGame)
        {
            var store = new MemorySaveStore();
            store.Write("local", "{\"old\":true}");
            bool isOpen = !isAfterTheGame;
            PlatformRegistry.Register(() => new PlatformRegistryTests.FakePlatform(isOpen, store, "76561190000000001"));

            GameSession session = _go.AddComponent<GameSession>();
            session.LoadFromStore();
            if (isAfterTheGame)
            {
                Assert.That((session.HasNewIdentity(), session.SaveName), Is.EqualTo((false, "local")));
                isOpen = true;
                Assert.That(session.HasNewIdentity(), Is.True, "Steam opened after the game is never found.");
                session.LoadFromStore();
            }

            Assert.That(session.HasNewIdentity(), Is.False, "It would read the save again for ever.");
            Assert.That(session.SaveName, Is.EqualTo("76561190000000001"));
            Assert.That(store.TryRead("76561190000000001", out string adopted), Is.True, "The old save was left behind.");
            Assert.That(adopted, Is.EqualTo("{\"old\":true}"));
            Assert.That(store.Exists("local"), Is.True, "A copy, never a move: the old file stays as it was.");
        }

        [Test]
        public void A_save_already_under_the_platform_name_is_never_overwritten()
        {
            var store = new MemorySaveStore();
            store.Write("local", "{\"old\":true}");
            store.Write("76561190000000001", "{\"mine\":true}");
            PlatformRegistry.Register(() => new PlatformRegistryTests.FakePlatform(true, store, "76561190000000001"));

            GameSession session = _go.AddComponent<GameSession>();
            session.LoadFromStore();

            store.TryRead("76561190000000001", out string kept);
            Assert.That(kept, Is.EqualTo("{\"mine\":true}"));
        }

        [Test]
        public void A_save_this_build_cannot_read_opens_its_game_to_nobody()
        {
            var store = new MemorySaveStore();
            store.Write("local", SaveCodec.Encode(SaveGame.Fresh().WithVersion(SaveCodec.CurrentVersion + 1)));
            GameSession session = _go.AddComponent<GameSession>();
            session.Store = store;
            session.LoadFromStore();

            Assert.That(session.ClosedToFriends, Is.True, "It may say closed, and nobody could tell.");
        }

        [Test]
        public void A_save_that_is_held_is_never_no_save_and_a_damaged_one_gives_the_one_before_it()
        {
            var store = new MemorySaveStore();
            string good = SaveCodec.Encode(SaveGame.Fresh());
            store.Write("local", good);
            store.Write(LocalSettings.FileName, "mine");
            GameSession session = _go.AddComponent<GameSession>();
            session.Store = store;

            store.IsHeld = true;
            session.LoadFromStore();
            Assert.That((session.LoadOutcome, session.LoadedCleanly, session.ClosedToFriends), Is.EqualTo((SaveLoadReason.Unreadable, false, true)));
            session.KeepSettings();
            store.IsHeld = false;
            session.KeepSettings();
            store.TryRead(LocalSettings.FileName, out string settings);
            Assert.That(settings, Is.EqualTo("mine"), "Settings nobody could read were written over.");

            session.LoadFromStore();
            Assert.That((session.LoadedCleanly, session.OpenedPrevious, session.LoadedSave != null), Is.EqualTo((true, false, true)));

            var further = new StoryProgress();
            further.SetResume("c1", 2, 1);
            store.IsHeld = true;
            Assert.That(session.Keep(SaveMapper.Capture(new Sack(), Wallet.Empty, new CharacterState[0], further)), Is.False);
            session.LoadFromStore();
            Assert.That((session.IsUnwritten, session.LoadedCleanly, session.Progress.ResumeStageIndex), Is.EqualTo((true, true, 2)), "The older file was read over a save the disk refused.");
            store.IsHeld = false;
            session.LoadFromStore();
            store.TryRead("local", out string late);
            Assert.That((session.IsUnwritten, session.Progress.ResumeStageIndex, SaveCodec.Decode(late).Save.Story.ResumeStageIndex), Is.EqualTo((false, 2, 2)));
            store.Write("local", "cut sho");
            session.LoadFromStore();
            Assert.That((session.LoadedCleanly, session.OpenedPrevious, session.LoadedSave != null), Is.EqualTo((true, true, true)));
            store.Write("local", "cut sho");
            session.LoadFromStore();
            Assert.That((session.LoadOutcome, session.LoadedSave), Is.EqualTo((SaveLoadReason.Corrupt, (SaveGame)null)));
        }
    }
}
