using System.Collections.Generic;
using System.Linq;
using BattleBomb.Core.Chapters;
using BattleBomb.Core.Net;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Data;
using BattleBomb.Gameplay.Net;
using BattleBomb.Gameplay.Players;
using BattleBomb.UI.Chest;
using UnityEngine;
using UnityEngine.UI;

namespace BattleBomb.UI.Frontend
{
    /// <summary>
    /// How the front door looks: the title, character select, the guest's lobby and chapter select.
    /// </summary>
    public sealed partial class FrontendFlow
    {
        private const string CanvasName = "Frontend Canvas";

        private readonly List<Prompt> _prompts = new List<Prompt>();

        /// <summary>A passage stays this long, and longer for each of its words; it comes and goes this slowly, and climbs all the while.</summary>
        private const float PassageSeconds = 3f;
        private const float WordSeconds = 0.3f;
        private const float PassageFade = 0.8f;
        private const float PassageClimb = 6f;
        private const float PassageFoot = 40f;

        private readonly Button[] _titleRows = new Button[4];
        private readonly HeroCard[] _cards = new HeroCard[FrontendState.Slots];

        private GameObject _title;
        private GameObject _titlePicture;
        private GameObject _heroes;
        private GameObject _chapterPanel;
        private RectTransform _crawl;
        private readonly List<(Text Words, Image Picture, float Seconds)> _passages = new List<(Text, Image, float)>();
        private float _crawlTime;
        private SettingsPage _settings;
        private Text _ending;
        private Button[] _chapterRows;
        private Button[] _stageRows;
        private Text _tierName;
        private Button _easier;
        private Button _harder;
        private RawImage[] _winners;
        private Image[] _winnerRings;
        private Text _chapterName;
        private Text _chapterNote;
        private Text _tierNote;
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

        /// <summary>The words before the story, each passage low on its painting, which fills the screen.</summary>
        private void BuildCrawl(ChapterDefinition chapter)
        {
            _crawl = UiBuild.Rect("Crawl", _title.transform.parent.parent);
            _crawl.SetAsFirstSibling();
            UiBuild.Stretch(_crawl);
            _passages.Clear();
            _crawlTime = 0f;
            string[] passages = chapter.Crawl.Replace("\r", string.Empty).Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries);
            Sprite last = null;
            int painted = 0;
            for (int i = 0; i < passages.Length; i++)
            {
                Sprite painting = chapter.CrawlPictureOf(i);
                Image picture = painting != null && painting != last ? Cover("Painting", _crawl, painting).GetComponent<Image>() : null;
                last = painting;
                if (picture != null)
                {
                    picture.transform.SetSiblingIndex(painted++);
                }

                Text words = UiBuild.Legible(UiBuild.Label("Passage", _crawl, passages[i].Trim(), 44, UiBuild.Bone, TextAnchor.LowerCenter, UiBuild.Ui));
                words.verticalOverflow = VerticalWrapMode.Overflow;
                words.rectTransform.anchorMin = words.rectTransform.anchorMax = words.rectTransform.pivot = new Vector2(0.5f, 0f);
                words.rectTransform.sizeDelta = new Vector2(1120f, 0f);
                _passages.Add((words, picture, PassageSeconds + WordSeconds * passages[i].Split(' ').Length));
            }
        }

        /// <summary>One passage after another, and once the last is gone the host's story begins. A guest watches along until then.</summary>
        private void PaintCrawl(ChapterDefinition chapter)
        {
            if (chapter == null)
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
                BuildCrawl(chapter);
            }

            _crawlTime += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float since = _crawlTime;
            foreach ((Text words, Image picture, float seconds) in _passages)
            {
                words.canvasRenderer.SetAlpha(Mathf.Clamp01(Mathf.Min(since, seconds - since) / PassageFade));
                words.rectTransform.anchoredPosition = new Vector2(0f, PassageFoot + PassageClimb * since);
                if (picture != null)
                {
                    picture.canvasRenderer.SetAlpha(Mathf.Clamp01(since / PassageFade));
                }

                since -= seconds;
            }

            if (_lobby == null && since > 0f)
            {
                _state.Confirm(0);
            }

            Offer(null, _lobby == null ? "Skip" : null);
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
                _chapterRows[i] = UiBuild.Button(chapters, _live[i].DisplayName, 100f, 0f, 560f, 104f, 44,
                    () => _selection.MoveChapter(chapter - _selection.ChapterIndex));
            }

            _stageRows = new Button[_live.Count > 0 ? _live.Max(each => each.Stages.Count) : 0];
            for (int i = 0; i < _stageRows.Length; i++)
            {
                int stage = i;
                _stageRows[i] = UiBuild.Button(chapters, "Stage", 160f, 0f, 500f, 80f, 36, () => _selection.Replay(stage));
            }

            RectTransform board = UiBuild.Framed("Board", chapters, UiBuild.Board, UiBuild.Brass, 20f).rectTransform;
            UiBuild.Pin(board, 700f, 140f, 1120f, 442f);
            _chapterName = UiBuild.Label("Name", board, string.Empty, 72, UiBuild.Bone, TextAnchor.MiddleLeft, UiBuild.Display).At(48f, 40f, 1020f, 76f);
            _chapterNote = UiBuild.Label("Note", board, string.Empty, 34, UiBuild.Up, TextAnchor.MiddleLeft, UiBuild.Ui).At(48f, 130f, 1020f, 44f);
            UiBuild.Caps("Difficulty", board, "DIFFICULTY", UiBuild.Brass, TextAnchor.MiddleLeft).At(48f, 204f, 600f, 40f);
            _easier = HeroCard.Stepper(board, -1, 48f, 270f, by => _selection.MoveTier(by));
            _harder = HeroCard.Stepper(board, 1, 492f, 270f, by => _selection.MoveTier(by));
            Image chosen = UiBuild.Round("Chosen", board, UiBuild.Well, 14f);
            UiBuild.Pin(chosen.rectTransform, 140f, 258f, 340f, 104f);
            _tierName = UiBuild.Label("Name", chosen.transform, string.Empty, 44, UiBuild.Bone, TextAnchor.MiddleCenter, UiBuild.Display);

            float across = 1072f - _roster.Length * 116f + 12f;
            UiBuild.Caps("Beaten By", board, "BEATEN BY", UiBuild.Brass, TextAnchor.MiddleLeft).At(across, 204f, 400f, 40f);
            _winners = new RawImage[_roster.Length];
            _winnerRings = new Image[_roster.Length];
            for (int i = 0; i < _winners.Length; i++)
            {
                _winners[i] = HeroCard.Ring(board, across + i * 116f, 258f, 104f, 4f, UiBuild.BrassDim, out _winnerRings[i]);
                _winners[i].texture = _roster[i].Drawing(HeroDrawing.HeadNeutral);
            }

            _tierNote = UiBuild.Label("Too Hard", board, string.Empty, 30, UiBuild.Worse, TextAnchor.MiddleLeft, UiBuild.Ui).At(48f, 378f, 1020f, 40f);
        }

        private void BuildTitle(Transform page)
        {
            // The picture covers the whole screen, whatever its shape; the rest stays on the page.
            RectTransform title = UiBuild.Rect("Title", page);
            UiBuild.Stretch(title);
            _title = title.gameObject;
            _titlePicture = Cover("Title Picture", page.parent, _titleBackground).gameObject;
            _titlePicture.transform.SetAsFirstSibling();

            UiBuild.Legible(UiBuild.Label("Version", title, "Version " + Application.version, UiBuild.MinText, UiBuild.Bone, TextAnchor.UpperRight, UiBuild.Ui))
                .At(1120f, 24f, 700f, 44f);

            float[] knights = { 118f, 358f, 1582f, 1342f };
            for (int i = 0; i < _roster.Length && i < knights.Length; i++)
            {
                bool isTurned = i >= 2;
                RectTransform knight = Picture("Knight", title, _roster[i].Portrait);
                UiBuild.Pin(knight, knights[i] + (isTurned ? 220f : 0f), 640f, 220f, 305f);
                knight.localScale = new Vector3(isTurned ? -1f : 1f, 1f, 1f);
            }

            UiBuild.Pin(Picture("Logo", title, _logo), 462f, 190f, 996f, 137f);
            _ending = UiBuild.Label("Ending", title, string.Empty, 34, UiBuild.Worse, TextAnchor.MiddleCenter, UiBuild.Ui)
                .At(210f, 330f, 1500f, 88f);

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

        /// <summary>A picture over all of its parent, cut where the shapes differ.</summary>
        private static RectTransform Cover(string name, Transform parent, Sprite sprite)
        {
            RectTransform picture = Picture(name, parent, sprite);
            var cover = picture.gameObject.AddComponent<AspectRatioFitter>();
            cover.aspectRatio = sprite.rect.width / sprite.rect.height;
            cover.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            return picture;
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
            ChapterDefinition crawl = isLobby ? HostCrawl() : _state.Screen == FrontendScreen.Crawl ? _live[_selection.ChapterIndex] : null;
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
                    _cards[slot].ShowHero(slot + 1, "ONLINE", _state.PickOf(slot), _state.IsReady(slot), _session.Net.GuestBadge,
                        doing: _state.IsReady(slot) ? "Ready when you are." : "Choosing a hero…", isQuiet: _session.Net.HasProblem);
                }
                else if (_state.IsJoined(slot))
                {
                    _cards[slot].ShowHero(slot + 1, DeviceOf(slot), _state.PickOf(slot), _state.IsReady(slot), _session.BadgeOf(_state.PickOf(slot)), TakenFrom(slot));
                }
                else
                {
                    // Player 1 keeps the device they came in on (D57): with Player 1 on the
                    // keyboard, Enter is theirs, and only a pad can join.
                    string join = PromptRow.Inline(MachineButtons.PadFamily, PromptKey.Confirm);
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

        private string DeviceOf(int slot) => FamilyOf(slot) == InputFamily.Keyboard ? "KEYBOARD" : "CONTROLLER";

        /// <summary>The guest's front door: their own card first, then the host's, which follows what the host does.</summary>
        private void PaintLobby(NetSession net)
        {
            _cards[0].ShowHero(2, "YOU", _lobby.Pick, _lobby.Ready, _session.BadgeOf(_lobby.Pick), TakenFrom(0));
            if (net != null && net.IsConnected && net.HostLobby is LobbyState host)
            {
                _cards[1].ShowHero(1, "HOST", host.HostPick, host.HostReady, host.HostBadge, doing: HostLine(host, _lobby.Ready), isQuiet: net.HasProblem);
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

        /// <summary>The chapter the host's story is starting with the words of, or null. Only one chapter has any.</summary>
        private ChapterDefinition HostCrawl() =>
            _session.Net.IsConnected && _session.Net.HostLobby?.HostScreen == FrontendScreen.Crawl ? _live.Find(each => each.Crawl != null) : null;

        private static string HostLine(in LobbyState host, bool isReady)
        {
            if (host.InMatch)
            {
                return isReady ? "The host is playing. You will join at the next checkpoint room."
                    : "The host is playing. Press Ready to join at the next checkpoint room.";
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
            float down = 140f;
            for (int i = 0; i < _chapterRows.Length; i++)
            {
                Paint(_chapterRows[i], i == _selection.ChapterIndex && _selection.ReplayStage < 0, _selection.IsUnlocked(i, 0));
                Put(_chapterRows[i], 136f);
                for (int stage = 0; i == _selection.ChapterIndex && stage < _stageRows.Length; stage++)
                {
                    bool isOffered = _selection.CanReplay(stage);
                    _stageRows[stage].gameObject.SetActive(isOffered);
                    if (isOffered)
                    {
                        _stageRows[stage].GetComponentInChildren<Text>().text = StageName(stage);
                        UiBuild.Mark(_stageRows[stage], stage == _selection.ReplayStage);
                        Put(_stageRows[stage], 96f);
                    }
                }
            }

            _tierName.text = _tiers[_selection.TierIndex].DisplayName;
            _tierName.color = _selection.IsSelectionUnlocked ? UiBuild.Bone : UiBuild.Faint;
            _easier.gameObject.SetActive(_selection.TierIndex > 0);
            _harder.gameObject.SetActive(_selection.TierIndex < _tiers.Length - 1);
            for (int i = 0; i < _winners.Length; i++)
            {
                bool hasWon = _session.Progress.HasWon(_selection.SelectedChapter.Id, _selection.TierIndex, _roster[i].Element);
                _winners[i].color = hasWon ? Color.white : new Color(0.16f, 0.14f, 0.2f);
                _winnerRings[i].color = hasWon ? UiBuild.Brass : UiBuild.BrassDim;
            }

            _chapterName.text = _live.Count > 0 ? _live[_selection.ChapterIndex].DisplayName : null;
            _chapterNote.text = _state.IsRemote(1) && !_state.IsReady(1) ? "Waiting for Player 2 to be ready."
                : !_selection.CanLaunch ? "Locked"
                : _selection.IsResuming ? "Continue: " + StageName(_selection.LaunchStageIndex)
                : _selection.ReplayStage >= 0 ? "Play again: " + StageName(_selection.ReplayStage)
                : _selection.LeavesPlace ? $"From the start. Your place on {_tiers[_session.Progress.ResumeTierIndex].DisplayName} is kept."
                : null;

            _tierNote.text = _selection.IsSelectionUnlocked && _selection.IsTooHard ? $"Too hard for {_roster[_state.PickOf(Weakest)].DisplayName} yet" : null;

            string StageName(int stage) => _selection.SelectedChapter.Stages[stage].DisplayName;

            void Put(Button row, float height)
            {
                var place = (RectTransform)row.transform;
                place.anchoredPosition = new Vector2(place.anchoredPosition.x, -down);
                down += height;
            }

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
            _prompts.Add(new Prompt(PromptKey.Move, _selection.CanReplay(0) ? "Chapter, stage and difficulty" : "Chapter and difficulty"));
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
