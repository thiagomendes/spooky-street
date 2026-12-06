using System;
using System.Collections.Generic;

namespace SpookyStreet.Core.Case
{
    /// <summary>Who Pip can talk to in the lantern case (Nana Pearl answers her bell).</summary>
    public enum LanternWitness
    {
        Vale,
        Bea,
        Nana,
        June,
        Kit,
    }

    /// <summary>Who says a line. <see cref="Caption"/> is an environmental caption.</summary>
    public enum LanternVoice
    {
        Caption,
        Pip,
        Vale,
        Bea,
        Nana,
        June,
        Kit,
    }

    /// <summary>
    /// Everything the world can report to the lantern case (§3, §5). Use targets send the Look, Measure and Talk kinds;
    /// the opening sends <see cref="Intro"/>. The reducer decides what each means; the world never sets facts.
    /// </summary>
    public enum LanternActionKind
    {
        /// <summary>The intro ends: Pip comes out and the star lantern glows on her hook.</summary>
        Intro,

        /// <summary>Look at the lantern on the hook.</summary>
        LookAtLantern,

        /// <summary>"Look up" at the porch rail: the camera frames the round window up the lane.</summary>
        LookUp,

        /// <summary>Look at the orange scrap on the path.</summary>
        LookAtScrap,

        SitOnBench,

        /// <summary>Look at the side gate beside Pip's house.</summary>
        LookAtGate,

        /// <summary>Look at the soft soil inside the side gate.</summary>
        LookAtPrints,

        /// <summary>"Measure": Pip sets her boot beside a print.</summary>
        MeasurePrints,

        /// <summary>Look at the lantern table on the Green.</summary>
        LookAtTable,

        /// <summary>In the loft, look out of the round window.</summary>
        LookOutWindow,

        Talk,

        /// <summary>The child placed a full set of stickers on a question; written only for a right set of found stickers.</summary>
        Solve,
    }

    public readonly struct LanternAction : IEquatable<LanternAction>
    {
        private LanternAction(LanternActionKind kind, LanternWitness witness, string question, IReadOnlyList<string> stickers)
        {
            Kind = kind;
            Witness = witness;
            Question = question;
            Stickers = stickers;
        }

        public LanternActionKind Kind { get; }

        /// <summary>Only meaningful for <see cref="LanternActionKind.Talk"/>.</summary>
        public LanternWitness Witness { get; }

        /// <summary>Only for <see cref="LanternActionKind.Solve"/>: the question ID.</summary>
        public string Question { get; }

        /// <summary>Only for <see cref="LanternActionKind.Solve"/>: the sticker IDs placed, in slot order.</summary>
        public IReadOnlyList<string> Stickers { get; }

        public static LanternAction Of(LanternActionKind kind)
        {
            if (kind == LanternActionKind.Talk)
            {
                throw new ArgumentException("Use LanternAction.Talk(witness) for conversations.", nameof(kind));
            }

            if (kind == LanternActionKind.Solve)
            {
                throw new ArgumentException("Use LanternAction.Solve(question, stickers) for deductions.", nameof(kind));
            }

            return new LanternAction(kind, default, null, null);
        }

        public static LanternAction Talk(LanternWitness witness) =>
            new LanternAction(LanternActionKind.Talk, witness, null, null);

        /// <summary>A set of stickers placed on a question (copied, so later changes cannot alter it).</summary>
        public static LanternAction Solve(string questionId, IReadOnlyList<string> stickers)
        {
            if (string.IsNullOrEmpty(questionId))
            {
                throw new ArgumentException("A deduction names its question.", nameof(questionId));
            }

            var copy = new string[stickers?.Count ?? 0];
            for (int i = 0; i < copy.Length; i++)
            {
                copy[i] = stickers[i];
            }

            return new LanternAction(LanternActionKind.Solve, default, questionId, copy);
        }

        public bool Equals(LanternAction other)
        {
            if (Kind != other.Kind || Witness != other.Witness || Question != other.Question)
            {
                return false;
            }

            int a = Stickers?.Count ?? 0, b = other.Stickers?.Count ?? 0;
            if (a != b)
            {
                return false;
            }

            for (int i = 0; i < a; i++)
            {
                if (Stickers[i] != other.Stickers[i])
                {
                    return false;
                }
            }

            return true;
        }

        public override bool Equals(object obj) => obj is LanternAction other && Equals(other);

        public override int GetHashCode() => ((int)Kind * 31) + (int)Witness + (Question?.GetHashCode() ?? 0) * 7;

        public override string ToString() =>
            Kind == LanternActionKind.Talk ? "Talk(" + Witness + ")"
            : Kind == LanternActionKind.Solve ? "Solve(" + Question + ": " + string.Join(", ", Stickers) + ")"
            : Kind.ToString();
    }

    /// <summary>One line to show: a localization key and who says it.</summary>
    public readonly struct LanternLine : IEquatable<LanternLine>
    {
        public LanternLine(LanternVoice voice, string key)
        {
            Voice = voice;
            Key = key;
        }

        public LanternVoice Voice { get; }

        public string Key { get; }

        public bool Equals(LanternLine other) => Voice == other.Voice && Key == other.Key;

        public override bool Equals(object obj) => obj is LanternLine other && Equals(other);

        public override int GetHashCode() => ((int)Voice * 397) ^ (Key?.GetHashCode() ?? 0);

        public override string ToString() => Voice + ": " + Key;
    }

    /// <summary>What happened beyond the facts gained, so the world can react.</summary>
    public enum LanternOutcome
    {
        /// <summary>Nothing to react to.</summary>
        None,

        /// <summary>At least one fact was gained.</summary>
        Progressed,

        /// <summary>A repeat: lines may play, but nothing persistent changed.</summary>
        Repeated,

        /// <summary>A question not raised yet (nothing changes).</summary>
        NotYet,

        /// <summary>A set that does not answer its question, or uses stickers not found: the stickers wobble home.</summary>
        WrongSet,
    }

    /// <summary>Where the reveal starts (§8): from the loft when Pip meets June last, from the notebook otherwise.</summary>
    public enum RevealStage
    {
        None,
        Loft,
        Notebook,
    }

    /// <summary>The result of <see cref="LanternState.Apply"/>.</summary>
    public sealed class LanternStep
    {
        internal LanternStep(LanternState before, LanternState after, IReadOnlyList<LanternFact> gained, LanternOutcome outcome,
            IReadOnlyList<LanternLine> lines, RevealStage reveal)
        {
            Before = before;
            State = after;
            Gained = gained;
            Outcome = outcome;
            Lines = lines;
            Reveal = reveal;
        }

        public LanternState Before { get; }

        /// <summary>The new state (the same instance as <see cref="Before"/> when nothing was gained).</summary>
        public LanternState State { get; }

        /// <summary>Facts gained, in the order awarded. Empty on any repeat.</summary>
        public IReadOnlyList<LanternFact> Gained { get; }

        public LanternOutcome Outcome { get; }

        /// <summary>Lines to play in order. Empty when the reveal cutscene carries the moment.</summary>
        public IReadOnlyList<LanternLine> Lines { get; }

        /// <summary>The reveal plays now (this step stamped the case); where it starts.</summary>
        public RevealStage Reveal { get; }

        public bool PlayReveal => Reveal != RevealStage.None;

        /// <summary>Persistent state changed: autosave now.</summary>
        public bool ShouldAutosave => Gained.Count > 0;

        public bool Gains(LanternFact fact)
        {
            foreach (var g in Gained)
            {
                if (g == fact)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The case stamp was earned by this step.</summary>
        public bool StampedCase => Gains(LanternFact.CaseStamped);

        /// <summary>A question was solved by this step: one more small lantern lights on the porch string (§10).</summary>
        public bool LitLantern =>
            Gains(LanternFact.SolvedWho) || Gains(LanternFact.SolvedWay) || Gains(LanternFact.SolvedWhy);
    }
}
