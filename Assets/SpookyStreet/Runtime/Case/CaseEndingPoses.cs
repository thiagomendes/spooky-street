using System.Collections.Generic;
using SpookyStreet.App;
using SpookyStreet.Characters;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Audio;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Cutscenes;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.LivingStreet;
using SpookyStreet.Player;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpookyStreet.Case
{
    /// <summary>
    /// Case 01's ending poses (docs/case01-lantern-poses.md; ending beats 1, 2 and 4, docs/case01-lantern.md §9): Pip folds
    /// a bat lantern at the lantern table, June hangs it in her window, Aunt Kit kneels behind Pip and pins the badge on her
    /// cape. Each places its figures (<see cref="LanternPoseStaging"/>), plays its clip and carries its prop on the clip's
    /// markers (<see cref="Case01PoseArt"/>). Everything it moves or spawns goes back with <see cref="Clear"/>, which the
    /// cutscene calls when it settles, ends or is skipped.
    /// </summary>
    public sealed class CaseEndingPoses
    {
        private readonly CaseDirector _director;
        private readonly GameBootstrap _game;
        private readonly List<Rider> _riders = new List<Rider>();
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private ModelKit _lanterns;
        private Witness _kit;
        private Vector3 _kitPosition;
        private Quaternion _kitRotation;
        private bool _kitEnabled;
        private bool _kitSaved;
        private bool _pinStarted;
        private readonly List<PorchChild> _porch = new List<PorchChild>();
        private float _bellIn = -1f;
        private readonly List<PorchChild> _walking = new List<PorchChild>();
        private float _walkingTime = -1f;
        private float _walkingSeconds;

        /// <summary>The bat lantern Pip folds (null outside the fold beat or without the lantern art).</summary>
        public Transform FoldedBat { get; private set; }

        /// <summary>The bat lantern June hangs.</summary>
        public Transform HungBat { get; private set; }

        /// <summary>The copy of the badge Aunt Kit carries up to the press (destroyed at the press).</summary>
        public Transform CarriedBadge { get; private set; }

        /// <summary>June's star paper in the reveal's loft beat (null outside it, D26).</summary>
        public Transform StarPaper { get; private set; }

        /// <summary>The stool June sits on in the loft beat.</summary>
        public Transform Stool { get; private set; }

        /// <summary>The children at the foot of Pip's steps in "the street remembers" (empty outside that beat).</summary>
        public int PorchChildren => _porch.Count;

        /// <summary>The paper lantern Bea holds up in "the street remembers".</summary>
        public Transform BeaLantern { get; private set; }

        /// <summary>The children walking past Pip's dark porch in the opening (empty outside that beat).</summary>
        public int WalkingChildren => _walking.Count;

        /// <summary>The moving box Pip carries indoors in the opening (null outside that beat).</summary>
        public Transform CarriedBox { get; private set; }

        /// <summary>June's old drawing in the ending's loft beat (null outside it).</summary>
        public Transform OldDrawing { get; private set; }

        /// <summary>The poses started since the last <see cref="Clear"/>, by clip name (tests).</summary>
        public List<string> Played { get; } = new List<string>();

        public CaseEndingPoses(CaseDirector director, GameBootstrap game)
        {
            _director = director;
            _game = game;
        }

        private ModelKit Lanterns => _lanterns ??= _game.Materials != null ? PaperLanternArt.Kit(_game.Materials) : null;

        // ----------------------------------------------------------------------------------------------- the fold

        /// <summary>Pip at the lantern table folds a bat lantern; it shows in her hand, then lies on the table.</summary>
        public void Fold()
        {
            var pip = _game.Pip;
            var table = _director.Living != null && _director.Living.Set != null ? _director.Living.Set.TableArt : null;
            float correction = _game.Environment != null ? _game.Environment.ModelYawCorrection : 0f;
            var tableAt = table != null
                ? new StagePoint(table.position.x, table.position.y, table.position.z)
                : new StagePoint(LivingStreetLayout.TableX, 0f, LivingStreetLayout.TableZ);
            var spot = LanternPoseStaging.FoldStand(tableAt, LivingStreetLayout.TableYaw + correction);
            Place(pip, spot);
            if (PlayPip(PipClips.FoldLantern))
            {
                Played.Add(PipClips.FoldLantern);
            }

            var bat = SpawnBat(LanternArt.Orange);
            if (bat == null)
            {
                return;
            }

            FoldedBat = bat.transform;
            var fingers = ModelKit.FindDeep(pip.transform, "Fingers_L");
            var turned = Quaternion.Euler(0f, spot.FacingYaw + 180f, 0f);
            Quaternion prefab = bat.transform.rotation; // spawned unturned: the FBX root's own rotation
            var laid = LanternPoseStaging.FoldLaid(spot);
            float seconds = Case01PoseArt.FoldLantern.Seconds;
            _riders.Add(new Rider(bat.transform, u =>
            {
                if (u < Case01PoseArt.FoldShow || fingers == null)
                {
                    return false;
                }

                if (u < Case01PoseArt.FoldSetDown)
                {
                    bat.transform.SetPositionAndRotation(fingers.position + Vector3.down * Case01PoseArt.FoldRingAlongFingers, turned * prefab);
                }
                else
                {
                    // On its back on the table top, its face up, the body away from Pip.
                    bat.transform.SetPositionAndRotation(new Vector3(laid.X, laid.Y + 0.05f, laid.Z),
                        turned * Quaternion.AngleAxis(90f, Vector3.right) * prefab);
                }

                return true;
            }, seconds));
        }

        // ----------------------------------------------------------------------------------------------- the window

        /// <summary>June at her own window hangs the bat lantern on the hook in its head.</summary>
        public void Hang()
        {
            var june = _director.Cast != null ? _director.Cast.June : null;
            if (june == null)
            {
                return;
            }

            var spot = LanternPoseStaging.HangStand(LanternPoseStaging.JuneWindowHook, LanternPoseStaging.JuneWindowYaw);
            june.enabled = false; // no greeting wave or head turn over the pose
            june.StopLooking();
            june.transform.SetPositionAndRotation(V(spot.Position), Quaternion.Euler(0f, spot.FacingYaw, 0f));
            if (june.Avatar != null && june.Avatar.PlayOneShot(CharacterClips.HangLantern))
            {
                Played.Add(CharacterClips.HangLantern);
            }

            var bat = SpawnBat(LanternArt.Orange);
            if (bat == null)
            {
                return;
            }

            HungBat = bat.transform;
            var fingers = june.Avatar != null ? june.Avatar.Find("Fingers_R") : null;
            // Facing out of her window, as the street will see it.
            var turned = Quaternion.Euler(0f, spot.FacingYaw + 180f, 0f);
            Quaternion prefab = bat.transform.rotation; // spawned unturned: the FBX root's own rotation
            var hook = V(LanternPoseStaging.JuneWindowHook);
            _riders.Add(new Rider(bat.transform, u =>
            {
                if (u < Case01PoseArt.HangShow)
                {
                    return false;
                }

                Vector3 at = u < Case01PoseArt.HangRelease && fingers != null
                    ? fingers.position + Vector3.down * Case01PoseArt.HangRingDrop
                    : hook;
                bat.transform.SetPositionAndRotation(at, turned * prefab);
                return true;
            }, Case01PoseArt.HangLantern.Seconds));
        }

        // ----------------------------------------------------------------------------------------------- the loft

        /// <summary>
        /// The reveal's loft beat: June sits on a stool at her lookout with her star paper on her knees (StarPaper), then
        /// looks up from it (StarPaperLookUp at <paramref name="lookUpAt"/> seconds). The paper rides her left hand with
        /// the placement the contract gives at StarPaper frame 0 (Case01PoseArt.StarPaper*). It exists only in this beat.
        /// </summary>
        public void JuneStarPaper(float lookUpAt, float seconds) => JuneSeated(lookUpAt, seconds, Case01Art.JuneStarPaper);

        /// <summary>
        /// The ending's seed: June on her stool in the loft unfolds her old drawing with the owl crest, the same seated pose
        /// and hold as the star paper (the two sheets share their art's orientation), and looks up as she asks.
        /// </summary>
        public void JuneDrawing(float lookUpAt, float seconds) => JuneSeated(lookUpAt, seconds, Case01Art.JuneOldDrawing);

        private void JuneSeated(float lookUpAt, float seconds, string sheet)
        {
            var june = _director.Cast != null ? _director.Cast.June : null;
            if (june == null)
            {
                return;
            }

            var seat = LanternWorld.JuneLookout;
            var at = V(seat.Position);
            var facing = Quaternion.Euler(0f, seat.FacingYaw, 0f);
            june.enabled = false; // no greeting wave or head turn over the pose
            june.StopLooking();
            june.transform.SetPositionAndRotation(at, facing);

            // A plain wooden stool under her: the clip's seat is 0.30 m up, its centre 0.03 m behind her root.
            var stool = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stool.name = "JuneStool";
            Object.Destroy(stool.GetComponent<Collider>());
            stool.transform.SetPositionAndRotation(at + facing * new Vector3(0f, Case01PoseArt.JuneSeatHeight * 0.5f, -Case01PoseArt.JuneSeatBehind),
                facing);
            stool.transform.localScale = new Vector3(0.38f, Case01PoseArt.JuneSeatHeight, 0.32f);
            if (_game.Materials != null)
            {
                stool.GetComponent<Renderer>().sharedMaterial = _game.Materials.Get(new Color(0.36f, 0.24f, 0.16f));
            }

            _spawned.Add(stool);
            Stool = stool.transform;

            var avatar = june.Avatar;
            if (avatar == null)
            {
                return;
            }

            float blend = avatar.BlendRate;
            avatar.BlendRate = 1000f; // the cut lands on her seated, not on a stand-to-sit blend
            avatar.PlayLoop(CharacterClips.StarPaper);
            if (avatar.Loop == CharacterClips.StarPaper)
            {
                Played.Add(CharacterClips.StarPaper);
            }

            var paper = _director.Props != null ? _director.Props.SpawnProp(sheet) : null;
            var hand = avatar.Find("Hand_L");
            if (paper == null || hand == null || !Sample(avatar, Case01PoseArt.JuneModel, CharacterClips.StarPaper, 0f))
            {
                if (paper != null)
                {
                    Object.Destroy(paper);
                }

                return;
            }

            // Tilted up toward her (normal up 0.78, back 0.62), its long side across her lap, its middle at the contract's
            // point (the placement Case01PoseCaptureTests 139e reviewed); then carried by her left hand.
            Vector3 normal = (Vector3.up * 0.78f - (facing * Vector3.forward) * 0.62f).normalized;
            Vector3 across = -(facing * Vector3.right);
            paper.transform.SetPositionAndRotation(
                at + facing * new Vector3(-Case01PoseArt.StarPaperLeft, Case01PoseArt.StarPaperHeight, Case01PoseArt.StarPaperForward),
                Quaternion.LookRotation(-normal, Vector3.Cross(-normal, across)));
            paper.transform.SetParent(hand, true);
            _spawned.Add(paper);
            if (sheet == Case01Art.JuneOldDrawing)
            {
                OldDrawing = paper.transform;
            }
            else
            {
                StarPaper = paper.transform;
            }

            bool lookedUp = false;
            _riders.Add(new Rider(paper.transform, u =>
            {
                if (!lookedUp && u * seconds >= lookUpAt)
                {
                    lookedUp = true;
                    avatar.BlendRate = blend;
                    if (avatar.PlayOneShot(CharacterClips.StarPaperLookUp))
                    {
                        Played.Add(CharacterClips.StarPaperLookUp);
                    }
                }

                return true;
            }, seconds));
        }

        // ----------------------------------------------------------------------------------------------- the street

        /// <summary>
        /// "The street remembers": three children in costume wait at the foot of Pip's steps (the living street's porch
        /// row), pails up, and ring her bell; one waves.
        /// </summary>
        public void PorchGroup()
        {
            ClearPorch();
            var materials = _game.Materials;
            if (materials == null)
            {
                return;
            }

            var factory = new CrowdKitBodyFactory();
            string[] looks = { "GhostKid", "BeeKid", "CatKid" };
            for (int i = 0; i < looks.Length; i++)
            {
                var body = factory.Create(new WalkerLook(looks[i]), null, materials);
                if (body == null)
                {
                    continue;
                }

                CrowdClock.PorchSlot(i, looks.Length, out float x, out float z, out float yaw);
                body.Root.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
                _spawned.Add(body.Root.gameObject);
                _porch.Add(new PorchChild
                {
                    Body = body,
                    Pose = new WalkerPose { X = x, Z = z, Yaw = yaw, Clip = i == 1 ? WalkerClip.Wave : WalkerClip.HoldPail },
                    Delay = 0.15f * i,
                });
            }

            _bellIn = 0.5f;
        }

        /// <summary>
        /// The opening: a trick-or-treat group (two children and a grown-up) walks east along the lane's south sidewalk,
        /// stops and turns to look at Pip's dark porch, and walks on past it (<see cref="C01Cutscenes.WalkPastFrom"/>). They
        /// are gone after <paramref name="seconds"/>, so no later shot of the lane finds them.
        /// </summary>
        public void WalkingGroup(float seconds)
        {
            ClearWalking();
            var materials = _game.Materials;
            if (materials == null)
            {
                return;
            }

            var factory = new CrowdKitBodyFactory();
            string[] looks = { "RobotKid", "QueenKid", "SkeletonGrownUp" };
            for (int i = 0; i < looks.Length; i++)
            {
                var body = factory.Create(new WalkerLook(looks[i]), null, materials);
                if (body == null)
                {
                    continue;
                }

                _spawned.Add(body.Root.gameObject);
                _walking.Add(new PorchChild { Body = body, Delay = i });
            }

            _walkingTime = 0f;
            _walkingSeconds = seconds;
            TickWalking(0f);
        }

        /// <summary>Walking speed of the walk-past group, and how long it stands looking at the dark porch.</summary>
        public const float WalkPastSpeed = 1.3f;

        public const float WalkPastLook = 0.8f;

        private static readonly float[] WalkPastBehind = { 0f, 0.8f, 1.75f };
        private static readonly float[] WalkPastAcross = { 0f, 0.4f, -0.15f };

        private void TickWalking(float dt)
        {
            if (_walkingTime < 0f)
            {
                return;
            }

            _walkingTime += dt;
            if (_walkingTime > _walkingSeconds)
            {
                ClearWalking();
                return;
            }

            var from = C01Cutscenes.WalkPastFrom;
            var glance = C01Cutscenes.WalkPastGlance;
            var to = C01Cutscenes.WalkPastTo;
            float lookAt = (glance.X - from.X) / WalkPastSpeed;
            float t = _walkingTime;
            bool looking = t >= lookAt && t < lookAt + WalkPastLook;
            float walked = WalkPastSpeed * (t < lookAt ? t : looking ? lookAt : t - WalkPastLook);
            float lead = Mathf.Min(from.X + walked, to.X);
            foreach (var child in _walking)
            {
                if (child.Body == null || child.Body.Root == null)
                {
                    continue;
                }

                int i = Mathf.Clamp((int)child.Delay, 0, WalkPastBehind.Length - 1);
                float yaw = looking ? 180f : 90f; // the porch is to the south; the lane runs east
                var root = child.Body.Root;
                float turned = Mathf.MoveTowardsAngle(root.eulerAngles.y, yaw, dt > 0f ? 420f * dt : 360f);
                root.SetPositionAndRotation(new Vector3(lead - WalkPastBehind[i], 0f, from.Z + WalkPastAcross[i]),
                    Quaternion.Euler(0f, turned, 0f));
                child.Time += dt;
                var pose = new WalkerPose
                {
                    X = root.position.x, Z = root.position.z, Yaw = turned, Clip = WalkerClip.Locomotion,
                    Speed = looking || lead >= to.X ? 0f : WalkPastSpeed, ClipTime = child.Time,
                };
                child.Body.Animate(child.Time, pose, dt);
            }
        }

        /// <summary>The drawing's beat has ended: the drawing is put away.</summary>
        public void EndDrawing()
        {
            if (OldDrawing != null)
            {
                _spawned.Remove(OldDrawing.gameObject);
                Object.Destroy(OldDrawing.gameObject);
                OldDrawing = null;
            }
        }

        /// <summary>
        /// The ending's thanks: June, the bat lantern hung, turns round from her window to face into the loft and says
        /// her thanks shyly (ShyHello).
        /// </summary>
        public void JuneTurnsToThank()
        {
            var june = _director.Cast != null ? _director.Cast.June : null;
            if (june == null)
            {
                return;
            }

            var spot = LanternPoseStaging.HangStand(LanternPoseStaging.JuneWindowHook, LanternPoseStaging.JuneWindowYaw);
            june.enabled = false;
            june.StopLooking();
            june.transform.SetPositionAndRotation(V(spot.Position), Quaternion.Euler(0f, spot.FacingYaw + 180f, 0f));
            if (june.Avatar != null && june.Avatar.PlayOneShot(CharacterClips.ShyHello))
            {
                Played.Add(CharacterClips.ShyHello);
            }
        }

        /// <summary>The walk-past group's beat has ended: the group is gone from the lane.</summary>
        public void EndWalking() => ClearWalking();

        private void ClearWalking()
        {
            foreach (var child in _walking)
            {
                if (child.Body != null && child.Body.Root != null)
                {
                    _spawned.Remove(child.Body.Root.gameObject);
                    Object.Destroy(child.Body.Root.gameObject);
                }
            }

            _walking.Clear();
            _walkingTime = -1f;
        }

        /// <summary>
        /// The opening: Pip carries a moving box in both arms, held against her chest, until she has gone indoors
        /// (<paramref name="seconds"/>).
        /// </summary>
        public void PipBox(float seconds)
        {
            var pip = _game.Pip;
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "PipMovingBox";
            Object.Destroy(box.GetComponent<Collider>());
            // Wider than she is, so it reads from behind as she carries it in.
            box.transform.localScale = new Vector3(0.56f, 0.36f, 0.36f);
            var tape = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tape.name = "PipMovingBoxTape";
            Object.Destroy(tape.GetComponent<Collider>());
            tape.transform.SetParent(box.transform, false);
            tape.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            tape.transform.localScale = new Vector3(0.22f, 0.03f, 1.02f);
            if (_game.Materials != null)
            {
                box.GetComponent<Renderer>().sharedMaterial = _game.Materials.Get(new Color(0.66f, 0.47f, 0.29f));
                tape.GetComponent<Renderer>().sharedMaterial = _game.Materials.Get(new Color(0.85f, 0.74f, 0.52f));
            }

            foreach (var r in box.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            _spawned.Add(box);
            CarriedBox = box.transform;

            // Chest height from her figure as it stands now (the cape and hood included).
            float height = 1f;
            var bounds = ModelKit.RendererBounds(pip.gameObject);
            if (bounds.size.y > 0.3f)
            {
                height = bounds.max.y - pip.transform.position.y;
            }

            _riders.Add(new Rider(box.transform, u =>
            {
                if (u >= 1f)
                {
                    return false;
                }

                var t = pip.transform;
                box.transform.SetPositionAndRotation(t.position + Vector3.up * (height * 0.55f) + t.forward * 0.26f, t.rotation);
                return true;
            }, seconds));
        }

        /// <summary>"The street remembers": Bea holds up her new paper lantern (a plum cat) in her left hand as she waves.</summary>
        public void BeaHoldsLantern()
        {
            var bea = _game.Witnesses != null ? _game.Witnesses.Bea : null;
            var avatar = bea != null ? bea.Avatar : null;
            var hand = avatar != null ? avatar.Find("Fingers_L") ?? avatar.Find("Hand_L") : null;
            if (hand == null)
            {
                return;
            }

            var lantern = SpawnBat(LanternArt.Plum, LanternArt.Cat);
            if (lantern == null)
            {
                return;
            }

            BeaLantern = lantern.transform;
            Quaternion prefab = lantern.transform.rotation;
            // Its top (ring) under her fingers, wherever the model's origin is.
            lantern.SetActive(true);
            float top = ModelKit.RendererBounds(lantern).max.y - lantern.transform.position.y;
            lantern.SetActive(false);
            _riders.Add(new Rider(lantern.transform, u =>
            {
                // It hangs by its ring from her fingers, its face toward where she faces.
                lantern.transform.SetPositionAndRotation(hand.position + Vector3.down * (top + 0.02f),
                    Quaternion.Euler(0f, bea.transform.eulerAngles.y + 180f, 0f) * prefab);
                return true;
            }, 4f));
        }

        private void TickPorch(float dt)
        {
            for (int i = 0; i < _porch.Count; i++)
            {
                var child = _porch[i];
                if (child.Body == null || child.Body.Root == null)
                {
                    continue;
                }

                child.Time += dt;
                var pose = child.Pose;
                pose.ClipTime = Mathf.Max(0f, child.Time - child.Delay);
                child.Body.Animate(child.Time, pose, dt);
            }

            if (_bellIn > 0f)
            {
                _bellIn -= dt;
                if (_bellIn <= 0f)
                {
                    AudioCues.Doorbell();
                }
            }
        }

        private void ClearPorch()
        {
            _porch.Clear();
            _bellIn = -1f;
        }

        private sealed class PorchChild
        {
            public CrowdBody Body;
            public WalkerPose Pose;
            public float Delay;
            public float Time;
        }

        // ----------------------------------------------------------------------------------------------- the badge

        /// <summary>Aunt Kit kneels behind Pip and pins the badge on her cape; Pip stands still in front of her.</summary>
        public void Pin()
        {
            var kit = _director.Cast != null ? _director.Cast.Kit : null;
            var pip = _game.Pip.transform;
            if (kit == null)
            {
                return;
            }

            _pinStarted = true;
            if (!_kitSaved)
            {
                _kit = kit;
                _kitPosition = kit.transform.position;
                _kitRotation = kit.transform.rotation;
                _kitEnabled = kit.enabled;
                _kitSaved = true;
            }

            var spot = LanternPoseStaging.KitPin(new CastSpot(pip.position.x, pip.position.y, pip.position.z, pip.eulerAngles.y));
            kit.gameObject.SetActive(true);
            kit.enabled = false; // Pip is right in front of her: no greeting wave over the pose
            kit.StopLooking();
            kit.transform.SetPositionAndRotation(V(spot.Position), Quaternion.Euler(0f, spot.FacingYaw, 0f));

            var set = _director.Props;
            var avatar = kit.Avatar;
            var hand = avatar != null ? avatar.Find("Hand_L") : null;
            var badge = set != null ? set.SpawnBadge(null) : null;
            if (badge != null && hand != null && SampleKit(avatar, Case01PoseArt.PinAt))
            {
                // The badge rides her left hand with the placement it has at the press, where it meets the cape.
                Vector3 pinPosition;
                Quaternion pinRotation;
                if (set.Badge != null)
                {
                    pinPosition = set.Badge.position;
                    pinRotation = set.Badge.rotation;
                }
                else
                {
                    pinPosition = pip.position + Vector3.up * Case01Art.BadgeHeight - pip.forward * Case01Art.BadgeBehind;
                    pinRotation = pip.rotation * badge.transform.rotation;
                }

                Vector3 local = hand.InverseTransformPoint(pinPosition);
                Quaternion localRotation = Quaternion.Inverse(hand.rotation) * pinRotation;
                _spawned.Add(badge);
                CarriedBadge = badge.transform;
                set.HoldBadge(true);
                _riders.Add(new Rider(badge.transform, u =>
                {
                    if (u >= Case01PoseArt.PinAt)
                    {
                        // Pressed on: the cape's own badge from now on.
                        set.HoldBadge(false);
                        return false;
                    }

                    badge.transform.SetPositionAndRotation(hand.TransformPoint(local), hand.rotation * localRotation);
                    return true;
                }, Case01PoseArt.PinBadge.Seconds));
            }
            else if (badge != null)
            {
                Object.Destroy(badge);
            }

            if (avatar != null && avatar.PlayOneShot(CharacterClips.PinBadge))
            {
                Played.Add(CharacterClips.PinBadge);
            }

        }

        /// <summary>Kit's bones at PinBadge time <paramref name="u"/> (the graph plays on from the next frame).</summary>
        private static bool SampleKit(NpcAvatar avatar, float u) => Sample(avatar, Case01PoseArt.KitModel, CharacterClips.PinBadge, u);

        /// <summary>The bones of <paramref name="model"/>'s <paramref name="clipName"/> at normalised time <paramref name="u"/>.</summary>
        private static bool Sample(NpcAvatar avatar, string model, string clipName, float u)
        {
            foreach (var clip in Resources.LoadAll<AnimationClip>(NpcAvatar.PathFor(model)))
            {
                if (clip != null && PipClips.CleanClipName(clip.name) == clipName && avatar.Model != null)
                {
                    clip.SampleAnimation(avatar.Model.gameObject, Mathf.Clamp01(u) * clip.length);
                    return true;
                }
            }

            return false;
        }

        // ----------------------------------------------------------------------------------------------- frames

        public void Tick(float dt)
        {
            for (int i = _riders.Count - 1; i >= 0; i--)
            {
                var rider = _riders[i];
                if (rider.Prop == null)
                {
                    _riders.RemoveAt(i);
                    continue;
                }

                rider.Time += dt;
                float u = rider.Seconds > 0f ? rider.Time / rider.Seconds : 1f;
                bool shown = rider.Place(u);
                if (rider.Prop.gameObject.activeSelf != shown)
                {
                    rider.Prop.gameObject.SetActive(shown);
                }
            }

            TickPorch(dt);
            TickWalking(dt);
        }

        /// <summary>
        /// Everything back as the facts say: the props gone, Aunt Kit where she was, and the cape's badge shown once the
        /// pin has started (before it, the badge stays held for the ceremony: <see cref="LanternSet.HoldBadge"/>).
        /// </summary>
        public void Clear()
        {
            _riders.Clear();
            ClearPorch();
            ClearWalking();
            foreach (var go in _spawned)
            {
                if (go != null)
                {
                    Object.Destroy(go);
                }
            }

            _spawned.Clear();
            FoldedBat = null;
            HungBat = null;
            CarriedBadge = null;
            StarPaper = null;
            Stool = null;
            BeaLantern = null;
            CarriedBox = null;
            OldDrawing = null;
            Played.Clear();
            if (_pinStarted)
            {
                _director.Props?.HoldBadge(false);
            }

            _pinStarted = false;
            if (_kitSaved && _kit != null)
            {
                _kit.transform.SetPositionAndRotation(_kitPosition, _kitRotation);
                _kit.enabled = _kitEnabled;
            }

            _kitSaved = false;
            _kit = null;
        }

        private GameObject SpawnBat(string colour, string shape = LanternArt.Bat)
        {
            var kit = Lanterns;
            var bat = kit != null ? PaperLanternArt.SpawnLantern(kit, shape, colour, null, Vector3.zero) : null;
            if (bat == null)
            {
                return null;
            }

            foreach (var r in bat.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            foreach (var c in bat.GetComponentsInChildren<Collider>(true))
            {
                Object.Destroy(c);
            }

            bat.SetActive(false);
            _spawned.Add(bat);
            return bat;
        }

        private bool PlayPip(string clip)
        {
            var avatar = _game.Pip.GetComponent<PipAvatar>();
            return avatar != null && avatar.Animator != null && avatar.Animator.PlayOneShot(clip);
        }

        private static void Place(PipMotor pip, CastSpot spot)
        {
            pip.Teleport(V(spot.Position) + Vector3.up * 0.02f);
            pip.transform.rotation = Quaternion.Euler(0f, spot.FacingYaw, 0f);
        }

        private static Vector3 V(StagePoint p) => new Vector3(p.X, p.Y, p.Z);

        private sealed class Rider
        {
            public Rider(Transform prop, System.Func<float, bool> place, float seconds)
            {
                Prop = prop;
                Place = place;
                Seconds = seconds;
            }

            public Transform Prop { get; }

            /// <summary>Puts the prop where the clip has it at normalised time u; false hides it.</summary>
            public System.Func<float, bool> Place { get; }

            public float Seconds { get; }

            public float Time { get; set; }
        }
    }
}
