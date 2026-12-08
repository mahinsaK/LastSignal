using System;
using System.Text;
using UnityEngine;

namespace LastSignal
{
    [Serializable]
    public struct ItemGrant
    {
        public ItemDefinition item;
        [Min(1)] public int count;
    }

    /// <summary>
    /// A searchable container (the official wooden crate). Contents are granted once, guarded by the fact
    /// <c>container:&lt;id&gt;</c>. A note inside stays readable after the crate is empty.
    /// </summary>
    public sealed class ContainerInteractable : Interactable
    {
        [SerializeField] string containerId;
        [SerializeField] ItemGrant[] contents = new ItemGrant[0];
        [SerializeField] ClueDefinition noteInside;
        [Tooltip("Optional lid that swings open when searched.")]
        [SerializeField] Transform lid;
        [SerializeField] Vector3 lidOpenEuler = new Vector3(-100f, 0f, 0f);

        public string ContainerId => containerId;
        string SearchedFact => "container:" + containerId;

        public override InteractionPrompt GetPrompt(GameSession session)
        {
            if (!session.State.Progression.Has(SearchedFact)) return InteractionPrompt.Ready($"Search {displayName}");
            if (noteInside != null) return InteractionPrompt.Ready($"Reread note in {displayName}");
            return InteractionPrompt.Blocked(displayName, "Already searched. It's empty.");
        }

        public override void Interact(GameSession session)
        {
            if (session.State.Progression.Set(SearchedFact))
            {
                var found = new StringBuilder();
                foreach (var grant in contents)
                {
                    if (grant.item == null) continue;
                    var n = Mathf.Max(1, grant.count);
                    session.State.Inventory.Add(grant.item.Id, n);
                    if (found.Length > 0) found.Append(", ");
                    found.Append(grant.item.DisplayName);
                    if (n > 1) found.Append(" x").Append(n);
                }
                OpenLid();
                session.Feedback.Pickup(found.Length > 0 ? $"Found: {found}." : $"{displayName} is empty.");
            }
            if (noteInside != null)
            {
                session.State.Journal.Add(noteInside.Id);
                session.UI.OpenClue(noteInside);
            }
        }

        void OpenLid()
        {
            if (lid != null) lid.localRotation = Quaternion.Euler(lidOpenEuler);
        }
    }
}
