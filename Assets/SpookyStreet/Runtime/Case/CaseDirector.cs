using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SpookyStreet.App;
using SpookyStreet.Characters;
using SpookyStreet.Controls;
using SpookyStreet.Core.Animation;
using SpookyStreet.Core.Art;
using SpookyStreet.Core.Case;
using SpookyStreet.Core.Flow;
using SpookyStreet.Core.Nonverbal;
using SpookyStreet.Core.Save;
using SpookyStreet.Core.World;
using SpookyStreet.Player;
using SpookyStreet.Save;
using SpookyStreet.UI;
using SpookyStreet.World;
using UnityEngine;
using UnityEngine.UI;
using LanternKeys = SpookyStreet.Core.Localization.LocalizationKeys.Lantern;
using NoteKeys = SpookyStreet.Core.Localization.LocalizationKeys.Notebook;
using SaveKeys = SpookyStreet.Core.Localization.LocalizationKeys.Save;
using UiKeys = SpookyStreet.Core.Localization.LocalizationKeys.CaseUi;

namespace SpookyStreet.Case
{
    /// <summary>
    /// Runs case 01 "The Lantern on Pip's Porch" in the world (D36). Owns the <see cref="LanternState"/>; every change
    /// goes through <see cref="Do"/>, which applies the pure reducer, autosaves when facts were gained, stages the
    /// world's reaction (the hat at the round window, the bench and window shots, June's way down, the lantern
    /// string) and plays the step's lines: captions in the <see cref="CaptionStrip"/>, everything else on the
    /// <see cref="DialogueView"/> card. Nana Pearl answers through the street's own doorbell (never a knock).
    /// On boot it retires a knocks save, loads the lantern save and rebuilds the world from its facts before any
    /// control is enabled (spec §7); Continue places Pip at the saved safe anchor. Pause freezes captions, the shots
    /// and dialogue input; opening the notebook or a conversation suspends gameplay input and hides the HUD.
    /// <para>The knocks members (<see cref="State"/>, <see cref="Answers"/>, <see cref="View"/>, <see cref="Stepped"/>)
    /// stay as an inert surface for the cutscene package until it moves to the lantern case: the knocks case never
    /// runs, so they never change.</para>
    /// </summary>
    public sealed partial class CaseDirector : MonoBehaviour
    {
        /// <summary>Interaction is blocked this long after a modal closes, so its last press cannot re-trigger it.</summary>
        public const float InteractCooldown = 0.3f;

        /// <summary>Tests point saves at a temporary folder; null uses Application.persistentDataPath.</summary>
        public static string SaveDirectoryOverride { get; set; }

        private GameBootstrap _game;
        private GameFlow _flow;
        private PipMotor _pip;
        private GameUi _ui;
        private Camera _camera;
        private CanvasGroup _hudGroup;
        private LanternSaveStore _store;
        private LanternHintSession _hints;
        private Witness _talking;
        private bool _modal;
        private int _reenableFrame = -1;
        private float _cooldown;
        private bool _continuing;
        private bool _newMystery;
        private bool _juneWalkPending;
        private bool _shotHeld;
        private IReadOnlyList<ScriptLine> _revealAfterNotebook;
        private readonly List<Renderer> _hiddenPip = new List<Renderer>();
        private int _baseObstacles;
        private int _indoorObstacles;
        private Vector3 _lastPip;
        private bool _hasLastPip;
        private readonly InteriorRescue _rescue = new InteriorRescue();
        private CharacterController _pipController;

        /// <summary>Times the interior safety net set Pip down on a safe anchor (tests, diagnostics).</summary>
        public int Rescues { get; private set; }

        /// <summary>The interior safety net's state (tests, diagnostics).</summary>
        public InteriorRescue Rescue => _rescue;

        /// <summary>Why the safety net last moved Pip.</summary>
        public RescueReason LastRescue { get; private set; }

        /// <summary>Frames the safety net slid Pip off a character's head (June) instead of moving her (tests).</summary>
        public int SlideOffFrames { get; private set; }

        /// <summary>A jump of Pip's position larger than this in one frame is a teleport: the camera cuts.</summary>
        public const float TeleportCutDistance = 6f;
        private CaseWorldView _view = CaseWorldView.From(CaseState.Empty);

        /// <summary>The lantern case's facts (the one source of truth; saved).</summary>
        public LanternState Lantern { get; private set; } = LanternState.Empty;

        /// <summary>The child's own right sticker sets per solved question (saved beside the facts; D26).</summary>
        public LanternAnswers LanternAnswers { get; private set; } = LanternAnswers.Empty;

        /// <summary>
        /// Knocks surface for the cutscene package (WP5) until it moves to the lantern case: empty in play (the knocks
        /// case is retired, D36, and nothing in the game performs it); only <see cref="Perform"/> changes it.
        /// </summary>
        public CaseState State => _knocks;

        private CaseState _knocks = CaseState.Empty;
        private Action<CaseStep> _knocksStepped;

        /// <summary>Knocks surface for the cutscene package: always empty.</summary>
        public CaseAnswers Answers => CaseAnswers.Empty;

        /// <summary>What the boot load found.</summary>
        public LanternResume Resume { get; private set; }

        /// <summary>A knocks save was retired and the lantern case has not started: Continue offers the new mystery (§11).</summary>
        public bool NewMysteryWaiting => _newMystery;

        /// <summary>A case save exists on disk (Continue is offered on the title).</summary>
        public bool HasSave { get; private set; }

        /// <summary>The last safe anchor written or restored.</summary>
        public string AnchorId { get; private set; } = LanternAnchors.Start;

        /// <summary>The last step applied (tests and debugging).</summary>
        public LanternStep LastStep { get; private set; }

        /// <summary>June's reveal lines wait for the screen (the reveal cutscene follows them, never cuts in first).</summary>
        public bool RevealLinesWaiting => _revealAfterNotebook != null;

        public string SaveDirectory { get; private set; }

        public CaseUseTargets Targets { get; private set; }
        public CaptionStrip Captions { get; private set; }
        public DialogueView Dialogue { get; private set; }
        public NotebookView Notebook { get; private set; }
        public NoticeCard Notice { get; private set; }
        public InteractionPrompt Prompt { get; private set; }
        public Button NotebookButton { get; private set; }

        /// <summary>The notebook disc's key or button glyph (hidden on touch, where the disc is the control).</summary>
        public ControlGlyphView NotebookPrompt { get; private set; }

        private ControlScheme? _notebookPromptScheme;
        public BenchView Bench { get; private set; }

        /// <summary>The lantern case's props: the star lantern, the window card, the side passage, the string, the badge.</summary>
        public LanternSet Props { get; private set; }

        /// <summary>The interior half's set: route and interior models, colliders, interior on or off, door (null without models).</summary>
        public OwlHouseStage House { get; private set; }

        /// <summary>The workshop mechanism and the rooftop owl (null without models).</summary>
        public WorkshopView Workshop { get; private set; }

        /// <summary>The owl house thresholds and their paper page-turn (D24.1; null without models).</summary>
        public ThresholdTravel Travel { get; private set; }

        /// <summary>June and Aunt Kit (null without models).</summary>
        public CaseCast Cast { get; private set; }

        public CutawayView Cutaway { get; private set; }
        public FinaleView Finale { get; private set; }

        /// <summary>The animated non-verbal UX (D23): replays, bat trail, reading settings (NonverbalLayer).</summary>
        public NonverbalLayer Nonverbal { get; private set; }

        /// <summary>Case 01's cutscenes (S002.5b, D28): the opening, the reveal payoff, their seen set and rewatch.</summary>
        public CaseCutscenes Cutscenes { get; private set; }

        /// <summary>What the street remembers across cases (S002.5b, D29): its file and the changes it shows.</summary>
        public StreetMemoryStage Street { get; private set; }

        /// <summary>The 30 collectible paper bats and the keepsakes file (S004 A1).</summary>
        public PaperBatCollectibles Keepsakes { get; private set; }

        /// <summary>The picture recap beside Continue on the title (S002.5b).</summary>
        public ContinueRecapView Recap { get; private set; }

        /// <summary>The witness in the current conversation (null otherwise).</summary>
        public Witness Talking => _talking;

        /// <summary>The knocks world view with the street's memories laid over it (the booth show, D42; cutscene package).</summary>
        public CaseWorldView View => _view;

        /// <summary>True while the finale's framing holds (lines, then a beat before the notebook).</summary>
        public bool FinalePlaying => Finale != null && Finale.Active;

        /// <summary>
        /// Spec §5: entering the attic blends to a closer shoulder view. Indoors the camera follows the house's room
        /// profiles and never looks through a solid (<see cref="InteriorFraming"/>).
        /// </summary>
        public InteriorFraming Framing { get; private set; }

        /// <summary>The canvas holding captions, the interaction marker, dialogue and the notebook.</summary>
        public Canvas UiCanvas { get; private set; }

        /// <summary>True while a conversation or the notebook is open.</summary>
        public bool ModalOpen => _modal;

        /// <summary>Raised after every applied lantern step.</summary>
        public event Action<LanternStep> LanternStepped;

        /// <summary>Knocks surface for the cutscene package: never raised (the knocks case never runs).</summary>
        public event Action<CaseStep> Stepped
        {
            add => _knocksStepped += value;
            remove => _knocksStepped -= value;
        }

        /// <summary>
        /// Knocks surface for the cutscene package's own tests (WP5) until they move to the lantern case: applies the
        /// knocks reducer to <see cref="State"/> and raises <see cref="Stepped"/>; the world does not react and nothing is
        /// saved. The game never calls it.
        /// </summary>
        public CaseStep Perform(CaseAction action)
        {
            var step = _knocks.Apply(action);
            _knocks = step.State;
            _knocksStepped?.Invoke(step);
            return step;
        }

        /// <summary>
        /// The reveal's stage (§5, the cutscene package): given a stamping step, returns true when it plays the reveal
        /// itself. Null or false: June's reveal lines play on the dialogue card (after the notebook for a notebook stamp).
        /// </summary>
        public Func<LanternStep, bool> PlayReveal { get; set; }

        /// <summary>
        /// Points saves at a fresh temporary folder (PlayMode and visual tests; call before loading the scene). A new
        /// game then starts on the porch in control, as before the opening cutscene existed, unless
        /// <paramref name="playOpening"/> asks for the opening (S002.5b cutscene tests).
        /// </summary>
        public static string UseTemporarySaveDirectory(bool playOpening = false)
        {
            string directory = Path.Combine(Application.temporaryCachePath, "case-saves-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            SaveDirectoryOverride = directory;
            CaseCutscenes.AutoPlayOpening = playOpening;
            return directory;
        }

        public static CaseDirector Create(GameBootstrap game)
        {
            var go = new GameObject("CaseDirector");
            var director = go.AddComponent<CaseDirector>();
            director.Initialize(game);
            return director;
        }

        private void Initialize(GameBootstrap game)
        {
            _game = game;
            _flow = game.Flow;
            _pip = game.Pip;
            _ui = game.Ui;
            _camera = game.CameraRig.OutputCamera;
            _hints = new LanternHintSession { MoveAt = HintMoveAt };

            BuildUi();
            int sightMask = Physics.DefaultRaycastLayers & ~(1 << _pip.gameObject.layer);
            bool models = game.Environment != null && game.Environment.UsesModels;
            // Without the owl house models there is no loft: only the outdoor targets exist.
            var points = models ? LanternWorld.Points : LanternWorld.Points.Where(p => !p.Inside).ToList();
            Targets = new CaseUseTargets(points, Interact, sightMask)
            {
                Filter = IsOffered,
                VerbFor = point => LanternWorld.VerbKey(point.Id, Lantern),
            };
            _pip.UseTargets = Targets;
            Bench = BenchView.Create(transform, _pip, game.Controls, _camera);
            if (models)
            {
                House = OwlHouseStage.Create(transform, game.Environment, game.Materials);
                Workshop = WorkshopView.Create(transform, House.Mechanism, game.Environment.OwlPuppet);
                Cast = CaseCast.Create(transform, game.Materials, _pip.transform);
                Framing = new InteriorFraming(game.CameraRig);
                Travel = ThresholdTravel.Create(transform, _pip);
                Travel.DoorOpen = () => House.DoorOpen;
                Travel.Started += OnCrossingStarted;
                Travel.Moved += OnCrossingMoved;
                Travel.Finished += OnCrossingFinished;
            }

            Cutaway = CutawayView.Create(transform, _camera, (RectTransform)UiCanvas.transform);
            Finale = FinaleView.Create(transform);
            _baseObstacles = game.CameraRig.ObstacleLayers;
            int safe = LayerMask.NameToLayer(SafeGroundTracker.SafeGroundLayerName);
            int ignore = LayerMask.NameToLayer("Ignore Raycast");
            _indoorObstacles = _baseObstacles & ~(safe >= 0 ? 1 << safe : 0) & ~(ignore >= 0 ? 1 << ignore : 0);

            // Title: Continue resumes the save; New game asks first when a case is in progress.
            _ui.ContinueButton.onClick.AddListener(OnContinue);
            _ui.NewGameButton.onClick.RemoveAllListeners();
            _ui.NewGameButton.onClick.AddListener(OnNewGame);

            Street = StreetMemoryStage.Create(transform, game);
            Keepsakes = PaperBatCollectibles.Create(transform, game);
            Keepsakes.CanCollect = () => _flow.State == GameState.Playing && !_modal && !(Cutscenes != null && Cutscenes.Playing);
            BuildKeepsakePlay(game);
            BuildLivingStreet(game);
            BuildBoothKnock();
            var hook = LanternStage.StarLanternSpot;
            Vector3? hang = Living != null && Living.Set != null && Living.Set.PorchLantern != null
                ? Living.Set.PorchLantern.position
                : new Vector3(hook.X, hook.Y, hook.Z);
            Props = LanternSet.Create(transform, game.Materials, _pip.transform, hang);
            Recap = ContinueRecapView.Create(_ui);
            LoadSave();
            Nonverbal = NonverbalLayer.Create(this, game);
            Cutscenes = CaseCutscenes.Create(this, game);
            _flow.StateChanged += OnStateChanged;
        }

        private void BuildUi()
        {
            var canvas = UiFactory.CreateCanvas("CaseUi", 5);
            canvas.transform.SetParent(transform, false);
            UiCanvas = canvas;
            var root = (RectTransform)canvas.transform;
            Prompt = InteractionPrompt.Create(root);
            Dialogue = DialogueView.Create(root);
            Dialogue.CanAdvance = () => _flow.State == GameState.Playing;
            Dialogue.Finished += OnDialogueFinished;
            Notebook = NotebookView.Create(root);
            Notebook.State = () => Lantern;
            Notebook.Answers = () => LanternAnswers;
            Notebook.Solve = SolveQuestion;
            Notebook.RequestHint = RequestHint;
            Notebook.ReplayRequested = ConfirmReplay;
            Notebook.Closed += OnNotebookClosed;
            Notebook.Keepsakes = () => Keepsakes != null ? Keepsakes.State : null;
            Notebook.KeepsakePages = _keepsakePages;
            var safe = UiFactory.Stretch(UiFactory.Rect(root, "CaptionSafeArea"));
            safe.gameObject.AddComponent<SafeAreaFitter>();
            Captions = CaptionStrip.Create(safe);
            Captions.ViewCamera = _camera;
            Captions.Listener = () => _pip.transform.position;
            Captions.MutesSounds = () => MomentHeld;
            Notebook.ShowCaption = key => Captions.ShowNow(key);

            var notices = UiFactory.CreateCanvas("CaseNotices", 15);
            notices.transform.SetParent(transform, false);
            Notice = NoticeCard.Create(notices.transform);

            // HUD: the notebook disc joins Pause top-right (left-handed layouts mirror it with the cluster).
            var pause = (RectTransform)_ui.PauseButton.transform;
            bool mirrored = pause.anchorMin.x < 0.5f;
            var disc = UiFactory.FeltDisc(_ui.Hud.transform, "NotebookButton", UiSpriteCatalog.FeltDiscNight,
                Palette.WarmPaper, UiSpriteCatalog.IconNotebook, Palette.WarmPaper, null, UiFactory.SystemDiscDiameter,
                pause.anchorMin, pause.anchoredPosition + new Vector2(mirrored ? 118f : -118f, 0f), UiFactory.HudFeltAlpha);
            var button = disc.gameObject.AddComponent<Button>();
            button.targetGraphic = disc;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(OpenNotebook);
            NotebookButton = button;
            NotebookPrompt = ControlGlyphView.Create(disc.transform, "NotebookPrompt", new Vector2(0.5f, 0f),
                new Vector2(0f, -34f), 46f);
            NotebookPrompt.Backed = true;

            _hudGroup = _ui.Hud.GetComponent<CanvasGroup>();
            if (_hudGroup == null)
            {
                _hudGroup = _ui.Hud.AddComponent<CanvasGroup>();
            }
        }

        private void OnDestroy()
        {
            OnDestroyLivingStreet();
            if (_flow != null)
            {
                _flow.StateChanged -= OnStateChanged;
            }
        }

        // ------------------------------------------------------------------------------------------- save and resume

        private void LoadSave()
        {
            SaveDirectory = SaveDirectoryOverride ?? Application.persistentDataPath;
            var fs = new DiskSaveFileSystem();
            // §11: a knocks save from before the lantern case is set aside first (once), so neither the case, the street
            // nor the cutscenes ever read it; the title then offers the new mystery.
            TryStore(() => KnocksCaseRetirement.Run(fs, SaveDirectory));
            _newMystery = false;
            TryStore(() => _newMystery = KnocksCaseRetirement.NewMysteryWaiting(fs, SaveDirectory));
            _store = new LanternSaveStore(fs, SaveDirectory);
            try
            {
                Resume = _store.Load();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CaseDirector] Save load failed: " + e.Message);
                Resume = null;
            }

            HasSave = Resume != null && Resume.CanContinue;
            Lantern = HasSave ? Resume.State : LanternState.Empty;
            LanternAnswers = HasSave ? Resume.Answers : LanternAnswers.Empty;
            AnchorId = HasSave ? LanternAnchors.Resolve(Resume.AnchorId) : LanternAnchors.Start;
            // The street beside the case save (D29); a stamped save without a street file teaches it now.
            Street.Load(SaveDirectory, Lantern);
            Keepsakes.Load(SaveDirectory);
            Living?.Load(SaveDirectory);
            RefreshKeepsakes();
            // Spec §7: restore props from facts before enabling controls (the title is up; play has not started).
            ApplyWorld();
            RefreshTitle();
            if (Debug.isDebugBuild)
            {
                Debug.Log($"[CaseDirector] Save {Resume?.Status} in {SaveDirectory}: {Lantern}, anchor {AnchorId}" +
                          (_newMystery ? ", a new mystery is waiting" : string.Empty));
            }

            if (Resume != null && Resume.NoticeBodyKey != null)
            {
                if (Resume.OffersFreshStart)
                {
                    Notice.Show(Resume.NoticeHeadingKey, Resume.NoticeBodyKey, SaveKeys.StartFresh, StartFreshAfterNotice,
                        SaveKeys.Back, null);
                }
                else
                {
                    Notice.Show(null, Resume.NoticeBodyKey, SaveKeys.Back, null);
                }
            }
        }

        private void StartFreshAfterNotice()
        {
            TryStore(() => _store.StartFresh());
            ResetCase();
            RefreshTitle();
        }

        /// <summary>
        /// Continue and its picture recap (only with a case in progress or closed, or the new mystery's card after a
        /// retired knocks save), New game's style.
        /// </summary>
        private void RefreshTitle()
        {
            bool inProgress = HasSave && Lantern.Count > 0;
            _ui.SetHasSave(inProgress || _newMystery);
            RefreshContinueDetail(inProgress);
            Recap?.Show(inProgress ? ContinueRecap.Build(Lantern, AnchorId) : null);
        }

        /// <summary>The knocks world view with what the street remembers laid over it (the booth, D29, D42).</summary>
        private CaseWorldView ComposeView()
        {
            var view = CaseWorldView.From(CaseState.Empty);
            return Street != null ? Street.Compose(view) : view;
        }

        /// <summary>Writes the case now (fact changes and closure). Returns false when nothing was written.</summary>
        public bool Autosave()
        {
            var tracker = _pip.GetComponent<SafeGroundTracker>();
            Vector3 safe = tracker != null && tracker.HasAnchor ? tracker.Anchor : _pip.transform.position;
            string anchor = LanternWorld.NearestAnchor(safe.x, safe.y, safe.z);
            bool written = false;
            TryStore(() => written = _store.Save(Lantern, anchor, LanternAnswers));
            if (written)
            {
                AnchorId = anchor;
                HasSave = true;
                _newMystery = false;
            }

            return written;
        }

        private static void TryStore(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                // A failed write never stops play; the previous copy stays valid (SaveWritePlanner).
                Debug.LogWarning("[CaseDirector] Save failed: " + e.Message);
            }
        }

        /// <summary>The street remembers the lantern case (its stamp is in the street's file and not resting in a replay).</summary>
        internal bool StreetRemembersCase => Street != null && Street.Live.Remembers(LanternCase.CaseId);

        /// <summary>Rebuilds every staged prop from facts (resume, new game, replay).</summary>
        private void ApplyWorld()
        {
            Street?.Rebuild(Lantern);
            var view = ComposeView();
            _view = view;
            _juneWalkPending = false;
            _shotHeld = false;
            _revealAfterNotebook = null;
            Cutaway.End(false);
            Finale.End();
            Travel?.Cancel();
            Travel?.ResetTracker();
            if (House != null)
            {
                // The lantern case never opens the owl house's front door: the loft is reached by the treehouse way.
                House.SetDoor(view.FrontDoor == DoorState.Open);
                House.NookWallHidden = false;
            }

            if (Workshop != null)
            {
                // Only the street's memories move the workshop now: the owl show stays after the stamp (D42).
                Workshop.SetState(view.ServicePanelOpen, view.ArmLinked, view.Owl == OwlState.Bowing);
                Workshop.WindEnabled = view.Owl == OwlState.Bowing;
            }

            Cast?.ApplyLantern(Lantern);
            Props?.Apply(Lantern, StreetRemembersCase);
        }

        /// <summary>Whether a lantern target exists in the world right now (June's spots, the table until the stamp...).</summary>
        private bool IsOffered(LanternPoint point)
        {
            Vector3 pip = _pip.transform.position;
            bool inside = CaseRouteLayout.Inside(pip.x, pip.z);
            if (Cast != null && Cast.JuneWalking &&
                (point.Id == LanternStage.JuneLookout || point.Id == LanternWorld.JunePorch))
            {
                // June is on her way down: she answers once she has reached her mark.
                return false;
            }

            return LanternWorld.IsOffered(point.Id, Lantern, inside);
        }

        /// <summary>
        /// After the stamp the owl booth's shutter is a free-world target again (S004, D42): Use knocks three times and the
        /// owl bows. It is never a clue of the lantern case.
        /// </summary>
        private void BuildBoothKnock()
        {
            var booth = CaseStage.AllPoints.First(p => p.Id == CaseStage.PointOwlBooth);
            var at = new Vector3(booth.Position.X, booth.Position.Y, booth.Position.Z);
            BoothKnock = new ExtraUseTarget
            {
                VerbKey = SpookyStreet.Core.Localization.LocalizationKeys.Verbs.Knock,
                Marker = at + Vector3.up * 1.1f,
                Offered = feet =>
                {
                    float dx = feet.x - at.x, dz = feet.z - at.z;
                    return _flow.State == GameState.Playing && Street != null && Street.ShowClock.Running &&
                           !CaseRouteLayout.Inside(feet.x, feet.z) && dx * dx + dz * dz <= booth.Reach * booth.Reach;
                },
                Interact = () => Street.KnockShutter(Workshop),
            };
            Targets.AddExtra(BoothKnock);
        }

        /// <summary>The owl booth's shutter (after the stamp; tests).</summary>
        public ExtraUseTarget BoothKnock { get; private set; }

        /// <summary>Use on <paramref name="point"/>, as the Use button does on the selected target (tests).</summary>
        public void Use(LanternPoint point) => Interact(point);

        private void Interact(LanternPoint point)
        {
            Do(LanternWorld.ActionFor(point.Id, Lantern));
        }

        private void ResetCase()
        {
            Lantern = LanternState.Empty;
            LanternAnswers = LanternAnswers.Empty;
            _knocks = CaseState.Empty;
            Notebook.Session.Reset();
            AnchorId = LanternAnchors.Start;
            _hints = new LanternHintSession { MoveAt = HintMoveAt };
            CloseModals();
            Captions.Clear();
            Bench.End();
            ApplyWorld();
            Nonverbal?.OnCaseReset();
            Cutscenes?.OnCaseReset();
        }

        /// <summary>The radio (HUD disc or notebook): the next hint for the current objective (returns its key).</summary>
        public string RequestHint()
        {
            var tier = _hints.NextTier(Lantern);
            string key = _hints.Request(Lantern);
            Nonverbal?.OnHintGiven(tier, Lantern);
            return key;
        }

        /// <summary>The tier the radio gives next.</summary>
        public HintTier NextHintTier => _hints.NextTier(Lantern);

        /// <summary>The move that blocks Pip where she stands (tier 3 exists only then, D26 §6), or None.</summary>
        public HintMove HintMoveAt(LanternObjective objective)
        {
            var p = _pip.transform.position;
            return HintMoves.For(objective, p.x, p.y, p.z);
        }

        // ------------------------------------------------------------------------------------------------- title

        private void OnContinue()
        {
            if (_newMystery && !(HasSave && Lantern.Count > 0))
            {
                // "A new mystery is waiting": Continue starts the lantern case on Pip's porch (§11).
                TryStore(() => _store.StartFresh());
                ResetCase();
                _continuing = false;
                _flow.StartNewGame();
                // It is the lantern case's first evening: the opening plays before control, as on a New game (the
                // retired knocks case's seen set went with ResetCase).
                Cutscenes?.OnNewGame();
                return;
            }

            _continuing = true;
            _flow.StartNewGame();
            // S004: the first load after the stamp plays "the street remembers" before control (once per save).
            Cutscenes?.OnContinue();
        }

        private void OnNewGame()
        {
            if (LanternProgress.HasProgress(Lantern) || !Keepsakes.State.IsEmpty || (Living != null && !Living.State.IsEmpty))
            {
                Notice.Show(null, UiKeys.NewGameConfirm, UiKeys.NewGameConfirmYes, StartNewGameConfirmed,
                    UiKeys.NewGameConfirmNo, null);
                return;
            }

            StartNewCase();
        }

        /// <summary>A confirmed New game starts Pip over as the new kid: the street forgets (D29), keepsakes go (decision 4).</summary>
        private void StartNewGameConfirmed()
        {
            Street?.OnNewGame(LanternState.Empty);
            Keepsakes?.OnNewGame();
            Living?.OnNewGame();
            _keepsakePages.Reset();
            RefreshKeepsakes();
            StartNewCase();
        }

        private void StartNewCase()
        {
            if (HasSave)
            {
                TryStore(() => _store.StartFresh());
            }

            ResetCase();
            _continuing = false;
            _flow.StartNewGame();
            // D28: the opening plays on the arrival porch before control (Continue plays it only from the new mystery card).
            Cutscenes?.OnNewGame();
        }

        private void OnStateChanged(GameState previous, GameState current)
        {
            if (previous == GameState.Title && current == GameState.Playing)
            {
                // GameBootstrap has already placed Pip on the arrival porch; Continue moves Pip to the saved anchor.
                if (_continuing)
                {
                    var point = LanternWorld.RestorePoint(AnchorId, out string resolved);
                    AnchorId = resolved;
                    _pip.Teleport(new Vector3(point.X, point.Y, point.Z));
                    _continuing = false;
                }

                // A resume in the interior starts there, with the camera already in the room.
                CutCamera();
                Travel?.ResetTracker();
                _cooldown = InteractCooldown;
            }

            if (current == GameState.Title)
            {
                ResetPresentation();
                RefreshTitle();
            }

            if (current == GameState.Playing && (_modal || (Travel != null && Travel.Active)))
            {
                // GameBootstrap re-enabled gameplay input on resume; a conversation, the notebook or a page-turn still
                // owns it (a crossing gives it back itself when the page has gone).
                _game.Controls.SetGameplayEnabled(false);
            }
        }

        private void ResetPresentation()
        {
            Living?.ResetPresentation();
            Travel?.Cancel();
            Framing?.Release();
            CloseModals();
            Captions.Clear();
            Bench.End();
            Finale.End();
            _shotHeld = false;
            _revealAfterNotebook = null;
        }

        /// <summary>The character Pip is talking to, or the one the Use prompt offers to talk to (kept in the camera's view).</summary>
        private Vector3? FocusPoint()
        {
            var witness = _talking;
            if (witness == null && Targets.HasTarget && Targets.Current != null && Targets.Current.IsTalk)
            {
                witness = WitnessFor(LanternWorld.SpeakerOf(LanternWorld.ActionFor(Targets.Current.Id, Lantern).Witness));
            }

            return witness != null && witness.gameObject.activeInHierarchy ? witness.transform.position : (Vector3?)null;
        }

        /// <summary>
        /// Puts the camera straight behind Pip in Pip's place (a threshold crossing, a resume, a replay, any teleport):
        /// the room's framing indoors, the follow camera outside, with nothing eased across the cut, so the lens never
        /// travels through the void between the street and the interior.
        /// </summary>
        public void CutCamera()
        {
            var rig = _game.CameraRig;
            if (rig == null)
            {
                return;
            }

            Vector3 pip = _pip.transform.position;
            float yaw = _pip.transform.eulerAngles.y;
            bool inside = CaseRouteLayout.Inside(pip.x, pip.z);
            rig.ObstacleLayers = inside ? _indoorObstacles : _baseObstacles;
            Bench?.End();
            House?.Tick(pip, pip);
            HideSkyIndoors(pip, pip);
            rig.Orbit.Snap(yaw);
            if (Framing != null)
            {
                Framing.Snap(pip, House != null && House.DoorOpen);
            }

            rig.Cut(yaw);
            _lastPip = pip;
            _hasLastPip = true;
        }

        /// <summary>The interior half each frame: doors, interior on or off, camera indoors, the nook peek, the finale beat.</summary>
        private void TickStage(Vector3 pip, float dt)
        {
            if (House != null)
            {
                if (_hasLastPip && (pip - _lastPip).sqrMagnitude > TeleportCutDistance * TeleportCutDistance)
                {
                    // Pip was moved far in one frame (a teleport): cut, never ease across.
                    CutCamera();
                }

                _lastPip = pip;
                _hasLastPip = true;
                House.Tick(pip, _camera.transform.position);
                HideSkyIndoors(pip, _camera.transform.position);
                Cast?.ShowJuneIndoors(House.InteriorShown);
                bool inside = CaseRouteLayout.Inside(pip.x, pip.z);
                var rig = _game.CameraRig;
                rig.ObstacleLayers = inside ? _indoorObstacles : _baseObstacles;
                Framing.Tick(pip, House.DoorOpen, FocusPoint(), dt);
            }

        }

        // ----------------------------------------------------------------------------------------------- the case

        /// <summary>
        /// Applies <paramref name="action"/> to the lantern case: the one way the world changes it. Autosaves on gained
        /// facts, stages the reaction and plays the lines. Returns the step.
        /// </summary>
        public LanternStep Do(LanternAction action)
        {
            var step = Lantern.Apply(action);
            Lantern = step.State;
            LastStep = step;
            if (action.Kind == LanternActionKind.Solve && step.Outcome == LanternOutcome.Progressed)
            {
                // The comic is drawn from the child's own set: keep it with the solved fact.
                LanternAnswers = LanternAnswers.With(action.Question, action.Stickers);
            }

            if (GainedNotebookNews(step))
            {
                _discWobble = NotebookDiscWobbleSeconds;
            }

            if (step.ShouldAutosave)
            {
                Autosave();
            }

            if (step.StampedCase)
            {
                // "Case closed": the street remembers (the badge, the string's big lantern, the groups at Pip's porch).
                Street?.Observe(Lantern);
            }

            Props?.Apply(Lantern, StreetRemembersCase);
            Stage(action, step);
            var lines = ToScript(step.Lines, out var nameKeys);
            if (action.Kind == LanternActionKind.Talk && Street != null)
            {
                // A friend who remembers an earlier case greets Pip with a changed line (S003a; rests during a replay).
                var retold = Street.Retell(LanternWorld.SpeakerOf(action.Witness), lines);
                if (!ReferenceEquals(retold, lines))
                {
                    lines = retold;
                    nameKeys = null;
                }
            }

            if (action.Kind == LanternActionKind.Talk)
            {
                // A friend notices a keepsake piece Pip wears, once ever (S004 A2); an unnamed June keeps her name tab.
                lines = WithCostumeRemark(LanternWorld.SpeakerOf(action.Witness), lines);
                if (nameKeys != null)
                {
                    string last = nameKeys.Count > 0 ? nameKeys[nameKeys.Count - 1] : null;
                    while (nameKeys.Count < lines.Count)
                    {
                        nameKeys.Add(last);
                    }
                }
            }

            PlayLines(action, lines, nameKeys);
            if (step.StampedCase)
            {
                StageReveal(step);
            }

            LanternStepped?.Invoke(step);
            return step;
        }

        /// <summary>Lantern lines as dialogue lines, with the name tab each needs (June unnamed before her reveal, Nana Pearl).</summary>
        private static IReadOnlyList<ScriptLine> ToScript(IReadOnlyList<LanternLine> lines, out List<string> nameKeys)
        {
            var script = new List<ScriptLine>(lines.Count);
            nameKeys = null;
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                script.Add(new ScriptLine(LanternWorld.IsCaption(line) ? Speaker.Caption : LanternWorld.SpeakerOf(line.Voice), line.Key));
                string name = LanternWorld.NameKeyOverride(line);
                if (name != null)
                {
                    nameKeys ??= new List<string>(new string[lines.Count]);
                }

                if (nameKeys != null)
                {
                    while (nameKeys.Count < i)
                    {
                        nameKeys.Add(null);
                    }

                    if (nameKeys.Count == i)
                    {
                        nameKeys.Add(name);
                    }
                    else
                    {
                        nameKeys[i] = name;
                    }
                }
            }

            return script;
        }

        /// <summary>The "Look up" shot's name (<see cref="LanternShots.LookUp"/>).</summary>
        public static readonly string LookUpShot = LanternShots.LookUp.Name;

        /// <summary>The loft's view of Pip's porch (<see cref="LanternShots.WindowView"/>).</summary>
        public static readonly string WindowViewShot = LanternShots.WindowView.Name;

        private void Stage(LanternAction action, LanternStep step)
        {
            _shotHeld = false;
            switch (action.Kind)
            {
                case LanternActionKind.SitOnBench:
                    Bench.Begin();
                    _shotHeld = true;
                    break;
                case LanternActionKind.LookUp:
                    // A telephoto look up the lane: the pointy hat ducks at the round window, every time (§8).
                    Bench.Begin(LanternShots.LookUp, BenchView.ShotHoldSeconds);
                    Props?.DuckHat();
                    _shotHeld = true;
                    break;
                case LanternActionKind.LookOutWindow:
                    Bench.Begin(LanternShots.WindowView, BenchView.ShotHoldSeconds);
                    _shotHeld = true;
                    break;
                case LanternActionKind.MeasurePrints:
                    StageMeasure();
                    break;
                case LanternActionKind.Talk:
                    if (action.Witness == LanternWitness.June && step.Gains(LanternFact.JuneMet) && !step.State.Stamped)
                    {
                        // She follows Pip down once her lines are done, and waits by Pip's porch (§8).
                        _juneWalkPending = true;
                    }

                    if (action.Witness == LanternWitness.June && SaysShyHello(step))
                    {
                        // "Oh! Hello…": hands folded, a small low wave, a toe scuff (no prop, no direction: D26).
                        Cast?.June?.PlayGesture(CharacterClips.ShyHello, null);
                    }

                    break;
            }

            if (_shotHeld)
            {
                // A held case shot starts clean: no street caption left over from before it (e.g. the Lantern Walk's).
                Captions.Clear();
            }
        }

        private static bool SaysShyHello(LanternStep step)
        {
            foreach (var line in step.Lines)
            {
                if (line.Key == LanternKeys.JuneShy)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Measure (§3): Pip stands beside the small prints and sets her boot by the middle one, then steps back; her
        /// boot print stays in the soil. The clip compares; the child concludes (D26).
        /// </summary>
        private void StageMeasure()
        {
            if (Props == null)
            {
                return;
            }

            var spot = Props.MeasureSpot;
            // Her boot beside the prints is the moment: no street sound caption over it (one posted on her way here drops).
            Captions.DropSounds();
            _measureUntil = Time.time + Case01PoseArt.Measure.Seconds;
            _pip.Teleport(new Vector3(spot.Position.X, spot.Position.Y + 0.02f, spot.Position.Z));
            _pip.transform.rotation = Quaternion.Euler(0f, spot.FacingYaw, 0f);
            var avatar = _pip.GetComponent<PipAvatar>();
            MeasurePlayed = avatar != null && avatar.Animator != null && avatar.Animator.PlayOneShot(PipClips.Measure);
        }

        /// <summary>Whether the last Measure played Pip's Measure clip (false without her model: the greybox stands still).</summary>
        public bool MeasurePlayed { get; private set; }

        private float _measureUntil = -1f;

        /// <summary>
        /// True while a held case shot, a cutscene or Pip's Measure frames the moment: street sound captions wait (they
        /// would stay on the strip after it, as "[Creak…]" over the boot and "Lanterns high!" over the bench did).
        /// </summary>
        public bool MomentHeld => (Bench != null && Bench.Active) || (Cutscenes != null && Cutscenes.Playing) || Time.time < _measureUntil;

        /// <summary>
        /// The stamp's payoff (§5): the cutscene package plays the reveal when it can; otherwise June's lines play on the
        /// dialogue card, after the notebook closes when the child stamped the case there.
        /// </summary>
        private void StageReveal(LanternStep step)
        {
            if (PlayReveal != null && PlayReveal(step))
            {
                return;
            }

            // Played from Update once no card is open (after the notebook or June's own lines have closed), never from
            // inside another card's close handlers.
            _revealAfterNotebook = ToScript(LanternReducer.RevealLines, out _);
        }

        private void PlayRevealLines()
        {
            var lines = _revealAfterNotebook;
            _revealAfterNotebook = null;
            if (lines == null || lines.Count == 0)
            {
                return;
            }

            // June says them where she stands (in the loft, or by Pip's porch for a notebook stamp).
            PlayLines(LanternAction.Talk(LanternWitness.June), lines, null);
        }

        private bool _gateCreaking;

        /// <summary>
        /// The lantern case's sound attraction: near the side gate it swings in the breeze and its creak is captioned
        /// once per approach, with the caption's cue pointing at the gate (§7). A place to look, never an answer.
        /// </summary>
        private void TickAttractions(Vector3 pip)
        {
            bool creaks = !_modal && LanternWorld.GateCreaks(Lantern, pip.x, pip.z);
            if (Props != null)
            {
                Props.GateBreeze = creaks;
            }

            if (creaks && !_gateCreaking)
            {
                var gate = LanternStage.SideGateSpot;
                var at = new Vector3(gate.X, 0.8f, gate.Z);
                Captions.ShowKey(LanternKeys.CaptionGateCreak, () => at);
            }

            _gateCreaking = creaks;
        }

        private void SetPipHidden(bool hidden)
        {
            if (hidden)
            {
                foreach (var renderer in _pip.GetComponentsInChildren<Renderer>())
                {
                    if (renderer.enabled)
                    {
                        renderer.enabled = false;
                        _hiddenPip.Add(renderer);
                    }
                }

                return;
            }

            foreach (var renderer in _hiddenPip)
            {
                if (renderer != null)
                {
                    renderer.enabled = true;
                }
            }

            _hiddenPip.Clear();
        }

        private void OnNotebookClosed()
        {
            SetModal(false);
        }

        /// <summary>
        /// Plays a step's lines: captions (the voice <see cref="LanternVoice.Caption"/>, given no name key) in the strip,
        /// the rest on the dialogue card with their name tabs. Nana Pearl speaks as a caption speaker with her own name.
        /// </summary>
        private void PlayLines(LanternAction action, IReadOnlyList<ScriptLine> lines, IReadOnlyList<string> nameKeys)
        {
            var spoken = new List<ScriptLine>(lines.Count);
            var spokenNames = new List<string>(lines.Count);
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                string name = nameKeys != null && i < nameKeys.Count ? nameKeys[i] : null;
                if (line.Speaker == Speaker.Caption && name == null)
                {
                    Captions.ShowKey(line.Key, null);
                }
                else
                {
                    spoken.Add(line);
                    spokenNames.Add(name);
                }
            }

            if (spoken.Count == 0)
            {
                return;
            }

            _talking = action.Kind == LanternActionKind.Talk ? WitnessFor(LanternWorld.SpeakerOf(action.Witness)) : null;
            if (_talking != null)
            {
                _talking.Conversing = true;
                FacePip(_talking.transform.position);
            }

            if (!_shotHeld)
            {
                Bench.End();
            }

            _shotHeld = false;
            SetModal(true);
            Captions.Raised = true;
            bool overrides = nameKeys != null;
            Dialogue.NameKeyAt = overrides ? i => i >= 0 && i < spokenNames.Count ? spokenNames[i] : null : (Func<int, string>)null;
            Dialogue.Play(spoken);
        }

        /// <summary>The witness or cast member who speaks as <paramref name="speaker"/> (null for Pip and captions).</summary>
        internal Witness WitnessOf(Speaker speaker) =>
            speaker == Speaker.Pip || speaker == Speaker.Caption ? null : WitnessFor(speaker);

        private Witness WitnessFor(Speaker speaker)
        {
            var cast = _game.Witnesses;
            if (cast == null)
            {
                return Cast != null ? Cast.For(speaker) : null;
            }

            switch (speaker)
            {
                case Speaker.Bea:
                    return cast.Bea;
                case Speaker.Vale:
                    return cast.Vale;
                default:
                    return Cast != null ? Cast.For(speaker) : null;
            }
        }

        private void FacePip(Vector3 target)
        {
            Vector3 to = target - _pip.transform.position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f)
            {
                _pip.transform.rotation = Quaternion.LookRotation(to, Vector3.up);
            }
        }

        private void OnDialogueFinished()
        {
            Captions.Raised = false;
            if (_talking != null)
            {
                _talking.Conversing = false;
                _talking = null;
            }

            Dialogue.NameKeyAt = null;
            SetModal(false);
            if (_juneWalkPending)
            {
                _juneWalkPending = false;
                Cast?.WalkJuneDownToPorch();
            }

        }

        // ------------------------------------------------------------------------------------------ thresholds

        /// <summary>The page starts to turn: input is ignored and the HUD steps aside until it has gone.</summary>
        private void OnCrossingStarted(ThresholdEnd leaving)
        {
            Bench.End();
            _game.Controls.SetGameplayEnabled(false);
            _reenableFrame = -1;
            _hudGroup.alpha = 0f;
            _hudGroup.blocksRaycasts = false;
            _hudGroup.interactable = false;
        }

        /// <summary>Under the page: Pip is already at the arrival point; the camera cuts into the new place.</summary>
        private void OnCrossingMoved(ThresholdEnd leaving, ThresholdEnd arriving)
        {
            // A sound still captioned belongs to the place Pip left (D26): the street's knocks are not heard indoors.
            Captions.DropSounds();
            CutCamera();
            if (Debug.isDebugBuild)
            {
                Debug.Log($"[CaseDirector] Crossed {leaving} -> {arriving} at {_pip.transform.position:F2}, " +
                          $"camera {(Framing != null && Framing.Active ? Framing.Shot.ToString() : "outdoor")}");
            }
        }

        /// <summary>The page has gone: the player has control again (the arrival zones report on the next frame).</summary>
        private void OnCrossingFinished(ThresholdEnd arrived)
        {
            if (_modal)
            {
                return;
            }

            _reenableFrame = Time.frameCount + 1;
            _hudGroup.alpha = 1f;
            _hudGroup.blocksRaycasts = true;
            _hudGroup.interactable = true;
        }

        // -------------------------------------------------------------------------------------------- notebook

        /// <summary>The notebook disc wobbles this long when a sticker arrives or a question is raised (§5.7).</summary>
        public const float NotebookDiscWobbleSeconds = 0.9f;

        private float _discWobble;

        /// <summary>The disc wobbled for this step: a new sticker or a newly raised question.</summary>
        private static bool GainedNotebookNews(LanternStep step)
        {
            foreach (var fact in step.Gained)
            {
                if (LanternNotebook.StickerFor(fact) != null)
                {
                    return true;
                }
            }

            return LanternNotebook.Raised(step.State).Count > LanternNotebook.Raised(step.Before).Count;
        }

        /// <summary>
        /// The notebook's right set (D26): the reducer checks it again and records the solved fact; the set is saved
        /// with it. Returns the step (null when nothing was recorded).
        /// </summary>
        public LanternStep SolveQuestion(string questionId, IReadOnlyList<string> stickers)
        {
            var step = Do(LanternAction.Solve(questionId, stickers));
            return step.Outcome == LanternOutcome.Progressed ? step : null;
        }

        /// <summary>The notebook's own key (N) or button (North) opens it like the disc; its glyph follows the scheme.</summary>
        private void TickNotebookControl()
        {
            if (NotebookPrompt != null)
            {
                var scheme = ControlSchemeTracker.Current;
                if (_notebookPromptScheme != scheme)
                {
                    _notebookPromptScheme = scheme;
                    NotebookPrompt.Show(ControlGlyphs.For(scheme, ControlPrompt.Notebook));
                }
            }

            if (_game.Controls.ConsumeNotebookPressed() && !_modal && (Cutscenes == null || !Cutscenes.Playing))
            {
                OpenNotebook();
            }
        }

        public void OpenNotebook()
        {
            if (_flow.State != GameState.Playing || _modal)
            {
                return;
            }

            Bench.End();
            SetModal(true);
            Notebook.Open();
        }

        private void ConfirmReplay()
        {
            Notice.Show(null, NoteKeys.ReplayConfirm, NoteKeys.ReplayConfirmYes, Replay, NoteKeys.ReplayConfirmNo, null);
        }

        /// <summary>Confirmed "Replay case": resets only case data and starts again on the arrival porch.</summary>
        public void Replay()
        {
            TryStore(() => _store.Replay());
            Keepsakes?.OnReplay();
            Living?.OnReplay();
            RefreshKeepsakes();
            HasSave = true;
            ResetCase();
            LanternWorld.TryGetAnchor(LanternAnchors.Porch, out var porch);
            _pip.Teleport(new Vector3(porch.X, porch.Y, porch.Z));
            _pip.transform.rotation = Quaternion.identity;
            CutCamera();
            Travel?.ResetTracker();
        }

        // ------------------------------------------------------------------------------------------------ modal

        private void SetModal(bool open)
        {
            _modal = open;
            if (open)
            {
                _game.Controls.SetGameplayEnabled(false);
                _reenableFrame = -1;
                _hudGroup.alpha = 0f;
                _hudGroup.blocksRaycasts = false;
                _hudGroup.interactable = false;
            }
            else
            {
                // Re-enable on the next frame so the press that closed the card never reaches the moveset.
                _reenableFrame = Time.frameCount + 1;
                _cooldown = InteractCooldown;
                _hudGroup.alpha = 1f;
                _hudGroup.blocksRaycasts = true;
                _hudGroup.interactable = true;
            }
        }

        /// <summary>
        /// A cutscene holds the screen (S002.5b): the HUD steps aside and gameplay input is off, as for a conversation;
        /// on release control comes back on the next frame and the arrival triggers start from where Pip now stands.
        /// </summary>
        internal void HoldForCutscene(bool hold)
        {
            if (hold)
            {
                Bench.End();
                _measureUntil = -1f;
                Captions.Clear();
                Prompt.Track(_camera, null, null);
                SetModal(true);
                return;
            }

            SetModal(false);
        }

        /// <summary>Hides Pip while a cutscene frames the world without Pip (the reveal).</summary>
        internal void HidePipForCutscene(bool hidden) => SetPipHidden(hidden);

        private void CloseModals()
        {
            if (_talking != null)
            {
                _talking.Conversing = false;
                _talking = null;
            }

            Dialogue.Cancel();
            Captions.Raised = false;
            Notebook.Cancel();
            DressUp?.Cancel();
            Living?.LanternScreen.Cancel();
            Trunk?.Snap();
            Notice.Hide();
            Cutaway.End(false);
            SetPipHidden(false);
            if (House != null)
            {
                House.NookWallHidden = false;
            }

            if (_modal)
            {
                SetModal(false);
            }
        }

        // ------------------------------------------------------------------------------------- interior safety

        /// <summary>
        /// The sky's dome is an opaque sphere that cuts through the south of the interior (TestFlight 23: a lens there
        /// saw a flat purple wall where the attic should be). Nothing of the sky can be seen from inside the closed
        /// shell, so it is not drawn while Pip or the lens is indoors.
        /// </summary>
        private void HideSkyIndoors(Vector3 pip, Vector3 lens)
        {
            if (_game.Sky != null)
            {
                // A cutscene frames the world from its own lens, wherever Pip stands.
                if ((Cutscenes != null && Cutscenes.Playing) || (Bench != null && Bench.Active))
                {
                    pip = lens;
                }

                _game.Sky.Hidden = InteriorSafety.SkyHidden(pip.x, pip.z, lens.x, lens.z);
            }
        }

        /// <summary>
        /// The interior safety net: off the walkable area, or pushed for several seconds without getting anywhere,
        /// Pip is set down on the nearest safe anchor with a small paper puff. Returns true when Pip was moved.
        /// </summary>
        private bool TickRescue(Vector3 pip, float dt, bool crossing)
        {
            if (House == null || dt <= 0f)
            {
                return false;
            }

            bool controllable = !_modal && !crossing && _game.Controls.GameplayEnabled &&
                                (Cutaway == null || !Cutaway.Active) && !FinalePlaying;
            _rescue.DoorOpen = House.DoorOpen;
            _rescue.ClearCharacters();
            var june = Cast != null ? Cast.June : null;
            if (june != null && june.isActiveAndEnabled)
            {
                Vector3 j = june.transform.position;
                _rescue.AddCharacter(j.x, j.y, j.z);
            }

            var reason = _rescue.Step(dt, pip.x, pip.y, pip.z, _pip.Grounded, _game.Controls.ReadMove().magnitude,
                controllable);
            if (reason == RescueReason.SlideOff)
            {
                // On June's head: slid gently off her (Pip drops to the floor beside June), never teleported.
                if (_pipController == null)
                {
                    _pipController = _pip.GetComponent<CharacterController>();
                }

                _pipController.Move(new Vector3(_rescue.SlideX, 0f, _rescue.SlideZ) * (InteriorRescue.SlideSpeed * dt));
                SlideOffFrames++;
                return false;
            }

            if (reason == RescueReason.None)
            {
                return false;
            }

            var anchor = InteriorSafety.Nearest(pip.x, pip.y, pip.z, reason == RescueReason.Stuck);
            _game.Feedback?.Puff(pip);
            _pip.Teleport(new Vector3(anchor.X, anchor.Y + 0.03f, anchor.Z));
            _pip.transform.rotation = Quaternion.Euler(0f, anchor.Yaw, 0f);
            CutCamera();
            Travel?.ResetTracker();
            _game.Feedback?.Puff(_pip.transform.position);
            Rescues++;
            LastRescue = reason;
            Debug.Log($"[CaseDirector] Safety net ({reason}): Pip at {pip:F2} set down at {anchor}");
            return true;
        }

        // ----------------------------------------------------------------------------------------------- frame

        private void Update()
        {
            bool playing = _flow.State == GameState.Playing;
            if (_reenableFrame >= 0 && Time.frameCount >= _reenableFrame)
            {
                _reenableFrame = -1;
                if (playing && !_modal)
                {
                    _game.Controls.SetGameplayEnabled(true);
                }
            }

            if (!playing)
            {
                Prompt.Track(_camera, null, null);
                return;
            }

            float dt = Time.deltaTime;
            if (_discWobble > 0f && NotebookButton != null)
            {
                _discWobble = Mathf.Max(0f, _discWobble - dt);
                float k = _discWobble / NotebookDiscWobbleSeconds;
                NotebookButton.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_discWobble * 28f) * 14f * k);
            }

            if (_cooldown > 0f)
            {
                _cooldown -= dt;
            }

            TickNotebookControl();
            Vector3 pip = _pip.transform.position;
            if (Travel != null)
            {
                Travel.Tick(dt, !_modal);
                pip = _pip.transform.position;
            }

            bool crossing = Travel != null && Travel.Active;
            TickStage(pip, dt);
            if (Street != null)
            {
                // The show clock counts play on the street only: not indoors, in a cutscene, a conversation or a crossing.
                bool onStreet = !_modal && !crossing && !FinalePlaying && (Cutaway == null || !Cutaway.Active) &&
                                !CaseRouteLayout.Inside(pip.x, pip.z) && (Cutscenes == null || !Cutscenes.Playing);
                Street.Tick(dt, onStreet, Workshop, _game.Witnesses != null ? _game.Witnesses.Vale : null, _camera);
            }

            TickLivingStreet(dt, crossing);
            if (TickRescue(pip, dt, crossing))
            {
                pip = _pip.transform.position;
            }

            if (!_modal && !crossing && !Lantern.Has(LanternFact.LanternGift) && (Cutscenes == null || !Cutscenes.Playing))
            {
                // The intro has ended: Pip comes out and the star lantern glows on her hook (§5).
                Do(LanternAction.Of(LanternActionKind.Intro));
            }

            if (_revealAfterNotebook != null && !_modal && !crossing && !Dialogue.IsOpen && !Notebook.IsOpen)
            {
                // The stamp's payoff: June's reveal lines once the notebook or her own card has closed.
                PlayRevealLines();
            }

            TickAttractions(pip);

            Targets.Suspended = _modal || _cooldown > 0f || crossing;
            Targets.Tick(pip, Bench.Active ? Bench.CameraTransform.forward : _camera.transform.forward);
            Prompt.Track(_camera, Targets.CurrentMarker, Targets.CurrentIcon);
        }
    }
}
