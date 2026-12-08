using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// Reads, inspects or plays back a clue. Always available, so essential information is replayable in place;
    /// the clue is also added to the journal for rereading anywhere.
    /// </summary>
    public sealed class ClueInteractable : Interactable
    {
        [SerializeField] ClueDefinition clue;
        [Tooltip("Optional fact set the first time this clue is examined.")]
        [SerializeField] FactDefinition factOnRead;

        public ClueDefinition Clue => clue;

        public override InteractionPrompt GetPrompt(GameSession session)
        {
            if (clue == null) return InteractionPrompt.None;
            string verb;
            switch (clue.Kind)
            {
                case ClueKind.Recording: verb = session.State.Journal.Contains(clue.Id) ? "Replay recording" : "Play recording"; break;
                case ClueKind.Evidence: verb = "Examine"; break;
                default: verb = "Read"; break;
            }
            return InteractionPrompt.Ready($"{verb}: {displayName}");
        }

        public override void Interact(GameSession session)
        {
            if (clue == null) return;
            var isNew = session.State.Journal.Add(clue.Id);
            if (factOnRead != null) session.State.Progression.Set(factOnRead);
            if (isNew) session.Feedback.Info($"Added to journal: {clue.Title}");
            session.UI.OpenClue(clue);
        }
    }
}
