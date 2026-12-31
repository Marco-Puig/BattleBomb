using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BattleBomb.Core.Items;
using BattleBomb.Core.Saves;
using NUnit.Framework;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>D52: versioned, conservative. Older migrates forward; newer refuses; garbage refuses.</summary>
    public sealed class SaveCodecTests
    {
        [Test]
        public void A_fresh_save_round_trips_through_text()
        {
            SaveGame save = SaveGame.Fresh();

            string text = SaveCodec.Encode(save);
            SaveLoad load = SaveCodec.Decode(text);

            Assert.That(load.Ok, Is.True, load.Reason.ToString());
            Assert.That(load.Save.Version, Is.EqualTo(SaveCodec.CurrentVersion));
            Assert.That(load.Save.Coins, Is.Zero);
            Assert.That(load.Save.Characters.Length, Is.Zero);
        }

        [Test]
        public void The_envelope_carries_the_current_version()
        {
            string text = SaveCodec.Encode(SaveGame.Fresh());

            Assert.That(text, Does.Contain("\"_version\":" + SaveCodec.CurrentVersion)
                .Or.Contain("\"_version\": " + SaveCodec.CurrentVersion));
        }

        [Test]
        public void A_save_from_the_future_refuses_to_load_rather_than_corrupt()
        {
            string text = SaveCodec.Encode(SaveGame.Fresh())
                .Replace("\"_version\":" + SaveCodec.CurrentVersion, "\"_version\":" + (SaveCodec.CurrentVersion + 1))
                .Replace("\"_version\": " + SaveCodec.CurrentVersion, "\"_version\": " + (SaveCodec.CurrentVersion + 1));

            SaveLoad load = SaveCodec.Decode(text);

            Assert.That(load.Ok, Is.False);
            Assert.That(load.Reason, Is.EqualTo(SaveLoadReason.NewerVersion));
        }

        [Test]
        public void An_unversioned_save_migrates_forward_to_the_current_shape()
        {
            // Version 0: the field is absent entirely, which JsonUtility reads as zero.
            const string text = "{\"_coins\":42}";

            SaveLoad load = SaveCodec.Decode(text);

            Assert.That(load.Ok, Is.True, load.Reason.ToString());
            Assert.That(load.Save.Version, Is.EqualTo(SaveCodec.CurrentVersion));
            Assert.That(load.Save.Coins, Is.EqualTo(42));
            Assert.That(load.Save.Characters, Is.Not.Null, "Migration fills the arrays the old shape lacked.");
            Assert.That(load.Save.Story, Is.Not.Null);
        }

        /// <summary>One made-up save for each version there has been, holding only what that version knew. A new version needs its file.</summary>
        [Test]
        public void A_save_of_every_version_opens_with_everything_in_it([NUnit.Framework.Range(0, SaveCodec.CurrentVersion)] int version)
        {
            string text = File.ReadAllText($"{Application.dataPath}/_BattleBomb/Tests/EditMode/Saves/version-{version}.json");
            SaveLoad load = SaveCodec.Decode(text);
            Assert.That((load.Ok, load.Save.Version), Is.EqualTo((true, SaveCodec.CurrentVersion)));

            string now = SaveCodec.Encode(load.Save);
            Assert.That(Names(text).Except(Names(now)), Is.Empty, "A field has a new name, so what older saves hold under the old one is lost.");
            string Unmoved(string save) => Regex.Replace(save, "\"(_version|_quality|_resumeStageIndex)\":\\d+", string.Empty);
            Assert.That(Unmoved(now), Is.EqualTo(Unmoved(JsonUtility.ToJson(JsonUtility.FromJson<SaveGame>(text)))), "Opening it changed something no step is meant to.");

            ItemSave[] gear = load.Save.Sack.Select(stack => stack.Item).Concat(load.Save.Characters.SelectMany(hero => hero.Worn.Select(worn => worn.Item).Concat(hero.Kept)))
                .Where(item => item.Slot != (int)ItemSlot.Consumable).ToArray();
            Assert.That(gear.Select(item => ((QualityRank)item.Quality).ToString()), Is.EqualTo(gear.Select(item => item.Name.Split(' ')[0])), "D33's ladder moved under it.");
            Assert.That((gear.Length, load.Save.Story.ResumeStageIndex, load.Save.Coins), Is.EqualTo((version < 4 ? 9 : 10, 2, 1234)));
        }

        private static IEnumerable<string> Names(string save) => Regex.Matches(save, "\"_\\w+\":").Select(match => match.Value).Distinct();

        [Test]
        public void A_run_saved_before_the_prelude_or_its_arrival_goes_on_where_it_was()
        {
            foreach ((string chapter, int now) in new[] { ("chapter-1", 2), ("another", 1) })
            {
                SaveLoad load = SaveCodec.Decode("{\"_version\":2,\"_story\":" + JsonUtility.ToJson(new StoryProgressSave(null, chapter, 1, 0)) + "}");
                Assert.That((load.Save.Story.ResumeStageIndex, load.Save.Story.ResumeCheckpointArena), Is.EqualTo((now, 0)), chapter);
            }

            foreach ((string chapter, int stage, int room, int now) in new[] { ("chapter-1", 0, -1, -1), ("chapter-1", 0, 0, 1), ("chapter-1", 0, 1, 2), ("chapter-1", 1, 0, 0), ("another", 0, 0, 0) })
            {
                StoryProgressSave story = SaveCodec.Decode("{\"_version\":4,\"_story\":" + JsonUtility.ToJson(new StoryProgressSave(null, chapter, stage, room, 3, 1)) + "}").Save.Story;
                Assert.That((story.ResumeStageIndex, story.ResumeCheckpointArena, story.ResumeTierIndex, story.ResumeTwist), Is.EqualTo((stage, now, 3, 1)), $"{chapter}, stage {stage}, room {room}");
            }
        }

        [Test]
        public void Garbage_is_refused_with_a_reason()
        {
            Assert.That(SaveCodec.Decode("not json at all {{{").Reason, Is.EqualTo(SaveLoadReason.Corrupt));
            Assert.That(SaveCodec.Decode(string.Empty).Reason, Is.EqualTo(SaveLoadReason.Corrupt));
            Assert.That(SaveCodec.Decode(null).Reason, Is.EqualTo(SaveLoadReason.Corrupt));
        }

        [Test]
        public void A_well_formed_but_contentless_payload_loads_as_an_empty_save()
        {
            // Known limitation, deliberately kept (D52): "{}" is well-formed JSON, so
            // it decodes Ok as an empty save indistinguishable from a fresh game. The realistic
            // ways a save actually gets damaged already come back malformed and Corrupt (see
            // Garbage_is_refused_with_a_reason), and FileSaveStore's atomic swap closes the
            // crash window that could produce a half-written file. Telling "truncated down to
            // nothing" apart from "genuinely new" would need a checksum over the payload, which
            // the save does not carry — it would cost hand-editing saves during development for a
            // threat this project does not yet have. If that judgement turns out wrong, this is
            // the test to change.
            SaveLoad load = SaveCodec.Decode("{}");

            Assert.That(load.Ok, Is.True);
            Assert.That(load.Save.Coins, Is.Zero);
            Assert.That(load.Save.Characters.Length, Is.Zero);
        }

        [Test]
        public void Whether_the_game_is_open_to_friends_survives_a_save_and_an_old_save_reads_open()
        {
            SaveGame closed = SaveGame.Fresh().WithClosedToFriends(true);

            Assert.That(SaveCodec.Decode(SaveCodec.Encode(closed)).Save.ClosedToFriends, Is.True);
            Assert.That(SaveCodec.Decode(SaveCodec.Encode(SaveGame.Fresh())).Save.ClosedToFriends, Is.False,
                "D59: a save that never said reads as open.");
            for (int version = 0; version < SaveCodec.CurrentVersion; version++)
            {
                Assert.That(SaveCodec.Decode(SaveCodec.Encode(closed.WithVersion(version))).Save.ClosedToFriends, Is.True, $"The step from version {version} dropped the setting.");
            }
        }
    }
}
