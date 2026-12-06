using SpookyStreet.Controls;
using SpookyStreet.Core.Case;
using SpookyStreet.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace SpookyStreet.Case
{
    /// <summary>
    /// "Sit and check the view" (spec §3/§4): a fixed Cinemachine camera at a seated child's eye height on Mr. Vale's
    /// bench, framing the front door so the player sees what Vale could see (the door) and what the hedge hides (the
    /// side). It takes over for <see cref="HoldSeconds"/> or until Pip moves, then blends back to the follow camera.
    /// The hold runs on game time, so pause freezes it.
    /// </summary>
    public sealed class BenchView : MonoBehaviour
    {
        public const float HoldSeconds = 3f;
        public const float BlendSeconds = 0.6f;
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
        public void Begin(LanternShot shot, float seconds = HoldSeconds)
        {
            Vector3 eye = V(shot.Eye);
            _camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(V(shot.LookAt) - eye, Vector3.up));
            _shot = shot;
            FitLens();
            Shot = shot.Name;
            Active = true;
            _left = seconds;
            _pipAtStart = _pip.transform.position;
            _camera.gameObject.SetActive(true);
        }

        /// <summary>The bench view of Pip's front path.</summary>
        public void Begin() => Begin(LanternShots.Bench);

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
            _camera.gameObject.SetActive(false);
        }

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
