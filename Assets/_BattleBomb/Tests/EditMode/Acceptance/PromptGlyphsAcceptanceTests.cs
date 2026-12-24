using System;
using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Players;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace BattleBomb.Tests.EditMode.Acceptance
{
    /// <summary>
    /// The usual buttons and the input asset must agree: a prompt that names a button the asset does not bind to that action is
    /// a lie on screen, and a seat rebinds only what differs from the usual ones.
    /// </summary>
    public sealed class PromptGlyphsAcceptanceTests
    {
        private static readonly Dictionary<PromptKey, string[]> Actions = new Dictionary<PromptKey, string[]>
        {
            [PromptKey.Move] = new[] { "Gameplay/Move" },
            [PromptKey.Confirm] = new[] { "Menu/Confirm" },
            [PromptKey.Back] = new[] { "Menu/Back" },
            [PromptKey.Option] = new[] { "Menu/Option" },
            [PromptKey.Lock] = new[] { "Menu/Lock" },
            [PromptKey.Tabs] = new[] { "Menu/TabPrevious", "Menu/TabNext" },
            [PromptKey.Pause] = new[] { "Gameplay/Pause" },
            [PromptKey.Light] = new[] { "Gameplay/Light" },
            [PromptKey.Heavy] = new[] { "Gameplay/Heavy" },
            [PromptKey.Magic] = new[] { "Gameplay/Magic" },
            [PromptKey.QuickUse] = new[] { "Gameplay/Equipment" },
            [PromptKey.Jump] = new[] { "Gameplay/Jump" },
        };

        [Test]
        public void Every_prompt_names_a_button_the_asset_really_binds()
        {
            InputActionAsset asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AcceptanceFixture.ControlsAssetPath);
            Assert.That(asset, Is.Not.Null);

            // Every mismatch is reported at once: a changed asset usually breaks several together.
            var mismatches = new List<string>();
            foreach (InputFamily family in new[] { InputFamily.Gamepad, InputFamily.Keyboard })
            {
                foreach (PromptKey key in Enum.GetValues(typeof(PromptKey)))
                {
                    string[] buttons = PromptGlyphs.ButtonsOf(family, key);
                    for (int i = 0; i < buttons.Length; i++)
                    {
                        string action = Actions[key][Math.Min(i, Actions[key].Length - 1)];
                        string path = $"<{family}>/{buttons[i]}";
                        if (!asset.FindAction(action, throwIfNotFound: true).bindings.Any(b => b.path == path))
                        {
                            mismatches.Add($"The asset does not bind {path} to {action}.");
                        }
                    }
                }
            }

            Assert.That(mismatches, Is.Empty, string.Join("\n", mismatches));
        }
    }
}
