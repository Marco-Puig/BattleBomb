using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Feel;
using BattleBomb.Core.Items;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.World;
using BattleBomb.Platform;
using BattleBomb.UI.Chest;
using BattleBomb.UI.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace BattleBomb.Tests.PlayMode
{
    /// <summary>
    /// D45's tripwire, and the reason it exists: a green EditMode suite cannot see a break in Gameplay wiring.
    ///
    /// This boots the real scene and walks the whole loop through the real command pipe — kill,
    /// drop, grab, chest, equip, sell — asserting only that each link actually connects. It is
    /// not a feel check and never will be. It answers exactly one question: is anything completely broken?
    /// </summary>
    public sealed class LootLoopSmokeTests : SmokeFixture
    {
        /// <summary>The starter knife — something wearable, so the equip link has a subject.</summary>
        private const int KnifeDefinitionId = 7;

        /// <summary>What a real X or J press carries: the fight's Light and the menu's Option at
        /// once (D57). Opening the chest with it proves the opening press cannot sell anything.</summary>
        private const CommandButtons OpenPress = CommandButtons.Light | CommandButtons.Option;

        /// <summary>Escape is Back and Pause at once.</summary>
        private const CommandButtons Escape = CommandButtons.Back | CommandButtons.Pause;

        private CharacterActor _player;
        private PlayerInventory _bag;
        private readonly ParticleSystem.Particle[] _coin = new ParticleSystem.Particle[128];
        private ScriptedCommandSource _input;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return Load(MachineScene);
            yield return TakeTheMachine();

            IReadOnlyList<CharacterActor> actors = _driver.Characters.Ordered;
            Assert.That(actors.Count, Is.GreaterThan(0), "No players registered with the driver.");
            _player = actors[0];
            _bag = _player.GetComponent<PlayerInventory>();
            Assert.That(_bag, Is.Not.Null, "Player one has no inventory.");

            _input = Drive(_player);
            yield return Until(() => _runner.Phase == StagePhase.GateOpen, "the first arena's gate never opened");
        }

        /// <summary>A drop exists, Light beside it takes it (D30), the chest opens (D42), Y locks and X sells what is under
        /// the cursor, a worn piece reaches the stat sheet, and the chest closes.</summary>
        [UnityTest]
        public IEnumerator The_whole_loop_connects_end_to_end()
        {
            yield return TakeAKnife();
            yield return OpenTheChest();
            Assert.That(_driver.TryGetOpenScreen(0, out InteractionKind kind) && kind == InteractionKind.Chest, Is.True);

            yield return Press(CommandButtons.Lock);
            Assert.That(_bag.Inventory.Items[0].Item.Locked, Is.True, "Y did not lock the item.");
            yield return Press(CommandButtons.Option);
            Assert.That(_bag.Inventory.SlotsUsed, Is.EqualTo(1), "X sold a locked item.");

            bool Offers(string verb) => OpenChestScreen().GetComponentsInChildren<Text>().Any(text => text.text == verb);
            yield return Press(CommandButtons.Confirm);
            Assert.That(Offers("Unlock"), Is.True, "A locked item's menu still says Lock.");
            yield return Press(CommandButtons.Back);
            yield return Until(() => Offers("Unlock"), "the hint row still says Lock over a locked item");

            yield return Press(CommandButtons.Lock);
            Assert.That(_bag.Inventory.Items[0].Item.Locked, Is.False, "Y did not release it.");
            int coins = _bag.Wallet.Balance;
            yield return Press(CommandButtons.Option);
            Assert.That(_bag.Inventory.SlotsUsed, Is.Zero, "X did not sell the item.");
            Assert.That(_bag.Wallet.Balance, Is.GreaterThan(coins), "The sale paid nothing.");

            // The sheet rebuilds itself off the changed event: no caller asks it to.
            float bare = _player.Sheet.WeaponDamage;
            _bag.Take(_driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            Assert.That(_bag.RequestEquip(0), Is.True, "The equip request was refused.");
            Assert.That(_bag.Inventory.Loadout.Weapon.IsEmpty, Is.False, "The equip request succeeded but nothing is being worn.");
            Assert.That(_player.Sheet.WeaponDamage, Is.Not.EqualTo(bare), "The worn knife never reached the stat sheet.");

            _driver.CloseScreen(0);
            Assert.That(ChestIsOpen, Is.False, "The chest screen would not close.");

            for (int i = 0; i < 200; i++)
            {
                object[] elite = { true, default(ItemInstance) };
                _driver.GetType().GetMethod("RollEliteSpawn", Hidden).Invoke(_driver, elite);
                Assert.That(((ItemInstance)elite[1]).IsEmpty || ((ItemInstance)elite[1]).IsConsumable, Is.False, "An elite carries nothing, or nothing that shows (D22).");
            }

            SimTarget dummy = _driver.Targets.Ordered[0];
            float left = dummy.Health.Current;
            object[] blow = { _player, dummy, new HitResult(left * 10f, Vector3.zero, 0), false, 0, ElementId.None, 1f, false, false };
            Assert.That(_driver.GetType().GetMethod("LandHit", Hidden).Invoke(_driver, blow), Is.EqualTo(left), "A blow is paid for more health than it took.");
        }

        /// <summary>The rack is the simulation's: rolled as the shop opens, the same all visit, untouched by a purchase it
        /// refuses, short of exactly the slot a purchase names, and gone as the shop closes.</summary>
        [UnityTest]
        public IEnumerator The_shopkeepers_rack_lasts_the_visit_and_a_purchase_names_its_slot()
        {
            // Standing at the chest keeps any screen open (the driver closes one with nothing in reach),
            // so the shop is opened there by hand: this is about the rack, not the counter's placement.
            yield return WalkTo(Chest().Position, "the chest");
            int changes = 0;
            _driver.RackChanged += player => changes += player == 0 ? 1 : 0;
            _driver.OpenScreen(0, InteractionKind.Shopkeeper);
            Assert.That(changes, Is.GreaterThan(0), "Opening the shop never told anyone its rack was rolled.");

            var rack = new List<ItemInstance>(_driver.RackFor(0));
            Assert.That(rack.Count, Is.GreaterThan(1), "Opening the shop rolled too small a rack to tell one slot from another.");
            yield return Steps(30);
            Assert.That(_driver.TryGetOpenScreen(0, out InteractionKind kind) && kind == InteractionKind.Shopkeeper, Is.True,
                "The shop closed by itself, so the visit proves nothing.");
            PhoneSizes.AssertReadable("Chest Canvas");

            _bag.Stash.TrySpend(_bag.Wallet.Balance);
            int items = _bag.Inventory.Items.Count;
            RequestOutcome outcome = default;
            foreach (int refused in new[] { 0, rack.Count, -1 })
            {
                _driver.RequestsFor(0).Send(PlayerRequest.Buy(refused), answer => outcome = answer);
                Assert.That(outcome.Refusal, Is.EqualTo(RequestRefusal.Refused), $"Slot {refused}: a purchase with no coin, or no piece, went through.");
                Assert.That(_driver.RackFor(0), Is.EqualTo(rack), $"Slot {refused}: the rack changed in the middle of one visit.");
                Assert.That(_bag.Wallet.Balance, Is.Zero, $"Slot {refused}: a refused purchase moved the wallet.");
                Assert.That(_bag.Inventory.Items.Count, Is.EqualTo(items), $"Slot {refused}: a refused purchase reached the sack.");
            }

            // The last slot, so a purchase that took slot 0 whatever it was asked for shows.
            int slot = rack.Count - 1;
            ItemInstance wanted = rack[slot];
            rack.RemoveAt(slot);
            int price = _bag.Inventory.Prices.BuyPrice(wanted);
            _bag.GrantCoins(price + 10);
            changes = 0;
            _driver.RequestsFor(0).Send(PlayerRequest.Buy(slot), answer => outcome = answer);
            Assert.That(outcome.Ok, Is.True, $"The purchase was refused: {outcome.Refusal}.");
            Assert.That(outcome.A, Is.EqualTo(price), "The simulation charged something other than its own price book's price.");
            Assert.That(_bag.Wallet.Balance, Is.EqualTo(10));
            Assert.That(_bag.Inventory.Items.Count, Is.EqualTo(items + 1), "The bought piece never reached the sack.");
            Assert.That(_bag.Inventory.Items[items].Item, Is.EqualTo(wanted),
                "The sack took a piece other than the one in the slot the purchase named.");
            Assert.That(_driver.RackFor(0), Is.EqualTo(rack), "The purchase emptied a slot other than the one it named.");
            Assert.That(changes, Is.EqualTo(1), "The purchase never told anyone the rack moved.");

            _driver.CloseScreen(0);
            Assert.That(_driver.RackFor(0), Is.Empty, "The rack outlived the visit.");
            Assert.That(changes, Is.EqualTo(2), "Closing the shop never told anyone its rack went.");
        }

        [UnityTest]
        public IEnumerator A_menu_opened_inside_a_step_stops_the_world_before_the_frames_next_step()
        {
            // G8's review: the catch-up loop ran the frame's remaining steps under a menu opened in its first.
            var stepped = new List<int>();
            int heldAt = -1;
            void OnStep(int frame)
            {
                stepped.Add(frame);
                if (heldAt < 0)
                {
                    heldAt = frame;
                    _driver.HoldMenuPause(true);
                }
            }

            Time.captureDeltaTime = 5f / 60f;
            _driver.Stepped += OnStep;
            try
            {
                for (int i = 0; i < 10; i++)
                {
                    yield return null;
                }
            }
            finally
            {
                _driver.Stepped -= OnStep;
                Time.captureDeltaTime = StepSeconds;
                if (heldAt >= 0)
                {
                    _driver.HoldMenuPause(false);
                }
            }

            Assert.That(heldAt, Is.GreaterThanOrEqualTo(0), "No step ran — the case proves nothing.");
            Assert.That(stepped, Is.EqualTo(new List<int> { heldAt }),
                "Steps ran after a menu paused the world inside the frame's first step.");
        }

        /// <summary>A menu that stops the world holds a cast's effect still: nothing new appears under it and no drawn
        /// piece ages, and once it closes the rest arrive, as many pieces in all as a cast nothing interrupts.</summary>
        [UnityTest]
        public IEnumerator A_cast_holds_still_under_a_menu_and_finishes_after_it()
        {
            CharacterDefinition worn = OnlineHostSmokeTests.Wear(_player, "Earth");
            BattleBomb.Presentation.Effects.SignatureFx fx = FxOf(_player);
            var pieces = new ParticleSystem.Particle[128];
            var seen = new HashSet<(ParticleSystem, uint)>();
            float Watch()
            {
                float left = 0f;
                foreach (ParticleSystem part in fx.GetComponentsInChildren<ParticleSystem>())
                {
                    for (int i = part.GetParticles(pieces) - 1; i >= 0; i--)
                    {
                        seen.Add((part, pieces[i].randomSeed));
                        left += pieces[i].remainingLifetime;
                    }
                }

                return left;
            }

            IEnumerator WatchFor(int steps)
            {
                int end = _driver.Frame + steps;
                return UntilFrames(() => Watch() >= 0f && _driver.Frame >= end, "The world stood still");
            }

            var thrown = new List<int>();
            foreach (bool menu in new[] { false, true })
            {
                seen.Clear();
                _input.Set(Vector2.zero, CommandButtons.Magic);
                yield return Until(() => _player.ActiveCast == MagicCastKind.Splash, "The cast was never released");
                _input.Release();
                yield return WatchFor(3);
                if (menu)
                {
                    _driver.HoldMenuPause(true);
                    yield return null;
                    yield return null;
                    float left = Watch();
                    int drawn = seen.Count;
                    Assert.That(drawn, Is.InRange(1, thrown[0] - 1), "The menu did not open with pieces both drawn and to come.");
                    float from = Time.time;
                    yield return UntilFrames(() => Time.time - from > 0.5f, "Time stood still");
                    Assert.That(Watch(), Is.EqualTo(left).Within(0.001f), "The cast's pieces aged under the menu.");
                    Assert.That(seen.Count, Is.EqualTo(drawn), "The cast threw more pieces under the menu.");
                    _driver.HoldMenuPause(false);
                }

                yield return Until(() => Watch() == 0f, "The cast's last piece, its floor mark, never went");
                thrown.Add(seen.Count);
            }

            Object.Destroy(worn);
            Assert.That(thrown[1], Is.EqualTo(thrown[0]), "The cast a menu interrupted threw a different number of pieces.");
        }

        /// <summary>The chest offers prestige at the last level only, asks twice, keeps the pieces marked and leaves the rest (D24).</summary>
        [UnityTest]
        public IEnumerator At_the_last_level_the_chest_prestiges_a_hero_who_keeps_what_they_mark()
        {
            yield return WalkTo(Chest().Position, "the chest");
            yield return Press(OpenPress);
            yield return Until(() => ChestIsOpen, "the chest screen never opened");
            yield return Press(CommandButtons.TabNext);
            bool IsOffered() => OpenChestScreen().GetComponentsInChildren<Text>().Any(text => text.text == "PRESTIGE");
            Assert.That(IsOffered(), Is.False, "Prestige was offered below the last level.");

            _bag.Earn(1e12f);
            _bag.GrantCoins(500);
            _bag.Take(new ItemInstance(new ItemIdentity(7, "Hunting Knife", ItemSlot.Weapon, WeaponClass.Sword), QualityRank.Godly, default, null, requiredLevel: 40));
            _bag.RequestEquip(_bag.Inventory.Items.Count - 1);
            Assert.That(_bag.Inventory.Loadout.Weapon.RequiredLevel, Is.EqualTo(40));
            int coins = _bag.Wallet.Balance;
            int pieces = _bag.Inventory.Items.Count + 1;

            yield return Push(Vector2.up);
            Assert.That(IsOffered(), Is.True);
            PhoneSizes.AssertReadable("Chest Canvas");
            yield return Press(CommandButtons.Confirm);
            yield return Push(Vector2.right);
            yield return Press(CommandButtons.Confirm);
            yield return Press(CommandButtons.Confirm);
            Assert.That(_bag.Level, Is.EqualTo(99), "The second question did not start on no.");

            yield return Press(CommandButtons.Confirm);
            for (int i = 0; i < 2; i++)
            {
                yield return Push(Vector2.right);
                yield return Press(CommandButtons.Confirm);
            }

            Assert.That(_bag.Level, Is.EqualTo(99), "The second yes prestiged before anything was chosen.");
            PhoneSizes.AssertReadable("Chest Canvas");
            yield return Press(CommandButtons.Confirm);
            yield return Press(CommandButtons.Option);
            if (pieces > 1)
            {
                Assert.That(_bag.Level, Is.EqualTo(99), "Fewer pieces than may be kept, and it did not say so.");
                yield return Press(CommandButtons.Option);
            }

            Assert.That((_bag.Level, _bag.Ledger.PrestigeCount, _bag.Ledger.UnspentPoints), Is.EqualTo((1, 1, 1)));
            Assert.That((_bag.Wallet.Balance, _bag.Inventory.Items.Count), Is.EqualTo((coins, pieces - 1)), "Prestige cost something other than levels and the piece kept.");
            Assert.That(_bag.Inventory.Kept.Single().RequiredLevel, Is.EqualTo(40));
            Assert.That(_bag.Inventory.Loadout.Weapon.IsEmpty, Is.True, "The hero still wears what they are too low for.");
            _driver.CloseScreen(0);
        }

        [UnityTest]
        public IEnumerator Each_player_has_their_own_rack()
        {
            // Everything after the walk runs inside one frame: Player 2 is out of any chest's reach, so a
            // single step would close their shop.
            yield return WalkTo(Chest().Position, "the chest");
            _driver.OpenScreen(0, InteractionKind.Shopkeeper);
            _driver.OpenScreen(1, InteractionKind.Shopkeeper);
            var twos = new List<ItemInstance>(_driver.RackFor(1));
            Assert.That(twos, Is.Not.Empty, "Player 2's shop rolled no rack.");

            _bag.GrantCoins(_bag.Inventory.Prices.BuyPrice(_driver.RackFor(0)[0]) + 10);
            RequestOutcome outcome = default;
            _driver.RequestsFor(0).Send(PlayerRequest.Buy(0), answer => outcome = answer);
            Assert.That(outcome.Ok, Is.True, $"Player 1's purchase was refused: {outcome.Refusal}.");
            Assert.That(_driver.RackFor(1), Is.EqualTo(twos), "Player 1's purchase moved Player 2's rack.");

            _driver.CloseScreen(0);
            Assert.That(_driver.RackFor(1), Is.EqualTo(twos), "Player 1 leaving the shop took Player 2's rack.");
            _driver.CloseScreen(1);
        }

        /// <summary>
        /// A sale throws coins from the shopkeeper's counter to the player, a purchase throws
        /// them back, and nothing is left lying around after either. Read off the drawn coins, the
        /// way a player sees them. The shop is brought to the player, since only a player within its
        /// reach keeps its screen open.
        /// </summary>
        [UnityTest]
        public IEnumerator A_sale_throws_coins_across_the_counter_and_leaves_none_behind()
        {
            yield return TakeAKnife();
            Assert.That(_driver.Characters.Ordered.Count, Is.EqualTo(2), "This needs the partner.");

            WorldInteractable shop = Object.FindObjectsByType<WorldInteractable>().First(each => each.Kind == InteractionKind.Shopkeeper);
            Transform sales = shop.transform.Find("Sales");
            Assert.That(sales, Is.Not.Null, "The shopkeeper throws no coins.");
            ParticleSystem[] coins = sales.GetComponentsInChildren<ParticleSystem>();
            Assert.That(coins, Is.Not.Empty, "The shopkeeper's coins have nothing to draw them.");

            _bag.GrantCoins(100000);
            shop.transform.position = new Vector3(_player.Position.x + 1f, shop.transform.position.y, _player.Position.z + 0.9f);
            yield return Steps(2);
            string said = shop.Says;
            Assert.That(ShopkeeperLines, Does.Contain(said), "The shopkeeper greeted nobody.");
            Assert.That(Object.FindAnyObjectByType<SpeechBubble>().Saying, Is.EqualTo(said));
            yield return Steps(60);
            Assert.That(shop.Says, Is.EqualTo(said), "The line did not stay while the knight did.");
            shop.transform.position += Vector3.right * 50f;
            yield return Steps(2);
            Assert.That(shop.Says, Is.Null, "The shopkeeper talks on to nobody.");
            typeof(WorldInteractable).GetMethod("Say", Hidden).Invoke(shop, new object[] { 1 });
            yield return Steps(2);
            Assert.That(shop.Says, Is.Null, "A line that came over the wire once everybody had gone stays for good.");
            shop.transform.position -= Vector3.right * 50f;
            yield return Steps(2);
            Assert.That(shop.Says, Is.Not.Null.And.Not.EqualTo(said), "The next visit heard nothing new.");

            int id = _player.PlayerId.Value;
            _driver.OpenScreen(id, InteractionKind.Shopkeeper, shop);
            _driver.OpenScreen(_driver.Characters.Ordered[1].PlayerId.Value, InteractionKind.Shopkeeper, shop);
            var sold = new List<int>();
            sales.GetComponentInParent<BattleBomb.Presentation.World.ShopSales>().Sold += (player, change) => sold.Add(player);
            yield return null;

            RequestOutcome outcome = default;
            _driver.RequestsFor(id).Send(PlayerRequest.Sell(0), answer => outcome = answer);
            Assert.That(outcome.Ok, Is.True, $"The sale was refused: {outcome.Refusal}.");
            yield return CoinsFly(coins, shop.Position, _player.Position, "A sale's coins");
            Assert.That(sold, Is.EqualTo(new[] { id }), "One sale on a shared purse is one sale, and its asker's.");
            Assert.That(Wearing("head-cheer"), Is.EqualTo(TavernFolk), "Not everyone in the tavern cheered the sale.");
            yield return CoinsGone(coins, "a sale");
            yield return UntilFrames(() => Wearing("head-cheer") == 0, "The tavern never stopped cheering.");

            _driver.RequestsFor(id).Send(PlayerRequest.Buy(0), answer => outcome = answer);
            Assert.That(outcome.Ok, Is.True, $"The purchase was refused: {outcome.Refusal}.");
            yield return CoinsFly(coins, _player.Position, shop.Position, "A purchase's coins");
            yield return CoinsGone(coins, "a purchase");
            _driver.CloseScreen(id);
        }

        [UnityTest]
        public IEnumerator A_combine_pick_outlives_a_kills_xp_but_not_a_moved_sack()
        {
            WorldInteractable chest = Chest();
            yield return WalkTo(chest.Position, "the chest");
            ItemInstance knife = _driver.RollDebugItem(KnifeDefinitionId, 2.2f);
            _bag.Take(knife);
            _bag.Take(knife);
            int id = _player.PlayerId.Value;
            _driver.OpenScreen(id, InteractionKind.Chest, chest);
            yield return Steps(2);

            // ChestScreen is internal to the UI assembly; the pick is begun the way A on the menu's Combine does.
            var flags = BindingFlags.NonPublic | BindingFlags.Instance;
            System.Type screenType = System.Type.GetType("BattleBomb.UI.Chest.ChestScreen, BattleBomb.UI");
            Component screen = GameObject.Find($"Chest Screen P{id + 1}").GetComponent(screenType);
            var nav = (ChestNavigation)screenType.GetField("_nav", flags).GetValue(screen);
            int pick = _bag.Inventory.Items.Count - 2;
            screenType.GetMethod("RunCombine", flags).Invoke(screen, new object[] { pick });
            Assert.That(nav.PendingCombine, Is.EqualTo(pick), "The combine pick never began, so the case proves nothing.");

            _bag.Earn(500f);
            Assert.That(nav.PendingCombine, Is.EqualTo(pick), "A kill's XP cancelled the combine pick; the sack never moved.");

            _bag.Take(_driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            Assert.That(nav.PendingCombine, Is.LessThan(0), "The sack moved under the pick and the pick still stands.");
        }

        private static void Drag(string from, string to)
        {
            GameObject cell = GameObject.Find(from).GetComponentInChildren<Button>().gameObject;
            var drag = new PointerEventData(EventSystem.current) { pointerPressRaycast = new RaycastResult { module = cell.GetComponentInParent<GraphicRaycaster>() } };
            void Go(GameObject over)
            {
                var place = (RectTransform)over.transform;
                drag.position = RectTransformUtility.WorldToScreenPoint(drag.pressEventCamera, place.TransformPoint(place.rect.center));
            }

            Go(cell);
            ExecuteEvents.Execute(cell, drag, ExecuteEvents.beginDragHandler);
            Go(GameObject.Find(to));
            ExecuteEvents.Execute(cell, drag, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(cell, drag, ExecuteEvents.endDragHandler);
        }

        /// <summary>Every route out of the chest screen works and none of them also opens the settings; the press that opens
        /// the chest sells nothing (X is Light to the fight and Option to the screen). Outside a menu, Escape opens and
        /// closes the settings, and backs out of their controls page first.</summary>
        [UnityTest]
        public IEnumerator The_chests_opening_press_and_every_way_out_do_only_that()
        {
            yield return TakeAKnife();
            int coins = _bag.Wallet.Balance;

            // Anywhere in the knight's half will do.
            yield return OpenTheChest();
            yield return Steps(2);
            ItemInstance knife = _bag.Inventory.Items[0].Item;
            Drag("Cell 0x0", "Cell 2x2");
            Assert.That(_bag.Inventory.Loadout.Weapon.IsEmpty, Is.True, "Dropped back in the sack, and worn.");
            Drag("Cell 0x0", "HELMET");
            Assert.That(_bag.Inventory.Loadout.Weapon, Is.EqualTo(knife), "Dragged onto the knight, and not worn.");
            Drag("WEAPON", "Cell 2x2");
            Assert.That((_bag.Inventory.Loadout.Weapon.IsEmpty, _bag.Inventory.SlotsUsed), Is.EqualTo((true, 1)), "Dragged to the sack, and still worn.");
            yield return Press(CommandButtons.Pause);
            GameSession.FindOrCreate().Store = new MemorySaveStore();
            GameSession.Find().LoadFromStore();
            PauseMenu settings = Object.FindAnyObjectByType<PauseMenu>();
            foreach (string route in new[] { "start", "back", "escape", "close button" })
            {
                yield return OpenTheChest();
                yield return Steps(10);
                Assert.That((_bag.Inventory.SlotsUsed, _bag.Wallet.Balance), Is.EqualTo((1, coins)), "Opening the chest sold something.");
                if (route == "close button")
                {
                    Object.FindObjectsByType<Button>().First(button => button.name == "Close").onClick.Invoke();
                    yield return null;
                }
                else
                {
                    yield return Press(route == "start" ? CommandButtons.Pause : route == "back" ? CommandButtons.Back : Escape);
                }

                Assert.That(ChestIsOpen, Is.False, $"'{route}' did not close the chest screen.");
                yield return Steps(5);
                Assert.That(settings.IsOpen, Is.False, $"The '{route}' that closed the chest also opened the settings.");
            }

            yield return Press(Escape);
            Assert.That(settings.IsOpen, Is.True, "Escape in the world did not pause.");
            PhoneSizes.AssertOn("Pause Canvas");
            yield return Push(Vector2.down);
            yield return Press(CommandButtons.Confirm);
            PhoneSizes.AssertOn("Pause Canvas");
            float loudness = AudioListener.volume;
            for (int row = 0; SettingsRows.Current[row] != SettingsRow.Controls; row++)
            {
                if (SettingsRows.Current[row] == SettingsRow.Sound)
                {
                    yield return Press(CommandButtons.Confirm);
                    PhoneSizes.AssertOn("Pause Canvas");
                    yield return Push(Vector2.left);
                    Assert.That(AudioListener.volume, Is.EqualTo(loudness - 0.1f).Within(0.001f), "The volume row did not turn the game down.");
                    GameSession.Find().LoadFromStore();
                    Assert.That(AudioListener.volume, Is.EqualTo(loudness - 0.1f).Within(0.001f), "The volume was not kept for the next start.");
                    yield return Push(Vector2.right);
                    yield return Push(Vector2.down);
                    yield return Push(Vector2.left);
                    Resources.Load<SoundLibrary>(nameof(SoundLibrary)).Mixer.GetFloat("Music", out float music);
                    Assert.That(music, Is.EqualTo(SoundMix.Decibels(90)).Within(0.01f), "The music's own volume did not reach the mixer.");
                    yield return Press(Escape);
                    Assert.That(GameObject.Find("SETTINGS"), Is.Not.Null, "Escape on the sound page did not go back one page.");
                }

                if (SettingsRows.Current[row] == SettingsRow.Display)
                {
                    yield return TryTheScreen();
                }

                yield return Push(Vector2.down);
            }

            yield return Press(CommandButtons.Confirm);
            PhoneSizes.AssertOn("Pause Canvas");
            Assert.That(GameObject.Find("Controls"), Is.Not.Null, "The Controls row did not show the buttons.");
            yield return Press(Escape);
            Assert.That((settings.IsOpen, GameObject.Find("Controls") == null), Is.EqualTo((true, true)), "Escape on the controls did not go back one page.");
            foreach (bool stays in new[] { true, false })
            {
                yield return Press(Escape);
                Assert.That(settings.IsOpen, Is.EqualTo(stays), "Escape did not back out of the settings, then out of the pause.");
            }
        }

        /// <summary>A screen mode goes back by itself and on a blind press, and is there at the next start only once it is kept.</summary>
        private IEnumerator TryTheScreen()
        {
            var asked = new List<DisplayChoice>();
            System.Action<DisplayChoice> show = DisplayModes.Show;
            DisplayModes.Show = asked.Add;
            yield return Press(CommandButtons.Confirm);
            PhoneSizes.AssertOn("Pause Canvas");
            foreach (bool isKept in new[] { false, true })
            {
                asked.Clear();
                yield return Push(Vector2.right);
                Assert.That(asked, Is.Empty, "The screen changed before it was asked to.");
                yield return Press(CommandButtons.Confirm);
                Assert.That((asked.Count, GameObject.Find("Keep") != null), Is.EqualTo((1, true)), "The new mode was not tried, or nobody was asked.");
                PhoneSizes.AssertOn("Pause Canvas");
                if (isKept)
                {
                    yield return Push(Vector2.right);
                }

                yield return Press(CommandButtons.Confirm);

                Assert.That(GameObject.Find("Keep"), Is.Null, "The question was not answered.");
                GameSession.Find().LoadFromStore();
                Assert.That((asked.Count, GameSession.Find().Settings.Display.IsSet), Is.EqualTo((isKept ? 1 : 2, isKept)));
                Assert.That(asked[asked.Count - 1], isKept ? Is.EqualTo(GameSession.Find().Settings.Display) : Is.EqualTo(DisplayModes.Now));
            }

            yield return Push(Vector2.right);
            yield return Press(CommandButtons.Confirm);
            yield return UntilFrames(() => GameObject.Find("Keep") == null, "nobody answered, and the new mode stayed");
            DisplayModes.Show = show;
            yield return Press(Escape);
            Assert.That(GameObject.Find("SETTINGS"), Is.Not.Null, "Escape on the display page did not go back one page.");
        }

        /// <summary>A report holds all four files, leaves the save alone, and pushes out the oldest one but nothing else. Of a run's
        /// errors only the first writes one.</summary>
        [UnityTest]
        public IEnumerator A_bug_report_holds_what_is_needed_and_only_reads_the_save()
        {
            const string Save = "{\"a\":1}";
            GameSession session = GameSession.FindOrCreate();
            session.Store = new MemorySaveStore();
            session.Store.Write(session.SaveName, Save);
            string usual = BugReport.Root;
            BugReport.Root = Path.Combine(Application.temporaryCachePath, "reports-test");
            Directory.CreateDirectory(Path.Combine(BugReport.Root, "mine"));
            for (int day = 1; day <= BugReport.Kept; day++)
            {
                string old = Path.Combine(BugReport.Root, $"2020-01-{day:00} 00-00-00");
                Directory.CreateDirectory(old);
                Directory.SetCreationTimeUtc(old, new System.DateTime(2020, 1, day));
            }

            typeof(BugReport).GetField("_hadError", Hidden).SetValue(Object.FindAnyObjectByType<BugReport>(), false);
            for (int i = 0; i < 2; i++)
            {
                LogAssert.Expect(LogType.Exception, new Regex("on purpose"));
                Debug.LogException(new System.InvalidOperationException("on purpose"));
                yield return UntilFrames(() => BugReport.Said != null, "nothing said where it went");
            }

            string[] names = Directory.GetDirectories(BugReport.Root).Select(Path.GetFileName).OrderBy(name => name).ToArray();
            string report = Path.Combine(BugReport.Root, names[BugReport.Kept - 1]);
            string[] files = Directory.GetFiles(report).Select(Path.GetFileName).ToArray();
            string notes = File.ReadAllText(Path.Combine(report, "notes.txt"));
            string copy = File.ReadAllText(Path.Combine(report, "copy.save"));
            Directory.Delete(BugReport.Root, true);
            BugReport.Root = usual;
            Assert.That((names.Length, names[0], names[BugReport.Kept]), Is.EqualTo((BugReport.Kept + 1, "2020-01-02 00-00-00", "mine")));
            Assert.That(files, Is.EquivalentTo(new[] { "notes.txt", "copy.save", "screen.png", "log.txt" }));
            Assert.That(notes, Does.Contain("on purpose").And.Contain($"protocol {NetProtocol.Version}").And.Contain("Stage: ").And.Contain("Online: "));
            Assert.That(session.Store.TryRead(session.SaveName, out string left), Is.True);
            Assert.That((copy, left), Is.EqualTo((Save, Save)));
        }

        /// <summary>A second piece of equipment goes beside the first. A worn piece's own menu puts its active on the quick button, and says so. The compare panel gives an infusion or
        /// a magic range a row only when one of the two has it.</summary>
        [UnityTest]
        public IEnumerator A_second_piece_is_worn_beside_the_first_an_active_is_picked_on_its_menu_and_rare_stats_show_in_the_comparison()
        {
            ItemInstance Piece(int id, ItemSlot slot, ActivePayload active, params AffixRoll[] affixes) => new ItemInstance(
                new ItemIdentity(id, "Piece", slot), QualityRank.Shiny, default, affixes, 1, active: active);
            _bag.Take(Piece(13, ItemSlot.Equipment, new ActivePayload(0.75f, new ElementId(1), 2.8f, 900)));
            Assert.That(_bag.Inventory.TryEquip(0, 99), Is.True);
            _bag.Take(Piece(11, ItemSlot.Equipment, default));
            _bag.Take(Piece(7, ItemSlot.Weapon, default, new AffixRoll(AffixId.WeaponInfusion, 0.4f, new ElementId(1)), new AffixRoll(AffixId.MagicRange, 1.5f)));
            yield return OpenTheChest();
            yield return Press(CommandButtons.Confirm);
            yield return Press(CommandButtons.Confirm);
            Assert.That(new[] { 0, 1 }.Select(place => _bag.Inventory.Loadout.Equipment(place).DefinitionId), Is.EqualTo(new[] { 13, 11 }));
            Component screen = OpenChestScreen();
            string[] Words(string root) => Named(screen, root, root == "Compare" ? "CompareArea" : "Doll")
                .GetComponentsInChildren<Text>().Select(text => text.text).ToArray();
            Assert.That(Words("Compare"), Does.Contain("Magic range").And.Contain("Fire infusion").And.Contain("40%").And.None.Contains("resist"));

            yield return Press(CommandButtons.TabNext);
            for (int row = 0; row < 3; row++)
            {
                yield return Push(Vector2.down);
            }

            foreach (string words in new[] { "Quick-use", "Quick-use (this one)" })
            {
                yield return Press(CommandButtons.Confirm);
                Assert.That(Words("Popover"), Does.Contain(words));
                yield return Press(CommandButtons.Confirm);
                Assert.That(_bag.Inventory.QuickKind, Is.EqualTo(QuickSlotKind.EquipmentActive), "The row did not put it in the quick slot.");
            }
        }

        /// <summary>
        /// Past the fortieth stack the grid scrolls. The cursor's item is drawn — in the last
        /// row, and only there — its menu opens on it, and X sells exactly it.
        /// </summary>
        [UnityTest]
        public IEnumerator Past_the_fifth_row_the_grid_scrolls_and_every_verb_lands_on_what_is_drawn()
        {
            for (int i = 0; _bag.Inventory.Items.Count < 45 && i < 90; i++)
            {
                _bag.Take(_driver.RollDebugItem(KnifeDefinitionId, 1.5f + i * 0.05f));
            }

            Assert.That(_bag.Inventory.Items.Count, Is.EqualTo(45), "The rolls did not land as 45 separate stacks.");

            yield return OpenTheChest();
            for (int row = 0; row < 5; row++)
            {
                yield return Push(Vector2.down);
            }

            Component screen = OpenChestScreen();
            Assert.That(CursorCells(screen), Is.EqualTo(new[] { "Cell 4x0" }),
                "Five rows down, the cursor's item must be drawn in the grid's last row, and only there.");

            ItemInstance underCursor = _bag.Inventory.Items[40].Item;

            yield return Press(CommandButtons.Confirm);
            PhoneSizes.AssertReadable("Chest Canvas");
            RectTransform popover = Named(screen, "Popover", "GridArea");
            RectTransform cell = Named(screen, "Cell 4x0", "Grid");
            Assert.That(popover.anchoredPosition.y,
                Is.EqualTo(cell.anchoredPosition.y - cell.sizeDelta.y - 8f).Within(0.5f),
                "The item's menu did not open under the item it names.");
            Assert.That(popover.anchoredPosition.x, Is.EqualTo(cell.anchoredPosition.x).Within(0.5f),
                "The item's menu opened in another column.");

            yield return Press(CommandButtons.Back);
            yield return Press(CommandButtons.Option);
            Assert.That(_bag.Inventory.Items.Count, Is.EqualTo(44), "X sold nothing.");
            Assert.That(_bag.Inventory.Items.Any(stack => stack.Item.Equals(underCursor)), Is.False,
                "X sold something other than the item drawn under the cursor.");
        }

        /// <summary>A stick held through the opening press moves neither the cursor nor, at any time in the chest, the player
        /// (D42). Escape inside an item's menu backs out one level (D57); Start leaves from anywhere. Y acts only on the
        /// sack's grid, so a lock proves where the cursor is.</summary>
        [UnityTest]
        public IEnumerator In_the_chest_a_held_stick_moves_nothing_and_Escape_backs_out_one_level()
        {
            yield return TakeAKnife();
            yield return WalkTo(Chest().Position, "the chest");

            // Up, because from the knife's row it is the filter row; with a partner the hero is a tab, not a
            // neighbour, so pushing right from a one-item sack would have nowhere to go.
            _input.Set(Vector2.up, OpenPress);
            yield return Until(() => ChestIsOpen, "the chest screen never opened");
            _input.Set(Vector2.up, CommandButtons.None);
            yield return RealSeconds(0.7f);
            _input.Release();
            yield return Steps(2);
            yield return Press(CommandButtons.Lock);
            Assert.That(_bag.Inventory.Items[0].Item.Locked, Is.True,
                "The cursor left the knife: a stick held while opening the chest counted as a push.");

            yield return Press(CommandButtons.Confirm);
            yield return Press(Escape);
            Assert.That(ChestIsOpen, Is.True, "Escape inside the knife's menu closed the whole chest; it backs out one level (D57).");
            yield return Press(CommandButtons.Lock);
            Assert.That(_bag.Inventory.Items[0].Item.Locked, Is.False, "Escape did not come back out of the knife's menu to the sack.");

            Vector3 before = _player.Position;
            _input.Set(Vector2.right, CommandButtons.None);
            yield return Steps(60);
            _input.Set(Vector2.left, CommandButtons.None);
            yield return Steps(20);
            _input.Release();
            Assert.That(Vector3.Distance(before, _player.Position), Is.LessThan(0.05f),
                "A player browsing a chest walked away while their hands were on the menu (D42).");

            yield return Press(CommandButtons.Confirm);
            yield return Press(CommandButtons.Pause);
            yield return Until(() => !ChestIsOpen, "Start inside a menu did not leave the chest");
        }

        [UnityTest]
        public IEnumerator Closing_the_settings_does_not_forget_a_player_still_at_a_chest()
        {
            yield return OpenTheChest();

            // Player 2 opens the settings over the couch, then closes them again.
            ScriptedCommandSource partnerInput = Drive(_driver.Characters.Ordered[1]);

            PauseMenu settings = Object.FindAnyObjectByType<PauseMenu>();
            partnerInput.Set(Vector2.zero, Escape);
            yield return Until(() => settings.IsOpen, "Player 2's Escape did not open the settings");
            partnerInput.Release();
            for (int i = 0; i < 4; i++)
            {
                yield return null;
            }

            partnerInput.Set(Vector2.zero, Escape);
            yield return Until(() => !settings.IsOpen, "Player 2's second Escape did not close the settings");
            partnerInput.Release();

            // On the very next step, Player 1's Escape closes the chest from its top level.
            _input.Set(Vector2.zero, Escape);
            yield return Until(() => !ChestIsOpen, "Escape did not close the chest");
            _input.Release();
            yield return Steps(5);

            Assert.That(settings.IsOpen, Is.False,
                "Closing the settings forgot Player 1 was still at a chest, so the Escape that " +
                "closed it opened the settings again.");

            partnerInput.Set(Vector2.zero, Escape);
            yield return Until(() => settings.IsOpen, "Player 2's Escape did not open the settings");
            partnerInput.Release();
            yield return Press(CommandButtons.Pause);
            Assert.That(settings.IsOpen, Is.False, "Only the one who paused could let the game go on.");
        }

        /// <summary>Drops the starter knife beside the player and grabs it, so the sack holds exactly
        /// one known item in cell 0.</summary>
        private IEnumerator TakeAKnife()
        {
            int before = _bag.Inventory.SlotsUsed;
            Vector3 where = _player.Position + new Vector3(1.5f, 0f, 0f);
            _driver.SpawnDebugDrop(where, _driver.RollDebugItem(KnifeDefinitionId, 2.2f));
            yield return null;
            yield return WalkTo(where, "the knife");
            yield return Until(() => HudSays("Loot Canvas", "Damage") && HudSays("Loot Canvas", "Take"), "the knife's card never came up");
            PhoneSizes.AssertOn("Loot Canvas");
            PhoneSizes.AssertOn("Player Canvas");
            yield return Press(CommandButtons.Light);
            yield return Until(() => _bag.Inventory.SlotsUsed > before, "the knife was never taken");
            Assert.That(_bag.Inventory.SlotsUsed, Is.EqualTo(1),
                "The sack did not start empty, so the knife is not the only item in cell 0.");
        }

        /// <summary>Waits for a burst, then checks its coins travel from one end of the counter toward the other.
        /// The coins first drawn are followed to the end of the wait, each told apart by its size, which a coin
        /// keeps all its life. A mean over whichever coins happen to be drawn would mix in where each later coin
        /// starts along the counter, a spread as wide as the distance the first ones travel.</summary>
        private IEnumerator CoinsFly(ParticleSystem[] coins, Vector3 from, Vector3 to, string what)
        {
            var first = new Dictionary<float, Vector3>();
            for (float waited = 0f; waited < 0.5f && CoinsAt(coins, first) == 0; waited += Time.deltaTime)
            {
                yield return null;
            }

            int thrown = CoinsDrawn(coins);
            for (float waited = 0f; waited < 0.45f; waited += Time.deltaTime)
            {
                yield return null;
                thrown = Mathf.Max(thrown, CoinsDrawn(coins));
            }

            Assert.That(thrown, Is.GreaterThanOrEqualTo(3), $"{what} drew at most {thrown} coins at once.");
            Assert.That(first, Is.Not.Empty, $"{what} drew nothing within 0.5 s.");
            var later = new Dictionary<float, Vector3>();
            CoinsAt(coins, later);
            Vector3 moved = Vector3.zero;
            foreach (KeyValuePair<float, Vector3> coin in first)
            {
                Assert.That(later.TryGetValue(coin.Key, out Vector3 now), Is.True, $"{what} were gone within 0.45 s.");
                moved += now - coin.Value;
            }

            moved /= first.Count;
            Vector3 way = to - from;
            way.y = 0f;
            moved.y = 0f;
            Assert.That(Vector3.Dot(moved, way.normalized), Is.GreaterThan(0.2f),
                $"{what} did not fly from {from} toward {to}: they moved {moved}.");
        }

        private IEnumerator CoinsGone(ParticleSystem[] coins, string what)
        {
            for (float waited = 0f; waited < 3f && CoinsDrawn(coins) > 0; waited += Time.deltaTime)
            {
                yield return null;
            }

            Assert.That(CoinsDrawn(coins), Is.Zero, $"{CoinsDrawn(coins)} of {what}'s coins are still lying around after 3 s.");
        }

        private int CoinsAt(ParticleSystem[] coins, Dictionary<float, Vector3> into)
        {
            into.Clear();
            foreach (ParticleSystem system in coins)
            {
                int count = system.GetParticles(_coin);
                for (int i = 0; i < count; i++)
                {
                    into[_coin[i].startSize3D.y] = _coin[i].position;
                }
            }

            return into.Count;
        }

        // ── Helpers ──────────────────────────────────────────────────────────────────

        /// <summary>The nearest chest: a stage carries one per checkpoint room (D48), and only the one in the room past this
        /// arena's gate can be walked to.</summary>
        private WorldInteractable Chest() => Object.FindObjectsByType<WorldInteractable>().Where(each => each.Kind == InteractionKind.Chest)
            .OrderBy(each => Mathf.Abs(each.Position.x - _player.Position.x)).First();

        private bool ChestIsOpen => _driver.TryGetOpenScreen(0, out _);

        private IEnumerator OpenTheChest()
        {
            yield return WalkTo(Chest().Position, "the chest");
            yield return Press(OpenPress);
            yield return Until(() => ChestIsOpen, "the chest screen never opened");
        }

        private static Component OpenChestScreen()
        {
            System.Type type = typeof(ChestScreenHost).Assembly.GetType("BattleBomb.UI.Chest.ChestScreen");
            Object[] found = Object.FindObjectsByType(type);
            Assert.That(found, Has.Length.EqualTo(1), "Expected exactly one open chest screen.");
            return (Component)found[0];
        }

        /// <summary>The grid cells drawing the cursor's ring — where the screen itself shows the
        /// cursor. The screen is internal to the UI assembly, so this reads it by reflection.</summary>
        private static List<string> CursorCells(Component screen)
        {
            var cells = (IList)screen.GetType().GetField("_cells", Hidden).GetValue(screen);
            var names = new List<string>();
            foreach (object cell in cells)
            {
                var ring = (Image)cell.GetType().GetField("_focusRing", Hidden).GetValue(cell);
                if (ring.enabled)
                {
                    names.Add(((RectTransform)cell.GetType().GetProperty("Root", Hidden).GetValue(cell)).name);
                }
            }

            return names;
        }

        private static RectTransform Named(Component screen, string name, string parent)
        {
            foreach (RectTransform rect in screen.GetComponentsInChildren<RectTransform>(false))
            {
                if (rect.name == name && rect.parent != null && rect.parent.name == parent)
                {
                    return rect;
                }
            }

            Assert.Fail($"No active '{name}' under '{parent}' on the chest screen.");
            return null;
        }

        private IEnumerator Press(CommandButtons button) => Tap(_input, Vector2.zero, button);

        /// <summary>One push of the stick: a single menu step, released well before the repeat.</summary>
        private IEnumerator Push(Vector2 direction) => Tap(_input, direction, CommandButtons.None);

        private IEnumerator WalkTo(Vector3 target, string what) =>
            Walk(_player, move => _input.Set(move, CommandButtons.None), target, 0.45f, what);
    }
}
