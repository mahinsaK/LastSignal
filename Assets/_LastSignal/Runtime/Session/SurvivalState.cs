using System;

namespace LastSignal
{
    /// <summary>Health and stamina for the current run. Pure logic, ticked by the player.</summary>
    public sealed class SurvivalState
    {
        readonly SurvivalSettings settings;
        float regenTimer;

        public float Health { get; private set; }
        public float Stamina { get; private set; }
        public float MaxHealth => settings.maxHealth;
        public float MaxStamina => settings.maxStamina;
        /// <summary>True after stamina hit zero, until it refills to <see cref="SurvivalSettings.minStaminaToSprint"/>.</summary>
        public bool Exhausted { get; private set; }
        public bool IsCollapsed => Health <= 0f;
        public float LastDamageTime { get; private set; } = float.NegativeInfinity;

        public SurvivalState(SurvivalSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            Health = settings.maxHealth;
            Stamina = settings.maxStamina;
        }

        /// <summary>Advances stamina. Returns whether the survivor is actually sprinting this tick.</summary>
        public bool TickStamina(float deltaTime, bool wantsSprint, bool isMoving)
        {
            var sprinting = wantsSprint && isMoving && !Exhausted && Stamina > 0f;
            if (sprinting)
            {
                Stamina = Math.Max(0f, Stamina - settings.sprintDrainPerSecond * deltaTime);
                regenTimer = settings.staminaRegenDelay;
                if (Stamina <= 0f) Exhausted = true;
            }
            else
            {
                regenTimer -= deltaTime;
                if (regenTimer <= 0f)
                    Stamina = Math.Min(settings.maxStamina, Stamina + settings.staminaRegenPerSecond * deltaTime);
                if (Exhausted && Stamina >= settings.minStaminaToSprint) Exhausted = false;
            }
            return sprinting;
        }

        /// <summary>Spends stamina for a jump if available. Jumping is still allowed when tired; it just costs nothing extra.</summary>
        public void SpendJumpStamina()
        {
            Stamina = Math.Max(0f, Stamina - settings.jumpStaminaCost);
            regenTimer = settings.staminaRegenDelay;
        }

        public void Damage(float amount, float time)
        {
            if (amount <= 0f || IsCollapsed) return;
            Health = Math.Max(0f, Health - amount);
            LastDamageTime = time;
        }

        /// <summary>Returns the amount actually healed.</summary>
        public float Heal(float amount)
        {
            if (amount <= 0f) return 0f;
            var before = Health;
            Health = Math.Min(settings.maxHealth, Health + amount);
            return Health - before;
        }

        public void RefillStamina()
        {
            Stamina = settings.maxStamina;
            Exhausted = false;
        }

        /// <summary>Recovery after a collapse: partial health, full stamina.</summary>
        public void RestoreAfterCollapse()
        {
            Health = Math.Max(Health, settings.maxHealth * settings.respawnHealthFraction);
            RefillStamina();
        }
    }
}
