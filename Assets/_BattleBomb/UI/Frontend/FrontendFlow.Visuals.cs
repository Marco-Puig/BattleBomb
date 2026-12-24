using System.Collections.Generic;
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
    /// How the front door looks: the title, character select, the guest's lobby and chapter select, as in `design/hud-menus/`.
    /// </summary>
    public sealed partial class FrontendFlow
    {
        private const string CanvasName = "Frontend Canvas";

        private readonly List<Prompt> _prompts = new List<Prompt>();
        private const float CrawlSpeed = 90f;

        private readonly Button[] _titleRows = new Button[4];
        private readonly HeroCard[] _cards = new HeroCard[FrontendState.Slots];

        private GameObject _title;
        private GameObject _titlePicture;
        private GameObject _heroes;
        private GameObject _chapterPanel;
        private RectTransform _crawl;
        private RectTransform _crawlWords;
        private SettingsPage _settings;
        private Text _ending;
        private Button[] _chapterRows;
        private Button[] _tierRows;
        private Text _chapterName;
        private Text _chapterNote;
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
            RectTransform page = UiBuild.Page("Front Door", canvas, UiBuild.Bed);
            BuildTitle(page);

            RectTransform heroes = UiBuild.Rect("Heroes", page);
            UiBuild.Stretch(heroes);
            UiBuild.Heading(heroes, "CHOOSE YOUR HERO");
            for (int i = 0; i < _cards.Length; i++)
            {
                int slot = i;
                _cards[i] = new HeroCard(heroes, 100f + i * 880f, _roster, by => StepPick(slot, by), hero => PickHero(slot, hero));
            }

            _heroes = heroes.gameObject;
            BuildChapters(page);

            _promptRow = PromptRow.AtFoot(page);
            _back = UiBuild.FootButton(page, "Back", 0, () => Press(isBack: true));
            _primary = UiBuild.FootButton(page, "Primary", 1, () => Press(isBack: false));
            _settings = new SettingsPage(canvas, _session, SettingsRows.Title);
        }

        /// <summary>The words that go up the screen before the story, each passage under its picture. A grey box stands in for each.</summary>
        private void BuildCrawl(string words)
        {
            _crawl = UiBuild.Rect("Crawl", _title.transform.parent);
            _crawl.gameObject.AddComponent<RectMask2D>();
            UiBuild.Pin(_crawl, 0f, 0f, 1920f, 900f);
            _crawlWords = UiBuild.Rect("Words", _crawl);
            string[] passages = words.Replace("\r", string.Empty).Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries);
            float down = 0f;
            for (int i = 0; i < passages.Length; i++)
            {
                RectTransform picture = UiBuild.Round("Picture", _crawlWords, UiBuild.Board, 20f).rectTransform;
                UiBuild.Pin(picture, 560f, down, 800f, 450f);
                UiBuild.Stretch(UiBuild.Label("Name", picture, $"PICTURE {i + 1}", 48, UiBuild.Faint, TextAnchor.MiddleCenter, UiBuild.Display).rectTransform);
                Text passage = UiBuild.Label("Passage", _crawlWords, passages[i].Trim(), 48, UiBuild.Bone, TextAnchor.UpperCenter, UiBuild.Ui);
                passage.verticalOverflow = VerticalWrapMode.Overflow;
                passage.At(410f, down + 490f, 1100f, 0f);
                UiBuild.Pin(passage.rectTransform, 410f, down + 490f, 1100f, passage.preferredHeight);
                down += 490f + passage.preferredHeight + 130f;
            }

            UiBuild.Pin(_crawlWords, 0f, 900f, 1920f, down);
        }

        /// <summary>Up it goes, and once the last of it is gone the host's story begins. A guest watches along until then.</summary>
        private void PaintCrawl(string words)
        {
            if (words == null)
            {
                if (_crawl != null)
                {
                    Destroy(_crawl.gameObject);
                    _crawl = null;
                }

                return;
            }

            if (_crawl == null)
            {
                BuildCrawl(words);
            }

            _crawlWords.anchoredPosition += Vector2.up * (CrawlSpeed * Mathf.Min(Time.unscaledDeltaTime, 0.05f));
            if (_lobby == null && _crawlWords.anchoredPosition.y > _crawlWords.sizeDelta.y)
            {
                _state.Confirm(0);
            }

            Offer(_lobby == null ? "Skip" : null, null);
            if (_lobby == null)
            {
                _prompts.Add(new Prompt(PromptKey.Confirm, "Skip"));
            }
        }

        private void BuildChapters(Transform page)
        {
            RectTransform chapters = UiBuild.Rect("Chapters", page);
            UiBuild.Stretch(chapters);
            _chapterPanel = chapters.gameObject;
            UiBuild.Heading(chapters, "CHAPTERS");
            _chapterRows = new Button[_live.Count];
            for (int i = 0; i < _chapterRows.Length; i++)
            {
                int chapter = i;
                _chapterRows[i] = UiBuild.Button(chapters, _live[i].DisplayName, 100f, 140f + i * 136f, 560f, 104f, 44,
                    () => _selection.MoveChapter(chapter - _selection.ChapterIndex));
            }

            RectTransform board = UiBuild.Framed("Board", chapters, UiBuild.Board, UiBuild.Brass, 20f).rectTransform;
            UiBuild.Pin(board, 700f, 140f, 1120f, 442f);
            _chapterName = UiBuild.Label("Name", board, string.Empty, 72, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Display).At(48f, 40f, 1020f, 76f);
            _chapterNote = UiBuild.Label("Note", board, string.Empty, 34, UiBuild.Up, TextAnchor.MiddleLeft, UiBuild.Ui).At(48f, 130f, 1020f, 44f);
            UiBuild.Caps("Difficulty", board, "DIFFICULTY", UiBuild.Brass, TextAnchor.MiddleLeft).At(48f, 230f, 600f, 40f);
            _tierRows = new Button[_tiers.Length];
            for (int i = 0; i < _tierRows.Length; i++)
            {
                int tier = i;
                _tierRows[i] = UiBuild.Button(board, _tiers[i] != null ? _tiers[i].DisplayName : "?", 48f + i * 344f, 290f, 320f, 104f, 40,
                    () => _selection.MoveTier(tier - _selection.TierIndex));
            }
        }

        private void BuildTitle(Transform page)
        {
            // The picture covers the whole screen, whatever its shape; the rest stays on the page.
            RectTransform title = UiBuild.Rect("Title", page);
            UiBuild.Stretch(title);
            _title = title.gameObject;
            _titlePicture = Picture("Title Picture", page.parent, _titleBackground).gameObject;
            _titlePicture.transform.SetAsFirstSibling();
            var cover = _titlePicture.AddComponent<AspectRatioFitter>();
            cover.aspectRatio = 1.5f;
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

            float[] knights = { 118f, 358f, 1342f, 1582f };
            for (int i = 0; i < _knights.Length && i < knights.Length; i++)
            {
                bool isTurned = i >= 2;
                RectTransform knight = Picture("Knight", title, _knights[i]);
                UiBuild.Pin(knight, knights[i] + (isTurned ? 220f : 0f), 640f, 220f, 305f);
                knight.localScale = new Vector3(isTurned ? -1f : 1f, 1f, 1f);
            }

            UiBuild.Pin(Picture("Logo", title, _logo), 462f, 190f, 996f, 137f);
            _ending = UiBuild.Label("Ending", title, string.Empty, 34, UiBuild.Worse, TextAnchor.MiddleCenter, UiBuild.Ui)
                .At(460f, 346f, 1000f, 46f);

            for (int i = 0; i < _titleRows.Length; i++)
            {
                int row = i;
                _titleRows[i] = UiBuild.Button(title, "Row", 700f, 420f + i * 128f, 520f, 104f, 48, () =>
                {
                    _state.MoveTitle(row - _state.TitleCursor);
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
            if (_title == null)
            {
                return;
            }

            bool isLobby = _lobby != null;
            bool isTitle = !isLobby && _state.Screen == FrontendScreen.Title;
            string crawl = isLobby ? HostCrawl() : _state.Screen == FrontendScreen.Crawl ? _live[_selection.ChapterIndex].Crawl : null;
            bool isHeroes = crawl == null && (isLobby || _state.Screen == FrontendScreen.Characters);
            _title.SetActive(isTitle);
            _titlePicture.SetActive(isTitle);
            _heroes.SetActive(isHeroes);
            _chapterPanel.SetActive(!isTitle && !isHeroes && crawl == null);

            _prompts.Clear();
            PaintCrawl(crawl);
            if (crawl != null)
            {
                // It has the whole page.
            }
            else if (isLobby)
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
            for (int i = 0; i < _titleRows.Length; i++)
            {
                bool isOffered = i < _state.TitleOptions.Count;
                _titleRows[i].gameObject.SetActive(isOffered);
                _titleRows[i].GetComponentInChildren<Text>(true).text = isOffered ? _state.TitleOptions[i].ToString() : null;
                UiBuild.Mark(_titleRows[i], i == _state.TitleCursor);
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
                        doing: _state.IsReady(slot) ? "Ready when you are." : "Choosing a hero…");
                }
                else if (_state.IsJoined(slot))
                {
                    _cards[slot].ShowHero(slot + 1, DeviceOf(slot), _state.PickOf(slot), _state.IsReady(slot), TakenFrom(slot));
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
            _cards[0].ShowHero(2, "YOU", _lobby.Pick, _lobby.Ready, TakenFrom(0));
            if (net != null && net.IsConnected && net.HostLobby is LobbyState host)
            {
                _cards[1].ShowHero(1, "HOST", host.HostPick, host.HostReady, doing: HostLine(host));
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

        /// <summary>The words the host's story is starting with, or null. Only one chapter has any.</summary>
        private string HostCrawl() =>
            _session.Net.IsConnected && _session.Net.HostLobby?.HostScreen == FrontendScreen.Crawl ? _live.Find(each => each.Crawl != null)?.Crawl : null;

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
            for (int i = 0; i < _chapterRows.Length; i++)
            {
                Paint(_chapterRows[i], i == _selection.ChapterIndex, _selection.IsUnlocked(i, 0));
            }

            for (int i = 0; i < _tierRows.Length; i++)
            {
                Paint(_tierRows[i], i == _selection.TierIndex, _selection.IsUnlocked(_selection.ChapterIndex, i));
            }

            _chapterName.text = _live.Count > 0 ? _live[_selection.ChapterIndex].DisplayName : null;
            _chapterNote.text = _state.IsRemote(1) && !_state.IsReady(1) ? "Waiting for Player 2 to be ready."
                : !_selection.CanLaunch ? "Locked"
                : _selection.IsResuming ? "Continue from " + _selection.SelectedChapter.Stages[_selection.LaunchStageIndex].DisplayName
                : null;

            void Paint(Button button, bool isChosen, bool isOpen)
            {
                UiBuild.Mark(button, isChosen);
                if (!isOpen)
                {
                    button.GetComponentInChildren<Text>().color = isChosen ? UiBuild.BoardDeep : UiBuild.Faint;
                }
            }

            string launch = _selection.CanLaunch ? "Launch" : "Locked";
            Offer(launch, "Back");
            _prompts.Add(new Prompt(PromptKey.Move, "Chapter and difficulty"));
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
