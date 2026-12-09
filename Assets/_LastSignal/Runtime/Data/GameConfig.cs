using System;
using System.Collections.Generic;
using UnityEngine;

namespace LastSignal
{
    [Serializable]
    public sealed class SurvivalSettings
    {
        public float maxHealth = 100f;
        public float maxStamina = 100f;
        [Tooltip("Stamina per second while sprinting.")]
        public float sprintDrainPerSecond = 20f;
        public float staminaRegenPerSecond = 18f;
        [Tooltip("Seconds after sprinting before stamina starts to refill.")]
        public float staminaRegenDelay = 0.8f;
        [Tooltip("After exhaustion, sprint is unavailable until stamina refills to this value.")]
        public float minStaminaToSprint = 25f;
        public float jumpStaminaCost = 8f;
        [Range(0.1f, 1f)] public float respawnHealthFraction = 0.6f;
        [Header("Swimming")]
        [Tooltip("Stamina per second while swimming at normal speed or treading water. Stamina does not refill in deep water.")]
        public float swimDrainPerSecond = 3f;
        [Tooltip("Stamina per second while swimming fast (sprint held).")]
        public float fastSwimDrainPerSecond = 12f;
        [Tooltip("Health per second lost while swimming with no stamina left.")]
        public float exhaustedSwimDamagePerSecond = 4f;
    }

    /// <summary>
    /// Read-only game definition: the ordered objective list and a registry of all definitions for validation.
    /// Never mutated at runtime.
    /// </summary>
    [CreateAssetMenu(menuName = "Last Signal/Game Config", fileName = "GameConfig")]
    public sealed class GameConfig : ScriptableObject
    {
        [SerializeField] SurvivalSettings survival = new SurvivalSettings();
        [SerializeField] ObjectiveDefinition[] objectives = new ObjectiveDefinition[0];
        [SerializeField] FactDefinition[] facts = new FactDefinition[0];
        [SerializeField] ItemDefinition[] items = new ItemDefinition[0];
        [SerializeField] ClueDefinition[] clues = new ClueDefinition[0];
        [Tooltip("Fact set when the rescue transmission succeeds; ends the run.")]
        [SerializeField] FactDefinition rescueFact;
        [SerializeField, TextArea] string premise;
        [Tooltip("Captioned LIVE reply played after a successful transmission. Clearly distinct from recorded clues.")]
        [SerializeField, TextArea] string[] liveResponseLines = new string[0];
        [SerializeField] string liveResponseSpeaker = "LIVE - Rescue Coordination";

        public IReadOnlyList<string> LiveResponseLines => liveResponseLines;
        public string LiveResponseSpeaker => liveResponseSpeaker;

        /// <summary>Authoring/test helper.</summary>
        public void ConfigureEnding(string speaker, string[] lines)
        {
            liveResponseSpeaker = speaker;
            liveResponseLines = lines ?? new string[0];
        }

        public SurvivalSettings Survival => survival;
        public IReadOnlyList<ObjectiveDefinition> Objectives => objectives;
        public IReadOnlyList<FactDefinition> Facts => facts;
        public IReadOnlyList<ItemDefinition> Items => items;
        public IReadOnlyList<ClueDefinition> Clues => clues;
        public FactDefinition RescueFact => rescueFact;
        public string Premise => premise;

        /// <summary>Authoring/test helper.</summary>
        public void Configure(SurvivalSettings newSurvival, ObjectiveDefinition[] newObjectives, FactDefinition[] newFacts,
            ItemDefinition[] newItems, ClueDefinition[] newClues, FactDefinition newRescueFact, string newPremise)
        {
            survival = newSurvival ?? new SurvivalSettings();
            objectives = newObjectives;
            facts = newFacts;
            items = newItems;
            clues = newClues;
            rescueFact = newRescueFact;
            premise = newPremise;
        }

        public ClueDefinition FindClue(string clueId)
        {
            foreach (var clue in clues) if (clue != null && clue.Id == clueId) return clue;
            return null;
        }

        public ItemDefinition FindItem(string itemId)
        {
            foreach (var item in items) if (item != null && item.Id == itemId) return item;
            return null;
        }

        /// <summary>Returns human-readable problems: missing references and duplicate ids.</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            CheckIds(facts, f => f.Id, "Fact", problems);
            CheckIds(items, i => i.Id, "Item", problems);
            CheckIds(clues, c => c.Id, "Clue", problems);
            CheckIds(objectives, o => o.Id, "Objective", problems);
            var known = new HashSet<FactDefinition>(facts);
            foreach (var objective in objectives)
            {
                if (objective == null) continue;
                if (objective.CompleteWhen == null) problems.Add($"Objective '{objective.Id}' has no CompleteWhen fact.");
                else if (!known.Contains(objective.CompleteWhen)) problems.Add($"Objective '{objective.Id}' completes on unregistered fact '{objective.CompleteWhen.Id}'. Add it to GameConfig.facts.");
                foreach (var show in objective.ShowWhen)
                {
                    if (show == null) problems.Add($"Objective '{objective.Id}' has an empty ShowWhen slot.");
                    else if (!known.Contains(show)) problems.Add($"Objective '{objective.Id}' depends on unregistered fact '{show.Id}'.");
                }
            }
            if (rescueFact == null) problems.Add("GameConfig.rescueFact is not assigned; the run can never end.");
            return problems;
        }

        static void CheckIds<T>(T[] defs, Func<T, string> getId, string label, List<string> problems) where T : UnityEngine.Object
        {
            var seen = new HashSet<string>();
            for (var i = 0; i < defs.Length; i++)
            {
                if (defs[i] == null) { problems.Add($"{label} registry slot {i} is empty."); continue; }
                var id = getId(defs[i]);
                if (string.IsNullOrWhiteSpace(id)) problems.Add($"{label} asset '{defs[i].name}' has no id.");
                else if (!seen.Add(id)) problems.Add($"Duplicate {label} id '{id}'.");
            }
        }
    }
}
