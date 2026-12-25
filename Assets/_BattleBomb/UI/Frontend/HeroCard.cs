using System;
using System.Collections.Generic;
using BattleBomb.Core.Progression;
using BattleBomb.Gameplay.Data;
using BattleBomb.UI.Chest;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Frontend
{
    /// <summary>
    /// One player's half of character select and of the online lobby: their hero, or a line of text while there is none. The card of somebody who picks on this machine
    /// says what the hero does and shows the others to pick from; an online partner's says what they are doing.
    /// </summary>
    internal sealed class HeroCard
    {
        private const float Width = 840f;
        private const float Height = 800f;
        private const float Portrait = 260f;
        private const float Small = 120f;

        private static readonly string[] Moves = { "SIGNATURE", "AURA", "LEAP", "STATUS" };

        private readonly IReadOnlyList<CharacterDefinition> _roster;
        private readonly Image _edge;
        private readonly Text _seat;
        private readonly Text _who;
        private readonly Text _connected;
        private readonly RectTransform _hero;
        private readonly RectTransform _picking;
        private readonly RawImage _portrait;
        private readonly BadgeView _badge;
        private readonly Text _name;
        private readonly Image _tag;
        private readonly Text _tagText;
        private readonly Text[] _moveNames = new Text[Moves.Length];
        private readonly Text[] _moveLines = new Text[Moves.Length];
        private readonly Image[] _others;
        private readonly RawImage[] _otherHeads;
        private readonly Text[] _takenTags;
        private readonly Image _doing;
        private readonly Text _doingText;
        private readonly Text _message;

        /// <param name="step">The arrows: one hero along.</param>
        /// <param name="pick">A tap on a hero's head.</param>
        internal HeroCard(Transform parent, float x, IReadOnlyList<CharacterDefinition> roster, Action<int> step, Action<int> pick)
        {
            _roster = roster;
            _edge = UiBuild.Framed("Card", parent, UiBuild.Board, UiBuild.Brass, 20f);
            RectTransform card = UiBuild.Pin(_edge.rectTransform, x, 124f, Width, Height);

            Image tag = UiBuild.Round("Seat", card, UiBuild.Brass, 8f);
            UiBuild.Pin(tag.rectTransform, 36f, 28f, 64f, 44f);
            _seat = UiBuild.Caps("Text", tag.transform, string.Empty, UiBuild.OnBrass, TextAnchor.MiddleCenter);
            _who = UiBuild.Caps("Who", card, string.Empty, UiBuild.Muted, TextAnchor.MiddleLeft).At(116f, 28f, 260f, 44f);
            _connected = UiBuild.Label("Connected", card, "● Connected", UiBuild.MinText, UiBuild.Up, TextAnchor.MiddleRight, UiBuild.Ui)
                .At(Width - 286f, 28f, 250f, 44f);

            _message = UiBuild.Label("Message", card, string.Empty, 40, UiBuild.Muted, TextAnchor.MiddleCenter, UiBuild.Display)
                .At(80f, 0f, Width - 160f, Height);

            _hero = UiBuild.Rect("Hero", card);
            UiBuild.Stretch(_hero);
            _portrait = Ring(_hero, (Width - Portrait) * 0.5f, 60f, Portrait, 4f, UiBuild.Brass, out _);
            _badge = new BadgeView(_hero, (Width + Portrait) * 0.5f - 84f, 236f, 96f);
            _name = UiBuild.Label("Name", _hero, string.Empty, 60, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Display);
            _tag = UiBuild.Round("Tag", _hero, UiBuild.Up, 8f);
            _tagText = UiBuild.Caps("Text", _tag.transform, string.Empty, UiBuild.OnBrass, TextAnchor.MiddleCenter);

            _picking = UiBuild.Rect("Picking", _hero);
            UiBuild.Stretch(_picking);
            for (int i = 0; i < Moves.Length; i++)
            {
                _moveNames[i] = UiBuild.Caps(Moves[i], _picking, Moves[i], UiBuild.Brass, TextAnchor.MiddleLeft);
                _moveLines[i] = UiBuild.Label("Line", _picking, string.Empty, UiBuild.MinText, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Ui);
            }

            bool hasChoice = roster.Count > 1;
            _others = new Image[hasChoice ? roster.Count : 0];
            _otherHeads = new RawImage[_others.Length];
            _takenTags = new Text[_others.Length];
            float at = (Width - roster.Count * (Small + 24f) + 24f) * 0.5f;
            for (int i = 0; i < _others.Length; i++)
            {
                int hero = i;
                _otherHeads[i] = Ring(_picking, at + i * (Small + 24f), Height - 36f - Small, Small, 3f, UiBuild.BrassDim, out _others[i]);
                _otherHeads[i].texture = PortraitOf(i);
                _takenTags[i] = UiBuild.Caps("Taken", _others[i].transform, "TAKEN", UiBuild.Bone, TextAnchor.MiddleCenter);
                UiBuild.Tappable(_others[i], () => pick(hero));
            }

            for (int side = -1; hasChoice && side <= 1; side += 2)
            {
                Stepper(_picking, side, Width * 0.5f + side * 220f - 40f, 150f, step);
            }

            _doing = UiBuild.Round("Doing", _hero, UiBuild.Well, 14f);
            UiBuild.Pin(_doing.rectTransform, 36f, Height - 36f - 110f, Width - 72f, 110f);
            _doingText = UiBuild.Label("Text", _doing.transform, string.Empty, UiBuild.MinText, UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Ui);
        }

        /// <summary>Nobody's hero here: a line that says why, or how to join.</summary>
        internal void ShowMessage(int seat, string who, string message)
        {
            Frame(seat, who, isHero: false, isPicking: false, isOnline: false);
            _message.text = message;
        }

        /// <param name="taken">The hero the other player has, or -1.</param>
        /// <param name="doing">What an online partner is doing, or null for a hero picked on this machine.</param>
        internal void ShowHero(int seat, string who, int pick, bool isReady, in PrestigeBadge badge, int taken = -1, string doing = null, bool isQuiet = false)
        {
            bool isPicking = doing == null;
            Frame(seat, who, isHero: true, isPicking, isOnline: !isPicking);
            _connected.enabled &= !isQuiet;
            CharacterDefinition hero = pick >= 0 && pick < _roster.Count ? _roster[pick] : null;
            ElementDefinition magic = hero != null ? hero.Magic : null;
            _portrait.texture = PortraitOf(pick);
            _portrait.enabled = _portrait.texture != null;
            _badge.Show(badge);
            _name.text = hero != null ? hero.DisplayName : "?";
            _tagText.text = isReady ? "READY" : magic != null ? magic.DisplayName.ToUpperInvariant() : string.Empty;
            _tag.color = isReady || magic == null ? UiBuild.Up : magic.Color;
            _tag.gameObject.SetActive(_tagText.text.Length > 0);

            float name = _name.preferredWidth;
            float tag = _tagText.preferredWidth + 24f;
            float left = (Width - name - 14f - tag) * 0.5f;
            _name.At(left, 336f, name + 4f, 64f);
            UiBuild.Pin(_tag.rectTransform, left + name + 14f, 348f, tag, 44f);

            _doingText.text = doing;
            int row = 0;
            for (int i = 0; i < Moves.Length; i++)
            {
                string line = magic != null && i < magic.MoveLines.Count ? magic.MoveLines[i] : string.Empty;
                _moveNames[i].At(60f, 424f + row * 48f, 180f, 40f).enabled = !string.IsNullOrEmpty(line);
                _moveLines[i].At(250f, 424f + row * 48f, 560f, 40f).text = line;
                row += string.IsNullOrEmpty(line) ? 0 : 1;
            }

            for (int i = 0; i < _others.Length; i++)
            {
                _others[i].color = i == pick ? UiBuild.Gold : i == taken ? UiBuild.BoardDeep : UiBuild.BrassDim;
                _otherHeads[i].color = i == taken ? new Color(1f, 1f, 1f, 0.25f) : Color.white;
                _takenTags[i].enabled = i == taken;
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

        /// <summary>A round arrow that takes a choice one along, to the left below zero.</summary>
        internal static Button Stepper(Transform parent, int side, float x, float y, Action<int> step)
        {
            Image arrow = UiBuild.Box("Step", parent, UiBuild.BrassDim);
            arrow.sprite = UiBuild.Disc;
            UiBuild.Pin(arrow.rectTransform, x, y, 80f, 80f);
            UiBuild.Label("Arrow", arrow.transform, side < 0 ? "<" : ">", 44, UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Display);
            return UiBuild.Tappable(arrow, () => step(side));
        }

        /// <summary>A round frame with a head in it.</summary>
        internal static RawImage Ring(Transform parent, float x, float y, float size, float border, Color color, out Image edge)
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
