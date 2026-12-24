using System.Collections.Generic;
using BattleBomb.Gameplay.Data;
using BattleBomb.UI.Chest;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Frontend
{
    /// <summary>
    /// One player's half of character select and of the online lobby (`design/hud-menus/character-select.html`,
    /// `online-lobby.html`): their hero, or a line of text while there is none. The card of somebody who picks on this machine
    /// says what the hero does and shows the others to pick from; an online partner's says what they are doing.
    /// </summary>
    internal sealed class HeroCard
    {
        private const float Width = 840f;
        private const float Height = 818f;
        private const float Portrait = 280f;
        private const float Small = 92f;

        private static readonly string[] Moves = { "SIGNATURE", "AURA", "LEAP", "STATUS" };

        private readonly IReadOnlyList<CharacterDefinition> _roster;
        private readonly Image _edge;
        private readonly Text _seat;
        private readonly Text _who;
        private readonly Text _connected;
        private readonly RectTransform _hero;
        private readonly RectTransform _picking;
        private readonly RawImage _portrait;
        private readonly Text _name;
        private readonly Image _tag;
        private readonly Text _tagText;
        private readonly Text[] _moveNames = new Text[Moves.Length];
        private readonly Text[] _moveLines = new Text[Moves.Length];
        private readonly Image[] _others;
        private readonly Image _doing;
        private readonly Text _doingText;
        private readonly Text _message;

        internal HeroCard(Transform parent, float x, IReadOnlyList<CharacterDefinition> roster)
        {
            _roster = roster;
            _edge = UiBuild.Framed("Card", parent, UiBuild.Board, UiBuild.Brass, 20f);
            RectTransform card = UiBuild.Pin(_edge.rectTransform, x, 156f, Width, Height);

            Image tag = UiBuild.Round("Seat", card, UiBuild.Brass, 8f);
            UiBuild.Pin(tag.rectTransform, 36f, 28f, 42f, 28f);
            _seat = UiBuild.Caps("Text", tag.transform, string.Empty, UiBuild.OnBrass, TextAnchor.MiddleCenter);
            _who = UiBuild.Caps("Who", card, string.Empty, UiBuild.Muted, TextAnchor.MiddleLeft).At(92f, 28f, 400f, 28f);
            _connected = UiBuild.Label("Connected", card, "● Connected", 18, UiBuild.Up, TextAnchor.MiddleRight, UiBuild.Ui)
                .At(Width - 236f, 28f, 200f, 28f);

            _message = UiBuild.Label("Message", card, string.Empty, 40, UiBuild.Muted, TextAnchor.MiddleCenter, UiBuild.Display)
                .At(80f, 0f, Width - 160f, Height);

            _hero = UiBuild.Rect("Hero", card);
            UiBuild.Stretch(_hero);
            _portrait = Ring(_hero, (Width - Portrait) * 0.5f, 78f, Portrait, 4f, UiBuild.Brass, out _);
            _name = UiBuild.Label("Name", _hero, string.Empty, 52, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Display);
            _tag = UiBuild.Round("Tag", _hero, UiBuild.Up, 8f);
            _tagText = UiBuild.Caps("Text", _tag.transform, string.Empty, UiBuild.OnBrass, TextAnchor.MiddleCenter);

            _picking = UiBuild.Rect("Picking", _hero);
            UiBuild.Stretch(_picking);
            for (int i = 0; i < Moves.Length; i++)
            {
                _moveNames[i] = UiBuild.Caps(Moves[i], _picking, Moves[i], UiBuild.Brass, TextAnchor.MiddleLeft);
                _moveLines[i] = UiBuild.Label("Line", _picking, string.Empty, 19, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Ui);
            }

            bool hasChoice = roster.Count > 1;
            _others = new Image[hasChoice ? roster.Count : 0];
            float at = (Width - roster.Count * (Small + 14f) + 14f) * 0.5f;
            for (int i = 0; i < _others.Length; i++)
            {
                Ring(_picking, at + i * (Small + 14f), Height - 28f - Small, Small, 3f, UiBuild.BrassDim, out _others[i]).texture = PortraitOf(i);
            }

            for (int side = -1; hasChoice && side <= 1; side += 2)
            {
                Image step = UiBuild.Box("Step", _picking, UiBuild.BrassDim);
                step.sprite = UiBuild.Disc;
                UiBuild.Pin(step.rectTransform, Width * 0.5f + side * 204f - 28f, 190f, 56f, 56f);
                UiBuild.Label("Arrow", step.transform, side < 0 ? "<" : ">", 30, UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Display);
            }

            _doing = UiBuild.Round("Doing", _hero, UiBuild.Well, 14f);
            UiBuild.Pin(_doing.rectTransform, 36f, Height - 28f - 76f, Width - 72f, 76f);
            _doingText = UiBuild.Label("Text", _doing.transform, string.Empty, 24, UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Ui);
        }

        /// <summary>Nobody's hero here: a line that says why, or how to join.</summary>
        internal void ShowMessage(int seat, string who, string message)
        {
            Frame(seat, who, isHero: false, isPicking: false, isOnline: false);
            _message.text = message;
        }

        /// <param name="doing">What an online partner is doing, or null for a hero picked on this machine.</param>
        internal void ShowHero(int seat, string who, int pick, bool isReady, string doing = null)
        {
            bool isPicking = doing == null;
            Frame(seat, who, isHero: true, isPicking, isOnline: !isPicking);
            CharacterDefinition hero = pick >= 0 && pick < _roster.Count ? _roster[pick] : null;
            ElementDefinition magic = hero != null ? hero.Magic : null;
            _portrait.texture = PortraitOf(pick);
            _portrait.enabled = _portrait.texture != null;
            _name.text = hero != null ? hero.DisplayName : "?";
            _tagText.text = isReady ? "READY" : magic != null ? magic.DisplayName.ToUpperInvariant() : string.Empty;
            _tag.color = isReady || magic == null ? UiBuild.Up : magic.Color;
            _tag.gameObject.SetActive(_tagText.text.Length > 0);

            float name = _name.preferredWidth;
            float tag = _tagText.preferredWidth + 24f;
            float left = (Width - name - 14f - tag) * 0.5f;
            _name.At(left, 376f, name + 4f, 56f);
            UiBuild.Pin(_tag.rectTransform, left + name + 14f, 390f, tag, 30f);

            _doingText.text = doing;
            int row = 0;
            for (int i = 0; i < Moves.Length; i++)
            {
                string line = magic != null && i < magic.MoveLines.Count ? magic.MoveLines[i] : string.Empty;
                _moveNames[i].At(190f, 456f + row * 36f, 130f, 30f).enabled = !string.IsNullOrEmpty(line);
                _moveLines[i].At(320f, 456f + row * 36f, 460f, 30f).text = line;
                row += string.IsNullOrEmpty(line) ? 0 : 1;
            }

            for (int i = 0; i < _others.Length; i++)
            {
                _others[i].color = i == pick ? UiBuild.Gold : UiBuild.BrassDim;
            }
        }

        private void Frame(int seat, string who, bool isHero, bool isPicking, bool isOnline)
        {
            _seat.text = "P" + seat;
            _who.text = who;
            _connected.enabled = isOnline;
            _message.enabled = !isHero;
            _hero.gameObject.SetActive(isHero);
            _picking.gameObject.SetActive(isPicking);
            _doing.gameObject.SetActive(isOnline);
            _edge.color = isPicking ? UiBuild.Brass : UiBuild.BrassDim;
            _edge.transform.GetChild(0).GetComponent<Image>().color = isPicking ? UiBuild.Board : UiBuild.BoardDeep;
        }

        private Texture PortraitOf(int pick) => pick >= 0 && pick < _roster.Count && _roster[pick] != null ? _roster[pick].Drawing(HeroDrawing.HeadNeutral) : null;

        /// <summary>A round frame with a head in it.</summary>
        private static RawImage Ring(Transform parent, float x, float y, float size, float border, Color color, out Image edge)
        {
            edge = UiBuild.Box("Ring", parent, color);
            edge.sprite = UiBuild.Disc;
            UiBuild.Pin(edge.rectTransform, x, y, size, size);
            Image back = UiBuild.Box("Back", edge.transform, UiBuild.BoardDeep);
            back.sprite = UiBuild.Disc;
            UiBuild.Stretch(back.rectTransform, border);

            var head = UiBuild.Rect("Head", back.transform).gameObject.AddComponent<RawImage>();
            head.raycastTarget = false;
            // The heads are drawn on 1440 × 1280, a little above its middle.
            UiBuild.Place(head.rectTransform, 0.02f, 0.04f, 0.98f, 0.893f);
            return head;
        }
    }
}
