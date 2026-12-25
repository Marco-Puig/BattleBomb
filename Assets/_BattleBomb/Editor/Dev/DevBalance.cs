using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Enemies;
using BattleBomb.Core.Items;
using BattleBomb.Core.Loot;
using BattleBomb.Core.Progression;
using BattleBomb.Core.Stats;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using UnityEditor;
using UnityEngine;

namespace BattleBomb.Editor.Dev
{
    /// <summary>
    /// Plays Chapter 1's data a thousand times over with the game's own rules for elites, drops, XP, gear and prices, and writes
    /// what came of it to <c>docs/BALANCE.md</c>. Nobody walks, dodges or misses in it, so its times are the least a fight can
    /// take. Its knight wears the better rank, whatever the item, puts points into strength and health by turns, and
    /// after each run sells the rest and spends it on upgrades, the weapon's until it takes no more, then the armour's.
    /// </summary>
    internal static class DevBalance
    {
        private const string Report = "docs/BALANCE.md";
        private const int Games = 1000;
        private const int MostRuns = 14;

        private sealed class Row
        {
            public float Level, Coins, Drops, Legendaries, Mythicals, TooHigh, Seconds, Weapon, Upgrade, Bought;
            public readonly float[] Kill = new float[3];
            public readonly float[] Falls = new float[2];
        }

        private static ItemSpec[] _items;
        private static ElementId[] _elements;
        private static QualityTable _table;
        private static DropWeights _weights;
        private static StageDefinition[] _stages;
        private static int _opening;
        private static EnemyDefinition[] _measured;
        private static StatTuning _tuning;
        private static CombatKit _kit;
        private static XpCurve _curve;

        [MenuItem("BattleBomb/Dev/Measure the balance")]
        internal static void Measure()
        {
            _items = All<ItemDefinition>().OrderBy(item => item.Id).Select(item => item.ToRuntime()).ToArray();
            _elements = All<ElementDefinition>().Select(element => element.Id).ToArray();
            _table = All<QualityLadder>().Single().ToTable();
            _weights = All<QualityLadder>().Single().ToWeights();
            ChapterDefinition chapter = All<ChapterDefinition>().Single(one => one.Id == "chapter-1");
            _stages = chapter.Stages.ToArray();
            _opening = chapter.ToRuntime().OpeningStages;
            _measured = new[] { "SlimeGrunt", "SlimeBrute", "Champion" }.Select(name => All<EnemyDefinition>().Single(enemy => enemy.name == name)).ToArray();
            CharacterDefinition hero = All<CharacterDefinition>().Single(one => one.name == "Ash");
            _tuning = hero.ToStatTuning();
            _kit = hero.CombatKitToRuntime();
            _curve = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_BattleBomb/Prefabs/Player.prefab").GetComponent<PlayerInventory>().Curve;

            var text = new StringBuilder("# Balance: what Chapter 1 pays and how hard it is\n\n"
                + $"Written by **BattleBomb > Dev > Measure the balance**: {Games} games, played from the data. Don't edit it by hand.\n"
                + "Nobody walks, dodges or misses in it, so the times are the least a fight can take. The knight wears the better rank,\n"
                + "puts points into strength and health by turns, and after each run sells everything else and buys upgrades: the weapon's damage until\n"
                + "it takes no more, then the armour's defence. The first run plays the opening; the game skips it once the chapter is beaten.\n");
            for (int players = 1; players <= 2; players++)
            {
                Play(players, text);
            }

            Prices(text);
            File.WriteAllText(Report, text.ToString());
            Debug.Log(text);
        }

        private static void Play(int players, StringBuilder text)
        {
            TierSpec[] tiers = new[] { "Normal", "Hard", "Nightmare" }.Select(name => All<TierDefinition>().Single(tier => tier.name == name).ToRuntime()).ToArray();
            var rows = Enumerable.Range(0, MostRuns).Select(_ => new Row()).ToArray();
            var stageLevels = new float[_stages.Length];
            float firstKill = 0f;
            var firstLegendary = new List<int>();
            var top = new List<int>();
            for (int game = 0; game < Games; game++)
            {
                RunSeeds seeds = RunSeeds.From((uint)game + 1);
                var loot = new DeterministicRandom(seeds.Loot);
                var spawn = new DeterministicRandom(seeds.Spawn);
                var sack = new Sack();
                Inventory[] bags = Enumerable.Range(0, players).Select(_ => new Inventory(sack)).ToArray();
                XpLedger ledger = XpLedger.Fresh;
                int turn = 0;
                int coins = 0;
                int legendary = MostRuns + 1;
                int full = MostRuns + 1;
                for (int run = 0; run < MostRuns; run++)
                {
                    Row row = rows[run];
                    TierSpec tier = tiers[Mathf.Min(run, 2)];
                    float tough = tier.HealthMultiplier * EnemyScaling.HealthFor(players);
                    StatSheet sheet = Sheet(bags[0], ledger);
                    for (int i = 0; i < _measured.Length; i++)
                    {
                        row.Kill[i] += Seconds(sheet, _measured[i].ToRuntime().MaxHealth * tough, players);
                    }

                    row.Falls[0] += Blows(sheet, _measured[0], tier);
                    row.Falls[1] += Blows(sheet, _measured[2], tier);

                    for (int s = run == 0 ? 0 : _opening; s < _stages.Length; s++)
                    {
                        StageSpec stage = _stages[s].ToRuntime();
                        EncounterInputs encounter = EncounterInputs.From(tier, stage);
                        GenerationContext Context(float quality) => new GenerationContext(quality, encounter.LevelStamp, _items, _table, _weights, _elements);
                        foreach (WaveSpec wave in stage.Arenas.SelectMany(arena => arena.Waves))
                        {
                            EnemyDefinition definition = _stages[s].EnemyAt(wave.EnemyIndex);
                            EnemySpec enemy = definition.ToRuntime();
                            for (int n = 0; n < wave.CountFor(players); n++)
                            {
                                bool isElite = false;
                                spawn = definition.Swallows ? spawn : EliteRules.Default.Roll(spawn, out isElite);
                                isElite |= n < wave.Elites;
                                float health = enemy.MaxHealth * tough * (isElite ? EliteRules.Default.HealthMultiplier : 1f);
                                for (EnemyDefinition piece = definition.SplitsInto, whole = definition; piece != null; whole = piece, piece = piece.SplitsInto)
                                {
                                    health += piece.ToRuntime().MaxHealth * tough * (whole == definition ? 2 : 4);
                                }

                                row.Seconds += Seconds(sheet, health, players);
                                bool isFirst = ledger.Equals(XpLedger.Fresh);
                                ledger = ledger.Earn(enemy.XpReward * tier.XpMultiplier, _curve);
                                firstKill += isFirst ? ledger.Level : 0f;

                                ItemInstance item = default;
                                if (definition.SignatureDrop != null)
                                {
                                    loot = ItemGenerator.Roll(loot, Context(encounter.LootProgress * encounter.LootDifficulty)
                                        .WithSignature(definition.SignatureDrop.Id, definition.SignatureFloor), out item);
                                }
                                else if (isElite)
                                {
                                    loot = loot.NextFloat(out float spread).NextIndex(4, out int slot);
                                    float quality = (DropRoll.SpreadMin + spread) * encounter.LootProgress * encounter.LootDifficulty * EliteRules.Default.QualityBonus;
                                    loot = ItemGenerator.Roll(loot, Context(quality).WithForcedSlot((ItemSlot)slot), out item);
                                }
                                else
                                {
                                    loot = DropRoll.Roll(loot, enemy.Rank, encounter.LootProgress, encounter.LootDifficulty, out DropDecision drop);
                                    if (drop.Dropped)
                                    {
                                        loot = ItemGenerator.Roll(loot, Context(drop.Quality), out item);
                                    }
                                }

                                if (item.IsEmpty || item.IsConsumable)
                                {
                                    continue;
                                }

                                row.Drops++;
                                row.TooHigh += item.RequiredLevel > ledger.Level ? 1 : 0;
                                row.Legendaries += item.Quality == QualityRank.Legendary ? 1 : 0;
                                row.Mythicals += item.Quality == QualityRank.Mythical ? 1 : 0;
                                if (item.Quality >= QualityRank.Legendary && definition.SignatureDrop == null)
                                {
                                    legendary = Mathf.Min(legendary, run + 1);
                                }

                                Inventory bag = bags[turn++ % players];
                                int place = bag.Loadout.WeakestPlace(item.Slot);
                                if (bag.Add(item, ledger.Level).Taken && item.Quality > bag.Loadout.Worn(item.Slot, place).Quality)
                                {
                                    bag.TryEquip(bag.Items.Count - 1, ledger.Level, place);
                                }
                            }
                        }

                        while (ledger.UnspentPoints > 0)
                        {
                            ledger = ledger.Spend(ledger.Allocations.Strength <= ledger.Allocations.Hp ? StatId.Strength : StatId.Hp);
                        }

                        stageLevels[s] += run == 0 ? ledger.Level : 0;
                    }

                    ItemInstance weapon = bags[0].Loadout.Weapon;
                    row.Weapon += weapon.IsEmpty ? 0 : (int)weapon.Quality;
                    for (int spent = 0; spent < weapon.UpgradeCapacity; spent++)
                    {
                        row.Upgrade += PriceBook.Default.UpgradeCost(weapon.Quality, weapon.RequiredLevel, weapon.UpgradeCapacity, spent);
                    }

                    for (int i = sack.Items.Count - 1; i >= 0; i--)
                    {
                        int paid = bags[0].Sell(i);
                        row.Coins += paid;
                        coins += paid;
                    }

                    row.Bought += Spend(bags, ref coins);

                    row.Level += ledger.Level;
                    full = ledger.Level >= _curve.MaxLevel ? Mathf.Min(full, run + 1) : full;
                }

                firstLegendary.Add(legendary);
                top.Add(full);
            }

            text.Append($"\n## {(players == 1 ? "Alone" : "Two players")}\n\n");
            text.Append($"Level after the first enemy {firstKill / Games:0}, then after each stage of the first run: {string.Join(", ", stageLevels.Select(level => $"{level / Games:0}"))}. ");
            text.Append($"Level {_curve.MaxLevel} comes in run {Middle(top)}. Half the games have found a Legendary that is not the boss's by run {Middle(firstLegendary)}.\n\n");
            text.Append("| Run | Tier | Level after | Gear found | Legendary | Mythical | Too high to wear | Money | Maxing the weapon costs | Upgrades bought | Weapon's rank |"
                + " Small slime | Large slime | Champion | Small's hits to fall | Champion's | All fights |\n");
            text.Append("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|\n");
            for (int run = 0; run < 7; run++)
            {
                Row row = rows[run];
                string Of(float sum, string format = "0") => (sum / Games).ToString(format);
                text.Append($"| {run + 1} | {tiers[Mathf.Min(run, 2)].Name} | {Of(row.Level)} | {Of(row.Drops)} | {Of(row.Legendaries, "0.0")} | {Of(row.Mythicals, "0.0")}"
                    + $" | {Of(row.TooHigh, "0.0")} | {Of(row.Coins)} | {Of(row.Upgrade)} | {Of(row.Bought, "0.0")} | {Of(row.Weapon, "0.0")} | {Of(row.Kill[0], "0.0")} s | {Of(row.Kill[1], "0.0")} s"
                    + $" | {Of(row.Kill[2], "0")} s | {Of(row.Falls[0])} | {Of(row.Falls[1])} | {Of(row.Seconds / 60f, "0.0")} min |\n");
            }
        }

        /// <summary>One piece after another, the weapons first: a piece that costs more than there is waits for the next run's coins.</summary>
        private static int Spend(Inventory[] bags, ref int coins)
        {
            int bought = 0;
            foreach (ItemSlot slot in new[] { ItemSlot.Weapon, ItemSlot.Chest, ItemSlot.Helmet, ItemSlot.Boots })
            {
                foreach (Inventory bag in bags)
                {
                    while (ItemUpgrade.CanUpgrade(bag.Loadout.Worn(slot)))
                    {
                        int price = PriceBook.Default.UpgradeCost(bag.Loadout.Worn(slot));
                        if (price > coins || !bag.TryUpgradeWorn(slot, 0, UpgradeTarget.Core(slot == ItemSlot.Weapon ? CoreStatId.WeaponDamage : CoreStatId.Defence)))
                        {
                            return bought;
                        }

                        coins -= price;
                        bought++;
                    }
                }
            }

            return bought;
        }

        private static void Prices(StringBuilder text)
        {
            float Pays(int from) => _stages.Skip(from).Sum(stage => stage.ToRuntime().Arenas.Sum(arena => arena.Waves.Sum(wave => wave.Count * stage.EnemyAt(wave.EnemyIndex).ToRuntime().XpReward)));
            float run = Pays(0);
            float nightmare = Pays(_opening) * All<TierDefinition>().Single(tier => tier.name == "Nightmare").ToRuntime().XpMultiplier;
            float Cycle(int prestige) => Enumerable.Range(1, _curve.MaxLevel - 1).Sum(level => _curve.XpToNext(level, prestige));
            text.Append($"\n## Experience\n\nThe chapter pays {run:0} XP on Normal. D24's base for it is {run / 70000f:0.00}; the game's is {_curve.BaseXp:0.00}, exponent {_curve.LevelExponent}.\n\n");
            text.Append("| Prestige | " + string.Join(" | ", Enumerable.Range(1, 10)) + " |\n|" + string.Concat(Enumerable.Repeat("---|", 11)) + "\n");
            text.Append("| Nightmare runs it costs | " + string.Join(" | ", Enumerable.Range(0, 10).Select(prestige => $"{Cycle(prestige) / nightmare:0.0}")) + " |\n");
        }

        private static StatSheet Sheet(Inventory bag, in XpLedger ledger)
        {
            var gear = new List<GearContribution>();
            bag.Loadout.CollectContributions(gear);
            return StatSheet.Build(ledger.Allocations, _tuning, gear);
        }

        /// <summary>The light chain with its heavy ender, over and over, each player on their own.</summary>
        private static float Seconds(in StatSheet sheet, float health, int players)
        {
            CombatKit kit = _kit.ScaledBySwingSpeed(sheet.SwingSpeedMultiplier);
            float power = sheet.WeaponDamage / _tuning.UnarmedDamage * (1f + sheet.CritChance * (sheet.CritDamageMultiplier - 1f)) * players;
            int steps = 0;
            for (int i = 0; health > 0f; i++)
            {
                ComboStep step = kit.StepAt(i % kit.ChainLength);
                AttackTuning blow = step.HasHeavy ? step.OnHeavy : step.OnLight;
                health -= blow.Damage * power;
                steps += blow.StartupSteps + blow.ActiveSteps + (health > 0f ? blow.RecoverySteps : 0);
            }

            return steps / 60f;
        }

        private static float Blows(in StatSheet sheet, EnemyDefinition enemy, in TierSpec tier) =>
            sheet.MaxHealth / (enemy.ToRuntime().Tuning.Attacks.Max(blow => blow.Damage) * tier.DamageMultiplier * (1f - sheet.Defence));

        private static string Middle(List<int> runs)
        {
            int middle = runs.OrderBy(run => run).ElementAt(runs.Count / 2);
            return middle > MostRuns ? $"{MostRuns} or later" : middle.ToString();
        }

        private static IEnumerable<T> All<T>() where T : Object =>
            AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { "Assets/_BattleBomb" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<T>);
    }
}
