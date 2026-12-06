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
        public const float FieldOfView = 50f;

        private CinemachineCamera _camera;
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

            var cameraObject = new GameObject("BenchViewCamera");
            cameraObject.transform.SetParent(go.transform, false);
            EnvironmentSeat(out Vector3 eye);
            cameraObject.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(BenchLookAt - eye, Vector3.up));
            cameraObject.SetActive(false);
            var vcam = cameraObject.AddComponent<CinemachineCamera>();
            var lens = vcam.Lens;
            lens.FieldOfView = FieldOfView;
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

        /// <summary>Eye position on the bench seat (the free end, beside Mr. Vale).</summary>
        private static void EnvironmentSeat(out Vector3 eye)
        {
            var seat = LanternStage.Find(LanternStage.Bench).Position;
            eye = new Vector3(seat.X, CaseStage.BenchEyeHeight, seat.Z);
        }

        /// <summary>Case 01 "Lantern": from the bench Mr. Vale sees Pip's front path, all of it (the bench view).</summary>
        public static readonly Vector3 BenchLookAt = new Vector3(0f, 0.7f, -11.2f);

        /// <summary>The shot now showing (Bench, or a case shot such as the round window).</summary>
        public string Shot { get; private set; }

        /// <summary>The bench shot's name.</summary>
        public const string BenchShot = "bench";

        /// <summary>
        /// Holds a case shot from <paramref name="eye"/> toward <paramref name="lookAt"/> (the round window from the
        /// porch rail, the lane from the loft's window) the same way as the bench view: moving or time ends it.
        /// </summary>
        public void Begin(string shot, Vector3 eye, Vector3 lookAt, float fieldOfView, float seconds = HoldSeconds)
        {
            _camera.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(lookAt - eye, Vector3.up));
            var lens = _camera.Lens;
            lens.FieldOfView = fieldOfView;
            _camera.Lens = lens;
            Shot = shot;
            Active = true;
            _left = seconds;
            _pipAtStart = _pip.transform.position;
            _camera.gameObject.SetActive(true);
        }

        public void Begin()
        {
            EnvironmentSeat(out Vector3 eye);
            Begin(BenchShot, eye, BenchLookAt, FieldOfView);
        }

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
