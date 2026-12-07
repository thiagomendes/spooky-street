using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.Localization;
using SpookyStreet.Core.World;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// The season's art contracts (<see cref="SeasonArt"/>, <see cref="LensSpotsArt"/>; docs/progression-art.md): the
    /// finds keep the rules of docs/progression-finds.md (1.5 m from case 01's Use targets, hint areas and walker routes;
    /// out of case 01's held shots, D43), the later string segments stay out of those shots, the parcel's known presence
    /// in them is stated, and the LookCloser markers are in order.
    /// </summary>
    public class SeasonArtTests
    {
        private const float Clearance = 1.5f;

        private static readonly float[] Aspects = { LanternShots.NarrowestAspect, LanternShots.WidestAspect };

        [Test]
        public void EverySpotHasItsLineAndItsModel()
        {
            Assert.AreEqual(LocalizationKeys.Season.LensFinds.Length, LensSpotsArt.All.Count);
            var ids = new HashSet<string>();
            foreach (var spot in LensSpotsArt.All)
            {
                Assert.IsTrue(ids.Add(spot.Id), "one entry per spot: " + spot.Id);
                CollectionAssert.Contains(LocalizationKeys.Season.LensFinds, LocalizationKeys.Season.LensFind(spot.Id), spot.Id);
                Assert.AreSame(spot, LensSpotsArt.Get(spot.Id));
                Assert.That(spot.CloseDistance, Is.InRange(0.15f, 0.35f), spot.Id + ": a close look");
                Assert.That(spot.CloseFov, Is.InRange(30f, 50f), spot.Id);
                Assert.That(spot.ClosePitch, Is.InRange(0f, 70f), spot.Id);
            }

            Assert.AreEqual("LensFindLeafCup", LensSpotsArt.ModelOf(LensSpotsArt.LeafCup));
            Assert.AreEqual("LensFindOwlCrest", LensSpotsArt.ModelOf(LensSpotsArt.OwlCrest));
            Assert.AreEqual("LensFindAnts", LensSpotsArt.Get(LensSpotsArt.Ants).Model);
            Assert.AreEqual(LensSpotsArt.AntCount, LensSpotsArt.Get(LensSpotsArt.Ants).Parts.Count);
            Assert.IsNull(LensSpotsArt.Get("mouse_door"), "dropped from the first list");
        }

        [Test]
        public void TheCloseShotLooksAtTheFindsFront()
        {
            foreach (var spot in LensSpotsArt.All)
            {
                spot.CloseEye(out float ex, out float ey, out float ez);
                spot.CloseLookAt(out float tx, out float ty, out float tz);
                float dx = ex - tx, dy = ey - ty, dz = ez - tz;
                Assert.AreEqual(spot.CloseDistance, (float)Math.Sqrt(dx * dx + dy * dy + dz * dz), 1e-4f, spot.Id);
                spot.Front(out float fx, out float fz);
                Assert.Greater(dx * fx + dz * fz, 0f, spot.Id + ": the camera is on the find's front side");
                Assert.AreEqual(Math.Sin(spot.ClosePitch * Math.PI / 180.0) * spot.CloseDistance, dy, 1e-4f, spot.Id + ": its pitch");
                spot.Stand(out float sx, out float sz, out float yaw);
                Assert.AreEqual(SeasonArt.LookCloserSpotAhead, Distance(sx, sz, spot.X, spot.Z), 1e-4f, spot.Id);
                double a = yaw * Math.PI / 180.0;
                Assert.Greater(Math.Sin(a) * (spot.X - sx) + Math.Cos(a) * (spot.Z - sz), 0.6, spot.Id + ": Pip faces it");
            }
        }

        [Test]
        public void SpotsKeepClearOfTheCaseAndTheWalkers()
        {
            foreach (var spot in LensSpotsArt.All)
            {
                foreach (var point in LanternWorld.Points)
                {
                    Assert.GreaterOrEqual(Distance(spot.X, spot.Z, point.Position.X, point.Position.Z), Clearance,
                        $"{spot.Id} is too near case 01's {point.Id}");
                }

                foreach (var area in LanternHintAreas.All)
                {
                    Assert.GreaterOrEqual(Distance(spot.X, spot.Z, area.Centre.X, area.Centre.Z) - area.Radius, Clearance,
                        $"{spot.Id} is too near the {area.Id} hint area");
                }

                foreach (var route in CrowdRoutes.Street)
                {
                    foreach (bool porch in new[] { false, true })
                    {
                        var lap = route.Lap(porch);
                        for (int i = 0; i < lap.Length; i++)
                        {
                            var a = lap[i];
                            var b = lap[(i + 1) % lap.Length];
                            Assert.GreaterOrEqual(SegmentDistance(spot.X, spot.Z, a.X, a.Z, b.X, b.Z), Clearance,
                                $"{spot.Id} is too near the {route.Id} walkers between {a} and {b}");
                        }
                    }
                }
            }
        }

        [Test]
        public void SpotsStayOutOfCaseOnesShots()
        {
            foreach (var spot in LensSpotsArt.All)
            {
                foreach (var shot in LanternShots.Checked)
                {
                    foreach (float aspect in Aspects)
                    {
                        foreach (var (right, forward, up) in new[] { (0f, 0f, 0f), (0f, 0f, 0.1f), (-0.15f, 0f, 0.05f), (0.15f, 0f, 0.05f) })
                        {
                            spot.ToWorld(right, forward, up, out float x, out float y, out float z);
                            if (!shot.InFrame(aspect, x, y, z))
                            {
                                continue;
                            }

                            // A find flat on a solid face is hidden from any eye behind its front plane (the face is between).
                            spot.Front(out float fx, out float fz);
                            bool behind = (shot.Eye.X - x) * fx + (shot.Eye.Z - z) * fz < 0f;
                            Assert.IsTrue(spot.OnSolidFace && behind,
                                $"{spot.Id} shows in case 01's {shot.Name} shot on a {aspect:F2} screen");
                        }
                    }
                }
            }
        }

        [Test]
        public void LaterSegmentsHangInARowAndStayOutOfCaseOnesShots()
        {
            float lastX = float.PositiveInfinity;
            for (int night = SeasonArt.FirstSegmentNight; night <= SeasonArt.LastSegmentNight; night++)
            {
                SeasonArt.SegmentPlacement(night, out float x, out float z);
                Assert.AreEqual(SeasonArt.SegmentZ, z);
                if (night > SeasonArt.FirstSegmentNight)
                {
                    Assert.AreEqual(SeasonArt.SegmentSpan, lastX - x, 1e-4f, "each segment hangs from the stake its neighbour left");
                }
                else
                {
                    Assert.AreEqual(SeasonArt.SegmentStartX, x + SeasonArt.SegmentSpan * 0.5f, 1e-4f, "the first starts at the run's start");
                }

                lastX = x;
                for (float along = -0.5f; along <= 0.5001f; along += 0.125f)
                {
                    float px = x + along * SeasonArt.SegmentSpan;
                    foreach (float y in new[] { 0f, 0.6f, 1.15f, SeasonArt.SegmentCordHeight, SeasonArt.SegmentCordHeight + 0.1f })
                    {
                        foreach (var shot in LanternShots.Checked)
                        {
                            foreach (float aspect in Aspects)
                            {
                                Assert.IsFalse(shot.InFrame(aspect, px, y, z),
                                    $"night {night}'s segment at ({px:F2}, {y:F2}, {z:F2}) shows in case 01's {shot.Name} shot on a {aspect:F2} screen");
                            }
                        }
                    }
                }
            }

            Assert.Throws<ArgumentOutOfRangeException>(() => SeasonArt.SegmentPlacement(1, out _, out _));
            Assert.Throws<ArgumentOutOfRangeException>(() => SeasonArt.SegmentPlacement(9, out _, out _));
            Assert.AreEqual(Case01Art.StringLantern(3), SeasonArt.SegmentLantern(SeasonArt.SegmentBigLantern));
            Assert.AreEqual(Case01Art.StringGlow(1), SeasonArt.SegmentGlow(1));
        }

        [Test]
        public void TheParcelsPresenceInCaseOnesShotsIsStated()
        {
            bool seen = false;
            foreach (var (x, y, z) in new[]
                     {
                         (SeasonArt.ParcelX, SeasonArt.ParcelY + SeasonArt.ParcelHeight, SeasonArt.ParcelZ),
                         (SeasonArt.RailRibbonX, SeasonArt.RailRibbonY, SeasonArt.RailRibbonZ),
                     })
            {
                foreach (var shot in LanternShots.Checked)
                {
                    foreach (float aspect in Aspects)
                    {
                        seen |= shot.InFrame(aspect, x, y, z);
                    }
                }
            }

            Assert.AreEqual(SeasonArt.ParcelInCaseOneShots, seen, "a Replay of case 01 must know whether to hide them");
        }

        [Test]
        public void LookCloserMarkersAreInOrder()
        {
            Assert.IsTrue(PipClips.IsKnown(PipClips.LookCloser));
            Assert.IsFalse(PipClips.IsLooping(PipClips.LookCloser));
            Assert.AreEqual(PipClips.LookCloser, PipClips.All[PipClips.All.Length - 1], "the mixer inputs follow PipClips.All: new clips go last");
            Assert.Less(0f, SeasonArt.LookCloserShow);
            Assert.Less(SeasonArt.LookCloserShow, SeasonArt.LookCloserPeerFrom);
            Assert.Less(SeasonArt.LookCloserPeerFrom, SeasonArt.LookCloserPeerTo);
            Assert.Less(SeasonArt.LookCloserPeerTo, SeasonArt.LookCloserHide);
            Assert.Less(SeasonArt.LookCloserHide, 1f);
            Assert.AreEqual(2.8f, SeasonArt.LookCloserSeconds, 1e-4f);
            // the glass is over the ground between her boots and the spot, below her face
            Assert.That(SeasonArt.LookCloserLensForward, Is.InRange(0.2f, SeasonArt.LookCloserSpotAhead));
            Assert.That(SeasonArt.LookCloserLensHeight, Is.InRange(0.25f, 0.6f));
            Assert.AreEqual(0.588f, SeasonArt.LensDistance(40f), 0.002f, "the lens frames 86 % of a 40 degree shot's half height");
            Assert.Greater(SeasonArt.LensDistance(30f), SeasonArt.LensDistance(40f), "a narrower shot puts it further away");
        }

        private static float Distance(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx, dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        private static float SegmentDistance(float px, float pz, float ax, float az, float bx, float bz)
        {
            float dx = bx - ax, dz = bz - az;
            float l2 = dx * dx + dz * dz;
            float t = l2 < 1e-8f ? 0f : Math.Max(0f, Math.Min(1f, ((px - ax) * dx + (pz - az) * dz) / l2));
            return Distance(px, pz, ax + dx * t, az + dz * t);
        }
    }
}
