using System;
using System.Collections.Generic;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using Keys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// Case 01 "Lantern"'s reveal and ending cutscenes (docs/case01-lantern.md §9), on the cutscene package's player, skip
    /// gate, seen set and rewatch discs. Simple in-engine beats on the street, captioned with what is seen:
    /// <list type="bullet">
    /// <item>the reveal (<see cref="C01Cutscenes.RevealId"/>) plays once the case is stamped, after June's own reveal lines:
    /// one shot per sticker the child placed for the way and the who, then June's route (the lantern table, the garden gate
    /// past Nana Pearl's lamp, the stepping stones, the hook);</item>
    /// <item>the ending follows the reveal's first play in the slot the old seed used (<see cref="C01Cutscenes.SeedId"/>,
    /// so the seen set keeps it once per save): the bat lantern folded, June's round window, Aunt Kit's booth, the badge,
    /// the lantern string over Pip's porch, and the old drawing's owl crest.</item>
    /// </list>
    /// Neither ever plays ahead of the child: both need the stamp (the two deductions and meeting June).
    /// </summary>
    public static class LanternCutscenes
    {
        /// <summary>The ending's ID: the slot the reveal chains into (the seen set knows it).</summary>
        public const string EndingId = C01Cutscenes.SeedId;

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
                default:
                    return null;
            }
        }

        /// <summary>After the stamp: the reveal, unless this save has seen it.</summary>
        public static string AfterStamp(LanternStep step, IReadOnlyCollection<string> seen) =>
            step != null && step.StampedCase && step.State.Stamped && !Contains(seen, C01Cutscenes.RevealId) ? C01Cutscenes.RevealId : null;

        /// <summary>When a cutscene ends: the ending follows the reveal's first play (played through or skipped), once per save.</summary>
        public static string AfterCutscene(string endedId, bool rewatch, IReadOnlyCollection<string> seen, LanternState state) =>
            endedId == C01Cutscenes.RevealId && !rewatch && Stamped(state) && !Contains(seen, EndingId) ? EndingId : null;

        /// <summary>
        /// The notebook offers it: the opening always; the reveal once the case is stamped. The ending's own disc ("Watch: the
        /// badge") is not on the case page yet, so it is not offered there.
        /// </summary>
        public static bool CanRewatch(string id, LanternState state) =>
            id == C01Cutscenes.OpeningId || (id == C01Cutscenes.RevealId && Stamped(state));

        /// <summary>The cutscenes the case page offers now, in story order.</summary>
        public static IReadOnlyList<string> Rewatchable(LanternState state)
        {
            var list = new List<string>(2);
            foreach (string id in new[] { C01Cutscenes.OpeningId, C01Cutscenes.RevealId })
            {
                if (CanRewatch(id, state))
                {
                    list.Add(id);
                }
            }

            return list;
        }

        // ------------------------------------------------------------------------------------------------- the reveal

        /// <summary>The reveal, staged from the child's own stickers (§9), about 20 s.</summary>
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

            // 3. June's way, as a short story: star paper at the lantern table on the Green.
            var table = LanternStage.TableSpot;
            beats.Add(new CutsceneBeat("table", 3f,
                    new CameraShot(P(table.X - 2.6f, 1.7f, table.Z + 2.4f), P(table.X, table.Y, table.Z), 38f)
                        .DriftTo(P(table.X - 2.2f, 1.6f, table.Z + 2f), P(table.X, table.Y, table.Z), 34f))
                .Caption(Keys.RevealTable));

            // 4. Through the garden gate into the backyards, Nana Pearl's lamp behind it across the lane.
            float gx = BackyardsLayout.GateX;
            beats.Add(new CutsceneBeat("garden_gate", 3f,
                    new CameraShot(P(gx - 1f, 1.5f, -20.5f), P(gx + 0.6f, 1.3f, -10f), 42f)
                        .DriftTo(P(gx - 0.8f, 1.5f, -19.8f), P(gx + 0.6f, 1.3f, -10f), 40f))
                .Caption(Keys.RevealGardenGate));

            // 5. Along the stepping stones to the little side gate.
            beats.Add(new CutsceneBeat("stones", 3f,
                    new CameraShot(P(16.5f, 1.8f, -26.5f), P(8.5f, 0.2f, -33f), 45f)
                        .DriftTo(P(15.5f, 1.7f, -26f), P(7f, 0.4f, -31f), 44f))
                .Caption(Keys.RevealStones));

            // 6. The hook on Pip's porch, the star lantern up on it.
            var hook = LanternStage.StarLanternSpot;
            var hang = P(hook.X - 0.35f, hook.Y + 1.9f, hook.Z);
            beats.Add(new CutsceneBeat("hook", 3f,
                    new CameraShot(P(hook.X + 1.2f, 1.8f, hook.Z + 3.6f), hang, 32f).DriftTo(P(hook.X + 1f, 1.9f, hook.Z + 3.2f), hang, 28f))
                .Caption(Keys.RevealHook));

            return new Cutscene(C01Cutscenes.RevealId, beats, 0f, hidePip: true);
        }

        // ------------------------------------------------------------------------------------------------- the ending

        /// <summary>The ending (§9, §10), about 26 s, after the reveal's first play; play starts behind Pip on her porch.</summary>
        public static readonly Cutscene Ending = BuildEnding();

        /// <summary>The fold beat holds FoldLantern to its end (132 frames) with a breath after.</summary>
        public const float FoldSeconds = 4.7f;

        /// <summary>The badge beat holds PinBadge to its end (150 frames) with a breath after.</summary>
        public const float BadgeSeconds = 5.3f;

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

            // 3. Aunt Kit opens her booth; the owl crest over it.
            beats.Add(new CutsceneBeat("booth", 4f,
                    new CameraShot(P(0.05f, -0.1f, 2.6f), P(0f, -0.2f, 0f), 30f).DriftTo(P(0.03f, -0.08f, 2.2f), P(0f, -0.1f, 0f), 28f)
                        .From(CutsceneAnchors.BoothCrest))
                .Caption(Keys.EndingBooth));

            // 4. The badge on Pip's cape, on her porch: Aunt Kit kneels behind her and pins it (PinBadge, 5 s), seen from
            //    behind Pip on her left, past Aunt Kit's shoulder, so the badge on the cape faces the camera.
            var pip = new CastSpot(porch.X, porch.Y, porch.Z, 0f);
            var kit = LanternPoseStaging.KitPin(pip);
            var badge = LanternPoseStaging.Offset(kit.Position, kit.FacingYaw, Case01PoseArt.KitBehindPip - Case01Art.BadgeBehind,
                Case01PoseArt.KitRightOfPip, Case01Art.BadgeHeight);
            beats.Add(new CutsceneBeat("badge", BadgeSeconds,
                    new CameraShot(LanternPoseStaging.Offset(kit.Position, kit.FacingYaw, -0.7f, 1.4f, 1.2f), badge, 40f)
                        .DriftTo(LanternPoseStaging.Offset(kit.Position, kit.FacingYaw, -0.6f, 1.35f, 1.18f), badge, 38f))
                .Caption(Keys.EndingBadge)
                .Cue(CastCue.Place(0f, CastActor.Pip, porch, 0f))
                .World(0.05f, CutsceneWorld.PinBadge));

            // 5. The lantern string lights over Pip's porch.
            var stringAt = P(0f, 2.86f, -16.34f);
            beats.Add(new CutsceneBeat("string", 4f,
                    new CameraShot(P(0.8f, 1.5f, -10.4f), stringAt, 40f).DriftTo(P(0.7f, 1.45f, -10.9f), stringAt, 38f))
                .Caption(Keys.EndingString));

            // 6. The seed: the old drawing with the owl crest; the camera rests on the crest.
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
