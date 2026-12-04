using System.Reflection;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Players;
using BattleBomb.Gameplay.Simulation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>
    /// The guest's seat (HANDOFF-M8 planning decision 18) decided after its source had already woken — a player object
    /// authored inactive and woken by the binder, or any late change — must be rebuilt for the new seat. Neither
    /// component is <c>[ExecuteAlways]</c>, so <c>OnEnable</c>, <c>OnDisable</c> and the internal <c>UseSeat</c> are
    /// reached by reflection, as <see cref="SharedStashWiringTests"/> does.
    /// </summary>
    public sealed class SeatSourceTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void A_seat_changed_after_the_source_woke_is_rebuilt_for_the_new_seat()
        {
            var driverGo = new GameObject("Driver");
            var go = new GameObject("Player Two");
            try
            {
                SimulationDriver driver = driverGo.AddComponent<SimulationDriver>();
                InputSystemCommandSource source = go.AddComponent<InputSystemCommandSource>();
                var controls = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_BattleBomb/Input/BattleBombControls.inputactions");
                Assert.That(controls, Is.Not.Null, "The project's controls moved — update this path.");
                typeof(InputSystemCommandSource).GetField("_controls", Private).SetValue(source, controls);
                typeof(InputSystemCommandSource).GetField("_seat", Private).SetValue(source, 1);
                typeof(InputSystemCommandSource).GetField("_driver", Private).SetValue(source, driver);

                typeof(InputSystemCommandSource).GetMethod("OnEnable", Private).Invoke(source, null);
                Assert.That(driver.Players.IsRegistered(new PlayerId(1)), Is.True);

                typeof(InputSystemCommandSource).GetMethod("UseSeat", Private).Invoke(source, new object[] { 0, 1 });

                Assert.That(driver.Players.TryGet(new PlayerId(1), out IPlayerCommandSource held) && held == source, Is.True,
                    "After the seat changed the source is no longer registered as the player it speaks for.");
                object input = typeof(InputSystemCommandSource).GetField("_input", Private).GetValue(source);
                Assert.That(input, Is.Not.Null);
                Assert.That(typeof(SeatInput).GetField("_seat", Private).GetValue(input), Is.EqualTo(0),
                    "The source still reads the old seat's devices: its controls were not rebuilt.");

                typeof(InputSystemCommandSource).GetMethod("OnDisable", Private).Invoke(source, null);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(driverGo);
            }
        }
    }
}
