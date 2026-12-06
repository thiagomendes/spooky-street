namespace SpookyStreet.Core.Localization
{
    public static partial class LocalizationKeys
    {
        /// <summary>
        /// Case 01 "The Lantern on Pip's Porch" (docs/case01-lantern.md, build plan WP3). The names of the case logic's
        /// <c>LanternKeys</c> (questions, answers, sticker notes and tags, examine lines, testimonies, hints, badge, the
        /// Continue card), plus the musing captions, the in-play captions and the cutscene captions the world and the
        /// cutscene packages wire. Saves never store these keys (they store fact, sticker and question IDs).
        /// </summary>
        public static class Lantern
        {
            // §4 questions and their answers (shown only once the child solved them).
            public const string QuestionWho = "c01.notebook.q_who";
            public const string QuestionWay = "c01.notebook.q_way";
            public const string QuestionWhy = "c01.notebook.q_why";
            public const string AnswerWho = "c01.notebook.a_who";
            public const string AnswerWay = "c01.notebook.a_way";
            public const string AnswerWhy = "c01.notebook.a_why";

            // §5 sticker perception notes and short tags.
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
            public const string ExamineSmallPrintsBoot = "c01.examine.small_prints_boot";
            public const string ExamineStarScraps = "c01.examine.star_scraps";
            public const string ExamineWindowView = "c01.examine.window_view";

            // §5 testimonies and the friends' lines. vale.repeat keeps the knocks case's key with the lantern case's text;
            // kit.ask keeps its key and its text ("what happened here?" fits whichever question is open).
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

            // §7 hints: tier 1 (a sensory line about the area) and tier 2 (the trail to it).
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
            public const string HintNotebookObserve = "c01.hint.notebook.observe";
            public const string HintNotebookLocate = "c01.hint.notebook.locate";

            // §7 musing captions, one per picture ID of LanternNotebook (pg.face_question … pg.round_window).
            public const string MusingFaceQuestion = "c01.notebook.musing_face_question";
            public const string MusingPrintBoot = "c01.notebook.musing_print_boot";
            public const string MusingFrontPath = "c01.notebook.musing_front_path";
            public const string MusingHouseSide = "c01.notebook.musing_house_side";
            public const string MusingDarkPorch = "c01.notebook.musing_dark_porch";
            public const string MusingRoundWindow = "c01.notebook.musing_round_window";

            // In-play captions for the sound attractions (sound off).
            public const string CaptionGateCreak = "c01.caption.gate_creak";
            public const string CaptionDoorbell = "c01.caption.doorbell";

            // §9 cutscene captions. The opening's beats 1, 2, 4 and 5 keep Cutscenes.OpeningTown/Boxes/Window/Wave, and
            // the street-remembers scene keeps Cutscenes.StreetLane and StreetHour.
            public const string OpeningWalkPast = "c01.cutscene.opening.walk_past";
            public const string OpeningCarryIn = "c01.cutscene.opening.carry_in";
            public const string OpeningLantern = "c01.cutscene.opening.lantern";
            public const string RevealTable = "c01.cutscene.reveal.table";
            public const string RevealGardenGate = "c01.cutscene.reveal.garden_gate";
            public const string RevealStones = "c01.cutscene.reveal.stones";
            public const string RevealHook = "c01.cutscene.reveal.hook";
            public const string EndingFold = "c01.cutscene.ending.fold";
            public const string EndingWindow = "c01.cutscene.ending.window";
            public const string EndingBooth = "c01.cutscene.ending.booth";
            public const string EndingBadge = "c01.cutscene.ending.badge";
            public const string EndingString = "c01.cutscene.ending.string";
            public const string EndingDrawing = "c01.cutscene.ending.drawing";
            public const string WatchEnding = "ui.cutscene.watch_ending";
            public const string StreetBell = "c01.cutscene.street.bell";
            public const string StreetJuneWindow = "c01.cutscene.street.june_window";
            public const string StreetBeaLantern = "c01.cutscene.street.bea_lantern";

            // §10 the badge's titles, §11 the Continue card for a retired save, and the case's name.
            public const string BadgeNewKid = "ui.badge.new_kid";
            public const string BadgeJuniorDetective = "ui.badge.junior_detective";
            public const string ContinueNewMystery = "ui.title.new_mystery";
            public const string CaseName = "ui.title.case_name_lantern";

            /// <summary>Perception-only keys (notes, tags, looks, hints, musings, captions): they never state a conclusion.</summary>
            public static readonly string[] Perception =
            {
                NoteStarLantern, NoteWindowGirl, NoteValeWatch, NoteBenchView, NoteSideGate, NoteSmallPrints, NoteNanaHat,
                NoteStarScraps, NoteDarkPorch, NoteWindowView, NoteOrangeScrap,
                TagStarLantern, TagWindowGirl, TagValeWatch, TagBenchView, TagSideGate, TagSmallPrints, TagNanaHat,
                TagStarScraps, TagDarkPorch, TagWindowView, TagOrangeScrap,
                ExamineStarLantern, ExamineWindowGirl, ExamineOrangeScrap, ExamineBenchView, ExamineSideGate,
                ExamineSmallPrints, ExamineSmallPrintsBoot, ExamineStarScraps, ExamineWindowView,
                HintPorchObserve, HintPorchLocate, HintPorchRailObserve, HintPorchRailLocate, HintGreenObserve,
                HintGreenLocate, HintNanaPorchObserve, HintNanaPorchLocate, HintBenchObserve, HintBenchLocate,
                HintSidePassageObserve, HintSidePassageLocate, HintTreehouseObserve, HintTreehouseLocate,
                HintNotebookObserve, HintNotebookLocate,
                MusingFaceQuestion, MusingPrintBoot, MusingFrontPath, MusingHouseSide, MusingDarkPorch, MusingRoundWindow,
                CaptionGateCreak, CaptionDoorbell,
                OpeningWalkPast, OpeningCarryIn, OpeningLantern,
            };

            /// <summary>Testimonies and the friends' lines (spoken, shown in a speech bubble).</summary>
            public static readonly string[] Spoken =
            {
                ValeWatch, ValeRepeat, ValeAfter, NanaHat, NanaRepeat, BeaDarkPorch, BeaLantern,
                JuneShy, JuneDark, JuneWelcome, JuneThanks, JuneSeed, KitBadge, KitAsk,
            };

            /// <summary>Captions of the scenes that play only after the child's deductions (reveal, ending, street).</summary>
            public static readonly string[] AfterSolving =
            {
                RevealTable, RevealGardenGate, RevealStones, RevealHook,
                EndingFold, EndingWindow, EndingBooth, EndingBadge, EndingString, EndingDrawing,
                StreetBell, StreetJuneWindow, StreetBeaLantern,
            };

            public static readonly string[] All = Concat(
                new[]
                {
                    QuestionWho, QuestionWay, QuestionWhy, AnswerWho, AnswerWay, AnswerWhy,
                    WatchEnding, BadgeNewKid, BadgeJuniorDetective, ContinueNewMystery, CaseName,
                },
                Perception, Spoken, AfterSolving);
        }
    }
}
