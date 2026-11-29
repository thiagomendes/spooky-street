using System;
using System.Collections.Generic;
using SpookyStreet.Core.LivingStreet;

namespace SpookyStreet.Core.Audio
{
    /// <summary>What the crowd's sound depends on this frame (living-street §8 "Audio", §3.4 rule 5).</summary>
    public struct CrowdAudioInputs
    {
        /// <summary>How many people are near Pip, 0 (nobody within hearing) to 1 (a busy lane around her).</summary>
        public float Presence;

        /// <summary>Pip is inside the owl house: the street is behind its walls.</summary>
        public bool Indoors;

        /// <summary>A clue sound plays (the knocks, the floor hum, the cam, the wind wheel): the crowd ducks deep under it.</summary>
        public bool ClueSounding;

        /// <summary>The mystery has the screen: a cutscene, the finale, the notebook, a conversation.</summary>
        public bool MysteryOnScreen;
    }

    /// <summary>
    /// The crowd's sound under the mystery (living-street §3.4 rule 5, §8): a distant murmur and laughter of families, the
    /// Lantern Walk's footsteps (path or grass) and small cheers when a treat drops. All of it sits under the case: the
    /// murmur is mastered as ambience (−28 LUFS less a trim) on the Ambience bus, so the effects slider, the pause, the
    /// voice duck and the bed's indoor muffle and cutscene step-back apply as they do to the night bed; on top, these
    /// trims follow how many people are near Pip, duck deep under every clue sound (each knock cycle) and stay low while
    /// the mystery has the screen. Cheers are dropped, never delayed, while a clue sounds or the mystery has the screen.
    /// No crowd sound has a three-beat rhythm and nobody knocks: doorbells and cheers only. Engine-free, tested.
    /// </summary>
    public static class CrowdAudioMix
    {
        /// <summary>The murmur with a busy lane all round Pip (its mastered level).</summary>
        public const float MurmurFullDb = 0f;

        /// <summary>The murmur with nobody near: the far-off street, still faintly there.</summary>
        public const float MurmurFarDb = -15f;

        /// <summary>Under a clue sound: the knocks carry the case, the crowd all but drops out.</summary>
        public const float ClueDuckDb = -20f;

        /// <summary>While the mystery has the screen.</summary>
        public const float MysteryDuckDb = -12f;

        /// <summary>Inside the owl house (on top of the bed's own indoor muffle).</summary>
        public const float IndoorDb = -18f;

        /// <summary>The duck under a clue comes in fast (−20 dB in a quarter second) and lets go gently.</summary>
        public const float AttackDbPerSecond = 80f;

        public const float ReleaseDbPerSecond = 8f;

        /// <summary>A walker counts fully within this of Pip, fading out to nothing at <see cref="HearingFar"/>.</summary>
        public const float HearingNear = 5f;

        public const float HearingFar = 20f;

        /// <summary>This many walkers near make the lane "busy" (presence 1).</summary>
        public const float BusyWalkers = 6f;

        /// <summary>The walk's footsteps are heard within this of Pip (they are small feet).</summary>
        public const float StepsHearing = 14f;

        /// <summary>The walk's footsteps at their loudest (they sit under Pip's own steps).</summary>
        public const float StepsDb = -4f;

        /// <summary>Path and grass crossfade over this many dB per second (no click at the kerb).</summary>
        public const float SurfaceFadeDbPerSecond = 30f;

        /// <summary>How much one walker <paramref name="distance"/> metres from Pip adds to the presence.</summary>
        public static float Weight(float distance)
        {
            if (float.IsNaN(distance) || distance >= HearingFar)
            {
                return 0f;
            }

            if (distance <= HearingNear)
            {
                return 1f;
            }

            return 1f - (distance - HearingNear) / (HearingFar - HearingNear);
        }

        /// <summary>Presence 0..1 from the distances of the walkers outdoors (crowd and walk alike).</summary>
        public static float Presence(IEnumerable<float> distances)
        {
            float sum = 0f;
            if (distances != null)
            {
                foreach (float d in distances)
                {
                    sum += Weight(d);
                }
            }

            return Math.Min(1f, sum / BusyWalkers);
        }

        /// <summary>The murmur's trim now (dB, 0 or below).</summary>
        public static float MurmurDb(in CrowdAudioInputs inputs)
        {
            float p = Clamp01(inputs.Presence);
            // Loudness follows presence on a gentle curve: a few people already make the street feel alive.
            float db = MurmurFarDb + (MurmurFullDb - MurmurFarDb) * (float)Math.Sqrt(p);
            return db + Ducks(inputs);
        }

        /// <summary>The walk's footsteps trim at <paramref name="distance"/> metres from Pip (silent beyond hearing).</summary>
        public static float StepsDbAt(in CrowdAudioInputs inputs, float distance)
        {
            if (float.IsNaN(distance) || distance >= StepsHearing)
            {
                return AudioMix.MinDb;
            }

            return StepsDb + Ducks(inputs);
        }

        /// <summary>A small cheer may play now: never over a clue sound or while the mystery has the screen, never indoors.</summary>
        public static bool CheerAllowed(in CrowdAudioInputs inputs) =>
            !inputs.ClueSounding && !inputs.MysteryOnScreen && !inputs.Indoors;

        /// <summary>The ducks stack: indoors, the mystery's screen, a clue sounding.</summary>
        public static float Ducks(in CrowdAudioInputs inputs) =>
            (inputs.Indoors ? IndoorDb : 0f) + (inputs.MysteryOnScreen ? MysteryDuckDb : 0f) + (inputs.ClueSounding ? ClueDuckDb : 0f);

        /// <summary>One frame of a trim toward its target: fast down (a clue starts), slow back up.</summary>
        public static float Follow(float current, float target, float dt)
        {
            float rate = target < current ? AttackDbPerSecond : ReleaseDbPerSecond;
            return AudioMix.Approach(current, target, rate * dt);
        }

        /// <summary>Whether a clue event is playing makes the crowd duck (the clue sounds carry the case).</summary>
        public static bool IsClueSound(string eventId) =>
            eventId != null && eventId.StartsWith("clue_", StringComparison.Ordinal);

        /// <summary>
        /// The ground the walk's feet are on at (x, z): the sidewalk's slabs are path (stone), the rest of the lane and the
        /// Green are lawn (grass).
        /// </summary>
        public static FootstepSurface WalkSurface(float x, float z) =>
            LanternWalkLayout.OnSidewalk(x, z) ? FootstepSurface.Stone : FootstepSurface.Grass;

        /// <summary>The footstep loop for a surface.</summary>
        public static string StepsEvent(FootstepSurface surface) =>
            surface == FootstepSurface.Stone ? AudioEvents.StreetStepsStone : AudioEvents.StreetStepsGrass;

        private static float Clamp01(float v) => float.IsNaN(v) || v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
