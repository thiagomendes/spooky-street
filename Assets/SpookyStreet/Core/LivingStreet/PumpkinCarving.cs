using System;
using System.Collections.Generic;
using SpookyStreet.Core.World;
using Keys = SpookyStreet.Core.Localization.LocalizationKeys.PumpkinCarving;

namespace SpookyStreet.Core.LivingStreet
{
    /// <summary>
    /// The four friendly faces Pip can carve at Nana Pearl's porch table (living-street §4.5), chosen from pictures.
    /// None uses a reserved motif (§3.4 rule 6: no moon or star, so no crescent eyes; no owl, fox, moth or bell).
    /// </summary>
    public enum PumpkinFace
    {
        Happy,
        Surprised,
        Sleepy,
        Cheeky,
    }

    /// <summary>The carving table's choices: stable IDs, names, pictures and the picker's focus layout.</summary>
    public static class PumpkinCraft
    {
        public static readonly IReadOnlyList<PumpkinFace> Faces =
            new[] { PumpkinFace.Happy, PumpkinFace.Surprised, PumpkinFace.Sleepy, PumpkinFace.Cheeky };

        /// <summary>What the picker starts on the first time.</summary>
        public const PumpkinFace Default = PumpkinFace.Happy;

        /// <summary>Motifs no face may take (§3.4 rule 6: the Players' puppets and moon, June's star).</summary>
        public static readonly IReadOnlyList<string> ReservedMotifs = new[] { "moon", "star", "owl", "fox", "moth", "bell" };

        /// <summary>Each face has three cut-outs: the left eye, the right eye and the mouth.</summary>
        public const int Cuts = PumpkinCarvingArt.Cuts;

        public static string FaceId(PumpkinFace face)
        {
            switch (face)
            {
                case PumpkinFace.Surprised: return "surprised";
                case PumpkinFace.Sleepy: return "sleepy";
                case PumpkinFace.Cheeky: return "cheeky";
                default: return "happy";
            }
        }

        public static bool TryFace(string id, out PumpkinFace face)
        {
            foreach (var f in Faces)
            {
                if (string.Equals(FaceId(f), id, StringComparison.Ordinal))
                {
                    face = f;
                    return true;
                }
            }

            face = Default;
            return false;
        }

        public static string FaceKey(PumpkinFace face)
        {
            switch (face)
            {
                case PumpkinFace.Surprised: return Keys.FaceSurprised;
                case PumpkinFace.Sleepy: return Keys.FaceSleepy;
                case PumpkinFace.Cheeky: return Keys.FaceCheeky;
                default: return Keys.FaceHappy;
            }
        }

        // The picker's focus graph (S004 UI base): close on top, the row of four faces, the carve button.
        public const string FocusClose = "close";
        public const string FocusCarve = "carve";

        public static string FocusFace(PumpkinFace face) => "face." + FaceId(face);

        public static Flow.UiFocusGraph FocusGraph()
        {
            var graph = new Flow.UiFocusGraph("pumpkin_table");
            graph.Add(FocusClose, 0, Faces.Count - 1);
            for (int i = 0; i < Faces.Count; i++)
            {
                graph.Add(FocusFace(Faces[i]), 1, i);
            }

            graph.Add(FocusCarve, 2, 1);
            graph.Exit = FocusClose;
            graph.DefaultFocus = FocusFace(Faces[0]);
            return graph;
        }
    }

    /// <summary>
    /// The face picker's state: open on Pip's last face (or the default), any number of choices (nothing is committed
    /// until "Let's carve!"), carve or close. Never a wrong choice and never a clock.
    /// </summary>
    public sealed class PumpkinPicker
    {
        public bool IsOpen { get; private set; }

        public PumpkinFace Chosen { get; private set; } = PumpkinCraft.Default;

        public void Open(PumpkinFace? current)
        {
            Chosen = current ?? PumpkinCraft.Default;
            IsOpen = true;
        }

        /// <summary>A face card pressed (ignored while closed).</summary>
        public bool Choose(PumpkinFace face)
        {
            if (!IsOpen)
            {
                return false;
            }

            Chosen = face;
            return true;
        }

        /// <summary>"Let's carve!": the chosen face, and the picker closes. False while closed.</summary>
        public bool TryCarve(out PumpkinFace face)
        {
            face = Chosen;
            if (!IsOpen)
            {
                return false;
            }

            IsOpen = false;
            return true;
        }

        /// <summary>The close disc or Back: nothing is carved and nothing is lost.</summary>
        public bool Close()
        {
            bool was = IsOpen;
            IsOpen = false;
            return was;
        }
    }

    /// <summary>What Pip holds at a moment of the carving.</summary>
    public enum CarvingTool
    {
        None,
        Spoon,
        Pen,
    }

    /// <summary>Who says a line of the carving.</summary>
    public enum CarvingSpeaker
    {
        Pearl,
        Pip,
    }

    /// <summary>One moment of the carving (a pure function of its clock, so 30 and 60 fps show the same thing).</summary>
    public readonly struct CarvingMoment
    {
        public CarvingMoment(float lidOff, float pulp, bool bowlPulp, int drawn, int cut, float glow, CarvingTool tool,
            bool knife, WalkerClip nanaClip, float nanaClipTime, bool done)
        {
            LidOff = lidOff;
            Pulp = pulp;
            BowlPulp = bowlPulp;
            Drawn = drawn;
            Cut = cut;
            Glow = glow;
            Tool = tool;
            Knife = knife;
            NanaClip = nanaClip;
            NanaClipTime = nanaClipTime;
            Done = done;
        }

        /// <summary>The lid's way off the pumpkin and onto the table (0 on, 1 set aside).</summary>
        public float LidOff { get; }

        /// <summary>The pulp left inside (1 full, 0 scooped out).</summary>
        public float Pulp { get; }

        /// <summary>The scooped pulp shows in the bowl on the table.</summary>
        public bool BowlPulp { get; }

        /// <summary>Cut-outs Pip has drawn round with her marker (0..3; the eyes first, then the mouth).</summary>
        public int Drawn { get; }

        /// <summary>Cut-outs Nana has cut (0..3, in order).</summary>
        public int Cut { get; }

        /// <summary>The candle's light through the cuts (0 dark, 1 lit).</summary>
        public float Glow { get; }

        public CarvingTool Tool { get; }

        /// <summary>Nana has her little pumpkin saw in her hand.</summary>
        public bool Knife { get; }

        public WalkerClip NanaClip { get; }

        public float NanaClipTime { get; }

        public bool Done { get; }
    }

    /// <summary>
    /// The carving as it plays once Pip has picked a face and Nana stands at her table (about 13 s, skippable with Back:
    /// she still gets her pumpkin). Nana lifts the lid with her saw (her GiveTreat reach), Pip scoops twice and draws the
    /// eyes and the mouth (her Interact reach), Nana cuts each piece (one reach each), puts the candle in and the lid
    /// back, and the face lights. Nothing can fail and nothing waits on the child.
    /// </summary>
    public static class CarvingTimeline
    {
        /// <summary>Nana's reach: the grown-up GiveTreat clip; the saw meets the pumpkin at its release.</summary>
        public static float NanaStroke => WalkerClips.Seconds(WalkerClip.GiveTreat);

        public static float NanaContact => WalkerClips.GiveRelease;

        /// <summary>Pip's reach: her Interact clip (30 frames), the hand at the pumpkin in its middle.</summary>
        public const float PipStroke = 1.0f;

        public const float PipContact = 0.5f;

        public const float LidSeconds = 0.5f;
        public const float GlowSeconds = 0.6f;
        public const float Gap = 0.1f;

        public static float LidStart => 0f;
        public static float ScoopStart(int i) => NanaStroke + Gap + i * (PipStroke + Gap);
        public static float DrawStart(int i) => ScoopStart(2) + i * (PipStroke + Gap);
        public static float CutStart(int k) => DrawStart(2) + k * NanaStroke;
        public static float LightStart => CutStart(PumpkinCraft.Cuts) + Gap;
        public static float LitAt => LightStart + NanaContact;
        public static float Total => LitAt + GlowSeconds + 0.4f;

        /// <summary>When Pip starts a reach (two scoops, two strokes of the marker).</summary>
        public static readonly IReadOnlyList<float> PipStrokes = new[] { ScoopStart(0), ScoopStart(1), DrawStart(0), DrawStart(1) };

        /// <summary>When Nana starts a reach (the lid, each cut, the candle and the lid back).</summary>
        public static IReadOnlyList<float> NanaStrokes
        {
            get
            {
                var list = new List<float> { LidStart };
                for (int k = 0; k < PumpkinCraft.Cuts; k++)
                {
                    list.Add(CutStart(k));
                }

                list.Add(LightStart);
                return list;
            }
        }

        /// <summary>The lines, in order (a caption each; the speaker's babble).</summary>
        public static readonly IReadOnlyList<(float Time, CarvingSpeaker Speaker, string Key)> Lines = new[]
        {
            (0.1f, CarvingSpeaker.Pearl, Keys.PearlLid),
            (ScoopStart(0) + PipContact, CarvingSpeaker.Pip, Keys.PipSquishy),
            (DrawStart(0) + PipContact, CarvingSpeaker.Pip, Keys.PipDraw),
            (LitAt + 0.2f, CarvingSpeaker.Pearl, Keys.PearlDone),
        };

        public static CarvingMoment At(float t)
        {
            // Off with Nana's first reach, set aside while Pip works, back on with the candle at the last reach.
            float lidOff = t < LidStart + NanaContact ? 0f
                : t < LightStart ? Clamp01((t - LidStart - NanaContact) / LidSeconds)
                : t < LitAt ? 1f - Clamp01((t - LightStart) / NanaContact)
                : 0f;

            float pulp = t < ScoopStart(0) + PipContact ? 1f : t < ScoopStart(1) + PipContact ? 0.5f : 0f;
            bool bowl = t >= ScoopStart(0) + PipContact;
            int drawn = t >= DrawStart(1) + PipContact ? PumpkinCraft.Cuts : t >= DrawStart(0) + PipContact ? 2 : 0;
            int cut = 0;
            for (int k = 0; k < PumpkinCraft.Cuts; k++)
            {
                cut += t >= CutStart(k) + NanaContact ? 1 : 0;
            }

            float glow = Clamp01((t - LitAt) / GlowSeconds);
            var tool = t >= ScoopStart(0) && t < DrawStart(0) ? CarvingTool.Spoon
                : t >= DrawStart(0) && t < CutStart(0) ? CarvingTool.Pen : CarvingTool.None;
            bool knife = t < LightStart;
            var clip = WalkerClip.Locomotion;
            float clipTime = 0f;
            foreach (float start in NanaStrokes)
            {
                if (t >= start && t < start + NanaStroke)
                {
                    clip = WalkerClip.GiveTreat;
                    clipTime = t - start;
                }
            }

            return new CarvingMoment(lidOff, pulp, bowl, drawn, cut, glow, tool, knife, clip, clipTime, t >= Total);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>Where the carving session is.</summary>
    public enum CarvingPhase
    {
        /// <summary>Nobody at the table (a fresh pumpkin waits).</summary>
        Idle,

        /// <summary>The picker is open; Nana comes out of her door to the table meanwhile.</summary>
        Picking,

        /// <summary>A face is chosen and Nana is still on her way (a moment, never a wait the child must sit out).</summary>
        Waiting,

        /// <summary>The carving plays (<see cref="CarvingTimeline"/>).</summary>
        Carving,

        /// <summary>Done: Nana goes back in and the camera returns; the pumpkin is Pip's.</summary>
        Finished,
    }

    /// <summary>
    /// The carving visit from Use to the end, engine-free: the picker, Nana's arrival, the timeline and the result. The
    /// game asks Nana to come out on <see cref="Open"/> and back in on <see cref="Finished"/> or a close; the pumpkin is
    /// saved when the session reaches <see cref="CarvingPhase.Finished"/> (the face lights, or Back skips to it).
    /// </summary>
    public sealed class CarvingSession
    {
        public PumpkinPicker Picker { get; } = new PumpkinPicker();

        public CarvingPhase Phase { get; private set; } = CarvingPhase.Idle;

        /// <summary>The face being carved (valid from Waiting on).</summary>
        public PumpkinFace Face { get; private set; } = PumpkinCraft.Default;

        /// <summary>The carving's clock (0 until it starts).</summary>
        public float Time { get; private set; }

        public CarvingMoment Moment => CarvingTimeline.At(Phase == CarvingPhase.Finished ? CarvingTimeline.Total : Time);

        /// <summary>True from Use until the end or a close (the screen and the camera are held).</summary>
        public bool Active => Phase != CarvingPhase.Idle && Phase != CarvingPhase.Finished;

        /// <summary>Use at the table: the picker opens on Pip's pumpkin face (or the default).</summary>
        public bool Open(PumpkinFace? current)
        {
            if (Active)
            {
                return false;
            }

            Picker.Open(current);
            Phase = CarvingPhase.Picking;
            Time = 0f;
            return true;
        }

        /// <summary>"Let's carve!" on the picker.</summary>
        public bool Carve()
        {
            if (Phase != CarvingPhase.Picking || !Picker.TryCarve(out var face))
            {
                return false;
            }

            Face = face;
            Phase = CarvingPhase.Waiting;
            return true;
        }

        /// <summary>The close disc or Back on the picker: nothing carved, Nana goes back in.</summary>
        public bool Close()
        {
            if (Phase != CarvingPhase.Picking)
            {
                return false;
            }

            Picker.Close();
            Phase = CarvingPhase.Idle;
            return true;
        }

        /// <summary>Back during the carving: straight to the lit pumpkin (it is still hers).</summary>
        public bool Skip()
        {
            if (Phase != CarvingPhase.Carving && Phase != CarvingPhase.Waiting)
            {
                return false;
            }

            Time = CarvingTimeline.Total;
            Phase = CarvingPhase.Finished;
            return true;
        }

        /// <summary>Advances the visit; <paramref name="nanaReady"/> is true once Nana stands at her table.</summary>
        public void Tick(float dt, bool nanaReady)
        {
            if (Phase == CarvingPhase.Waiting && nanaReady)
            {
                Phase = CarvingPhase.Carving;
                Time = 0f;
            }

            if (Phase != CarvingPhase.Carving || !(dt > 0f))
            {
                return;
            }

            Time = Math.Min(CarvingTimeline.Total, Time + dt);
            if (Time >= CarvingTimeline.Total)
            {
                Phase = CarvingPhase.Finished;
            }
        }

        /// <summary>The game has shown the end (Nana going in, the camera back): a fresh pumpkin may wait again.</summary>
        public void Reset()
        {
            Picker.Close();
            Phase = CarvingPhase.Idle;
            Time = 0f;
        }
    }

    /// <summary>
    /// Where the carving happens (living-street §4.5): Nana Pearl's little garden table on the lawn in front of her long
    /// porch, west of her steps, clear of the trick-or-treaters' arc at her door; Pip stands at its front, Nana behind
    /// it; and Pip's own pumpkin on the top tread of her porch steps, to the east side so the way up stays wide.
    /// Measured in the door's frame (<see cref="DoorStoops"/>): out from the front wall, across to a visitor's right.
    /// </summary>
    public static class PumpkinCarvingLayout
    {
        public static NeighbourDoor Door => LivingStreetLayout.Door(LivingStreetLayout.Pearl);

        public const float Across = -1.9f;
        public const float TableOut = 2.85f;
        public const float NanaOut = 2.38f;
        public const float PipOut = 3.52f;

        public const float TableYaw = 0f;
        public const float TableHalfX = PumpkinCarvingArt.TableWidth * 0.5f;
        public const float TableHalfZ = PumpkinCarvingArt.TableDepth * 0.5f;

        /// <summary>Pip within this of her spot (and nearer it than Nana's doorbell stand) is offered "Carve".</summary>
        public const float Reach = 1.25f;

        public static float TableX => P(TableOut, true);
        public static float TableZ => P(TableOut, false);
        public static float NanaX => P(NanaOut, true);
        public static float NanaZ => P(NanaOut, false);
        public static float PipX => P(PipOut, true);
        public static float PipZ => P(PipOut, false);

        /// <summary>Nana faces the street over her table; Pip faces the table and the porch.</summary>
        public static float NanaYaw => DoorStoops.FacingStreet(Door);
        public static float PipYaw => DoorStoops.FacingDoor(Door);

        public static float PumpkinY => PumpkinCarvingArt.TableTopHeight + 0.002f;

        public static bool InReach(float x, float z)
        {
            float dx = x - PipX;
            float dz = z - PipZ;
            float d = dx * dx + dz * dz;
            var door = Door;
            float sx = x - door.StandX;
            float sz = z - door.StandZ;
            return d <= Reach * Reach && d < sx * sx + sz * sz;
        }

        // --- Pip's pumpkin on her porch steps (the arrival porch: deck front z -13, two 0.3 m treads down to the plaza)

        /// <summary>On the top tread (0.4 m), east end, its face turned toward the path and the plaza.</summary>
        public const float StepPumpkinX = 0.62f;
        public const float StepPumpkinY = 0.4f;
        public const float StepPumpkinZ = -12.86f;
        public const float StepPumpkinYaw = 165f;

        /// <summary>The steps' width (x -0.9..0.9) the pumpkin leaves free for walking up.</summary>
        public const float StepsHalfWidth = 0.9f;

        public static float StepWayLeft => StepsHalfWidth + (StepPumpkinX - PumpkinCarvingArt.Radius);

        private static float P(float outward, bool x)
        {
            DoorStoops.Point(Door, outward, Across, out float px, out float pz);
            return x ? px : pz;
        }
    }
}
