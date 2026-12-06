using System;
using System.Collections.Generic;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using LanternKeys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;
using VerbKeys = SpookyStreet.Core.Localization.LocalizationKeys.Verbs;

namespace SpookyStreet.Core.Case
{
    /// <summary>One Use target of the lantern case as the world offers it: where, how close, which verb and action now.</summary>
    public sealed class LanternPoint
    {
        internal LanternPoint(string id, StagePoint position, float reach, float markerHeight)
        {
            Id = id;
            Position = position;
            Reach = reach;
            MarkerHeight = markerHeight;
        }

        /// <summary>A <see cref="LanternStage"/> target ID, or <see cref="LanternWorld.JunePorch"/>.</summary>
        public string Id { get; }

        public StagePoint Position { get; }

        /// <summary>Horizontal distance (m) from Pip's centre within which the target is offered.</summary>
        public float Reach { get; }

        /// <summary>Height above <see cref="Position"/> of the floating interaction marker.</summary>
        public float MarkerHeight { get; }

        /// <summary>In the owl house interior (the loft): offered only with Pip inside, and the other way round.</summary>
        public bool Inside => CaseRouteLayout.Inside(Position.X, Position.Z);

        /// <summary>A conversation (the Talk glyph) rather than something to look at.</summary>
        public bool IsTalk => LanternWorld.ActionFor(Id, LanternState.Empty).Kind == LanternActionKind.Talk;

        public override string ToString() => Id + " " + Position;
    }

    /// <summary>
    /// The lantern case in the world (docs/case01-lantern.md §3, §5, §8; build plan WP4), pure: where each Use target
    /// stands and when it is offered, the verb and action it gives for the facts so far, the safe anchors Pip is saved
    /// at and restored to, who speaks each voice, the musing pictures' captions and the clearances the living street
    /// keeps from the clues. The world never sets facts: a target only names the action the reducer then judges.
    /// </summary>
    public static class LanternWorld
    {
        /// <summary>June waiting by Pip's porch after a first meeting with a question still open (§8).</summary>
        public const string JunePorch = "lantern.june_porch";

        /// <summary>Spec §5: a Use target within about 1.6 m.</summary>
        public const float DefaultReach = 1.6f;

        /// <summary>
        /// June's mark by Pip's porch: on the lawn east of the path, clear of the groups at the steps, of every porch clue,
        /// of the porch hint areas and of the paper bats (tested).
        /// </summary>
        public static readonly CastSpot JunePorchSpot = new CastSpot(2.9f, 0.05f, -11.6f, -120f);

        /// <summary>June at her lookout, turned toward the round window (the loft's front gable, -Z).</summary>
        public static readonly CastSpot JuneLookout =
            new CastSpot(LanternStage.JuneLookoutSpot.X, LanternStage.JuneLookoutSpot.Y, LanternStage.JuneLookoutSpot.Z, 200f);

        /// <summary>Every target the world can offer: the case's targets, then June's porch mark.</summary>
        public static readonly IReadOnlyList<LanternPoint> Points = BuildPoints();

        public static LanternPoint Find(string id)
        {
            foreach (var point in Points)
            {
                if (point.Id == id)
                {
                    return point;
                }
            }

            return null;
        }

        /// <summary>
        /// Whether <paramref name="pointId"/> exists in the world now. Every clue stays findable before and after the stamp
        /// (§8); June stands either at her lookout or, after a first meeting with a question open, by Pip's porch; the
        /// lantern table stops being a clue at the stamp once its scraps were found (then it folds lanterns again).
        /// </summary>
        public static bool IsOffered(string pointId, LanternState state, bool pipInside)
        {
            var point = Find(pointId);
            if (point == null || point.Inside != pipInside)
            {
                return false;
            }

            state = state ?? LanternState.Empty;
            switch (pointId)
            {
                case LanternStage.JuneLookout:
                    return !LanternProgress.JuneWaitsAtPorch(state);
                case JunePorch:
                    return LanternProgress.JuneWaitsAtPorch(state);
                case LanternStage.LanternTable:
                    return !LanternProgress.TableFolds(state) || !state.Has(LanternFact.ScrapsExamined);
                case LanternStage.NanaDoor:
                    // Her bell is the street's own (the living street's Ring at her steps); the case answers through it
                    // (Nana Pearl's testimony when her door opens for Pip), so it is never a second target on her steps.
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>
        /// The action a target sends now. The prints are looked at first, then "Measure" sets Pip's boot beside one (once;
        /// then looking again); every other target always sends its own action.
        /// </summary>
        public static LanternAction ActionFor(string pointId, LanternState state)
        {
            state = state ?? LanternState.Empty;
            if (pointId == JunePorch)
            {
                return LanternAction.Talk(LanternWitness.June);
            }

            if (pointId == LanternStage.SmallPrints && state.Has(LanternFact.PrintsMeasured) && !state.Has(LanternFact.BootCompared))
            {
                return LanternAction.Of(LanternActionKind.MeasurePrints);
            }

            var target = LanternStage.Find(pointId);
            if (target == null)
            {
                throw new ArgumentException("not a lantern case target: " + pointId, nameof(pointId));
            }

            return target.Action;
        }

        /// <summary>The verb on the Use disc for a target now (Look, Look up, Measure, Sit, Talk, Ring).</summary>
        public static string VerbKey(string pointId, LanternState state)
        {
            var action = ActionFor(pointId, state);
            switch (action.Kind)
            {
                case LanternActionKind.LookUp:
                    return VerbKeys.LookUp;
                case LanternActionKind.MeasurePrints:
                    return VerbKeys.Measure;
                case LanternActionKind.SitOnBench:
                    return VerbKeys.Sit;
                case LanternActionKind.Talk:
                    // Nana Pearl answers her bell: Pip rings it, as at every door on the street (never a knock).
                    return action.Witness == LanternWitness.Nana ? VerbKeys.Ring : VerbKeys.Talk;
                default:
                    return VerbKeys.Look;
            }
        }

        // ------------------------------------------------------------------------------------------------ anchors

        private static readonly Dictionary<string, StagePoint> Anchors = new Dictionary<string, StagePoint>(StringComparer.Ordinal)
        {
            { LanternAnchors.Porch, new StagePoint(0f, 0.62f, -13.4f) },
            { LanternAnchors.Plaza, new StagePoint(0f, 0.1f, -0.5f) },
            { LanternAnchors.BeaCorner, new StagePoint(-5.6f, 0.1f, -0.4f) },
            { LanternAnchors.Bench, new StagePoint(6.4f, 0.1f, 1.4f) },
            // On the street side of the gate (a save in the passage restores here, never in the hedge).
            { LanternAnchors.SideGate, new StagePoint(EnvironmentLayout.SideGateX, 0.1f, -15.9f) },
            // The sidewalk in front of Nana Pearl's path.
            { LanternAnchors.NanaPorch, new StagePoint(39.2f, 0.1f, 6.2f) },
            // The lane side of the lantern table, where its Use is.
            { LanternAnchors.Green, new StagePoint(LivingStreetLayout.TableUseX, 0.1f, LivingStreetLayout.TableUseZ + 1.2f) },
            { LanternAnchors.SideYard, new StagePoint(-11.2f, 0.1f, 5.6f) },
            { LanternAnchors.Treehouse, new StagePoint(-6.6f, 2.45f, 13.4f) },
            // The loft: the attic floor beside the dormer's arrival (the separate interior, D24.1).
            { LanternAnchors.Loft, new StagePoint(-1.6f, CaseRouteLayout.LoftY + 0.05f, CaseRouteLayout.InteriorFrontZ + 1.5f) },
        };

        public static IEnumerable<string> StagedAnchors => Anchors.Keys;

        public static bool TryGetAnchor(string anchorId, out StagePoint point)
        {
            if (anchorId != null && Anchors.TryGetValue(anchorId, out point))
            {
                return true;
            }

            point = default;
            return false;
        }

        /// <summary>The anchor stands in the owl house interior (the loft).</summary>
        public static bool IsInside(string anchorId) =>
            TryGetAnchor(anchorId, out var point) && CaseRouteLayout.Inside(point.X, point.Z);

        /// <summary>Where Continue places Pip for a saved anchor (an unknown one restores on the plaza).</summary>
        public static StagePoint RestorePoint(string anchorId, out string resolvedId)
        {
            resolvedId = LanternAnchors.Resolve(anchorId);
            if (TryGetAnchor(resolvedId, out var point))
            {
                return point;
            }

            resolvedId = LanternAnchors.Fallback;
            return Anchors[LanternAnchors.Fallback];
        }

        /// <summary>
        /// The anchor an autosave records for a safe point: the nearest on the same side of the owl house shell (inside
        /// only for the loft), height counting three times as much as plan distance.
        /// </summary>
        public static string NearestAnchor(float x, float y, float z)
        {
            string best = LanternAnchors.Fallback;
            float bestDistance = float.MaxValue;
            bool inside = CaseRouteLayout.Inside(x, z);
            foreach (var pair in Anchors)
            {
                if (CaseRouteLayout.Inside(pair.Value.X, pair.Value.Z) != inside)
                {
                    continue;
                }

                float dx = pair.Value.X - x;
                float dy = (pair.Value.Y - y) * 3f;
                float dz = pair.Value.Z - z;
                float d = dx * dx + dy * dy + dz * dz;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = pair.Key;
                }
            }

            return best;
        }

        // ------------------------------------------------------------------------------------------------ voices

        /// <summary>Who speaks a lantern line in the dialogue (the street's existing speakers; Nana Pearl is new).</summary>
        public static Speaker SpeakerOf(LanternVoice voice)
        {
            switch (voice)
            {
                case LanternVoice.Caption:
                    return Speaker.Caption;
                case LanternVoice.Pip:
                    return Speaker.Pip;
                case LanternVoice.Vale:
                    return Speaker.Vale;
                case LanternVoice.Bea:
                    return Speaker.Bea;
                case LanternVoice.Nana:
                    // No Nana in the speaker set or the portrait atlas yet: her card names her through NameKeyOverride.
                    return Speaker.Caption;
                case LanternVoice.June:
                    return Speaker.June;
                case LanternVoice.Kit:
                    return Speaker.Kit;
                default:
                    throw new ArgumentOutOfRangeException(nameof(voice), voice, "unknown voice");
            }
        }

        /// <summary>The voice a witness speaks with.</summary>
        public static Speaker SpeakerOf(LanternWitness witness) =>
            witness == LanternWitness.Vale ? Speaker.Vale
            : witness == LanternWitness.Bea ? Speaker.Bea
            : witness == LanternWitness.Nana ? Speaker.Caption
            : witness == LanternWitness.June ? Speaker.June
            : Speaker.Kit;

        /// <summary>
        /// Whether a line names June before the child has met her as herself: her "Oh! Hello…" before the reveal shows no
        /// name tab (WP3: the tab would name her early). After the reveal her name is known.
        /// </summary>
        public static bool HidesName(LanternLine line) => line.Voice == LanternVoice.June && line.Key == LanternKeys.JuneShy;

        /// <summary>Whether a line goes to the caption strip (Pip's perceptions, sounds) rather than the speech card.</summary>
        public static bool IsCaption(LanternLine line) => line.Voice == LanternVoice.Caption;

        /// <summary>
        /// The speech card's name tab for a line when it differs from its speaker's own: "" hides the tab (June before
        /// she is met), Nana Pearl's lines carry her street name; null keeps the speaker's tab.
        /// </summary>
        public static string NameKeyOverride(LanternLine line) =>
            HidesName(line) ? string.Empty
            : line.Voice == LanternVoice.Nana ? SpookyStreet.Core.Localization.LocalizationKeys.LivingStreet.SpeakerPearl
            : null;

        // ------------------------------------------------------------------------------------------ attractions

        /// <summary>The side gate's breeze and creak start this close to the gate (plan distance, m).</summary>
        public const float GateAttractionRadius = 7f;

        /// <summary>
        /// The side gate creaks and swings in the breeze (§7, its diegetic attraction) while Pip is near it on the street
        /// and has not looked at it yet. It draws the eye to the gate, never to what it means.
        /// </summary>
        public static bool GateCreaks(LanternState state, float x, float z)
        {
            if (state == null || state.Has(LanternFact.GateExamined) || state.Stamped || CaseRouteLayout.Inside(x, z))
            {
                return false;
            }

            var gate = LanternStage.SideGateSpot;
            float dx = gate.X - x, dz = gate.Z - z;
            return dx * dx + dz * dz <= GateAttractionRadius * GateAttractionRadius;
        }

        // ------------------------------------------------------------------------------------------- notebook art

        /// <summary>
        /// The puppet-atlas pictures on a lantern sticker: what was seen or who said it, never what it means (the
        /// window sticker is a window and an eye, not June). Unknown stickers draw a "?".
        /// </summary>
        public static string[] StickerArt(string stickerId)
        {
            switch (stickerId)
            {
                case LanternNotebook.StarLantern:
                    return new[] { "pg.star", "pg.porch" };
                case LanternNotebook.WindowGirl:
                    return new[] { "pg.window", "pg.eye" };
                case LanternNotebook.ValeWatch:
                    return new[] { "pg.vale", "pg.eye" };
                case LanternNotebook.BenchView:
                    return new[] { "pg.bench", "pg.eye" };
                case LanternNotebook.SideGate:
                    return new[] { "pg.hedge", "pg.latch" };
                case LanternNotebook.SmallPrints:
                    return new[] { "pg.feet" };
                case LanternNotebook.NanaHat:
                    return new[] { "pg.ear", "pg.hedge" };
                case LanternNotebook.StarScraps:
                    return new[] { "pg.star", "pg.sparkle" };
                case LanternNotebook.DarkPorch:
                    return new[] { "pg.bea", "pg.moon" };
                case LanternNotebook.WindowView:
                    return new[] { "pg.window", "pg.porch" };
                case LanternNotebook.OrangeScrap:
                    return new[] { "pg.cloth" };
                default:
                    return new[] { "pg.question" };
            }
        }

        /// <summary>The picture of a lantern anchor's place (the "?" outline's badge, the Continue recap).</summary>
        public static string PlacePart(string anchorId)
        {
            switch (anchorId)
            {
                case LanternAnchors.Plaza:
                case LanternAnchors.Bench:
                    return "pg.bench";
                case LanternAnchors.BeaCorner:
                    return "pg.bike";
                case LanternAnchors.Treehouse:
                case LanternAnchors.SideYard:
                    return "pg.treehouse";
                case LanternAnchors.Loft:
                    return "pg.window";
                case LanternAnchors.SideGate:
                    return "pg.hedge";
                case LanternAnchors.NanaPorch:
                    return "pg.house";
                case LanternAnchors.Green:
                    return "pg.star";
                default:
                    return "pg.porch";
            }
        }

        /// <summary>
        /// Continue's text line (D23.1): the first open question, the stamp once closed, or null before any question
        /// (the title then names the case).
        /// </summary>
        public static string ContinueLineKey(LanternState state)
        {
            if (state == null)
            {
                return null;
            }

            if (state.Stamped)
            {
                return Localization.LocalizationKeys.Notebook.CaseClosedStamp;
            }

            return LanternNotebook.FirstOpen(state)?.QuestionKey;
        }

        // ------------------------------------------------------------------------------------------------ musing

        /// <summary>
        /// The caption under a musing picture (§7): the questions' <c>pg.*</c> picture IDs mapped to the strings package's
        /// Musing keys. Null for an unknown picture.
        /// </summary>
        public static string MusingCaptionKey(string pictureId)
        {
            switch (pictureId)
            {
                case "pg.face_question":
                    return LanternKeys.MusingFaceQuestion;
                case "pg.print_boot":
                    return LanternKeys.MusingPrintBoot;
                case "pg.front_path":
                    return LanternKeys.MusingFrontPath;
                case "pg.house_side":
                    return LanternKeys.MusingHouseSide;
                case "pg.dark_porch":
                    return LanternKeys.MusingDarkPorch;
                case "pg.round_window":
                    return LanternKeys.MusingRoundWindow;
                default:
                    return null;
            }
        }

        // ---------------------------------------------------------------------------------------------- the street

        /// <summary>
        /// Plan distance from (x, z) to the nearest outdoor lantern target (examine targets and witnesses alike), and
        /// which: the living street keeps <see cref="LivingStreetRules.ClueClearance"/> from each (§3.4 rule 3).
        /// Nana Pearl's door counts too: the groups that ring her bell stand 4.6 m from it.
        /// </summary>
        public static float ClueDistance(float x, float z, out string nearest) => ClueDistance(x, z, out nearest, null);

        /// <summary>
        /// The case's two targets the living street hosts by design (docs/case01-lantern.md §3): the lantern table on the
        /// Green and Nana Pearl at her own door on the east lane. The street's pieces keep the crowd's 1.5 m from them;
        /// the "far from every clue" rules of the lanes ask about the others.
        /// </summary>
        public static readonly string[] OnTheLane = { LanternStage.LanternTable, LanternStage.NanaDoor };

        /// <summary>
        /// <see cref="ClueDistance(float, float, out string)"/> leaving out some targets (<see cref="OnTheLane"/>): the
        /// street's own pieces around them keep the crowd's 1.5 m, but the "far from every clue" checks of the Green and
        /// the east lane ask about the others.
        /// </summary>
        public static float ClueDistance(float x, float z, out string nearest, params string[] except)
        {
            float best = float.MaxValue;
            nearest = null;
            foreach (var point in Points)
            {
                if (point.Inside || (except != null && Array.IndexOf(except, point.Id) >= 0))
                {
                    continue;
                }

                float dx = point.Position.X - x;
                float dz = point.Position.Z - z;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d < best)
                {
                    best = d;
                    nearest = point.Id;
                }
            }

            return best;
        }

        /// <summary>The lantern hint area of the radio's current objective, or null (the notebook, free roam).</summary>
        public static string HintAreaFor(LanternState state) =>
            LanternHints.AreaFor(LanternHints.ObjectiveFor(state ?? LanternState.Empty))?.Id;

        /// <summary>
        /// Groups may turn in at Pip's porch once the star lantern glows on her hook (§9 beat 7), except while the radio
        /// points at her porch (a crowd at her steps would look like a pointer, §3.4 rule 2).
        /// </summary>
        public static bool PorchOpen(LanternState state)
        {
            string area = HintAreaFor(state);
            return LanternProgress.GroupsRingPip(state) &&
                   area != LanternHintAreas.Porch && area != LanternHintAreas.PorchRail;
        }

        /// <summary>A target is offered only within this height of Pip's feet (the loft over the hall, the porch over the path).</summary>
        public const float MaxHeightDifference = 1.6f;

        /// <summary>How much facing a target (camera forward) counts against distance when two are in reach.</summary>
        public const float CameraWeight = 0.35f;

        /// <summary>
        /// Index of the target in <paramref name="points"/> the Use button acts on: in reach, within
        /// <see cref="MaxHeightDifference"/> of Pip, nearest relative to its reach, the one ahead winning a tie; -1 for none.
        /// </summary>
        public static int Pick(float pipX, float pipY, float pipZ, float cameraForwardX, float cameraForwardZ,
            IReadOnlyList<LanternPoint> points)
        {
            if (points == null)
            {
                return -1;
            }

            float fl = (float)Math.Sqrt(cameraForwardX * cameraForwardX + cameraForwardZ * cameraForwardZ);
            float fx = fl > 1e-4f ? cameraForwardX / fl : 0f;
            float fz = fl > 1e-4f ? cameraForwardZ / fl : 0f;
            int best = -1;
            float bestScore = float.MaxValue;
            for (int i = 0; i < points.Count; i++)
            {
                var point = points[i];
                if (point == null)
                {
                    continue;
                }

                float dx = point.Position.X - pipX;
                float dz = point.Position.Z - pipZ;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d > point.Reach || Math.Abs(point.Position.Y - pipY) > MaxHeightDifference)
                {
                    continue;
                }

                float facing = d > 1e-4f ? (dx * fx + dz * fz) / d : 1f;
                float score = d / point.Reach - CameraWeight * facing;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = i;
                }
            }

            return best;
        }

        private static LanternPoint[] BuildPoints()
        {
            var list = new List<LanternPoint>();
            foreach (var target in LanternStage.Targets)
            {
                list.Add(new LanternPoint(target.Id, target.Position, Reach(target.Id), Marker(target.Id)));
            }

            list.Add(new LanternPoint(JunePorch, JunePorchSpot.Position, 1.8f, 1.5f));
            return list.ToArray();
        }

        private static float Reach(string id)
        {
            switch (id)
            {
                case LanternStage.Vale:
                case LanternStage.Bea:
                case LanternStage.JuneLookout:
                    return 1.8f;
                case LanternStage.Bench:
                    return CaseStage.Find(CaseStage.PointBench).Reach;
                case LanternStage.SideGate:
                case LanternStage.NanaDoor:
                    return 1.8f;
                default:
                    return DefaultReach;
            }
        }

        private static float Marker(string id)
        {
            switch (id)
            {
                case LanternStage.StarLantern:
                    return 1.75f;
                case LanternStage.WindowLook:
                    return 1.0f;
                case LanternStage.OrangeScrap:
                case LanternStage.SmallPrints:
                    return 0.7f;
                case LanternStage.Bench:
                    return CaseStage.Find(CaseStage.PointBench).MarkerHeight;
                case LanternStage.Vale:
                    return 1.55f;
                case LanternStage.Bea:
                    return 1.75f;
                case LanternStage.SideGate:
                    return 1.5f;
                case LanternStage.NanaDoor:
                    return 2.2f;
                case LanternStage.LanternTable:
                    return 0.7f;
                case LanternStage.JuneLookout:
                    return 1.5f;
                case LanternStage.WindowView:
                    return 1.2f;
                default:
                    return 1.2f;
            }
        }
    }
}
