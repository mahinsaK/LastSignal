using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace LastSignal
{
    [Serializable]
    public struct FactRequirement
    {
        public FactDefinition fact;
        [Tooltip("Shown when the fact is missing, e.g. 'The generator has no power lead yet.'")]
        public string blockedReason;
    }

    /// <summary>
    /// Installs required items into a fixture, producing a result fact. Used for the bridge winch, the transceiver
    /// rack and the generator lead. The commit is: check prerequisites, check items, consume all items atomically,
    /// set the fact. If the fact is already set nothing is consumed, so the repair is idempotent.
    /// Visual consequences are driven by <see cref="FactVisual"/> observing the result fact.
    /// </summary>
    public sealed class RepairSocket : Interactable
    {
        [SerializeField] string verb = "Install";
        [SerializeField] ItemGrant[] requiredItems = new ItemGrant[0];
        [SerializeField] FactRequirement[] prerequisites = new FactRequirement[0];
        [SerializeField] FactDefinition resultFact;
        [SerializeField] string completedText = "Installed.";
        [SerializeField] string successMessage = "Done.";

        public FactDefinition ResultFact => resultFact;

        public override InteractionPrompt GetPrompt(GameSession session)
        {
            if (resultFact == null) return InteractionPrompt.None;
            var state = session.State;
            if (state.Progression.Has(resultFact)) return InteractionPrompt.Blocked(displayName, completedText);
            foreach (var requirement in prerequisites)
            {
                if (requirement.fact != null && !state.Progression.Has(requirement.fact))
                    return InteractionPrompt.Blocked($"{verb}: {displayName}", requirement.blockedReason);
            }
            var missing = state.Inventory.Missing(Costs());
            if (missing.Count > 0) return InteractionPrompt.Blocked($"{verb}: {displayName}", "Requires " + Describe(session, missing) + ".");
            return InteractionPrompt.Ready($"{verb}: {displayName}", "Uses " + Describe(session, Costs()) + ".");
        }

        public override void Interact(GameSession session)
        {
            var state = session.State;
            if (resultFact == null || state.Progression.Has(resultFact)) return;
            if (!state.Inventory.TryConsume(Costs())) return; // GetPrompt reported why; nothing was removed.
            state.Progression.Set(resultFact);
            session.Feedback.Success(successMessage);
        }

        List<ItemCost> Costs()
        {
            var costs = new List<ItemCost>(requiredItems.Length);
            foreach (var grant in requiredItems)
                if (grant.item != null) costs.Add(new ItemCost(grant.item.Id, Mathf.Max(1, grant.count)));
            return costs;
        }

        static string Describe(GameSession session, IReadOnlyList<ItemCost> costs)
        {
            var text = new StringBuilder();
            foreach (var cost in costs)
            {
                if (text.Length > 0) text.Append(" and ");
                var def = session.Config.FindItem(cost.ItemId);
                text.Append(def != null ? def.DisplayName : cost.ItemId);
                if (cost.Count > 1) text.Append(" x").Append(cost.Count);
            }
            return text.ToString();
        }
    }
}
