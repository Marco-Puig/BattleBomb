using System;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Players;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Session;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Chest
{
    /// <summary>
    /// The settings (`design/hud-menus/settings.html`), from the title and from the pause menu. The machine's own it changes
    /// itself; the switches that belong to a run are its opener's. How the machine draws has a page of its own, made of the same rows.
    /// </summary>
    internal sealed class SettingsPage
    {
        private const float Width = 840f;
        private const float Height = 104f;
        private const int Column = 5;

        private readonly IReadOnlyList<SettingsRow> _rows;
        private readonly Func<SettingsRow, bool> _isOn;
        private readonly Action<SettingsRow> _toggle;
        private readonly GameSession _session;
        private readonly GameObject _page;
        private readonly GameObject _controls;
        private readonly SettingsPage _display;
        private readonly DisplayPicker _picker;
        private readonly Action _closed;
        private readonly Image[] _edges;
        private readonly Text[] _values;
        private readonly PromptRow _promptRow;
        private readonly List<Prompt> _prompts = new List<Prompt>();

        private MenuStick _stick;
        private int _cursor;

        internal SettingsPage(
            Transform canvas, GameSession session, IReadOnlyList<SettingsRow> rows,
            Func<SettingsRow, bool> isOn = null, Action<SettingsRow> toggle = null)
            : this(canvas, session, rows, "SETTINGS")
        {
            _isOn = isOn;
            _toggle = toggle;
            _controls = ControlsPage.Build(canvas, Back);
            _controls.SetActive(false);
            _display = new SettingsPage(
                canvas, session, SettingsRows.DisplayFor(Application.isMobilePlatform), "DISPLAY", () => _page.SetActive(true));
        }

        private SettingsPage(Transform canvas, GameSession session, IReadOnlyList<SettingsRow> rows, string heading, Action closed = null)
        {
            _session = session;
            _rows = rows;
            _closed = closed;
            _edges = new Image[rows.Count];
            _values = new Text[rows.Count];

            RectTransform page = UiBuild.Page(heading, canvas, UiBuild.Bed);
            _page = page.parent.gameObject;
            UiBuild.Heading(page, heading);
            for (int i = 0; i < rows.Count; i++)
            {
                BuildRow(page, i);
            }

            UiBuild.FootButton(page, "Back", 0, Back);
            _promptRow = PromptRow.AtFoot(page);
            if (rows.Contains(SettingsRow.Resolution))
            {
                _picker = new DisplayPicker(canvas, page, session);
            }

            _page.SetActive(false);
        }

        internal bool IsOpen => _page.activeSelf || (_controls != null && _controls.activeSelf) || (_display != null && _display.IsOpen);

        internal void Open()
        {
            _cursor = 0;
            _page.SetActive(true);
            _picker?.Open();
        }

        internal void Close()
        {
            _page.SetActive(false);
            _picker?.Close();
            _display?.Close();
            if (_controls != null)
            {
                _controls.SetActive(false);
            }
        }

        internal void Step(in PlayerCommand command, InputFamily family)
        {
            if (_display != null && _display.IsOpen)
            {
                _display.Step(command, family);
                return;
            }

            MenuPress press = MenuPress.From(command);
            Vector2Int step = _stick.Step(command.Move);
            if (_picker != null && _picker.IsAsking)
            {
                _picker.Answer(press, step);
            }
            else if (press.Back || press.Pause)
            {
                Back();
            }
            else if (_page.activeSelf)
            {
                _cursor = SettingsRows.Step(_cursor, step.y, _rows.Count);
                if (press.Confirm && _picker != null && _picker.IsNew && IsPicked(_rows[_cursor]))
                {
                    _picker.Try();
                }
                else if (press.Confirm || (step.x != 0 && HasSteps(_rows[_cursor])))
                {
                    Change(_cursor, press.Confirm ? 1 : step.x);
                }
            }

            Paint(family);
        }

        private static bool HasSteps(SettingsRow row) => IsPicked(row) || row == SettingsRow.DamageNumbers || row == SettingsRow.Volume
            || row == SettingsRow.FrameCap || row == SettingsRow.ScreenShake;

        /// <summary>Picked first and then tried, and its value is long.</summary>
        private static bool IsPicked(SettingsRow row) => row == SettingsRow.WindowMode || row == SettingsRow.Resolution;

        private void Back()
        {
            bool wasControls = _controls != null && _controls.activeSelf;
            Close();
            _page.SetActive(wasControls);
            _closed?.Invoke();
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

                case SettingsRow.Display:
                    _page.SetActive(false);
                    _display.Open();
                    return;

                case SettingsRow.BugReport:
                    BugReport.Write();
                    return;

                case SettingsRow.WindowMode:
                    _picker.Turn();
                    return;

                case SettingsRow.Resolution:
                    _picker.Resize(by);
                    return;

                case SettingsRow.VSync:
                    settings.SwitchVSync();
                    break;

                case SettingsRow.FrameCap:
                    settings.StepFrameCap(by);
                    break;

                case SettingsRow.ScreenShake:
                    settings.StepScreenShake(by);
                    break;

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
            float wide = IsPicked(kind) ? 320f : 160f;
            _values[row] = UiBuild.Label("Value", button.transform, string.Empty, 40, UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Display)
                .At(Width - 120f - wide, 0f, wide, Height);
            for (int side = 0; HasSteps(kind) && side < 2; side++)
            {
                int by = side * 2 - 1;
                UiBuild.Button(button.transform, by < 0 ? "<" : ">", side == 0 ? Width - 208f - wide : Width - 112f, 12f, 80f, 80f, 40, () => Change(row, by));
            }
        }

        private void Paint(InputFamily family)
        {
            LocalSettings settings = GameSession.SettingsOf(_session);
            for (int i = 0; i < _rows.Count; i++)
            {
                _edges[i].color = i == _cursor ? UiBuild.Gold : UiBuild.BrassDim;
                switch (_rows[i])
                {
                    case SettingsRow.DamageNumbers:
                        _values[i].text = LocalSettings.DamageNumberSizes[settings.DamageNumbers];
                        break;

                    case SettingsRow.Volume:
                        _values[i].text = settings.Volume + "%";
                        break;

                    case SettingsRow.WindowMode:
                        _values[i].text = _picker.Choice.IsWindow ? "Window" : "Full screen";
                        break;

                    case SettingsRow.Resolution:
                        _values[i].text = $"{_picker.Choice.Width} x {_picker.Choice.Height}";
                        break;

                    case SettingsRow.FrameCap:
                        // Vsync sets the pace while it is on, whatever this says.
                        _values[i].text = settings.FrameCap > 0 ? settings.FrameCap.ToString() : "None";
                        _values[i].color = settings.IsVSync ? UiBuild.Muted : UiBuild.Bone;
                        break;

                    case SettingsRow.ScreenShake:
                        _values[i].text = LocalSettings.ScreenShakes[settings.ScreenShake];
                        break;

                    case SettingsRow.Controls:
                    case SettingsRow.Display:
                    case SettingsRow.BugReport:
                    case SettingsRow.GrantTestLoot:
                        break;

                    default:
                        bool isOn = _rows[i] == SettingsRow.VSync ? settings.IsVSync : _isOn(_rows[i]);
                        _values[i].text = isOn ? "On" : "Off";
                        _values[i].color = isOn ? UiBuild.Up : UiBuild.Muted;
                        break;
                }
            }

            _picker?.Paint();
            bool isAsking = _picker != null && _picker.IsAsking;
            _prompts.Clear();
            _prompts.Add(new Prompt(PromptKey.Move, "Move"));
            _prompts.Add(new Prompt(PromptKey.Confirm, isAsking ? "Choose" : _picker != null && _picker.IsNew && IsPicked(_rows[_cursor]) ? "Apply" : "Change"));
            _prompts.Add(new Prompt(PromptKey.Back, isAsking ? "Go back" : "Back"));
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
                case SettingsRow.BugReport:
                    return Application.isMobilePlatform ? "Save a bug report" : "Save a bug report (F8)";
                case SettingsRow.WindowMode:
                    return "Window mode";
                case SettingsRow.VSync:
                    return "Vsync";
                case SettingsRow.FrameCap:
                    return "Most frames a second";
                case SettingsRow.ScreenShake:
                    return "Screen shake";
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
