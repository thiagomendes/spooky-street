using System;
using System.Collections.Generic;

namespace SpookyStreet.Core.LivingStreet
{
    /// <summary>Where the walk is in its lap.</summary>
    public enum LanternWalkPhase
    {
        /// <summary>Amara leads the line round the loop.</summary>
        Walking,

        /// <summary>The line stands at the heart's edge, lanterns raised ("Lanterns high!").</summary>
        LanternsHigh,

        /// <summary>Back where it started: everyone cheers.</summary>
        Cheering,

        /// <summary>The line stands at the start, waiting for the next lap (anyone may join).</summary>
        Gathering,
    }

    public enum LanternWalkEventKind
    {
        /// <summary>A lap starts: "Lanterns up! Nice and slow!"</summary>
        LapStarted,

        /// <summary>The line reaches the heart's edge and raises its lanterns.</summary>
        LanternsHigh,

        /// <summary>Back where it started: the cheer at the end of the walk.</summary>
        Cheer,

        /// <summary>Pip took her place in the line (walking up to it or with the Join prompt).</summary>
        PipJoined,

        /// <summary>Pip stepped out of the line.</summary>
        PipLeft,

        /// <summary>Pip was in the line for the end cheer (<see cref="LanternWalkEvent.FirstWalk"/> the first time).</summary>
        PipFinishedWalk,

        /// <summary>Pip comes near the gathered line before her first walk: Amara invites her.</summary>
        Invite,

        /// <summary>Pip comes near the gathered line after her first walk: Amara saved her a spot.</summary>
        SpotSaved,

        /// <summary>A lantern child waves to Pip (<see cref="LanternWalkEvent.Walker"/>), after her first walk.</summary>
        Wave,
    }

    public readonly struct LanternWalkEvent
    {
        public LanternWalkEvent(LanternWalkEventKind kind, int walker = -1, bool firstWalk = false)
        {
            Kind = kind;
            Walker = walker;
            FirstWalk = firstWalk;
        }

        public LanternWalkEventKind Kind { get; }

        /// <summary>The walker (index into <see cref="LanternWalkClock.Poses"/>), or -1.</summary>
        public int Walker { get; }

        public bool FirstWalk { get; }

        public override string ToString() => Kind + (Walker >= 0 ? " #" + Walker : "");
    }

    /// <summary>What the world tells the walk each frame.</summary>
    public struct LanternWalkInputs
    {
        public float PipX;
        public float PipZ;

        /// <summary>False indoors: Pip never joins, waves and invitations wait.</summary>
        public bool PipOutside;

        /// <summary>Pip's ground velocity (m/s): walking up to her spot joins her, the line passing over her does not.</summary>
        public float PipVX;

        public float PipVZ;

        /// <summary>A cutscene holds the world (§3.4 rule 7): the walk stands still.</summary>
        public bool Frozen;
    }

    /// <summary>
    /// The Lantern Walk's clock (living-street §4.3): a loop of <see cref="LapSeconds"/> (about two minutes) led by
    /// Coach Amara, the same every lap and a pure function of the walk's own time, so it is identical at 30 and 60 fps,
    /// frozen by pause and cutscenes, and nothing of it is saved (it starts at its start on the lane's south side at every load). Each lap the
    /// line walks off ("Lanterns up!"), raises its lanterns at the heart's edge, goes round the Green and back, cheers,
    /// and waits for the next lap. Pip may join on any lap and at any moment, by walking up to her spot or with the Join
    /// prompt, and step out at any moment; her spot is a moving point the runtime walks her to
    /// (<see cref="LanternWalkFollow"/>). Her spot is always the end of the line, so nobody walks between her and the play
    /// camera behind her. After her first walk the end of the line is kept for her (Amara saved her a
    /// spot) and the children wave when she comes by. The line carries <see cref="LanternWalkRules.Lanterns"/> children:
    /// a new solved case adds one at the next lap. No timer, no count, no pressure: missing a lap means it comes round again.
    /// </summary>
    public sealed class LanternWalkClock
    {
        public const float LapSeconds = 120f;

        /// <summary>"Nice and slow!": the line's pace (m/s), a lantern stroll a little under the kit's walk clip pace.</summary>
        public const float Speed = 0.75f;

        /// <summary>The line eases in and out of every start and stop over this long (no snap).</summary>
        public const float Ramp = 1.2f;

        public const float CheerSeconds = 5f;

        /// <summary>Metres between neighbours in the line.</summary>
        public const float Spacing = 1.15f;

        /// <summary>A place in the line moves at most this fast, only while the line walks (the walker slows a little).</summary>
        public const float AdjustSpeed = 0.25f;

        /// <summary>Pip's feet within this of her spot (outside the line) join her to it.</summary>
        public const float WalkUpRadius = 0.85f;

        /// <summary>After stepping out, walking up joins again only once she has been this far from her spot.</summary>
        public const float RejoinDistance = 3f;

        /// <summary>The Join prompt is offered within this of her spot or of anyone in the line.</summary>
        public const float JoinPromptRadius = 2.6f;

        /// <summary>Amara invites (or says the spot is saved) when Pip comes this close to the gathered line, once per visit.</summary>
        public const float InviteRadius = 6f;

        public const float InviteRearm = 11f;

        /// <summary>Children wave to Pip (after her first walk) when she comes this close, once per visit.</summary>
        public const float WaveRadius = 5f;

        public const float WaveRearm = 9f;

        public const float StepSeconds = 1f / 60f;

        private readonly LanternWalkRoute _route;
        private readonly WalkerPose[] _poses;
        private readonly WalkerPose[] _previous;
        private readonly WalkerPose[] _out;
        private readonly float[] _back;
        private readonly float[] _side;
        private readonly float[] _routineX, _routineZ;
        private readonly StepGait.State[] _gait;
        private bool _avoid;
        private float _avoidX, _avoidZ;
        private readonly bool[] _waveArmed;
        private readonly float[] _waveT;
        private readonly (float S0, float S1, float T0, float T1, float Pause)[] _legs;
        private double _time;
        private long _steps;
        private int _lap = -1;
        private int _lanterns = LanternWalkRules.BaseLanterns;
        private int _wantLanterns = LanternWalkRules.BaseLanterns;
        private bool _walkUpArmed = true;
        private bool _inviteArmed = true;
        private float _pipBack;
        private LanternWalkPhase _phase = LanternWalkPhase.Gathering;
        private float _leaderS;
        private float _leaderSpeed;
        private float _stopT;

        public LanternWalkClock() : this(LanternWalkLayout.Route)
        {
        }

        public LanternWalkClock(LanternWalkRoute route)
        {
            _route = route ?? throw new ArgumentNullException(nameof(route));
            int walkers = LanternWalkLayout.MaxWalkers;
            _poses = new WalkerPose[walkers];
            _previous = new WalkerPose[walkers];
            _out = new WalkerPose[walkers];
            _back = new float[walkers];
            _side = new float[walkers];
            _routineX = new float[walkers];
            _routineZ = new float[walkers];
            _gait = new StepGait.State[walkers];
            _waveArmed = new bool[walkers];
            _waveT = new float[walkers];
            for (int i = 0; i < walkers; i++)
            {
                _back[i] = TargetBack(i);
                _waveArmed[i] = true;
                _waveT[i] = -1f;
            }

            // The motion legs between the stops; the last one ends back at the start.
            var legs = new List<(float, float, float, float, float)>();
            float s = 0f, t = 0f;
            foreach (var stop in _route.Stops)
            {
                float d = stop.S - s;
                float dur = LegSeconds(d);
                legs.Add((s, stop.S, t, t + dur, stop.Seconds));
                t += dur + stop.Seconds;
                s = stop.S;
            }

            float last = LegSeconds(_route.Length - s);
            legs.Add((s, _route.Length, t, t + last, 0f));
            _legs = legs.ToArray();
            WalkSeconds = t + last;
            if (WalkSeconds + CheerSeconds > LapSeconds - 10f)
            {
                throw new ArgumentException("the loop is too long for a lap of " + LapSeconds + " s", nameof(route));
            }

            Pose(0f);
            Array.Copy(_poses, _previous, walkers);
            Array.Copy(_poses, _out, walkers);
        }

        public LanternWalkRoute Route => _route;

        /// <summary>Seconds of each lap spent walking (stops included), before the cheer.</summary>
        public float WalkSeconds { get; }

        /// <summary>Amara (0) then every lantern child (interpolated between the clock's steps).</summary>
        public IReadOnlyList<WalkerPose> Poses => _out;

        public int WalkerCount => _poses.Length;

        /// <summary>Lantern children walking this lap.</summary>
        public int ActiveChildren => _lanterns;

        /// <summary>How fast the walker is stepping round Pip (smoothed; m/s).</summary>
        public float GivingWay(int walker) => _gait[walker].Extra;

        /// <summary>True for Amara and the children walking this lap (the rest stay hidden).</summary>
        public bool IsActive(int walker) => walker == 0 || (walker > 0 && walker <= _lanterns);

        public LanternWalkPhase Phase => _phase;

        /// <summary>Laps begun since the walk started (0 during the first).</summary>
        public int Lap => Math.Max(0, _lap);

        /// <summary>Seconds into the current lap.</summary>
        public float LapTime => (float)(_time % LapSeconds);

        /// <summary>The walk's own clock (seconds).</summary>
        public double Time => _time;

        /// <summary>Amara's arc length on the loop now.</summary>
        public float LeaderS => _leaderS;

        /// <summary>Amara's ground speed now.</summary>
        public float LeaderSpeed => _leaderSpeed;

        public bool PipInLine { get; private set; }

        /// <summary>Pip has finished a walk (saved in the neighbourhood file): the line keeps her spot, children wave.</summary>
        public bool HasWalked { get; private set; }

        /// <summary>The street's lanterns: applied at the next lap (the first value before the walk starts applies at once).</summary>
        public void SetLanterns(int lanterns)
        {
            _wantLanterns = Math.Max(1, Math.Min(LanternWalkLayout.ChildRecipes.Count, lanterns));
            if (_steps == 0)
            {
                _lanterns = _wantLanterns;
                SnapBacks();
            }
        }

        /// <summary>From the save: Pip walked before (Amara keeps her the end of the line, the children wave).</summary>
        public void SetHasWalked(bool walked)
        {
            HasWalked = walked;
            if (_steps == 0)
            {
                SnapBacks();
            }
        }

        private void SnapBacks()
        {
            for (int i = 0; i < _back.Length; i++)
            {
                _back[i] = TargetBack(i);
            }

            Pose(0f);
            Array.Copy(_poses, _previous, _poses.Length);
            Array.Copy(_poses, _out, _poses.Length);
        }

        /// <summary>Metres behind Amara of walker <paramref name="walker"/>'s place.</summary>
        private static float TargetBack(int walker) => walker * Spacing;

        /// <summary>
        /// Where Pip's spot is behind Amara: always the end of the line (the spot Amara saves her). Nobody ever walks
        /// behind Pip, so no walker comes between the play camera (behind her) and her while she walks in the line.
        /// </summary>
        public float SpotBack => (_lanterns + 1) * Spacing;

        /// <summary>Where Pip's own spot settles while she walks: the end of the line (it moves back if a new lantern child joins).</summary>
        private float PipTargetBack => SpotBack;

        /// <summary>Metres behind Amara of every walker in the line (Pip's own while she walks; tests).</summary>
        public float BackOf(int walker) => _back[walker];

        /// <summary>Pip's own place behind Amara while she walks (her spot otherwise).</summary>
        public float PipBack => PipInLine ? _pipBack : SpotBack;

        /// <summary>Pip's spot now (her own while she walks, the one she would take otherwise), its heading and velocity.</summary>
        public void PipSpot(out float x, out float z, out float yaw, out float vx, out float vz)
        {
            float back = PipInLine ? _pipBack : SpotBack;
            _route.At(_leaderS - back, out x, out z, out float hx, out float hz);
            yaw = Yaw(hx, hz);
            vx = hx * _leaderSpeed;
            vz = hz * _leaderSpeed;
        }

        /// <summary>Distance from (x, z) to the nearest walker in the line (Amara or a child walking this lap).</summary>
        public float DistanceToLine(float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 0; i < _out.Length; i++)
            {
                if (!IsActive(i))
                {
                    continue;
                }

                float dx = _out[i].X - x, dz = _out[i].Z - z;
                best = Math.Min(best, (float)Math.Sqrt(dx * dx + dz * dz));
            }

            return best;
        }

        /// <summary>A family's visit to a door lasts at most about this long (gather, three rings, a treat each, cheers).</summary>
        public const float DoorVisitSeconds = 55f;

        /// <summary>
        /// The line keeps at least this between its walkers' centres and a family's places at a door (two bodies and a
        /// hand's width between them).
        /// </summary>
        public const float DoorClearance = 0.65f;

        /// <summary>
        /// True when anyone in the line will come within <paramref name="radius"/> of any of <paramref name="points"/>
        /// during the next <paramref name="seconds"/> of the walk. The walk is a pure function of its time, so the crowd
        /// can know ahead and keep a door's garden free for it (<see cref="CrowdInputs.WalkCrosses"/>).
        /// </summary>
        public bool Crosses(IReadOnlyList<(float X, float Z)> points, float radius, float seconds)
        {
            float r2 = radius * radius;
            float now = LapTime;
            float maxBack = PipInLine ? _pipBack : SpotBack;
            for (int i = 0; i < _back.Length; i++)
            {
                maxBack = Math.Max(maxBack, _back[i]);
            }

            for (float dt = 0f; dt <= seconds; dt += 0.5f)
            {
                float t = (now + dt) % LapSeconds;
                Timeline(t, out float s, out _, out _, out _);
                for (float back = 0f; back <= maxBack + 1e-3f; back += Spacing * 0.5f)
                {
                    _route.At(s - back, out float px, out float pz, out _, out _);
                    foreach (var p in points)
                    {
                        float dx = px - p.X, dz = pz - p.Z;
                        if (dx * dx + dz * dz <= r2)
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>Where a visiting family stands at <paramref name="door"/>: its gathering, the children's arc, the grown-up, the hand-over.</summary>
        public static List<(float X, float Z)> FamilyPlaces(NeighbourDoor door)
        {
            var list = new List<(float X, float Z)>();
            CrowdRoutes.Gathering(door, out float gx, out float gz);
            list.Add((gx, gz));
            for (int count = 1; count <= 3; count++)
            {
                for (int i = 0; i < count; i++)
                {
                    DoorStoops.WaitSlot(door, i, count, out float x, out float z, out _);
                    list.Add((x, z));
                }
            }

            DoorStoops.GrownUpSlot(door, out float ux, out float uz, out _);
            list.Add((ux, uz));
            DoorStoops.Point(door, DoorStoops.ReceiveOut(door), 0f, out float rx, out float rz);
            list.Add((rx, rz));
            return list;
        }

        /// <summary>A family walks from the sidewalk up to a door's gathering in about this long (decided a few metres before).</summary>
        public const float TripSeconds = 10f;

        /// <summary>
        /// The line keeps this from a family walking up a door's path: two walkers' centres half a metre apart, plus the
        /// family's side-by-side spread.
        /// </summary>
        public const float TripClearance = 0.9f;

        private static Dictionary<string, List<(float X, float Z)>> _tripPaths;

        /// <summary>
        /// The way a family walks to <paramref name="door"/>: off its round where the door's trip leaves it, up to the
        /// gathering, and back down to the round, every quarter metre (empty for a door no route visits).
        /// </summary>
        public static List<(float X, float Z)> TripPath(NeighbourDoor door)
        {
            _tripPaths ??= new Dictionary<string, List<(float X, float Z)>>();
            if (_tripPaths.TryGetValue(door.Id, out var cached))
            {
                return cached;
            }

            var list = new List<(float X, float Z)>();
            foreach (var route in CrowdRoutes.Street)
            {
                foreach (var trip in route.Detours)
                {
                    if (trip.Goal != RouteGoal.Door || trip.DoorId != door.Id || list.Count > 0)
                    {
                        continue;
                    }

                    var from = route.Plain[trip.At];
                    float px = from.X, pz = from.Z;
                    foreach (var node in trip.Nodes)
                    {
                        float dx = node.X - px, dz = node.Z - pz;
                        int n = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(dx * dx + dz * dz) / 0.25));
                        for (int k = 0; k <= n; k++)
                        {
                            list.Add((px + dx * k / n, pz + dz * k / n));
                        }

                        px = node.X;
                        pz = node.Z;
                    }
                }
            }

            _tripPaths[door.Id] = list;
            return list;
        }

        /// <summary>
        /// The doors the crowd keeps free for the line now (into <paramref name="doors"/>): those whose visiting family the
        /// line would pass during a visit started now, and those whose path up from the sidewalk the line is about to cross
        /// (a family walking up it now would cut through the line, as at Mr. Fogg's and Nana Pearl's, whose paths cross
        /// the line's north stretch).
        /// </summary>
        public void DoorsCrossedSoon(ICollection<string> doors)
        {
            doors.Clear();
            foreach (var door in LivingStreetLayout.Doors)
            {
                if (Crosses(FamilyPlaces(door), DoorClearance, DoorVisitSeconds) || Crosses(TripPath(door), TripClearance, TripSeconds))
                {
                    doors.Add(door.Id);
                }
            }
        }

        /// <summary>The Join prompt may show for Pip at (x, z).</summary>
        public bool JoinOffered(float x, float z)
        {
            if (PipInLine)
            {
                return false;
            }

            PipSpot(out float sx, out float sz, out _, out _, out _);
            float dx = sx - x, dz = sz - z;
            return dx * dx + dz * dz <= JoinPromptRadius * JoinPromptRadius || DistanceToLine(x, z) <= JoinPromptRadius;
        }

        /// <summary>Pip takes her spot in the line (any lap, any moment). False when she is already in it.</summary>
        public bool Join(List<LanternWalkEvent> events = null)
        {
            if (PipInLine)
            {
                return false;
            }

            _pipBack = SpotBack;
            PipInLine = true;
            events?.Add(new LanternWalkEvent(LanternWalkEventKind.PipJoined));
            return true;
        }

        /// <summary>Pip steps out (any moment; nothing is lost). False when she was not in the line.</summary>
        public bool Leave(List<LanternWalkEvent> events = null)
        {
            if (!PipInLine)
            {
                return false;
            }

            PipInLine = false;
            _walkUpArmed = false;
            events?.Add(new LanternWalkEvent(LanternWalkEventKind.PipLeft));
            return true;
        }

        /// <summary>Advances the walk by <paramref name="dt"/> seconds in fixed steps (nothing while frozen or paused).</summary>
        public void Advance(float dt, LanternWalkInputs inputs, List<LanternWalkEvent> events = null)
        {
            if (!(dt > 0f) || inputs.Frozen)
            {
                return;
            }

            _time += dt;
            long target = (long)Math.Floor(_time / StepSeconds + 1e-6);
            // Every step is run, even after a long hitch: the walk is cheap, and its lap, its lanterns and Pip's place
            // must stay the pure function of its time that the tests prove.
            while (_steps < target)
            {
                Array.Copy(_poses, _previous, _poses.Length);
                Step(inputs, events);
                _steps++;
            }

            float alpha = (float)((_time - _steps * (double)StepSeconds) / StepSeconds);
            alpha = alpha < 0f ? 0f : alpha > 1f ? 1f : alpha;
            for (int i = 0; i < _poses.Length; i++)
            {
                var a = _previous[i];
                var b = _poses[i];
                var p = b;
                p.X = a.X + (b.X - a.X) * alpha;
                p.Z = a.Z + (b.Z - a.Z) * alpha;
                p.Y = a.Y + (b.Y - a.Y) * alpha;
                p.Yaw = Stride.LerpYaw(a.Yaw, b.Yaw, alpha);
                _out[i] = p;
            }
        }

        private void Step(LanternWalkInputs inputs, List<LanternWalkEvent> events)
        {
            double now = (_steps + 1) * (double)StepSeconds;
            int lap = (int)Math.Floor(now / LapSeconds);
            float t = (float)(now - lap * (double)LapSeconds);
            var before = _phase;
            if (lap != _lap)
            {
                _lap = lap;
                _lanterns = _wantLanterns;
                events?.Add(new LanternWalkEvent(LanternWalkEventKind.LapStarted));
            }

            Timeline(t, out _leaderS, out _leaderSpeed, out _phase, out _stopT);
            if (_phase != before)
            {
                if (_phase == LanternWalkPhase.LanternsHigh)
                {
                    events?.Add(new LanternWalkEvent(LanternWalkEventKind.LanternsHigh));
                }
                else if (_phase == LanternWalkPhase.Cheering)
                {
                    events?.Add(new LanternWalkEvent(LanternWalkEventKind.Cheer));
                    if (PipInLine)
                    {
                        bool first = !HasWalked;
                        HasWalked = true;
                        events?.Add(new LanternWalkEvent(LanternWalkEventKind.PipFinishedWalk, -1, first));
                    }
                }
            }

            // A place that moved (a new lantern child joins at the end of the line) is reached while the line walks.
            float dt = StepSeconds;
            if (_leaderSpeed > 0.3f)
            {
                for (int i = 1; i < _back.Length; i++)
                {
                    float want = TargetBack(i);
                    float delta = want - _back[i];
                    float max = AdjustSpeed * dt;
                    _back[i] += Math.Abs(delta) <= max ? delta : Math.Sign(delta) * max;
                }

                if (PipInLine)
                {
                    float delta = PipTargetBack - _pipBack;
                    float max = AdjustSpeed * dt;
                    _pipBack += Math.Abs(delta) <= max ? delta : Math.Sign(delta) * max;
                }
            }

            for (int i = 0; i < _waveT.Length; i++)
            {
                if (_waveT[i] >= 0f)
                {
                    _waveT[i] += dt;
                    if (_waveT[i] >= WalkerClips.Seconds(WalkerClip.Wave))
                    {
                        _waveT[i] = -1f;
                    }
                }
            }

            // Pip standing in the line's way (not walking in it): whoever comes to her steps round her and back.
            _avoid = inputs.PipOutside && !PipInLine;
            _avoidX = inputs.PipX;
            _avoidZ = inputs.PipZ;
            Pose(dt);
            PipRules(inputs, events);
        }

        private void PipRules(LanternWalkInputs inputs, List<LanternWalkEvent> events)
        {
            if (!inputs.PipOutside)
            {
                return;
            }

            PipSpot(out float sx, out float sz, out _, out float svx, out float svz);
            float spot = Dist(sx, sz, inputs.PipX, inputs.PipZ);
            if (!PipInLine)
            {
                if (!_walkUpArmed && spot >= RejoinDistance)
                {
                    _walkUpArmed = true;
                }

                if (_walkUpArmed && spot <= WalkUpRadius && WalksUp(inputs, sx, sz, svx, svz))
                {
                    Join(events);
                    return;
                }
            }

            // Amara calls to Pip when she comes near the gathered line (once per visit; re-armed when she walks away).
            float amara = Dist(_poses[0].X, _poses[0].Z, inputs.PipX, inputs.PipZ);
            if (amara >= InviteRearm)
            {
                _inviteArmed = true;
            }

            if (!PipInLine && _inviteArmed && _phase == LanternWalkPhase.Gathering && amara <= InviteRadius)
            {
                _inviteArmed = false;
                events?.Add(new LanternWalkEvent(HasWalked ? LanternWalkEventKind.SpotSaved : LanternWalkEventKind.Invite, 0));
            }

            // After her first walk the children wave when she comes by (while the line stands; a wave never slides feet).
            for (int i = 1; i < _poses.Length; i++)
            {
                if (!IsActive(i))
                {
                    continue;
                }

                float d = Dist(_poses[i].X, _poses[i].Z, inputs.PipX, inputs.PipZ);
                if (d >= WaveRearm)
                {
                    _waveArmed[i] = true;
                }

                if (HasWalked && !PipInLine && _waveArmed[i] && d <= WaveRadius && _leaderSpeed < 0.05f &&
                    _phase != LanternWalkPhase.Cheering && _waveT[i] < 0f)
                {
                    _waveArmed[i] = false;
                    _waveT[i] = 0f;
                    events?.Add(new LanternWalkEvent(LanternWalkEventKind.Wave, i));
                }
            }
        }

        /// <summary>Pip moves faster than this to count as walking up to her spot.</summary>
        public const float WalkUpSpeed = 0.3f;

        /// <summary>
        /// Pip walks up to her spot: it stands still (the line waits at the start) and she reaches it, or she walks
        /// toward it or along with it. A line passing over a Pip who stands still never pulls her in: its walkers step
        /// round her instead.
        /// </summary>
        private bool WalksUp(LanternWalkInputs inputs, float sx, float sz, float svx, float svz)
        {
            float speed = (float)Math.Sqrt(inputs.PipVX * inputs.PipVX + inputs.PipVZ * inputs.PipVZ);
            bool spotStill = svx * svx + svz * svz < 0.01f;
            if (speed < WalkUpSpeed)
            {
                return spotStill;
            }

            float toward = inputs.PipVX * (sx - inputs.PipX) + inputs.PipVZ * (sz - inputs.PipZ);
            float along = inputs.PipVX * svx + inputs.PipVZ * svz;
            return toward > 0f || along > 0f;
        }

        /// <summary>
        /// Amara's arc length and speed <paramref name="t"/> seconds into a lap, and the phase: the motion legs with eased
        /// starts and stops, the pauses, the cheer, then the gathering.
        /// </summary>
        public void Timeline(float t, out float s, out float speed, out LanternWalkPhase phase, out float stopTime)
        {
            stopTime = 0f;
            foreach (var leg in _legs)
            {
                if (t < leg.T0)
                {
                    break;
                }

                if (t < leg.T1)
                {
                    Ease(leg.S1 - leg.S0, t - leg.T0, out float ds, out speed);
                    s = leg.S0 + ds;
                    phase = LanternWalkPhase.Walking;
                    return;
                }

                if (leg.Pause > 0f && t < leg.T1 + leg.Pause)
                {
                    s = leg.S1;
                    speed = 0f;
                    stopTime = t - leg.T1;
                    phase = LanternWalkPhase.LanternsHigh;
                    return;
                }
            }

            s = _route.Length;
            speed = 0f;
            stopTime = t - WalkSeconds;
            phase = t < WalkSeconds + CheerSeconds ? LanternWalkPhase.Cheering : LanternWalkPhase.Gathering;
        }

        private static float LegSeconds(float d)
        {
            float v = Speed;
            return d >= v * Ramp ? d / v + Ramp : 2f * (float)Math.Sqrt(Math.Max(0f, d) * Ramp / v);
        }

        /// <summary>Distance and speed <paramref name="t"/> seconds into a leg of <paramref name="d"/> metres (trapezoid speed).</summary>
        private static void Ease(float d, float t, out float s, out float speed)
        {
            float v = Speed;
            float total = LegSeconds(d);
            float r = Math.Min(Ramp, total * 0.5f);
            float top = d >= v * Ramp ? v : v * r / Ramp;
            float a = top / r;
            if (t < r)
            {
                s = 0.5f * a * t * t;
                speed = a * t;
            }
            else if (t > total - r)
            {
                float u = total - t;
                s = d - 0.5f * a * u * u;
                speed = a * u;
            }
            else
            {
                s = 0.5f * a * r * r + top * (t - r);
                speed = top;
            }
        }

        private void Pose(float dt)
        {
            for (int i = 0; i < _poses.Length; i++)
            {
                var old = _poses[i];
                _route.At(_leaderS - _back[i], out float x, out float z, out float hx, out float hz);
                StepRound(i, x, z, hx, hz, dt);
                float routineX = x - _routineX[i], routineZ = z - _routineZ[i];
                _routineX[i] = x;
                _routineZ[i] = z;
                x += hz * _side[i];
                z -= hx * _side[i];
                var p = new WalkerPose
                {
                    X = x,
                    Z = z,
                    Y = LanternWalkLayout.GroundY(x, z),
                    Yaw = Yaw(hx, hz),
                    Clip = WalkerClip.Locomotion,
                };
                if (dt > 0f)
                {
                    float dx = x - old.X, dz = z - old.Z;
                    float moved = (float)Math.Sqrt(dx * dx + dz * dz) / dt;
                    p.Speed = moved < 0.02f ? 0f : Math.Min(moved, 2f);
                }

                StandingClip(i, ref p);
                // Stepping round Pip is walked and faced, never a glide (StepGait); positions are untouched.
                _poses[i] = dt > 0f ? StepGait.Apply(p, old.X, old.Z, routineX, routineZ, ref _gait[i], dt) : p;
            }
        }

        /// <summary>A walker steps this far to the side round Pip when she stands in the line's way.</summary>
        public const float StepRoundMetres = 0.75f;

        /// <summary>Pip's centre within this of a walker's place makes it step round her.</summary>
        public const float StepRoundRadius = 1.1f;

        /// <summary>How fast a walker steps aside and back (m/s): an easy sidestep, never a jump.</summary>
        public const float StepRoundSpeed = 1.2f;

        /// <summary>
        /// The walker's sideways offset: away from Pip (to the side she is not on) while she stands within
        /// <see cref="StepRoundRadius"/> of its place, back to the line after. Pip is never walked through; her own spot
        /// joins her instead (<see cref="WalkUpRadius"/>).
        /// </summary>
        private void StepRound(int i, float x, float z, float hx, float hz, float dt)
        {
            float want = 0f;
            if (_avoid)
            {
                float dx = _avoidX - x, dz = _avoidZ - z;
                if (dx * dx + dz * dz < StepRoundRadius * StepRoundRadius)
                {
                    // right of the heading is (hz, -hx): step to the side Pip is not on
                    float right = dx * hz - dz * hx;
                    want = right >= 0f ? -StepRoundMetres : StepRoundMetres;
                    if (Math.Abs(_side[i]) > 0.05f && Math.Sign(_side[i]) != Math.Sign(want))
                    {
                        want = _side[i] > 0f ? StepRoundMetres : -StepRoundMetres; // keep going round the side it chose
                    }

                    want = RoomToStep(x, z, hx, hz, want);
                }
            }

            float max = StepRoundSpeed * Math.Max(dt, 0f);
            float delta = want - _side[i];
            _side[i] += Math.Abs(delta) <= max ? delta : Math.Sign(delta) * max;
        }

        /// <summary>
        /// A step round Pip never lands on a post, a hedge or a wall: the side it wants if there is room there, else the
        /// other side, else as far as there is room (the Green turn passes 0.5 m from a string-light post).
        /// </summary>
        private static float RoomToStep(float x, float z, float hx, float hz, float want)
        {
            bool Clear(float side) => StreetObstacles.Clearance(x + hz * side, z - hx * side) >= StreetObstacles.WalkerClearance;
            if (Clear(want))
            {
                return want;
            }

            if (Clear(-want))
            {
                return -want;
            }

            for (float f = 0.8f; f > 0.05f; f -= 0.2f)
            {
                if (Clear(want * f))
                {
                    return want * f;
                }
            }

            return 0f;
        }

        /// <summary>The cheer, the lanterns raised, a wave: one-shots on the clock's time, staggered so nobody moves in unison.</summary>
        private void StandingClip(int i, ref WalkerPose p)
        {
            if (_waveT[i] >= 0f)
            {
                p.Clip = WalkerClip.Wave;
                p.ClipTime = _waveT[i];
                return;
            }

            if (_phase != LanternWalkPhase.Cheering && _phase != LanternWalkPhase.LanternsHigh)
            {
                return;
            }

            var clip = i == 0 ? WalkerClip.Wave : WalkerClip.Cheer;
            float at = _stopT - 0.15f * i;
            if (at >= 0f && at < WalkerClips.Seconds(clip))
            {
                p.Clip = clip;
                p.ClipTime = at;
            }
        }

        private static float Yaw(float hx, float hz)
        {
            float y = (float)(Math.Atan2(hx, hz) * 180.0 / Math.PI);
            return y < 0f ? y + 360f : y;
        }

        private static float Dist(float ax, float az, float bx, float bz)
        {
            float dx = ax - bx, dz = az - bz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }
    }
}
