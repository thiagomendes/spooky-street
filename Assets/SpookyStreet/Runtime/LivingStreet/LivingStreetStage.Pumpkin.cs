using System.Collections.Generic;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Audio;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Art;
using SpookyStreet.Core.LivingStreet;
using SpookyStreet.Core.World;
using SpookyStreet.App;
using SpookyStreet.Case;
using SpookyStreet.UI;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.Rendering;
using CarveKeys = SpookyStreet.Core.Localization.LocalizationKeys.PumpkinCarving;

namespace SpookyStreet.LivingStreet
{
    /// <summary>
    /// Nana Pearl's pumpkin carving table in play (docs/living-street.md §4.5, docs/living-street-pumpkin-carving.md).
    /// Use at the table: the camera frames it, Pip walks to her spot and turns to it, the face picker opens low on the
    /// screen and Nana comes out of her door to the table meanwhile. "Let's carve!": Nana lifts the lid with her little
    /// saw, Pip scoops twice with her big spoon and draws the face with her marker, Nana cuts each piece, puts the candle
    /// in and the lid back, and the face lights (<see cref="CarvingTimeline"/>; Back skips to the end). The pumpkin is
    /// saved in the neighbourhood file and glows on Pip's porch steps; Nana goes back in and the camera returns. Every
    /// rule lives in Core (<see cref="CarvingSession"/>, <see cref="NeighbourDoors.Invite"/>, <see cref="PumpkinCarvingLayout"/>).
    /// </summary>
    public sealed partial class LivingStreetStage
    {
        /// <summary>The camera while carving: closer, a little higher, swung off Pip's shoulder so the pumpkin shows.</summary>
        public const float CarveDistance = 2.5f;
        public const float CarvePitch = 28f;
        public const float CarveYawOffset = -58f;

        /// <summary>A carved pumpkin left on the table goes back to a fresh one once Pip is this far away.</summary>
        public const float FreshPumpkinDistance = 9f;

        /// <summary>Pip is walked to her spot at the table at this pace, and is there within this.</summary>
        public const float CarveWalkSpeed = 1.6f;
        public const float CarveSpotTolerance = 0.08f;

        private readonly CarvingSession _carving = new CarvingSession();
        private ModelKit _carveKit;
        private Transform _carveRoot;
        private CarvedPumpkin _tablePumpkin;
        private CarvedPumpkin _stepPumpkin;
        private Transform _bowlPulp;
        private Tool _knife;
        private Tool _spoon;
        private Tool _pen;
        private float _lastCarveTime;
        private bool _tableCarved;
        private bool _nanaGreeted;
        private bool _framing;
        private bool _walkingToTable;

        /// <summary>A hand tool and the turn that makes its working end (+Y once spawned) point where it is aimed.</summary>
        private sealed class Tool
        {
            public Transform Root;
            public Quaternion Base;
            public Transform Pulp;
        }

        public PumpkinPickerView PumpkinScreen { get; private set; }

        /// <summary>The carving visit's state (tests).</summary>
        public CarvingSession Carving => _carving;

        /// <summary>The pumpkin on Nana's table (tests and frames).</summary>
        public CarvedPumpkin TablePumpkin => _tablePumpkin;

        /// <summary>Pip's pumpkin on her porch steps (tests and frames; hidden until she carves one).</summary>
        public CarvedPumpkin StepPumpkin => _stepPumpkin;

        /// <summary>Carvings finished this session (tests; never shown).</summary>
        public int PumpkinsCarved { get; private set; }

        /// <summary>Pip's tools while she works (tests).</summary>
        public bool SpoonShown => _spoon != null && _spoon.Root.gameObject.activeSelf;

        public bool PenShown => _pen != null && _pen.Root.gameObject.activeSelf;

        public bool KnifeShown => _knife != null && _knife.Root.gameObject.activeSelf;

        private void BuildCarving(GameBootstrap game, RectTransform canvas)
        {
            _carveRoot = new GameObject("PumpkinCarving").transform;
            _carveRoot.SetParent(transform, false);
            _carveKit = game.Materials != null
                ? new ModelKit(game.Materials, PumpkinCarvingArt.Folder) { FallbackAtlas = PumpkinCarvingArt.Atlas }
                : null;
            bool models = game.Environment != null && game.Environment.UsesModels && _carveKit != null && _carveKit.Has(PumpkinCarvingArt.Table);
            float correction = game.Environment != null ? game.Environment.ModelYawCorrection : 0f;
            var tableAt = new Vector3(PumpkinCarvingLayout.TableX, 0f, PumpkinCarvingLayout.TableZ);
            var table = models ? _carveKit.Spawn(PumpkinCarvingArt.Table, _carveRoot, tableAt, PumpkinCarvingLayout.TableYaw + correction, 1f, true) : null;
            if (table == null)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = "CarvingTable";
                box.transform.SetParent(_carveRoot, false);
                box.transform.localPosition = tableAt + Vector3.up * PumpkinCarvingArt.TableTopHeight * 0.5f;
                box.transform.localScale = new Vector3(PumpkinCarvingArt.TableWidth, PumpkinCarvingArt.TableTopHeight, PumpkinCarvingArt.TableDepth);
                if (_materials != null)
                {
                    box.GetComponent<Renderer>().sharedMaterial = _materials.Get(Palette.Timber);
                }
            }
            else
            {
                _bowlPulp = ModelKit.FindDeep(table.transform, PumpkinCarvingArt.BowlPulp);
                _bowlPulp?.gameObject.SetActive(false);
            }

            var pumpkinAt = new Vector3(PumpkinCarvingLayout.TableX, PumpkinCarvingLayout.PumpkinY, PumpkinCarvingLayout.TableZ);
            _tablePumpkin = CarvedPumpkin.Create(_carveKit, _materials, _carveRoot, pumpkinAt, PumpkinCarvingLayout.TableYaw + correction, "TablePumpkin");
            _tablePumpkin.Fresh();
            _stepPumpkin = CarvedPumpkin.Create(_carveKit, _materials, _carveRoot,
                new Vector3(PumpkinCarvingLayout.StepPumpkinX, PumpkinCarvingLayout.StepPumpkinY, PumpkinCarvingLayout.StepPumpkinZ),
                PumpkinCarvingLayout.StepPumpkinYaw + correction, "PipPumpkin");
            _stepPumpkin.AddCollider();
            _stepPumpkin.Root.gameObject.SetActive(false);
            _knife = SpawnTool(PumpkinCarvingArt.Knife, pumpkinAt, null);
            _spoon = SpawnTool(PumpkinCarvingArt.Spoon, pumpkinAt, PumpkinCarvingArt.SpoonPulp);
            _pen = SpawnTool(PumpkinCarvingArt.Pen, pumpkinAt, null);
            foreach (var r in _carveRoot.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            Culling.Add(_carveRoot);

            PumpkinScreen = PumpkinPickerView.Create(canvas);
            PumpkinScreen.Carved += OnCarvePressed;
            PumpkinScreen.Closed += OnCarveClosed;
            PumpkinScreen.Skipped += () => _carving.Skip();

            // First in the list, so at the table "Carve" wins over Nana's doorbell (Core: nearer her spot than the stand).
            Targets.Insert(0, new ExtraUseTarget
            {
                VerbKey = CarveKeys.VerbCarve,
                IconName = UiSpriteCatalog.IconExamine,
                Marker = pumpkinAt + Vector3.up * 0.75f,
                Offered = feet => Allowed() && !InWalk && !_carving.Active && Doors.CanInvite(LivingStreetLayout.Pearl) &&
                                  PumpkinCarvingLayout.InReach(feet.x, feet.z),
                Interact = () => OpenCarving(),
            });
        }

        private Tool SpawnTool(string model, Vector3 at, string pulp)
        {
            GameObject go = _carveKit != null ? _carveKit.Spawn(model, _carveRoot, at) : null;
            if (go == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = model;
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(_carveRoot, false);
                go.transform.localScale = new Vector3(0.025f, 0.07f, 0.025f);
                if (_materials != null)
                {
                    go.GetComponent<Renderer>().sharedMaterial = _materials.Get(Palette.Timber);
                }
            }

            go.SetActive(false);
            var tool = new Tool { Root = go.transform, Base = go.transform.rotation };
            tool.Pulp = pulp != null ? ModelKit.FindDeep(go.transform, pulp) : null;
            return tool;
        }

        // ---------------------------------------------------------------------------------------------- visit

        /// <summary>Use at Nana's table (tests call it): the picker opens, Nana comes out, the camera frames the table.</summary>
        public bool OpenCarving()
        {
            string pearl = LivingStreetLayout.Pearl;
            if (_carving.Active || !Doors.CanInvite(pearl) ||
                !Doors.Invite(pearl, PumpkinCarvingLayout.NanaX, PumpkinCarvingLayout.NanaZ, PumpkinCarvingLayout.NanaYaw))
            {
                return false;
            }

            _carving.Open(State.Pumpkin);
            _tablePumpkin.Fresh();
            _tableCarved = false;
            _bowlPulp?.gameObject.SetActive(false);
            _nanaGreeted = false;
            _lastCarveTime = 0f;
            SetModal?.Invoke(true);
            Frame(true);
            _walkingToTable = true;
            PumpkinScreen.Open(_carving.Picker);
            Happened?.Invoke("carving opens");
            return true;
        }

        private void OnCarvePressed()
        {
            if (_carving.Carve())
            {
                PumpkinScreen.ShowCarving();
                Happened?.Invoke("carve " + PumpkinCraft.FaceId(_carving.Face));
            }
        }

        private void OnCarveClosed()
        {
            if (!_carving.Close())
            {
                return;
            }

            Doors.EndCraft(LivingStreetLayout.Pearl);
            Say(CarveKeys.PearlBye, NanaHead());
            EndCarvingView();
            Happened?.Invoke("carving closed");
        }

        /// <summary>The carving's frame: Pip to her spot, Nana's greeting, the timeline, the end. Called after the walk.</summary>
        private void TickCarving(float dt, Vector3 pip)
        {
            if (_framing && _rig != null)
            {
                _rig.KeepBehindYaw = PumpkinCarvingLayout.PipYaw; // the walk's follow hands it back every frame
            }

            if (_carving.Active || _walkingToTable)
            {
                WalkToTable(pip);
            }

            if (!_carving.Active && _carving.Phase != CarvingPhase.Finished)
            {
                if (_tableCarved && (pip - _tablePumpkin.Root.position).sqrMagnitude > FreshPumpkinDistance * FreshPumpkinDistance)
                {
                    // Out of sight down the lane: a fresh pumpkin waits on Nana's table again.
                    _tableCarved = false;
                    _tablePumpkin.Fresh();
                    _bowlPulp?.gameObject.SetActive(false);
                }

                return;
            }

            string pearl = LivingStreetLayout.Pearl;
            bool ready = Doors.AtCraft(pearl);
            if (ready && !_nanaGreeted)
            {
                _nanaGreeted = true;
                Say(State.Pumpkin.HasValue ? CarveKeys.PearlAgain : CarveKeys.PearlPick, NanaHead());
            }

            _carving.Tick(dt, ready);
            if (_carving.Phase == CarvingPhase.Carving || _carving.Phase == CarvingPhase.Finished)
            {
                float before = _lastCarveTime;
                float now = _carving.Phase == CarvingPhase.Finished ? CarvingTimeline.Total : _carving.Time;
                foreach (float start in CarvingTimeline.PipStrokes)
                {
                    if (start >= before && start < now && now - start < 0.5f)
                    {
                        PlayPip(PipClips.Interact);
                    }
                }

                foreach (var line in CarvingTimeline.Lines)
                {
                    if (line.Time >= before && line.Time < now && now - line.Time < 0.5f)
                    {
                        if (line.Speaker == CarvingSpeaker.Pip)
                        {
                            AudioCues.Babble(Speaker.Pip, BabbleEmotion.Happy);
                            Say(line.Key, _pip != null ? _pip.position + Vector3.up * 1.1f : NanaHead());
                        }
                        else
                        {
                            Say(line.Key, NanaHead());
                        }
                    }
                }

                _lastCarveTime = now;
                ApplyMoment(_carving.Moment);
            }

            if (_carving.Phase == CarvingPhase.Finished)
            {
                FinishCarving();
            }
        }

        private void ApplyMoment(CarvingMoment m)
        {
            _tablePumpkin.Show(_carving.Face, m);
            _bowlPulp?.gameObject.SetActive(m.BowlPulp);
            Doors.SetCraftPose(LivingStreetLayout.Pearl, m.NanaClip, m.NanaClipTime);
            float t = _carving.Phase == CarvingPhase.Finished ? CarvingTimeline.Total : _carving.Time;

            // Nana's saw rides in her hand, its blade toward the piece she works on.
            var nana = NanaBody();
            var nanaHand = nana != null ? nana.TreatHand() : (Vector3?)null;
            AimTool(_knife, m.Knife && nanaHand.HasValue, nanaHand ?? Vector3.zero, _tablePumpkin.PiecePoint(_carving.Face, Mathf.Min(m.Cut, PumpkinCraft.Cuts - 1)), 0f);

            // Pip's spoon and marker leave her hand a little at the touch of each reach (her Interact clip).
            Vector3 pipHand = _pip != null ? PipHand() : Vector3.zero;
            float reach = Reach(t);
            bool spoon = m.Tool == CarvingTool.Spoon && _pip != null;
            AimTool(_spoon, spoon, pipHand, _tablePumpkin.Opening(), reach * 0.6f);
            if (_spoon.Pulp != null)
            {
                _spoon.Pulp.gameObject.SetActive(spoon && PipStrokePhase(t) > CarvingTimeline.PipContact);
            }

            int drawing = t >= CarvingTimeline.DrawStart(1) ? 2 : 0;
            AimTool(_pen, m.Tool == CarvingTool.Pen && _pip != null, pipHand, _tablePumpkin.PiecePoint(_carving.Face, drawing), reach * 0.5f);
        }

        /// <summary>0..1..0 around the touch of Pip's current reach.</summary>
        private static float Reach(float t)
        {
            float u = PipStrokePhase(t);
            if (u < 0f)
            {
                return 0f;
            }

            float d = Mathf.Abs(u - CarvingTimeline.PipContact) / 0.3f;
            return d >= 1f ? 0f : 0.5f + 0.5f * Mathf.Cos(d * Mathf.PI);
        }

        /// <summary>Seconds into Pip's current reach, or -1 between reaches.</summary>
        private static float PipStrokePhase(float t)
        {
            foreach (float start in CarvingTimeline.PipStrokes)
            {
                if (t >= start && t < start + CarvingTimeline.PipStroke)
                {
                    return t - start;
                }
            }

            return -1f;
        }

        private static void AimTool(Tool tool, bool shown, Vector3 hand, Vector3 target, float reach)
        {
            if (tool == null)
            {
                return;
            }

            tool.Root.gameObject.SetActive(shown);
            if (!shown)
            {
                return;
            }

            Vector3 to = target - hand;
            if (to.sqrMagnitude < 1e-6f)
            {
                to = Vector3.forward;
            }

            // The grip moves toward the target by `reach` of the way left once the tool's length is taken off.
            float length = 0.12f;
            float gap = Mathf.Max(0f, to.magnitude - length);
            Vector3 grip = hand + to.normalized * (gap * Mathf.Clamp01(reach));
            tool.Root.SetPositionAndRotation(grip, Quaternion.FromToRotation(Vector3.up, (target - grip).normalized) * tool.Base);
        }

        private void FinishCarving()
        {
            var face = _carving.Face;
            ApplyMoment(CarvingTimeline.At(CarvingTimeline.Total));
            Try(() => _store?.CarvePumpkin(face));
            ShowStepPumpkin(State.Pumpkin);
            Doors.SetCraftPose(LivingStreetLayout.Pearl, WalkerClip.Locomotion, 0f);
            Doors.EndCraft(LivingStreetLayout.Pearl);
            PumpkinsCarved++;
            _tableCarved = true;
            AudioCues.StickerDrop();
            AudioCues.Babble(Speaker.Pip, BabbleEmotion.Happy);
            Say(CarveKeys.PipSteps, _pip != null ? _pip.position + Vector3.up * 1.1f : NanaHead());
            _knife.Root.gameObject.SetActive(false);
            _spoon.Root.gameObject.SetActive(false);
            _pen.Root.gameObject.SetActive(false);
            _carving.Reset();
            EndCarvingView();
            Happened?.Invoke("pumpkin " + PumpkinCraft.FaceId(face));
        }

        private void EndCarvingView()
        {
            PumpkinScreen.Cancel();
            Frame(false);
            StopWalkingToTable();
            SetModal?.Invoke(false);
        }

        /// <summary>Shows Pip's pumpkin lit on her steps (null: none, a New game).</summary>
        private void ShowStepPumpkin(PumpkinFace? face)
        {
            if (_stepPumpkin == null)
            {
                return;
            }

            _stepPumpkin.Root.gameObject.SetActive(face.HasValue);
            if (face.HasValue)
            {
                _stepPumpkin.Show(face.Value, CarvingTimeline.At(CarvingTimeline.Total));
            }
        }

        /// <summary>Load, New game and Replay: the steps show what the file holds; any visit in progress is put away.</summary>
        private void ResetCarving()
        {
            if (_carving.Active)
            {
                Doors.EndCraft(LivingStreetLayout.Pearl);
            }

            _carving.Reset();
            PumpkinScreen?.Cancel();
            Frame(false);
            StopWalkingToTable();
            _tableCarved = false;
            _tablePumpkin?.Fresh();
            _bowlPulp?.gameObject.SetActive(false);
            if (_knife != null)
            {
                _knife.Root.gameObject.SetActive(false);
                _spoon.Root.gameObject.SetActive(false);
                _pen.Root.gameObject.SetActive(false);
            }

            ShowStepPumpkin(State.Pumpkin);
        }

        // ------------------------------------------------------------------------------------- Pip and the camera

        private void WalkToTable(Vector3 pip)
        {
            if (_controls == null || _pip == null)
            {
                return;
            }

            float dx = PumpkinCarvingLayout.PipX - pip.x;
            float dz = PumpkinCarvingLayout.PipZ - pip.z;
            float d = Mathf.Sqrt(dx * dx + dz * dz);
            if (_motor != null)
            {
                _motor.FaceYawOverride = d > 0.4f ? Mathf.Atan2(dx, dz) * Mathf.Rad2Deg : PumpkinCarvingLayout.PipYaw;
            }

            if (d <= CarveSpotTolerance || !_walkingToTable)
            {
                _controls.ScriptedMove = Vector2.zero;
                _walkingToTable = false;
                return;
            }

            float max = _motor != null && _motor.TuningData != null ? _motor.TuningData.MaxSpeed : 4f;
            float speed = Mathf.Min(CarveWalkSpeed, d * 3f);
            var dir = new Vector3(dx / d * speed / max, 0f, dz / d * speed / max);
            Transform lens = _lens != null ? _lens.transform : null;
            Vector3 forward = lens != null ? Vector3.ProjectOnPlane(lens.forward, Vector3.up) : Vector3.forward;
            if (forward.sqrMagnitude < 1e-4f)
            {
                forward = Vector3.forward;
            }

            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            _controls.ScriptedMove = new Vector2(Vector3.Dot(dir, right), Vector3.Dot(dir, forward));
        }

        private void StopWalkingToTable()
        {
            _walkingToTable = false;
            if (_controls != null)
            {
                _controls.ScriptedMove = Vector2.zero;
            }

            if (_motor != null)
            {
                _motor.FaceYawOverride = null;
            }
        }

        /// <summary>Frames the table (Pip, the pumpkin and Nana over it) or hands the camera back, eased both ways.</summary>
        private void Frame(bool on)
        {
            if (_rig == null || _framing == on)
            {
                return;
            }

            _framing = on;
            _rig.KeepBehindYaw = on ? PumpkinCarvingLayout.PipYaw : (float?)null;
            _rig.DistanceOverride = on ? CarveDistance : (float?)null;
            _rig.PitchOverride = on ? CarvePitch : (float?)null;
            _rig.YawOffsetTarget = on ? CarveYawOffset : 0f;
            if (on)
            {
                _rig.Recenter();
            }
        }

        private CrowdBody NanaBody()
        {
            foreach (var rig in Set.Doors)
            {
                if (rig.Door.Id == LivingStreetLayout.Pearl && rig.Figures.Count > 0)
                {
                    return rig.Figures[0];
                }
            }

            return null;
        }

        private Vector3 NanaHead()
        {
            var nana = NanaBody();
            return nana != null && Doors.NeighbourShown(LivingStreetLayout.Pearl)
                ? nana.Root.position + Vector3.up * 1.6f
                : LivingStreetSet.DoorPoint(PumpkinCarvingLayout.Door);
        }
    }

    /// <summary>
    /// One carving pumpkin as the game shows it (the CarvingPumpkin art, <see cref="PumpkinCarvingArt"/>): one face's
    /// pieces at a time, the lid lifted aside and set back, the pulp, Pip's marker lines, the cuts dark until the candle
    /// is lit and then glowing at the street jack-o'-lanterns' level. A paper sphere stands in when the art is missing.
    /// </summary>
    public sealed class CarvedPumpkin
    {
        private readonly Dictionary<string, Renderer> _parts = new Dictionary<string, Renderer>();
        private readonly Dictionary<Renderer, Material> _glow = new Dictionary<Renderer, Material>();
        private Material _dark;
        private Transform _lid;
        private Vector3 _lidRest;
        private Transform _pulp;
        private Vector3 _pulpScale;
        private float _yaw;

        public Transform Root { get; private set; }

        public PumpkinFace? Face { get; private set; }

        /// <summary>Pieces shown as cut (dark or lit) and as drawn now (tests).</summary>
        public int CutShown { get; private set; }

        public int DrawnShown { get; private set; }

        public bool Lit { get; private set; }

        public float LidOff { get; private set; }

        public bool PulpShown => _pulp != null && _pulp.gameObject.activeSelf;

        public static CarvedPumpkin Create(ModelKit kit, MaterialLibrary materials, Transform parent, Vector3 at, float yaw, string name)
        {
            var p = new CarvedPumpkin();
            var go = kit != null ? kit.Spawn(PumpkinCarvingArt.Pumpkin, parent, at, yaw) : null;
            if (go == null)
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(parent, false);
                go.transform.localPosition = at + Vector3.up * PumpkinCarvingArt.CentreHeight;
                go.transform.localScale = new Vector3(0.33f, 0.27f, 0.33f);
                if (materials != null)
                {
                    go.GetComponent<Renderer>().sharedMaterial = materials.Get(Palette.Hex(0xEE7F2D));
                }
            }

            go.name = name;
            p.Root = go.transform;
            p._yaw = yaw;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                p._parts[r.gameObject.name] = r;
                if (GlowLevels.IsGlowPart(r.gameObject.name))
                {
                    p._glow[r] = r.sharedMaterial;
                }
            }

            p._dark = materials != null ? materials.Get(Palette.Hex(PumpkinCarvingArt.DarkCutRgb)) : null;
            p._lid = ModelKit.FindDeep(go.transform, PumpkinCarvingArt.Lid);
            p._lidRest = p._lid != null ? p._lid.localPosition : Vector3.zero;
            p._pulp = ModelKit.FindDeep(go.transform, PumpkinCarvingArt.Pulp);
            p._pulpScale = p._pulp != null ? p._pulp.localScale : Vector3.one;
            return p;
        }

        /// <summary>A small solid box so Pip steps round her pumpkin on the stairs.</summary>
        public void AddCollider()
        {
            var box = Root.gameObject.AddComponent<BoxCollider>();
            var bounds = ModelKit.LocalMeshBounds(Root.gameObject);
            box.center = bounds.center;
            box.size = bounds.size.sqrMagnitude > 1e-6f ? bounds.size : Vector3.one * 0.3f;
        }

        /// <summary>An uncut pumpkin with its lid on and its pulp inside.</summary>
        public void Fresh()
        {
            Face = null;
            Apply(null, 0f, 1f, 0, 0, 0f);
        }

        public void Show(PumpkinFace face, CarvingMoment m)
        {
            Face = face;
            Apply(face, m.LidOff, m.Pulp, m.Drawn, m.Cut, m.Glow);
        }

        private void Apply(PumpkinFace? face, float lidOff, float pulp, int drawn, int cut, float glow)
        {
            DrawnShown = 0;
            CutShown = 0;
            Lit = face.HasValue && glow > 0f;
            foreach (string id in PumpkinCarvingArt.Faces)
            {
                bool mine = face.HasValue && PumpkinCraft.FaceId(face.Value) == id;
                for (int k = 0; k < PumpkinCarvingArt.Cuts; k++)
                {
                    bool isCut = mine && k < cut;
                    bool isDrawn = mine && k < drawn && !isCut;
                    if (_parts.TryGetValue(PumpkinCarvingArt.Ink(id, k), out var ink))
                    {
                        ink.gameObject.SetActive(isDrawn);
                    }

                    if (_parts.TryGetValue(PumpkinCarvingArt.Hole(id, k), out var hole))
                    {
                        hole.gameObject.SetActive(isCut);
                        if (isCut)
                        {
                            MaterialLibrary.ApplyAll(hole, Lit || _dark == null ? _glow[hole] : _dark);
                        }
                    }

                    DrawnShown += isDrawn ? 1 : 0;
                    CutShown += isCut ? 1 : 0;
                }
            }

            LidOff = lidOff;
            if (_lid != null)
            {
                // Up off its seat and down beside the pumpkin, front-left on the paper (upright, stem up).
                float u = Mathf.SmoothStep(0f, 1f, lidOff);
                Vector3 rest = Root.TransformPoint(_lidRest);
                Vector3 aside = Root.position + new Vector3(-0.27f, 0.012f, -0.1f);
                Vector3 at = Vector3.Lerp(rest, aside, u) + Vector3.up * (0.12f * Mathf.Sin(u * Mathf.PI));
                _lid.position = at;
            }

            if (_pulp != null)
            {
                _pulp.gameObject.SetActive(pulp > 0.01f);
                _pulp.localScale = _pulpScale * Mathf.Lerp(0.6f, 1f, pulp);
            }
        }

        /// <summary>Roughly where cut-out <paramref name="k"/> sits on the front (world): the eyes high, the mouth low.</summary>
        public Vector3 PiecePoint(PumpkinFace face, int k)
        {
            float x = k == 0 ? -0.056f : k == 1 ? 0.056f : 0f;
            float y = PumpkinCarvingArt.CentreHeight + (k < 2 ? 0.03f : -0.055f);
            var yaw = Quaternion.Euler(0f, _yaw, 0f);
            return Root.position + yaw * new Vector3(x, 0f, -PumpkinCarvingArt.Radius) + Vector3.up * y;
        }

        /// <summary>The open top (where the spoon goes in).</summary>
        public Vector3 Opening() => Root.position + Vector3.up * (PumpkinCarvingArt.CentreHeight + 0.07f);
    }
}
