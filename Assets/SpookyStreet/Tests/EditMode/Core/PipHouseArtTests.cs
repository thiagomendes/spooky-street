using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.Keepsakes;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// Pip's family house behind the arrival porch (<see cref="PipHouseArt"/>): it stands behind the shipped porch kit and
    /// continues it (deck, rails) to the front door, it closes the south edge where the middle hedge module was, it faces
    /// the plaza, and it stays out of every camera the opening, the seed and the street-remembers cutscenes use and out
    /// of the play camera's view behind Pip on her porch (the opening's composition and its round attic window are
    /// unchanged).
    /// </summary>
    public class PipHouseArtTests
    {
        /// <summary>The widest phone screen the game frames for (19.5:9 and a little more).</summary>
        private const float WidestAspect = 2.2f;

        private static IEnumerable<Placement> Kit(string model) => EnvironmentLayout.Street.Where(p => p.Model == model);

        [Test]
        public void TheHouseStandsBehindThePorchAndContinuesItToTheDoor()
        {
            var house = PipHouseArt.Placement;
            Assert.AreEqual(PipHouseArt.House, house.Model);
            Assert.AreEqual(180f, house.Yaw, "its front (model -Z) faces the plaza (+Z)");
            Assert.AreEqual(PipHouseArt.Z, house.Z, 1e-4f);
            Assert.AreEqual(PipHouseArt.X, house.X, 1e-4f);
            Assert.AreEqual(1, EnvironmentLayout.PipHome.Length);
            Assert.AreEqual(PipHouseArt.House, EnvironmentLayout.PipHome[0].Model);

            // The kit deck (two 2 m floors at z -13, turned to the plaza) ends where the house's deck begins.
            var floors = Kit(EnvironmentLayout.KitFloor).ToList();
            Assert.AreEqual(2, floors.Count);
            foreach (var f in floors)
            {
                Assert.AreEqual(PipHouseArt.DeckFrontZ, f.Z - 2f, 1e-4f, "the kit deck's back edge");
            }

            Assert.AreEqual(KeepsakePorch.DeckMinZ, PipHouseArt.DeckFrontZ, 1e-4f);
            Assert.AreEqual(KeepsakePorch.DeckMaxX, PipHouseArt.DeckHalfWidth, 1e-4f, "as wide as the kit deck");
            Assert.AreEqual(KeepsakePorch.DeckY, PipHouseArt.Floor, 1e-4f, "at the kit deck's height");
            foreach (var rail in Kit(EnvironmentLayout.KitRail))
            {
                Assert.AreEqual(PipHouseArt.RailX, Math.Abs(rail.X), 1e-4f, "the rails run on along the kit's lines");
            }

            // The front door is behind the block's south wall, the porch roof in front of it, both behind the deck's start.
            Assert.Less(PipHouseArt.FrontZ, -CollisionRules.WallInnerHalfZ, "the front wall stands just outside the block");
            Assert.Greater(PipHouseArt.FrontZ, -CollisionRules.WallInnerHalfZ - 0.5f, "and the door is right at Pip's reach");
            Assert.Less(PipHouseArt.PorchRoofFrontZ, PipHouseArt.DeckFrontZ - 1f);
            Assert.Less(PipHouseArt.PostZ, PipHouseArt.PorchRoofFrontZ, "the posts stand under the porch roof's edge");
            Assert.That(PipHouseArt.RidgeY, Is.InRange(6f, 7f), "a cottage: one storey under a big roof");

            // The treat spot and the bell stay in front of the porch, far from the house (living-street §4, the slice).
            Assert.Greater(LivingStreetLayout.PorchStandZ, PipHouseArt.DeckFrontZ + 3f);
            Assert.IsFalse(PipHouseArt.Contains(LivingStreetLayout.PorchStandX, 1f, LivingStreetLayout.PorchStandZ, 1f));
        }

        [Test]
        public void TheSouthHedgeOpensOnlyWhereTheHouseClosesIt()
        {
            foreach (var hedge in EnvironmentLayout.BoundaryHedges)
            {
                if (Math.Abs(hedge.Z + EnvironmentLayout.HedgeLineZ) < 1e-3f)
                {
                    Assert.GreaterOrEqual(Math.Abs(hedge.X) - EnvironmentLayout.HedgeLength * 0.5f, EnvironmentLayout.SouthGapHalfX - 1e-3f,
                        $"a south hedge at x = {hedge.X} stands where Pip's house is");
                }
            }

            // From the rail to the next hedge module, the planted bed fills the gap, from the hedges' front to the wall.
            Assert.LessOrEqual(PipHouseArt.BedInnerX - PipHouseArt.RailX, 0.12f, "the bed meets the rail");
            Assert.GreaterOrEqual(PipHouseArt.BedOuterX, EnvironmentLayout.SouthGapHalfX - 0.05f, "the bed meets the hedge module");
            Assert.GreaterOrEqual(PipHouseArt.BedFrontZ, -EnvironmentLayout.HedgeLineZ + EnvironmentLayout.HedgeDepth * 0.5f - 0.1f,
                "the bed comes as far forward as the hedges");
            Assert.LessOrEqual(PipHouseArt.HalfWidth, EnvironmentLayout.HedgeLength * 1.5f, "the house stays behind the next modules");
        }

        private static IEnumerable<(string, StagePoint)> Eyes(Cutscene cutscene) => Eyes(cutscene.Id, cutscene.Beats);

        private static IEnumerable<(string, StagePoint)> Eyes(string id, IEnumerable<CutsceneBeat> beats)
        {
            foreach (var beat in beats)
            {
                var shot = beat.Shot;
                if (shot == null || !string.IsNullOrEmpty(shot.Anchor))
                {
                    continue; // anchored shots frame the owl house's things from close by
                }

                for (int i = 0; i <= 20; i++)
                {
                    float t = i / 20f;
                    var a = shot.Start.Eye;
                    var b = shot.End.Eye;
                    yield return ($"{id}/{beat.Id} at {t:F2}",
                        new StagePoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t));
                }
            }
        }

        [Test]
        public void NoCutsceneCameraPassesThroughTheHouse()
        {
            var inside = new List<string>();
            foreach (var cutscene in new[] { C01Cutscenes.Opening, C01Cutscenes.Seed, C01Cutscenes.StreetRemembers })
            {
                foreach (var (name, eye) in Eyes(cutscene))
                {
                    if (PipHouseArt.Contains(eye.X, eye.Y, eye.Z, 0.2f))
                    {
                        inside.Add($"{name}: ({eye.X:F2}, {eye.Y:F2}, {eye.Z:F2})");
                    }

                    // Under the porch roof, a camera stays well below its valance.
                    if (Math.Abs(eye.X) < PipHouseArt.PorchRoofHalfWidth && eye.Z < PipHouseArt.PorchRoofFrontZ + 0.1f &&
                        eye.Z > PipHouseArt.FrontZ && eye.Y > PipHouseArt.ValanceBottomY - 0.15f)
                    {
                        inside.Add($"{name}: in the porch roof's valance at ({eye.X:F2}, {eye.Y:F2}, {eye.Z:F2})");
                    }
                }
            }

            Assert.IsEmpty(inside, string.Join("\n", inside));
            Assert.AreEqual(C01Cutscenes.PorchSettleFrom.Z, C01Cutscenes.Opening.Beats.Last().Shot.Start.Eye.Z, 1e-4f);
            Assert.AreEqual(C01Cutscenes.PorchSettleFrom.Z, C01Cutscenes.StreetRemembers.Beats.Last().Shot.Start.Eye.Z, 1e-4f);
        }

        [Test]
        public void TheOpeningsCraneShotPassesOverTheRoof()
        {
            var town = C01Cutscenes.Opening.Beats[0];
            Assert.AreEqual("town", town.Id);
            foreach (var (name, eye) in Eyes("opening", new[] { town }))
            {
                float roof = PipHouseArt.RoofY(eye.Z);
                Assert.Greater(eye.Y - roof, 0.9f, name + ": high over the roof's shingles");
                Assert.Greater(Math.Abs(eye.X - PipHouseArt.ChimneyX), 1.5f, name + ": clear of the chimney");
            }
        }

        [Test]
        public void ThePlayCameraBehindPipOnHerPorchSeesNoneOfTheHouse()
        {
            var view = C01Cutscenes.PorchPlayView;
            var eye = view.Eye;
            Assert.IsFalse(PipHouseArt.Contains(eye.X, eye.Y, eye.Z, 0.3f), "the play camera is in front of the house");
            double pitch = Math.Atan2(eye.Y - view.Aim.Y, view.Aim.Z - eye.Z) * 180.0 / Math.PI; // looking down, degrees
            double halfV = view.Fov * 0.5;
            double halfH = Math.Atan(Math.Tan(halfV * Math.PI / 180.0) * WidestAspect) * 180.0 / Math.PI;

            // The porch roof's front edge and its valance pass over the top of the picture, the posts beside it.
            double valance = Math.Atan2(PipHouseArt.ValanceBottomY - eye.Y, PipHouseArt.PorchRoofFrontZ - eye.Z) * 180.0 / Math.PI;
            Assert.Greater(PipHouseArt.PorchRoofFrontZ, eye.Z, "the porch roof's edge is ahead of the camera, overhead");
            Assert.Greater(valance + pitch, halfV + 3.0, "the valance stays above the top of the picture");
            foreach (float side in new[] { -1f, 1f })
            {
                double post = Math.Atan2(Math.Abs(side * PipHouseArt.RailX - eye.X) - 0.1, PipHouseArt.PostZ - eye.Z) * 180.0 / Math.PI;
                Assert.Greater(post, halfH + 3.0, "the porch posts stay out of the picture's sides");
            }

            // And the boom from Pip's pivot to the camera stays clear of everything the house brings (no shortened boom).
            var pivot = new StagePoint(0f, C01Cutscenes.PorchSpawn.Y + 0.95f + 0.35f, C01Cutscenes.PorchSpawn.Z);
            for (int i = 0; i <= 20; i++)
            {
                float t = i / 20f;
                float x = pivot.X + (eye.X - pivot.X) * t;
                float y = pivot.Y + (eye.Y - pivot.Y) * t;
                float z = pivot.Z + (eye.Z - pivot.Z) * t;
                Assert.IsFalse(PipHouseArt.Contains(x, y, z, 0.2f), $"the boom meets the house at t = {t:F2}");
                if (z < PipHouseArt.PorchRoofFrontZ)
                {
                    Assert.Less(y + 0.2f, PipHouseArt.ValanceBottomY, "the boom passes under the valance");
                }
            }
        }

        [Test]
        public void ItsLitPartsStayUnderTheAtticWindow()
        {
            Assert.Less(GlowLevels.IntensityFor(PipHouseArt.RoomGlow), GlowLevels.AtticWindow * 0.5f);
            Assert.Less(GlowLevels.IntensityFor(PipHouseArt.FaceGlow), GlowLevels.AtticWindow * 0.5f);
        }
    }
}
