using System;
using System.Collections.Generic;

namespace LastSignal
{
    /// <summary>
    /// All mutable state of one run, owned by <see cref="GameSession"/>. Restart discards this object together with
    /// the scene, so no partial reset logic is needed. In-session only: nothing here is written to disk.
    /// </summary>
    public sealed class SessionState
    {
        public InventoryState Inventory { get; } = new InventoryState();
        public ProgressionState Progression { get; } = new ProgressionState();
        public ClueJournal Journal { get; } = new ClueJournal();
        public SurvivalState Survival { get; }

        /// <summary>Incremented on any committed change. Lets presenters refresh cheaply instead of every frame.</summary>
        public int Version { get; private set; }

        public event Action Changed;

        public SessionState(SurvivalSettings survival)
        {
            Survival = new SurvivalState(survival);
            Inventory.Changed += Touch;
            Progression.FactSet += _ => Touch();
            Journal.Changed += Touch;
        }

        /// <summary>Signals that something observable changed outside the three stores (for example a puzzle input).</summary>
        public void Touch()
        {
            Version++;
            Changed?.Invoke();
        }
    }

    /// <summary>Clues the survivor has discovered, in discovery order. Rereading never duplicates.</summary>
    public sealed class ClueJournal
    {
        readonly List<string> clueIds = new List<string>();

        public event Action Changed;

        public IReadOnlyList<string> ClueIds => clueIds;

        public bool Contains(string clueId) => clueIds.Contains(clueId);

        public bool Add(string clueId)
        {
            if (string.IsNullOrEmpty(clueId) || clueIds.Contains(clueId)) return false;
            clueIds.Add(clueId);
            Changed?.Invoke();
            return true;
        }
    }
}
