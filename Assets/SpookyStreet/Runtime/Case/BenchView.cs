using System.Collections.Generic;
using SpookyStreet.Controls;
using SpookyStreet.Core.Case;
using SpookyStreet.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace SpookyStreet.Case
{
    /// <summary>
    /// "Sit and check the view" (spec §3/§4): a Cinemachine camera at a seated child's eye height on Mr. Vale's bench. It
    /// pans slowly along Pip's whole front path, from the sidewalk to her porch steps and door (what Vale watched all
    /// evening: nobody came up it), and rests there. It also holds the case's other shots (Look up, the window view). It
    /// takes over for <see cref="HoldSeconds"/> or until Pip moves, then blends back to the follow camera. Pip is not
    /// drawn while a shot holds: the camera is her own eyes. The hold runs on game time, so pause freezes it.
    /// </summary>
    public sealed class BenchView : MonoBehaviour
    {
        /// <summary>The bench view's whole hold: a short look at the path's sidewalk end, the pan, then the porch.</summary>
        public const float HoldSeconds = PanDelaySeconds + PanSeconds + 1.6f;

        /// <summary>How long Look up and the window view hold.</summary>
        public const float ShotHoldSeconds = 4.5f;

        /// <summary>The bench view rests on the path's sidewalk end this long before it pans.</summary>
        public const float PanDelaySeconds = 0.5f;

        /// <summary>The pan along the path, eased in and out.</summary>
        public const float PanSeconds = 3.0f;

        public const float BlendSeconds = 0.6f;
        private readonly List<Renderer> _hidden = new List<Renderer>();
        private bool _panning;
        private float _elapsed;
        private CinemachineCamera _camera;
        private Camera _output;
        private LanternShot _shot;
        private PipMotor _pip;
        private GameInput _input;
        private Vector3 _pipAtStart;
        private float _left;

        public bool Active { get; private set; }

        public Transform CameraTransform => _camera.transform;

        public static BenchView Create(Transform parent, PipMotor pip, GameInput input, Camera output)
        {
            var go = new GameObject("BenchView");
            go.transform.SetParent(parent, false);
            var view = go.AddComponent<BenchView>();
            view._pip = pip;
            view._input = input;
            view._output = output;

            var cameraObject = new GameObject("BenchViewCamera");
            cameraObject.transform.SetParent(go.transform, false);
            var bench = LanternShots.Bench;
            Vector3 eye = V(bench.Eye);
            cameraObject.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(V(bench.LookAt) - eye, Vector3.up));
            cameraObject.SetActive(false);
            var vcam = cameraObject.AddComponent<CinemachineCamera>();
            var lens = vcam.Lens;
            lens.FieldOfView = bench.VerticalFov(LanternShots.NarrowestAspect);
            lens.NearClipPlane = 0.1f;
            lens.FarClipPlane = 200f;
            vcam.Lens = lens;
            view._camera = vcam;

            var brain = output != null ? output.GetComponent<CinemachineBrain>() : null;
            if (brain != null)
            {
                brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, BlendSeconds);
            }

            return view;
        }

        /// <summary>The shot now showing (Bench, or a case shot such as the round window).</summary>
        public string Shot { get; private set; }

        /// <summary>The bench shot's name.</summary>
        public const string BenchShot = "bench";

        /// <summary>
        /// Holds one of case 01's shots (<see cref="LanternShots"/>: the bench view, Look up to the round window, the
        /// loft's view of Pip's porch): moving or time ends it. Its width is held on every screen; the lens's vertical
        /// angle follows the screen's aspect each frame (<see cref="LanternShot.VerticalFov"/>).
        /// </summary>
        public void Begin(LanternShot shot, float seconds = ShotHoldSeconds)
        {
            _panning = false;
            Show(shot);
            Shot = shot.Name;
            Active = true;
            _left = seconds;
            _elapsed = 0f;
            _pipAtStart = _pip.transform.position;
            _camera.gameObject.SetActive(true);
            HidePip(true);
        }

        /// <summary>The bench view: it pans along Pip's whole front path, sidewalk to steps, then rests on her porch.</summary>
        public void Begin()
        {
            Begin(LanternShots.BenchAt(0f), HoldSeconds);
            _panning = true;
        }

        /// <summary>How far along its pan the bench view is (0 the sidewalk end, 1 the porch); 1 for the other shots.</summary>
        public float PanProgress => _panning ? PanAt(_elapsed) : 1f;

        /// <summary>The look point of the shot now showing (tests).</summary>
        public Vector3 LookingAt => V(_shot.LookAt);

        /// <summary>Eased pan progress after <paramref name="elapsed"/> seconds of the hold.</summary>
        public static float PanAt(float elapsed)
        {
            float t = Mathf.Clamp01((elapsed - PanDelaySeconds) / PanSeconds);
            return t * t * (3f - 2f * t);
        }

        private void Show(LanternShot shot)
        {
            Vector3 eye = V(shot.Eye);
            _camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(V(shot.LookAt) - eye, Vector3.up));
            _shot = shot;
            FitLens();
        }

        /// <summary>Pip is not drawn while a shot holds (it is her view; at the rail her face would fill the lens).</summary>
        private void HidePip(bool hide)
        {
            if (!hide)
            {
                foreach (var r in _hidden)
                {
                    if (r != null)
                    {
                        r.forceRenderingOff = false;
                    }
                }

                _hidden.Clear();
                return;
            }

            if (_pip == null || _hidden.Count > 0)
            {
                return;
            }

            foreach (var r in _pip.GetComponentsInChildren<Renderer>())
            {
                if (!r.forceRenderingOff)
                {
                    r.forceRenderingOff = true;
                    _hidden.Add(r);
                }
            }
        }

        /// <summary>True while a shot keeps Pip from being drawn (tests).</summary>
        public bool PipHidden => _hidden.Count > 0;

        /// <summary>The screen's aspect (the output camera's), the narrowest supported when it is unknown.</summary>
        public float Aspect => _output != null && _output.aspect > 0f ? _output.aspect : LanternShots.NarrowestAspect;

        /// <summary>The lens's vertical angle now (tests).</summary>
        public float FieldOfView => _camera.Lens.FieldOfView;

        private void FitLens()
        {
            var lens = _camera.Lens;
            lens.FieldOfView = _shot.VerticalFov(Aspect);
            _camera.Lens = lens;
        }

        private static Vector3 V(StagePoint p) => new Vector3(p.X, p.Y, p.Z);

        public void End()
        {
            Active = false;
            Shot = null;
            _panning = false;
            _camera.gameObject.SetActive(false);
            HidePip(false);
        }

        private void OnDisable() => HidePip(false);

        private void Update()
        {
            if (!Active)
            {
                return;
            }

            FitLens(); // a rotated or resized screen keeps the shot's width
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return; // paused
            }

            _left -= dt;
            _elapsed += dt;
            if (_panning)
            {
                Show(LanternShots.BenchAt(PanAt(_elapsed)));
            }

            Vector3 moved = _pip.transform.position - _pipAtStart;
            moved.y = 0f;
            bool input = _input != null && _input.ReadMove().sqrMagnitude > 0.04f;
            if (_left <= 0f || input || moved.sqrMagnitude > 0.09f)
            {
                End();
            }
        }
    }
}
