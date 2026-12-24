using System;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Session;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Chest
{
    /// <summary>
    /// Which button does what in a fight (`design/hud-menus/controls.html`), and where to change it; every menu shows its own
    /// along its foot. Controller and keyboard always show side by side, because a couch can hold both, and a change is for the
    /// whole machine. A phone only reads it.
    /// </summary>
    internal sealed class ControlsPage
    {
        private const float Pitch = 122f;
        private const float ThinPitch = 57f;
        private const float Gap = 6f;
        private const float Column = 300f;
        private const float Inside = 1648f;

        private static readonly InputFamily[] Families = { InputFamily.Gamepad, InputFamily.Keyboard };

        private static readonly (string Name, string Note, PromptKey Key)[] Fighting =
        {
            ("Move", null, PromptKey.Move),
            ("Light attack", "Also takes loot, opens chests and revives a friend", PromptKey.Light),
            ("Heavy attack", "Hold to charge it", PromptKey.Heavy),
            ("Jump", null, PromptKey.Jump),
            ("Magic", "With Down: a burst all round you. In the air: a second jump", PromptKey.Magic),
            ("Quick item", "Drinks the potion, or uses the gear, in your quick slot", PromptKey.QuickUse),
            ("Pause", null, PromptKey.Pause),
        };

        private sealed class Cell
        {
            internal InputFamily Family;
            internal PromptKey Key;
            internal Image Edge;
            internal PromptRow Badges;
            internal Text Ask;
        }

        private readonly GameSession _session;
        private readonly Action _closed;
        private readonly GameObject _page;
        private readonly Button _reset;
        private readonly PromptRow _promptRow;
        private readonly List<Cell> _cells = new List<Cell>();
        private readonly List<Cell> _changeable;

        private MenuStick _stick;
        private Vector2Int _cursor;
        private ButtonListener _listener;
        private Cell _asked;
        private bool _isRefused;
        private bool _isLettingGo;

        internal ControlsPage(Transform canvas, GameSession session, Action closed, bool isPhone)
        {
            _session = session;
            _closed = closed;
            RectTransform page = UiBuild.Page("Controls", canvas, UiBuild.Bed);
            _page = page.parent.gameObject;
            UiBuild.Heading(page, "CONTROLS");
            RectTransform board = UiBuild.Framed("Board", page, UiBuild.Board, UiBuild.Brass, 20f).rectTransform;
            UiBuild.Pin(board, 100f, 124f, 1720f, 800f);
            for (int i = 0; i < Families.Length; i++)
            {
                UiBuild.Caps("Head", board, i == 0 ? "CONTROLLER" : "KEYBOARD", UiBuild.Brass, TextAnchor.MiddleLeft)
                    .At(ColumnAt(i) + 60f, 16f, Column, 40f);
            }

            float y = 62f;
            foreach ((string name, string note, PromptKey key) in Fighting)
            {
                bool canChange = ButtonChoices.CanChange(key);
                float height = (canChange ? Pitch : ThinPitch) - Gap;
                RectTransform row = UiBuild.Round(name, board, UiBuild.BoardDeep, 14f).rectTransform;
                UiBuild.Pin(row, 36f, y, Inside, height);
                y += height + Gap;
                UiBuild.Label("Name", row, name, 36, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Ui)
                    .At(24f, note != null ? 16f : 0f, 900f, note != null ? 42f : height).fontStyle = FontStyle.Bold;
                if (note != null)
                {
                    UiBuild.Label("Note", row, note, UiBuild.MinText, UiBuild.Muted, TextAnchor.MiddleLeft, UiBuild.Ui).At(24f, 60f, 1000f, 38f);
                }

                for (int i = 0; i < Families.Length; i++)
                {
                    _cells.Add(BuildCell(row, ColumnAt(i) - 36f, height, Families[i], key, canChange && !isPhone));
                }
            }

            _changeable = _cells.Where(cell => cell.Edge != null).ToList();
            UiBuild.FootButton(page, "Back", 0, Back);
            _promptRow = PromptRow.AtFoot(page);
            if (!isPhone)
            {
                _reset = UiBuild.FootButton(page, "Reset all", 1, Reset);
            }

            _page.SetActive(false);
        }

        internal bool IsOpen => _page.activeSelf;

        private int ResetRow => _changeable.Count / Families.Length;

        private static float ColumnAt(int column) => 36f + Inside - Column * (Families.Length - column);

        internal void Open()
        {
            _cursor = Vector2Int.zero;
            _page.SetActive(true);
        }

        internal void Close()
        {
            StopAsking();
            _isLettingGo = false;
            _page.SetActive(false);
        }

        internal void Step(in PlayerCommand command, InputFamily family)
        {
            MenuPress press = MenuPress.From(command);
            Vector2Int step = _stick.Step(command.Move);
            if (_listener != null)
            {
                Listen();
            }

            // The press that answered is the menu's too, until it is let go.
            if (_listener == null && !(_isLettingGo &= MenuPress.AnyHeld(command)))
            {
                if (press.Back || press.Pause)
                {
                    Back();
                }
                else if (_reset != null)
                {
                    _cursor = new Vector2Int((_cursor.x + step.x + Families.Length) % Families.Length, SettingsRows.Step(_cursor.y, step.y, ResetRow + 1));
                    if (press.Confirm && _cursor.y == ResetRow)
                    {
                        Reset();
                    }
                    else if (press.Confirm)
                    {
                        Ask(_changeable[_cursor.y * Families.Length + _cursor.x]);
                    }
                }
            }

            Paint(family);
        }

        private void Ask(Cell cell)
        {
            StopAsking();
            int at = _changeable.IndexOf(cell);
            _cursor = new Vector2Int(at % Families.Length, at / Families.Length);
            _asked = cell;
            _listener = new ButtonListener(cell.Family);
        }

        private void Listen()
        {
            if (_listener.IsCalledOff)
            {
                StopAsking();
            }
            else if (_listener.Heard != null && MachineButtons.Choices.Choose(_asked.Family, _asked.Key, _listener.Heard))
            {
                StopAsking();
                _session?.KeepSettings();
            }
            else if (_listener.Heard != null)
            {
                Ask(_asked);
                _isRefused = true;
            }
        }

        private void StopAsking()
        {
            _isLettingGo = _listener != null;
            _isRefused = false;
            _listener?.Dispose();
            _listener = null;
        }

        private void Reset()
        {
            StopAsking();
            _cursor.y = ResetRow;
            MachineButtons.Choices.Reset();
            _session?.KeepSettings();
        }

        private void Back()
        {
            Close();
            _closed();
        }

        private Cell BuildCell(RectTransform row, float x, float height, InputFamily family, PromptKey key, bool canChange)
        {
            var cell = new Cell { Family = family, Key = key };
            RectTransform box;
            if (canChange)
            {
                Button button = UiBuild.Button(row, $"{family} {key}", x + 40f, 8f, Column - 56f, height - 16f, UiBuild.MinText, () => Ask(cell));
                cell.Edge = button.image;
                cell.Ask = button.GetComponentInChildren<Text>();
                cell.Ask.font = UiBuild.Ui;
                cell.Ask.color = UiBuild.Gold;
                box = cell.Edge.rectTransform;
            }
            else
            {
                box = UiBuild.Rect(family.ToString(), row);
                UiBuild.Pin(box, x + 40f, 0f, Column - 40f, height);
            }

            cell.Badges = new PromptRow(box, isPage: true);
            cell.Badges.Place(0f, 1f, 20f, (box.sizeDelta.y - PromptRow.PageHeight) * 0.5f, 0f);
            return cell;
        }

        private void Paint(InputFamily family)
        {
            foreach (Cell cell in _cells)
            {
                bool isAsked = _listener != null && cell == _asked;
                cell.Badges.Show(isAsked ? Array.Empty<Prompt>() : Pictures(cell.Family, cell.Key), cell.Family);
                if (cell.Edge != null)
                {
                    int at = _changeable.IndexOf(cell);
                    cell.Edge.color = at == _cursor.y * Families.Length + _cursor.x ? UiBuild.Gold : UiBuild.BrassDim;
                    cell.Ask.text = !isAsked ? string.Empty : _isRefused ? "Not that one" : cell.Family == InputFamily.Gamepad ? "Press a button" : "Press a key";
                }
            }

            if (_reset != null)
            {
                UiBuild.Mark(_reset, _cursor.y == ResetRow);
            }

            _promptRow.Show(
                _listener != null ? new[] { new Prompt(PromptKey.Pause, "Leave it as it was") }
                : _reset == null ? new[] { new Prompt(PromptKey.Back, "Back") }
                : new[] { new Prompt(PromptKey.Move, "Move"), new Prompt(PromptKey.Confirm, _cursor.y == ResetRow ? "Choose" : "Change"), new Prompt(PromptKey.Back, "Back") },
                family);
        }

        /// <summary>One action's buttons on one device. Moving is spelled out, where a hint row draws a blank stick.</summary>
        private static Prompt[] Pictures(InputFamily family, PromptKey key)
        {
            PromptGlyph glyph = MachineButtons.Glyph(family, key);
            if (key != PromptKey.Move)
            {
                return new[] { new Prompt(glyph) };
            }

            string[] labels = family == InputFamily.Gamepad ? new[] { "Left stick" } : new[] { glyph.Label, "Arrows" };
            return labels.Select(label => new Prompt(new PromptGlyph(label, GlyphShape.Square, glyph.Tone))).ToArray();
        }
    }
}
