using System.Collections.Generic;
using System.Linq;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Session;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace BattleBomb.Tests.EditMode.Acceptance
{
    /// <summary>
    /// Two players in the scene, in their seats.
    /// </summary>
    public sealed class PlayersInSceneAcceptanceTests
    {
        private Scene _scene;
        private bool _openedByTest;

        [OneTimeSetUp]
        public void OpenScene() =>
            _scene = AcceptanceFixture.OpenForInspection(AcceptanceFixture.GameplayScenePath, out _openedByTest);

        [OneTimeTearDown]
        public void CloseScene() => AcceptanceFixture.CloseAfterInspection(_scene, _openedByTest);

        [Test]
        public void Two_players_are_present_and_both_come_from_the_prefab()
        {
            List<InputSystemCommandSource> sources = AcceptanceFixture.FindAll<InputSystemCommandSource>(_scene);

            Assert.That(sources.Count, Is.EqualTo(2),
                $"Expected two players in the scene, found {sources.Count}. Co-op is the frame (pillar 4) " +
                "— one player proves nothing about the two-player path.");

            foreach (InputSystemCommandSource source in sources)
            {
                string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(source.gameObject);
                Assert.That(path, Is.EqualTo(AcceptanceFixture.PlayerPrefabPath),
                    $"'{source.name}' is not an instance of the player prefab. Hand-built copies drift " +
                    "from the prefab the moment either changes.");
            }
        }

        [Test]
        public void The_players_sit_in_seats_zero_and_one_in_the_binders_order()
        {
            SessionBinder binder = AcceptanceFixture.FindAll<SessionBinder>(_scene).Single();
            SerializedProperty players = new SerializedObject(binder).FindProperty("_players");
            Assert.That(players.arraySize, Is.EqualTo(2));

            for (int i = 0; i < players.arraySize; i++)
            {
                var actor = (Component)players.GetArrayElementAtIndex(i).objectReferenceValue;
                var source = actor.GetComponent<InputSystemCommandSource>();
                Assert.That(source.PlayerId.Value, Is.EqualTo(i),
                    $"The binder's slot {i} must be seat {i}. The id used to come from " +
                    "PlayerInput.playerIndex, which Unity allocates across every PlayerInput alive — " +
                    "a solo player could come out labelled P2.");
            }
        }
    }
}
