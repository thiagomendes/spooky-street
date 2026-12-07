using System.Collections.Generic;
using SpookyStreet.App;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpookyStreet.Case
{
    /// <summary>
    /// The props of case 01 "The Lantern on Pip's Porch" in the world (docs/case01-lantern.md §3, §5, §10; build plan
    /// WP4): the star lantern on her hook, the lamp and the pointy hat at the round window, the orange scrap on her path,
    /// the side passage with its open picket gate, the pumpkin bed with the small prints (and Pip's boot beside one), the
    /// star scraps on the lantern table, the lantern string over her porch and the detective badge on her cape.
    /// Every prop loads its WP2 model by name from <see cref="Folder"/> and falls back to a plain greybox shape when the
    /// model is missing, so the art drops in without code changes. The facts drive it (<see cref="Apply"/>); it never
    /// sets one.
    /// </summary>
    public sealed class LanternSet : MonoBehaviour
    {
        /// <summary>Where the case's models are imported (WP2 contract).</summary>
        public const string Folder = "Models/Environment";

        public const string StarLanternModel = "StarLantern";
        public const string OrangeScrapModel = "OrangeScrap";
        public const string TableScrapsModel = "LanternTableStarScraps";
        public const string StringModel = "LanternString";
        public const string BadgeModel = "DetectiveBadge";
        public const string WindowCardModel = "WindowLampCard";
        public const string PrintsModel = "PointyPrints";
        public const string BootPrintModel = "PipBootPrint";
        public const string GateLeafPart = "SideGateLeaf";
        public const string WindowHatPart = "WindowHat";

        /// <summary>Lanterns on the porch string; the middle one is the big one the stamp lights.</summary>
        public const int StringCount = 5;

        public const int BigIndex = 2;

        /// <summary>The string along the eave of Pip's porch (WP2 contract).</summary>
        public static readonly Vector3 StringAt = new Vector3(0f, 2.86f, -16.34f);

        /// <summary>How far the hat at the round window ducks when Pip looks up (WP2 contract).</summary>
        public const float HatDuck = 0.36f;

        /// <summary>The round attic window of the owl house, where the WindowLampCard sits (WP2 contract).</summary>
        public static readonly Vector3 RoundWindow =
            new Vector3(LanternShots.RoundWindow.X, LanternShots.RoundWindow.Y, LanternShots.RoundWindow.Z);

        /// <summary>The badge on Pip's cape: this high over her soles, this far behind her root (WP2 contract).</summary>
        public const float BadgeHeight = 0.8f;

        public const float BadgeBehind = 0.128f;

        public const string GateLatchPart = "SideGateLatch";

        /// <summary>Added to the name of a prop built from the greybox fallback (its art is missing).</summary>
        public const string GreyboxSuffix = "_Greybox";
        public const string GateLatchUpPart = "SideGateLatchUp";

        /// <summary>Slow turn of the star lantern on its hook (degrees per second).</summary>
        public const float StarTurnSpeed = 14f;

        private ModelKit _props;
        private ModelKit _yard;
        private MaterialLibrary _materials;
        private Transform _star;
        private Quaternion _starRest;
        private bool _starArt;
        private Light _starLight;
        private bool? _starStaged;
        private Transform _hat;
        private Vector3 _hatRestWorld;
        private float _hatDuck;
        private Light _windowLamp;
        private float _clock;
        private Transform _gateLeaf;
        private Quaternion _gateOpen;
        private Quaternion _gateRest;
        private bool _gateArt;
        private float _gateSwing;
        private GameObject _bootPrint;
        private GameObject _scrap;
        private readonly List<Renderer> _stringGlows = new List<Renderer>();
        private readonly List<GameObject> _stringLit = new List<GameObject>();
        private readonly List<Transform> _stringArtGlows = new List<Transform>();
        private Transform _badge;
        private bool _badgeEarned;
        private bool _badgeHeld;
        private GameObject _juneBat;
        private Transform _pip;
        private Material _glowOn;
        private Material _glowOff;

        /// <summary>The star lantern hangs on Pip's hook (the case's question is on her porch).</summary>
        public bool StarLanternShown => _star != null && _star.gameObject.activeSelf;

        /// <summary>The star lantern's own light is on (it goes with the lantern: a dark hook casts no glow).</summary>
        public bool StarLightOn => _starLight != null && _starLight.enabled;

        /// <summary>
        /// The opening stages the star lantern (D26 §5): false while it shows Pip's first evening (the hook empty and
        /// dark), true from the beat where it appears. A staged "shown" holds until the facts hang it there too (the intro
        /// that follows the opening), so the lantern the child just saw appear never blinks off at the hand-over to play;
        /// anything else goes back to the facts. Null: the facts alone.
        /// </summary>
        public void StageStar(bool? shown, LanternState state = null)
        {
            _starStaged = shown;
            ShowStar(shown ?? LanternProgress.StarLanternOnHook(state ?? LanternState.Empty));
        }

        /// <summary>
        /// The cutscene has ended: a staged "shown" holds until the facts hang the lantern (the intro), anything else goes
        /// back to the facts.
        /// </summary>
        public void ReleaseStar(LanternState state)
        {
            if (_starStaged != true || LanternProgress.StarLanternOnHook(state ?? LanternState.Empty))
            {
                _starStaged = null;
            }
        }

        private void ShowStar(bool shown)
        {
            if (_star != null)
            {
                _star.gameObject.SetActive(shown);
            }

            if (_starLight != null)
            {
                _starLight.enabled = shown;
            }
        }

        /// <summary>The detective badge shows on Pip's cape.</summary>
        public bool BadgeShown => _badge != null && _badge.gameObject.activeSelf;

        /// <summary>Pip's boot stands beside a print (after Measure).</summary>
        public bool BootShown => _bootPrint != null && _bootPrint.activeSelf;

        /// <summary>The porch string as shown now.</summary>
        public LanternString String { get; private set; }

        /// <summary>Lit small lanterns plus the big one, as shown (for tests; never shown to the child).</summary>
        public int LitOnString { get; private set; }

        public Transform StarLantern => _star;

        public Transform WindowHat => _hat;

        public Transform GateLeaf => _gateLeaf;

        /// <summary>The badge on Pip's cape (carried by her <see cref="Case01Art.BadgeMountBone"/>), shown or not.</summary>
        public Transform Badge => _badge;

        /// <summary>
        /// Whether the set loads the WP2 art kit's models (docs/case01-lantern-art.md), each with its own atlas
        /// (<see cref="Case01Art.AtlasOf"/>: the yard pieces are on Case01Yard, the props on Case01Props). A missing model
        /// still falls back to its greybox stand-in.
        /// </summary>
        public static bool UseArtKit { get; } = true;

        /// <summary>How many art models the set builds when the whole kit is imported (tests).</summary>
        public const int ArtModelCount = 12;

        /// <summary>The point light over the pumpkin bed, so its soil and the prints read at night.</summary>
        public Light BedLight { get; private set; }

        /// <summary>Where Pip stands for Measure (beside the prints, the middle one by her planted boot).</summary>
        public CastSpot MeasureSpot { get; private set; }

        /// <summary>Where Pip's boot print lies (the middle of it, on the soil).</summary>
        public Vector3 BootPrintAt => _bootPrint != null ? _bootPrint.transform.position : Vector3.zero;

        /// <summary>The side gate's leaf drawn shut (captures of the gate's rest; play always shows it open).</summary>
        public bool GateShut { get; set; }

        /// <summary>How many models came from WP2 art rather than the greybox fallback.</summary>
        public int ArtModels { get; private set; }

        public static LanternSet Create(Transform parent, MaterialLibrary materials, Transform pip, Vector3? hang)
        {
            var go = new GameObject("LanternSet");
            go.transform.SetParent(parent, false);
            var set = go.AddComponent<LanternSet>();
            set._materials = materials;
            // One kit per atlas: a model without its own BaseColor takes its kit's atlas (one kit for both loaded the
            // yard pieces with the props atlas, whose transparent texels hid the gate's leaf).
            set._props = UseArtKit && materials != null ? new ModelKit(materials, Folder) { FallbackAtlas = Case01Art.PropsAtlas } : null;
            set._yard = UseArtKit && materials != null ? new ModelKit(materials, Folder) { FallbackAtlas = Case01Art.YardAtlas } : null;
            set._pip = pip;
            set._glowOn = materials != null ? materials.Glow(Palette.CandyCornYellow, 2.2f) : null;
            set._glowOff = materials != null ? materials.Get(Palette.WarmPaper * 0.55f) : null;
            set.Build(hang);
            return set;
        }

        private void Build(Vector3? hang)
        {
            // The star lantern hangs from the hook's arm where Pip's own lantern would.
            Vector3 at = hang ?? new Vector3(LanternArt.PorchHookX - LanternArt.HangX, LanternArt.PorchHookY + LanternArt.HangHeight,
                LanternArt.PorchHookZ);
            // The art hangs by its ring's top at the hook's hang point; the greybox star is drawn about its middle.
            bool starArt = Has(StarLanternModel);
            _star = Model(StarLanternModel, starArt ? at : at + Vector3.down * Case01Art.StarDropToCentre, LanternArt.PorchHookYaw - 20f, () =>
            {
                var root = new GameObject(StarLanternModel).transform;
                var body = Shape(PrimitiveType.Sphere, root, "Star_Glow", Vector3.zero, new Vector3(0.3f, 0.3f, 0.12f), Palette.NightViolet);
                body.GetComponent<Renderer>().sharedMaterial = _materials != null ? _materials.Glow(new Color(0.55f, 0.62f, 1f), 1.6f) : null;
                for (int i = 0; i < 5; i++)
                {
                    var point = Shape(PrimitiveType.Cube, root, "StarPoint" + i, Quaternion.Euler(0f, 0f, i * 72f) * new Vector3(0f, 0.2f, 0f),
                        new Vector3(0.08f, 0.14f, 0.06f), Palette.NightViolet);
                    point.transform.localRotation = Quaternion.Euler(0f, 0f, i * 72f);
                }

                return root;
            });
            _starArt = starArt;
            _starRest = _star.rotation;
            var lightGo = new GameObject("StarLanternLight");
            lightGo.transform.SetParent(transform, false);
            lightGo.transform.position = at + Vector3.down * Case01Art.StarDropToCentre;
            _starLight = lightGo.AddComponent<Light>();
            _starLight.type = LightType.Point;
            _starLight.color = new Color(0.7f, 0.75f, 1f);
            _starLight.range = 2.6f;
            _starLight.intensity = 1.2f;
            _starLight.shadows = LightShadows.None;

            // The round window: a warm lamp and a pointy hat that ducks when Pip looks up (WindowLampCard).
            var card = Model(WindowCardModel, RoundWindow, EnvironmentLayout.HouseYaw, () =>
            {
                var root = new GameObject(WindowCardModel).transform;
                Shape(PrimitiveType.Cylinder, root, "WindowLamp_Glow", new Vector3(0f, -0.05f, 0.1f), new Vector3(0.5f, 0.02f, 0.5f), Palette.PumpkinAmber)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var hat = Shape(PrimitiveType.Cylinder, root, WindowHatPart, new Vector3(0.12f, 0.05f, 0f), new Vector3(0.14f, 0.2f, 0.14f), Palette.InkBlack);
                Shape(PrimitiveType.Cylinder, hat.transform, "Brim", new Vector3(0f, -0.9f, 0f), new Vector3(2f, 0.05f, 2f), Palette.InkBlack);
                return root;
            });
            _hat = ModelKit.FindDeep(card, WindowHatPart);
            _hatRestWorld = _hat != null ? _hat.position : Vector3.zero;
            var lamp = new GameObject("WindowLamp").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.position = RoundWindow + new Vector3(0f, 0f, 0.4f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.72f, 0.38f);
            lamp.range = 2.2f;
            lamp.intensity = 1.6f;
            lamp.shadows = LightShadows.None;
            _windowLamp = lamp;

            // The decoy: a crinkly orange scrap on Pip's front path.
            // Lifted over the lawn's swells (up to 18 mm over the ground the rays meet), so it never sinks into them.
            var scrapAt = LanternStage.OrangeScrapSpot;
            _scrap = Model(OrangeScrapModel, new Vector3(scrapAt.X, Ground(scrapAt.X, scrapAt.Z, scrapAt.Y, false) + FlatPropLift, scrapAt.Z), 25f, () =>
            {
                var root = new GameObject(OrangeScrapModel).transform;
                Shape(PrimitiveType.Cube, root, "Scrap", new Vector3(0f, 0.01f, 0f), new Vector3(0.16f, 0.01f, 0.11f), Palette.JackOrange)
                    .transform.localRotation = Quaternion.Euler(0f, 18f, 4f);
                return root;
            }).gameObject;

            BuildSidePassage();

            // The pumpkin bed and the small pointy prints in its soil; Pip's boot print beside one after Measure.
            float bedY = Ground(EnvironmentLayout.PumpkinBedX, EnvironmentLayout.PumpkinBedZ, 0f, false);
            Model(EnvironmentLayout.PumpkinBedModel, new Vector3(EnvironmentLayout.PumpkinBedX, bedY, EnvironmentLayout.PumpkinBedZ),
                EnvironmentLayout.PumpkinBedYaw, () =>
                {
                    var root = new GameObject(EnvironmentLayout.PumpkinBedModel).transform;
                    Shape(PrimitiveType.Cube, root, "Soil", new Vector3(0f, 0.02f, 0f), new Vector3(1.9f, 0.04f, 0.8f), new Color(0.2f, 0.13f, 0.1f));
                    Shape(PrimitiveType.Sphere, root, "Pumpkin0", new Vector3(-0.6f, 0.13f, 0.2f), new Vector3(0.3f, 0.24f, 0.3f), Palette.JackOrange);
                    Shape(PrimitiveType.Sphere, root, "Pumpkin1", new Vector3(0.65f, 0.11f, -0.18f), new Vector3(0.24f, 0.2f, 0.24f), Palette.JackOrange);
                    return root;
                });
            BuildBedGround(bedY);
            var prints = LanternStage.SmallPrintsSpot;
            Model(PrintsModel, new Vector3(prints.X, bedY + prints.Y, prints.Z), Case01Art.PrintsYaw, () =>
            {
                var root = new GameObject(PrintsModel).transform;
                for (int i = 0; i < 3; i++)
                {
                    Shape(PrimitiveType.Cylinder, root, "Print" + i, new Vector3((i % 2 == 0 ? -0.07f : 0.07f), 0.005f, -0.25f + 0.25f * i),
                        new Vector3(0.07f, 0.004f, 0.13f), new Color(0.08f, 0.05f, 0.04f));
                }

                return root;
            });
            // Pip's boot print lies where her planted boot was (Measure), pointing the way she faced.
            MeasureSpot = LanternPoseStaging.MeasureStand(new StagePoint(prints.X, bedY + prints.Y, prints.Z), Case01Art.PrintsYaw);
            var boot = LanternPoseStaging.MeasureBoot(MeasureSpot);
            _bootPrint = Model(BootPrintModel, new Vector3(boot.X, bedY + prints.Y, boot.Z), MeasureSpot.FacingYaw, () =>
            {
                var root = new GameObject(BootPrintModel).transform;
                Shape(PrimitiveType.Cylinder, root, "Boot", new Vector3(0f, 0.006f, 0f), new Vector3(0.11f, 0.004f, 0.2f), new Color(0.05f, 0.03f, 0.03f));
                return root;
            }).gameObject;

            // Star scraps on the lantern table.
            // Its origin is the table top's centre (the table stands on the floor at the table spot).
            var table = LanternStage.TableSpot;
            Model(TableScrapsModel, new Vector3(table.X, Case01Art.TableScrapsLift, table.Z), LivingStreetLayout.TableYaw, () =>
            {
                var root = new GameObject(TableScrapsModel).transform;
                for (int i = 0; i < 4; i++)
                {
                    Shape(PrimitiveType.Cube, root, "StarScrap" + i, new Vector3(-0.3f + 0.2f * i, 0.005f, 0.1f * (i % 2)),
                        new Vector3(0.07f, 0.005f, 0.07f), Palette.ClothSilver).transform.localRotation = Quaternion.Euler(0f, 45f * i, 0f);
                }

                return root;
            });

            BuildString();

            // The bat lantern June hung, seen from the lane in her window from the stamp on ("the street remembers").
            _juneBat = BuildJuneBat();

            // The detective badge on Pip's cape (shown from the stamp on, and on every later visit).
            var bone = _pip != null ? ModelKit.FindDeep(_pip, Case01Art.BadgeMountBone) : null;
            var badge = _pip != null ? SpawnBadge(transform) : null;
            if (badge != null)
            {
                // Pinned in world space where the contract measures it, turned like Pip, then carried by her cape.
                ArtModels++;
                _badge = badge.transform;
                var prefabRotation = _badge.localRotation;
                // The contract measures the badge on her cape in Idle (WP6 capture 139i). At build time her rig is still in
                // its bind pose, whose cape hangs closer to her back: pinned there, the badge ended up inside the cape once
                // Idle played. Her first Idle frame is set here (her animator takes over on the next frame).
                PoseIdle(_pip);
                _badge.position = _pip.position + Vector3.up * BadgeHeight - _pip.forward * BadgeBehind;
                _badge.rotation = _pip.rotation * prefabRotation;
                _badge.SetParent(bone != null ? bone : _pip, true);
                if (Debug.isDebugBuild)
                {
                    Debug.Log($"[LanternSet] badge on {_badge.parent.name} at {_badge.position} (Pip at {_pip.position})");
                }
            }
            else if (_pip != null)
            {
                _badge = Shape(PrimitiveType.Cylinder, _pip, BadgeModel, new Vector3(0f, 0.8f, -0.3f), new Vector3(0.12f, 0.01f, 0.12f), Palette.NightViolet).transform;
                _badge.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Shape(PrimitiveType.Sphere, _badge, "Badge_Glow", new Vector3(0f, -1.2f, 0f), new Vector3(0.45f, 0.5f, 0.45f), Palette.JackOrange);
                RemoveColliders(_badge.gameObject);
            }

            _badge?.gameObject.SetActive(false);
            _bootPrint.SetActive(false);
        }

        /// <summary>The bat lantern in June's window as the street sees it (her west window; hidden until the stamp).</summary>
        public GameObject JuneWindowBat => _juneBat;

        private GameObject BuildJuneBat()
        {
            var hook = LanternPoseStaging.JuneWindowOutsideHook;
            var kit = UseArtKit && _materials != null ? PaperLanternArt.Kit(_materials) : null;
            var bat = kit != null ? PaperLanternArt.SpawnLantern(kit, LanternArt.Bat, LanternArt.Orange, transform, Vector3.zero) : null;
            if (bat != null)
            {
                // Hung by its ring at the window's head, its face out to the lane (west), as June hung it.
                Quaternion prefab = bat.transform.rotation;
                bat.transform.SetPositionAndRotation(new Vector3(hook.X, hook.Y, hook.Z),
                    Quaternion.Euler(0f, LanternPoseStaging.JuneWindowYaw + 180f, 0f) * prefab);
                RemoveColliders(bat);
            }
            else
            {
                bat = Shape(PrimitiveType.Sphere, transform, "JuneWindowBat_Glow", new Vector3(hook.X, hook.Y - 0.2f, hook.Z),
                    new Vector3(0.25f, 0.2f, 0.12f), Palette.JackOrange);
            }

            bat.name = "JuneWindowBat";
            var glow = new GameObject("JuneWindowBatLight").AddComponent<Light>();
            glow.transform.SetParent(bat.transform, false);
            glow.transform.position = new Vector3(hook.X - 0.15f, hook.Y - 0.2f, hook.Z);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.62f, 0.3f);
            glow.range = 1.6f;
            glow.intensity = 1.2f;
            glow.shadows = LightShadows.None;
            bat.SetActive(false);
            return bat;
        }

        /// <summary>A case 01 prop's art (<see cref="Case01Art"/>) at the origin, no colliders or shadows; null when it is
        /// missing (the cutscenes' June star paper).</summary>
        public GameObject SpawnProp(string model)
        {
            if (!Has(model))
            {
                return null;
            }

            var prop = KitFor(model).Spawn(model, null, Vector3.zero);
            if (prop == null)
            {
                return null;
            }

            foreach (var r in prop.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            RemoveColliders(prop);
            return prop;
        }

        private void BuildSidePassage()
        {
            foreach (var p in EnvironmentLayout.SidePassage)
            {
                bool gate = p.Model == EnvironmentLayout.SideGateModel;
                // On the ground under the hedge line: the lowest hit, since the shipped line's collider boxes stand there.
                var piece = Model(p.Model, new Vector3(p.X, Ground(p.X, p.Z, p.Y, true), p.Z), p.Yaw, () =>
                {
                    var root = new GameObject(p.Model).transform;
                    if (gate)
                    {
                        float half = EnvironmentLayout.SideGateWidth * 0.5f;
                        Shape(PrimitiveType.Cube, root, "PostWest", new Vector3(-half + 0.06f, 0.5f, 0f), new Vector3(0.1f, 1f, 0.1f), Palette.Timber);
                        Shape(PrimitiveType.Cube, root, "PostEast", new Vector3(half - 0.06f, 0.5f, 0f), new Vector3(0.1f, 1f, 0.1f), Palette.Timber);
                        var hinge = new GameObject(GateLeafPart).transform;
                        hinge.SetParent(root, false);
                        hinge.localPosition = new Vector3(-EnvironmentLayout.SideGateOpening * 0.5f, 0f, 0f);
                        Shape(PrimitiveType.Cube, hinge, "Leaf", new Vector3(EnvironmentLayout.SideGateOpening * 0.5f, 0.45f, 0f),
                            new Vector3(EnvironmentLayout.SideGateOpening, 0.7f, 0.04f), Palette.WarmPaper);
                        Shape(PrimitiveType.Cube, root, "SideGateLatchUp", new Vector3(half - 0.12f, 0.85f, 0.06f), new Vector3(0.04f, 0.12f, 0.03f), Palette.InkBlack);
                    }
                    else
                    {
                        Shape(PrimitiveType.Cube, root, "Hedge", new Vector3(0f, 0.52f, 0f), new Vector3(EnvironmentLayout.SidePassageHedgeLength, 1.05f, 0.8f), Palette.Hedge);
                    }

                    return root;
                });
                RemoveColliders(piece.gameObject);
                bool art = !piece.name.EndsWith(GreyboxSuffix);
                if (gate)
                {
                    _gateLeaf = ModelKit.FindDeep(piece, GateLeafPart);
                    if (_gateLeaf != null)
                    {
                        _gateRest = _gateLeaf.localRotation;
                        // Open, swung in toward the yards, the latch up: the way June came. The art's leaf turns about
                        // its model's up (WP2: rest * AngleAxis(open, forward)); the greybox leaf about world up.
                        _gateLeaf.localRotation = art
                            ? _gateLeaf.localRotation * Quaternion.AngleAxis(EnvironmentLayout.SideGateOpenDegrees, Vector3.forward)
                            : Quaternion.Euler(0f, EnvironmentLayout.SideGateOpenDegrees, 0f) * _gateLeaf.localRotation;
                        _gateOpen = _gateLeaf.localRotation;
                        _gateArt = art;
                    }

                    var latch = ModelKit.FindDeep(piece, GateLatchPart);
                    var latchUp = ModelKit.FindDeep(piece, GateLatchUpPart);
                    latch?.gameObject.SetActive(false);
                    latchUp?.gameObject.SetActive(true);

                    // Only the posts block; the opening is clear.
                    float half = EnvironmentLayout.SideGateWidth * 0.5f;
                    float post = (EnvironmentLayout.SideGateWidth - EnvironmentLayout.SideGateOpening) * 0.5f;
                    Blocker(new Vector3(p.X - half + post * 0.5f, 0.6f, p.Z), new Vector3(post, 1.2f, 0.2f));
                    Blocker(new Vector3(p.X + half - post * 0.5f, 0.6f, p.Z), new Vector3(post, 1.2f, 0.2f));
                }
                else
                {
                    Blocker(new Vector3(p.X, 0.6f, p.Z), new Vector3(p.HalfX * 2f, 1.2f, p.HalfZ * 2f));
                }
            }
        }

        private void BuildString()
        {
            var art = Has(StringModel) ? KitFor(StringModel).Spawn(StringModel, transform, StringAt, Case01Art.StringYaw) : null;
            if (art != null)
            {
                ArtModels++;
            }

            for (int i = 0; i < StringCount; i++)
            {
                Transform lantern = art != null ? ModelKit.FindDeep(art.transform, Case01Art.StringLantern(i + 1)) : null;
                Transform glow = art != null ? ModelKit.FindDeep(art.transform, Case01Art.StringGlow(i + 1)) : null;
                if (lantern == null)
                {
                    float size = i == BigIndex ? 0.3f : 0.18f;
                    var go = Shape(PrimitiveType.Sphere, transform, "StringLantern" + (i + 1),
                        StringAt + new Vector3((i - BigIndex) * 1.1f, -0.15f - (i == BigIndex ? 0.1f : 0f), 0f),
                        new Vector3(size, size * 1.2f, size), Palette.WarmPaper);
                    RemoveColliders(go);
                    lantern = go.transform;
                    glow = go.transform;
                }

                var r = glow != null && art == null ? glow.GetComponent<Renderer>() : null;
                _stringGlows.Add(r);
                _stringArtGlows.Add(art != null ? glow : null);
                var light = new GameObject("StringLight" + (i + 1)).AddComponent<Light>();
                light.transform.SetParent(transform, false);
                // At the paper's middle (the art's pivot is its hang point on the cord).
                var paper = glow != null ? glow.GetComponent<Renderer>() : null;
                light.transform.position = paper != null ? paper.bounds.center : lantern.position;
                light.type = LightType.Point;
                light.color = new Color(1f, 0.78f, 0.45f);
                light.range = i == BigIndex ? 2.4f : 1.4f;
                light.intensity = i == BigIndex ? 1.4f : 0.7f;
                light.shadows = LightShadows.None;
                light.gameObject.SetActive(false);
                _stringLit.Add(light.gameObject);
            }
        }

        /// <summary>Shows the world as the facts say (spec §7: restored before play starts).</summary>
        public void Apply(LanternState state, bool streetRemembersCase)
        {
            state = state ?? LanternState.Empty;
            bool onHook = LanternProgress.StarLanternOnHook(state);
            if (_starStaged == true && onHook)
            {
                _starStaged = null; // the facts caught up with the opening
            }

            ShowStar(_starStaged ?? onHook);
            _bootPrint.SetActive(state.Has(LanternFact.BootCompared));
            _hat?.gameObject.SetActive(!state.Stamped);
            _juneBat?.SetActive(state.Stamped);
            String = LanternString.For(state);
            int lit = 0;
            for (int i = 0; i < StringCount; i++)
            {
                bool on = i == BigIndex ? String.BigLit : SlotOf(i) >= 0 && String.SmallLit(SlotOf(i));
                lit += on ? 1 : 0;
                _stringLit[i].SetActive(on);
                _stringArtGlows[i]?.gameObject.SetActive(on);
                if (_stringGlows[i] != null && _materials != null)
                {
                    MaterialLibrary.ApplyAll(_stringGlows[i], on ? _glowOn : _glowOff);
                }
            }

            LitOnString = lit;
            _badgeEarned = LanternProgress.Badge(streetRemembersCase, state) == BadgeStep.JuniorDetective;
            _badge?.gameObject.SetActive(_badgeEarned && !_badgeHeld);
        }

        /// <summary>
        /// The badge ceremony (ending beat 4): while true the badge on Pip's cape is hidden, since Aunt Kit carries a copy
        /// of it (<see cref="SpawnBadge"/>) to the press; false shows it again as the facts say.
        /// </summary>
        public void HoldBadge(bool held)
        {
            _badgeHeld = held;
            _badge?.gameObject.SetActive(_badgeEarned && !_badgeHeld);
        }

        /// <summary>Samples Pip's Idle clip at its first frame on her model under <paramref name="pip"/>, if both exist.</summary>
        private static void PoseIdle(Transform pip)
        {
            var model = ModelKit.FindDeep(pip, "PipModel");
            if (model == null)
            {
                return;
            }

            foreach (var clip in Resources.LoadAll<AnimationClip>(SpookyStreet.Player.PipAvatar.ModelPath))
            {
                if (clip != null && SpookyStreet.Core.Animation.PipClips.CleanClipName(clip.name) == SpookyStreet.Core.Animation.PipClips.Idle)
                {
                    clip.SampleAnimation(model.gameObject, 0f);
                    return;
                }
            }
        }

        /// <summary>The badge's art with its first step only (case 01's), under <paramref name="parent"/> at its origin;
        /// null when the model is missing.</summary>
        public GameObject SpawnBadge(Transform parent)
        {
            if (!Has(BadgeModel))
            {
                return null;
            }

            var badge = KitFor(BadgeModel).Spawn(BadgeModel, parent, Vector3.zero);
            badge.transform.localScale *= Case01Art.BadgeShownScale; // reads at play distance (the art is unchanged)
            for (int i = 1; i < Case01Art.BadgeSteps.Count; i++)
            {
                var step = ModelKit.FindDeep(badge.transform, Case01Art.BadgeSteps[i]);
                if (step != null)
                {
                    step.gameObject.SetActive(false);
                }
            }

            foreach (var r in badge.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            RemoveColliders(badge);
            return badge;
        }

        /// <summary>The string's small lanterns light left to right: who, way, then the extra why; the last waits for case 02.</summary>
        public static int SlotOf(int index) => index == 0 ? 0 : index == 1 ? 1 : index == 3 ? 2 : -1;

        /// <summary>Pip looked up at the round window: the hat ducks out of sight.</summary>
        public void DuckHat() => _hatDuck = 1.6f;

        /// <summary>The side gate swings a little in the breeze (its attraction, §7) while true.</summary>
        public bool GateBreeze { get; set; }

        /// <summary>Degrees the gate's leaf stands from its open pose this frame (tests).</summary>
        public float GateSwingDegrees { get; private set; }

        /// <summary>How far the leaf swings in the breeze, either way (reduced motion keeps a third).</summary>
        public const float GateSwingAmplitude = 7f;

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            _clock += dt;
            if (_star != null && _star.gameObject.activeSelf)
            {
                if (_starArt)
                {
                    // A slow pendulum turn about its ring (edge-on the star still reads by its band; a full spin would not).
                    float sway = Case01Art.StarSwayDegrees * (AmbientMotion.ReducedMotion ? 0.33f : 1f) * Mathf.Sin(_clock * 0.45f);
                    _star.rotation = Quaternion.AngleAxis(sway, Vector3.up) * _starRest;
                }
                else
                {
                    _star.Rotate(0f, StarTurnSpeed * dt, 0f, Space.World);
                }

                _starLight.intensity = 1.1f + 0.15f * Mathf.Sin(_clock * 2.3f);
            }

            if (_windowLamp != null)
            {
                // A small flicker, as if someone moved in front of it.
                _windowLamp.intensity = 1.5f + 0.25f * Mathf.Sin(_clock * 7.1f) * Mathf.Sin(_clock * 1.3f);
            }

            if (_gateLeaf != null)
            {
                // Eases in and out, so the leaf never jumps when the breeze starts or stops.
                _gateSwing = Mathf.MoveTowards(_gateSwing, GateBreeze ? 1f : 0f, dt * 0.8f);
                float amplitude = GateSwingAmplitude * (AmbientMotion.ReducedMotion ? 0.33f : 1f);
                float degrees = _gateSwing * amplitude * Mathf.Sin(_clock * 1.7f) * (0.7f + 0.3f * Mathf.Sin(_clock * 0.53f));
                GateSwingDegrees = degrees;
                _gateLeaf.localRotation = GateShut ? _gateRest : _gateArt
                    ? _gateOpen * Quaternion.AngleAxis(degrees, Vector3.forward)
                    : Quaternion.Euler(0f, degrees, 0f) * _gateOpen;
            }

            if (_hat != null)
            {
                _hatDuck = Mathf.Max(0f, _hatDuck - dt);
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_hatDuck * 3f));
                _hat.position = _hatRestWorld + Vector3.down * (HatDuck * k);
            }
        }

        /// <summary>Lift for the flat props on the lawn (the orange scrap) over the ground the rays meet.</summary>
        public const float FlatPropLift = 0.02f;

        /// <summary>The kit whose atlas <paramref name="model"/> is painted on.</summary>
        private ModelKit KitFor(string model) => Case01Art.AtlasOf(model) == Case01Art.YardAtlas ? _yard : _props;

        private bool Has(string model)
        {
            var kit = KitFor(model);
            return kit != null && kit.Has(model);
        }

        /// <summary>
        /// The ground's height at (x, z) by a ray from above, or <paramref name="fallback"/> when nothing is hit; the
        /// lowest hit when <paramref name="lowest"/> (the hedge line, where the shipped line's collider boxes stand).
        /// </summary>
        private static float Ground(float x, float z, float fallback, bool lowest)
        {
            Physics.SyncTransforms();
            float low = float.MaxValue;
            float top = float.MinValue;
            foreach (var hit in Physics.RaycastAll(new Vector3(x, 4f, z), Vector3.down, 8f, Physics.DefaultRaycastLayers,
                         QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<CharacterController>() != null)
                {
                    continue; // never a figure standing there
                }

                low = Mathf.Min(low, hit.point.y);
                top = Mathf.Max(top, hit.point.y);
            }

            if (low == float.MaxValue)
            {
                return fallback;
            }

            // A hit far over the ground is a roof or a box, not the ground: keep the fallback then.
            float found = lowest ? low : top;
            return Mathf.Abs(found - fallback) < 0.4f ? found : fallback;
        }

        /// <summary>The bed's soil is ground Pip stands on: she steps onto it (4.5 cm) and her boots sit on the soil.</summary>
        private void BuildBedGround(float bedY)
        {
            var go = new GameObject("PumpkinBedSoil");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(EnvironmentLayout.PumpkinBedX, bedY + Case01Art.SoilTop * 0.5f, EnvironmentLayout.PumpkinBedZ);
            go.transform.rotation = Quaternion.Euler(0f, EnvironmentLayout.PumpkinBedYaw, 0f);
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(Case01Art.BedWidth, Case01Art.SoilTop, Case01Art.BedDepth);

            // A warm lamp over the bed (as if from the house's side window), so the soil and the prints read at night.
            var lamp = new GameObject("PumpkinBedLight").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.position = new Vector3(EnvironmentLayout.PumpkinBedX - 0.25f, bedY + 1.6f, EnvironmentLayout.PumpkinBedZ + 0.1f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1f, 0.74f, 0.45f);
            lamp.range = 2.6f;
            lamp.intensity = 1.1f;
            lamp.shadows = LightShadows.None;
            BedLight = lamp;
        }

        private Transform Model(string model, Vector3 at, float yaw, System.Func<Transform> greybox)
        {
            var art = Has(model) ? KitFor(model).Spawn(model, transform, at, yaw) : null;
            if (art != null)
            {
                ArtModels++;
                foreach (var r in art.GetComponentsInChildren<Renderer>(true))
                {
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }

                return art.transform;
            }

            var root = greybox();
            root.name += GreyboxSuffix;
            root.SetParent(transform, false);
            root.localPosition = at;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);
            RemoveColliders(root.gameObject);
            return root;
        }

        private GameObject Shape(PrimitiveType type, Transform parent, string name, Vector3 local, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            if (_materials != null)
            {
                r.sharedMaterial = name.EndsWith("_Glow") ? _materials.Glow(color, 1.4f) : _materials.Get(color);
            }

            return go;
        }

        private static void RemoveColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
            {
                Destroy(c);
            }
        }

        private void Blocker(Vector3 world, Vector3 size)
        {
            var go = new GameObject("SidePassageBlocker");
            go.transform.SetParent(transform, false);
            go.transform.position = world;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
        }
    }
}
