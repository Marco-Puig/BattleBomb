using System.Linq;
using System.Reflection;
using BattleBomb.Core.Items;
using BattleBomb.Editor.Art;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.Platform;
using UnityEditor;
using UnityEngine;

namespace BattleBomb.Editor.Dev
{
    /// <summary>
    /// Dev only, in play mode: puts one of this machine's players in another element, or a plain knife that brings one of a
    /// cast's looks in both their hands, so every cast can be seen live with the roster's one character; or grows the enemy
    /// nearest Player 1 a size; or starts the trial chapter. The save files a character under its element, so from the first
    /// switch until play mode ends the run saves to a copy in memory and nothing reaches the real store. A guest draws
    /// what its host sends, so on a guest every item is off; an online host's guest still sees the host's own element.
    /// </summary>
    internal static class DevElementSwitch
    {
        private const string Menu = "BattleBomb/Dev/Element/";
        private const string Looks = "BattleBomb/Dev/Look/";
        private const string Growth = "BattleBomb/Dev/Grow the nearest enemy";
        private const string Trial = "BattleBomb/Dev/Fight the champion";

        private static readonly MethodInfo SetDefinition =
            typeof(CharacterActor).GetMethod("SetDefinition", BindingFlags.Instance | BindingFlags.NonPublic);

        private static ISaveStore _held;

        [MenuItem(Menu + "Player 1/Fire")]
        private static void OneFire() => Wear(0, "Fire");

        [MenuItem(Menu + "Player 1/Ice")]
        private static void OneIce() => Wear(0, "Ice");

        [MenuItem(Menu + "Player 1/Earth")]
        private static void OneEarth() => Wear(0, "Earth");

        [MenuItem(Menu + "Player 1/Air")]
        private static void OneAir() => Wear(0, "Air");

        [MenuItem(Menu + "Player 2/Fire")]
        private static void TwoFire() => Wear(1, "Fire");

        [MenuItem(Menu + "Player 2/Ice")]
        private static void TwoIce() => Wear(1, "Ice");

        [MenuItem(Menu + "Player 2/Earth")]
        private static void TwoEarth() => Wear(1, "Earth");

        [MenuItem(Menu + "Player 2/Air")]
        private static void TwoAir() => Wear(1, "Air");

        [MenuItem(Menu + "Player 1/Fire", true)]
        [MenuItem(Menu + "Player 1/Ice", true)]
        [MenuItem(Menu + "Player 1/Earth", true)]
        [MenuItem(Menu + "Player 1/Air", true)]
        private static bool OneCanSwitch() => Local(0) != null;

        [MenuItem(Menu + "Player 2/Fire", true)]
        [MenuItem(Menu + "Player 2/Ice", true)]
        [MenuItem(Menu + "Player 2/Earth", true)]
        [MenuItem(Menu + "Player 2/Air", true)]
        private static bool TwoCanSwitch() => Local(1) != null;

        [MenuItem(Looks + "1")] private static void LookOne() => Arm(1);
        [MenuItem(Looks + "2")] private static void LookTwo() => Arm(2);
        [MenuItem(Looks + "3")] private static void LookThree() => Arm(3);
        [MenuItem(Looks + "4")] private static void LookFour() => Arm(4);
        [MenuItem(Looks + "5")] private static void LookFive() => Arm(5);

        [MenuItem(Looks + "1", true), MenuItem(Looks + "2", true), MenuItem(Looks + "3", true), MenuItem(Looks + "4", true), MenuItem(Looks + "5", true), MenuItem(Growth, true), MenuItem(Trial, true)]
        private static bool CanArm() => Local(0) != null;

        [MenuItem(Growth)]
        private static void GrowTheNearest()
        {
            Vector3 from = Local(0).Position;
            StageRunner stage = Object.FindAnyObjectByType<StageRunner>();
            EnemyActor grown = Object.FindObjectsByType<EnemyActor>().OrderBy(enemy => (enemy.Position - from).sqrMagnitude).FirstOrDefault(stage.Grow);
            Debug.Log(grown != null ? $"Dev: {grown.name} is growing." : "Dev: no enemy here can grow.");
        }

        [MenuItem(Trial)]
        private static void FightTheChampion()
        {
            HoldTheSave();
            Object.FindAnyObjectByType<StageRunner>().Launch(
                AssetDatabase.LoadAssetAtPath<ChapterDefinition>("Assets/_BattleBomb/Data/Chapters/Chapter1/Chapter1.asset"), 2, 0);
        }

        private static void Arm(int look)
        {
            QualityRank rank = CastFxBuilder.Looks[look - 1];
            for (int seat = 0; seat < 2 && Local(seat) != null; seat++)
            {
                HoldTheSave();
                PlayerInventory bag = Local(seat).GetComponent<PlayerInventory>();
                bag.Take(new ItemInstance(new ItemIdentity(7, "Hunting Knife", ItemSlot.Weapon, WeaponClass.Sword), rank, default, null, requiredLevel: 1));
                if (Local(seat).WeaponRank != rank)
                {
                    bag.RequestEquip(bag.Inventory.Items.Count - 1);
                }
            }

            Debug.Log($"Dev: casts now have look {look}, from a {rank} knife. Until play mode ends, this run saves to memory only.");
        }

        private static void Wear(int seat, string element)
        {
            CharacterActor player = Local(seat);
            ElementDefinition wanted = Element(element);
            if (player == null || wanted == null)
            {
                return;
            }

            HoldTheSave();
            var worn = (CharacterDefinition)new SerializedObject(player).FindProperty("_definition").objectReferenceValue;
            CharacterDefinition copy = Object.Instantiate(worn);
            var serialized = new SerializedObject(copy);
            serialized.FindProperty("_element").objectReferenceValue = wanted;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            SetDefinition.Invoke(player, new object[] { copy });
            Debug.Log($"Dev: Player {seat + 1} now casts {wanted.DisplayName}. Until play mode ends, this run saves to memory only.");
        }

        private static CharacterActor Local(int seat)
        {
            if (!EditorApplication.isPlaying)
            {
                return null;
            }

            foreach (SimulationDriver driver in Object.FindObjectsByType<SimulationDriver>(FindObjectsInactive.Exclude))
            {
                if (driver.IsReplica)
                {
                    continue;
                }

                foreach (CharacterActor player in driver.Characters.Ordered)
                {
                    if (player.PlayerId.Value == seat && driver.Players.IsLocal(player.PlayerId))
                    {
                        return player;
                    }
                }
            }

            return null;
        }

        private static ElementDefinition Element(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:" + nameof(ElementDefinition)))
            {
                var candidate = AssetDatabase.LoadAssetAtPath<ElementDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (candidate != null && candidate.name == name)
                {
                    return candidate;
                }
            }

            return null;
        }

        private static void HoldTheSave()
        {
            GameSession session = GameSession.Find();
            if (session == null || session.Store == null || session.Store == _held)
            {
                return;
            }

            var held = new MemorySaveStore();
            foreach (string name in session.Store.Names())
            {
                if (session.Store.TryRead(name, out string text))
                {
                    held.Write(name, text);
                }
            }

            session.Store = held;
            _held = held;
        }
    }
}
