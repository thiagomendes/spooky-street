using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.Player;
using UnityEngine;

namespace SpookyStreet.World
{
    /// <summary>
    /// S000.1 greybox of Lantern Lane's arrival view, built from primitives so it stays cheap to replace.
    /// Units are meters, north is +Z, origin at the plaza (spec §4). The composition serves the opening image
    /// (spec §1): a child-height view past a candy bowl, down a path, to the dark blue house whose round attic
    /// window glows above the hedge. The full block arrives in S001.
    /// With <see cref="UseEnvironmentModels"/> (set when the original environment models are committed), the pieces
    /// that <see cref="EnvironmentDressing"/> replaces are not drawn: the owl house, the arrival porch's visuals,
    /// the candy bowl and porch lamp primitives, the plaza maple and the side-yard hedge block. The arrival porch
    /// and its steps keep invisible gameplay colliders matched to the porch kit; the dressing adds the rest.
    /// With <see cref="UseStreetSet"/> (the S000.4 street models are committed too), the ground, path and boundary
    /// hedges keep their colliders but are not drawn, the outer ground sits just under the lawn, and the skyline
    /// boxes give way to the neighbour houses.
    /// </summary>
    public sealed class GreyboxBuilder
    {
        public static readonly Vector3 ArrivalSpawn = new Vector3(0f, 0.62f, -13.4f);

        /// <summary>Centre of the round attic window on the owl house's gable (the opening's focal point).</summary>
        public static readonly Vector3 AtticWindow = new Vector3(0f, 7.55f, 10.9f);
        public static readonly Vector3 PorchLamp = new Vector3(1.95f, 3.05f, -13.25f);

        private const float HouseFront = 11f;
        public const float HouseFrontZ = HouseFront;

        /// <summary>Kit steps (Kit_Steps): 0.2 m risers on 0.3 m treads, so the colliders match what is drawn.</summary>
        public const float KitTread = 0.3f;

        private readonly MaterialLibrary _materials;
        private readonly int _safeLayer;
        private Transform _root;

        public GreyboxBuilder(MaterialLibrary materials)
        {
            _materials = materials;
            int layer = LayerMask.NameToLayer(SafeGroundTracker.SafeGroundLayerName);
            _safeLayer = layer >= 0 ? layer : 0;
        }

        /// <summary>True when the original environment models replace the greybox house, porch and props.</summary>
        public bool UseEnvironmentModels { get; set; }

        /// <summary>
        /// True when the street set (lawn, path stones, boundary hedges, neighbour houses) draws the ground, path,
        /// block edges and skyline. Only honoured together with <see cref="UseEnvironmentModels"/>.
        /// </summary>
        public bool UseStreetSet { get; set; }

        private bool StreetSet => UseStreetSet && UseEnvironmentModels;

        /// <summary>
        /// True when Pip's house (<see cref="PipHouseArt"/>) stands behind the arrival porch: its deck gets a safe footing
        /// from the porch's back edge to the boundary wall, and the south hedge line opens where the house closes it.
        /// Only honoured together with <see cref="UseEnvironmentModels"/>.
        /// </summary>
        public bool UsePipHouse { get; set; }

        private bool PipHouse => UsePipHouse && UseEnvironmentModels;

        /// <summary>Name of the safe footing under the house's deck (z -15 to the boundary wall at -18).</summary>
        public const string PorchBackName = "ArrivalPorchBack";

        public Transform Build()
        {
            _root = new GameObject("Greybox_LanternLane").transform;

            BuildGround();
            BuildArrivalPorch();
            if (!UseEnvironmentModels)
            {
                BuildOwlHouse();
                BuildPlaza();
            }

            BuildBoundary();
            BoundaryWalls.Build(_root, _safeLayer);
            if (!StreetSet)
            {
                BuildSkyline();
            }

            BuildSkyCard();

            // Greybox never moves: batch it at runtime (editor static flags do not exist for runtime-built objects).
            StaticBatchingUtility.Combine(_root.gameObject);
            return _root;
        }

        private void BuildGround()
        {
            // Playable block: 44 × 36 m, top surface at y = 0. The outer ground fills the view beyond the hedges.
            // Under the street set the lawn tiles draw the block, so the ground keeps only its collider and the
            // outer ground rises to just under the lawn (no step shows where the lawn grid ends).
            var ground = new Vector3(0f, -0.25f, 0f);
            var groundSize = new Vector3(44f, 0.5f, 36f);
            if (StreetSet)
            {
                ColliderBox("Ground", ground, groundSize, safe: true);
            }
            else
            {
                Box("Ground", ground, groundSize, Palette.Ground, safe: true);
            }

            Decor(Box("OuterGround", new Vector3(0f, StreetSet ? -0.27f : -0.45f, 0f), new Vector3(160f, 0.5f, 160f),
                Color.Lerp(Palette.Ground, Palette.Ink, 0.35f), safe: false));

            // Leading line from the arrival steps to the owl house door (drawn by the path stones with the street set).
            var path = new Vector3(0f, 0.01f, -1.4f);
            var pathSize = new Vector3(1.6f, 0.02f, 21.6f);
            if (StreetSet)
            {
                ColliderBox("Path", path, pathSize, safe: true);
            }
            else
            {
                Box("Path", path, pathSize, Palette.Path, safe: true);
            }
        }

        private void BuildArrivalPorch()
        {
            if (UseEnvironmentModels)
            {
                // The porch kit is drawn by EnvironmentDressing: deck 4 × 2 m at 0.6 m, front edge at z = -13,
                // steps down toward the plaza. Same footing, invisible.
                ColliderBox("ArrivalPorch", new Vector3(0f, 0.3f, -14f), new Vector3(4f, 0.6f, 2f), safe: true);
                for (int i = 0; i < 2; i++)
                {
                    float height = 0.4f - i * 0.2f;
                    ColliderBox("PorchStep" + i, new Vector3(0f, height * 0.5f, -13f + KitTread * (i + 0.5f)),
                        new Vector3(1.8f, height, KitTread), safe: true);
                }

                if (PipHouse)
                {
                    // Pip's house's deck: from the kit deck's back edge to the block's boundary wall, at the deck's height.
                    float back = -CollisionRules.WallInnerHalfZ;
                    float front = PipHouseArt.DeckFrontZ;
                    ColliderBox(PorchBackName, new Vector3(PipHouseArt.X, PipHouseArt.Floor * 0.5f, (front + back) * 0.5f),
                        new Vector3(PipHouseArt.DeckHalfWidth * 2f, PipHouseArt.Floor, front - back), safe: true);
                }

                return;
            }

            // Arrival porch (0, −13; 0.6 m) with two 0.2 m steps down toward the plaza.
            Box("ArrivalPorch", new Vector3(0f, 0.3f, -14.2f), new Vector3(4f, 0.6f, 2.4f), Palette.Timber, safe: true);
            for (int i = 0; i < 2; i++)
            {
                float height = 0.4f - i * 0.2f;
                Box("PorchStep" + i, new Vector3(0f, height * 0.5f, -12.8f + i * 0.4f), new Vector3(2.4f, height, 0.4f),
                    Palette.Timber, safe: true);
            }

            // Candy bowl in the foreground of the opening shot (spec §1).
            Decor(Primitive(PrimitiveType.Cylinder, "CandyBowl", new Vector3(1.3f, 0.69f, -13.05f),
                new Vector3(0.55f, 0.09f, 0.55f), Palette.PumpkinAmber, safe: false));
            Color[] candy = { Palette.WarmPaper, Palette.PipCape, Palette.Moonlight };
            for (int i = 0; i < candy.Length; i++)
            {
                float angle = i * 2.1f;
                Decor(Primitive(PrimitiveType.Sphere, "Candy" + i,
                    new Vector3(1.3f + Mathf.Cos(angle) * 0.12f, 0.8f, -13.05f + Mathf.Sin(angle) * 0.12f),
                    Vector3.one * 0.11f, candy[i], safe: false));
            }

            // Porch lamp at the porch's front-right corner, ahead of the camera so it frames the shot as a warm
            // point instead of filling the corner. Moderate HDR keeps it amber after tonemapping.
            Primitive(PrimitiveType.Cylinder, "PorchLampPost", new Vector3(PorchLamp.x, 1.45f, PorchLamp.z),
                new Vector3(0.08f, 1.45f, 0.08f), Palette.Timber, safe: false);
            var lamp = Box("PorchLampBox", PorchLamp, new Vector3(0.26f, 0.32f, 0.26f), Palette.PumpkinAmber, safe: false);
            lamp.GetComponent<Renderer>().sharedMaterial = _materials.Glow(Palette.PumpkinAmber, 1.4f);
            Decor(lamp);
            Decor(Box("PorchLampCap", PorchLamp + new Vector3(0f, 0.2f, 0f), new Vector3(0.36f, 0.08f, 0.36f), Palette.Ink,
                safe: false));
        }

        private void BuildOwlHouse()
        {
            // Body: dark blue house, front face at z = 11.
            Box("OwlHouse", new Vector3(0f, 3.2f, HouseFront + 3f), new Vector3(9f, 6.4f, 6f), Palette.HouseIndigo,
                safe: false);

            // Gable wall (indigo) under a darker two-plank roof with eaves.
            var gable = new GameObject("OwlHouse_Gable", typeof(MeshFilter), typeof(MeshRenderer));
            gable.transform.SetParent(_root, false);
            gable.transform.localPosition = new Vector3(0f, 6.4f, HouseFront + 3f);
            gable.GetComponent<MeshFilter>().sharedMesh = MeshFactory.Prism(9f, 2.8f, 6f);
            _materials.Apply(gable.GetComponent<MeshRenderer>(), Palette.HouseIndigo);

            float slope = Mathf.Atan2(2.8f, 4.5f) * Mathf.Rad2Deg;
            for (int side = -1; side <= 1; side += 2)
            {
                var plank = Box(side < 0 ? "Roof_West" : "Roof_East",
                    new Vector3(side * 2.3f, 6.4f + 1.5f, HouseFront + 3f), new Vector3(5.9f, 0.24f, 6.6f),
                    Palette.RoofShadow, safe: false);
                plank.transform.localRotation = Quaternion.Euler(0f, 0f, -side * slope);
            }

            // Round attic window in the gable: ink frame, glowing pane, ink mullions (reads as a window, not a moon).
            Decor(Disc("AtticWindow_Frame", AtticWindow + new Vector3(0f, 0f, 0.05f), 1.6f, _materials.Get(Palette.Ink)));
            Decor(Disc("AtticWindow_Pane", AtticWindow + new Vector3(0f, 0f, 0.02f), 1.25f,
                _materials.Glow(Palette.PumpkinAmber, 1.8f)));
            Decor(Box("AtticWindow_MullionH", AtticWindow, new Vector3(1.25f, 0.08f, 0.04f), Palette.Ink, safe: false));
            Decor(Box("AtticWindow_MullionV", AtticWindow, new Vector3(0.08f, 1.25f, 0.04f), Palette.Ink, safe: false));

            // Closed front door, two shuttered ground-floor windows, and the house porch.
            Box("OwlHouse_Door", new Vector3(0f, 1.1f, HouseFront - 0.02f), new Vector3(1.1f, 1.9f, 0.08f), Palette.Ink,
                safe: false);
            // Two dimly lit ground-floor windows with open timber shutters give the house a face at dusk.
            for (int side = -1; side <= 1; side += 2)
            {
                var centre = new Vector3(side * 2.6f, 2.5f, HouseFront - 0.03f);
                Decor(Box("OwlHouse_WindowFrame" + side, centre, new Vector3(1.2f, 1.4f, 0.05f), Palette.Ink, safe: false));
                var pane = Box("OwlHouse_WindowPane" + side, centre + new Vector3(0f, 0f, -0.02f),
                    new Vector3(0.95f, 1.15f, 0.04f), Palette.PumpkinAmber, safe: false);
                pane.GetComponent<Renderer>().sharedMaterial = _materials.Glow(Palette.PumpkinAmber, 0.75f);
                Decor(pane);
                Decor(Box("OwlHouse_WindowMullion" + side, centre + new Vector3(0f, 0f, -0.05f),
                    new Vector3(0.06f, 1.15f, 0.03f), Palette.Ink, safe: false));
                for (int leaf = -1; leaf <= 1; leaf += 2)
                {
                    Decor(Box("OwlHouse_Shutter" + side + leaf, centre + new Vector3(leaf * 0.88f, 0f, -0.02f),
                        new Vector3(0.5f, 1.4f, 0.05f), Palette.Timber, safe: false));
                }
            }

            Box("OwlHouse_Porch", new Vector3(0f, 0.15f, HouseFront - 0.8f), new Vector3(5f, 0.3f, 1.6f), Palette.Timber,
                safe: true);
        }

        private void BuildPlaza()
        {
            // Plaza maple breaks the space asymmetrically (spec §4).
            Primitive(PrimitiveType.Cylinder, "Maple_Trunk", new Vector3(-4.5f, 1.5f, 2f), new Vector3(0.5f, 1.5f, 0.5f),
                Palette.Timber, safe: false);
            Decor(Primitive(PrimitiveType.Sphere, "Maple_Canopy", new Vector3(-4.5f, 4.1f, 2f),
                new Vector3(3.6f, 3f, 3.6f), Palette.Hedge, safe: false));
        }

        private void BuildBoundary()
        {
            // Block edges. With the street set the boundary hedge models draw them and these stay as colliders.
            BoundaryBox("Hedge_North", new Vector3(0f, 0.7f, 17.5f), new Vector3(44f, 1.4f, 1f));
            if (PipHouse)
            {
                // Pip's house closes the middle of the south edge (EnvironmentLayout.SouthGapHalfX): its deck, rails and
                // beds stand where the middle hedge module was, the boundary wall behind them.
                float gap = EnvironmentLayout.SouthGapHalfX;
                float span = 22f - gap;
                BoundaryBox("Hedge_South", new Vector3(-(gap + span * 0.5f), 0.7f, -17.5f), new Vector3(span, 1.4f, 1f));
                // Case 01 "Lantern": the side passage's gate opens the line east of the house (its posts and the short
                // hedge modules either side block, LanternSet); the collider stops at the opening and goes on past it.
                float open0 = EnvironmentLayout.SideGateX - EnvironmentLayout.SideGateOpening * 0.5f;
                float open1 = EnvironmentLayout.SideGateX + EnvironmentLayout.SideGateOpening * 0.5f;
                BoundaryBox("Hedge_SouthEast", new Vector3((gap + open0) * 0.5f, 0.7f, -17.5f), new Vector3(open0 - gap, 1.4f, 1f));
                BoundaryBox("Hedge_SouthEastPassage", new Vector3((open1 + 22f) * 0.5f, 0.7f, -17.5f), new Vector3(22f - open1, 1.4f, 1f));
            }
            else
            {
                BoundaryBox("Hedge_South", new Vector3(0f, 0.7f, -17.5f), new Vector3(44f, 1.4f, 1f));
            }
            // Living street, phase 2: the west hedge opens where the lane runs on into the west lane, which has its own edges
            // (its north row behind the Hallorans and past the steps' slot, its south row and its west end).
            float westLow = EnvironmentLayout.WestGapMinZ;
            float westHigh = EnvironmentLayout.WestGapMaxZ;
            BoundaryBox("Hedge_West", new Vector3(-21.5f, 0.7f, (-18f + westLow) * 0.5f), new Vector3(1f, 1.4f, westLow + 18f));
            BoundaryBox("Hedge_WestNorth", new Vector3(-21.5f, 0.7f, (18f + westHigh) * 0.5f), new Vector3(1f, 1.4f, 18f - westHigh));
            float west = WestLaneLayout.WestEndX;
            float westSouth = WestLaneLayout.WestSouthZ;
            BoundaryBox("Hedge_WestLaneNorth", new Vector3((-22f + west) * 0.5f, 0.7f, 17.5f), new Vector3(-22f - west, 1.4f, 1f));
            // The south row opens where the side alley goes through to the backyards (BackyardsLayout).
            float alleyW = BackyardsLayout.AlleyGapMinX;
            float alleyE = BackyardsLayout.AlleyGapMaxX;
            BoundaryBox("Hedge_WestLaneSouth", new Vector3((alleyW + west) * 0.5f, 0.7f, westSouth + 0.5f), new Vector3(alleyW - west, 1.4f, 1f));
            BoundaryBox("Hedge_WestLaneSouthEast", new Vector3((-22f + alleyE) * 0.5f, 0.7f, westSouth + 0.5f), new Vector3(-22f - alleyE, 1.4f, 1f));
            BoundaryBox("Hedge_WestLaneEnd", new Vector3(west + 0.5f, 0.7f, (westSouth + 18f) * 0.5f), new Vector3(1f, 1.4f, 18f - westSouth));
            // Living street (D34): the east hedge opens where the lane runs through, and the east lane has its own edges.
            float gapLow = EnvironmentLayout.EastGapMinZ;
            float gapHigh = EnvironmentLayout.EastGapMaxZ;
            BoundaryBox("Hedge_East", new Vector3(21.5f, 0.7f, (-18f + gapLow) * 0.5f), new Vector3(1f, 1.4f, gapLow + 18f));
            BoundaryBox("Hedge_EastNorth", new Vector3(21.5f, 0.7f, (18f + gapHigh) * 0.5f), new Vector3(1f, 1.4f, 18f - gapHigh));
            float east = LivingStreetLayout.EastEndX;
            float south = LivingStreetLayout.EastSouthZ;
            BoundaryBox("Hedge_LaneNorth", new Vector3((22f + east) * 0.5f, 0.7f, 17.5f), new Vector3(east - 22f, 1.4f, 1f));
            // The south row opens where the backyards' garden gate goes through by the Green's corner (BackyardsLayout).
            float gateW = BackyardsLayout.GateMinX;
            float gateE = BackyardsLayout.GateMaxX;
            BoundaryBox("Hedge_LaneSouth", new Vector3((22f + gateW) * 0.5f, 0.7f, south + 0.5f), new Vector3(gateW - 22f, 1.4f, 1f));
            BoundaryBox("Hedge_LaneSouthEast", new Vector3((gateE + east) * 0.5f, 0.7f, south + 0.5f), new Vector3(east - gateE, 1.4f, 1f));
            // The east end opens into the Green (GreenLayout): a hedge at each corner, then the Green's north and south rows.
            float greenNorth = GreenLayout.NorthHedgeZ + 0.4f;
            float greenSouth = GreenLayout.SouthHedgeZ - 0.4f;
            BoundaryBox("Hedge_LaneEastSouth", new Vector3(east - 0.5f, 0.7f, (south + greenSouth) * 0.5f), new Vector3(1f, 1.4f, greenSouth - south));
            BoundaryBox("Hedge_LaneEastNorth", new Vector3(east - 0.5f, 0.7f, (greenNorth + 18f) * 0.5f), new Vector3(1f, 1.4f, 18f - greenNorth));
            float greenEast = GreenLayout.RailingX;
            BoundaryBox("Hedge_GreenNorth", new Vector3((east + greenEast) * 0.5f, 0.7f, GreenLayout.NorthHedgeZ), new Vector3(greenEast - east, 1.4f, 0.8f));
            BoundaryBox("Hedge_GreenSouth", new Vector3((east + greenEast) * 0.5f, 0.7f, GreenLayout.SouthHedgeZ), new Vector3(greenEast - east, 1.4f, 0.8f));
            if (!UseEnvironmentModels)
            {
                Box("Hedge_SideYard", new Vector3(-6f, 0.8f, 7f), new Vector3(6f, 1.6f, 1f), Palette.Hedge, safe: false);
            }
        }

        private void BoundaryBox(string name, Vector3 center, Vector3 size)
        {
            if (StreetSet)
            {
                // Just under the hedge models' top, whose fitted boxes give the standable top (CollisionRules).
                size.y = SpookyStreet.Core.World.CollisionRules.BoundaryHedgeColliderHeight;
                center.y = size.y * 0.5f;
                ColliderBox(name, center, size, safe: false);
            }
            else
            {
                Box(name, center, size, Palette.Hedge, safe: false);
            }
        }

        private void BuildSkyline()
        {
            // Decorative roofs beyond the hedges supply skyline only (spec §4). Never walkable.
            var houses = new[]
            {
                new Vector4(-16f, 22f, 7f, 5.5f), new Vector4(-8.5f, 24f, 6f, 7f), new Vector4(9f, 23f, 7.5f, 6f),
                new Vector4(17f, 21.5f, 6f, 5f), new Vector4(-27f, 6f, 6f, 6.5f), new Vector4(27f, 3f, 6.5f, 5.5f),
            };
            foreach (var h in houses)
            {
                var position = new Vector3(h.x, 0f, h.y);
                float width = h.z;
                float wallHeight = h.w;
                Decor(Box("Skyline_House", position + new Vector3(0f, wallHeight * 0.5f, 0f),
                    new Vector3(width, wallHeight, 5f), Palette.SkylineWall, safe: false));
                var roof = new GameObject("Skyline_Roof", typeof(MeshFilter), typeof(MeshRenderer));
                roof.transform.SetParent(_root, false);
                roof.transform.localPosition = position + new Vector3(0f, wallHeight, 0f);
                roof.transform.localRotation = Quaternion.Euler(0f, Mathf.Abs(h.x) > 20f ? 90f : 0f, 0f);
                roof.GetComponent<MeshFilter>().sharedMesh = MeshFactory.Prism(width + 0.6f, width * 0.35f, 5.4f);
                _materials.Apply(roof.GetComponent<MeshRenderer>(), Palette.SkylineRoof);

                // A dim window or two keeps the neighbours lived-in without competing with the attic.
                var window = Box("Skyline_Window", position + new Vector3(width * 0.22f, wallHeight * 0.55f, -2.53f),
                    new Vector3(0.7f, 0.9f, 0.05f), Palette.PumpkinAmber, safe: false);
                window.GetComponent<Renderer>().sharedMaterial = _materials.Glow(Palette.PumpkinAmber, 0.45f);
                Decor(window);
            }
        }

        private void BuildSkyCard()
        {
            // A closed dome instead of a single card: the night sky surrounds the block from every camera angle
            // (owner feedback: the card left the sky unfinished when looking sideways or up while gliding).
            // The paint (spec v1.3 Halloween night: horizon mist rising into night violet and a deep violet zenith,
            // paper-cut cloud strips, twinkling stars) comes from MagicSky, which also animates it.
            var dome = new GameObject(SkyDomeName, typeof(MeshFilter), typeof(MeshRenderer));
            dome.transform.SetParent(_root, false);
            dome.transform.localPosition = SkyDomeCentre;
            // The dome and the Green's east bulge as one closed sky (SkyShell, docs/living-street-green.md §1).
            dome.GetComponent<MeshFilter>().sharedMesh = BuildSkyMesh();
            var renderer = dome.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = MagicSky.CreateDomeMaterial(_materials);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        public const string SkyDomeName = "SkyDome";

        /// <summary>Sky dome centre: under the middle of the lawn ring so every neighbour house sits inside it.</summary>
        public static readonly Vector3 SkyDomeCentre =
            new Vector3(SkyModel.DomeCentreX, SkyModel.DomeCentreY, SkyModel.DomeCentreZ);

        /// <summary>Outside the block, the neighbours, the paper clouds and the moon; inside the camera's far plane.</summary>
        public const float SkyDomeRadius = SkyModel.DomeRadius;

        /// <summary>
        /// The closed sky the game draws (<see cref="SkyShell"/>): the dome's grid as <see cref="BuildSkyDomeMesh"/> builds it,
        /// clipped where the Green's east bulge takes over, and the bulge's grid outside the dome, in dome-local metres with
        /// the paint's coordinates on every vertex and, in UV2, how much the paint follows the view direction instead. One
        /// mesh, one draw.
        /// </summary>
        public static Mesh BuildSkyMesh()
        {
            SkyShellMesh shell = SkyShell.Build();
            var vertices = new Vector3[shell.VertexCount];
            var uvs = new Vector2[shell.VertexCount];
            var viewPaint = new Vector2[shell.VertexCount];
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3(shell.X[i], shell.Y[i], shell.Z[i]);
                uvs[i] = new Vector2(shell.U[i], shell.V[i]);
                viewPaint[i] = new Vector2(shell.W[i], 0f);
            }

            // UV2.x: how much the paint follows the view direction (SkyDome.shader; 0 keeps the dome's own paint).
            var mesh = new Mesh { name = "SkyDome", vertices = vertices, uv = uvs, uv2 = viewPaint, triangles = shell.Triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Inward-facing hemisphere (slightly below the horizon so the rim hides under the ground). U wraps around
        /// the azimuth, so the star scatter repeats seamlessly; V runs from the horizon glow to the zenith.
        /// </summary>
        public static Mesh BuildSkyDomeMesh(float radius, int segments = 48, int rings = 16)
        {
            const float bottom = -8f * Mathf.Deg2Rad;
            var vertices = new Vector3[(segments + 1) * (rings + 1)];
            var uvs = new Vector2[vertices.Length];
            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float elevation = Mathf.Lerp(bottom, Mathf.PI * 0.5f, v);
                float y = Mathf.Sin(elevation) * radius;
                float ring = Mathf.Cos(elevation) * radius;
                for (int s = 0; s <= segments; s++)
                {
                    float u = s / (float)segments;
                    float azimuth = u * Mathf.PI * 2f;
                    int i = r * (segments + 1) + s;
                    vertices[i] = new Vector3(Mathf.Sin(azimuth) * ring, y, Mathf.Cos(azimuth) * ring);
                    uvs[i] = new Vector2(u * 3f, Mathf.Clamp01((elevation - bottom * 0.25f) / (Mathf.PI * 0.5f)));
                }
            }

            var triangles = new int[segments * rings * 6];
            int t = 0;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * (segments + 1) + s;
                    int b = a + segments + 1;
                    // Wound to face inward (the camera is inside the dome).
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b + 1;
                }
            }

            var mesh = new Mesh { name = "SkyDome", vertices = vertices, uv = uvs, triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private GameObject Disc(string name, Vector3 centre, float diameter, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(_root, false);
            go.transform.localPosition = centre;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(diameter, 0.02f, diameter);
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }

        /// <summary>Strips the collider from purely decorative pieces (scaled-primitive colliders lie).</summary>
        private static GameObject Decor(GameObject go)
        {
            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }

            return go;
        }

        /// <summary>Invisible gameplay footing (no renderer).</summary>
        private GameObject ColliderBox(string name, Vector3 center, Vector3 size, bool safe)
        {
            var go = new GameObject(name, typeof(BoxCollider));
            go.transform.SetParent(_root, false);
            go.transform.localPosition = center;
            go.GetComponent<BoxCollider>().size = size;
            go.layer = safe ? _safeLayer : 0;
            return go;
        }

        private GameObject Box(string name, Vector3 center, Vector3 size, Color color, bool safe) =>
            Primitive(PrimitiveType.Cube, name, center, size, color, safe);

        private GameObject Primitive(PrimitiveType type, string name, Vector3 center, Vector3 scale, Color color, bool safe)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(_root, false);
            go.transform.localPosition = center;
            go.transform.localScale = scale;
            go.layer = safe ? _safeLayer : 0;
            _materials.Apply(go.GetComponent<Renderer>(), color);
            return go;
        }
    }
}
