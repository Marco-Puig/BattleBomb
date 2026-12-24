using System;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Feel;
using BattleBomb.Gameplay.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace BattleBomb.Tests.EditMode
{
    public sealed class SoundTests
    {
        /// <summary>The empty ones are allowed, and written in the test's output.</summary>
        [Test]
        public void Every_sound_has_one_slot_and_one_that_plays_is_heard_at_once()
        {
            var library = Resources.Load<SoundLibrary>(nameof(SoundLibrary));
            IEnumerable<SoundId> all = Enum.GetValues(typeof(SoundId)).Cast<SoundId>().Where(id => id != SoundId.None);
            Assert.That(library.Slots.Select(slot => slot.Id), Is.EquivalentTo(all));
            Assert.That(library.Slots.Where(slot => slot.Id.ToString().StartsWith("Music") != (slot.Bus == SoundBus.Music)), Is.Empty);
            foreach (SoundBus bus in Enum.GetValues(typeof(SoundBus)))
            {
                Assert.That(library.GroupOf(bus).name, Is.EqualTo(bus.ToString()));
                Assert.That(library.Mixer.GetFloat(bus.ToString(), out _), Is.True, $"The mixer does not expose {bus}.");
            }

            SoundSlot[] full = library.Slots.Where(slot => slot.Plays != null).ToArray();
            Assert.That(full.Where(slot => slot.Volume <= 0f || slot.Most <= 0).Select(slot => slot.Id), Is.Empty, "These can never be heard.");
            string[] paths = full.Select(slot => AssetDatabase.GetAssetPath(slot.Plays)).ToArray();
            foreach (string path in AssetDatabase.GetDependencies(paths).Where(path => AssetDatabase.GetMainAssetTypeAtPath(path) == typeof(AudioClip)))
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                var samples = new float[clip.samples * clip.channels];
                clip.GetData(samples, 0);
                float loudest = samples.Max(Mathf.Abs);
                int first = Array.FindIndex(samples, one => Mathf.Abs(one) > loudest * 0.05f) / clip.channels;
                Assert.That(first / (float)clip.frequency, Is.LessThan(0.01f), $"{clip.name} starts with silence.");
            }

            TestContext.WriteLine("Silent: " + string.Join(", ", library.Slots.Where(slot => slot.Plays == null).Select(slot => slot.Id)));
        }

        /// <summary>Forty at once are as many as the slot has room for, and those the loudest.</summary>
        [Test]
        public void A_crowd_is_cut_to_the_loudest_and_the_nearest_are_louder()
        {
            var playing = new List<float>();
            foreach (float loudness in Enumerable.Range(0, 40).Select(i => (i * 7 % 40) / 40f))
            {
                int room = SoundMix.RoomFor(loudness, playing, 3);
                if (room == playing.Count)
                {
                    playing.Add(loudness);
                }
                else if (room >= 0)
                {
                    playing[room] = loudness;
                }
            }

            Assert.That(playing, Is.EquivalentTo(new[] { 39 / 40f, 38 / 40f, 37 / 40f }));
            Assert.That(SoundMix.RoomFor(0.5f, new[] { 0.5f }, 1), Is.EqualTo(-1), "One as loud cut the first off.");
            Assert.That(new[] { 0f, 0.5f, 1f, 2f, 3f }.Select(SoundMix.LoudnessAt), Is.Ordered.Descending);
            Assert.That((SoundMix.LoudnessAt(0f), SoundMix.LoudnessAt(-3f), SoundMix.PanAt(-1f) < 0f), Is.EqualTo((1f, 0f, true)));
            Assert.That((SoundMix.Decibels(100), SoundMix.Decibels(0)), Is.EqualTo((0f, -80f)));
        }
    }
}
