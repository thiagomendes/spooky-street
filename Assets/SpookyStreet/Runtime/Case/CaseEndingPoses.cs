using System.Collections.Generic;
using SpookyStreet.App;
using SpookyStreet.Characters;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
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

        /// <summary>The bat lantern Pip folds (null outside the fold beat or without the lantern art).</summary>
        public Transform FoldedBat { get; private set; }

        /// <summary>The bat lantern June hangs.</summary>
        public Transform HungBat { get; private set; }

        /// <summary>The copy of the badge Aunt Kit carries up to the press (destroyed at the press).</summary>
        public Transform CarriedBadge { get; private set; }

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
        private static bool SampleKit(NpcAvatar avatar, float u)
        {
            foreach (var clip in Resources.LoadAll<AnimationClip>(NpcAvatar.PathFor(Case01PoseArt.KitModel)))
            {
                if (clip != null && PipClips.CleanClipName(clip.name) == CharacterClips.PinBadge && avatar.Model != null)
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
        }

        /// <summary>Everything back as the facts say: the props gone, the cape's badge shown, Aunt Kit where she was.</summary>
        public void Clear()
        {
            _riders.Clear();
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
            Played.Clear();
            _director.Props?.HoldBadge(false);
            if (_kitSaved && _kit != null)
            {
                _kit.transform.SetPositionAndRotation(_kitPosition, _kitRotation);
                _kit.enabled = _kitEnabled;
            }

            _kitSaved = false;
            _kit = null;
        }

        private GameObject SpawnBat(string colour)
        {
            var kit = Lanterns;
            var bat = kit != null ? PaperLanternArt.SpawnLantern(kit, LanternArt.Bat, colour, null, Vector3.zero) : null;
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
