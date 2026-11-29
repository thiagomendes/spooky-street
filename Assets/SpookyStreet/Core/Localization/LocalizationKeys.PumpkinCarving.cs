namespace SpookyStreet.Core.Localization
{
    public static partial class LocalizationKeys
    {
        /// <summary>
        /// Nana Pearl's pumpkin carving table (docs/living-street.md §4.5): the face picker, Nana's and Pip's lines while
        /// they carve. Greetings and craft talk only: nobody talks about the case (§3.4 rule 1), nothing is counted.
        /// </summary>
        public static class PumpkinCarving
        {
            public const string VerbCarve = "ui.verb.carve";

            public const string FaceHappy = "ui.pumpkin.face.happy";
            public const string FaceSurprised = "ui.pumpkin.face.surprised";
            public const string FaceSleepy = "ui.pumpkin.face.sleepy";
            public const string FaceCheeky = "ui.pumpkin.face.cheeky";
            public const string Carve = "ui.pumpkin.carve";
            public const string Close = "ui.pumpkin.close";

            /// <summary>Nana comes out to her table: Pip's first pumpkin, and a later one.</summary>
            public const string PearlPick = "line.pearl.pumpkin_pick";
            public const string PearlAgain = "line.pearl.pumpkin_again";

            /// <summary>The carving: the lid, Pip scooping, Pip drawing, the lit face, Pip happy.</summary>
            public const string PearlLid = "line.pearl.pumpkin_lid";
            public const string PipSquishy = "line.pip.pumpkin_squishy";
            public const string PipDraw = "line.pip.pumpkin_draw";
            public const string PearlDone = "line.pearl.pumpkin_done";
            public const string PipSteps = "line.pip.pumpkin_steps";

            /// <summary>Pip closes the picker without carving: no pressure, Nana goes back in.</summary>
            public const string PearlBye = "line.pearl.pumpkin_bye";

            public static readonly string[] All =
            {
                VerbCarve, FaceHappy, FaceSurprised, FaceSleepy, FaceCheeky, Carve, Close, PearlPick, PearlAgain, PearlLid,
                PipSquishy, PipDraw, PearlDone, PipSteps, PearlBye,
            };
        }
    }
}
