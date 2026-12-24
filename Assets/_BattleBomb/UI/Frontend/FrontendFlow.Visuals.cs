using System.Collections.Generic;
using System.Text;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Net;
using BattleBomb.UI.Chest;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Frontend
{
    /// <summary>
    /// How the front door looks: the title, character select and the guest's lobby as in `design/hud-menus/`. Chapter select is
    /// still plain text.
    /// </summary>
    public sealed partial class FrontendFlow
    {
        private const string CanvasName = "Frontend Canvas";

        private readonly StringBuilder _text = new StringBuilder();
        private readonly List<Prompt> _prompts = new List<Prompt>();
        private readonly Button[] _titleRows = new Button[2];
        private readonly HeroCard[] _cards = new HeroCard[FrontendState.Slots];

        private GameObject _title;
        private GameObject _heroes;
        private GameObject _chapterPanel;
        private Text _ending;
        private Text _body;
        private PromptRow _promptRow;
        private Button _primary;
        private Button _back;

        private void Build()
        {
            // A mid-play recompile nulls every reference below while the objects survive, so the
            // old canvas goes rather than being left for the new one to draw on top of.
            Transform stale = transform.Find(CanvasName);
            if (stale != null)
            {
                Destroy(stale.gameObject);
            }

            Transform canvas = UiBuild.MenuCanvas(CanvasName, transform, 0, takesPointer: true);
            RectTransform page = UiBuild.Box("Page", canvas, UiBuild.Bed).rectTransform;
            BuildTitle(page);

            RectTransform heroes = UiBuild.Rect("Heroes", page);
            UiBuild.Stretch(heroes);
            UiBuild.Heading(heroes, "CHOOSE YOUR HERO");
            _cards[0] = new HeroCard(heroes, 100f, _roster);
            _cards[1] = new HeroCard(heroes, 980f, _roster);
            _heroes = heroes.gameObject;

            RectTransform chapters = UiBuild.Framed("Chapters", page, UiBuild.Board, UiBuild.Brass, 20f).rectTransform;
            UiBuild.Pin(chapters, 288f, 156f, 1344f, 818f);
            _body = UiBuild.Label("Text", chapters, string.Empty, 26, UiBuild.Bone, TextAnchor.UpperLeft, UiBuild.Ui);
            UiBuild.Stretch(_body.rectTransform, 40f);
            _chapterPanel = chapters.gameObject;

            _promptRow = new PromptRow(page, 30f, toTheRight: true);
            _promptRow.Place(0.4f, 1f, 0f, 44f, 100f);
            _back = MakeButton(page, "Back", 100f, 996f, 220f, 52f, 24, () => Press(isBack: true));
            _primary = MakeButton(page, "Primary", 340f, 996f, 220f, 52f, 24, () => Press(isBack: false));
        }

        private void BuildTitle(Transform page)
        {
            RectTransform title = Picture("Title", page, _titleBackground);
            UiBuild.Pin(title, 0f, -100f, 1920f, 1280f);
            _title = title.gameObject;

            float[] knights = { 118f, 358f, 1342f, 1582f };
            for (int i = 0; i < _knights.Length && i < knights.Length; i++)
            {
                bool isTurned = i >= 2;
                RectTransform knight = Picture("Knight", title, _knights[i]);
                UiBuild.Pin(knight, knights[i] + (isTurned ? 220f : 0f), 783f, 220f, 305f);
                knight.localScale = new Vector3(isTurned ? -1f : 1f, 1f, 1f);
            }

            UiBuild.Pin(Picture("Logo", title, _logo), 462f, 290f, 996f, 137f);
            _ending = UiBuild.Label("Ending", title, string.Empty, 26, UiBuild.Worse, TextAnchor.MiddleCenter, UiBuild.Ui)
                .At(460f, 462f, 1000f, 40f);

            for (int i = 0; i < _titleRows.Length; i++)
            {
                int row = i;
                _titleRows[i] = MakeButton(title, i == 0 ? "Continue" : "Start", 730f, 540f + i * 86f, 460f, 72f, 36, () =>
                {
                    _state.MoveTitle(row - (_titleRows.Length - _state.TitleOptions) - _state.TitleCursor);
                    Press(isBack: false);
                });
            }
        }

        private static RectTransform Picture(string name, Transform parent, Sprite sprite)
        {
            Image picture = UiBuild.Box(name, parent, Color.white);
            picture.sprite = sprite;
            picture.preserveAspect = true;
            picture.enabled = sprite != null;
            return picture.rectTransform;
        }

        private static Button MakeButton(
            Transform parent, string name, float x, float y, float width, float height, int size, UnityEngine.Events.UnityAction onClick)
        {
            Image box = UiBuild.Framed(name, parent, UiBuild.Board, UiBuild.BrassDim, 16f, 3f);
            UiBuild.Pin(box.rectTransform, x, y, width, height);

            // UiBuild's boxes are decoration and take no raycasts. This one has to: it is the
            // whole of D5's "a tap can play" on a device with no stick.
            box.raycastTarget = true;
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = box;
            button.onClick.AddListener(onClick);
            UiBuild.PointerOnly(button);
            UiBuild.Label("Label", box.transform, name, size, UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Display);
            return button;
        }

        /// <summary>A click or a tap: Player 1's, or the guest's in their lobby.</summary>
        private void Press(bool isBack)
        {
            if (IsGuest())
            {
                if (isBack)
                {
                    _lobby?.Back();
                }
                else
                {
                    _lobby?.Confirm();
                }
            }
            else if (isBack)
            {
                _state.Back(0);
            }
            else
            {
                Confirm(0);
            }
        }

        private InputFamily FamilyOf(int slot) =>
            _input != null ? _input.Players.FamilyOf(new PlayerId(slot)) : InputFamily.Keyboard;

        private void Repaint()
        {
            if (_body == null)
            {
                return;
            }

            bool isLobby = _lobby != null;
            bool isTitle = !isLobby && _state.Screen == FrontendScreen.Title;
            bool isHeroes = isLobby || _state.Screen == FrontendScreen.Characters;
            _title.SetActive(isTitle);
            _heroes.SetActive(isHeroes);
            _chapterPanel.SetActive(!isTitle && !isHeroes);

            _prompts.Clear();
            if (isLobby)
            {
                PaintLobby(_session.Net);
            }
            else if (isTitle)
            {
                PaintTitle();
            }
            else if (isHeroes)
            {
                PaintHeroes();
            }
            else
            {
                PaintChapters();
            }

            _promptRow.Show(_prompts, FamilyOf(0));
        }

        private void PaintTitle()
        {
            _ending.text = Ending;
            int hidden = _titleRows.Length - _state.TitleOptions;
            for (int i = 0; i < _titleRows.Length; i++)
            {
                bool isChosen = i - hidden == _state.TitleCursor;
                _titleRows[i].gameObject.SetActive(i >= hidden);
                _titleRows[i].image.color = isChosen ? UiBuild.Gold : UiBuild.BrassDim;
                _titleRows[i].transform.GetChild(0).GetComponent<Image>().color = isChosen ? UiBuild.Brass : UiBuild.Board;
                _titleRows[i].GetComponentInChildren<Text>().color = isChosen ? UiBuild.OnBrass : UiBuild.Bone;
            }

            Offer(null, null);
            _prompts.Add(new Prompt(PromptKey.Move, "Move"));
            _prompts.Add(new Prompt(PromptKey.Confirm, "Choose"));
        }

        private void PaintHeroes()
        {
            for (int slot = 0; slot < FrontendState.Slots; slot++)
            {
                if (_state.IsRemote(slot))
                {
                    _cards[slot].ShowHero(slot + 1, "ONLINE", _state.PickOf(slot), _state.IsReady(slot),
                        _state.IsReady(slot) ? "Ready when you are." : "Choosing a hero…");
                }
                else if (_state.IsJoined(slot))
                {
                    _cards[slot].ShowHero(slot + 1, DeviceOf(slot), _state.PickOf(slot), _state.IsReady(slot));
                }
                else
                {
                    // Player 1 keeps the device they came in on (D57): with Player 1 on the
                    // keyboard, Enter is theirs, and only a pad can join.
                    string join = PromptRow.Inline(InputFamily.Gamepad, PromptKey.Confirm);
                    if (FamilyOf(0) != InputFamily.Keyboard)
                    {
                        join += " or " + PromptRow.Inline(InputFamily.Keyboard, PromptKey.Confirm);
                    }

                    _cards[slot].ShowMessage(slot + 1, string.Empty, $"Press {join} to join");
                }
            }

            Offer("Ready", "Back");
            _prompts.Add(new Prompt(PromptKey.Move, "Pick"));
            _prompts.Add(new Prompt(PromptKey.Confirm, "Ready"));
            _prompts.Add(new Prompt(PromptKey.Back, "Back"));
        }

        private string DeviceOf(int slot) => FamilyOf(slot) == InputFamily.Gamepad ? "CONTROLLER" : "KEYBOARD";

        /// <summary>The guest's front door: their own card first, then the host's, which follows what the host does.</summary>
        private void PaintLobby(NetSession net)
        {
            _cards[0].ShowHero(2, "YOU", _lobby.Pick, _lobby.Ready);
            if (net != null && net.IsConnected)
            {
                _cards[1].ShowHero(1, "HOST", net.HostLobby.HostPick, net.HostLobby.HostReady, HostLine(net.HostLobby));
            }
            else
            {
                _cards[1].ShowMessage(1, "HOST", net != null ? net.Status : "Offline");
            }

            Offer(_lobby.Ready ? null : "Ready", _lobby.Ready ? "Not ready" : "Leave");
            if (!_lobby.Ready)
            {
                _prompts.Add(new Prompt(PromptKey.Move, "Pick"));
                _prompts.Add(new Prompt(PromptKey.Confirm, "Ready"));
            }

            _prompts.Add(new Prompt(PromptKey.Back, _lobby.Ready ? "Not ready" : "Leave"));
        }

        private static string HostLine(in LobbyState host)
        {
            if (host.InMatch)
            {
                return "The host is playing. You will join at the next checkpoint room.";
            }

            switch (host.HostScreen)
            {
                case FrontendScreen.Chapters:
                    return "The host is choosing a chapter…";
                case FrontendScreen.Launching:
                    return "Starting…";
                default:
                    return "The host is choosing a hero…";
            }
        }

        private void PaintChapters()
        {
            _text.Clear();
            _text.Append("CHAPTERS\n\n");
            for (int i = 0; i < _selection.ChapterCount; i++)
            {
                bool open = _selection.IsUnlocked(i, 0);
                string label = (_live[i] != null ? _live[i].DisplayName : "?") + (open ? string.Empty : "   [locked]");
                string line = $"  {(i == _selection.ChapterIndex ? ">" : " ")} {(open ? label : UiBuild.Tint(label, UiBuild.InkDim))}";
                _text.Append(i == _selection.ChapterIndex ? UiBuild.Tint(line, UiBuild.Gold) : line).Append('\n');
            }

            _text.Append("\nTier:  ");
            for (int t = 0; t < _selection.TierCount; t++)
            {
                bool open = _selection.IsUnlocked(_selection.ChapterIndex, t);
                string name = t < _tiers.Length && _tiers[t] != null ? _tiers[t].DisplayName : "?";
                string cell = t == _selection.TierIndex ? "[ " + name + " ]" : "  " + name + "  ";
                _text.Append(open ? cell : UiBuild.Tint(cell, UiBuild.InkDim));
            }

            if (_selection.IsResuming)
            {
                _text.Append("\n\nContinue from stage ").Append(_selection.LaunchStageIndex + 1);
            }

            if (_state.IsRemote(1) && !_state.IsReady(1))
            {
                _text.Append("\n\n").Append(UiBuild.Tint("Waiting for Player 2 to be ready.", UiBuild.InkDim));
            }

            _body.text = _text.ToString();
            string launch = _selection.CanLaunch ? "Launch" : "Locked";
            Offer(launch, "Back");
            _prompts.Add(new Prompt(PromptKey.Move, "Chapter and tier"));
            _prompts.Add(new Prompt(PromptKey.Confirm, launch));
            _prompts.Add(new Prompt(PromptKey.Back, "Back"));
        }

        /// <summary>What the two pointer buttons do here; null hides one.</summary>
        private void Offer(string primary, string back)
        {
            Label(_primary, primary);
            Label(_back, back);

            void Label(Button button, string label)
            {
                button.gameObject.SetActive(label != null);
                button.GetComponentInChildren<Text>(true).text = label;
            }
        }
    }
}
