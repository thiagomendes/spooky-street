using System;
using System.Collections.Generic;

namespace SpookyStreet.Core.Case
{
    /// <summary>
    /// Immutable progress of the lantern case: the set of acquired facts in acquisition order (the final card lists the
    /// child's discoveries in the order she made them). All change goes through <see cref="Apply"/>.
    /// </summary>
    public sealed class LanternState
    {
        public static readonly LanternState Empty = new LanternState(Array.Empty<LanternFact>());

        private readonly LanternFact[] _order;
        private readonly HashSet<LanternFact> _set;

        private LanternState(LanternFact[] order)
        {
            _order = order;
            _set = new HashSet<LanternFact>(order);
        }

        public IReadOnlyList<LanternFact> Facts => _order;

        public int Count => _order.Length;

        public bool Has(LanternFact fact) => _set.Contains(fact);

        public bool HasAll(IEnumerable<LanternFact> facts)
        {
            foreach (var fact in facts)
            {
                if (!_set.Contains(fact))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>The case carries its stamp.</summary>
        public bool Stamped => Has(LanternFact.CaseStamped);

        public LanternStep Apply(LanternAction action) => LanternReducer.Apply(this, action);

        /// <summary>
        /// Rebuilds a state from saved facts. Duplicates are ignored and implied facts added; a stamp is kept only when its
        /// conditions hold, and one is added when they do, so a save can never disagree with its own rule.
        /// </summary>
        public static LanternState FromFacts(IEnumerable<LanternFact> facts)
        {
            var state = Empty;
            if (facts != null)
            {
                foreach (var fact in facts)
                {
                    if (fact != LanternFact.CaseStamped)
                    {
                        state = state.With(fact, null);
                    }
                }
            }

            return state.HasAll(LanternCase.StampRequires) ? state.With(LanternFact.CaseStamped, null) : state;
        }

        /// <summary>Adds <paramref name="fact"/> and everything it implies (implied facts first).</summary>
        internal LanternState With(LanternFact fact, List<LanternFact> gained)
        {
            if (Has(fact))
            {
                return this;
            }

            var state = this;
            foreach (var implied in LanternCase.Get(fact).Implies)
            {
                state = state.With(implied, gained);
            }

            var order = new LanternFact[state._order.Length + 1];
            Array.Copy(state._order, order, state._order.Length);
            order[order.Length - 1] = fact;
            gained?.Add(fact);
            return new LanternState(order);
        }

        public override string ToString() => "LanternState[" + string.Join(", ", _order) + "]";
    }
}
