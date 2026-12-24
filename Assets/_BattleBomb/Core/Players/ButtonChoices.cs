using System;
using System.Linq;
using UnityEngine;

namespace BattleBomb.Core.Players
{
    /// <summary>
    /// The fight buttons as this machine's players chose them, named as the Input System names them. Moving, pausing and the
    /// menus' own buttons (D57) never change, so nobody can lose the way back to the page that changes these.
    /// </summary>
    [Serializable]
    public sealed class ButtonChoices
    {
        private const PromptKey First = PromptKey.Light;
        private static readonly string[] UsualPad = { "buttonWest", "buttonNorth", "buttonEast", "rightShoulder", "buttonSouth" };
        private static readonly string[] UsualKeys = { "j", "k", "l", "i", "space" };

        [SerializeField] private string[] _pad = (string[])UsualPad.Clone();
        [SerializeField] private string[] _keys = (string[])UsualKeys.Clone();

        /// <summary>Goes up with every change, for a prompt to see that it must be drawn again.</summary>
        public int Changes { get; private set; }

        public static bool CanChange(PromptKey action) => action >= First;

        public string Of(InputFamily family, PromptKey action) => On(family)[action - First];

        /// <summary>Gives an action a button. One that another action had is swapped for this one's old button, so each always has
        /// its own. False, and nothing changes, for a button that cannot be had.</summary>
        public bool Choose(InputFamily family, PromptKey action, string button)
        {
            if (!PromptGlyphs.IsFree(family, button))
            {
                return false;
            }

            string[] chosen = On(family);
            int before = Array.IndexOf(chosen, button);
            if (before >= 0)
            {
                chosen[before] = Of(family, action);
            }

            chosen[action - First] = button;
            Changes++;
            return true;
        }

        public void Reset()
        {
            _pad = (string[])UsualPad.Clone();
            _keys = (string[])UsualKeys.Clone();
            Changes++;
        }

        /// <summary>A file changed by hand can hold anything: what does not make sense is the usual buttons again.</summary>
        internal void Mend()
        {
            if (!MakesSense(InputFamily.Gamepad) || !MakesSense(InputFamily.Keyboard))
            {
                Reset();
            }
        }

        private bool MakesSense(InputFamily family)
        {
            string[] chosen = On(family);
            return chosen != null && chosen.Length == UsualPad.Length && chosen.Distinct().Count() == chosen.Length
                && chosen.All(button => PromptGlyphs.IsFree(family, button));
        }

        private string[] On(InputFamily family) => family == InputFamily.Keyboard ? _keys : _pad;
    }
}
