namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// Localization keys of case 01 "The Lantern on Pip's Porch" (docs/case01-lantern.md), referenced by name only: the
    /// strings package (build plan WP3) adds each key to <c>en.json</c> and <c>pt-BR.json</c> with translator context and
    /// moves these constants into <c>LocalizationKeys</c>. Keys follow the design's names (§4, §5, §7, §10, §11). Saves
    /// never store any of them (they store fact, sticker and question IDs).
    /// </summary>
    public static class LanternKeys
    {
        // §4 questions and their answer words (shown only once the child solved them).
        public const string QuestionWho = "c01.notebook.q_who";
        public const string QuestionWay = "c01.notebook.q_way";
        public const string QuestionWhy = "c01.notebook.q_why";
        public const string AnswerWho = "c01.notebook.a_who";
        public const string AnswerWay = "c01.notebook.a_way";
        public const string AnswerWhy = "c01.notebook.a_why";

        // §5 sticker perception notes (shown on tap) and short tags (final card, screen readers).
        public const string NoteStarLantern = "c01.notebook.note_star_lantern";
        public const string NoteWindowGirl = "c01.notebook.note_window_girl";
        public const string NoteValeWatch = "c01.notebook.note_vale_watch";
        public const string NoteBenchView = "c01.notebook.note_bench_view";
        public const string NoteSideGate = "c01.notebook.note_side_gate";
        public const string NoteSmallPrints = "c01.notebook.note_small_prints";
        public const string NoteNanaHat = "c01.notebook.note_nana_hat";
        public const string NoteStarScraps = "c01.notebook.note_star_scraps";
        public const string NoteDarkPorch = "c01.notebook.note_dark_porch";
        public const string NoteWindowView = "c01.notebook.note_window_view";
        public const string NoteOrangeScrap = "c01.notebook.note_orange_scrap";

        public const string TagStarLantern = "c01.notebook.tag_star_lantern";
        public const string TagWindowGirl = "c01.notebook.tag_window_girl";
        public const string TagValeWatch = "c01.notebook.tag_vale_watch";
        public const string TagBenchView = "c01.notebook.tag_bench_view";
        public const string TagSideGate = "c01.notebook.tag_side_gate";
        public const string TagSmallPrints = "c01.notebook.tag_small_prints";
        public const string TagNanaHat = "c01.notebook.tag_nana_hat";
        public const string TagStarScraps = "c01.notebook.tag_star_scraps";
        public const string TagDarkPorch = "c01.notebook.tag_dark_porch";
        public const string TagWindowView = "c01.notebook.tag_window_view";
        public const string TagOrangeScrap = "c01.notebook.tag_orange_scrap";

        // §5 examine lines (Pip's perception when she looks).
        public const string ExamineStarLantern = "c01.examine.star_lantern";
        public const string ExamineWindowGirl = "c01.examine.window_girl";
        public const string ExamineOrangeScrap = "c01.examine.orange_scrap";
        public const string ExamineBenchView = "c01.examine.bench_view";
        public const string ExamineSideGate = "c01.examine.side_gate";
        public const string ExamineSmallPrints = "c01.examine.small_prints";

        /// <summary>Measure: Pip sets her boot beside a print ("Smaller than my boot. Pointy!").</summary>
        public const string ExamineSmallPrintsBoot = "c01.examine.small_prints_boot";

        public const string ExamineStarScraps = "c01.examine.star_scraps";
        public const string ExamineWindowView = "c01.examine.window_view";

        // §5 testimonies (c01.line.*). vale.repeat and kit.ask already exist with the knocks case's text: WP3 rewrites them.
        public const string ValeWatch = "c01.line.vale.watch";
        public const string ValeRepeat = "c01.line.vale.repeat";
        public const string ValeAfter = "c01.line.vale.after";
        public const string NanaHat = "c01.line.nana.hat";
        public const string NanaRepeat = "c01.line.nana.repeat";
        public const string BeaDarkPorch = "c01.line.bea.dark_porch";
        public const string BeaLantern = "c01.line.bea.lantern";
        public const string JuneShy = "c01.line.june.shy";
        public const string JuneDark = "c01.line.june.dark";
        public const string JuneWelcome = "c01.line.june.welcome";
        public const string JuneThanks = "c01.line.june.thanks";
        public const string JuneSeed = "c01.line.june.seed";
        public const string KitBadge = "c01.line.kit.badge";
        public const string KitAsk = "c01.line.kit.ask";

        // §7 hint lines: tier 1 (a sensory line about the area) and tier 2 (the area trail line).
        public const string HintPorchObserve = "c01.hint.porch.observe";
        public const string HintPorchLocate = "c01.hint.porch.locate";
        public const string HintPorchRailObserve = "c01.hint.porch_rail.observe";
        public const string HintPorchRailLocate = "c01.hint.porch_rail.locate";
        public const string HintGreenObserve = "c01.hint.green.observe";
        public const string HintGreenLocate = "c01.hint.green.locate";
        public const string HintNanaPorchObserve = "c01.hint.nana_porch.observe";
        public const string HintNanaPorchLocate = "c01.hint.nana_porch.locate";
        public const string HintBenchObserve = "c01.hint.bench.observe";
        public const string HintBenchLocate = "c01.hint.bench.locate";
        public const string HintSidePassageObserve = "c01.hint.side_passage.observe";
        public const string HintSidePassageLocate = "c01.hint.side_passage.locate";
        public const string HintTreehouseObserve = "c01.hint.treehouse.observe";
        public const string HintTreehouseLocate = "c01.hint.treehouse.locate";

        /// <summary>Every clue is found and June met, a question still open: the radio points to the notebook, not a pairing.</summary>
        public const string HintNotebookObserve = "c01.hint.notebook.observe";
        public const string HintNotebookLocate = "c01.hint.notebook.locate";

        // §10 the badge's title (notebook cover, greetings after the stamp) and §11 the Continue card for a retired save.
        public const string BadgeNewKid = "ui.badge.new_kid";
        public const string BadgeJuniorDetective = "ui.badge.junior_detective";
        public const string ContinueNewMystery = "ui.title.new_mystery";
    }
}
