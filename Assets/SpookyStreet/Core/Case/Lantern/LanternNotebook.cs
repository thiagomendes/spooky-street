using System;
using System.Collections.Generic;
using SpookyStreet.Core.Localization;
using NotebookKeys = SpookyStreet.Core.Localization.LocalizationKeys.Notebook;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// One clue sticker of the lantern case (§5): a perception the child earned by looking, listening or talking.
    /// Stickers live in one tray shared by every question; none says which question it belongs to.
    /// </summary>
    public sealed class LanternSticker
    {
        internal LanternSticker(string id, LanternFact fact, string placeAnchor, string noteKey, string tagKey)
        {
            Id = id;
            Fact = fact;
            PlaceAnchor = placeAnchor;
            NoteKey = noteKey;
            TagKey = tagKey;
        }

        /// <summary>Stable saved ID, e.g. "c01.sticker.small_prints" (answers and the notebook field store these).</summary>
        public string Id { get; }

        /// <summary>The fact that earns the sticker. Nothing else can.</summary>
        public LanternFact Fact { get; }

        /// <summary>Where the clue is found (a <see cref="LanternAnchors"/> ID): the "?" outline's place badge (§7).</summary>
        public string PlaceAnchor { get; }

        /// <summary>What the child perceived (shown on tap). Never a conclusion.</summary>
        public string NoteKey { get; }

        /// <summary>Short name (final card, accessibility).</summary>
        public string TagKey { get; }

        public bool Found(LanternState state) => state != null && state.Has(Fact);

        /// <summary>Not found yet. Every clue stays findable, before and after the stamp (§8).</summary>
        public bool Outstanding(LanternState state) => !Found(state);
    }

    /// <summary>
    /// One question of the lantern case (§4): raised by the world, one slot per idea, answered only by a set of found
    /// stickers that covers every idea with a different sticker. The decoy belongs to no idea.
    /// </summary>
    public sealed class LanternQuestion : IDeductionQuestion
    {
        internal LanternQuestion(string id, string questionKey, string answerKey, LanternFact solvedFact,
            LanternFact[] raisedBy, string[][] ideas, string[] decoys, string[] musing)
        {
            Id = id;
            QuestionKey = questionKey;
            AnswerKey = answerKey;
            SolvedFact = solvedFact;
            RaisedBy = raisedBy;
            var list = new List<IReadOnlyList<string>>(ideas.Length);
            foreach (var idea in ideas)
            {
                list.Add(idea);
            }

            Ideas = list;
            Decoys = decoys ?? Array.Empty<string>();
            MusingParts = musing;
        }

        /// <summary>Stable ID, e.g. "c01.note.q_who".</summary>
        public string Id { get; }

        public string QuestionKey { get; }

        /// <summary>The answer words, shown only once the child has solved it.</summary>
        public string AnswerKey { get; }

        public LanternFact SolvedFact { get; }

        /// <summary>Any of these facts raises the question.</summary>
        public IReadOnlyList<LanternFact> RaisedBy { get; }

        public IReadOnlyList<IReadOnlyList<string>> Ideas { get; }

        public int SlotCount => Ideas.Count;

        public IReadOnlyList<string> Decoys { get; }

        /// <summary>Pip's musing when stuck: two pictures (puppet part IDs) that reframe the question, never a pairing.</summary>
        public IReadOnlyList<string> MusingParts { get; }

        /// <summary>The detective's extra: never needed for the stamp.</summary>
        public bool IsExtra => SolvedFact == LanternFact.SolvedWhy;

        public bool IsRaised(LanternState state)
        {
            if (state == null)
            {
                return false;
            }

            foreach (var fact in RaisedBy)
            {
                if (state.Has(fact))
                {
                    return true;
                }
            }

            return state.Has(SolvedFact);
        }

        public bool IsSolved(LanternState state) => state != null && state.Has(SolvedFact);

        public bool Fits(string stickerId)
        {
            foreach (var idea in Ideas)
            {
                foreach (string s in idea)
                {
                    if (s == stickerId)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        public bool IsDecoy(string stickerId)
        {
            foreach (string s in Decoys)
            {
                if (s == stickerId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Index of the first idea the found stickers cannot cover yet (best matching), or -1 when they cover all. The
        /// hints use it to point to an area (§7); it never leaves Core as a pairing.
        /// </summary>
        public int FirstUncoveredIdea(IEnumerable<string> found)
        {
            var list = new List<string>(found ?? Array.Empty<string>());
            var covered = new bool[SlotCount];
            foreach (int idea in CaseDeduction.Match(this, list))
            {
                if (idea >= 0)
                {
                    covered[idea] = true;
                }
            }

            for (int i = 0; i < covered.Length; i++)
            {
                if (!covered[i])
                {
                    return i;
                }
            }

            return -1;
        }
    }

    /// <summary>What a question page shows.</summary>
    public sealed class LanternNotebookQuestion
    {
        internal LanternNotebookQuestion(LanternQuestion definition, bool solved, IReadOnlyList<string> answer)
        {
            Definition = definition;
            Solved = solved;
            AnswerStickers = answer;
        }

        public LanternQuestion Definition { get; }

        public string QuestionKey => Definition.QuestionKey;

        public bool Solved { get; }

        /// <summary>The answer words, or null while unsolved.</summary>
        public string AnswerKey => Solved ? Definition.AnswerKey : null;

        /// <summary>The comic's stickers (the child's own, in idea order), or null while unsolved.</summary>
        public IReadOnlyList<string> AnswerStickers { get; }
    }

    /// <summary>
    /// The notebook for a state: the raised questions, the shared tray, how many clues are still out (a "?" outline
    /// each, never a number on screen), and whether the stamp and its final card show. No count of found clues is
    /// offered: the final card lists the discoveries in the order found, nothing more (engagement: no totals).
    /// </summary>
    public sealed class LanternNotebookPage
    {
        internal LanternNotebookPage(IReadOnlyList<LanternNotebookQuestion> questions, IReadOnlyList<LanternSticker> tray,
            int outstanding, bool stamped)
        {
            Questions = questions;
            Tray = tray;
            OutstandingCount = outstanding;
            Stamped = stamped;
        }

        /// <summary>Only the questions the world has raised, in case order.</summary>
        public IReadOnlyList<LanternNotebookQuestion> Questions { get; }

        /// <summary>Every found sticker, in the order found.</summary>
        public IReadOnlyList<LanternSticker> Tray { get; }

        /// <summary>Clues still out in the world: the number of "?" outlines to draw.</summary>
        public int OutstandingCount { get; }

        /// <summary>The case is stamped: the stamp and the final card (the discoveries, in order) show.</summary>
        public bool Stamped { get; }

        public string StampKey => NotebookKeys.CaseClosedStamp;
    }

    /// <summary>
    /// The lantern case's notebook (§4, §5): the 11 stickers, the three questions with their ideas and the page model.
    /// Questions never answer themselves: an answer exists only after the child places a right set
    /// (<see cref="CaseDeduction"/>), which the reducer records as a solved fact. Pure.
    /// </summary>
    public static class LanternNotebook
    {
        public const string QuestionWho = "c01.note.q_who";
        public const string QuestionWay = "c01.note.q_way";
        public const string QuestionWhy = "c01.note.q_why";

        public const string StarLantern = "c01.sticker.star_lantern";
        public const string WindowGirl = "c01.sticker.window_girl";
        public const string ValeWatch = "c01.sticker.vale_watch";
        public const string BenchView = "c01.sticker.bench_view";
        public const string SideGate = "c01.sticker.side_gate";
        public const string SmallPrints = "c01.sticker.small_prints";
        public const string NanaHat = "c01.sticker.nana_hat";
        public const string StarScraps = "c01.sticker.star_scraps";
        public const string DarkPorch = "c01.sticker.dark_porch";
        public const string WindowView = "c01.sticker.window_view";

        /// <summary>The honest decoy: a scrap of Bea's pumpkin lantern (orange, crinkly, round-edged).</summary>
        public const string OrangeScrap = "c01.sticker.orange_scrap";

        /// <summary>Every sticker, in case order (§5). The tray shows found ones in the order the child found them.</summary>
        public static readonly IReadOnlyList<LanternSticker> Stickers = new[]
        {
            new LanternSticker(StarLantern, LanternFact.LanternSeen, LanternAnchors.Porch, LocalizationKeys.Lantern.NoteStarLantern, LocalizationKeys.Lantern.TagStarLantern),
            new LanternSticker(WindowGirl, LanternFact.WindowGirl, LanternAnchors.Porch, LocalizationKeys.Lantern.NoteWindowGirl, LocalizationKeys.Lantern.TagWindowGirl),
            new LanternSticker(ValeWatch, LanternFact.ValeSpoke, LanternAnchors.Bench, LocalizationKeys.Lantern.NoteValeWatch, LocalizationKeys.Lantern.TagValeWatch),
            new LanternSticker(BenchView, LanternFact.ViewChecked, LanternAnchors.Bench, LocalizationKeys.Lantern.NoteBenchView, LocalizationKeys.Lantern.TagBenchView),
            new LanternSticker(SideGate, LanternFact.GateExamined, LanternAnchors.SideGate, LocalizationKeys.Lantern.NoteSideGate, LocalizationKeys.Lantern.TagSideGate),
            new LanternSticker(SmallPrints, LanternFact.PrintsMeasured, LanternAnchors.SideGate, LocalizationKeys.Lantern.NoteSmallPrints, LocalizationKeys.Lantern.TagSmallPrints),
            new LanternSticker(NanaHat, LanternFact.NanaSpoke, LanternAnchors.NanaPorch, LocalizationKeys.Lantern.NoteNanaHat, LocalizationKeys.Lantern.TagNanaHat),
            new LanternSticker(StarScraps, LanternFact.ScrapsExamined, LanternAnchors.Green, LocalizationKeys.Lantern.NoteStarScraps, LocalizationKeys.Lantern.TagStarScraps),
            new LanternSticker(DarkPorch, LanternFact.BeaSpoke, LanternAnchors.BeaCorner, LocalizationKeys.Lantern.NoteDarkPorch, LocalizationKeys.Lantern.TagDarkPorch),
            new LanternSticker(WindowView, LanternFact.ViewExamined, LanternAnchors.Loft, LocalizationKeys.Lantern.NoteWindowView, LocalizationKeys.Lantern.TagWindowView),
            new LanternSticker(OrangeScrap, LanternFact.ScrapExamined, LanternAnchors.Porch, LocalizationKeys.Lantern.NoteOrangeScrap, LocalizationKeys.Lantern.TagOrangeScrap),
        };

        /// <summary>The three questions in case order (§4).</summary>
        public static readonly IReadOnlyList<LanternQuestion> Questions = new[]
        {
            // Raised by the intro (the lantern on the hook). Someone seen; her sign; a child. The orange scrap tempts the
            // "sign" idea and is set aside after many tries.
            new LanternQuestion(QuestionWho, LocalizationKeys.Lantern.QuestionWho, LocalizationKeys.Lantern.AnswerWho, LanternFact.SolvedWho,
                new[] { LanternFact.LanternGift },
                new[]
                {
                    new[] { WindowGirl },
                    new[] { StarLantern, StarScraps },
                    new[] { SmallPrints, NanaHat },
                },
                new[] { OrangeScrap }, new[] { "pg.face_question", "pg.print_boot" }),

            // Raised by Vale's or Nana's first line, or by the side gate. Not the front; the side. The scrap lies on the
            // front path, so it tempts this question too.
            new LanternQuestion(QuestionWay, LocalizationKeys.Lantern.QuestionWay, LocalizationKeys.Lantern.AnswerWay, LanternFact.SolvedWay,
                new[] { LanternFact.ValeSpoke, LanternFact.NanaSpoke, LanternFact.GateExamined },
                new[]
                {
                    new[] { ValeWatch, BenchView },
                    new[] { SideGate, SmallPrints },
                },
                new[] { OrangeScrap }, new[] { "pg.front_path", "pg.house_side" }),

            // The detective's extra, raised only once "who" is solved so its "she" gives nothing away.
            new LanternQuestion(QuestionWhy, LocalizationKeys.Lantern.QuestionWhy, LocalizationKeys.Lantern.AnswerWhy, LanternFact.SolvedWhy,
                new[] { LanternFact.SolvedWho },
                new[]
                {
                    new[] { DarkPorch },
                    new[] { WindowView },
                },
                null, new[] { "pg.dark_porch", "pg.round_window" }),
        };

        public static LanternQuestion Question(string id)
        {
            foreach (var question in Questions)
            {
                if (question.Id == id)
                {
                    return question;
                }
            }

            return null;
        }

        public static LanternSticker Sticker(string id)
        {
            foreach (var sticker in Stickers)
            {
                if (sticker.Id == id)
                {
                    return sticker;
                }
            }

            return null;
        }

        /// <summary>The sticker a fact earns, or null.</summary>
        public static LanternSticker StickerFor(LanternFact fact)
        {
            foreach (var sticker in Stickers)
            {
                if (sticker.Fact == fact)
                {
                    return sticker;
                }
            }

            return null;
        }

        public static bool IsKnownEntry(string id) => Sticker(id) != null || Question(id) != null;

        public static IReadOnlyList<LanternQuestion> Raised(LanternState state)
        {
            var list = new List<LanternQuestion>(Questions.Count);
            foreach (var question in Questions)
            {
                if (question.IsRaised(state))
                {
                    list.Add(question);
                }
            }

            return list;
        }

        /// <summary>Found stickers in the order the child found them.</summary>
        public static IReadOnlyList<LanternSticker> Found(LanternState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var found = new List<LanternSticker>();
            foreach (var fact in state.Facts)
            {
                var sticker = StickerFor(fact);
                if (sticker != null)
                {
                    found.Add(sticker);
                }
            }

            return found;
        }

        public static HashSet<string> FoundIds(LanternState state)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var sticker in Found(state))
            {
                ids.Add(sticker.Id);
            }

            return ids;
        }

        public static IReadOnlyList<LanternSticker> Outstanding(LanternState state)
        {
            var list = new List<LanternSticker>();
            foreach (var sticker in Stickers)
            {
                if (sticker.Outstanding(state))
                {
                    list.Add(sticker);
                }
            }

            return list;
        }

        /// <summary>Entry IDs the facts have written (the save's notebook field): found stickers, then solved questions.</summary>
        public static IReadOnlyList<string> DiscoveredEntryIds(LanternState state)
        {
            var ids = new List<string>();
            foreach (var sticker in Found(state))
            {
                ids.Add(sticker.Id);
            }

            foreach (var question in Questions)
            {
                if (question.IsSolved(state))
                {
                    ids.Add(question.Id);
                }
            }

            return ids;
        }

        public static LanternNotebookPage Build(LanternState state, LanternAnswers answers = null)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var questions = new List<LanternNotebookQuestion>(Questions.Count);
            foreach (var question in Raised(state))
            {
                bool solved = question.IsSolved(state);
                IReadOnlyList<string> answer = null;
                if (solved)
                {
                    var saved = answers?.Get(question.Id);
                    answer = saved != null && CaseDeduction.IsCorrect(question, saved)
                        ? CaseDeduction.Comic(question, saved)
                        : CanonicalAnswer(question, state);
                }

                questions.Add(new LanternNotebookQuestion(question, solved, answer));
            }

            return new LanternNotebookPage(questions, Found(state), Outstanding(state).Count, state.Stamped);
        }

        /// <summary>The first raised, unsolved question that the stamp needs (Kit's question, the Continue detail), or null.</summary>
        public static LanternQuestion FirstOpen(LanternState state)
        {
            foreach (var question in Raised(state))
            {
                if (!question.IsSolved(state) && !question.IsExtra)
                {
                    return question;
                }
            }

            return null;
        }

        /// <summary>
        /// A right set for a solved question when the child's own set is unknown (a damaged answers field): found stickers
        /// first, then each idea's first sticker.
        /// </summary>
        public static IReadOnlyList<string> CanonicalAnswer(LanternQuestion question, LanternState state)
        {
            var pool = new List<string>();
            foreach (var sticker in Found(state ?? LanternState.Empty))
            {
                if (question.Fits(sticker.Id))
                {
                    pool.Add(sticker.Id);
                }
            }

            foreach (var idea in question.Ideas)
            {
                foreach (string id in idea)
                {
                    if (!pool.Contains(id))
                    {
                        pool.Add(id);
                    }
                }
            }

            var ideaOf = CaseDeduction.Match(question, pool);
            var panels = new string[question.SlotCount];
            for (int i = 0; i < pool.Count; i++)
            {
                if (ideaOf[i] >= 0)
                {
                    panels[ideaOf[i]] = pool[i];
                }
            }

            return panels;
        }

        /// <summary>
        /// Pip's musing when stuck on <paramref name="question"/> (§7, radio inside the notebook): the question's two
        /// pictures and, when a needed clue is still out in the world, that clue's PLACE (never which stickers go
        /// together). Leaving the notebook then starts that area's tier 1.
        /// </summary>
        public static DeductionMusing Musing(LanternQuestion question, LanternState state)
        {
            if (question == null)
            {
                throw new ArgumentNullException(nameof(question));
            }

            state = state ?? LanternState.Empty;
            var found = new List<string>(FoundIds(state));
            int covered = CaseDeduction.Covered(question, found);
            LanternSticker missing = null;
            if (covered < question.SlotCount)
            {
                foreach (var idea in question.Ideas)
                {
                    foreach (string id in idea)
                    {
                        var sticker = Sticker(id);
                        if (sticker == null || !sticker.Outstanding(state))
                        {
                            continue;
                        }

                        var with = new List<string>(found) { id };
                        if (CaseDeduction.Covered(question, with) > covered)
                        {
                            missing = sticker;
                            break;
                        }
                    }

                    if (missing != null)
                    {
                        break;
                    }
                }
            }

            return new DeductionMusing(question.MusingParts, missing?.Id, missing?.PlaceAnchor);
        }
    }

    /// <summary>
    /// The child's own right sets per solved question of the lantern case (the comics are drawn from them), saved as
    /// "questionId=sticker+sticker". Display text never enters it. Immutable.
    /// </summary>
    public sealed class LanternAnswers
    {
        public static readonly LanternAnswers Empty = new LanternAnswers(new Dictionary<string, string[]>(StringComparer.Ordinal));

        private const char Equal = '=';
        private const char Plus = '+';
        private readonly Dictionary<string, string[]> _sets;

        private LanternAnswers(Dictionary<string, string[]> sets)
        {
            _sets = sets;
        }

        public int Count => _sets.Count;

        public IReadOnlyList<string> Get(string questionId) =>
            questionId != null && _sets.TryGetValue(questionId, out var set) ? set : null;

        public LanternAnswers With(string questionId, IReadOnlyList<string> stickers)
        {
            var copy = new Dictionary<string, string[]>(_sets, StringComparer.Ordinal);
            var set = new string[stickers.Count];
            for (int i = 0; i < set.Length; i++)
            {
                set[i] = stickers[i];
            }

            copy[questionId] = set;
            return new LanternAnswers(copy);
        }

        public IReadOnlyList<string> ToSaveStrings()
        {
            var list = new List<string>(_sets.Count);
            foreach (var question in LanternNotebook.Questions)
            {
                if (_sets.TryGetValue(question.Id, out var set))
                {
                    list.Add(question.Id + Equal + string.Join(Plus.ToString(), set));
                }
            }

            return list;
        }

        /// <summary>
        /// Keeps only right sets for questions the state has solved; a solved question without a valid set gets a
        /// canonical one. <paramref name="issues"/> collects what was repaired.
        /// </summary>
        public static LanternAnswers FromSaveStrings(IEnumerable<string> raw, LanternState state, ICollection<string> issues)
        {
            var sets = new Dictionary<string, string[]>(StringComparer.Ordinal);
            if (raw != null)
            {
                foreach (string entry in raw)
                {
                    int eq = entry?.IndexOf(Equal) ?? -1;
                    var question = eq > 0 ? LanternNotebook.Question(entry.Substring(0, eq)) : null;
                    var set = eq > 0 ? entry.Substring(eq + 1).Split(Plus) : null;
                    if (question == null || !question.IsSolved(state) || !CaseDeduction.IsCorrect(question, set) ||
                        sets.ContainsKey(question.Id))
                    {
                        issues?.Add("dropped answer " + entry);
                        continue;
                    }

                    sets.Add(question.Id, set);
                }
            }

            foreach (var question in LanternNotebook.Questions)
            {
                if (question.IsSolved(state) && !sets.ContainsKey(question.Id))
                {
                    var canonical = LanternNotebook.CanonicalAnswer(question, state);
                    var set = new string[canonical.Count];
                    for (int i = 0; i < set.Length; i++)
                    {
                        set[i] = canonical[i];
                    }

                    sets.Add(question.Id, set);
                    issues?.Add("answer derived for " + question.Id);
                }
            }

            return new LanternAnswers(sets);
        }
    }
}
