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
using UnityEngine.SceneManagement;

namespace BattleBomb.Editor.Dev
{
    /// <summary>
    /// Dev only, in play mode: turns one of this machine's players into the hero of another element, or puts a plain knife that
    /// brings one of a cast's looks in both their hands, so every cast can be seen live; or grows the enemy
    /// nearest Player 1 a size; or starts the trial chapter, or the game as
    /// a new player meets it. The save files a character under its element, so from the first
    /// switch until play mode ends the run saves to a copy in memory and nothing reaches the real store. A guest draws
    /// what its host sends, so on a guest every item is off; an online host's guest still sees the hero the host picked.
    /// </summary>
    internal static class DevElementSwitch
    {
        private const string Menu = "BattleBomb/Dev/Element/";
        private const string Looks = "BattleBomb/Dev/Look/";
        private const string Growth = "BattleBomb/Dev/Grow the nearest enemy";
        private const string Newcomer = "BattleBomb/Dev/Start as a new player";
        private const string Summit = "BattleBomb/Dev/Take both players to level 99";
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

        [MenuItem(Looks + "1", true), MenuItem(Looks + "2", true), MenuItem(Looks + "3", true), MenuItem(Looks + "4", true), MenuItem(Looks + "5", true), MenuItem(Growth, true), MenuItem(Trial, true), MenuItem(Summit, true)]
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
                AssetDatabase.LoadAssetAtPath<ChapterDefinition>("Assets/_BattleBomb/Data/Chapters/Chapter1/Chapter1.asset"), 3, 0);
        }

        [MenuItem(Summit)]
        private static void ClimbToTheTop()
        {
            for (int seat = 0; seat < 2 && Local(seat) != null; seat++)
            {
                HoldTheSave();
                Local(seat).GetComponent<PlayerInventory>().Earn(1e12f);
            }
        }

        /// <summary>The title as somebody sees it who has never played, for the crawl and the prelude. The empty save is in memory only.</summary>
        [MenuItem(Newcomer)]
        private static void StartAsNewPlayer()
        {
            GameSession session = GameSession.Find();
            session.Store = _held = new MemorySaveStore();
            session.LoadFromStore();
            SceneManager.LoadScene("Frontend");
        }

        [MenuItem(Newcomer, true)]
        private static bool IsAtTitle() => EditorApplication.isPlaying && SceneManager.GetActiveScene().name == "Frontend" && GameSession.Find() != null;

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

        internal static void Wear(int seat, string element)
        {
            CharacterActor player = Local(seat);
            CharacterDefinition hero = AssetDatabase.FindAssets("t:" + nameof(CharacterDefinition))
                .Select(guid => AssetDatabase.LoadAssetAtPath<CharacterDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .FirstOrDefault(each => each.Magic != null && each.Magic.name == element);
            if (player == null || hero == null)
            {
                return;
            }

            HoldTheSave();
            SetDefinition.Invoke(player, new object[] { hero });
            Debug.Log($"Dev: Player {seat + 1} is now {hero.DisplayName}. Until play mode ends, this run saves to memory only.");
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

        internal static void HoldTheSave()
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
