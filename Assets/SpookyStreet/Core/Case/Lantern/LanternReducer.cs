using System;
using System.Collections.Generic;
using SpookyStreet.Core.Localization;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// The small explicit reducer of the lantern case (docs/case01-lantern.md §4, §5, §8). Rules:
    /// <list type="bullet">
    /// <item>Nothing is gated on a conversation or an order: every clue can be earned at any time, before or after the
    /// stamp, and repeating an action gains nothing (the same state instance comes back).</item>
    /// <item>The case is open from the first thing Pip does: any world action records the intro's lantern if the intro
    /// was missed (a resumed save, a skipped beat), so "Who hung the lantern?" is always asked.</item>
    /// <item>A question is solved only by a right set of found stickers on a raised question (<see cref="CaseDeduction"/>).</item>
    /// <item>The stamp needs "who", "way" and meeting June, whichever comes last; that step plays the reveal, from the
    /// loft when Pip meets June last, otherwise from the notebook (§8). Meeting June earlier only gets a shy hello.</item>
    /// <item>No line states a conclusion; examine lines are perceptions (§5).</item>
    /// </list>
    /// </summary>
    public static class LanternReducer
    {
        private static readonly IReadOnlyList<LanternLine> NoLines = Array.Empty<LanternLine>();

        public static LanternStep Apply(LanternState state, LanternAction action)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            var gained = new List<LanternFact>(3);
            var lines = new List<LanternLine>(2);
            var next = state;
            var special = LanternOutcome.None;
            var reveal = RevealStage.None;

            if (action.Kind != LanternActionKind.Solve)
            {
                next = next.With(LanternFact.LanternGift, gained);
            }

            switch (action.Kind)
            {
                case LanternActionKind.Intro:
                    break;

                case LanternActionKind.LookAtLantern:
                    next = next.With(LanternFact.LanternSeen, gained);
                    lines.Add(Pip(LocalizationKeys.Lantern.ExamineStarLantern));
                    break;

                case LanternActionKind.LookUp:
                    // Always re-earnable from the porch (§8); the hat ducks every time.
                    next = next.With(LanternFact.WindowGirl, gained);
                    lines.Add(Pip(LocalizationKeys.Lantern.ExamineWindowGirl));
                    break;

                case LanternActionKind.LookAtScrap:
                    next = next.With(LanternFact.ScrapExamined, gained);
                    lines.Add(Pip(LocalizationKeys.Lantern.ExamineOrangeScrap));
                    break;

                case LanternActionKind.SitOnBench:
                    next = next.With(LanternFact.ViewChecked, gained);
                    lines.Add(Pip(LocalizationKeys.Lantern.ExamineBenchView));
                    break;

                case LanternActionKind.LookAtGate:
                    next = next.With(LanternFact.GateExamined, gained);
                    lines.Add(Pip(LocalizationKeys.Lantern.ExamineSideGate));
                    break;

                case LanternActionKind.LookAtPrints:
                    next = next.With(LanternFact.PrintsMeasured, gained);
                    lines.Add(Pip(LocalizationKeys.Lantern.ExamineSmallPrints));
                    break;

                case LanternActionKind.MeasurePrints:
                    next = next.With(LanternFact.BootCompared, gained);
                    lines.Add(Pip(LocalizationKeys.Lantern.ExamineSmallPrintsBoot));
                    break;

                case LanternActionKind.LookAtTable:
                    next = next.With(LanternFact.ScrapsExamined, gained);
                    lines.Add(Pip(LocalizationKeys.Lantern.ExamineStarScraps));
                    break;

                case LanternActionKind.LookOutWindow:
                    next = next.With(LanternFact.ViewExamined, gained);
                    lines.Add(Pip(LocalizationKeys.Lantern.ExamineWindowView));
                    break;

                case LanternActionKind.Talk:
                    next = Talk(state, next, action.Witness, gained, lines);
                    break;

                case LanternActionKind.Solve:
                    var question = LanternNotebook.Question(action.Question);
                    if (question == null || !question.IsRaised(state))
                    {
                        special = LanternOutcome.NotYet;
                        break;
                    }

                    if (question.IsSolved(state))
                    {
                        special = LanternOutcome.Repeated;
                        break;
                    }

                    if (!AllFound(state, action.Stickers) || !CaseDeduction.IsCorrect(question, action.Stickers))
                    {
                        special = LanternOutcome.WrongSet;
                        break;
                    }

                    next = next.With(question.SolvedFact, gained);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(action), action.Kind, "unknown lantern case action");
            }

            if (!next.Stamped && next.HasAll(LanternCase.StampRequires))
            {
                next = next.With(LanternFact.CaseStamped, gained);
                reveal = action.Kind == LanternActionKind.Talk ? RevealStage.Loft : RevealStage.Notebook;
            }

            var outcome = gained.Count > 0 ? LanternOutcome.Progressed
                : special != LanternOutcome.None ? special
                : lines.Count > 0 ? LanternOutcome.Repeated
                : LanternOutcome.None;
            return new LanternStep(state, next, gained, outcome, lines.Count > 0 ? lines : NoLines, reveal);
        }

        /// <summary>The lines the reveal cutscene speaks (§5), in order, for the cutscene package.</summary>
        public static readonly IReadOnlyList<LanternLine> RevealLines = new[]
        {
            new LanternLine(LanternVoice.June, LocalizationKeys.Lantern.JuneDark),
            new LanternLine(LanternVoice.June, LocalizationKeys.Lantern.JuneWelcome),
        };

        /// <summary>The fact a conversation records, if any (Aunt Kit's records none).</summary>
        public static bool TalkFact(LanternWitness witness, out LanternFact fact)
        {
            switch (witness)
            {
                case LanternWitness.Vale:
                    fact = LanternFact.ValeSpoke;
                    return true;
                case LanternWitness.Bea:
                    fact = LanternFact.BeaSpoke;
                    return true;
                case LanternWitness.Nana:
                    fact = LanternFact.NanaSpoke;
                    return true;
                case LanternWitness.June:
                    fact = LanternFact.JuneMet;
                    return true;
                default:
                    fact = default;
                    return false;
            }
        }

        private static LanternState Talk(LanternState before, LanternState next, LanternWitness witness,
            List<LanternFact> gained, List<LanternLine> lines)
        {
            switch (witness)
            {
                case LanternWitness.Vale:
                    lines.Add(new LanternLine(LanternVoice.Vale,
                        before.Stamped ? LocalizationKeys.Lantern.ValeAfter
                        : before.Has(LanternFact.ValeSpoke) ? LocalizationKeys.Lantern.ValeRepeat
                        : LocalizationKeys.Lantern.ValeWatch));
                    return next.With(LanternFact.ValeSpoke, gained);

                case LanternWitness.Bea:
                    lines.Add(new LanternLine(LanternVoice.Bea,
                        before.Has(LanternFact.BeaSpoke) ? LocalizationKeys.Lantern.BeaLantern : LocalizationKeys.Lantern.BeaDarkPorch));
                    return next.With(LanternFact.BeaSpoke, gained);

                case LanternWitness.Nana:
                    lines.Add(new LanternLine(LanternVoice.Nana,
                        before.Has(LanternFact.NanaSpoke) ? LocalizationKeys.Lantern.NanaRepeat : LocalizationKeys.Lantern.NanaHat));
                    return next.With(LanternFact.NanaSpoke, gained);

                case LanternWitness.June:
                    if (before.Stamped)
                    {
                        lines.Add(new LanternLine(LanternVoice.June, LocalizationKeys.Lantern.JuneWelcome));
                        return next;
                    }

                    // With both deductions made, meeting June is the reveal (the cutscene speaks); before them she only
                    // says a shy hello and hides her star paper (§8). She never names herself or her deed early.
                    if (!(before.Has(LanternFact.SolvedWho) && before.Has(LanternFact.SolvedWay)))
                    {
                        lines.Add(new LanternLine(LanternVoice.June, LocalizationKeys.Lantern.JuneShy));
                    }

                    return next.With(LanternFact.JuneMet, gained);

                case LanternWitness.Kit:
                    // Aunt Kit is out only on a replay before the ending (§8): she asks; after the stamp, she beams.
                    lines.Add(new LanternLine(LanternVoice.Kit, before.Stamped ? LocalizationKeys.Lantern.KitBadge : LocalizationKeys.Lantern.KitAsk));
                    return next;

                default:
                    throw new ArgumentOutOfRangeException(nameof(witness), witness, "unknown witness");
            }
        }

        private static bool AllFound(LanternState state, IReadOnlyList<string> stickers)
        {
            if (stickers == null)
            {
                return false;
            }

            foreach (string id in stickers)
            {
                var sticker = LanternNotebook.Sticker(id);
                if (sticker == null || !sticker.Found(state))
                {
                    return false;
                }
            }

            return true;
        }

        private static LanternLine Pip(string key) => new LanternLine(LanternVoice.Pip, key);
    }
}
