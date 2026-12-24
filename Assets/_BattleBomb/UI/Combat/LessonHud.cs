using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Items;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Characters;
using BattleBomb.Gameplay.Items;
using BattleBomb.Gameplay.Loot;
using BattleBomb.Gameplay.Simulation;
using BattleBomb.Gameplay.World;
using BattleBomb.UI.Chest;
using UnityEngine;

namespace BattleBomb.UI.Combat
{
    /// <summary>
    /// The prompts that teach: the button alone, over the player's head, or over the loot or the chest it is for. Each player on this
    /// machine has their own (<see cref="PlayerLessons"/>), counted from their own commands, so a partner's success hides nothing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LessonHud : MonoBehaviour
    {
        private const float Size = 1.5f;
        private const float SeenFrom = 9f;

        /// <summary>Nobody is asked to drink with this share of their health left.</summary>
        private const float HurtBelow = 0.7f;

        private static readonly PromptKey[] Keys =
        {
            PromptKey.Move, PromptKey.Jump, PromptKey.Light, PromptKey.Heavy, PromptKey.Magic, PromptKey.QuickUse, PromptKey.Light, PromptKey.Light,
        };

        private sealed class Pupil
        {
            internal PlayerLessons Lessons;
            internal RectTransform Place;
            internal PromptRow Badge;
        }

        private readonly Dictionary<int, Pupil> _pupils = new Dictionary<int, Pupil>();
        private SimulationDriver _driver;
        private StageRunner _stages;
        private IReadOnlyList<Lesson> _taught;
        private RectTransform _canvas;

        /// <summary>What this player is being shown now, or null. Public for the smoke suite.</summary>
        public Lesson? Showing(int playerId) =>
            _pupils.TryGetValue(playerId, out Pupil pupil) && pupil.Place.gameObject.activeSelf ? Pick(Knight(playerId), pupil.Lessons, out _) : null;

        private void OnEnable()
        {
            _driver = SimulationDriver.Find(null);
            _stages = FindAnyObjectByType<StageRunner>();
            _driver.Stepped += OnStepped;
        }

        private void OnDisable() => _driver.Stepped -= OnStepped;

        private void OnStepped(int frame)
        {
            if (_stages.Lessons != _taught && _stages.IsStageLoaded)
            {
                _taught = _stages.Lessons;
                foreach (Pupil pupil in _pupils.Values)
                {
                    Destroy(pupil.Place.gameObject);
                }

                _pupils.Clear();
            }

            if (_taught == null || _taught.Count == 0)
            {
                return;
            }

            foreach (CharacterActor knight in _driver.Characters.Ordered)
            {
                int id = knight.PlayerId.Value;
                if (_driver.Players.IsLocal(knight.PlayerId) && IsFree(knight) && _driver.TryGetCommand(knight.PlayerId, out PlayerCommand command))
                {
                    PupilOf(id).Lessons.Step(command, MomentOf(knight));
                }
            }
        }

        private void LateUpdate()
        {
            Camera camera = Camera.main;
            foreach (KeyValuePair<int, Pupil> one in _pupils)
            {
                CharacterActor knight = Knight(one.Key);
                Lesson? lesson = knight != null && IsFree(knight) && !_driver.MenuPauseHeld ? Pick(knight, one.Value.Lessons, out Vector3 at) : NoLesson(out at);
                one.Value.Place.gameObject.SetActive(lesson != null && camera != null);
                if (lesson == null || camera == null)
                {
                    continue;
                }

                PromptRow badge = one.Value.Badge;
                badge.Show(new[] { new Prompt(Keys[(int)lesson], string.Empty) }, _driver.Players.FamilyOf(knight.PlayerId));
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, camera.WorldToScreenPoint(at), camera, out Vector2 spot);

                // The stick leans from side to side; a button is pushed down.
                float beat = Mathf.Sin(Time.unscaledTime * 6f);
                float size = Size * (lesson == Lesson.Move ? 1f : 1f - 0.12f * Mathf.Max(0f, beat));
                one.Value.Place.localScale = Vector3.one * size;
                one.Value.Place.anchoredPosition = spot + new Vector2(badge.Width * -0.5f * size + (lesson == Lesson.Move ? 14f * beat : 0f), 0f);
            }
        }

        private static Lesson? NoLesson(out Vector3 at)
        {
            at = default;
            return null;
        }

        private CharacterActor Knight(int id) => _driver.Characters.Ordered.FirstOrDefault(knight => knight.PlayerId.Value == id);

        /// <summary>Nobody is taught a thing while a scene has the camera, or while they have no say in what they do.</summary>
        private bool IsFree(CharacterActor knight) =>
            !_stages.Performers.Any(performer => performer.IsWatched) && !knight.Condition.IsDown && !knight.Condition.IsSwallowed && !_driver.TryGetOpenScreen(knight.PlayerId.Value, out _);

        /// <summary>Loot on the ground first, then a chest close by, then what they can do where they stand. Beside loot, its card asks.</summary>
        private Lesson? Pick(CharacterActor knight, PlayerLessons lessons, out Vector3 at)
        {
            at = knight.Position + Vector3.up * 2.6f;
            DropPickup loot = _driver.Pickups.Where(each => each != null && Apart(knight, each.Position) < SeenFrom).OrderBy(each => Apart(knight, each.Position)).FirstOrDefault();
            if (loot != null && lessons.Wants(Lesson.TakeLoot))
            {
                at = loot.Position + Vector3.up * 1.6f;
                return Apart(knight, loot.Position) > SimulationDriver.GrabRadius ? Lesson.TakeLoot : (Lesson?)null;
            }

            WorldInteractable chest = Chest(knight);
            if (chest != null && lessons.Wants(Lesson.OpenChest) && Apart(knight, chest.Position) < SeenFrom)
            {
                at = chest.Position + Vector3.up * 2.2f;
                return Lesson.OpenChest;
            }

            return lessons.Next(MomentOf(knight));
        }

        private WorldInteractable Chest(CharacterActor knight) =>
            _driver.Interactables.Where(each => each.Kind == InteractionKind.Chest && each.Position.x < _driver.Bounds.MaxX).OrderBy(each => Apart(knight, each.Position)).FirstOrDefault();

        private LessonMoment MomentOf(CharacterActor knight)
        {
            WorldInteractable chest = Chest(knight);
            PlayerInventory bag = knight.GetComponent<PlayerInventory>();
            return new LessonMoment(
                knight.IsGrounded,
                knight.Mana.Current >= knight.SplashManaCost,
                bag != null && bag.Inventory.QuickKind != QuickSlotKind.Empty && knight.Condition.Health.Current < knight.Condition.Health.Max * HurtBelow,
                _driver.Pickups.Any(each => each != null && Apart(knight, each.Position) <= SimulationDriver.GrabRadius),
                chest != null && Apart(knight, chest.Position) <= chest.Radius);
        }

        private static float Apart(CharacterActor knight, Vector3 thing) => Vector3.ProjectOnPlane(knight.Position - thing, Vector3.up).magnitude;

        private Pupil PupilOf(int id)
        {
            if (_pupils.TryGetValue(id, out Pupil pupil))
            {
                return pupil;
            }

            _canvas = _canvas != null ? _canvas : (RectTransform)UiBuild.MenuCanvas("Lesson Canvas", transform, 50);
            RectTransform place = UiBuild.Rect($"Player {id + 1}", _canvas);
            place.sizeDelta = new Vector2(240f, PromptRow.PageHeight);
            place.pivot = Vector2.zero;
            var badge = new PromptRow(place, isPage: true);
            badge.Place(0f, 1f, 0f, 0f, 0f);
            return _pupils[id] = new Pupil { Lessons = new PlayerLessons(_taught), Place = place, Badge = badge };
        }
    }
}
