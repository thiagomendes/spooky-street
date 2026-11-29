using System;
using System.Collections.Generic;

namespace SpookyStreet.Core.World
{
    /// <summary>The closed sky surface as plain arrays (dome-local metres: relative to the dome's centre).</summary>
    public sealed class SkyShellMesh
    {
        internal SkyShellMesh(List<float> x, List<float> y, List<float> z, List<float> u, List<float> v, List<float> w,
            List<int> triangles, List<bool> fromDome, int domeKept, int domeCut, int bulgeKept)
        {
            W = w.ToArray();
            X = x.ToArray();
            Y = y.ToArray();
            Z = z.ToArray();
            U = u.ToArray();
            V = v.ToArray();
            Triangles = triangles.ToArray();
            FromDome = fromDome.ToArray();
            DomeKept = domeKept;
            DomeCut = domeCut;
            BulgeKept = bulgeKept;
        }

        public float[] X { get; }
        public float[] Y { get; }
        public float[] Z { get; }

        /// <summary>The sky paint's coordinates (<see cref="SkyModel.PaintUv"/>; on the dome, its grid's).</summary>
        public float[] U { get; }

        public float[] V { get; }

        /// <summary>
        /// How much the paint follows the view direction instead of <see cref="U"/>, <see cref="V"/> (0 on the dome away from
        /// the bulge, 1 on the bulge and the seam; <see cref="SkyShell.ViewPaint"/>).
        /// </summary>
        public float[] W { get; }

        /// <summary>Three vertex indexes per triangle, wound to face the inside of the sky.</summary>
        public int[] Triangles { get; }

        /// <summary>Per triangle: true when it is (a part of) one of the dome's triangles, false for the bulge's.</summary>
        public bool[] FromDome { get; }

        /// <summary>Dome triangles kept whole, exactly as <see cref="SkyShell.DomeGrid"/> builds them.</summary>
        public int DomeKept { get; }

        /// <summary>Dome triangles cut by the bulge (a part kept) or dropped.</summary>
        public int DomeCut { get; }

        public int BulgeKept { get; }

        public int VertexCount => X.Length;

        public int TriangleCount => Triangles.Length / 3;
    }

    /// <summary>
    /// The sky dome and the Green's east bulge merged into one closed, inward-facing surface (docs/living-street-green.md
    /// §1). The dome is the shipped grid (48 segments, 16 rings from <see cref="SkyModel.DomeBottomDegrees"/> to the
    /// zenith); its triangles clear of the bulge are kept exactly as they were, the ones the bulge reaches are clipped to
    /// what lies outside it, and the bulge's own grid keeps only what lies outside the dome. Each side is clipped a little
    /// short of the other's sphere (<see cref="SeamOverlap"/>), so the two meet with a thin overlap and never a crack. Every
    /// vertex carries the paint's coordinates as a function of its position (<see cref="SkyModel.PaintUv"/>) and a weight
    /// (<see cref="ViewPaint"/>): the bulge and a narrow ramp of the dome round the cut are painted by the view direction, so
    /// no viewer sees an edge where the near dome meets the far bulge. Pure: GreyboxBuilder turns it into the dome's mesh,
    /// Core tests prove it.
    /// </summary>
    public static class SkyShell
    {
        public const int Segments = 48;
        public const int Rings = 16;

        /// <summary>The bulge's lowest ring (its rim is under the ground, like the dome's).</summary>
        public const float BulgeBottomDegrees = -10f;

        /// <summary>Each side keeps this much (metres) past the other's sphere, closing the seam.</summary>
        public const float SeamOverlap = 0.35f;

        private const float HalfPi = (float)(Math.PI * 0.5);

        /// <summary>The bulge's centre in dome-local metres.</summary>
        public static float BulgeLocalX => SkyModel.BulgeCentreX - SkyModel.DomeCentreX;

        public static float BulgeLocalY => SkyModel.BulgeCentreY - SkyModel.DomeCentreY;

        public static float BulgeLocalZ => SkyModel.BulgeCentreZ - SkyModel.DomeCentreZ;

        /// <summary>
        /// The dome's own grid (what GreyboxBuilder.BuildSkyDomeMesh builds): vertex positions and paint coordinates, and the
        /// triangles wound inward.
        /// </summary>
        public static void DomeGrid(out float[] x, out float[] y, out float[] z, out float[] u, out float[] v, out int[] triangles)
        {
            Grid(0f, 0f, 0f, SkyModel.DomeRadius, SkyModel.DomeBottomDegrees, true, out x, out y, out z, out u, out v, out triangles);
        }

        /// <summary>The merged sky.</summary>
        public static SkyShellMesh Build()
        {
            var xs = new List<float>();
            var ys = new List<float>();
            var zs = new List<float>();
            var us = new List<float>();
            var vs = new List<float>();
            var ws = new List<float>();
            var tris = new List<int>();
            var fromDome = new List<bool>();
            float bx = BulgeLocalX, by = BulgeLocalY, bz = BulgeLocalZ;
            float rb = SkyModel.BulgeRadius;
            float rd = SkyModel.DomeRadius;

            DomeGrid(out var dx, out var dy, out var dz, out var du, out var dv, out var dt);
            int domeKept = 0, domeCut = 0;
            int domeBase = xs.Count;
            for (int i = 0; i < dx.Length; i++)
            {
                xs.Add(dx[i]);
                ys.Add(dy[i]);
                zs.Add(dz[i]);
                us.Add(du[i]);
                vs.Add(dv[i]);
                ws.Add(ViewPaint(dx[i], dy[i], dz[i]));
            }

            // Dome triangles: keep what lies outside the bulge (signed distance to its sphere, less the overlap).
            Func<float, float, float, float> outsideBulge = (px, py, pz) =>
                Length(px - bx, py - by, pz - bz) - (rb - SeamOverlap);
            // Whole triangles first, in the grid's order; the cut ones' kept parts after them.
            var cut = new List<int>();
            for (int t = 0; t < dt.Length; t += 3)
            {
                int a = dt[t], b = dt[t + 1], c = dt[t + 2];
                if (outsideBulge(dx[a], dy[a], dz[a]) >= 0f && outsideBulge(dx[b], dy[b], dz[b]) >= 0f &&
                    outsideBulge(dx[c], dy[c], dz[c]) >= 0f)
                {
                    tris.Add(domeBase + a);
                    tris.Add(domeBase + b);
                    tris.Add(domeBase + c);
                    fromDome.Add(true);
                    domeKept++;
                }
                else
                {
                    cut.Add(t);
                }
            }

            foreach (int t in cut)
            {
                int a = dt[t], b = dt[t + 1], c = dt[t + 2];
                domeCut++;
                Clip(xs, ys, zs, us, vs, ws, tris, fromDome, true, domeBase, a, b, c, outsideBulge(dx[a], dy[a], dz[a]),
                    outsideBulge(dx[b], dy[b], dz[b]), outsideBulge(dx[c], dy[c], dz[c]));
            }

            // The bulge: its own grid, keeping what lies outside the dome.
            Grid(bx, by, bz, rb, BulgeBottomDegrees, false, out var gx, out var gy, out var gz, out var gu, out var gv, out var gt);
            int bulgeBase = xs.Count;
            for (int i = 0; i < gx.Length; i++)
            {
                xs.Add(gx[i]);
                ys.Add(gy[i]);
                zs.Add(gz[i]);
                us.Add(gu[i]);
                vs.Add(gv[i]);
                ws.Add(1f);
            }

            int bulgeKept = 0;
            Func<float, float, float, float> outsideDome = (px, py, pz) => Length(px, py, pz) - (rd - SeamOverlap);
            for (int t = 0; t < gt.Length; t += 3)
            {
                int a = gt[t], b = gt[t + 1], c = gt[t + 2];
                float sa = outsideDome(gx[a], gy[a], gz[a]);
                float sb = outsideDome(gx[b], gy[b], gz[b]);
                float sc = outsideDome(gx[c], gy[c], gz[c]);
                if (sa < 0f && sb < 0f && sc < 0f)
                {
                    continue;
                }

                bulgeKept++;
                if (sa >= 0f && sb >= 0f && sc >= 0f)
                {
                    tris.Add(bulgeBase + a);
                    tris.Add(bulgeBase + b);
                    tris.Add(bulgeBase + c);
                    fromDome.Add(false);
                    continue;
                }

                Clip(xs, ys, zs, us, vs, ws, tris, fromDome, false, bulgeBase, a, b, c, sa, sb, sc);
            }

            return new SkyShellMesh(xs, ys, zs, us, vs, ws, tris, fromDome, domeKept, domeCut, bulgeKept);
        }

        private static float Length(float x, float y, float z) => (float)Math.Sqrt(x * x + y * y + z * z);

        /// <summary>
        /// Dome directions within this angle (seen from the dome's centre) of the bulge's direction past the cut cap's rim
        /// (<see cref="SkyModel.BulgeCapDegrees"/>) blend from the dome's own paint into the view-direction paint.
        /// </summary>
        public const float RampDegrees = 5f;

        /// <summary>
        /// How much the sky paint at a dome point (dome-local) follows the camera's view direction (SkyDome.shader): 1 on the
        /// cut cap's rim and the bulge, easing to 0 over <see cref="RampDegrees"/> outside it, 0 on the rest of the dome,
        /// whose paint is exactly as before. Painting by the view direction is a sky at infinity: it reads the same from the
        /// heart (looking through the cut toward the bulge's far side) and from the Green, so the seam never shows as an edge.
        /// </summary>
        public static float ViewPaint(float localX, float localY, float localZ)
        {
            float bx = BulgeLocalX, by = BulgeLocalY, bz = BulgeLocalZ;
            double dot = (localX * bx + localY * by + localZ * bz) / Math.Max(1e-6, Length(localX, localY, localZ) * Length(bx, by, bz));
            double angle = Math.Acos(Math.Max(-1.0, Math.Min(1.0, dot))) * 180.0 / Math.PI;
            double k = (angle - SkyModel.BulgeCapDegrees - 1.0) / RampDegrees;
            if (k <= 0.0)
            {
                return 1f;
            }

            if (k >= 1.0)
            {
                return 0f;
            }

            k = 1.0 - k;
            return (float)(k * k * (3.0 - 2.0 * k));
        }

        private static void Grid(float cx, float cy, float cz, float radius, float bottomDegrees, bool domeUv, out float[] x,
            out float[] y, out float[] z, out float[] u, out float[] v, out int[] triangles)
        {
            float bottom = bottomDegrees * (float)Math.PI / 180f;
            int count = (Segments + 1) * (Rings + 1);
            x = new float[count];
            y = new float[count];
            z = new float[count];
            u = new float[count];
            v = new float[count];
            for (int r = 0; r <= Rings; r++)
            {
                float k = r / (float)Rings;
                float elevation = bottom + (HalfPi - bottom) * k;
                float height = (float)Math.Sin(elevation) * radius;
                float ring = (float)Math.Cos(elevation) * radius;
                for (int s = 0; s <= Segments; s++)
                {
                    float f = s / (float)Segments;
                    float azimuth = f * (float)Math.PI * 2f;
                    int i = r * (Segments + 1) + s;
                    x[i] = cx + (float)Math.Sin(azimuth) * ring;
                    y[i] = cy + height;
                    z[i] = cz + (float)Math.Cos(azimuth) * ring;
                    if (domeUv)
                    {
                        // The dome grid's own mapping (GreyboxBuilder.BuildSkyDomeMesh): equal to PaintUv on the dome.
                        u[i] = f * 3f;
                        v[i] = Math.Max(0f, Math.Min(1f, (elevation - bottom * 0.25f) / HalfPi));
                    }
                    else
                    {
                        SkyModel.PaintUv(x[i], y[i], z[i], out u[i], out v[i]);
                    }
                }
            }

            triangles = new int[Segments * Rings * 6];
            int t = 0;
            for (int r = 0; r < Rings; r++)
            {
                for (int s = 0; s < Segments; s++)
                {
                    int a = r * (Segments + 1) + s;
                    int b = a + Segments + 1;
                    // Wound to face inward (the camera is inside).
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b + 1;
                }
            }
        }

        /// <summary>
        /// Keeps the part of triangle (a, b, c) whose signed distances (sa, sb, sc) are not negative: the corners are walked
        /// in order and each edge that changes side gets a new vertex where its distance crosses zero, with the position and
        /// the paint coordinates interpolated along it (as the rasteriser would). The kept polygon (three or four corners)
        /// is fanned into triangles with the original winding.
        /// </summary>
        private static void Clip(List<float> xs, List<float> ys, List<float> zs, List<float> us, List<float> vs, List<float> ws,
            List<int> tris, List<bool> fromDome, bool dome, int baseIndex, int a, int b, int c, float sa, float sb, float sc)
        {
            int[] corner = { baseIndex + a, baseIndex + b, baseIndex + c };
            float[] side = { sa, sb, sc };
            var polygon = new List<int>(4);
            for (int i = 0; i < 3; i++)
            {
                int j = (i + 1) % 3;
                int p = corner[i], q = corner[j];
                float dp = side[i], dq = side[j];
                if (dp >= 0f)
                {
                    polygon.Add(p);
                }

                if ((dp >= 0f) != (dq >= 0f))
                {
                    float t = dp / (dp - dq);
                    xs.Add(xs[p] + (xs[q] - xs[p]) * t);
                    ys.Add(ys[p] + (ys[q] - ys[p]) * t);
                    zs.Add(zs[p] + (zs[q] - zs[p]) * t);
                    us.Add(us[p] + (us[q] - us[p]) * t);
                    vs.Add(vs[p] + (vs[q] - vs[p]) * t);
                    // On the dome's side of the cut the new corner lies on the rim: it takes the rim's full view paint.
                    ws.Add(dome ? ViewPaint(xs[xs.Count - 1], ys[ys.Count - 1], zs[zs.Count - 1]) : ws[p] + (ws[q] - ws[p]) * t);
                    polygon.Add(xs.Count - 1);
                }
            }

            for (int k = 1; k + 1 < polygon.Count; k++)
            {
                tris.Add(polygon[0]);
                tris.Add(polygon[k]);
                tris.Add(polygon[k + 1]);
                fromDome.Add(dome);
            }
        }
    }
}
