using System;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Chest
{
    /// <summary>A panel that asks one thing, with the safe answer on the left.</summary>
    internal sealed class Question
    {
        private readonly RectTransform _panel;
        private readonly Text _heading;
        private readonly Text _body;
        private readonly Button _no;
        private readonly Button _yes;

        internal Question(Transform parent, float x, float y, float width, float height, int size, string no, string yes, Action<bool> answer)
        {
            _panel = UiBuild.Framed("Panel", parent, UiBuild.Board, UiBuild.Brass, 22f).rectTransform;
            UiBuild.Pin(_panel, x, y, width, height);
            _heading = UiBuild.Label("Heading", _panel, string.Empty, 72, UiBuild.Gold, TextAnchor.MiddleCenter, UiBuild.Display).At(40f, 30f, width - 80f, 80f);
            _body = UiBuild.Label("Body", _panel, string.Empty, size, UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Ui).At(40f, 116f, width - 80f, height - 276f);
            float half = (width - 100f) * 0.5f;
            _no = UiBuild.Button(_panel, no, 40f, height - 150f, half, 104f, 44, () => answer(false));
            _yes = UiBuild.Button(_panel, yes, 60f + half, height - 150f, half, 104f, 44, () => answer(true));
        }

        internal void SetShown(bool isShown) => _panel.gameObject.SetActive(isShown);

        internal void Ask(string heading, string body, bool isOnYes)
        {
            _heading.text = heading;
            _body.text = body;
            UiBuild.Mark(_yes, isOnYes);
            UiBuild.Mark(_no, !isOnYes);
        }
    }
}
