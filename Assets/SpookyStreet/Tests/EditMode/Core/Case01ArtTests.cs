using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// Case 01's art contract (docs/case01-lantern-art.md, <see cref="Case01Art"/>): every lit part under the bloom
    /// threshold, the names the world wiring spawns and toggles by, the prints smaller than Pip's boot, the side
    /// passage filling its hedge gap, and the porch string out of the play camera's view.
    /// </summary>
    public class Case01ArtTests
    {
        [Test]
        public void EveryLitPartGlowsUnderTheBloomThreshold()
        {
            var parts = new List<string>(Case01Art.GlowParts());
            Assert.AreEqual(Case01Art.StringLanternCount + 3, parts.Count);
            foreach (string part in parts)
            {
                Assert.IsTrue(GlowLevels.IsGlowPart(part), part);
                float level = GlowLevels.IntensityFor(part);
                Assert.Less(level, 1f, part + ": a paper or paint level, never a lamp's");
                Assert.GreaterOrEqual(level, 0.5f, part + ": still lit");
            }

            Assert.AreEqual(GlowLevels.PaperLantern, GlowLevels.IntensityFor(Case01Art.StarGlow));
            Assert.AreEqual(GlowLevels.PaperLantern, GlowLevels.IntensityFor(Case01Art.StringGlow(Case01Art.StringBigLantern)));
            Assert.AreEqual(GlowLevels.CrestSign, GlowLevels.IntensityFor(Case01Art.DrawingGlow));
            Assert.Less(GlowLevels.IntensityFor(Case01Art.WindowLampGlow), GlowLevels.AtticWindow, "the lamp sits in the lit window");
        }

        [Test]
        public void ModelsAreNamedOnceAndEachOnOneAtlas()
        {
            var seen = new HashSet<string>();
            foreach (var model in Case01Art.PropsModels)
            {
                Assert.IsTrue(seen.Add(model), model);
                Assert.AreEqual(Case01Art.PropsAtlas, Case01Art.AtlasOf(model));
            }

            foreach (var model in Case01Art.YardModels)
            {
                Assert.IsTrue(seen.Add(model), model);
                Assert.AreEqual(Case01Art.YardAtlas, Case01Art.AtlasOf(model));
            }

            Assert.AreEqual(13, seen.Count);
            Assert.Throws<ArgumentException>(() => Case01Art.AtlasOf(LanternArt.Table));
            Assert.IsFalse(seen.Contains(LanternArt.Table), "the shipped lantern table is not re-exported");
        }

        [Test]
        public void StringHasFourSmallLanternsAndOneBigInTheMiddle()
        {
            Assert.AreEqual(5, Case01Art.StringLanternCount);
            Assert.AreEqual(3, Case01Art.StringBigLantern);
            Assert.AreEqual("StringLantern1", Case01Art.StringLantern(1));
            Assert.AreEqual("PaperLanternString5_Glow", Case01Art.StringGlow(5));
            Assert.Throws<ArgumentOutOfRangeException>(() => Case01Art.StringLantern(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => Case01Art.StringGlow(6));
        }

        [Test]
        public void PorchStringStaysOutOfThePlayCamerasView()
        {
            // The play camera on the porch: the top of its frame is FOV/2 above its aim, which looks a little down.
            var view = C01Cutscenes.PorchPlayView;
            double dy = view.Aim.Y - view.Eye.Y;
            double dz = view.Aim.Z - view.Eye.Z;
            double top = view.Fov * 0.5 + Math.Atan2(dy, dz) * 180.0 / Math.PI;
            // the farthest edge of the lowest lantern (the big one, 0.1 m round) is the lowest it reaches in the frame
            double lowY = Case01Art.StringY - Case01Art.StringLowest;
            double farZ = Case01Art.StringZ + 0.1;
            double elevation = Math.Atan2(lowY - view.Eye.Y, farZ - view.Eye.Z) * 180.0 / Math.PI;
            Assert.Greater(elevation, top, $"the string's lowest point is {elevation:F1} deg up, the frame's top {top:F1}");
            Assert.Less(Math.Abs(Case01Art.StringX), 0.5f, "centred on the porch");
            Assert.LessOrEqual(Case01Art.StringHalfSpan, PipHouseArt.PorchRoofHalfWidth, "hooks under the porch roof");
            Assert.Greater(Case01Art.StringZ, PipHouseArt.PorchRoofFrontZ, "in front of the valance");
        }

        [Test]
        public void BadgeHasFiveStepsAndCaseOneShowsTheFirst()
        {
            CollectionAssert.AreEqual(new[] { "BadgeStar1", "BadgeStar2", "BadgeRibbon", "BadgeStar3", "BadgeRim" }, Case01Art.BadgeSteps);
            Assert.That(Case01Art.BadgeDiameter, Is.InRange(0.06f, 0.12f), "a toy badge that reads on the cape");
            Assert.That(Case01Art.BadgeHeight, Is.InRange(0.7f, 0.9f), "upper back of Pip's cape (Pip is 1.05 m)");
            float shown = Case01Art.BadgeDiameter * Case01Art.BadgeShownScale;
            Assert.That(shown, Is.InRange(0.11f, 0.14f), "big enough to read from the play camera, still a badge on her cape");
        }

        [Test]
        public void PointyPrintsAreClearlySmallerThanPipsBoot()
        {
            Assert.Less(Case01Art.PointyLength, Case01Art.BootLength * 0.8f, "a child sees the difference");
            Assert.Less(Case01Art.PointyWidth, Case01Art.BootWidth * 0.7f, "narrow and pointy");
            Assert.Greater(Case01Art.PrintStep, Case01Art.PointyLength, "separate steps");
            Assert.AreEqual(Case01Art.SoilTop, Case01Art.PrintsY, 1e-4f, "the prints lie on the bed's level soil");
        }

        [Test]
        public void GateAndHedgesFillTheSixMetreGapEastOfPipsHouse()
        {
            float west = Case01Art.HedgeXs[0] - Case01Art.HedgeLength * 0.5f;
            float east = Case01Art.HedgeXs[1] + Case01Art.HedgeLength * 0.5f;
            Assert.AreEqual(Case01Art.GateX - EnvironmentLayout.HedgeLength * 0.5f, west, 1e-3f);
            Assert.AreEqual(Case01Art.GateX + EnvironmentLayout.HedgeLength * 0.5f, east, 1e-3f);
            Assert.AreEqual(Case01Art.HedgeXs[0] + Case01Art.HedgeLength * 0.5f, Case01Art.GateX - Case01Art.GateWidth * 0.5f, 1e-3f);
            Assert.AreEqual(-EnvironmentLayout.HedgeLineZ, Case01Art.GateZ, 1e-4f, "in the heart's south hedge line");
            Assert.Greater(Case01Art.GateX - Case01Art.GateOpening * 0.5f, PipHouseArt.HalfWidth, "east of the house wall");
        }

        [Test]
        public void BedSitsInThePassageClearOfTheOpenGate()
        {
            // yaw 90: the bed's width runs along z, its depth along x
            float bedNorth = Case01Art.BedZ + Case01Art.BedWidth * 0.5f;
            float leafReach = Case01Art.GateOpening * (float)Math.Sin(Math.Abs(Case01Art.GateOpenDegrees) * Math.PI / 180.0);
            Assert.Less(bedNorth, Case01Art.GateZ - leafReach, "the open leaf swings clear of the bed's edging");
            Assert.Less(bedNorth, BackyardsLayout.HeartNorthZ - BackyardsLayout.Inset - 0.2f, "wholly past the east yard's north fence");
            Assert.GreaterOrEqual(Case01Art.BedX - Case01Art.BedDepth * 0.5f, PipHouseArt.HalfWidth, "outside the house wall");
            Assert.Less(Math.Abs(Case01Art.PrintsX - Case01Art.BedX), Case01Art.BedDepth * 0.5f - 0.1f, "prints inside the bed");
            Assert.Less(Math.Abs(Case01Art.PrintsZ - Case01Art.BedZ), Case01Art.BedWidth * 0.5f - Case01Art.PrintStep - 0.1f, "the trail inside the bed");
        }

        [Test]
        public void WindowCardSitsOnTheOwlHousesRoundWindow()
        {
            Assert.AreEqual(EnvironmentLayout.HouseX, Case01Art.WindowCardX);
            Assert.AreEqual(EnvironmentLayout.HouseZ - 2f, Case01Art.WindowCardZ, 1e-4f, "the house's front wall plane");
            Assert.Greater(Case01Art.WindowHatDuck, Case01Art.WindowSillTop, "ducked, the hat is under the sill");
        }
    }
}
