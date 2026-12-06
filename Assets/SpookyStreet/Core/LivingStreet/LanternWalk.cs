using System;
using System.Collections.Generic;
using SpookyStreet.Core.Crowd;
using SpookyStreet.Core.World;
using Keys = SpookyStreet.Core.Localization.LocalizationKeys.LanternWalk;

namespace SpookyStreet.Core.LivingStreet
{
    /// <summary>
    /// One stretch of the Lantern Walk's loop through one area of the street (living-street §4.3), in walk order. The
    /// loop is the sections joined end to start, so a new area (the west lane, built in parallel) joins the walk by
    /// adding a section (<see cref="LanternWalkRoute.With"/>) instead of rewriting the route. A section may carry one
    /// stop: the walk pauses there for <see cref="StopSeconds"/> ("Lanterns high!").
    /// </summary>
    public sealed class LanternWalkSection
    {
        public LanternWalkSection(string id, string area, (float X, float Z)[] points, int stopAt = -1, float stopSeconds = 0f)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Area = area;
            Points = points ?? throw new ArgumentNullException(nameof(points));
            StopAt = stopAt;
            StopSeconds = stopSeconds;
        }

        /// <summary>Stable id ("lane_north").</summary>
        public string Id { get; }

        /// <summary>The street area it runs through (<see cref="LanternWalkLayout.AreaEastLane"/>…).</summary>
        public string Area { get; }

        /// <summary>Plan points in walk order (world metres).</summary>
        public (float X, float Z)[] Points { get; }

        /// <summary>Index into <see cref="Points"/> where the walk pauses, or -1.</summary>
        public int StopAt { get; }

        public float StopSeconds { get; }

        public override string ToString() => Id + " (" + Area + ")";
    }

    /// <summary>
    /// The Lantern Walk's loop: its sections joined into one closed path with every bend rounded (<see cref="CrowdPath"/>),
    /// sampled by arc length. The first section's first point is where Coach Amara starts and ends each lap, on a
    /// straight, so the line stands behind her on the last stretch and walks off along the first.
    /// </summary>
    public sealed class LanternWalkRoute
    {
        private readonly CrowdPath _path;

        public LanternWalkRoute(string id, IReadOnlyList<LanternWalkSection> sections)
        {
            Id = id;
            Sections = sections ?? throw new ArgumentNullException(nameof(sections));
            if (sections.Count == 0)
            {
                throw new ArgumentException("a walk needs at least one section", nameof(sections));
            }

            var nodes = new List<RouteNode>();
            var stops = new List<(int Node, float Seconds, string Section)>();
            foreach (var section in sections)
            {
                for (int i = 0; i < section.Points.Length; i++)
                {
                    if (i == section.StopAt)
                    {
                        stops.Add((nodes.Count, section.StopSeconds, section.Id));
                    }

                    nodes.Add(new RouteNode(section.Points[i].X, section.Points[i].Z));
                }
            }

            nodes.Add(nodes[0]); // closed
            _path = CrowdPath.Build(null, nodes);
            Length = _path.Length;
            var list = new List<LanternWalkStop>();
            foreach (var stop in stops)
            {
                list.Add(new LanternWalkStop(_path.NodeS[stop.Node], stop.Seconds, stop.Section));
            }

            Stops = list;
        }

        public string Id { get; }

        public IReadOnlyList<LanternWalkSection> Sections { get; }

        /// <summary>The loop's length in metres.</summary>
        public float Length { get; }

        /// <summary>Pauses along the loop in walk order.</summary>
        public IReadOnlyList<LanternWalkStop> Stops { get; }

        /// <summary>Point and unit heading at arc length <paramref name="s"/>, wrapped round the loop.</summary>
        public void At(float s, out float x, out float z, out float hx, out float hz)
        {
            _path.At(Wrap(s), out x, out z, out hx, out hz);
        }

        public float Wrap(float s)
        {
            float l = Length;
            if (l <= 0f)
            {
                return 0f;
            }

            float w = s % l;
            return w < 0f ? w + l : w;
        }

        /// <summary>
        /// A route with <paramref name="section"/> inserted after the section <paramref name="afterId"/> (the west lane
        /// joins at the heart's edge). The new section must start and end where its neighbours can reach it in a
        /// straight walk; the route tests then prove it keeps every rule.
        /// </summary>
        public LanternWalkRoute With(LanternWalkSection section, string afterId)
        {
            var list = new List<LanternWalkSection>();
            bool placed = false;
            foreach (var s in Sections)
            {
                list.Add(s);
                if (s.Id == afterId)
                {
                    list.Add(section);
                    placed = true;
                }
            }

            if (!placed)
            {
                throw new ArgumentException("no section " + afterId, nameof(afterId));
            }

            return new LanternWalkRoute(Id + "+" + section.Id, list);
        }

        /// <summary>Points every <paramref name="step"/> metres round the loop (tests).</summary>
        public List<(float X, float Z, float S)> Samples(float step)
        {
            var list = new List<(float, float, float)>();
            for (float s = 0f; s < Length; s += step)
            {
                At(s, out float x, out float z, out _, out _);
                list.Add((x, z, s));
            }

            return list;
        }
    }

    /// <summary>A pause of the walk at arc length <see cref="S"/>.</summary>
    public readonly struct LanternWalkStop
    {
        public LanternWalkStop(float s, float seconds, string section)
        {
            S = s;
            Seconds = seconds;
            Section = section;
        }

        public float S { get; }
        public float Seconds { get; }
        public string Section { get; }
    }

    /// <summary>
    /// The Lantern Walk in plan (docs/living-street.md §1, §3.2, §4.3; docs/living-street-lantern-walk.md): Coach Amara
    /// leads a short line of children with paper lanterns round the parts of the street that exist today: from the lane's
    /// south side up the heart's east edge by the hedge gap (outside the case block: the walk never enters it, so case
    /// 01's cap of three walkers in the heart is untouched), east along the north sidewalk, round the Green's first
    /// corner and back along the south side. Every walker is from the crowd kit; the children carry lanterns and Coach
    /// Amara leads in her scarecrow costume from crowd kit v2 (<see cref="AmaraRecipe"/>).
    /// </summary>
    public static class LanternWalkLayout
    {
        public const string AreaGreen = "green";
        public const string AreaEastLane = "east_lane";
        public const string AreaHeartEdge = "heart_edge";

        /// <summary>Section ids (a later area joins after <see cref="HeartEdge"/>, see <see cref="LanternWalkRoute.With"/>).</summary>
        public const string LaneStart = "lane_start";
        public const string HeartEdge = "heart_edge";
        public const string LaneNorth = "lane_north";
        public const string GreenTurn = "green_turn";
        public const string LaneSouth = "lane_south";

        /// <summary>
        /// Where Amara starts and ends each lap: the lane's south side by the heart's edge, facing the hedge gap. The line
        /// waits behind her along the south side, the one stretch of the lane no family stops on (the Abbotts' garden
        /// starts past its east end) and no stroller pauses at; the Green's corner is the strollers' turn.
        /// </summary>
        public const float StartX = 24.8f;
        public const float StartZ = -3.0f;

        /// <summary>The south stretch keeps this line: clear of the south lamps, south of the strollers and the families.</summary>
        public const float SouthZ = -3.0f;

        /// <summary>The north stretch runs on the sidewalk's slabs, north of the families' line.</summary>
        public const float NorthZ = 2.7f;

        /// <summary>The north stretch runs to here before it turns south into the Green's edge.</summary>
        public const float EastTurnStartX = 44.2f;

        /// <summary>The line crosses from the north stretch to the south one here, east of the families' turn (x = 43.4).</summary>
        public const float GreenTurnX = 45.3f;

        /// <summary>The turn at the heart's edge stays this far east of the heart (the case block ends at x = 22).</summary>
        public const float EdgeX = 22.9f;

        /// <summary>The walk pauses at the top of the heart's edge for "Lanterns high!".</summary>
        public const float HighSeconds = 6f;

        public static readonly IReadOnlyList<LanternWalkSection> Sections = new[]
        {
            new LanternWalkSection(LaneStart, AreaEastLane, new[] { (StartX, StartZ), (24.2f, SouthZ) }),
            new LanternWalkSection(HeartEdge, AreaHeartEdge, new[] { (EdgeX, -1.7f), (EdgeX, -0.4f), (EdgeX, 1.2f) },
                stopAt: 2, stopSeconds: HighSeconds),
            // The north stretch stays on the slabs past Mr. Fogg's and Nana Pearl's paths, 1.1 m north of the families'
            // line: their doors are kept free while the line goes by (LanternWalkClock.DoorsCrossedSoon), so no family
            // walks up a path across it.
            new LanternWalkSection(LaneNorth, AreaEastLane, new[] { (24.4f, NorthZ), (EastTurnStartX, NorthZ) }),
            // The turn at the Green runs outside the families' turn at the lane's end (CrowdRoutes.EastTurnX), east of the
            // string-light post, so the line never crosses the families' round there.
            new LanternWalkSection(GreenTurn, AreaGreen, new[] { (GreenTurnX, 1.6f), (GreenTurnX, -1.8f), (43.0f, SouthZ) }),
            new LanternWalkSection(LaneSouth, AreaEastLane, new[] { (33.0f, SouthZ), (28.0f, SouthZ) }),
        };

        /// <summary>Today's loop.</summary>
        public static readonly LanternWalkRoute Route = new LanternWalkRoute("lantern_walk", Sections);

        // --- People ------------------------------------------------------------------------------------------------

        /// <summary>
        /// Coach Amara in her scarecrow costume (crowd kit v2, <see cref="CrowdKit.Residents"/>; living-street §3.1, §3.2:
        /// a future resident shows her costume, never her mystery): a wide straw hat with straw under the brim, two
        /// braids, a berry plaid shirt, a patched green vest with a rope belt and straw at the cuffs, patched denim, rosy
        /// painted cheeks and a coach's whistle, hands free to lead. The scarecrow is reserved for her (§3.4 rule 6): no
        /// walker, lantern child or family wears her body, head, hat or vest, so she reads as "the coach" at a glance.
        /// </summary>
        public static readonly CrowdWalkerRecipe AmaraRecipe = CrowdKit.Find("CoachAmara");

        /// <summary>
        /// The lantern children, in the order they join the line: the first <see cref="LanternWalkRules.BaseLanterns"/>
        /// walk from the start, one more after each solved case. Each is a kit costume with the kit's paper lantern in
        /// place of the pail (the same hand bone), so nothing new is modelled.
        /// </summary>
        public static readonly IReadOnlyList<CrowdWalkerRecipe> ChildRecipes = new[]
        {
            new CrowdWalkerRecipe("LanternSkeletonKid", CrowdKit.ChildModel, "Body_Skeleton", "Hands_Bone", "Shoes_Ink",
                "Head_Skull", "Skeleton_Hood", "Lantern_Paper"),
            new CrowdWalkerRecipe("LanternCornKid", CrowdKit.ChildModel, "Body_Night", "Hands_T3", "Shoes_Green", "Head_Corn",
                "Hair_Puffs", "CandyCorn_Tunic", "Lantern_Paper"),
            new CrowdWalkerRecipe("LanternGhostKid", CrowdKit.ChildModel, "Body_Indigo", "Hands_T2", "Shoes_Orange",
                "Ghost_Sheet", "Lantern_Paper"),
            new CrowdWalkerRecipe("LanternCatKid", CrowdKit.ChildModel, "Body_Cat", "Hands_Ink", "Shoes_Plum", "Head_Cat",
                "Cat_Hood", "Cat_Tail", "Lantern_Paper"),
            new CrowdWalkerRecipe("LanternRobotKid", CrowdKit.ChildModel, "Body_Purple", "Hands_T5", "Shoes_Candy",
                "Head_Robot", "Robot_Helmet", "Robot_Box", "Lantern_Paper"),
            new CrowdWalkerRecipe("LanternQueenKid", CrowdKit.ChildModel, "Body_Plum", "Hands_T1", "Shoes_Plum", "Head_Queen",
                "Hair_Long", "Crown_Paper", "Queen_Dress", "Lantern_Paper"),
        };

        /// <summary>Walkers the walk can show: Amara and every lantern child.</summary>
        public static int MaxWalkers => 1 + ChildRecipes.Count;

        /// <summary>The walk's recipe with <paramref name="id"/> (Amara's or a lantern child's), or null.</summary>
        public static CrowdWalkerRecipe Recipe(string id)
        {
            if (id == AmaraRecipe.Id)
            {
                return AmaraRecipe;
            }

            foreach (var r in ChildRecipes)
            {
                if (r.Id == id)
                {
                    return r;
                }
            }

            return null;
        }

        /// <summary>Recipe ids in walker order (Amara first).</summary>
        public static IReadOnlyList<string> WalkerIds
        {
            get
            {
                var ids = new List<string> { AmaraRecipe.Id };
                foreach (var r in ChildRecipes)
                {
                    ids.Add(r.Id);
                }

                return ids;
            }
        }

        /// <summary>Feet height on the ground at (x, z): the sidewalk's slabs stand a few centimetres proud of the lawn.</summary>
        public static float GroundY(float x, float z) =>
            OnSidewalk(x, z) ? EnvironmentLayout.SidewalkTop : 0f;

        /// <summary>The north sidewalk's slabs (the heart's and the lane's, one band along z = 3.5).</summary>
        public static bool OnSidewalk(float x, float z) =>
            z >= EnvironmentLayout.SidewalkFrontZ && z <= EnvironmentLayout.SidewalkBackZ &&
            x >= -EnvironmentLayout.SidewalkHalfX && x <= LivingStreetLayout.EastEndX - 1f;
    }

    /// <summary>
    /// The Lantern Walk's rules that read the rest of the game (§4.3; engagement §2): how many lanterns it carries, from
    /// the street's solved cases (the stamp data, never display text); when the walkers wave to Pip; Amara's lines.
    /// Nothing here is a count shown to the child: the line just grows.
    /// </summary>
    public static class LanternWalkRules
    {
        /// <summary>Lantern children before any case is solved.</summary>
        public const int BaseLanterns = 3;

        /// <summary>
        /// Lantern children for <paramref name="solvedCases"/> solved cases (the street's memory, <c>StreetState</c>): one
        /// more per case, up to every child the walk has (the finale's parade is its own design).
        /// </summary>
        public static int Lanterns(int solvedCases) =>
            Math.Max(BaseLanterns, Math.Min(LanternWalkLayout.ChildRecipes.Count, BaseLanterns + Math.Max(0, solvedCases)));

        /// <summary>
        /// Solved cases the street shows now: the solved cases whose memories are not resting for a replay (a replay of a
        /// case finds the street as it was that first evening, D29, so its lantern rests too and comes back with the stamp).
        /// </summary>
        public static int SolvedShown(IReadOnlyList<string> solvedCases, Func<string, bool> remembers)
        {
            if (solvedCases == null)
            {
                return 0;
            }

            int n = 0;
            foreach (string id in solvedCases)
            {
                n += remembers == null || remembers(id) ? 1 : 0;
            }

            return n;
        }

        // Amara's lines (short, cheerful commands; she never mentions kites or the park's wind, §3.2).
        public static string LineForEvent(LanternWalkEventKind kind, bool firstWalk)
        {
            switch (kind)
            {
                case LanternWalkEventKind.LapStarted: return Keys.LanternsUp;
                case LanternWalkEventKind.LanternsHigh: return Keys.LanternsHigh;
                case LanternWalkEventKind.Cheer: return Keys.Cheer;
                case LanternWalkEventKind.PipFinishedWalk: return firstWalk ? Keys.YourSpot : null;
                case LanternWalkEventKind.Invite: return Keys.Invite;
                case LanternWalkEventKind.SpotSaved: return Keys.SavedSpot;
                default: return null;
            }
        }
    }

    /// <summary>
    /// How Pip keeps her place in the line: auto-follow, no steering test (§4.3). The stick is not needed: her motor is
    /// given a stick toward her moving spot, the spot's own speed plus a gentle pull on the gap, so she walks the walk's
    /// pace with her real walk clip and collisions; it never asks the child to keep up. Engine-free so the tracking is
    /// tested at 30 and 60 fps.
    /// </summary>
    public static class LanternWalkFollow
    {
        /// <summary>How hard the gap to the spot pulls (per second).</summary>
        public const float Gain = 1.8f;

        /// <summary>Fastest Pip trots to catch up with her spot (she just joined a few metres away).</summary>
        public const float CatchUpSpeed = 2.4f;

        /// <summary>Within this of a standing spot she stands still (no jitter on the spot).</summary>
        public const float Deadband = 0.12f;

        /// <summary>
        /// The stick (world x, z, magnitude at most 1 of <paramref name="maxSpeed"/>) that walks Pip at (px, pz) to her
        /// spot at (sx, sz), which moves at (svx, svz) m/s.
        /// </summary>
        /// <summary>The play camera's boom behind Pip (the movement tuning's camera distance) plus a little margin.</summary>
        public const float CameraBoom = 4.2f;

        /// <summary>A walker within this of the camera's line to Pip (in plan) would come between them.</summary>
        public const float CameraClearance = 0.45f;

        /// <summary>
        /// True when a walker of the line stands on the play camera's line to Pip at (px, pz): the ground from her back
        /// along the line's heading to the camera's boom behind her (the camera follows behind her as she walks).
        /// </summary>
        public static bool CameraLineBlocked(LanternWalkClock clock, float px, float pz)
        {
            clock.PipSpot(out _, out _, out float yaw, out _, out _);
            double r = yaw * Math.PI / 180.0;
            float hx = (float)Math.Sin(r), hz = (float)Math.Cos(r);
            // From just behind Pip's body to the camera.
            float ax = px - hx * 0.35f, az = pz - hz * 0.35f;
            float bx = px - hx * CameraBoom, bz = pz - hz * CameraBoom;
            for (int i = 0; i < clock.WalkerCount; i++)
            {
                if (!clock.IsActive(i))
                {
                    continue;
                }

                var p = clock.Poses[i];
                if (LivingStreetRules.SegmentDistance(p.X, p.Z, ax, az, bx, bz) < CameraClearance)
                {
                    return true;
                }
            }

            return false;
        }

        public static void Steer(float px, float pz, float sx, float sz, float svx, float svz, float maxSpeed,
            out float moveX, out float moveZ)
        {
            float ex = sx - px;
            float ez = sz - pz;
            float e = (float)Math.Sqrt(ex * ex + ez * ez);
            float sv = (float)Math.Sqrt(svx * svx + svz * svz);
            if (e < Deadband && sv < 0.05f)
            {
                moveX = moveZ = 0f;
                return;
            }

            float vx = svx + Gain * ex;
            float vz = svz + Gain * ez;
            float v = (float)Math.Sqrt(vx * vx + vz * vz);
            if (v > CatchUpSpeed)
            {
                vx *= CatchUpSpeed / v;
                vz *= CatchUpSpeed / v;
            }

            float max = Math.Max(0.1f, maxSpeed);
            moveX = vx / max;
            moveZ = vz / max;
            float m = (float)Math.Sqrt(moveX * moveX + moveZ * moveZ);
            if (m > 1f)
            {
                moveX /= m;
                moveZ /= m;
            }
        }
    }

    /// <summary>
    /// Stepping out of the line with the stick (the Use prompt "Step out" does it too). While Pip walks in the line the
    /// child's stick is not needed; pushing it is how she walks off. A push that was already held when she joined (she
    /// walked up to the line) does not count: the stick must come back to rest once, then a clear push of
    /// <see cref="HoldSeconds"/> steps her out. No timer is shown and nothing is lost: she can join on any lap.
    /// </summary>
    public sealed class StepOutGesture
    {
        public const float RestBelow = 0.2f;
        public const float PushAbove = 0.5f;
        public const float HoldSeconds = 0.3f;

        private bool _armed;
        private float _held;

        /// <summary>Pip has just joined: a push already held does not step her out.</summary>
        public void Reset()
        {
            _armed = false;
            _held = 0f;
        }

        /// <summary>One frame of the child's own stick (magnitude 0..1). True when it steps Pip out.</summary>
        public bool Update(float stick, float dt)
        {
            if (!_armed)
            {
                if (stick < RestBelow)
                {
                    _armed = true;
                }

                return false;
            }

            if (stick >= PushAbove)
            {
                _held += dt;
                if (_held >= HoldSeconds)
                {
                    Reset();
                    return true;
                }
            }
            else
            {
                _held = 0f;
            }

            return false;
        }
    }
}
