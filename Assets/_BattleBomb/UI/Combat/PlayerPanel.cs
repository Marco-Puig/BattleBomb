using BattleBomb.Core.Items;
using BattleBomb.Core.Players;
using BattleBomb.Core.Progression;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.UI.Chest;
using BattleBomb.UI.Frontend;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// One player's head, points to spend, name, level, health, mana, XP and quick item. Big enough for a phone (D5), so the bars carry no numbers. The
    /// line on the mana is what a splash costs: red while there is too little (D39). Each piece is touched only when it changes.
    /// </summary>
    internal sealed class PlayerPanel
    {
        private const float Bars = 380f;
        private const float BarsAt = 132f;
        private const float Slot = 100f;

        private const float Badge = 48f;

        private static readonly Color Mana = new Color32(0x4D, 0x8C, 0xFF, 0xFF);
        private static readonly Color Shine = new Color32(0xEF, 0x8A, 0x80, 0xFF);

        private readonly Image _edge;
        private readonly RawImage _head;
        private readonly Text _name;
        private readonly BadgeView _badge;
        private readonly Image _levelTag;
        private readonly Text _level;
        private readonly Image _pointsTag;
        private readonly Text _points;
        private readonly Image _health;
        private readonly Text _down;
        private readonly Image _mana;
        private readonly Image _cost;
        private readonly Image _xp;
        private readonly GameObject _slot;
        private readonly Image _icon;
        private readonly Image _cooling;
        private readonly Text _count;
        private readonly HudPrompt _button;

        private CharacterDefinition _hero;
        private bool _isDown;
        private int _shownLevel;
        private int _shownPoints = -1;
        private (int, QualityRank)? _shownItem;
        private int _shownCount = -1;

        internal PlayerPanel(RectTransform parent, int place)
        {
            _edge = UiBuild.Framed($"Player {place + 1}", parent, UiBuild.Board, UiBuild.Brass, 20f, 3f);
            RectTransform box = UiBuild.Pin(_edge.rectTransform, 28f, 24f, BarsAt + Bars + Slot + 30f, 132f);
            box.anchorMin = box.anchorMax = new Vector2(place * 0.5f, 1f);

            _head = HeroCard.Ring(box, 14f, 13f, 106f, 4f, UiBuild.Brass, out _);
            _name = UiBuild.Label("Name", box, string.Empty, 40, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Display)
                .At(BarsAt, 10f, Bars - 96f - Badge, 38f);
            _badge = new BadgeView(box, BarsAt + Bars - 96f - Badge, 7f, 44f);
            _levelTag = UiBuild.Round("Level", box, UiBuild.Gold, 12f);
            UiBuild.Pin(_levelTag.rectTransform, BarsAt + Bars - 96f, 10f, 96f, 38f);
            _level = UiBuild.Label("Text", _levelTag.transform, string.Empty, 32, UiBuild.OnBrass, TextAnchor.MiddleCenter, UiBuild.Display);
            _level.verticalOverflow = VerticalWrapMode.Overflow;

            _pointsTag = UiBuild.Framed("Points", box, UiBuild.Gold, UiBuild.Board, 12f, 3f);
            UiBuild.Pin(_pointsTag.rectTransform, 76f, 84f, 52f, 40f);
            _points = UiBuild.Label("Text", _pointsTag.transform, string.Empty, UiBuild.MinText, UiBuild.OnBrass, TextAnchor.MiddleCenter, UiBuild.Display);
            _points.verticalOverflow = VerticalWrapMode.Overflow;

            _health = Bar(box, "Health", 54f, 34f, UiBuild.Down);
            RectTransform shine = UiBuild.Round("Shine", _health.transform, Shine, 5f).rectTransform;
            UiBuild.Place(shine, 0f, 0.7f, 1f, 0.9f);
            shine.offsetMin = new Vector2(10f, 0f);
            shine.offsetMax = new Vector2(-10f, 0f);
            _down = UiBuild.Caps("Down", _health.transform.parent, "DOWN", UiBuild.Down, TextAnchor.MiddleCenter);
            _mana = Bar(box, "Mana", 92f, 16f, Mana);
            _cost = UiBuild.Box("Cost", _mana.transform.parent, UiBuild.Bone);
            _xp = Bar(box, "XP", 112f, 8f, UiBuild.Gold);

            Image slot = UiBuild.Framed("Quick item", box, UiBuild.BoardDeep, UiBuild.BrassDim, 16f, 3f);
            _slot = slot.gameObject;
            UiBuild.Pin(slot.rectTransform, BarsAt + Bars + 16f, 22f, Slot, Slot);
            _icon = UiBuild.Box("Icon", slot.transform, Color.white);
            _icon.preserveAspect = true;
            UiBuild.Place(_icon.rectTransform, 0.06f, 0.04f, 0.94f, 0.84f);
            _cooling = UiBuild.Round("Cooling", slot.transform, new Color(UiBuild.Well.r, UiBuild.Well.g, UiBuild.Well.b, 0.8f), 13f);
            _count = UiBuild.Legible(UiBuild.Label("Count", slot.transform, string.Empty, 40, UiBuild.Bone, TextAnchor.LowerRight, UiBuild.Display));
            _count.rectTransform.offsetMax = new Vector2(-7f, 0f);
            _button = new HudPrompt(slot.transform);
            _button.Place.anchorMin = _button.Place.anchorMax = new Vector2(0.5f, 1f);
            _button.Place.anchoredPosition = new Vector2(0f, -22f);
            Paint();
        }

        internal void SetShown(bool isShown) => _edge.gameObject.SetActive(isShown);

        internal void Show(CharacterActor knight, SimulationDriver driver)
        {
            if (_hero != knight.Definition || _isDown != knight.Condition.IsDown)
            {
                _hero = knight.Definition;
                _isDown = knight.Condition.IsDown;
                Paint();
            }

            Fill(_health, knight.Condition.Health.Current / knight.Condition.Health.Max);
            Fill(_mana, knight.Mana.Fraction);
            float cost = knight.Mana.Max > 0f ? knight.SplashManaCost / knight.Mana.Max : 0f;
            _cost.enabled = cost > 0f && cost <= 1f;
            _cost.color = knight.Mana.Fraction >= cost ? UiBuild.Bone : UiBuild.Down;
            if (_cost.rectTransform.anchorMin.x != cost)
            {
                UiBuild.Place(_cost.rectTransform, cost, 0f, cost, 1f);
                _cost.rectTransform.sizeDelta = new Vector2(4f, 0f);
            }

            PlayerInventory bag = knight.GetComponent<PlayerInventory>();
            if (bag == null)
            {
                return;
            }

            XpLedger ledger = bag.Ledger;
            float toNext = ledger.Level < bag.Curve.MaxLevel ? bag.Curve.XpToNext(ledger.Level, ledger.PrestigeCount) : 0f;
            Fill(_xp, toNext > 0f ? ledger.XpIntoLevel / toNext : 1f);
            _badge.Show(new PrestigeBadge(ledger.PrestigeCount, ledger.Level));
            if (_shownLevel != ledger.Level)
            {
                _shownLevel = ledger.Level;
                _level.text = $"Lv {ledger.Level}";
            }

            // A guest holds its own sack only (D61): its partner's potions are in the host's.
            bool isKnown = !driver.IsReplica || driver.Players.IsLocal(knight.PlayerId);
            _slot.SetActive(isKnown);
            int points = isKnown ? ledger.UnspentPoints : 0;
            if (_shownPoints != points)
            {
                _shownPoints = points;
                _pointsTag.gameObject.SetActive(points > 0);
                _points.text = $"+{points}";
            }

            if (isKnown)
            {
                ShowQuickItem(knight, bag.Inventory, driver);
            }
        }

        private void ShowQuickItem(CharacterActor knight, Inventory inventory, SimulationDriver driver)
        {
            ItemInstance item = inventory.QuickStack.Item;
            var id = (item.DefinitionId, item.Quality);
            if (_shownItem != id)
            {
                _shownItem = id;
                ItemPicture icon = driver.ItemIcons.For(item);
                _icon.enabled = !item.IsEmpty;
                _icon.Draw(icon);
                _icon.sprite = icon.Drawing != null ? icon.Drawing : UiBuild.Hatch;
            }

            int count = item.IsConsumable ? inventory.QuickCount : 0;
            if (_shownCount != count)
            {
                _shownCount = count;
                _count.text = count > 0 ? $"×{count}" : string.Empty;
            }

            int whole = item.HasActive ? item.ActiveCooldownSteps : knight.Definition.QuickUseCooldownSteps;
            float left = !item.IsEmpty && whole > 0 ? Mathf.Clamp01(inventory.QuickCooldownRemaining / (float)whole) : 0f;
            _cooling.enabled = left > 0f;
            if (_cooling.enabled)
            {
                UiBuild.Place(_cooling.rectTransform, 0f, 0f, 1f, left, 3f);
            }

            // The button is of use only to whoever sits here.
            bool hasButton = !item.IsEmpty && driver.Players.IsLocal(knight.PlayerId);
            _button.Place.gameObject.SetActive(hasButton);
            if (hasButton)
            {
                _button.Show(PromptKey.QuickUse, driver.Players.FamilyOf(knight.PlayerId));
            }
        }

        private void Paint()
        {
            Texture ko = _isDown && _hero != null ? _hero.Drawing(HeroDrawing.HeadKo) : null;
            _head.texture = ko != null ? ko : _hero != null ? _hero.Drawing(HeroDrawing.HeadNeutral) : null;
            _head.enabled = _head.texture != null;
            _name.text = _hero != null ? _hero.DisplayName : string.Empty;
            _name.color = _isDown ? UiBuild.Muted : UiBuild.Bone;
            _edge.color = _isDown ? UiBuild.Down : UiBuild.Brass;
            _levelTag.color = _isDown ? UiBuild.BrassDim : UiBuild.Gold;
            _down.enabled = _isDown;
        }

        private static Image Bar(Transform parent, string name, float y, float height, Color color)
        {
            Image well = UiBuild.Round(name, parent, UiBuild.Well, height * 0.5f);
            UiBuild.Pin(well.rectTransform, BarsAt, y, Bars, height);
            Image fill = UiBuild.Round("Fill", well.transform, color, height * 0.5f);
            UiBuild.SetFill(fill, 0f);
            return fill;
        }

        /// <summary>In whole pixels, so mana that trickles back does not redraw the panel every frame.</summary>
        private static void Fill(Image bar, float share)
        {
            float to = Mathf.Ceil(Mathf.Clamp01(share) * Bars) / Bars;
            if (bar.rectTransform.anchorMax.x != to)
            {
                UiBuild.SetFill(bar, to);
            }
        }
    }
}
