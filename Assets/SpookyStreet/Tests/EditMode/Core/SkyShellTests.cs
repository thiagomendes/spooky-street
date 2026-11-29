using System;
using System.Collections.Generic;
using NUnit.Framework;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.World;

namespace SpookyStreet.Tests.Core
{
    /// <summary>
    /// The closed sky (docs/living-street-green.md §1): the shipped dome merged with the Green's east bulge. The dome keeps
    /// every triangle outside the east cap exactly, the arrival view and the heart's views north meet only those, every
    /// triangle faces the inside, the Green, its gate and Hollow Park's hill sit inside the sky with no hole from any
    /// camera, the paint runs across the seam, and the owl house interior stays outside.
    /// </summary>
    public class SkyShellTests
    {
        private static readonly SkyShellMesh Shell = SkyShell.Build();

        private const float Cx = SkyModel.DomeCentreX;
        private const float Cy = SkyModel.DomeCentreY;
        private const float Cz = SkyModel.DomeCentreZ;

        [Test]
        public void TheDomeKeepsEveryTriangleOutsideTheEastCapExactly()
        {
            SkyShell.DomeGrid(out var x, out var y, out var z, out var u, out var v, out var tris);
            Assert.AreEqual(tris.Length / 3, Shell.DomeKept + Shell.DomeCut, "every dome triangle is kept, cut or dropped");
            for (int i = 0; i < x.Length; i++)
            {
                Assert.AreEqual(x[i], Shell.X[i], 0f, "the dome's grid comes first, unchanged");
                Assert.AreEqual(y[i], Shell.Y[i], 0f);
                Assert.AreEqual(z[i], Shell.Z[i], 0f);
                Assert.AreEqual(u[i], Shell.U[i], 0f);
                Assert.AreEqual(v[i], Shell.V[i], 0f);
            }

            // The kept triangles are the grid's own, in order; the cut ones all reach into the east cap.
            double cap = SkyModel.BulgeCapDegrees;
            Assert.Less(cap, 26.0, "the cap toward the east stays small");
            int kept = 0;
            int outside = 0;
            for (int t = 0; t < tris.Length; t += 3)
            {
                bool far = true;
                for (int k = 0; k < 3; k++)
                {
                    far &= AngleFromBulge(x[tris[t + k]], y[tris[t + k]], z[tris[t + k]]) > cap + 9.0;
                }

                if (far)
                {
                    outside++;
                }

                bool whole = kept * 3 + 2 < Shell.Triangles.Length && Shell.FromDome[kept] &&
                             Shell.Triangles[kept * 3] == tris[t] && Shell.Triangles[kept * 3 + 1] == tris[t + 1] &&
                             Shell.Triangles[kept * 3 + 2] == tris[t + 2];
                if (whole)
                {
                    kept++;
                }
                else
                {
                    Assert.IsFalse(far, $"dome triangle {t / 3} is far from the east cap but was cut");
                }
            }

            Assert.AreEqual(Shell.DomeKept, kept, "the dome's kept triangles keep their order");
            Assert.Greater(Shell.DomeKept, outside - 1, "every triangle clear of the cap is kept");
            Assert.Greater(Shell.DomeKept, tris.Length / 3 * 0.85, "most of the dome is untouched");
            TestContext.WriteLine($"dome kept {Shell.DomeKept}, cut {Shell.DomeCut}; bulge {Shell.BulgeKept}; " +
                                  $"{Shell.TriangleCount} triangles, {Shell.VertexCount} vertices; cap {cap:F1} deg");
        }

        [Test]
        public void TheArrivalViewAndTheHeartsViewsNorthMeetOnlyTheDomesOwnTriangles()
        {
            SkyShell.DomeGrid(out _, out _, out _, out _, out _, out var tris);
            var whole = new HashSet<int>();
            for (int t = 0; t < Shell.DomeKept; t++)
            {
                whole.Add(t);
            }

            // The arrival view (MagicSky.ReferenceView), the opening's porch and the plaza looking at the owl house, Bea's corner
            // and Vale's bench, swept 42 degrees either side of north: the opening's widest shot (C01Cutscenes, 42 degrees from
            // (1.2, 7.4, -21.5) toward the owl house) reaches 37.5 degrees east, the arrival frame 40.5. Turned further east, a
            // view from the heart meets the softly re-painted rim of the cut from about 43 degrees on: views east see the Green.
            var eyes = new[] { (0f, 1.7f, -13f), (-0.4f, 1.65f, -15f), (0f, 2.2f, -2f), (-7.2f, 1.6f, -1.3f), (8f, 1.5f, 0f), (-13f, 9f, 0f) };
            foreach (var (ex, ey, ez) in eyes)
            {
                for (float azimuth = -42f; azimuth <= 42f; azimuth += 2f)
                {
                    // From 3 degrees up: under that, the street's houses, hedges and trees fill every view from the heart.
                    for (float elevation = 3f; elevation <= 80f; elevation += 4f)
                    {
                        Direction(azimuth, elevation, out float dx, out float dy, out float dz);
                        Assert.IsTrue(Cast(ex, ey, ez, dx, dy, dz, out int hit, out float far), $"a ray from ({ex}, {ey}, {ez}) at {azimuth}/{elevation} meets the sky");
                        Assert.IsTrue(whole.Contains(hit), $"from ({ex}, {ey}, {ez}) at azimuth {azimuth}, elevation {elevation} the sky is the dome's own (hit {hit} at {far:F1} m)");
                        for (int k = 0; k < 3; k++)
                        {
                            Assert.AreEqual(0f, Shell.W[Shell.Triangles[hit * 3 + k]], 0f,
                                $"from ({ex}, {ey}, {ez}) at {azimuth}/{elevation} the dome keeps its own paint (no view-direction blend)");
                        }
                    }
                }
            }
        }

        [Test]
        public void EveryTriangleFacesTheInsideOfTheSky()
        {
            int faced = 0;
            for (int t = 0; t < Shell.Triangles.Length; t += 3)
            {
                Normal(t, out float nx, out float ny, out float nz, out float area, out float mx, out float my, out float mz);
                if (area < 1e-4f)
                {
                    continue; // a pole sliver
                }

                Assert.IsTrue(SkyModel.InsideSky(Cx + mx + nx * 0.5f, Cy + my + ny * 0.5f, Cz + mz + nz * 0.5f),
                    $"triangle {t / 3} ({(Shell.FromDome[t / 3] ? "dome" : "bulge")}) faces out of the sky");
                faced++;
            }

            Assert.Greater(faced, 2500);
        }

        [Test]
        public void TheGreenItsGateAndHollowParkSitInsideTheSkyWithNoHoleFromAnyCamera()
        {
            // Every place a camera can be on the Green (4 m behind Pip, up to 4.5 m) is inside the sky, and so is the scenery.
            for (float x = 42f; x <= 68f; x += 1f)
            {
                for (float z = -14f; z <= 18f; z += 1f)
                {
                    foreach (float y in new[] { 0.3f, 2.5f, 4.5f, 7f })
                    {
                        Assert.IsTrue(SkyModel.InsideSky(x, y, z), $"({x}, {y}, {z}) is inside the sky");
                    }
                }
            }

            // From the Green's eyes every ray above the horizon meets the sky, more than 7 m away (the east lane's south-east corner
            // already had the dome 8 m from a raised camera), on its outer surface.
            var eyes = new[] { (48f, 1.6f, 0f), (55f, 2.2f, 1f), (62f, 1.6f, -1f), (63.5f, 3.5f, 12f), (47f, 4.5f, -9.5f), (40f, 2f, -4f), (24f, 1.8f, -1f) };
            foreach (var (ex, ey, ez) in eyes)
            {
                for (float azimuth = 0f; azimuth < 360f; azimuth += 6f)
                {
                    for (float elevation = -1f; elevation <= 85f; elevation += 6f)
                    {
                        Direction(azimuth, elevation, out float dx, out float dy, out float dz);
                        Assert.IsTrue(Cast(ex, ey, ez, dx, dy, dz, out _, out float distance),
                            $"no hole in the sky from ({ex}, {ey}, {ez}) at {azimuth}/{elevation}");
                        Assert.Greater(distance, 7f, $"the sky stands well away from ({ex}, {ey}, {ez}) at {azimuth}/{elevation}");
                        float px = ex + dx * distance, py = ey + dy * distance, pz = ez + dz * distance;
                        float toDome = Math.Abs(Length(px - Cx, py - Cy, pz - Cz) - SkyModel.DomeRadius);
                        float toBulge = Math.Abs(Length(px - SkyModel.BulgeCentreX, py - SkyModel.BulgeCentreY, pz - SkyModel.BulgeCentreZ) -
                                                 SkyModel.BulgeRadius);
                        Assert.Less(Math.Min(toDome, toBulge), 0.8f, "the ray ends on the sky's surface");
                    }
                }
            }
        }

        [Test]
        public void ThePaintRunsAcrossTheSeam()
        {
            float worst = 0f;
            for (int i = 0; i < Shell.VertexCount; i++)
            {
                if (Length(Shell.X[i], 0f, Shell.Z[i]) < 1.5f ||
                    Length(Shell.X[i] - SkyShell.BulgeLocalX, 0f, Shell.Z[i] - SkyShell.BulgeLocalZ) < 1.5f)
                {
                    continue; // at a pole the azimuth (and so U) is anyone's: the pole's triangles are slivers
                }

                SkyModel.PaintUv(Shell.X[i], Shell.Y[i], Shell.Z[i], out float u, out float v);
                float du = Math.Abs(u - Shell.U[i]);
                if (Shell.U[i] > 2.99f && u < 0.01f)
                {
                    du = 0f; // the dome grid's wrap column (u 3 is u 0)
                }

                float dv = Math.Abs(v - Shell.V[i]);
                worst = Math.Max(worst, Math.Max(du, dv));
            }

            // Within a few texels of the 1024 x 512 paint everywhere: the seam's cut points ride the dome's chords.
            Assert.Less(worst, 0.012f, "the paint coordinates follow the position on both sides of the seam");
            TestContext.WriteLine($"largest paint offset {worst:F4}");
        }

        [Test]
        public void TheBulgeAndTheCutsRimArePaintedByTheViewDirectionAndTheRestOfTheDomeIsNot()
        {
            int blended = 0;
            for (int i = 0; i < Shell.VertexCount; i++)
            {
                float w = Shell.W[i];
                Assert.That(w, Is.InRange(0f, 1f));
                bool onBulge = Math.Abs(Length(Shell.X[i] - SkyShell.BulgeLocalX, Shell.Y[i] - SkyShell.BulgeLocalY,
                    Shell.Z[i] - SkyShell.BulgeLocalZ) - SkyModel.BulgeRadius) < 0.05f;
                bool nearBulge = Length(Shell.X[i] - SkyShell.BulgeLocalX, Shell.Y[i] - SkyShell.BulgeLocalY,
                    Shell.Z[i] - SkyShell.BulgeLocalZ) < SkyModel.BulgeRadius + 0.05f;
                if (onBulge || nearBulge)
                {
                    Assert.Greater(w, 0.99f, $"vertex {i} on the bulge or the seam follows the view direction");
                }

                double angle = AngleFromBulge(Shell.X[i], Shell.Y[i], Shell.Z[i]);
                if (angle > SkyModel.BulgeCapDegrees + 1.0 + SkyShell.RampDegrees + 0.01)
                {
                    Assert.AreEqual(0f, w, 0f, $"dome vertex {i} ({angle:F1} deg from the bulge) keeps its own paint");
                }

                blended += w > 0f ? 1 : 0;
            }

            Assert.Less(blended, Shell.VertexCount * 0.6f);
        }

        [Test]
        public void TheOwlHouseInteriorAndTheWestLaneStayOutsideTheBulge()
        {
            for (float x = CaseRouteLayout.InnerMinX - 2f; x <= CaseRouteLayout.InnerMaxX + 2f; x += 0.5f)
            {
                for (float z = CaseRouteLayout.InnerMinZ - 2f; z <= CaseRouteLayout.InnerMaxZ + 2f; z += 0.5f)
                {
                    for (float y = -1f; y < 12f; y += 1f)
                    {
                        Assert.IsFalse(SkyModel.InsideBulge(x, y, z), $"the interior at ({x}, {y}, {z}) is beyond the bulge");
                    }
                }
            }

            // The bulge reaches no further west than the east lane's last houses, and no further north than z 31.
            Assert.Greater(SkyModel.BulgeCentreX - SkyModel.BulgeRadius, 36f);
            Assert.Less(SkyModel.BulgeCentreZ + SkyModel.BulgeRadius, 31f);
            Assert.Less(SkyModel.BulgeCentreZ + SkyModel.BulgeRadius, CaseRouteLayout.InnerMinZ - 20f);
        }

        // --- helpers --------------------------------------------------------------------------------------

        private static double AngleFromBulge(float lx, float ly, float lz)
        {
            float bx = SkyShell.BulgeLocalX, by = SkyShell.BulgeLocalY, bz = SkyShell.BulgeLocalZ;
            double dot = (lx * bx + ly * by + lz * bz) / (Length(lx, ly, lz) * Length(bx, by, bz));
            return Math.Acos(Math.Max(-1.0, Math.Min(1.0, dot))) * 180.0 / Math.PI;
        }

        private static float Length(float x, float y, float z) => (float)Math.Sqrt(x * x + y * y + z * z);

        /// <summary>A unit direction at azimuth (0 north, clockwise) and elevation, degrees.</summary>
        private static void Direction(float azimuth, float elevation, out float x, out float y, out float z)
        {
            double a = azimuth * Math.PI / 180.0, e = elevation * Math.PI / 180.0;
            x = (float)(Math.Sin(a) * Math.Cos(e));
            y = (float)Math.Sin(e);
            z = (float)(Math.Cos(a) * Math.Cos(e));
        }

        private static void Normal(int t, out float nx, out float ny, out float nz, out float area, out float mx, out float my, out float mz)
        {
            int a = Shell.Triangles[t], b = Shell.Triangles[t + 1], c = Shell.Triangles[t + 2];
            float ux = Shell.X[b] - Shell.X[a], uy = Shell.Y[b] - Shell.Y[a], uz = Shell.Z[b] - Shell.Z[a];
            float vx = Shell.X[c] - Shell.X[a], vy = Shell.Y[c] - Shell.Y[a], vz = Shell.Z[c] - Shell.Z[a];
            nx = uy * vz - uz * vy;
            ny = uz * vx - ux * vz;
            nz = ux * vy - uy * vx;
            float n = Length(nx, ny, nz);
            area = n * 0.5f;
            if (n > 0f)
            {
                nx /= n;
                ny /= n;
                nz /= n;
            }

            mx = (Shell.X[a] + Shell.X[b] + Shell.X[c]) / 3f;
            my = (Shell.Y[a] + Shell.Y[b] + Shell.Y[c]) / 3f;
            mz = (Shell.Z[a] + Shell.Z[b] + Shell.Z[c]) / 3f;
        }

        /// <summary>
        /// The nearest front-facing triangle a ray from the world point (ex, ey, ez) meets (the dome draws with back faces
        /// culled; it is opaque and writes depth, so the nearest front face is what the camera sees).
        /// </summary>
        private static bool Cast(float ex, float ey, float ez, float dx, float dy, float dz, out int hit, out float distance)
        {
            float ox = ex - Cx, oy = ey - Cy, oz = ez - Cz;
            hit = -1;
            distance = float.MaxValue;
            for (int t = 0; t < Shell.Triangles.Length; t += 3)
            {
                int a = Shell.Triangles[t], b = Shell.Triangles[t + 1], c = Shell.Triangles[t + 2];
                float e1x = Shell.X[b] - Shell.X[a], e1y = Shell.Y[b] - Shell.Y[a], e1z = Shell.Z[b] - Shell.Z[a];
                float e2x = Shell.X[c] - Shell.X[a], e2y = Shell.Y[c] - Shell.Y[a], e2z = Shell.Z[c] - Shell.Z[a];
                float px = dy * e2z - dz * e2y, py = dz * e2x - dx * e2z, pz = dx * e2y - dy * e2x;
                float det = e1x * px + e1y * py + e1z * pz;
                // Front faces only: the triangle's normal (e1 x e2) points against the ray (det = -ray . normal > 0).
                if (det < 1e-7f)
                {
                    continue;
                }

                float inv = 1f / det;
                float sx = ox - Shell.X[a], sy = oy - Shell.Y[a], sz = oz - Shell.Z[a];
                float u = (sx * px + sy * py + sz * pz) * inv;
                if (u < -1e-5f || u > 1f + 1e-5f)
                {
                    continue;
                }

                float qx = sy * e1z - sz * e1y, qy = sz * e1x - sx * e1z, qz = sx * e1y - sy * e1x;
                float v = (dx * qx + dy * qy + dz * qz) * inv;
                if (v < -1e-5f || u + v > 1f + 1e-5f)
                {
                    continue;
                }

                float d = (e2x * qx + e2y * qy + e2z * qz) * inv;
                if (d > 0.01f && d < distance)
                {
                    distance = d;
                    hit = t / 3;
                }
            }

            return hit >= 0;
        }
    }
}
