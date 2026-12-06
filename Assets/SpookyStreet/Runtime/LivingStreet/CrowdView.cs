using System.Collections.Generic;
using System.Diagnostics;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.World;
using UnityEngine;

namespace SpookyStreet.LivingStreet
{
    /// <summary>
    /// The crowd in the world (living-street §8): runs the Core <see cref="CrowdClock"/> clock, puts each walker's body on its
    /// pose, and applies the tier's budget every frame (off-screen walkers are hidden and not animated; beyond 12 m they
    /// animate at 15 Hz; beyond 18 m or past the animated cap they are standees). Its own CPU time per frame is measured
    /// with a stopwatch for the device readout. Bodies come from <see cref="ICrowdBodyFactory"/> (the kit when its prefabs
    /// are committed, placeholders otherwise); each carries one soft, solid capsule (<see cref="CrowdBody.AddCapsule"/>).
    /// </summary>
    public sealed class CrowdView : MonoBehaviour
    {
        private readonly List<CrowdBody> _bodies = new List<CrowdBody>();
        private readonly List<CrowdBody> _crowdBodies = new List<CrowdBody>();
        private readonly List<float> _distances = new List<float>();
        private readonly List<bool> _inView = new List<bool>();
        private readonly List<bool> _stepping = new List<bool>();
        private readonly Plane[] _planes = new Plane[6];
        private WalkerDetail[] _detail;
        private int[] _order;
        private float[] _clock;
        private double _time;
        private readonly Stopwatch _watch = new Stopwatch();

        // Families (crowd kit v2, CrowdCasting): per group, its route, its first walker, the family shown, and the next
        // family's bodies, made one per frame ahead of the swap and kept inactive until then.
        private readonly List<CrowdRoute> _routes = new List<CrowdRoute>();
        private readonly List<int> _first = new List<int>();
        private readonly List<int> _shown = new List<int>();
        private readonly List<int> _castLap = new List<int>();
        private readonly List<CrowdBody[]> _next = new List<CrowdBody[]>();
        private readonly List<int> _nextFamily = new List<int>();
        private MaterialLibrary _materials;
        private ICrowdBodyFactory[] _factories;

        public CrowdClock Clock { get; private set; }

        /// <summary>Raised when a group's family changes (group index, family index).</summary>
        public event System.Action<int, int> FamilyChanged;

        /// <summary>The family group <paramref name="group"/> shows now (<see cref="CrowdCasting.FamilyIndex"/>).</summary>
        public int ShownFamily(int group) => _shown[group];

        /// <summary>Groups on the street.</summary>
        public int GroupCount => _routes.Count;

        public CrowdBudget Budget { get; set; } = CrowdBudget.For(CrowdTier.High);

        /// <summary>The crowd's walkers, in the clock's order (the walk's are <see cref="WalkBodies"/>).</summary>
        public IReadOnlyList<CrowdBody> Bodies => _crowdBodies;

        /// <summary>Milliseconds the crowd took last frame (logic, culling and posing).</summary>
        public float LastMs { get; private set; }

        /// <summary>Walkers drawn last frame.</summary>
        public int Drawn { get; private set; }

        /// <summary>The camera the budget culls against (null: everything counts as in view).</summary>
        public Camera View { get; set; }

        /// <summary>Hidden walkers inside the heart while a cutscene plays (they hold out of shot, §3.4 rule 7).</summary>
        public bool HideHeart { get; set; }

        /// <summary>The camera's sector: walkers in a lane end that is culled count as out of view (§8).</summary>
        public StreetSector Viewer { get; set; } = StreetSector.Heart;

        public static CrowdView Create(Transform parent, MaterialLibrary materials, params ICrowdBodyFactory[] factories)
        {
            var go = new GameObject("Crowd");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<CrowdView>();
            view.Build(materials, factories);
            return view;
        }

        /// <summary>The doors the crowd rings (the clock's; the street shows them).</summary>
        public NeighbourDoors Doors => Clock.Doors;

        /// <summary>The Lantern Walk, whose walkers share this view's budget (null until <see cref="AddWalk"/>).</summary>
        public LanternWalkClock Walk { get; private set; }

        /// <summary>Index of the walk's first walker in the view's budget lists (the crowd's come first).</summary>
        public int WalkFirst { get; private set; } = -1;

        /// <summary>The walk's bodies: Amara, then each lantern child (empty before <see cref="AddWalk"/>).</summary>
        public IReadOnlyList<CrowdBody> WalkBodies => _walkBodies;

        private readonly List<CrowdBody> _walkBodies = new List<CrowdBody>();

        /// <summary>
        /// Adds the Lantern Walk's walkers (living-street §4.3) under the same budget as the crowd: one tier cap on the
        /// animated walkers in view, the same culling and LOD bands, one capsule each.
        /// </summary>
        public void AddWalk(LanternWalkClock walk, MaterialLibrary materials, params ICrowdBodyFactory[] factories)
        {
            if (Walk != null || walk == null)
            {
                return;
            }

            Walk = walk;
            WalkFirst = _bodies.Count;
            var fallback = new PlaceholderCrowdBodies();
            foreach (string id in LanternWalkLayout.WalkerIds)
            {
                var look = new WalkerLook(id);
                CrowdBody body = null;
                foreach (var factory in factories)
                {
                    body = factory?.Create(look, transform, materials);
                    if (body != null)
                    {
                        break;
                    }
                }

                body ??= fallback.Create(look, transform, materials);
                body.AddCapsule(look.Body == CrowdBodyKind.GrownUp);
                _bodies.Add(body);
                _walkBodies.Add(body);
                _distances.Add(0f);
                _inView.Add(true);
                _stepping.Add(false);
            }

            _detail = new WalkerDetail[_bodies.Count];
            _order = new int[_bodies.Count];
            var clock = new float[_bodies.Count];
            for (int i = 0; i < clock.Length; i++)
            {
                clock[i] = i < _clock.Length ? _clock[i] : i * 0.37f;
            }

            _clock = clock;
            Place(0f, true);
        }

        private WalkerPose PoseOf(int i) => Walk != null && i >= WalkFirst ? Walk.Poses[i - WalkFirst] : Clock.ShownPoses[i];

        private void Build(MaterialLibrary materials, ICrowdBodyFactory[] factories)
        {
            Clock = new CrowdClock();
            _materials = materials;
            _factories = factories;
            foreach (var route in CrowdRoutes.Street)
            {
                _routes.Add(route);
                _first.Add(_bodies.Count);
                foreach (var member in route.Members)
                {
                    var body = Make(member.Look);
                    _bodies.Add(body);
                    _crowdBodies.Add(body);
                    _distances.Add(0f);
                    _inView.Add(true);
                    _stepping.Add(false);
                }

                _shown.Add(0);
                _castLap.Add(0);
                _next.Add(null);
                _nextFamily.Add(-1);
            }

            _detail = new WalkerDetail[_bodies.Count];
            _order = new int[_bodies.Count];
            _clock = new float[_bodies.Count];
            for (int i = 0; i < _clock.Length; i++)
            {
                _clock[i] = i * 0.37f; // walkers never step in unison
            }

            Place(0f, true);
        }

        /// <summary>Advances the crowd (and its doors) and poses it. Called by the stage once per frame (dt 0 while paused).</summary>
        public void Tick(float dt, CrowdInputs inputs, List<CrowdEvent> events, List<DoorEvent> doorEvents = null,
            LanternWalkInputs walkInputs = default, List<LanternWalkEvent> walkEvents = null)
        {
            _watch.Restart();
            Clock.Advance(dt, inputs, events, doorEvents);
            Walk?.Advance(dt, walkInputs, walkEvents);
            Place(dt, false);
            _watch.Stop();
            LastMs = (float)_watch.Elapsed.TotalMilliseconds;
        }

        private void Place(float dt, bool all)
        {
            Vector3 eye = View != null ? View.transform.position : Vector3.zero;
            if (View != null)
            {
                GeometryUtility.CalculateFrustumPlanes(View, _planes);
            }

            for (int i = 0; i < _bodies.Count; i++)
            {
                var pose = PoseOf(i);
                var root = _bodies[i].Root;
                root.SetPositionAndRotation(new Vector3(pose.X, pose.Y, pose.Z), Quaternion.Euler(0f, pose.Yaw, 0f));
                var centre = root.position + Vector3.up * 0.8f;
                _distances[i] = View != null ? Vector3.Distance(eye, centre) : 0f;
                bool visible = View == null || GeometryUtility.TestPlanesAABB(_planes, new Bounds(centre, new Vector3(1.2f, 1.9f, 1.2f)));
                if (HideHeart && LivingStreetLayout.InHeart(pose.X, pose.Z))
                {
                    visible = false;
                }

                if (Walk != null && i >= WalkFirst && !Walk.IsActive(i - WalkFirst))
                {
                    visible = false; // a lantern child who joins after a later case
                }

                if (!StreetSectors.Renders(StreetSectors.SectorOf(pose.X), Viewer))
                {
                    visible = false;
                }

                _inView[i] = visible;
                _stepping[i] = StepGait.Steps(pose) || pose.Turning; // a moving walker is never a gliding standee
            }

            if (!all)
            {
                Recast(Clock.Poses);
            }

            Budget.Decide(_distances, _inView, _detail, _order, _stepping);
            double previous = _time;
            _time += dt;
            int drawn = 0;
            for (int i = 0; i < _bodies.Count; i++)
            {
                var body = _bodies[i];
                body.SetDetail(_detail[i]);
                drawn += body.Drawn ? 1 : 0;
                _clock[i] += dt;
                switch (_detail[i])
                {
                    case WalkerDetail.Full:
                        body.Animate(_clock[i], PoseOf(i), dt);
                        break;
                    case WalkerDetail.Reduced:
                        if (all || CrowdBudget.ReducedTick(_time, previous, i))
                        {
                            body.Animate(_clock[i], PoseOf(i), 1f / CrowdBudget.ReducedRateHz);
                        }

                        break;
                    default:
                        if (all)
                        {
                            body.Animate(_clock[i], PoseOf(i), dt);
                        }

                        break;
                }
            }

            Drawn = drawn;
        }

        /// <summary>A walker's body from the first factory that makes one (the placeholders last), with its capsule.</summary>
        private CrowdBody Make(WalkerLook look)
        {
            CrowdBody body = null;
            foreach (var factory in _factories)
            {
                body = factory?.Create(look, transform, _materials);
                if (body != null)
                {
                    break;
                }
            }

            body ??= new PlaceholderCrowdBodies().Create(look, transform, _materials);
            body.AddCapsule(look.Body == CrowdBodyKind.GrownUp);
            return body;
        }

        /// <summary>
        /// Families lap by lap (<see cref="CrowdCasting"/>): when a group has finished a lap, its next family's bodies are
        /// made ahead (one body a frame, inactive), and the family changes once every one of the group's walkers is out of
        /// view and walking along the loop (never at a door, the porch or a stop, so no sweet or gesture is cut short). The
        /// walkers' places, paths and timing are the clock's and do not change.
        /// </summary>
        private void Recast(IReadOnlyList<WalkerPose> poses)
        {
            bool madeOne = false;
            for (int g = 0; g < _routes.Count; g++)
            {
                var route = _routes[g];
                int laps = Clock.Laps(g);
                if (laps == _castLap[g])
                {
                    continue;
                }

                int want = CrowdCasting.FamilyIndex(route, laps);
                if (want == _shown[g])
                {
                    _castLap[g] = laps;
                    continue;
                }

                if (_nextFamily[g] != want)
                {
                    Discard(g);
                    _next[g] = new CrowdBody[route.Size];
                    _nextFamily[g] = want;
                }

                var next = _next[g];
                bool ready = true;
                for (int m = 0; m < next.Length; m++)
                {
                    if (next[m] != null)
                    {
                        continue;
                    }

                    ready = false;
                    if (!madeOne)
                    {
                        next[m] = Make(CrowdCasting.Look(route, want, m));
                        next[m].Root.gameObject.SetActive(false);
                        madeOne = true;
                    }
                }

                if (!ready || !Unseen(g, poses))
                {
                    continue;
                }

                for (int m = 0; m < next.Length; m++)
                {
                    int i = _first[g] + m;
                    var old = _bodies[i];
                    var body = next[m];
                    body.Root.SetPositionAndRotation(old.Root.position, old.Root.rotation);
                    body.Root.gameObject.SetActive(true);
                    _bodies[i] = body;
                    _crowdBodies[i] = body; // the crowd's walkers come first in both lists
                    Destroy(old.Root.gameObject);
                }

                _next[g] = null;
                _nextFamily[g] = -1;
                _shown[g] = want;
                _castLap[g] = laps;
                FamilyChanged?.Invoke(g, want);
            }
        }

        /// <summary>No walker of the group is in view, and every one is walking along its loop.</summary>
        private bool Unseen(int g, IReadOnlyList<WalkerPose> poses)
        {
            for (int m = 0; m < _routes[g].Size; m++)
            {
                int i = _first[g] + m;
                if (_inView[i] || poses[i].Clip != WalkerClip.Locomotion || poses[i].Speed < 0.2f)
                {
                    return false;
                }
            }

            return true;
        }

        private void Discard(int g)
        {
            var next = _next[g];
            if (next == null)
            {
                return;
            }

            foreach (var body in next)
            {
                if (body != null)
                {
                    Destroy(body.Root.gameObject);
                }
            }

            _next[g] = null;
            _nextFamily[g] = -1;
        }

        /// <summary>
        /// Shows family <paramref name="family"/> on group <paramref name="group"/> now, wherever it is (for the review
        /// captures and tests; the street itself changes families only out of view, <see cref="Recast"/>).
        /// </summary>
        public void ShowFamily(int group, int family)
        {
            var route = _routes[group];
            Discard(group);
            var poses = Clock.ShownPoses;
            for (int m = 0; m < route.Size; m++)
            {
                int i = _first[group] + m;
                var old = _bodies[i];
                var body = Make(CrowdCasting.Look(route, family, m));
                body.Root.SetPositionAndRotation(old.Root.position, old.Root.rotation);
                _bodies[i] = body;
                _crowdBodies[i] = body; // the crowd's walkers come first in both lists
                Destroy(old.Root.gameObject);
                body.Animate(_clock[i], poses[i], 0f);
            }

            _shown[group] = family;
            _castLap[group] = Clock.Laps(group); // held until the group's next lap
            FamilyChanged?.Invoke(group, family);
        }
    }
}
