namespace SpookyStreet.Core.Localization
{
    public static partial class LocalizationKeys
    {
        /// <summary>
        /// The Lantern Walk (docs/living-street.md §4.3, docs/living-street-lantern-walk.md): Coach Amara's short, cheerful
        /// commands and the two prompts. She never mentions kites, the park's wind or the case (§3.2, §3.4 rule 1), and
        /// nothing counts laps or lanterns in front of the child (engagement §2).
        /// </summary>
        public static class LanternWalk
        {
            public const string SpeakerAmara = "ui.speaker.amara";

            /// <summary>A lap starts at the Green.</summary>
            public const string LanternsUp = "line.amara.lanterns_up";

            /// <summary>The line stops at the heart's edge and raises its lanterns.</summary>
            public const string LanternsHigh = "line.amara.lanterns_high";

            /// <summary>Back at the Green: the end cheer.</summary>
            public const string Cheer = "line.amara.cheer";

            /// <summary>Pip comes near the gathered line before her first walk.</summary>
            public const string Invite = "line.amara.invite";

            /// <summary>Pip finished her first walk: the spot behind Amara is hers from now on.</summary>
            public const string YourSpot = "line.amara.your_spot";

            /// <summary>Pip comes near the gathered line after her first walk.</summary>
            public const string SavedSpot = "line.amara.saved_spot";

            public const string VerbJoin = "ui.verb.join";
            public const string VerbStepOut = "ui.verb.step_out";

            public static readonly string[] All =
            {
                SpeakerAmara, LanternsUp, LanternsHigh, Cheer, Invite, YourSpot, SavedSpot, VerbJoin, VerbStepOut,
            };
        }
    }
}
