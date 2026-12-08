using UnityEngine;

namespace LastSignal
{
    /// <summary>What the focused target offers right now. A blocked prompt still shows, with the reason.</summary>
    public readonly struct InteractionPrompt
    {
        public readonly string Action;
        public readonly bool Available;
        /// <summary>When available: optional extra line. When blocked: why, phrased as what is missing.</summary>
        public readonly string Detail;

        InteractionPrompt(string action, bool available, string detail)
        {
            Action = action;
            Available = available;
            Detail = detail;
        }

        public static readonly InteractionPrompt None = default;
        public bool IsNone => Action == null;

        public static InteractionPrompt Ready(string action, string detail = null) => new InteractionPrompt(action, true, detail);
        public static InteractionPrompt Blocked(string action, string reason) => new InteractionPrompt(action, false, reason);

        public bool Equals(in InteractionPrompt other) =>
            Action == other.Action && Available == other.Available && Detail == other.Detail;
    }

    /// <summary>
    /// A world object the survivor can use. <see cref="GetPrompt"/> must have no side effects;
    /// <see cref="Interact"/> is only called when the prompt was available, and must be safe to call repeatedly.
    /// </summary>
    public interface IInteractable
    {
        InteractionPrompt GetPrompt(GameSession session);
        void Interact(GameSession session);
    }

    /// <summary>Marks a target whose prompt depends on more than session state (e.g. which side the player stands on).</summary>
    public interface IVolatilePrompt { }

    /// <summary>Convenience base with a display name and a focus point for the prompt.</summary>
    public abstract class Interactable : MonoBehaviour, IInteractable
    {
        [SerializeField] protected string displayName = "Object";

        public string DisplayName => displayName;

        public abstract InteractionPrompt GetPrompt(GameSession session);
        public abstract void Interact(GameSession session);
    }
}
