using System.Collections.Generic;
using SpookyStreet.App;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.Player;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpookyStreet.LivingStreet
{
    /// <summary>
    /// The side alley and the backyards in the world (docs/living-street-backyards.md; Core <see cref="BackyardsLayout"/>):
    /// the alley's flagstones, planters and lantern festoons, the two garden arches, the yards' fences and gates, the washing
    /// lines, the shed, the pumpkin patch, the compost bins, Pip's box fort, back stoop and moving-day washing, the swing tree,
    /// the garden lanterns and stepping stones, and the lawn behind the south row. Static pieces sit under one batched root
    /// (culled with the lanes by <see cref="StreetSectorCulling"/>, by their x); the colliders come from Core; the tyre swing
    /// is the one moving part (<see cref="TyreSwing"/>: it sways in the breeze and swings away when Pip runs into it). Without
    /// the models it falls back to plain boxes on the colliders (greybox), so the yards stay walkable.
    /// </summary>
    public sealed class BackyardsSet : MonoBehaviour
    {
        private readonly List<Transform> _art = new List<Transform>();
        private MaterialLibrary _materials;
        private Quaternion _swingRest;
        private Vector3 _lastPip;
        private bool _hasLastPip;

        /// <summary>Static, batched pieces (the culling sorts their renderers by x).</summary>
        public Transform StaticRoot { get; private set; }

        /// <summary>The colliders built from <see cref="BackyardsLayout.Colliders"/>.</summary>
        public Transform Colliders { get; private set; }

        /// <summary>The swing (rope and tyre), turned on its pivot every frame; null without the model.</summary>
        public Transform Swing { get; private set; }

        /// <summary>The swing's motion (Core).</summary>
        public TyreSwing Motion { get; } = new TyreSwing(BackyardsLayout.RopeLength);

        /// <summary>The backyards' own models that were spawned (tests, the log).</summary>
        public IReadOnlyList<Transform> Art => _art;

        /// <summary>Instances spawned in all (models, panels, stones, lawn).</summary>
        public int Spawned { get; private set; }

        /// <summary>True when the backyards' models were spawned (false: greybox boxes).</summary>
        public bool UsesModels { get; private set; }

        public static BackyardsSet Create(Transform parent, MaterialLibrary materials, EnvironmentDressing environment)
        {
            var go = new GameObject("LivingStreet_Backyards");
            go.transform.SetParent(parent, false);
            var set = go.AddComponent<BackyardsSet>();
            set.Build(materials, environment);
            return set;
        }

        private void Build(MaterialLibrary materials, EnvironmentDressing environment)
        {
            _materials = materials;
            float correction = environment != null ? environment.ModelYawCorrection : 0f;
            bool models = environment != null && environment.UsesModels && materials != null;
            StaticRoot = new GameObject("Backyards_Static").transform;
            StaticRoot.SetParent(transform, false);
            var yard = models ? new ModelKit(materials, LaneHouseArt.Folder) { FallbackAtlas = BackyardsLayout.Atlas } : null;
            var env = models ? new ModelKit(materials, EnvironmentDressing.ModelFolder) { FallbackAtlas = ModelKit.DefaultFallbackAtlas } : null;
            var street = models ? new ModelKit(materials, EnvironmentDressing.ModelFolder) { FallbackAtlas = EnvironmentLayout.StreetAtlas } : null;
            bool hasArt = yard != null && yard.Has(BackyardsLayout.YardFence);
            UsesModels = hasArt;

            if (hasArt)
            {
                foreach (var p in BackyardsLayout.Placements)
                {
                    bool own = IsOwn(p.Model);
                    var kit = own ? yard : p.Model.StartsWith("Leaf", System.StringComparison.Ordinal) ? street : env;
                    var go = kit.Spawn(p.Model, StaticRoot, new Vector3(p.X, p.Y, p.Z), p.Yaw + correction, p.Scale);
                    if (go == null)
                    {
                        continue;
                    }

                    Spawned++;
                    if (own)
                    {
                        _art.Add(go.transform);
                    }
                    else if (p.Collider == PlacementCollider.Bounds)
                    {
                        ModelKit.AddBoundsCollider(go);
                    }

                    if (p.Model == BackyardsLayout.SwingTree)
                    {
                        Swing = ModelKit.FindDeep(go.transform, BackyardsLayout.SwingPart);
                    }
                }

                foreach (var panel in BackyardsLayout.Panels)
                {
                    var go = yard.Spawn(panel.Model, StaticRoot, new Vector3(panel.X, 0f, panel.Z), panel.Yaw + correction);
                    if (go == null)
                    {
                        continue;
                    }

                    Spawned++;
                    if (panel.Length > 0f && panel.Length < BackyardsLayout.PanelLength - 1e-3f)
                    {
                        // The last panel of a run is cut to fit (the model runs along its local X, which the Z-up root keeps).
                        var s = go.transform.localScale;
                        s.x *= panel.Length / BackyardsLayout.PanelLength;
                        go.transform.localScale = s;
                    }
                }

                foreach (var p in BackyardsLayout.Stones)
                {
                    Spawned += yard.Spawn(p.Model, StaticRoot, new Vector3(p.X, p.Y, p.Z), p.Yaw + correction) != null ? 1 : 0;
                }

                foreach (var p in BackyardsLayout.LawnTiles)
                {
                    Spawned += street.Spawn(p.Model, StaticRoot, new Vector3(p.X, p.Y, p.Z), p.Yaw + correction) != null ? 1 : 0;
                }
            }

            // The colliders (Core), and without the art their plain boxes stand in for the pieces.
            Colliders = new GameObject("Backyards_Colliders").transform;
            Colliders.SetParent(transform, false);
            int safe = LayerMask.NameToLayer(SafeGroundTracker.SafeGroundLayerName);
            foreach (var part in BackyardsLayout.Colliders)
            {
                var go = new GameObject(part.Name);
                go.transform.SetParent(Colliders, false);
                go.transform.localPosition = new Vector3(part.AX, part.AY, part.AZ);
                go.transform.localRotation = Quaternion.Euler(part.Pitch, 0f, 0f);
                go.AddComponent<BoxCollider>().size = new Vector3(part.BX, part.BY, part.BZ);
                if (part.Name == BackyardsLayout.AlleyPaving.Name && safe >= 0)
                {
                    go.layer = safe; // the alley's flagstones are ground, like the heart's path
                }

                if (!hasArt)
                {
                    var shape = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(shape.GetComponent<Collider>());
                    shape.name = part.Name + "_Shape";
                    shape.transform.SetParent(StaticRoot, false);
                    shape.transform.localPosition = go.transform.localPosition;
                    shape.transform.localRotation = go.transform.localRotation;
                    shape.transform.localScale = new Vector3(part.BX, part.BY, part.BZ);
                    _materials?.Apply(shape.GetComponent<Renderer>(), part.Name.StartsWith("Fence", System.StringComparison.Ordinal) ? Palette.Timber : Palette.Path);
                }
            }

            foreach (var r in StaticRoot.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            // The swing moves: it leaves the batched root before batching (it keeps its place and its pivot).
            if (Swing != null)
            {
                Swing.SetParent(transform, true);
                _swingRest = Swing.rotation;
            }

            StaticBatchingUtility.Combine(StaticRoot.gameObject);
        }

        private static bool IsOwn(string model)
        {
            foreach (string m in BackyardsLayout.Models)
            {
                if (m == model)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The tyre's hanging centre in the world (at rest).</summary>
        public static Vector3 TyreRest => new Vector3(BackyardsLayout.TyreX, BackyardsLayout.TyreY, BackyardsLayout.TyreZ);

        /// <summary>
        /// One frame: the swing sways in the breeze (unless motion is reduced) and swings away when Pip (feet at
        /// <paramref name="pip"/>) runs into the tyre; a paused game (dt 0) freezes it.
        /// </summary>
        public void Tick(float dt, Vector3 pip)
        {
            Vector3 v = _hasLastPip && dt > 0f ? (pip - _lastPip) / dt : Vector3.zero;
            _lastPip = pip;
            _hasLastPip = true;
            if (v.magnitude > 12f)
            {
                v = Vector3.zero; // a teleport is not a run
            }

            Motion.Breeze = !AmbientMotion.ReducedMotion;
            var rest = TyreRest;
            float top = rest.y + BackyardsLayout.TyreRadius;
            Motion.Step(dt, pip.x - rest.x, pip.z - rest.z, pip.y - top, v.x, v.z);
            if (Swing == null)
            {
                return;
            }

            Motion.Offset(out float dx, out float dz);
            var hang = new Vector3(dx, -BackyardsLayout.RopeLength, dz).normalized;
            Swing.rotation = Quaternion.FromToRotation(Vector3.down, hang) * _swingRest;
        }
    }
}
