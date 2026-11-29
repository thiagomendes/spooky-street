using System;
using System.Collections.Generic;
using SpookyStreet.App;
using SpookyStreet.CameraSystem;
using SpookyStreet.Core.Animation;
using SpookyStreet.Case;
using SpookyStreet.Controls;
using SpookyStreet.Core.Art;
using SpookyStreet.Core.Audio;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Player;
using UnityEngine;
using WalkKeys = SpookyStreet.Core.Localization.LocalizationKeys.LanternWalk;

namespace SpookyStreet.LivingStreet
{
    /// <summary>
    /// The Lantern Walk in play (docs/living-street.md §4.3, docs/living-street-lantern-walk.md): Coach Amara and the
    /// lantern children on their loop (<see cref="LanternWalkClock"/>, bodies in the crowd's budget), Pip joining by
    /// walking up to her spot or with Join, walked along in the line with no steering test (her motor gets a scripted
    /// stick toward her moving spot, <see cref="LanternWalkFollow"/>), stepping out with Step out or a clear push of the
    /// stick, the end cheer, the spot Amara saves her and the children waving afterwards. Amara's lines are captions. A
    /// case question always wins the screen: a cutscene, the notebook or a conversation steps her out of the line.
    /// </summary>
    public sealed partial class LivingStreetStage
    {
        /// <summary>The crowd re-reads which doors the walk will pass this often (seconds; the walk is known ahead).</summary>
        public const float CrossingCheckSeconds = 0.5f;

        private readonly List<LanternWalkEvent> _walkEvents = new List<LanternWalkEvent>();
        private readonly HashSet<string> _walkCrosses = new HashSet<string>();
        private Func<string, bool> _walkCrossesFn;
        private readonly StepOutGesture _stepOut = new StepOutGesture();
        private GameInput _controls;
        private PipMotor _motor;
        private Camera _lens;
        private CameraRig _rig;
        private float _crossingClock;
        private ExtraUseTarget _joinTarget;
        private ExtraUseTarget _stepOutTarget;

        /// <summary>The Lantern Walk's clock (the crowd view poses its walkers).</summary>
        public LanternWalkClock Walk { get; private set; }

        /// <summary>How many lantern children walk: the game reads it from the street's solved cases (stamp data).</summary>
        public Func<int> WalkLanterns { get; set; }

        /// <summary>True while Pip walks in the line.</summary>
        public bool InWalk => Walk != null && Walk.PipInLine;

        /// <summary>Times Pip joined and stepped out this session (tests).</summary>
        public int WalkJoins { get; private set; }

        public int WalkLeaves { get; private set; }

        /// <summary>Walks Pip finished with the end cheer this session (tests; never shown).</summary>
        public int WalksFinished { get; private set; }

        /// <summary>Little cheers asked for (a treat dropped, the walk's end; tests).</summary>
        public int KidCheers { get; private set; }

        /// <summary>Waves the children gave Pip this session (tests).</summary>
        public int WalkWaves { get; private set; }

        /// <summary>The last Amara line shown (tests).</summary>
        public string LastWalkLine { get; private set; }

        private void BuildWalk(GameBootstrap game)
        {
            _controls = game.Controls;
            _motor = game.Pip;
            _rig = game.CameraRig;
            _lens = game.CameraRig != null ? game.CameraRig.OutputCamera : null;
            Walk = new LanternWalkClock();
            Walk.SetLanterns(LanternWalkRules.BaseLanterns);
            Crowd.AddWalk(Walk, game.Materials, new CrowdKitBodyFactory());

            _joinTarget = new ExtraUseTarget
            {
                VerbKey = WalkKeys.VerbJoin,
                IconName = UiSpriteCatalog.IconTalk,
                Offered = feet => Allowed() && !InWalk && Walk.JoinOffered(feet.x, feet.z),
                Interact = () => JoinWalk(),
            };
            _stepOutTarget = new ExtraUseTarget
            {
                VerbKey = WalkKeys.VerbStepOut,
                IconName = UiSpriteCatalog.IconTalk,
                Offered = feet => Allowed() && InWalk,
                Interact = () => LeaveWalk(),
            };
            UpdateWalkMarkers();
        }

        /// <summary>The walk's prompts, after the doors', the table's and the porch's (theirs win where both are in reach).</summary>
        private void AddWalkTargets()
        {
            Targets.Add(_joinTarget);
            Targets.Add(_stepOutTarget);
        }

        /// <summary>Pip takes her spot in the line (the Join button; tests call it).</summary>
        public bool JoinWalk()
        {
            if (Walk == null || !Walk.Join(_walkEvents))
            {
                return false;
            }

            OnWalkEvents(_pip != null ? _pip.position : Vector3.zero);
            return true;
        }

        /// <summary>Pip steps out of the line (the Step out button or a push of the stick; tests call it).</summary>
        public bool LeaveWalk()
        {
            if (Walk == null || !Walk.Leave(_walkEvents))
            {
                return false;
            }

            OnWalkEvents(_pip != null ? _pip.position : Vector3.zero);
            return true;
        }

        /// <summary>The walk's inputs for this frame, and the doors its line will pass (the crowd keeps them free).</summary>
        private LanternWalkInputs WalkInputs(float dt, Vector3 pip, Vector3 moved, bool frozen, ref CrowdInputs crowd)
        {
            if (Walk == null)
            {
                return default;
            }

            Walk.SetLanterns(WalkLanterns != null ? WalkLanterns() : LanternWalkRules.BaseLanterns);
            _crossingClock -= dt;
            if (_crossingClock <= 0f)
            {
                _crossingClock = CrossingCheckSeconds;
                Walk.DoorsCrossedSoon(_walkCrosses);
            }

            crowd.WalkCrosses = _walkCrossesFn ??= _walkCrosses.Contains;

            // A case question wins the screen: a cutscene, the notebook or a conversation steps Pip out of the line.
            if (InWalk && (frozen || !Allowed()))
            {
                Walk.Leave(_walkEvents);
            }

            return new LanternWalkInputs
            {
                PipX = pip.x,
                PipZ = pip.z,
                PipVX = moved.magnitude < 12f ? moved.x : 0f,
                PipVZ = moved.magnitude < 12f ? moved.z : 0f,
                // Walking up to the line joins only while the child may play (never during a cutscene or the notebook).
                PipOutside = crowd.PipOutside && Allowed() && !frozen,
                Frozen = frozen,
            };
        }

        /// <summary>After the walk's step: its events, Pip walked along her spot, the stick's step out, the prompts' places.</summary>
        private void AfterWalk(float dt, Vector3 pip)
        {
            if (Walk == null)
            {
                return;
            }

            OnWalkEvents(pip);
            if (InWalk && dt > 0f && _controls != null)
            {
                float stick = _controls.ReadPlayerMove().magnitude;
                if (_stepOut.Update(stick, dt))
                {
                    LeaveWalk();
                }
            }

            FollowSpot(pip, dt);
            UpdateWalkMarkers();
        }

        /// <summary>Walks Pip toward her spot through her own motor (camera-space stick), or lets go of the stick.</summary>
        private void FollowSpot(Vector3 pip, float dt)
        {
            if (_rig != null)
            {
                // In the line the camera eases round behind the line's heading (Pip walks last: nobody between the lens
                // and her).
                if (InWalk)
                {
                    Walk.PipSpot(out _, out _, out float lineYaw, out _, out _);
                    _rig.KeepBehindYaw = lineYaw;
                }
                else
                {
                    _rig.KeepBehindYaw = null;
                }
            }

            if (_controls == null || _pip == null)
            {
                return;
            }

            if (!InWalk)
            {
                if (_motor != null)
                {
                    _motor.FaceYawOverride = null;
                }

                if (_controls.PlayerMoveMuted)
                {
                    _controls.PlayerMoveMuted = false;
                    _controls.ScriptedMove = Vector2.zero;
                }

                return;
            }

            _controls.PlayerMoveMuted = true;
            Walk.PipSpot(out float sx, out float sz, out float yaw, out float vx, out float vz);
            if (_motor != null)
            {
                // She faces the way the line goes, walking or standing (her motor turns her; walls still win).
                _motor.FaceYawOverride = yaw;
                _faceYaw = float.NaN;
            }

            float max = _motor != null && _motor.TuningData != null ? _motor.TuningData.MaxSpeed : 4f;
            LanternWalkFollow.Steer(pip.x, pip.z, sx, sz, vx, vz, max, out float mx, out float mz);
            if (Mathf.Abs(mx) + Mathf.Abs(mz) < 1e-4f)
            {
                _controls.ScriptedMove = Vector2.zero;
                return;
            }

            Transform lens = _lens != null ? _lens.transform : null;
            Vector3 forward = lens != null ? Vector3.ProjectOnPlane(lens.forward, Vector3.up) : Vector3.forward;
            if (forward.sqrMagnitude < 1e-4f && lens != null)
            {
                forward = Vector3.ProjectOnPlane(lens.up, Vector3.up);
            }

            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            var dir = new Vector3(mx, 0f, mz);
            _controls.ScriptedMove = new Vector2(Vector3.Dot(dir, right), Vector3.Dot(dir, forward));

        }

        private void UpdateWalkMarkers()
        {
            if (Walk == null)
            {
                return;
            }

            Walk.PipSpot(out float sx, out float sz, out _, out _, out _);
            if (_joinTarget != null)
            {
                _joinTarget.Marker = new Vector3(sx, 1.6f, sz);
            }

            if (_stepOutTarget != null && _pip != null)
            {
                _stepOutTarget.Marker = _pip.position + Vector3.up * 1.7f;
            }
        }

        private void OnWalkEvents(Vector3 pip)
        {
            foreach (var e in _walkEvents)
            {
                OnWalkEvent(e, pip);
            }

            _walkEvents.Clear();
        }

        private Vector3 AmaraHead()
        {
            var amara = Crowd.WalkBodies.Count > 0 ? Crowd.WalkBodies[0].Root.position : Vector3.zero;
            return amara + Vector3.up * 1.9f;
        }

        private void OnWalkEvent(LanternWalkEvent e, Vector3 pip)
        {
            bool near = Near(pip, AmaraHead()) || InWalk;
            switch (e.Kind)
            {
                case LanternWalkEventKind.PipJoined:
                    WalkJoins++;
                    _stepOut.Reset();
                    _faceYaw = float.NaN;
                    if (_controls != null)
                    {
                        _controls.PlayerMoveMuted = true; // her own motor walks her from now on (no steering test)
                    }

                    if (_rig != null)
                    {
                        Walk.PipSpot(out _, out _, out float joinYaw, out _, out _);
                        _rig.KeepBehindYaw = joinYaw;
                        _rig.Recenter(); // the camera swings behind the line as she joins, as the recenter button does
                    }

                    Happened?.Invoke("Pip joined the Lantern Walk");
                    return;
                case LanternWalkEventKind.PipLeft:
                    WalkLeaves++;
                    if (_controls != null)
                    {
                        _controls.PlayerMoveMuted = false;
                        _controls.ScriptedMove = Vector2.zero;
                    }

                    if (_motor != null)
                    {
                        _motor.FaceYawOverride = null;
                    }

                    if (_rig != null)
                    {
                        _rig.KeepBehindYaw = null;
                    }

                    Happened?.Invoke("Pip stepped out of the Lantern Walk");
                    return;
                case LanternWalkEventKind.PipFinishedWalk:
                    WalksFinished++;
                    Try(() => _store?.Walk());
                    PlayPip(PipClips.Interact); // her cheer (a cheer clip of her own is still to come)
                    if (e.FirstWalk)
                    {
                        // Said a beat after the general cheer so both captions read.
                        _pendingWalkLine = LanternWalkRules.LineForEvent(e.Kind, true);
                        _pendingWalkLineAt = 1.6f;
                    }

                    Happened?.Invoke("Pip finished the Lantern Walk" + (e.FirstWalk ? " (first)" : ""));
                    return;
                case LanternWalkEventKind.Wave:
                    WalkWaves++;
                    Happened?.Invoke("walk child " + e.Walker + " waves to Pip");
                    return;
                case LanternWalkEventKind.Cheer:
                    if (near)
                    {
                        var body = Crowd.WalkBodies.Count > 2 ? Crowd.WalkBodies[2].Root.position : AmaraHead();
                        Cheer(body);
                    }

                    break;
            }

            string line = LanternWalkRules.LineForEvent(e.Kind, false);
            if (line != null && near)
            {
                LastWalkLine = line;
                Say(line, AmaraHead());
                Happened?.Invoke("Amara: " + line);
            }
        }

        private string _pendingWalkLine;
        private float _pendingWalkLineAt;

        private void TickPendingWalkLine(float dt)
        {
            if (_pendingWalkLine == null || dt <= 0f)
            {
                return;
            }

            _pendingWalkLineAt -= dt;
            if (_pendingWalkLineAt <= 0f)
            {
                LastWalkLine = _pendingWalkLine;
                Say(_pendingWalkLine, AmaraHead());
                Happened?.Invoke("Amara: " + _pendingWalkLine);
                _pendingWalkLine = null;
            }
        }

        /// <summary>A child's little cheer at <paramref name="at"/> (heard only near Pip; the game's audio keeps it under the case).</summary>
        private void Cheer(Vector3 at)
        {
            if (_pip != null && !Near(_pip.position, at))
            {
                return;
            }

            KidCheers++;
            AudioCues.KidCheer(at.x, at.y + 1f, at.z);
        }

        /// <summary>The walk forgets Pip's walks with a confirmed New game; the line closes her spot as it next walks.</summary>
        private void ResetWalk(bool newGame)
        {
            if (Walk == null)
            {
                return;
            }

            if (InWalk)
            {
                Walk.Leave(_walkEvents);
                _walkEvents.Clear();
            }

            if (_controls != null)
            {
                _controls.PlayerMoveMuted = false;
                _controls.ScriptedMove = Vector2.zero;
            }

            if (_motor != null)
            {
                _motor.FaceYawOverride = null;
            }

            if (_rig != null)
            {
                _rig.KeepBehindYaw = null;
            }

            if (newGame)
            {
                Walk.SetHasWalked(false);
            }

            _pendingWalkLine = null;
        }

        /// <summary>Distances from Pip to every walker outdoors (crowd and walk), for the murmur's level.</summary>
        public void WalkerDistances(Vector3 pip, List<float> into)
        {
            into.Clear();
            var crowd = Crowd.Clock.Poses;
            for (int i = 0; i < crowd.Count; i++)
            {
                into.Add(Flat(pip, crowd[i].X, crowd[i].Z));
            }

            if (Walk == null)
            {
                return;
            }

            for (int i = 0; i < Walk.WalkerCount; i++)
            {
                if (Walk.IsActive(i))
                {
                    into.Add(Flat(pip, Walk.Poses[i].X, Walk.Poses[i].Z));
                }
            }
        }

        /// <summary>The walk's footsteps: where the line's middle is, on what, and whether it walks now.</summary>
        public bool WalkSteps(out Vector3 at, out FootstepSurface surface)
        {
            at = Vector3.zero;
            surface = FootstepSurface.Grass;
            if (Walk == null || Walk.LeaderSpeed < 0.2f)
            {
                return false;
            }

            int middle = Math.Max(1, Walk.ActiveChildren / 2);
            var p = Walk.Poses[middle];
            at = new Vector3(p.X, p.Y + 0.1f, p.Z);
            surface = CrowdAudioMix.WalkSurface(p.X, p.Z);
            return true;
        }

        private static float Flat(Vector3 a, float x, float z)
        {
            float dx = a.x - x, dz = a.z - z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
