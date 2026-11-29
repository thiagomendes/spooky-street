using System.Collections.Generic;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.Player;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpookyStreet.LivingStreet
{
    /// <summary>
    /// The Green in the world (docs/living-street-green.md; Core <see cref="GreenLayout"/>): the flagstone path and its round
    /// plaza, the string lights over it and over the lantern table's corner, the painted photo board, the apple tub, the low
    /// wall to sit on, the park's railings and its shut gate with the lantern on its post, Hollow Park's hill and tree beyond,
    /// the Green's hedges and lawn, and the street's lamps, pumpkins and leaves. Static pieces sit under one batched root
    /// (culled with the east lane by <see cref="StreetSectorCulling"/>, by their x); the colliders come from Core. The apple
    /// tub stays outside the batch so the later bobbing activity can move its apples (<see cref="Apples"/>, pivoted at their
    /// centres); the photo board's and the tub's hooks are Core's (<see cref="GreenLayout.PhotoStand"/>,
    /// <see cref="GreenLayout.BobPoint"/>). Without the models it falls back to plain boxes on the colliders and primitive
    /// string lights, so the Green stays walkable.
    /// </summary>
    public sealed class GreenSet : MonoBehaviour
    {
        private readonly List<Transform> _art = new List<Transform>();
        private readonly List<Transform> _apples = new List<Transform>();
        private MaterialLibrary _materials;

        /// <summary>Static, batched pieces (the culling sorts their renderers by x).</summary>
        public Transform StaticRoot { get; private set; }

        /// <summary>The colliders built from <see cref="GreenLayout.Colliders"/>.</summary>
        public Transform Colliders { get; private set; }

        /// <summary>The Green's own models that were spawned (tests, the log).</summary>
        public IReadOnlyList<Transform> Art => _art;

        /// <summary>The photo board, the apple tub and the park gate (null without their models).</summary>
        public Transform Board { get; private set; }

        public Transform Tub { get; private set; }

        public Transform Gate { get; private set; }

        /// <summary>The apples floating in the tub (its <c>Apple_0</c>.. children), for the later bobbing.</summary>
        public IReadOnlyList<Transform> Apples => _apples;

        /// <summary>Instances spawned in all (models, railings, hedges, lawn, props).</summary>
        public int Spawned { get; private set; }

        /// <summary>True when the Green's models were spawned (false: greybox boxes).</summary>
        public bool UsesModels { get; private set; }

        public static GreenSet Create(Transform parent, MaterialLibrary materials, EnvironmentDressing environment)
        {
            var go = new GameObject("LivingStreet_Green");
            go.transform.SetParent(parent, false);
            var set = go.AddComponent<GreenSet>();
            set.Build(materials, environment);
            return set;
        }

        private void Build(MaterialLibrary materials, EnvironmentDressing environment)
        {
            _materials = materials;
            float correction = environment != null ? environment.ModelYawCorrection : 0f;
            bool models = environment != null && environment.UsesModels && materials != null;
            StaticRoot = new GameObject("Green_Static").transform;
            StaticRoot.SetParent(transform, false);
            var green = models ? new ModelKit(materials, LaneHouseArt.Folder) { FallbackAtlas = GreenLayout.Atlas } : null;
            var yard = models ? new ModelKit(materials, LaneHouseArt.Folder) { FallbackAtlas = BackyardsLayout.Atlas } : null;
            var env = models ? new ModelKit(materials, EnvironmentDressing.ModelFolder) { FallbackAtlas = ModelKit.DefaultFallbackAtlas } : null;
            var street = models ? new ModelKit(materials, EnvironmentDressing.ModelFolder) { FallbackAtlas = EnvironmentLayout.StreetAtlas } : null;
            bool hasArt = green != null && green.Has(GreenLayout.GreenWall);
            UsesModels = hasArt;

            if (hasArt)
            {
                foreach (var p in GreenLayout.Placements)
                {
                    bool own = IsOwn(p.Model);
                    var kit = own ? green : p.Model == BackyardsLayout.GardenLantern ? yard : p.Model.StartsWith("Leaf", System.StringComparison.Ordinal) ? street : env;
                    // The tub stays outside the batch: its apples are children the later activity moves.
                    Transform parent = p.Model == GreenLayout.AppleTub ? transform : StaticRoot;
                    var go = kit.Spawn(p.Model, parent, new Vector3(p.X, p.Y, p.Z), p.Yaw + correction, p.Scale);
                    if (go == null)
                    {
                        continue;
                    }

                    Spawned++;
                    if (own)
                    {
                        _art.Add(go.transform);
                    }
                    else if (p.Collider == PlacementCollider.Pole)
                    {
                        var pole = go.AddComponent<BoxCollider>();
                        pole.center = new Vector3(0f, 1.55f, 0f);
                        pole.size = new Vector3(0.3f, 3.1f, 0.3f);
                    }
                    else if (p.Collider == PlacementCollider.Bounds)
                    {
                        ModelKit.AddBoundsCollider(go);
                    }

                    if (p.Model == GreenLayout.PhotoBoard)
                    {
                        Board = go.transform;
                    }
                    else if (p.Model == GreenLayout.ParkGate)
                    {
                        Gate = go.transform;
                    }
                    else if (p.Model == GreenLayout.AppleTub)
                    {
                        Tub = go.transform;
                        for (int i = 0; i < GreenLayout.Apples; i++)
                        {
                            var apple = ModelKit.FindDeep(go.transform, GreenLayout.ApplePrefix + i);
                            if (apple != null)
                            {
                                _apples.Add(apple);
                            }
                        }
                    }
                }

                foreach (var (model, z, length) in GreenLayout.RailingPieces)
                {
                    var go = green.Spawn(model, StaticRoot, new Vector3(GreenLayout.RailingX, 0f, z), 90f + correction);
                    if (go == null)
                    {
                        continue;
                    }

                    Spawned++;
                    if (length > 0f && Mathf.Abs(length - GreenLayout.RailingPanel) > 1e-3f)
                    {
                        // Each run's panels share its length (the model runs along its local X, which the Z-up root keeps).
                        var s = go.transform.localScale;
                        s.x *= length / GreenLayout.RailingPanel;
                        go.transform.localScale = s;
                    }
                }

                foreach (var p in GreenLayout.LawnTiles)
                {
                    Spawned += street.Spawn(p.Model, StaticRoot, new Vector3(p.X, p.Y, p.Z), p.Yaw + correction) != null ? 1 : 0;
                }
            }

            // The hedges (the street set's boundary hedge; their colliders are the greybox's boundary boxes).
            if (environment != null && environment.UsesStreetSet && street != null)
            {
                foreach (var p in GreenLayout.Hedges)
                {
                    Spawned += street.Spawn(p.Model, StaticRoot, new Vector3(p.X, p.Y, p.Z), p.Yaw + correction, p.Scale) != null ? 1 : 0;
                }
            }
            else
            {
                foreach (var p in GreenLayout.Hedges)
                {
                    Box(StaticRoot, "GreenHedge", new Vector3(p.X, 0.65f, p.Z), new Vector3(p.HalfX * 2f, 1.3f, p.HalfZ * 2f), Palette.Hedge);
                }
            }

            if (!hasArt)
            {
                BuildFallbackLights();
            }

            // The colliders (Core), and without the art their plain boxes stand in for the pieces.
            Colliders = new GameObject("Green_Colliders").transform;
            Colliders.SetParent(transform, false);
            int safe = LayerMask.NameToLayer(SafeGroundTracker.SafeGroundLayerName);
            foreach (var part in GreenLayout.Colliders)
            {
                var go = new GameObject(part.Name);
                go.transform.SetParent(Colliders, false);
                go.transform.localPosition = new Vector3(part.AX, part.AY, part.AZ);
                go.transform.localRotation = Quaternion.Euler(part.Pitch, 0f, 0f);
                go.AddComponent<BoxCollider>().size = new Vector3(part.BX, part.BY, part.BZ);
                if (part.Top < 0.1f && safe >= 0)
                {
                    go.layer = safe; // the path's and the plaza's flagstones are ground
                }

                if (!hasArt && part.Top >= 0.1f)
                {
                    var shape = Box(StaticRoot, part.Name + "_Shape", go.transform.localPosition, new Vector3(part.BX, part.BY, part.BZ),
                        part.Name.Contains("Stone") ? Palette.Path : Palette.Timber);
                    shape.transform.localRotation = go.transform.localRotation;
                }
            }

            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            StaticBatchingUtility.Combine(StaticRoot.gameObject);
        }

        private static bool IsOwn(string model)
        {
            foreach (string m in GreenLayout.Models)
            {
                if (m == model)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Without the GreenLights model: plain posts and bulbs on every festoon (the slice's corner and the Green's).</summary>
        private void BuildFallbackLights()
        {
            var glowWarm = _materials != null ? _materials.Glow(Palette.CandyCornYellow, 1.1f) : null;
            var glowPlum = _materials != null ? _materials.Glow(Palette.Hex(0xC07AB8), 1.0f) : null;
            float top = GreenLayout.LightsY;
            foreach (var (x, z) in GreenLayout.LightPosts)
            {
                Primitive(PrimitiveType.Cylinder, "LightPost", new Vector3(x, top * 0.5f, z), new Vector3(0.09f, top * 0.5f, 0.09f), Palette.Timber, null);
            }

            foreach (var span in GreenLayout.LightSpans)
            {
                var (ax, az) = GreenLayout.LightPosts[span.From];
                var (bx, bz) = GreenLayout.LightPosts[span.To];
                var a = new Vector3(ax, top, az);
                var b = new Vector3(bx, top, bz);
                int bulbs = Mathf.Max(4, Mathf.RoundToInt(Vector3.Distance(a, b) / GreenLayout.BulbSpacing));
                for (int k = 1; k < bulbs; k++)
                {
                    float t = k / (float)bulbs;
                    var at = Vector3.Lerp(a, b, t) + Vector3.down * (span.Sag * 4f * t * (1f - t) + GreenLayout.BulbDrop * 0.5f);
                    Primitive(PrimitiveType.Sphere, "Bulb", at, Vector3.one * 0.11f, Palette.CandyCornYellow, k % 3 == 0 ? glowPlum : glowWarm);
                }
            }
        }

        private void Primitive(PrimitiveType type, string name, Vector3 at, Vector3 scale, Color color, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(StaticRoot, false);
            go.transform.localPosition = at;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }
            else
            {
                _materials?.Apply(renderer, color);
            }
        }

        private GameObject Box(Transform parent, string name, Vector3 at, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.transform.localScale = size;
            _materials?.Apply(go.GetComponent<Renderer>(), color);
            return go;
        }
    }
}
