using SpookyStreet.Core.World;

namespace SpookyStreet.Core.LivingStreet
{
    /// <summary>The street's render sectors (living-street §8): the case block and the two lanes beyond its hedge gaps.</summary>
    public enum StreetSector
    {
        Heart,
        EastLane,
        WestLane,
    }

    /// <summary>
    /// Which sectors draw (living-street §2.2 and §8, phase 2): the heart always; a lane end unless the viewer stands at the
    /// far end of the other lane. Each end bends away (the east lane to the Green's corner, the west lane north up the steps to
    /// Bramble Row), so from there the other lane is 55 m or more away behind the heart's hedges and plaza: it is culled as a
    /// whole (its houses, hedges, lamps, props, walkers, and the backyards behind it), and each view holds the heart plus at
    /// most one end. Renderers belong to a sector by their x (<see cref="SectorOf"/>): the backyards behind the south row
    /// split the same way (behind the west lane, behind the heart, behind the east lane).
    /// <para>The west lane culls the east lane only from its bend (<see cref="WestCullX"/>): just through the west gap the
    /// camera often looks back east over the heart, and the east lane's houses should stand there (west lane review, frame
    /// 123). The east lane culls the west lane from its gap, as before. Inside the heart, the alley and the backyards, both
    /// lanes stay on and the camera's frustum leaves out what is behind it (the backyards run the whole street's length, so
    /// either end can be in view). A viewer has to step a metre past a line before the far lane goes, and back a metre before
    /// it returns (<see cref="Hysteresis"/>), so a camera on the line never flickers. Pure: the runtime asks it each frame with
    /// the camera's position.</para>
    /// </summary>
    public static class StreetSectors
    {
        /// <summary>The lanes start at the heart's edges.</summary>
        public const float LaneEdgeX = EnvironmentLayout.BlockHalfX;

        /// <summary>The west lane's bend starts here (the ramp's east kerb and the cedar house's porch): the east lane is culled west of it.</summary>
        public const float WestCullX = -34f;

        /// <summary>How far past a line the viewer goes before the far lane is culled (and back before it returns).</summary>
        public const float Hysteresis = 1f;

        /// <summary>South of this the viewer is in the backyards or the alley's far end (behind the lanes' south walls).</summary>
        public const float StreetSouthZ = BackyardsLayout.LaneNorthZ + 0.5f;

        /// <summary>The sector a point belongs to (by its x: the lanes lie beyond the heart's west and east edges).</summary>
        public static StreetSector SectorOf(float x) =>
            x < -LaneEdgeX ? StreetSector.WestLane : x > LaneEdgeX ? StreetSector.EastLane : StreetSector.Heart;

        /// <summary>
        /// The viewer's place for culling: <see cref="StreetSector.WestLane"/> in the west lane's bend, <see cref="StreetSector.EastLane"/>
        /// in the east lane (each a <see cref="Hysteresis"/> past its line), else <see cref="StreetSector.Heart"/> (the heart, the
        /// near half of the west lane, the alley and the backyards).
        /// </summary>
        public static StreetSector ViewerSector(float viewerX, float viewerZ, StreetSector previous)
        {
            if (viewerZ < StreetSouthZ - (previous == StreetSector.Heart ? 0f : Hysteresis))
            {
                return StreetSector.Heart;
            }

            switch (previous)
            {
                case StreetSector.WestLane:
                    return viewerX < WestCullX + Hysteresis ? StreetSector.WestLane : Fresh(viewerX);
                case StreetSector.EastLane:
                    return viewerX > LaneEdgeX - Hysteresis ? StreetSector.EastLane : Fresh(viewerX);
                default:
                    return Fresh(viewerX);
            }
        }

        /// <summary>The viewer's place on the lane's line (z 0): the street before the backyards came.</summary>
        public static StreetSector ViewerSector(float viewerX, StreetSector previous) => ViewerSector(viewerX, 0f, previous);

        private static StreetSector Fresh(float x) =>
            x < WestCullX - Hysteresis ? StreetSector.WestLane : x > LaneEdgeX + Hysteresis ? StreetSector.EastLane : StreetSector.Heart;

        /// <summary>True when <paramref name="sector"/> draws for a viewer in <paramref name="viewer"/>.</summary>
        public static bool Renders(StreetSector sector, StreetSector viewer)
        {
            switch (sector)
            {
                case StreetSector.EastLane:
                    return viewer != StreetSector.WestLane;
                case StreetSector.WestLane:
                    return viewer != StreetSector.EastLane;
                default:
                    return true;
            }
        }

        /// <summary>How many lane ends draw for a viewer (the heart is always one more).</summary>
        public static int EndsDrawn(StreetSector viewer) =>
            (Renders(StreetSector.EastLane, viewer) ? 1 : 0) + (Renders(StreetSector.WestLane, viewer) ? 1 : 0);
    }
}
