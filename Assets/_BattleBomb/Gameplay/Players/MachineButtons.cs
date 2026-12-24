using System;
using BattleBomb.Core.Players;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Utilities;

namespace BattleBomb.Gameplay.Players
{
    /// <summary>The buttons in use on this machine. Every seat binds them and every prompt draws them, so the two always agree.</summary>
    public static class MachineButtons
    {
        /// <summary>The settings' own, once a session has read them.</summary>
        public static ButtonChoices Choices { get; internal set; } = new ButtonChoices();

        public static PromptGlyph[] Glyphs(InputFamily family, PromptKey action) => PromptGlyphs.For(family, action, Choices, Printed);

        /// <summary>The pictures for a controller nobody has pressed yet: a PlayStation's when no other kind is plugged in.</summary>
        public static InputFamily PadFamily
        {
            get
            {
                InputFamily family = InputFamily.Gamepad;
                foreach (Gamepad pad in Gamepad.all)
                {
                    family = FamilyOf(pad);
                    if (family == InputFamily.Gamepad)
                    {
                        break;
                    }
                }

                return family;
            }
        }

        internal static InputFamily FamilyOf(InputDevice device) =>
            device is DualShockGamepad ? InputFamily.PlayStation : device is Gamepad ? InputFamily.Gamepad : InputFamily.Keyboard;

        /// <summary>A key goes by its place, and keyboards differ in what they print there.</summary>
        private static string Printed(string key)
        {
            string name = Keyboard.current?.TryGetChildControl<KeyControl>(key)?.displayName;
            return name != null && name.Length == 1 ? name.ToUpperInvariant() : null;
        }
    }

    /// <summary>Waits for the next button pressed on any device of one kind, whoever's it is, for the page that changes them.
    /// Escape or Start, on anything, calls it off.</summary>
    public sealed class ButtonListener : IDisposable
    {
        private readonly InputFamily _family;
        private readonly IDisposable _ears;

        public ButtonListener(InputFamily family)
        {
            _family = family;
            _ears = InputSystem.onAnyButtonPress.Call(Hear);
        }

        /// <summary>The button's name, or null until there is one.</summary>
        public string Heard { get; private set; }

        public bool IsCalledOff { get; private set; }

        public void Dispose() => _ears.Dispose();

        private void Hear(InputControl button)
        {
            bool isPad = button.device is Gamepad;
            if (Heard != null || IsCalledOff || !(isPad || button.device is Keyboard))
            {
                return;
            }

            IsCalledOff = button.name == (isPad ? "start" : "escape");
            if (!IsCalledOff && isPad == (_family == InputFamily.Gamepad))
            {
                Heard = button.name;
            }
        }
    }
}
