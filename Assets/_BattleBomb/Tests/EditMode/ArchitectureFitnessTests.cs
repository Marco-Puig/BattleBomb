using System;
using System.Linq;
using System.Reflection;
using BattleBomb.Core.Players;
using NUnit.Framework;
using UnityEngine.Assemblies;

namespace BattleBomb.Tests.EditMode
{
    /// <summary>
    /// Makes the architecture rules machine-checkable rather than aspirational (docs/ARCHITECTURE.md §4). A failure here is
    /// a design violation, not a flaky test — fix the code, never the assertion.
    /// </summary>
    public sealed class ArchitectureFitnessTests
    {
        private static Assembly Core => typeof(PlayerCommand).Assembly;

        [Test]
        public void Core_contains_no_UnityEngine_Object_types()
        {
            // Covers MonoBehaviour, ScriptableObject, GameObject and Component in one assertion:
            // all of them derive from UnityEngine.Object, and none may exist in Core (§2).
            string[] offenders = Core.GetTypes()
                .Where(t => typeof(UnityEngine.Object).IsAssignableFrom(t))
                .Select(t => t.FullName)
                .ToArray();

            Assert.That(offenders, Is.Empty,
                "Core must be constructible from a plain unit test with no scene loaded. " +
                "Move these types to Gameplay: " + string.Join(", ", offenders));
        }

        [Test]
        public void Core_references_no_other_BattleBomb_assembly()
        {
            string[] offenders = Core.GetReferencedAssemblies()
                .Select(a => a.Name)
                .Where(n => n.StartsWith("BattleBomb", StringComparison.Ordinal))
                .ToArray();

            Assert.That(offenders, Is.Empty,
                "Core depends on nothing of ours (§1). Referenced: " + string.Join(", ", offenders));
        }

        [Test]
        public void Only_the_Steam_assembly_touches_Steamworks_and_nothing_references_it()
        {
            // Rule 6 and D58: Steam lives behind the Platform seam in one assembly that registers itself; every other
            // assembly must compile and run with the package entirely absent.
            string[] offenders = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith("BattleBomb", StringComparison.Ordinal))
                .Where(a => a.GetName().Name != "BattleBomb.Platform.Steam" && a.GetName().Name != "BattleBomb.Tests.Steam")
                .Where(a => a.GetReferencedAssemblies().Any(r =>
                    r.Name == "com.rlabrecque.steamworks.net" || r.Name == "BattleBomb.Platform.Steam"))
                .Select(a => a.GetName().Name)
                .ToArray();

            Assert.That(offenders, Is.Empty, "Only BattleBomb.Platform.Steam may know Steam exists: " + string.Join(", ", offenders));
        }

        [TestCase("BattleBomb.Gameplay", "BattleBomb.Presentation")]
        [TestCase("BattleBomb.Gameplay", "BattleBomb.UI")]
        [TestCase("BattleBomb.Platform", "BattleBomb.Gameplay")]
        [TestCase("BattleBomb.Platform", "BattleBomb.Presentation")]
        [TestCase("BattleBomb.Platform", "BattleBomb.UI")]
        public void Dependency_direction_is_one_way(string assemblyName, string forbiddenReference)
        {
            Assembly assembly = FindAssembly(assemblyName);
            if (assembly == null)
            {
                Assert.Ignore($"{assemblyName} is not loaded — it has no code yet.");
            }

            bool references = assembly.GetReferencedAssemblies()
                .Any(a => a.Name == forbiddenReference);

            Assert.That(references, Is.False,
                $"{assemblyName} must not reference {forbiddenReference} — dependency direction is never negotiated (§1).");
        }

        internal static Assembly FindAssembly(string name) =>
            CurrentAssemblies.GetLoadedAssemblies().FirstOrDefault(a => a.GetName().Name == name);
    }
}
