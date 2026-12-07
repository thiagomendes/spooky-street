using System;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.World;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// Case 01's poses in the world (docs/case01-lantern-poses.md, LanternPoseStaging): Pip's boot beside the prints in the
    /// bed, Pip at the lantern table, June at her window, Aunt Kit behind Pip; the ending's beats long enough for each.
    /// </summary>
    public class LanternPoseStagingTests
    {
        private const float Eps = 1e-3f;

        private static float Flat(StagePoint a, StagePoint b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

        private static void Near(StagePoint expected, StagePoint actual, string what)
        {
            Assert.AreEqual(expected.X, actual.X, Eps, what + " x");
            Assert.AreEqual(expected.Y, actual.Y, Eps, what + " y");
            Assert.AreEqual(expected.Z, actual.Z, Eps, what + " z");
        }

        [Test]
        public void OffsetUsesTheFiguresOwnFrame()
        {
            var o = new StagePoint(1f, 2f, 3f);
            Near(new StagePoint(1f, 2f, 4f), LanternPoseStaging.Offset(o, 0f, 1f, 0f, 0f), "ahead at yaw 0 is +Z");
            Near(new StagePoint(0f, 2f, 3f), LanternPoseStaging.Offset(o, 0f, 0f, 1f, 0f), "left at yaw 0 is -X");
            Near(new StagePoint(2f, 2f, 3f), LanternPoseStaging.Offset(o, 90f, 1f, 0f, 0f), "ahead at yaw 90 is +X");
            Near(new StagePoint(1f, 2f, 4f), LanternPoseStaging.Offset(o, 90f, 0f, 1f, 0f), "left at yaw 90 is +Z");
            Near(new StagePoint(1f, 2.5f, 3f), LanternPoseStaging.Offset(o, 33f, 0f, 0f, 0.5f), "height");
        }

        [Test]
        public void MeasurePutsTheMiddlePrintWhereTheClipExpectsIt()
        {
            var prints = LanternStage.SmallPrintsSpot;
            var pip = LanternPoseStaging.MeasureStand(prints, Case01Art.PrintsYaw);
            Assert.AreEqual(0f, Wrap(pip.FacingYaw - (Case01Art.PrintsYaw - Case01PoseArt.MeasurePrintsYaw)), Eps, "turned from the prints");
            var back = LanternPoseStaging.Offset(pip.Position, pip.FacingYaw, Case01PoseArt.MeasurePrintsForward, Case01PoseArt.MeasurePrintsLeft, 0f);
            Assert.AreEqual(prints.X, back.X, Eps);
            Assert.AreEqual(prints.Z, back.Z, Eps);
        }

        [Test]
        public void TheBootPrintLiesBesideTheMiddlePrintInTheBedsPatch()
        {
            var prints = LanternStage.SmallPrintsSpot;
            var pip = LanternPoseStaging.MeasureStand(prints, Case01Art.PrintsYaw);
            var boot = LanternPoseStaging.MeasureBoot(pip);
            float gap = Flat(prints, boot);
            Assert.That(gap, Is.InRange(0.1f, 0.25f), "beside the middle print, not on it");
            // the bed: yaw 90, its width along z and its depth along x
            Assert.That(boot.X, Is.InRange(Case01Art.BedX - Case01Art.BedDepth / 2f, Case01Art.BedX + Case01Art.BedDepth / 2f));
            Assert.That(boot.Z, Is.InRange(Case01Art.BedZ - Case01Art.BedWidth / 2f, Case01Art.BedZ + Case01Art.BedWidth / 2f));
            Assert.IsTrue(LanternStage.InSidePassage(pip.Position.X, pip.Position.Z), "Pip measures in the side passage");
        }

        [Test]
        public void TheStreetSeesJunesBatLanternInHerOwnWindow()
        {
            // Her own small arched window on the owl house's west wall, not the round window in the front gable.
            var hook = LanternPoseStaging.JuneWindowOutsideHook;
            Assert.Less(hook.X, CaseRouteLayout.ExteriorWindowX, "out from the wall, toward the lane");
            Assert.Greater(hook.X, CaseRouteLayout.ExteriorWindowX - 0.3f, "close to the glass");
            Assert.AreEqual(CaseRouteLayout.ExteriorWindowZ, hook.Z, 0.01f, "in the window's middle");
            Assert.Greater(hook.Y - 0.35f, CaseRouteLayout.ExteriorSillY, "the lantern hangs above the sill");
            Assert.LessOrEqual(hook.Y, CaseRouteLayout.ExteriorSillY + CaseRouteLayout.WindowApex, "from the window's head");

            var beat = LanternCutscenes.StreetRemembers.Beats.First(b => b.Id == "june_window");
            Assert.Less(beat.Shot.Start.Eye.X, hook.X, "seen from the side yard, west of the wall");
            Assert.AreEqual(hook.Z, beat.Shot.Start.Aim.Z, 0.01f, "aimed at her window");
        }

        [Test]
        public void ThePrintsWalkTowardTheSideGate()
        {
            // June came up from the back yards and out through the side gate: the toes point at it.
            var prints = LanternStage.SmallPrintsSpot;
            var heading = LanternPoseStaging.Offset(prints, Case01Art.PrintsYaw, 1f, 0f, 0f);
            float hx = heading.X - prints.X, hz = heading.Z - prints.Z;
            float gx = Case01Art.GateX - prints.X, gz = Case01Art.GateZ - prints.Z;
            float cos = (hx * gx + hz * gz) / (float)Math.Sqrt(gx * gx + gz * gz);
            Assert.Greater(cos, (float)Math.Cos(20.0 * Math.PI / 180.0), "within 20 degrees of the gate");
        }

        [Test]
        public void PipMeasuresClearOfThePumpkinsAndTheWall()
        {
            var prints = LanternStage.SmallPrintsSpot;
            var pip = LanternPoseStaging.MeasureStand(prints, Case01Art.PrintsYaw);
            // the pumpkins grow in the bed's east half (the model's +Z, yaw 90 turns it east); Pip and her pail stay west of it
            float pail = 0.22f; // her right hand, with the pail, beside her hip
            var right = LanternPoseStaging.Offset(pip.Position, pip.FacingYaw, 0f, -pail, 0f);
            var left = LanternPoseStaging.Offset(pip.Position, pip.FacingYaw, 0f, pail, 0f);
            foreach (var hand in new[] { right, left, pip.Position })
            {
                Assert.Less(hand.X, Case01Art.BedX - 0.02f, "west of the pumpkins");
                Assert.Greater(hand.X, PipHouseArt.X + PipHouseArt.HalfWidth + 0.08f, "off the house wall");
            }

            // she stands at the bed's north edge, the planted boot in the soil
            Assert.That(pip.Position.Z, Is.InRange(Case01Art.BedZ + Case01Art.BedWidth / 2f - 0.12f, Case01Art.BedZ + Case01Art.BedWidth / 2f + 0.2f));
        }

        [Test]
        public void ThePrintsLieInTheBedsSoil()
        {
            var prints = LanternStage.SmallPrintsSpot;
            Assert.AreEqual(Case01Art.SoilTop, prints.Y, Eps);
            Assert.AreEqual(Case01Art.BedZ, EnvironmentLayout.PumpkinBedZ, Eps);
            Assert.That(prints.X, Is.InRange(Case01Art.BedX - Case01Art.BedDepth / 2f, Case01Art.BedX));
            Assert.That(prints.Z, Is.InRange(Case01Art.BedZ - Case01Art.BedWidth / 2f + 0.3f, Case01Art.BedZ + Case01Art.BedWidth / 2f - 0.3f));
        }

        [Test]
        public void PipFoldsFacingTheTablesFront()
        {
            var table = new StagePoint(2f, 0f, -1f);
            var pip = LanternPoseStaging.FoldStand(table, 200f);
            Assert.AreEqual(200f, pip.FacingYaw, Eps);
            Near(table, LanternPoseStaging.Offset(pip.Position, pip.FacingYaw, Case01PoseArt.FoldTableForward, 0f, 0f), "the table ahead");
            var laid = LanternPoseStaging.FoldLaid(pip);
            Assert.AreEqual(Case01PoseArt.FoldTableTop, laid.Y, Eps, "on the table top");
            Assert.Less(Flat(laid, table), LanternArt.TableWidth / 2f, "on the table");
        }

        [Test]
        public void JuneHangsItInHerWindowFromInsideTheLoft()
        {
            var hook = LanternPoseStaging.JuneWindowHook;
            var june = LanternPoseStaging.HangStand(hook, LanternPoseStaging.JuneWindowYaw);
            Near(hook, LanternPoseStaging.HangHook(june), "the clip's hook is the window's");
            Assert.AreEqual(CaseRouteLayout.LoftY, june.Position.Y, Eps, "she stands on the loft floor");
            Assert.Greater(june.Position.X, CaseRouteLayout.InnerMinX, "inside the loft");
            Assert.IsTrue(CaseRouteLayout.Inside(june.Position.X, june.Position.Z));
            Assert.That(hook.Z, Is.InRange(CaseRouteLayout.InnerWindowZ - CaseRouteLayout.WindowHalfWidth,
                CaseRouteLayout.InnerWindowZ + CaseRouteLayout.WindowHalfWidth), "in the window's width");
            Assert.LessOrEqual(hook.Y, CaseRouteLayout.SillY + CaseRouteLayout.WindowApex, "under the window's head");
        }

        [Test]
        public void KitKneelsBehindPipAndToHerRight()
        {
            var pip = new CastSpot(0f, 0.62f, -13.4f, 0f);
            var kit = LanternPoseStaging.KitPin(pip);
            Assert.AreEqual(0f, kit.FacingYaw, Eps, "facing the way Pip faces");
            Near(pip.Position, LanternPoseStaging.Offset(kit.Position, kit.FacingYaw, Case01PoseArt.KitBehindPip, Case01PoseArt.KitRightOfPip, 0f),
                "Pip in front of her");
            Assert.Less(kit.Position.Z, pip.Position.Z, "behind (Pip faces +Z)");
            Assert.Greater(kit.Position.X, pip.Position.X, "to Pip's right (+X)");
        }

        [Test]
        public void TheEndingHoldsEachPoseToItsEnd()
        {
            var ending = LanternCutscenes.Ending;
            var fold = ending.Beats.Single(b => b.Id == "fold");
            var window = ending.Beats.Single(b => b.Id == "window");
            var show = ending.Beats.Single(b => b.Id == "badge_show");
            var badge = ending.Beats.Single(b => b.Id == "badge");
            Assert.GreaterOrEqual(fold.Duration, Case01PoseArt.FoldLantern.Seconds, "the fold plays to its end");
            Assert.GreaterOrEqual(window.Duration, Case01PoseArt.HangRelease * Case01PoseArt.HangLantern.Seconds + 1f, "the lantern is hung on screen");
            Assert.GreaterOrEqual(show.Duration + badge.Duration, Case01PoseArt.PinBadge.Seconds, "the pinning plays to its end over its two shots");
            Assert.AreEqual(ending.Beats.ToList().IndexOf(show) + 1, ending.Beats.ToList().IndexOf(badge), "the hand, then the cape");
            Assert.Less(show.Duration, Case01PoseArt.PinAt * Case01PoseArt.PinBadge.Seconds, "the cut to the cape comes before the press");
            Assert.Greater(show.Duration, Case01PoseArt.PinShow * Case01PoseArt.PinBadge.Seconds + 0.5f, "after the badge is shown in her hand");
            Assert.AreEqual(show.CaptionKey, badge.CaptionKey, "one caption over both shots");
            Assert.IsTrue(fold.Signals.Any(s => s.Channel == CueChannel.World && s.Id == CutsceneWorld.FoldBatLantern));
            Assert.IsTrue(window.Signals.Any(s => s.Channel == CueChannel.World && s.Id == CutsceneWorld.HangBatLantern));
            var pin = show.Signals.Single(s => s.Channel == CueChannel.World && s.Id == CutsceneWorld.PinBadge);
            var place = show.Cast.Single(c => c.Actor == CastActor.Pip && c.Kind == CastCueKind.Place);
            Assert.Greater(pin.At, place.At, "Kit kneels behind Pip once Pip stands on her porch");
            Assert.IsTrue(CaseRouteLayout.Inside(window.Shot.Start.Eye.X, window.Shot.Start.Eye.Z), "the window beat is shot in the loft");
            Assert.IsTrue(CaseRouteLayout.Inside(window.Shot.End.Eye.X, window.Shot.End.Eye.Z));
            Assert.That(ending.Duration, Is.InRange(Cutscene.MinSeconds, Cutscene.MaxSeconds));
        }

        private static float Wrap(float degrees)
        {
            float d = degrees % 360f;
            return d < 0f ? d + 360f : d;
        }
    }
}
