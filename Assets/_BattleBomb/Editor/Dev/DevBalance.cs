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
        private const int Climbers = 100;
        private static readonly ItemSlot[] Keeps = { ItemSlot.Helmet, ItemSlot.Chest, ItemSlot.Weapon };

        private sealed class Row
        {
            public float Level, Coins, Drops, Legendaries, Mythicals, TooHigh, Seconds, Weapon, Upgrade, Bought;
            public readonly float[] Kill = new float[3];
            public readonly float[] Falls = new float[2];
        }

        /// <summary>One save, played from its first enemy on.</summary>
        private sealed class Game
        {
            public readonly Sack Sack = new Sack();
            public readonly Inventory[] Bags;
            public DeterministicRandom Loot, Spawn;
            public XpLedger Ledger = XpLedger.Fresh;
            public int Turn, Coins, FirstKill;
            public bool HasLegendary;

            public Game(int number, int players)
            {
                RunSeeds seeds = RunSeeds.From((uint)number + 1);
                Loot = new DeterministicRandom(seeds.Loot);
                Spawn = new DeterministicRandom(seeds.Spawn);
                Bags = Enumerable.Range(0, players).Select(_ => new Inventory(Sack)).ToArray();
            }
        }

        private static ItemSpec[] _items;
        private static ElementId[] _elements;
        private static QualityTable _table;
        private static DropWeights _weights;
        private static StageDefinition[] _stages;
        private static TierSpec[] _tiers;
        private static int _opening;
        private static bool _paysEach;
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
            _paysEach = chapter.PaysEach;
            _tiers = TierSpec.Defaults.Select(row => All<TierDefinition>().Single(tier => tier.name == row.Name).ToRuntime()).ToArray();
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

            Climbs(text);
            Prices(text);
            File.WriteAllText(Report, text.ToString());
            Debug.Log(text);
        }

        private static void Play(int players, StringBuilder text)
        {
            var rows = Enumerable.Range(0, MostRuns).Select(_ => new Row()).ToArray();
            var stageLevels = new float[_stages.Length];
            float firstKill = 0f;
            var firstLegendary = new List<int>();
            var top = new List<int>();
            for (int game = 0; game < Games; game++)
            {
                var save = new Game(game, players);
                int legendary = MostRuns + 1;
                int full = MostRuns + 1;
                for (int run = 0; run < MostRuns; run++)
                {
                    Row row = rows[run];
                    TierSpec tier = _tiers[Mathf.Min(run, _tiers.Length - 1)];
                    float tough = tier.HealthMultiplier * EnemyScaling.HealthFor(players);
                    StatSheet sheet = Sheet(save.Bags[0], save.Ledger);
                    for (int i = 0; i < _measured.Length; i++)
                    {
                        row.Kill[i] += Seconds(sheet, _measured[i].ToRuntime().MaxHealth * tough, players);
                    }

                    row.Falls[0] += Blows(sheet, _measured[0], tier);
                    row.Falls[1] += Blows(sheet, _measured[2], tier);

                    for (int s = run == 0 ? 0 : _opening; s < _stages.Length; s++)
                    {
                        PlayStage(save, s, tier, sheet, row);
                        legendary = save.HasLegendary ? Mathf.Min(legendary, run + 1) : legendary;
                        stageLevels[s] += run == 0 ? save.Ledger.Level : 0;
                    }

                    ItemInstance weapon = save.Bags[0].Loadout.Weapon;
                    row.Weapon += weapon.IsEmpty ? 0 : (int)weapon.Quality;
                    for (int spent = 0; spent < weapon.UpgradeCapacity; spent++)
                    {
                        row.Upgrade += PriceBook.Default.UpgradeCost(weapon.Quality, weapon.RequiredLevel, weapon.UpgradeCapacity, spent);
                    }

                    Trade(save, row);
                    row.Level += save.Ledger.Level;
                    full = save.Ledger.Level >= _curve.MaxLevel ? Mathf.Min(full, run + 1) : full;
                }

                firstKill += save.FirstKill;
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
                text.Append($"| {run + 1} | {_tiers[Mathf.Min(run, _tiers.Length - 1)].Name} | {Of(row.Level)} | {Of(row.Drops)} | {Of(row.Legendaries, "0.0")} | {Of(row.Mythicals, "0.0")}"
                    + $" | {Of(row.TooHigh, "0.0")} | {Of(row.Coins)} | {Of(row.Upgrade)} | {Of(row.Bought, "0.0")} | {Of(row.Weapon, "0.0")} | {Of(row.Kill[0], "0.0")} s | {Of(row.Kill[1], "0.0")} s"
                    + $" | {Of(row.Kill[2], "0")} s | {Of(row.Falls[0])} | {Of(row.Falls[1])} | {Of(row.Seconds / 60f, "0.0")} min |\n");
            }
        }

        private static void PlayStage(Game save, int s, in TierSpec tier, in StatSheet sheet, Row row)
        {
            StageSpec stage = _stages[s].ToRuntime(tier);
            float tough = tier.HealthMultiplier * EnemyScaling.HealthFor(save.Bags.Length);
            EncounterInputs encounter = EncounterInputs.From(tier, stage);
            GenerationContext Context(float quality) => new GenerationContext(quality, encounter.LevelStamp, _items, _table, _weights, _elements);
            foreach (WaveSpec wave in stage.Arenas.SelectMany(arena => arena.Waves))
            {
                EnemyDefinition definition = _stages[s].EnemyAt(wave.EnemyIndex);
                EnemySpec enemy = definition.ToRuntime();
                for (int n = 0; n < wave.CountFor(save.Bags.Length); n++)
                {
                    bool isElite = false;
                    save.Spawn = definition.Swallows || wave.Elites < 0 ? save.Spawn : EliteRules.Default.Roll(save.Spawn, out isElite);
                    isElite |= n < wave.Elites;
                    float health = enemy.MaxHealth * tough * (isElite ? EliteRules.Default.HealthMultiplier : 1f);
                    for (EnemyDefinition piece = definition.SplitsInto, whole = definition; piece != null; whole = piece, piece = piece.SplitsInto)
                    {
                        health += piece.ToRuntime().MaxHealth * tough * (whole == definition ? 2 : 4);
                    }

                    row.Seconds += Seconds(sheet, health, save.Bags.Length);
                    bool isFirst = save.FirstKill == 0;
                    save.Ledger = save.Ledger.Earn(enemy.XpReward * tier.XpMultiplier, _curve);
                    save.FirstKill = isFirst ? save.Ledger.Level : save.FirstKill;

                    int slot = -1;
                    for (int piece = _paysEach && (isElite || definition.SignatureDrop != null) ? save.Bags.Length : 1; piece > 0; piece--)
                    {
                        Drop(save, definition, enemy.Rank, encounter, Context, isElite, ref slot, row);
                    }
                }
            }

            Spend(save);
        }

        private static void Drop(Game save, EnemyDefinition definition, int rank, in EncounterInputs encounter,
            System.Func<float, GenerationContext> context, bool isElite, ref int slot, Row row)
        {
            ItemInstance item = default;
            if (definition.SignatureDrop != null)
            {
                save.Loot = ItemGenerator.Roll(save.Loot, context(encounter.LootProgress * encounter.LootDifficulty)
                    .WithSignature(definition.SignatureDrop.Id, definition.SignatureFloor), out item);
            }
            else if (isElite)
            {
                save.Loot = save.Loot.NextFloat(out float spread);
                save.Loot = slot < 0 ? save.Loot.NextIndex(4, out slot) : save.Loot;
                float quality = (DropRoll.SpreadMin + spread) * encounter.LootProgress * encounter.LootDifficulty * EliteRules.Default.QualityBonus;
                save.Loot = ItemGenerator.Roll(save.Loot, context(quality).WithForcedSlot((ItemSlot)slot), out item);
            }
            else
            {
                save.Loot = DropRoll.Roll(save.Loot, rank, encounter.LootProgress, encounter.LootDifficulty, out DropDecision drop);
                if (drop.Dropped)
                {
                    save.Loot = ItemGenerator.Roll(save.Loot, context(drop.Quality), out item);
                }
            }

            if (item.IsEmpty || item.IsConsumable)
            {
                return;
            }

            row.Drops++;
            row.TooHigh += item.RequiredLevel > save.Ledger.Level ? 1 : 0;
            row.Legendaries += item.Quality == QualityRank.Legendary ? 1 : 0;
            row.Mythicals += item.Quality == QualityRank.Mythical ? 1 : 0;
            if (item.Quality >= QualityRank.Legendary && definition.SignatureDrop == null)
            {
                save.HasLegendary = true;
            }

            Inventory bag = save.Bags[save.Turn++ % save.Bags.Length];
            int place = bag.Loadout.WeakestPlace(item.Slot);
            if (bag.Add(item, save.Ledger.Level).Taken && item.Quality > bag.Loadout.Worn(item.Slot, place).Quality)
            {
                bag.TryEquip(bag.Items.Count - 1, save.Ledger.Level, place);
            }
        }

        private static void Spend(Game save)
        {
            while (save.Ledger.UnspentPoints > 0)
            {
                save.Ledger = save.Ledger.Spend(save.Ledger.Allocations.Strength <= save.Ledger.Allocations.Hp ? StatId.Strength : StatId.Hp);
            }
        }

        private static void Trade(Game save, Row row)
        {
            for (int i = save.Sack.Items.Count - 1; i >= 0; i--)
            {
                int paid = save.Sack.Items[i].Item.RequiredLevel > save.Ledger.Level ? 0 : save.Bags[0].Sell(i);
                row.Coins += paid;
                save.Coins += paid;
            }

            row.Bought += Spend(save.Bags, ref save.Coins);
        }

        /// <summary>
        /// The way back up after a prestige (D24): alone, on the hardest difficulty whose gear the knight may wear, with a Legendary
        /// helmet, chestplate and weapon in the chest from Nightmare's three stages, one of each.
        /// </summary>
        private static void Climbs(StringBuilder text)
        {
            text.Append("\n## Climbing again after a prestige\n\nAlone, with a Legendary helmet, chestplate and weapon kept from Nightmare's three stages, one of each, and every other piece left behind.\n"
                + "Each run is on the hardest difficulty whose second stage drops gear the knight may wear, and starts at the chest; a new knight plays the opening, stage 0, before it. First the fights of the first run, at the start of each stage.\n\n"
                + "| Prestige | Stage | Level | Pieces worn | Small slime | Large slime | Champion | Small's hits to fall | Champion's |\n|---|---|---|---|---|---|---|---|---|\n");
            var waits = new StringBuilder("\n| Prestige | Kept piece | Runs before it is worn |"
                + string.Concat(_tiers.Select(tier => $" On {tier.Name} |")) + "\n|---|---|---|" + string.Concat(_tiers.Select(_ => "---|")) + "\n");
            var ups = new StringBuilder("\nThe first fight on each difficulty the page sends them up to, once the pieces they kept are on or on their way.\n\n"
                + "| Prestige | Difficulty | Level | Pieces worn | Small's hits to fall |\n|---|---|---|---|---|\n");
            foreach (int prestige in new[] { 0, 1, 3, 10 })
            {
                int first = prestige == 0 ? 0 : _opening;
                var seen = new float[_stages.Length, 7];
                var runs = new float[Keeps.Length, _tiers.Length];
                var met = new float[_tiers.Length, 4];
                for (int game = 0; game < Climbers; game++)
                {
                    var save = new Game(game, 1) { Ledger = new XpLedger(1, 0f, prestige, BaseStats.Zero, prestige) };
                    Inventory bag = save.Bags[0];
                    for (int i = 0; i < Keeps.Length && prestige > 0; i++)
                    {
                        EncounterInputs from = EncounterInputs.From(_tiers[2], _stages[_opening + i].ToRuntime());
                        save.Loot = ItemGenerator.Roll(save.Loot, new GenerationContext(1f, from.LevelStamp, _items, _table, _weights, _elements)
                            .WithSignature(_items.First(item => item.Slot == Keeps[i]).Id, QualityRank.Legendary), out ItemInstance piece);
                        bag.Add(piece, 1);
                    }

                    var places = new List<KeepPlace>();
                    bag.KeepChoices(places);
                    bag.TryLeaveBehindAllBut(places);
                    Spend(save);
                    int highest = 0;
                    for (int run = 0; run == 0 || bag.Kept.Count > 0; run++)
                    {
                        int hardest = Enumerable.Range(0, _tiers.Length).Last(tier => tier == 0 || _stages[_opening + 1].ToRuntime().LevelStamp + _tiers[tier].LevelBump <= save.Ledger.Level);
                        for (int i = bag.Kept.Count - 1; i >= 0; i--)
                        {
                            if (!bag.TryTakeKept(i, save.Ledger.Level))
                            {
                                runs[System.Array.IndexOf(Keeps, bag.Kept[i].Slot), hardest]++;
                            }
                        }

                        if (hardest > highest)
                        {
                            highest = hardest;
                            met[hardest, 0]++;
                            met[hardest, 1] += save.Ledger.Level;
                            met[hardest, 2] += Loadout.Places.Count(place => !bag.Loadout.Worn(place.Slot, place.Index).IsEmpty);
                            met[hardest, 3] += Blows(Sheet(bag, save.Ledger), _measured[0], _tiers[hardest]);
                        }

                        for (int s = first; s < _stages.Length; s++)
                        {
                            StatSheet sheet = Sheet(bag, save.Ledger);
                            float[] now =
                            {
                                save.Ledger.Level, Loadout.Places.Count(place => !bag.Loadout.Worn(place.Slot, place.Index).IsEmpty),
                                Seconds(sheet, _measured[0].ToRuntime().MaxHealth, 1), Seconds(sheet, _measured[1].ToRuntime().MaxHealth, 1),
                                Seconds(sheet, _measured[2].ToRuntime().MaxHealth, 1), Blows(sheet, _measured[0], _tiers[0]), Blows(sheet, _measured[2], _tiers[0]),
                            };
                            for (int i = 0; i < now.Length && run == 0; i++)
                            {
                                seen[s, i] += now[i] / Climbers;
                            }

                            PlayStage(save, s, _tiers[hardest], sheet, new Row());
                            for (int i = bag.Items.Count - 1; i >= 0; i--)
                            {
                                ItemInstance item = bag.Items[i].Item;
                                if (item.Quality > bag.Loadout.Worn(item.Slot, bag.Loadout.WeakestPlace(item.Slot)).Quality)
                                {
                                    bag.TryEquip(i, save.Ledger.Level);
                                }
                            }
                        }

                        Trade(save, new Row());
                    }
                }

                string climb = prestige == 0 ? "None, a new knight" : prestige.ToString();
                for (int s = first; s < _stages.Length; s++)
                {
                    text.Append($"| {climb} | {s} | {seen[s, 0]:0} | {seen[s, 1]:0.0} | {seen[s, 2]:0.0} s | {seen[s, 3]:0.0} s | {seen[s, 4]:0} s | {seen[s, 5]:0} | {seen[s, 6]:0} |\n");
                }

                for (int tier = 1; tier < _tiers.Length; tier++)
                {
                    if (met[tier, 0] > 0f)
                    {
                        ups.Append($"| {prestige} | {_tiers[tier].Name} | {met[tier, 1] / met[tier, 0]:0} | {met[tier, 2] / met[tier, 0]:0.0} | {met[tier, 3] / met[tier, 0]:0} |\n");
                    }
                }

                for (int i = 0; i < Keeps.Length && prestige > 0; i++)
                {
                    float[] on = Enumerable.Range(0, _tiers.Length).Select(tier => runs[i, tier] / Climbers).ToArray();
                    waits.Append($"| {prestige} | {Keeps[i]}, level {_stages[_opening + i].ToRuntime().LevelStamp + _tiers[2].LevelBump} | {on.Sum():0.0} | {string.Join(" | ", on.Select(each => $"{each:0.0}"))} |\n");
                }
            }

            text.Append(waits).Append(ups);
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
            text.Append($"\n## Experience\n\nThe chapter pays {run:0} XP on Normal. D24's base for it is {run / 75000f:0.00}; the game's is {_curve.BaseXp:0.00}, exponent {_curve.LevelExponent}, and no level costs less than {_curve.LeastXp:0}.\n\n");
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
