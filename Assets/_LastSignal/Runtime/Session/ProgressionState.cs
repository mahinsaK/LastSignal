using System;
using System.Collections.Generic;

namespace LastSignal
{
    /// <summary>
    /// The single owner of progression facts for this run. Facts only ever become true; setting a fact twice is a
    /// no-op, which makes repairs and rewards idempotent. Observers should initialise from <see cref="Has"/> and then
    /// listen to <see cref="FactSet"/>; they must not rely on having seen an earlier event.
    /// </summary>
    public sealed class ProgressionState
    {
        readonly HashSet<string> facts = new HashSet<string>();
        readonly List<string> order = new List<string>();

        public event Action<string> FactSet;

        public IReadOnlyList<string> FactsInOrder => order;

        public bool Has(string factId) => factId != null && facts.Contains(factId);

        public bool Has(FactDefinition fact) => fact != null && Has(fact.Id);

        /// <summary>Returns true only the first time the fact is set.</summary>
        public bool Set(string factId)
        {
            if (string.IsNullOrEmpty(factId)) throw new ArgumentException("Fact id is required.", nameof(factId));
            if (!facts.Add(factId)) return false;
            order.Add(factId);
            FactSet?.Invoke(factId);
            return true;
        }

        public bool Set(FactDefinition fact)
        {
            if (fact == null) throw new ArgumentNullException(nameof(fact));
            return Set(fact.Id);
        }
    }
}
