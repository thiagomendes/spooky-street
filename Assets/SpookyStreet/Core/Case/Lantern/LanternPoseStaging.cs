using System;
using SpookyStreet.Core.World;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// Where case 01's poses (<see cref="Case01PoseArt"/>) are played in the world: who stands where, facing which way,
    /// so the clip's hands and boots meet the props (docs/case01-lantern-poses.md). Yaw is in degrees about +Y, 0 facing
    /// +Z; "left" is a figure's own left. Pure geometry, so it is checked in seconds.
    /// <para>D26: nothing here concludes anything. Pip's boot is set beside a print and the child compares them.</para>
    /// </summary>
    public static class LanternPoseStaging
    {
        /// <summary>The middle of Pip's boot print lies this far ahead of her planted left ankle (the <c>Foot_L</c> head
        /// sits over the back third of her 0.203 m sole).</summary>
        public const float BootAheadOfAnkle = 0.035f;

        /// <summary>June's own window (the round-topped dormer in the loft's west wall, sill at the floor): the bat lantern
        /// hangs just inside its head, where <see cref="Case01PoseArt.HangLantern"/>'s hook is.</summary>
        public static readonly StagePoint JuneWindowHook = new StagePoint(CaseRouteLayout.InnerWindowX + 0.02f,
            CaseRouteLayout.SillY + Case01PoseArt.HangHookHeight, CaseRouteLayout.InnerWindowZ);

        /// <summary>June faces her window (west) while she hangs it.</summary>
        public const float JuneWindowYaw = 270f;

        /// <summary>
        /// The same window seen from the street: the owl house's west wall (sill 2.5 m, apex 1.45 m over it). From the
        /// stamp on, the bat lantern June hung shows here, hanging from the window's head just out from the glass so the
        /// lane sees it (the loft itself is a separate place up the lane, D24.1).
        /// </summary>
        public static readonly StagePoint JuneWindowOutsideHook = new StagePoint(CaseRouteLayout.ExteriorWindowX - JuneWindowOutsideReach,
            CaseRouteLayout.ExteriorSillY + Case01PoseArt.HangHookHeight, CaseRouteLayout.ExteriorWindowZ);

        /// <summary>How far out from the west wall's face the street's bat lantern hangs.</summary>
        public const float JuneWindowOutsideReach = 0.16f;

        /// <summary>A point <paramref name="forward"/> ahead of, <paramref name="left"/> to the left of and
        /// <paramref name="height"/> above <paramref name="root"/> turned <paramref name="yaw"/>.</summary>
        public static StagePoint Offset(StagePoint root, float yaw, float forward, float left, float height)
        {
            double r = yaw * Math.PI / 180.0;
            float s = (float)Math.Sin(r);
            float c = (float)Math.Cos(r);
            // forward (sin, cos); left (-cos, sin)
            return new StagePoint(root.X + forward * s - left * c, root.Y + height, root.Z + forward * c + left * s);
        }

        /// <summary>Pip for Measure: she stands so the pointy prints at <paramref name="prints"/> (turned
        /// <paramref name="printsYaw"/>) lie where the clip expects them, the middle print beside her planted boot.</summary>
        public static CastSpot MeasureStand(StagePoint prints, float printsYaw)
        {
            float yaw = Normalize(printsYaw - Case01PoseArt.MeasurePrintsYaw);
            var p = Offset(prints, yaw, -Case01PoseArt.MeasurePrintsForward, -Case01PoseArt.MeasurePrintsLeft, 0f);
            return new CastSpot(p.X, prints.Y, p.Z, yaw);
        }

        /// <summary>The middle of her boot print, on the ground under her planted boot (after Measure it stays).</summary>
        public static StagePoint MeasureBoot(CastSpot pip) =>
            Offset(pip.Position, pip.FacingYaw, Case01PoseArt.MeasureAnkleForward + BootAheadOfAnkle, Case01PoseArt.MeasureAnkleLeft, 0f);

        /// <summary>Pip for FoldLantern at the lantern table (origin <paramref name="table"/> on the floor, turned
        /// <paramref name="tableYaw"/>, its front toward the model's -Z): in front of it, facing it.</summary>
        public static CastSpot FoldStand(StagePoint table, float tableYaw)
        {
            float yaw = Normalize(tableYaw);
            var p = Offset(table, yaw, -Case01PoseArt.FoldTableForward, 0f, 0f);
            return new CastSpot(p.X, table.Y, p.Z, yaw);
        }

        /// <summary>Where the finished bat lantern lies on the table top after FoldLantern.</summary>
        public static StagePoint FoldLaid(CastSpot pip) =>
            Offset(pip.Position, pip.FacingYaw, Case01PoseArt.FoldLaidForward, Case01PoseArt.FoldLaidLeft, Case01PoseArt.FoldTableTop);

        /// <summary>June for HangLantern: she stands so the clip's hook point is <paramref name="hook"/>.</summary>
        public static CastSpot HangStand(StagePoint hook, float yaw)
        {
            var p = Offset(hook, yaw, -Case01PoseArt.HangHookForward, -Case01PoseArt.HangHookLeft, -Case01PoseArt.HangHookHeight);
            return new CastSpot(p.X, p.Y, p.Z, Normalize(yaw));
        }

        /// <summary>The hook point of HangLantern for June standing at <paramref name="june"/>.</summary>
        public static StagePoint HangHook(CastSpot june) =>
            Offset(june.Position, june.FacingYaw, Case01PoseArt.HangHookForward, Case01PoseArt.HangHookLeft, Case01PoseArt.HangHookHeight);

        /// <summary>Aunt Kit for PinBadge: behind Pip and a little to her right, facing the way she faces.</summary>
        public static CastSpot KitPin(CastSpot pip)
        {
            var p = Offset(pip.Position, pip.FacingYaw, -Case01PoseArt.KitBehindPip, -Case01PoseArt.KitRightOfPip, 0f);
            return new CastSpot(p.X, p.Y, p.Z, Normalize(pip.FacingYaw));
        }

        private static float Normalize(float yaw)
        {
            float y = yaw % 360f;
            return y < 0f ? y + 360f : y;
        }
    }
}
