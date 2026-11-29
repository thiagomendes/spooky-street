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
    /// Which sectors draw (living-street §2.2 and §8, phase 2): the heart always; a lane end unless the viewer stands in the
    /// other lane. Each end bends away (the east lane to the Green's corner, the west lane north up the steps to Bramble
    /// Row), so from inside one lane the other is 45 m or more away behind the heart's hedges and plaza: it is culled as a
    /// whole (its houses, hedges, lamps, props and walkers), and each view holds the heart plus at most one end. Inside the
    /// heart both lanes stay on and the camera's frustum leaves out the one behind it. A viewer has to step a metre into a
    /// lane before the far one goes, and back out of it before it returns (<see cref="Hysteresis"/>), so a camera on the
    /// edge never flickers. Pure: the runtime asks it each frame with the camera's position.
    /// </summary>
    public static class StreetSectors
    {
        /// <summary>The lanes start at the heart's edges.</summary>
        public const float LaneEdgeX = EnvironmentLayout.BlockHalfX;

        /// <summary>How far past the edge the viewer goes before the far lane is culled (and back before it returns).</summary>
        public const float Hysteresis = 1f;

        /// <summary>The sector a point belongs to (by its x: the lanes lie beyond the heart's west and east edges).</summary>
        public static StreetSector SectorOf(float x) =>
            x < -LaneEdgeX ? StreetSector.WestLane : x > LaneEdgeX ? StreetSector.EastLane : StreetSector.Heart;

        /// <summary>
        /// The viewer's lane for culling: <see cref="StreetSector.Heart"/> until it is <see cref="Hysteresis"/> past an edge,
        /// then that lane until it is back <see cref="Hysteresis"/> inside the heart.
        /// </summary>
        public static StreetSector ViewerSector(float viewerX, StreetSector previous)
        {
            switch (previous)
            {
                case StreetSector.WestLane:
                    return viewerX < -LaneEdgeX + Hysteresis ? StreetSector.WestLane : Fresh(viewerX);
                case StreetSector.EastLane:
                    return viewerX > LaneEdgeX - Hysteresis ? StreetSector.EastLane : Fresh(viewerX);
                default:
                    return Fresh(viewerX);
            }
        }

        private static StreetSector Fresh(float x) =>
            x < -LaneEdgeX - Hysteresis ? StreetSector.WestLane : x > LaneEdgeX + Hysteresis ? StreetSector.EastLane : StreetSector.Heart;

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
