using System.Collections.Generic;
using BattleBomb.Core.Players;
using BattleBomb.Core.Saves;
using BattleBomb.Gameplay.Session;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Chest
{
    /// <summary>
    /// The screen mode the display page is pointing at. Nothing changes until it is applied, and then a question over the page
    /// counts down to <see cref="DisplayModes"/> putting the old one back. It starts on Go back, so a press made at a black
    /// screen is safe.
    /// </summary>
    internal sealed class DisplayPicker
    {
        private readonly DisplayModes _modes;
        private readonly GameObject _apply;
        private readonly GameObject _question;
        private readonly Text _count;
        private readonly Button _keep;
        private readonly Button _goBack;

        private IReadOnlyList<Vector2Int> _sizes;
        private DisplayChoice _current;
        private bool _wasAsking;
        private bool _isOnKeep;

        internal DisplayPicker(Transform canvas, Transform page, GameSession session)
        {
            _modes = session != null ? DisplayModes.Of(session) : null;
            _apply = UiBuild.FootButton(page, "Apply", 1, Try).gameObject;

            Color dim = UiBuild.Bed;
            dim.a = 0.74f;
            RectTransform over = UiBuild.Page("Keep", canvas, dim);
            _question = over.parent.gameObject;
            RectTransform panel = UiBuild.Framed("Panel", over, UiBuild.Board, UiBuild.Brass, 22f).rectTransform;
            UiBuild.Pin(panel, 560f, 340f, 800f, 380f);
            UiBuild.Label("Heading", panel, "KEEP THIS?", 72, UiBuild.Gold, TextAnchor.MiddleCenter, UiBuild.Display).At(40f, 30f, 720f, 80f);
            _count = UiBuild.Label("Count", panel, string.Empty, 40, UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Ui).At(40f, 116f, 720f, 104f);
            _goBack = UiBuild.Button(panel, "Go back", 40f, 230f, 350f, 104f, 44, GoBack);
            _keep = UiBuild.Button(panel, "Keep", 410f, 230f, 350f, 104f, 44, Keep);
            _question.SetActive(false);
        }

        internal DisplayChoice Choice { get; private set; }

        internal bool IsNew => !IsAsking && !Choice.Equals(_current);

        internal bool IsAsking => _modes != null && _modes.IsTrying;

        internal void Open()
        {
            _sizes = DisplayModes.Sizes();
            Choice = _current = DisplayModes.Now;
        }

        /// <summary>Nobody is left to answer.</summary>
        internal void Close()
        {
            _question.SetActive(false);
            if (_modes != null)
            {
                GoBack();
            }
        }

        internal void Turn() => Choice = Choice.Turned(_sizes);

        internal void Resize(int by) => Choice = Choice.Resized(by, _sizes);

        internal void Try()
        {
            if (_modes != null)
            {
                _isOnKeep = false;
                _modes.Try(Choice);
            }
        }

        internal void Answer(in MenuPress press, Vector2Int step)
        {
            _isOnKeep ^= step.x != 0;
            if (press.Confirm && _isOnKeep)
            {
                Keep();
            }
            else if (press.Confirm || press.Back || press.Pause)
            {
                GoBack();
            }
        }

        internal void Paint()
        {
            if (_wasAsking && !IsAsking)
            {
                Choice = _current = _modes.Shown;
            }

            _wasAsking = IsAsking;
            _apply.SetActive(IsNew);
            _question.SetActive(IsAsking);
            UiBuild.Mark(_keep, _isOnKeep);
            UiBuild.Mark(_goBack, !_isOnKeep);
            _count.text = IsAsking ? $"{Choice}\nGoing back in {_modes.SecondsLeft}" : string.Empty;
        }

        private void Keep() => _modes.Keep();

        private void GoBack() => _modes.GoBack();
    }
}
