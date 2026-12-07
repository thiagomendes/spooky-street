using System;
using System.Collections.Generic;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.Core.Animation;
using CsKeys = SpookyStreet.Core.Localization.LocalizationKeys.Cutscenes;
using Keys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;
using Lines = SpookyStreet.Core.Localization.LocalizationKeys.CaseLines;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// Case 01 "Lantern"'s reveal and ending cutscenes (docs/case01-lantern.md §9), on the cutscene package's player, skip
    /// gate, seen set and rewatch discs. Simple in-engine beats on the street, captioned with what is seen:
    /// <list type="bullet">
    /// <item>the reveal (<see cref="C01Cutscenes.RevealId"/>) plays once the case is stamped, after June's own reveal lines:
    /// one shot per sticker the child placed for the way and the who, then June's route (the lantern table, the garden gate
    /// past Nana Pearl's lamp, the stepping stones, the hook);</item>
    /// <item>the ending (<see cref="C01Cutscenes.EndingId"/>, which first shipped in the old seed's slot; the seen set
    /// migrates it) follows the reveal's first play: the bat lantern folded, June hanging it in her window and thanking Pip,
    /// Aunt Kit's booth, the badge, the lantern string over Pip's porch, June with her old drawing asking about the friends
    /// on it, and the drawing's owl crest;</item>
    /// <item>"the street remembers" (<see cref="C01Cutscenes.StreetRemembersId"/>) plays on the first load after the stamp:
    /// groups at Pip's door, the owl on the hour, the bat lantern in June's window, Bea's new lantern.</item>
    /// </list>
    /// None ever plays ahead of the child: all need the stamp (the two deductions and meeting June).
    /// </summary>
    public static class LanternCutscenes
    {
        /// <summary>The ending's ID: the cutscene the reveal chains into, and a disc of its own on the case page.</summary>
        public const string EndingId = C01Cutscenes.EndingId;

        /// <summary>"The street remembers" (§9).</summary>
        public const string StreetRemembersId = C01Cutscenes.StreetRemembersId;

        /// <summary>Seconds each sticker the child placed holds in the reveal (a comic panel).</summary>
        public const float StickerSeconds = 1.6f;

        /// <summary>The stickers' order in the reveal: the way, then the who (§9).</summary>
        public static readonly IReadOnlyList<string> RevealOrder = new[] { LanternNotebook.QuestionWay, LanternNotebook.QuestionWho };

        /// <summary>The cutscene to play for <paramref name="id"/> now, or null when it may not play (never ahead of the child).</summary>
        public static Cutscene Build(string id, LanternState state, LanternAnswers answers)
        {
            switch (id)
            {
                case C01Cutscenes.OpeningId:
                    return C01Cutscenes.Opening;
                case C01Cutscenes.RevealId:
                    return Stamped(state) ? Reveal(answers) : null;
                case EndingId:
                    return Stamped(state) ? Ending : null;
                case StreetRemembersId:
                    return Stamped(state) ? StreetRemembers : null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Continue (the save's first load in this run): "the street remembers" once, when the case is stamped, the street
        /// lays its memories over the world (<paramref name="memoriesShown"/>: false while a replay rests them, D29), the
        /// stamp did not land in this run, and this save has not seen it. Nothing else plays by itself on a Continue.
        /// </summary>
        public static string OnContinue(IReadOnlyCollection<string> seen, LanternState state, bool memoriesShown, bool stampedThisSession) =>
            Stamped(state) && memoriesShown && !stampedThisSession && !Contains(seen, StreetRemembersId) ? StreetRemembersId : null;

        /// <summary>After the stamp: the reveal, unless this save has seen it.</summary>
        public static string AfterStamp(LanternStep step, IReadOnlyCollection<string> seen) =>
            step != null && step.StampedCase && step.State.Stamped && !Contains(seen, C01Cutscenes.RevealId) ? C01Cutscenes.RevealId : null;

        /// <summary>When a cutscene ends: the ending follows the reveal's first play (played through or skipped), once per save.</summary>
        public static string AfterCutscene(string endedId, bool rewatch, IReadOnlyCollection<string> seen, LanternState state) =>
            endedId == C01Cutscenes.RevealId && !rewatch && Stamped(state) && !Contains(seen, EndingId) ? EndingId : null;

        /// <summary>
        /// The notebook offers it: the opening always; the reveal and the ending ("Watch: the badge") once the case is
        /// stamped; "the street remembers" once stamped and seen (it is the next visit's surprise, so it is not offered
        /// before it has played by itself).
        /// </summary>
        public static bool CanRewatch(string id, LanternState state, IReadOnlyCollection<string> seen = null)
        {
            switch (id)
            {
                case C01Cutscenes.OpeningId:
                    return true;
                case C01Cutscenes.RevealId:
                case EndingId:
                    return Stamped(state);
                case StreetRemembersId:
                    return Stamped(state) && Contains(seen, StreetRemembersId);
                default:
                    return false;
            }
        }

        /// <summary>Every lantern-case cutscene the notebook can offer, in story order.</summary>
        public static readonly IReadOnlyList<string> StoryOrder = new[] { C01Cutscenes.OpeningId, C01Cutscenes.RevealId, EndingId, StreetRemembersId };

        /// <summary>The cutscenes the case page offers now, in story order.</summary>
        public static IReadOnlyList<string> Rewatchable(LanternState state, IReadOnlyCollection<string> seen = null)
        {
            var list = new List<string>(StoryOrder.Count);
            foreach (string id in StoryOrder)
            {
                if (CanRewatch(id, state, seen))
                {
                    list.Add(id);
                }
            }

            return list;
        }

        // ------------------------------------------------------------------------------------------------- the reveal

        /// <summary>The loft beat: StarPaper for a breath, then StarPaperLookUp (75 frames) to its end.</summary>
        public const float LoftSeconds = 4.2f;

        /// <summary>When June looks up from the paper in the loft beat (StarPaper plays before it).</summary>
        public const float LoftLookUpAt = 1.4f;

        /// <summary>The reveal, staged from the child's own stickers (§9), about 25 s.</summary>
        public static Cutscene Reveal(LanternAnswers answers)
        {
            var beats = new List<CutsceneBeat>();
            var window = LanternShots.RoundWindow;

            // 1. The round window up the lane, its lamp lit: where June watched from.
            beats.Add(new CutsceneBeat("window", 3f,
                new CameraShot(P(1.4f, 1.5f, -6f), window, 20f).DriftTo(P(1.2f, 1.55f, -5.4f), window, 18f)));

            // 2. The child's stickers, one panel each: the way, then the who.
            foreach (string question in RevealOrder)
            {
                var stickers = answers != null ? answers.Get(question) : null;
                if (stickers == null)
                {
                    continue;
                }

                foreach (string sticker in stickers)
                {
                    beats.Add(new CutsceneBeat("sticker." + sticker, StickerSeconds,
                            new CameraShot(P(1.2f, 1.55f, -5.4f), window, 18f))
                        .Sticker(sticker));
                }
            }

            // 3. In the loft, June sits at her lookout with her star paper, then looks up from it (StarPaper, StarPaperLookUp):
            //    the paper is seen here only (D26). From in front of her and a little to her left (the pose review's own
            //    angle, where the star on the paper reads), drifting up to her face as she looks up.
            var seat = LanternWorld.JuneLookout;
            var paperAim = LanternPoseStaging.Offset(seat.Position, seat.FacingYaw, 0.15f, 0f, 0.62f);
            var faceAim = LanternPoseStaging.Offset(seat.Position, seat.FacingYaw, 0.1f, 0f, 0.78f);
            beats.Add(new CutsceneBeat("loft", LoftSeconds,
                    new CameraShot(LanternPoseStaging.Offset(seat.Position, seat.FacingYaw, 1.75f, 0.55f, 0.95f), paperAim, 40f)
                        .DriftTo(LanternPoseStaging.Offset(seat.Position, seat.FacingYaw, 1.6f, 0.5f, 1.0f), faceAim, 38f))
                .World(0f, CutsceneWorld.JuneStarPaper));

            // 4. June's way, as a short story: star paper at the lantern table on the Green.
            var table = LanternStage.TableSpot;
            beats.Add(new CutsceneBeat("table", 3f,
                    new CameraShot(P(table.X - 2.6f, 1.7f, table.Z + 2.4f), P(table.X, table.Y, table.Z), 38f)
                        .DriftTo(P(table.X - 2.2f, 1.6f, table.Z + 2f), P(table.X, table.Y, table.Z), 34f))
                .Caption(Keys.RevealTable));

            // 5. Through the garden gate into the backyards, Nana Pearl's lamp behind it across the lane.
            float gx = BackyardsLayout.GateX;
            beats.Add(new CutsceneBeat("garden_gate", 3f,
                    new CameraShot(P(gx - 1f, 1.5f, -20.5f), P(gx + 0.6f, 1.3f, -10f), 42f)
                        .DriftTo(P(gx - 0.8f, 1.5f, -19.8f), P(gx + 0.6f, 1.3f, -10f), 40f))
                .Caption(Keys.RevealGardenGate));

            // 6. Along the stepping stones to the little side gate.
            beats.Add(new CutsceneBeat("stones", 3f,
                    new CameraShot(P(16.5f, 1.8f, -26.5f), P(8.5f, 0.2f, -33f), 45f)
                        .DriftTo(P(15.5f, 1.7f, -26f), P(7f, 0.4f, -31f), 44f))
                .Caption(Keys.RevealStones));

            // 7. The hook on Pip's porch, the star lantern up on it.
            var hook = LanternStage.StarLanternSpot;
            var hang = P(hook.X - 0.35f, hook.Y + 1.9f, hook.Z);
            beats.Add(new CutsceneBeat("hook", 3f,
                    new CameraShot(P(hook.X + 1.2f, 1.8f, hook.Z + 3.6f), hang, 32f).DriftTo(P(hook.X + 1f, 1.9f, hook.Z + 3.2f), hang, 28f))
                .Caption(Keys.RevealHook));

            return new Cutscene(C01Cutscenes.RevealId, beats, 0f, hidePip: true);
        }

        // ------------------------------------------------------------------------------------------------- the ending

        /// <summary>The ending (§9, §10), about 35 s, after the reveal's first play; play starts behind Pip on her porch.</summary>
        public static readonly Cutscene Ending = BuildEnding();

        /// <summary>The fold beat holds FoldLantern to its end (132 frames) with a breath after.</summary>
        public const float FoldSeconds = 4.7f;

        /// <summary>The badge beats hold PinBadge to its end (150 frames) with a breath after.</summary>
        public const float BadgeSeconds = 5.3f;

        /// <summary>The first badge shot (her hand with the badge) cuts to the cape just before the press.</summary>
        public const float BadgeShowSeconds = 0.05f + Case01PoseArt.PinAt * Case01PoseArt.PinBadgeFrames / Case01PoseArt.Fps - 0.25f;

        /// <summary>The drawing beat: June unfolds her old drawing (StarPaper, its lift shows the front) and looks up at
        /// <see cref="DrawingLookUpAt"/> as she asks.</summary>
        public const float DrawingSeconds = 5.8f;

        public const float DrawingLookUpAt = 3.7f;

        private static Cutscene BuildEnding()
        {
            var beats = new List<CutsceneBeat>();
            var table = LanternStage.TableSpot;
            var porch = C01Cutscenes.PorchSpawn;

            // 1. Pip folds a bat lantern at the lantern table (FoldLantern, 4.4 s), seen from across the table so her hands
            //    and the paper show.
            var fold = LanternPoseStaging.FoldStand(P(table.X, 0f, table.Z), LivingStreetLayout.TableYaw);
            var foldAim = LanternPoseStaging.Offset(fold.Position, fold.FacingYaw, 0.35f, 0f, 0.85f);
            beats.Add(new CutsceneBeat("fold", FoldSeconds,
                    new CameraShot(LanternPoseStaging.Offset(fold.Position, fold.FacingYaw, 2.2f, 1.0f, 1.55f), foldAim, 36f)
                        .DriftTo(LanternPoseStaging.Offset(fold.Position, fold.FacingYaw, 2.0f, 0.9f, 1.5f), foldAim, 34f))
                .Caption(Keys.EndingFold)
                .World(0f, CutsceneWorld.FoldBatLantern));

            // 2. June hangs the bat lantern in her own window (HangLantern): the loft, from inside, beside her.
            var june = LanternPoseStaging.HangStand(LanternPoseStaging.JuneWindowHook, LanternPoseStaging.JuneWindowYaw);
            var hangAim = LanternPoseStaging.Offset(june.Position, june.FacingYaw, 0.12f, -0.12f, 0.95f);
            beats.Add(new CutsceneBeat("window", 4f,
                    new CameraShot(LanternPoseStaging.Offset(june.Position, june.FacingYaw, -0.6f, -2.0f, 1.1f), hangAim, 44f)
                        .DriftTo(LanternPoseStaging.Offset(june.Position, june.FacingYaw, -0.55f, -1.85f, 1.05f), hangAim, 42f))
                .Caption(Keys.EndingWindow)
                .World(0f, CutsceneWorld.HangBatLantern));

            //    June, the bat lantern hung, turns round to the room: "For me? A bat! I love it." From inside the loft, in
            //    front of her, the lantern in the window behind her.
            var thanksAim = LanternPoseStaging.Offset(june.Position, june.FacingYaw, -0.1f, 0f, 0.95f);
            beats.Add(new CutsceneBeat("thanks", 2.8f,
                    new CameraShot(LanternPoseStaging.Offset(june.Position, june.FacingYaw, -1.5f, -0.7f, 1.05f), thanksAim, 42f)
                        .DriftTo(LanternPoseStaging.Offset(june.Position, june.FacingYaw, -1.35f, -0.6f, 1.05f), thanksAim, 40f))
                .Caption(Keys.JuneThanks)
                .World(0f, CutsceneWorld.JuneThanks)
                .Babble(0.2f, CutsceneAudio.Babble(CastActor.June, BabbleEmotion.Happy)));

            // 3. Aunt Kit opens her booth; the owl crest over it.
            beats.Add(new CutsceneBeat("booth", 4f,
                    new CameraShot(P(0.05f, -0.1f, 2.6f), P(0f, -0.2f, 0f), 30f).DriftTo(P(0.03f, -0.08f, 2.2f), P(0f, -0.1f, 0f), 28f)
                        .From(CutsceneAnchors.BoothCrest))
                .Caption(Keys.EndingBooth));

            // 4. The badge on Pip's cape, on her porch: Aunt Kit kneels behind her and pins it (PinBadge, 5 s). Two shots, one
            //    caption: first close from Kit's right, as she shows the badge in her hand; then, from just before the press,
            //    from behind Pip on her left, past Kit's shoulder, so the badge on the cape faces the camera.
            var pip = new CastSpot(porch.X, porch.Y, porch.Z, 0f);
            var kit = LanternPoseStaging.KitPin(pip);
            var badge = LanternPoseStaging.Offset(kit.Position, kit.FacingYaw, Case01PoseArt.KitBehindPip - Case01Art.BadgeBehind,
                Case01PoseArt.KitRightOfPip, Case01Art.BadgeHeight);
            // (her hand lifts the badge high at PinShow, above her head: the shot keeps that height in frame)
            var shown = LanternPoseStaging.Offset(kit.Position, kit.FacingYaw, 0.3f, 0f, 1.25f);
            beats.Add(new CutsceneBeat("badge_show", BadgeShowSeconds,
                    new CameraShot(LanternPoseStaging.Offset(kit.Position, kit.FacingYaw, 0.95f, -1.5f, 1.05f), shown, 50f)
                        .DriftTo(LanternPoseStaging.Offset(kit.Position, kit.FacingYaw, 0.9f, -1.4f, 1.05f), shown, 47f))
                .Caption(Keys.EndingBadge)
                .Cue(CastCue.Place(0f, CastActor.Pip, porch, 0f))
                .World(0.05f, CutsceneWorld.PinBadge));
            beats.Add(new CutsceneBeat("badge", BadgeSeconds - BadgeShowSeconds,
                    new CameraShot(LanternPoseStaging.Offset(kit.Position, kit.FacingYaw, -0.7f, 1.4f, 1.2f), badge, 40f)
                        .DriftTo(LanternPoseStaging.Offset(kit.Position, kit.FacingYaw, -0.6f, 1.35f, 1.18f), badge, 38f))
                .Caption(Keys.EndingBadge));

            // 5. The lantern string lights over Pip's porch.
            var stringAt = P(0f, 2.86f, -16.34f);
            beats.Add(new CutsceneBeat("string", 4f,
                    new CameraShot(P(0.8f, 1.5f, -10.4f), stringAt, 40f).DriftTo(P(0.7f, 1.45f, -10.9f), stringAt, 38f))
                .Caption(Keys.EndingString));

            // 6. The seed: in the loft, June on her stool unfolds her old drawing: "I copied the star from this. Who are
            //    these friends?" (from in front of her, as the reveal's loft shot, drifting up to her face as she looks up);
            //    then the drawing's owl crest, and the camera rests on the crest.
            var seat = LanternWorld.JuneLookout;
            var drawingAim = LanternPoseStaging.Offset(seat.Position, seat.FacingYaw, 0.15f, 0f, 0.62f);
            var askAim = LanternPoseStaging.Offset(seat.Position, seat.FacingYaw, 0.1f, 0f, 0.74f);
            beats.Add(new CutsceneBeat("june_drawing", DrawingSeconds,
                    new CameraShot(LanternPoseStaging.Offset(seat.Position, seat.FacingYaw, 1.75f, 0.55f, 0.95f), drawingAim, 40f)
                        .DriftTo(LanternPoseStaging.Offset(seat.Position, seat.FacingYaw, 1.6f, 0.5f, 1.0f), askAim, 38f))
                .Caption(Keys.JuneSeed)
                .World(0f, CutsceneWorld.JuneDrawing)
                .Babble(DrawingLookUpAt + 0.1f, CutsceneAudio.Babble(CastActor.June, BabbleEmotion.Thinking)));
            beats.Add(new CutsceneBeat("drawing", 4f,
                    new CameraShot(P(0.02f, 0.02f, 0.5f), P(0f, 0f, 0f), 26f).DriftTo(P(0.01f, 0.01f, 0.4f), P(0f, 0f, 0f), 25f)
                        .From(CutsceneAnchors.BoothCrest))
                .Caption(Keys.EndingDrawing));

            // 7. Back: the drift into the play camera behind Pip, where she stands.
            beats.Add(new CutsceneBeat("back", 1f,
                new CameraShot(P(0.6f, 2.35f, -16.2f), P(0.1f, 1.55f, -7.2f), 48f)
                    .DriftTo(C01Cutscenes.PorchPlayView.Eye, C01Cutscenes.PorchPlayView.Aim, C01Cutscenes.PorchPlayView.Fov)));

            return new Cutscene(EndingId, beats, 0.8f, new[] { CastCue.Place(0f, CastActor.Pip, porch, 0f) });
        }

        // -------------------------------------------------------------------------------------- the street remembers

        /// <summary>
        /// "The street remembers" (§9, D29), about 19 s, on the first load after the stamp: the lane at dusk (rhyming with
        /// the opening's first shot); a group at the foot of Pip's steps rings her bell, the star lantern and the string lit
        /// over her porch; up the lane, the bat lantern in June's window; on the hour, Mr. Vale checks his watch as the owl
        /// bows; Bea waves her new lantern; and play starts behind Pip on her porch. Memories only: nothing new is learnt.
        /// </summary>
        public static readonly Cutscene StreetRemembers = BuildStreetRemembers();

        /// <summary>The rooftop owl, where Mr. Vale looks up to.</summary>
        private static StagePoint RoofOwl => new StagePoint(0f, 8.7f, CaseRouteLayout.FrontZ + 0.2f);

        private static Cutscene BuildStreetRemembers()
        {
            var porch = C01Cutscenes.PorchSpawn;
            var hook = LanternPoseStaging.JuneWindowOutsideHook;
            var juneWindow = P(hook.X, hook.Y - 0.4f, hook.Z);
            var beats = new List<CutsceneBeat>
            {
                // 1. Back on the lane: the opening's crane down over Lantern Lane.
                new CutsceneBeat("lane", 3f,
                        new CameraShot(P(1.2f, 7.4f, -21.5f), P(0f, 3.6f, 6f), 42f)
                            .DriftTo(P(0.6f, 5.6f, -18.8f), P(0f, 3.8f, 8f), 40f))
                    .Caption(CsKeys.StreetLane)
                    .Music(0f, CutsceneAudio.MusicStreetTheme)
                    .Cue(CastCue.Place(0f, CastActor.Pip, porch, 0f)),

                // 2. A group at the foot of Pip's steps rings her bell; Pip on her porch under the star lantern and the lit
                //    string. From the lawn east of the path, so the group and the porch share the frame.
                new CutsceneBeat("bell", 3.5f,
                        new CameraShot(P(3.4f, 1.45f, -9.9f), P(0.1f, 1.25f, -12.7f), 44f)
                            .DriftTo(P(3.2f, 1.45f, -10.2f), P(0.1f, 1.3f, -12.8f), 42f))
                    .Caption(Keys.StreetBell)
                    .World(0.1f, CutsceneWorld.PorchGroup),

                // 3. Up the lane, the bat lantern June hung glows in her own window (the owl house's west wall), seen from
                //    the side yard below it.
                new CutsceneBeat("june_window", 3f,
                        new CameraShot(P(-5.3f, 2.0f, 11.6f), juneWindow, 36f).DriftTo(P(-5.1f, 2.1f, 11.9f), juneWindow, 33f))
                    .Caption(Keys.StreetJuneWindow),

                // 4. On the hour: the booth's bell dings; Mr. Vale checks his watch and looks up as the owl bows (the knocks
                //    case's shot, from his right, so his face and the roof owl share the frame).
                new CutsceneBeat("hour", 3.5f,
                        new CameraShot(P(9.5f, 0.68f, 1.12f), P(7.26f, 1.68f, 1.15f), 58f)
                            .DriftTo(P(9.42f, 0.7f, 1.18f), P(7.2f, 1.7f, 1.22f), 58f))
                    .Caption(CsKeys.StreetHour)
                    .World(0.1f, CutsceneWorld.BoothBell)
                    .Cue(CastCue.Gesture(0.25f, CastActor.Vale, CharacterClips.CheckWatch, P(0f, 1.4f, 10.9f)))
                    .Babble(0.4f, CutsceneAudio.BabbleAsIn(CastActor.Vale, Lines.ValeRemembers))
                    .World(0.9f, CutsceneWorld.OwlShow)
                    .Cue(CastCue.LookAt(1.9f, CastActor.Vale, RoofOwl, 1.1f)),

                // 5. Bea by her bike holds up her new paper lantern and waves.
                new CutsceneBeat("bea", 3f,
                        new CameraShot(P(-4.4f, 1.2f, -4f), P(-7f, 1.05f, -1.35f), 34f)
                            .DriftTo(P(-4.5f, 1.2f, -3.8f), P(-7f, 1.05f, -1.35f), 32f))
                    .Caption(Keys.StreetBeaLantern)
                    .World(0.05f, CutsceneWorld.BeaLantern)
                    .Cue(CastCue.Gesture(0.3f, CastActor.Bea, CharacterClips.Wave, P(0f, 1f, -13.4f)))
                    .Babble(0.4f, CutsceneAudio.BabbleAsIn(CastActor.Bea, Lines.BeaRemembers)),

                // 6. The drift into the play camera behind Pip on her porch: play starts here.
                new CutsceneBeat("porch", 1.2f,
                        new CameraShot(C01Cutscenes.PorchSettleFrom, P(0f, 1.7f, -6f), 46f)
                            .DriftTo(C01Cutscenes.PorchPlayView.Eye, C01Cutscenes.PorchPlayView.Aim, C01Cutscenes.PorchPlayView.Fov))
                    .Cue(CastCue.Place(0f, CastActor.Pip, porch, 0f)),
            };

            return new Cutscene(StreetRemembersId, beats, 0.8f, new[] { CastCue.Place(0f, CastActor.Pip, porch, 0f) });
        }

        private static bool Stamped(LanternState state) => state != null && state.Stamped;

        private static bool Contains(IReadOnlyCollection<string> seen, string id)
        {
            if (seen == null)
            {
                return false;
            }

            foreach (string s in seen)
            {
                if (string.Equals(s, id, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static StagePoint P(float x, float y, float z) => new StagePoint(x, y, z);
    }
}
