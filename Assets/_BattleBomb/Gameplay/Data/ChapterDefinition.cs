using System.Collections.Generic;
using BattleBomb.Core.Chapters;
using UnityEngine;

namespace BattleBomb.Gameplay.Data
{
    /// <summary>An ordered list of stages (D48). When the story arrives, Chapter 1 is one of these.</summary>
    [CreateAssetMenu(menuName = "BattleBomb/Chapter Definition", fileName = "Chapter")]
    public sealed class ChapterDefinition : ScriptableObject
    {
        [SerializeField] private string _id = "chapter";
        [SerializeField] private string _displayName = "Chapter";
        [SerializeField] private StageDefinition[] _stages = new StageDefinition[0];

        [Tooltip("This many of the stages tell how it all began: a player who has beaten the chapter starts after them.")]
        [SerializeField] private int _openingStages;

        [Tooltip("The words that are read before the opening, a blank line between two passages. None: straight in.")]
        [SerializeField] private TextAsset _crawl;

        [Tooltip("The painting behind each passage. The last one stays for those that have none.")]
        [SerializeField] private Sprite[] _crawlPictures = new Sprite[0];

        [Tooltip("Reaching a chest room with everyone standing gives them all their health and mana back.")]
        [SerializeField] private bool _restAtChest = true;

        [Tooltip("After a wipe, the rooms already won since the last chest open without a fight. Off: they are fought again (D49).")]
        [SerializeField] private bool _wonRoomsStayWon;

        [Tooltip("With two players, an elite and the boss drop a piece for each of them. Off: one for both (D23).")]
        [SerializeField] private bool _paysEach;

        [Tooltip("A new run on a difficulty already beaten is given a twist, told on the loading screen.")]
        [SerializeField] private bool _givesTwists;

        [SerializeField] private Trials _trials;

        public string Id => _id;

        public bool RestAtChest => _restAtChest;

        public bool WonRoomsStayWon => _wonRoomsStayWon;

        public bool PaysEach => _paysEach;

        public bool GivesTwists => _givesTwists;

        public Trials Trials => _trials;

        public string Crawl => _crawl != null ? _crawl.text : null;

        public Sprite CrawlPictureOf(int passage) =>
            _crawlPictures.Length > 0 ? _crawlPictures[Mathf.Min(passage, _crawlPictures.Length - 1)] : null;

        public string DisplayName => _displayName;

        public IReadOnlyList<StageDefinition> Stages => _stages;

        public StageDefinition StageAt(int index) =>
            _stages != null && index >= 0 && index < _stages.Length ? _stages[index] : null;

        public ChapterSpec ToRuntime()
        {
            var stages = new List<StageSpec>(_stages != null ? _stages.Length : 0);
            if (_stages != null)
            {
                for (int i = 0; i < _stages.Length; i++)
                {
                    if (_stages[i] != null)
                    {
                        stages.Add(_stages[i].ToRuntime());
                    }
                }
            }

            return new ChapterSpec(_id, _displayName, stages.ToArray(), _openingStages);
        }

        public static ChapterSpec[] ToRuntime(IReadOnlyList<ChapterDefinition> definitions)
        {
            var specs = new List<ChapterSpec>();
            if (definitions != null)
            {
                for (int i = 0; i < definitions.Count; i++)
                {
                    if (definitions[i] != null)
                    {
                        specs.Add(definitions[i].ToRuntime());
                    }
                }
            }

            return specs.ToArray();
        }
    }
}
