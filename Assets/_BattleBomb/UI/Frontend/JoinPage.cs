using BattleBomb.Core.Feel;
using BattleBomb.Core.Players;
using BattleBomb.Gameplay.Session;
using BattleBomb.UI.Chest;
using UnityEngine;

namespace BattleBomb.UI.Frontend
{
    /// <summary>The knights a friend may pick from as they sit down in a checkpoint room (D59). Draws <see cref="CouchJoin"/>, which steers it.</summary>
    [DisallowMultipleComponent]
    public sealed class JoinPage : MonoBehaviour
    {
        private CouchJoin _join;
        private GameObject _page;
        private HeroCard _card;
        private PromptRow _prompts;
        private (int, InputFamily) _shown;

        private void Start() => _join = FindAnyObjectByType<CouchJoin>();

        private void LateUpdate()
        {
            if (_join == null)
            {
                return;
            }

            bool isOpen = _page != null && _page.activeSelf;
            if (isOpen != _join.IsAsking)
            {
                Build();
                _page.SetActive(!isOpen);
                SoundBoard.Play(isOpen ? SoundId.PauseOut : SoundId.PauseIn);
                _shown = (-1, default);
            }

            (int, InputFamily) now = (_join.Pick, _join.Family);
            if (!_join.IsAsking || now == _shown)
            {
                return;
            }

            if (_shown.Item1 >= 0 && _shown.Item1 != _join.Pick)
            {
                SoundBoard.Play(SoundId.MenuMove);
            }

            _shown = now;
            _card.ShowHero(2, string.Empty, _join.Pick, isReady: false, GameSession.Find().BadgeOf(_join.Pick), _join.Taken);
            _prompts.Show(new[] { new Prompt(PromptKey.Move, "Pick"), new Prompt(PromptKey.Confirm, "Join"), new Prompt(PromptKey.Back, "Not now") }, _join.Family);
        }

        private void Build()
        {
            if (_page != null)
            {
                return;
            }

            Color dim = UiBuild.Bed;
            dim.a = 0.74f;
            RectTransform page = UiBuild.Page("Join", UiBuild.MenuCanvas("Join Canvas", transform, 200, takesPointer: true), dim);
            _page = page.parent.gameObject;
            _page.SetActive(false);
            UiBuild.Label("Heading", page, "PLAYER 2 JOINS", 72, UiBuild.Gold, TextAnchor.MiddleCenter, UiBuild.Display).At(560f, 30f, 800f, 80f);
            _card = new HeroCard(page, 540f, GameSession.Find().Roster, _join.Step, hero => _join.Step(hero - _join.Pick));
            _prompts = PromptRow.AtFoot(page);
        }
    }
}
