using System;
using System.Collections.Generic;
using BattleBomb.Core.Players;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Session;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Chest
{
    /// <summary>
    /// The settings (`design/hud-menus/settings.html`), from the title and from the pause menu. The machine's own it changes
    /// itself; the switches that belong to a run are its opener's.
    /// </summary>
    internal sealed class SettingsPage
    {
        private const float Width = 840f;
        private const float Height = 104f;
        private const int Column = 4;

        private readonly IReadOnlyList<SettingsRow> _rows;
        private readonly Func<SettingsRow, bool> _isOn;
        private readonly Action<SettingsRow> _toggle;
        private readonly GameSession _session;
        private readonly GameObject _page;
        private readonly GameObject _controls;
        private readonly Image[] _edges;
        private readonly Text[] _values;
        private readonly PromptRow _promptRow;
        private readonly List<Prompt> _prompts = new List<Prompt>();

        private MenuStick _stick;
        private int _cursor;

        internal SettingsPage(
            Transform canvas, GameSession session, IReadOnlyList<SettingsRow> rows,
            Func<SettingsRow, bool> isOn = null, Action<SettingsRow> toggle = null)
        {
            _session = session;
            _rows = rows;
            _isOn = isOn;
            _toggle = toggle;
            _edges = new Image[rows.Count];
            _values = new Text[rows.Count];

            RectTransform page = UiBuild.Page("Settings", canvas, UiBuild.Bed);
            _page = page.parent.gameObject;
            UiBuild.Heading(page, "SETTINGS");
            for (int i = 0; i < rows.Count; i++)
            {
                BuildRow(page, i);
            }

            UiBuild.FootButton(page, "Back", 0, Back);
            _promptRow = PromptRow.AtFoot(page);
            _controls = ControlsPage.Build(canvas, Back);
            _controls.SetActive(false);
            _page.SetActive(false);
        }

        internal bool IsOpen => _page.activeSelf || _controls.activeSelf;

        internal void Open()
        {
            _cursor = 0;
            _page.SetActive(true);
        }

        internal void Close()
        {
            _page.SetActive(false);
            _controls.SetActive(false);
        }

        internal void Step(in PlayerCommand command, InputFamily family)
        {
            MenuPress press = MenuPress.From(command);
            Vector2Int step = _stick.Step(command.Move);
            if (press.Back || press.Pause)
            {
                Back();
            }
            else if (_page.activeSelf)
            {
                _cursor = SettingsRows.Step(_cursor, step.y, _rows.Count);
                if (press.Confirm || (step.x != 0 && HasSteps(_rows[_cursor])))
                {
                    Change(_cursor, press.Confirm ? 1 : step.x);
                }
            }

            Paint(family);
        }

        private static bool HasSteps(SettingsRow row) => row == SettingsRow.DamageNumbers || row == SettingsRow.Volume;

        private void Back()
        {
            bool wasControls = _controls.activeSelf;
            Close();
            _page.SetActive(wasControls);
        }

        private void Change(int row, int by)
        {
            _cursor = row;
            LocalSettings settings = _session != null ? _session.Settings : new LocalSettings();
            switch (_rows[row])
            {
                case SettingsRow.Controls:
                    _page.SetActive(false);
                    _controls.SetActive(true);
                    return;

                case SettingsRow.DamageNumbers:
                    settings.StepDamageNumbers(by);
                    break;

                case SettingsRow.Volume:
                    settings.StepVolume(by);
                    break;

                default:
                    _toggle(_rows[row]);
                    return;
            }

            _session?.KeepSettings();
        }

        private void BuildRow(Transform page, int row)
        {
            SettingsRow kind = _rows[row];
            float x = _rows.Count > Column ? 100f + row / Column * (Width + 40f) : (1920f - Width) * 0.5f;
            Button button = UiBuild.Button(page, kind + " row", x, 160f + row % Column * 136f, Width, Height, 36, () => Change(row, 1));
            Text label = button.GetComponentInChildren<Text>();
            label.text = NameOf(kind);
            label.alignment = TextAnchor.MiddleLeft;
            label.font = UiBuild.Ui;
            UiBuild.StretchX(label.rectTransform, 32f);
            _edges[row] = button.image;
            _values[row] = UiBuild.Label("Value", button.transform, string.Empty, 40, UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Display)
                .At(Width - 280f, 0f, 160f, Height);
            for (int side = 0; HasSteps(kind) && side < 2; side++)
            {
                int by = side * 2 - 1;
                UiBuild.Button(button.transform, by < 0 ? "<" : ">", Width - 368f + side * 256f, 12f, 80f, 80f, 40, () => Change(row, by));
            }
        }

        private void Paint(InputFamily family)
        {
            for (int i = 0; i < _rows.Count; i++)
            {
                _edges[i].color = i == _cursor ? UiBuild.Gold : UiBuild.BrassDim;
                switch (_rows[i])
                {
                    case SettingsRow.DamageNumbers:
                        _values[i].text = LocalSettings.DamageNumberSizes[_session != null ? _session.Settings.DamageNumbers : 2];
                        break;

                    case SettingsRow.Volume:
                        _values[i].text = (_session != null ? _session.Settings.Volume : 0) + "%";
                        break;

                    case SettingsRow.Controls:
                    case SettingsRow.GrantTestLoot:
                        break;

                    default:
                        bool isOn = _isOn(_rows[i]);
                        _values[i].text = isOn ? "On" : "Off";
                        _values[i].color = isOn ? UiBuild.Up : UiBuild.Muted;
                        break;
                }
            }

            _prompts.Clear();
            _prompts.Add(new Prompt(PromptKey.Move, "Move"));
            _prompts.Add(new Prompt(PromptKey.Confirm, "Change"));
            _prompts.Add(new Prompt(PromptKey.Back, "Back"));
            _promptRow.Show(_prompts, family);
        }

        private static string NameOf(SettingsRow row)
        {
            switch (row)
            {
                case SettingsRow.AutoEquip:
                    return "Auto-equip upgrades";
                case SettingsRow.AutoSell:
                    return "Auto-sell when the sack is full";
                case SettingsRow.OpenToFriends:
                    return "Open to friends";
                case SettingsRow.DamageNumbers:
                    return "Damage numbers";
                case SettingsRow.GrantTestLoot:
                    return "[Debug] Give loot, coin and XP";
                case SettingsRow.TierOverlay:
                    return "[Debug] Tier numbers";
                default:
                    return row.ToString();
            }
        }
    }
}
