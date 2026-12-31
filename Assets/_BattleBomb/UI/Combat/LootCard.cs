using System.Collections.Generic;
using BattleBomb.Core.Items;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.UI.Chest;
using BattleBomb.UI.Items;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// One player's card for a drop: its picture and name, each thing it gives with more or less than what they wear, whether their
    /// level is too low, and the button. With no room it says so instead. Written again only when the drop or their bag changes.
    /// </summary>
    internal sealed class LootCard
    {
        private const float Width = 470f;
        private const float Column = 450f;
        private const float RowsAt = 100f;
        private const float RowHeight = 40f;

        /// <summary>From here on the lines stand in two columns, so the card fits between the player panels and the knights.</summary>
        private const int WideFrom = 4;

        /// <summary>More would cover the fight: what is the same as worn goes first.</summary>
        private const int MostRows = 8;

        private readonly Image _edge;
        private readonly Image _frame;
        private readonly Image _icon;
        private readonly Text _name;
        private readonly Text[] _names = new Text[MostRows];
        private readonly Text[] _values = new Text[MostRows];
        private readonly Text[] _changes = new Text[MostRows];
        private readonly Text _full;
        private readonly Text _note;
        private readonly HudPrompt _take;
        private readonly List<CompareRow> _rows = new List<CompareRow>();

        private DropPickup _drop;
        private PlayerInventory _bag;
        private bool _isStale;

        internal LootCard(Transform parent)
        {
            _edge = UiBuild.Framed("Card", parent, UiBuild.Board, UiBuild.Brass, 20f, 3f);
            Root.anchorMin = Root.anchorMax = Vector2.one * 0.5f;
            Root.pivot = new Vector2(0.5f, 0f);

            _frame = UiBuild.Round("Frame", Root, UiBuild.Brass, 14f);
            UiBuild.Pin(_frame.rectTransform, 16f, 14f, 78f, 78f);
            UiBuild.Stretch(UiBuild.Round("Socket", _frame.transform, UiBuild.Well, 11f).rectTransform, 3f);
            _icon = UiBuild.Box("Icon", _frame.transform, Color.white);
            _icon.preserveAspect = true;
            UiBuild.Stretch(_icon.rectTransform, 9f);
            _name = UiBuild.Label("Name", Root, string.Empty, 38, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Display).At(108f, 14f, Width - 120f, 78f);
            for (int i = 0; i < MostRows; i++)
            {
                _names[i] = Line("Gives", UiBuild.Bone, TextAnchor.MiddleLeft);
                _values[i] = Line("Value", UiBuild.Bone, TextAnchor.MiddleRight);
                _changes[i] = Line("Change", UiBuild.Muted, TextAnchor.MiddleRight);
            }

            _full = UiBuild.Label("Full", Root, string.Empty, 52, UiBuild.Down, TextAnchor.MiddleCenter, UiBuild.Display).At(0f, RowsAt, Width, 60f);
            _note = Line("Note", UiBuild.Down, TextAnchor.MiddleLeft);
            _take = new HudPrompt(Root);
            _edge.gameObject.SetActive(false);
        }

        internal RectTransform Root => _edge.rectTransform;

        /// <summary>The card for this drop, or no card for none.</summary>
        internal void Show(DropPickup drop, CharacterActor knight, SimulationDriver driver)
        {
            _edge.gameObject.SetActive(drop != null);
            if (drop == null)
            {
                return;
            }

            if (_bag == null)
            {
                _bag = knight.GetComponent<PlayerInventory>();
                _bag.Changed += () => _isStale = true;
            }

            if (_drop != drop || _isStale)
            {
                _drop = drop;
                _isStale = false;
                Write(drop.Item, drop.IsSignature || _bag.Inventory.HasRoomFor(drop.Item), driver);
            }

            _take.Show(PromptKey.Light, driver.Players.FamilyOf(knight.PlayerId), "Take");
        }

        private void Write(in ItemInstance item, bool hasRoom, SimulationDriver driver)
        {
            float faint = hasRoom ? 1f : 0.45f;
            Color rank = QualityColors.For(item.Quality);
            ItemPicture icon = driver.ItemIcons.For(item);
            _edge.color = hasRoom ? rank : UiBuild.Down;
            _frame.color = rank * new Color(1f, 1f, 1f, faint);
            _icon.Draw(icon);
            _icon.sprite = icon.Drawing != null ? icon.Drawing : UiBuild.Hatch;
            _icon.color = new Color(1f, 1f, 1f, faint);
            _name.text = item.DisplayName;
            _name.color = QualityColors.TextFor(item.Quality) * new Color(1f, 1f, 1f, faint);

            _rows.Clear();
            if (hasRoom && item.IsConsumable)
            {
                _rows.Add(new CompareRow(item.Restores == RestoreKind.Mana ? "Mana" : "Health", item.ConsumableHealFraction, 0f, "F0", "%"));
            }
            else if (hasRoom)
            {
                ItemComparison.Build(item, _bag.Inventory.Loadout.Worn(item.Slot, _bag.Inventory.Loadout.WeakestPlace(item.Slot)), driver.Elements, _rows);
                _rows.RemoveAll(row => row.IsEmpty);
                for (int i = _rows.Count - 1; i >= 0 && _rows.Count > MostRows; i--)
                {
                    if (_rows[i].IsSame)
                    {
                        _rows.RemoveAt(i);
                    }
                }
            }

            int shown = Mathf.Min(_rows.Count, MostRows);
            bool isWide = shown >= WideFrom;
            int deep = isWide ? (shown + 1) / 2 : shown;
            for (int i = 0; i < MostRows; i++)
            {
                bool isOn = i < shown;
                _names[i].enabled = _values[i].enabled = isOn;
                _changes[i].enabled = isOn && !item.IsConsumable;
                if (isOn)
                {
                    float x = i / deep * Column;
                    float y = RowsAt + i % deep * RowHeight;
                    UiBuild.Pin(_names[i].rectTransform, x + 20f, y, 210f, RowHeight);
                    UiBuild.Pin(_values[i].rectTransform, x + 215f, y, 85f, RowHeight);
                    UiBuild.Pin(_changes[i].rectTransform, x + 300f, y, 140f, RowHeight);
                    _names[i].text = _rows[i].Name;
                    _values[i].text = _rows[i].Value;
                    _changes[i].text = _rows[i].Change;
                    _changes[i].color = _rows[i].IsSame ? UiBuild.Faint : _rows[i].IsBetter ? UiBuild.Up : UiBuild.Down;
                }
            }

            bool isTooHigh = hasRoom && item.RequiredLevel > _bag.Level;
            float height = RowsAt + (hasRoom ? deep * RowHeight : 60f);
            bool isStackFull = _bag.Inventory.IsStackFull(item);
            _full.text = hasRoom ? string.Empty : isStackFull ? $"YOU HAVE {_bag.Inventory.Rules.StackLimit}" : $"SACK FULL  {_bag.Inventory.SlotsUsed} / {_bag.Inventory.Rules.Capacity}";
            _note.enabled = isTooHigh || !hasRoom;
            _note.text = hasRoom ? $"Needs level {item.RequiredLevel}, you are {_bag.Level}" : isStackFull ? "Drink one to take another." : "Sell or combine at the chest to make room.";
            _note.color = hasRoom ? UiBuild.Down : UiBuild.Bone;

            _name.rectTransform.sizeDelta = new Vector2(Width - 120f + (isWide ? Column : 0f), 78f);

            // A wide card has room for the note beside the button.
            float note = !hasRoom ? 80f : isTooHigh && !isWide ? RowHeight : 0f;
            UiBuild.Pin(_note.rectTransform, 20f, height + (isWide ? 8f : 0f), Width - 40f, Mathf.Max(note, RowHeight));
            _take.Place.gameObject.SetActive(hasRoom);
            _take.Place.anchorMin = _take.Place.anchorMax = new Vector2(isTooHigh && isWide ? 0.75f : 0.5f, 0f);
            _take.Place.anchoredPosition = new Vector2(0f, 12f);
            Root.sizeDelta = new Vector2(isWide ? Width + Column : Width, height + note + (hasRoom ? 64f : 16f));
        }

        private Text Line(string name, Color color, TextAnchor anchor)
        {
            Text line = UiBuild.Label(name, Root, string.Empty, UiBuild.MinText, color, anchor, UiBuild.Ui);
            line.verticalOverflow = VerticalWrapMode.Overflow;
            return line;
        }
    }
}
