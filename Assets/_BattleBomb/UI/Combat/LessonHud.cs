using System.Collections.Generic;
using BattleBomb.Core.Combat;
using BattleBomb.Core.Items;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Session;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.UI.Chest;
using UnityEngine;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// The prompts that teach: the button alone, over the player's head, or over the loot or the chest it is for. Each player on this
    /// machine has their own (<see cref="PlayerLessons"/>), counted from their own commands, so a partner's success hides nothing.
    /// Over a chest it also says how many points they have to spend there, or that a prestige is waiting.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LessonHud : MonoBehaviour
    {
        private const float Size = 1.5f;
        private const float SeenFrom = 9f;

        /// <summary>This near a chest, points to spend or a badge to take are the reason to open it.</summary>
        private const float PointsSeenFrom = 4f;

        private const float Close = 2.6f;

        /// <summary>Nobody is asked to drink with this share of their health left.</summary>
        private const float HurtBelow = 0.7f;

        private static readonly PromptKey[] Keys =
        {
            PromptKey.Move, PromptKey.Jump, PromptKey.Light, PromptKey.Heavy, PromptKey.Magic, PromptKey.QuickUse, PromptKey.Light, PromptKey.Light, PromptKey.Magic, PromptKey.Magic, PromptKey.Light,
        };

        private sealed class Pupil
        {
            internal readonly PlayerLessons Lessons = new PlayerLessons(System.Array.Empty<Lesson>());
            internal IReadOnlyList<Lesson> Taught;
            internal HudPrompt Badge;

            /// <summary>How they stood when the last step ended, or null if they had no say in what they do.</summary>
            internal LessonMoment? Before;
            internal Lesson? Shown;

            internal RectTransform Place => Badge.Place;
        }

        private readonly Dictionary<int, Pupil> _pupils = new Dictionary<int, Pupil>();
        private SimulationDriver _driver;
        private StageRunner _stages;
        private RectTransform _canvas;

        /// <summary>What this player is being shown now, or null. Public for the smoke suite.</summary>
        public Lesson? Showing(int playerId) =>
            _pupils.TryGetValue(playerId, out Pupil pupil) && pupil.Place.gameObject.activeSelf ? pupil.Shown : null;

        private void OnEnable()
        {
            _driver = SimulationDriver.Find(null);
            _stages = FindAnyObjectByType<StageRunner>();
            _driver.Stepped += OnStepped;
        }

        private void OnDisable() => _driver.Stepped -= OnStepped;

        private void OnStepped(int frame)
        {
            if (!_stages.IsStageLoaded)
            {
                return;
            }

            for (int i = 0; i < _driver.Characters.Ordered.Count; i++)
            {
                CharacterActor knight = _driver.Characters.Ordered[i];
                if (!_driver.Players.IsLocal(knight.PlayerId))
                {
                    continue;
                }

                Pupil pupil = PupilOf(knight.PlayerId.Value);
                IReadOnlyList<Lesson> taught = _stages.LessonsAt(knight.Position.x);
                if (taught != pupil.Taught)
                {
                    pupil.Taught = taught;
                    pupil.Lessons.Teach(IsPastLessons() ? System.Array.Empty<Lesson>() : taught);
                }

                if (pupil.Before is LessonMoment before && _driver.TryGetCommand(knight.PlayerId, out PlayerCommand command))
                {
                    pupil.Lessons.Step(command, before);
                    pupil.Lessons.Watch(pupil.Shown);
                }

                pupil.Before = IsFree(knight) ? MomentOf(knight) : (LessonMoment?)null;
            }
        }

        /// <summary>The opening teaches everybody. The stages after it go on only for whoever has yet to beat the chapter.</summary>
        private bool IsPastLessons() => _stages.StageIndex > 0 && GameSession.Find()?.Progress.HighestTierBeaten(_stages.Chapter.Id) > 0;

        private void LateUpdate()
        {
            Camera camera = Camera.main;
            Pupil other = null;
            CharacterActor otherKnight = null;
            foreach (KeyValuePair<int, Pupil> one in _pupils)
            {
                CharacterActor knight = Knight(one.Key);
                Lesson? lesson = knight != null && IsFree(knight) && !_driver.MenuPauseHeld ? Pick(knight, one.Value.Lessons, out Vector3 at) : NoLesson(out at);
                one.Value.Shown = lesson;
                one.Value.Place.gameObject.SetActive(lesson != null && camera != null);
                if (lesson == null || camera == null)
                {
                    continue;
                }

                PromptKey? key = IsInReach(lesson.Value, MomentOf(knight)) ? Keys[(int)lesson] : (PromptKey?)null;
                one.Value.Badge.Show(
                    key, _driver.Players.FamilyOf(knight.PlayerId), WordsFor(lesson.Value, knight),
                    lesson == Lesson.Aura ? PromptKey.Move : lesson == Lesson.Leap ? PromptKey.Jump : (PromptKey?)null);

                // The stick leans from side to side; a button is pushed down.
                float beat = Mathf.Sin(Time.unscaledTime * 6f);
                float size = Size * (lesson == Lesson.Move || key == null ? 1f : 1f - 0.12f * Mathf.Max(0f, beat));
                one.Value.Place.localScale = Vector3.one * size;
                one.Value.Place.anchoredPosition = HudPrompt.Over(_canvas, camera, at) + new Vector2(lesson == Lesson.Move ? 14f * beat : 0f, 0f);
                if (other != null)
                {
                    bool isLeft = knight.Position.x < otherKnight.Position.x;
                    HudPrompt.Part(isLeft ? one.Value.Place : other.Place, isLeft ? other.Place : one.Value.Place, 70f);
                }

                other = one.Value;
                otherKnight = knight;
            }
        }

        private static Lesson? NoLesson(out Vector3 at)
        {
            at = default;
            return null;
        }

        private CharacterActor Knight(int id) => _driver.Characters.ById(id);

        /// <summary>Nobody is taught a thing while a scene has the camera, or while they have no say in what they do.</summary>
        private bool IsFree(CharacterActor knight) =>
            !IsSceneOn() && !knight.Condition.IsDown && !knight.Condition.IsSwallowed && !_driver.TryGetOpenScreen(knight.PlayerId.Value, out _);

        private bool IsSceneOn()
        {
            foreach (StagePerformer performer in _stages.Performers)
            {
                if (performer.IsWatched)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Loot on the ground first, then a chest close by, then what they can do where they stand. Beside loot, its card asks.</summary>
        private Lesson? Pick(CharacterActor knight, PlayerLessons lessons, out Vector3 at)
        {
            at = knight.Position + Vector3.up * 2.6f;
            DropPickup loot = Loot(knight);
            if (loot != null && Apart(knight, loot.Position) < SeenFrom && lessons.Wants(Lesson.TakeLoot))
            {
                at = loot.Position + Vector3.up * 1.6f;
                return Apart(knight, loot.Position) > SimulationDriver.GrabRadius ? Lesson.TakeLoot : (Lesson?)null;
            }

            WorldInteractable chest = Chest(knight);
            float seenFrom = lessons.Wants(Lesson.OpenChest) ? SeenFrom : WaitingFor(knight).Length > 0 ? PointsSeenFrom : 0f;
            if (chest != null && Apart(knight, chest.Position) < seenFrom)
            {
                at = chest.Position + Vector3.up * 2.2f;
                return Lesson.OpenChest;
            }

            Lesson? next = lessons.Next(MomentOf(knight));
            at = next == Lesson.Talk ? Talker(knight).Position + Vector3.up * 2.6f : at;
            return next;
        }

        /// <summary>The key shows only where it does the thing; from further off, the words alone.</summary>
        private static bool IsInReach(Lesson lesson, in LessonMoment moment) =>
            lesson == Lesson.OpenChest ? moment.ChestInReach : lesson == Lesson.Talk ? moment.TalkerInReach : lesson != Lesson.TakeLoot;

        private static string WordsFor(Lesson lesson, CharacterActor knight) =>
            lesson == Lesson.TakeLoot ? "Take" : lesson == Lesson.Talk ? "Talk" : lesson != Lesson.OpenChest ? string.Empty
            : WaitingFor(knight) is { Length: > 0 } waiting ? waiting : "Open";

        private static string WaitingFor(CharacterActor knight)
        {
            if (!knight.TryGetComponent(out PlayerInventory bag))
            {
                return string.Empty;
            }

            int points = bag.Ledger.UnspentPoints;
            return bag.Ledger.CanPrestige(bag.Curve) ? "A badge is waiting" : points == 0 ? string.Empty : points == 1 ? "1 point to spend" : $"{points} points to spend";
        }

        /// <summary>Whom they could talk to, or null while a foe is up: the press is a swing then.</summary>
        private WorldInteractable Talker(CharacterActor knight) =>
            _driver.IsAnyFoeUp ? null : Nearest(_driver.Interactables, knight, (each, _) => each.Kind == InteractionKind.Talk ? each.Position : (Vector3?)null);

        private WorldInteractable Chest(CharacterActor knight) =>
            _driver.IsAnyFoeUp ? null : Nearest(_driver.Interactables, knight, (each, maxX) => each.Kind == InteractionKind.Chest && each.Position.x < maxX ? each.Position : (Vector3?)null);

        private DropPickup Loot(CharacterActor knight) => Nearest(_driver.Pickups, knight, (each, _) => each != null ? each.Position : (Vector3?)null);

        /// <summary>Asked every frame and every step, so it makes nothing: <paramref name="placeOf"/> captures nothing, and says null for what does not count.</summary>
        private T Nearest<T>(IReadOnlyList<T> things, CharacterActor knight, System.Func<T, float, Vector3?> placeOf) where T : class
        {
            T nearest = null;
            float best = float.MaxValue;
            for (int i = 0; i < things.Count; i++)
            {
                if (placeOf(things[i], _driver.Bounds.MaxX) is Vector3 place && Apart(knight, place) < best)
                {
                    nearest = things[i];
                    best = Apart(knight, place);
                }
            }

            return nearest;
        }

        private int FoesWithin(float reach, CharacterActor knight)
        {
            int close = 0;
            for (int i = 0; i < _driver.Targets.Ordered.Count; i++)
            {
                SimTarget each = _driver.Targets.Ordered[i];
                close += each is EnemyActor && !each.IsDepleted && Apart(knight, each.Position) < reach ? 1 : 0;
            }

            return close;
        }

        private LessonMoment MomentOf(CharacterActor knight)
        {
            WorldInteractable chest = Chest(knight);
            WorldInteractable talker = Talker(knight);
            DropPickup loot = Loot(knight);
            PlayerInventory bag = knight.GetComponent<PlayerInventory>();
            bool isForMana = bag != null && bag.Inventory.QuickStack.Item.Restores == RestoreKind.Mana;
            return new LessonMoment(
                knight.IsGrounded,
                knight.CanCast(MagicCastKind.Splash),
                bag != null && bag.Inventory.QuickKind != QuickSlotKind.Empty
                    && (isForMana ? knight.Mana.Fraction : knight.Condition.Health.Current / knight.Condition.Health.Max) < HurtBelow,
                loot != null && Apart(knight, loot.Position) <= SimulationDriver.GrabRadius,
                chest != null && Apart(knight, chest.Position) <= chest.Radius,
                knight.CanCast(MagicCastKind.Aura),
                knight.CanCast(MagicCastKind.Leap),
                FoesWithin(Close, knight),
                _driver.IsAnyFoeUp,
                talker != null && Apart(knight, talker.Position) < SeenFrom,
                talker != null && Apart(knight, talker.Position) <= talker.Radius);
        }

        private static float Apart(CharacterActor knight, Vector3 thing) => Vector3.ProjectOnPlane(knight.Position - thing, Vector3.up).magnitude;

        private Pupil PupilOf(int id)
        {
            if (_pupils.TryGetValue(id, out Pupil pupil))
            {
                return pupil;
            }

            _canvas = _canvas != null ? _canvas : (RectTransform)UiBuild.MenuCanvas("Lesson Canvas", transform, 50);
            return _pupils[id] = new Pupil { Badge = new HudPrompt(_canvas, hasPlate: true) };
        }
    }
}
