using UnityEngine;

namespace LastSignal
{
    /// <summary>A renewable recovery source (fresh-water spring). Restores health and stamina; has a short cooldown.</summary>
    public sealed class RecoveryPoint : Interactable, IVolatilePrompt
    {
        [SerializeField] float healthRestore = 35f;
        [SerializeField] float cooldownSeconds = 20f;
        [SerializeField] string verb = "Drink";

        float readyAt;

        public override InteractionPrompt GetPrompt(GameSession session)
        {
            var survival = session.State.Survival;
            if (Time.time < readyAt) return InteractionPrompt.Blocked(displayName, "You've just drunk. Give it a moment.");
            if (survival.Health >= survival.MaxHealth && survival.Stamina >= survival.MaxStamina)
                return InteractionPrompt.Blocked($"{verb}: {displayName}", "You're not thirsty or hurt.");
            return InteractionPrompt.Ready($"{verb}: {displayName}", $"Restores up to {healthRestore:0} health and all stamina.");
        }

        public override void Interact(GameSession session)
        {
            if (Time.time < readyAt) return;
            readyAt = Time.time + cooldownSeconds;
            var healed = session.State.Survival.Heal(healthRestore);
            session.State.Survival.RefillStamina();
            session.State.Touch();
            session.Feedback.Success($"Cool fresh water. +{healed:0} health, stamina restored.");
        }
    }
}
