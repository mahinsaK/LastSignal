using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace LastSignal
{
    /// <summary>
    /// Heads-up display. Observes committed state: prompt from the Interactor (by revision), objectives from facts
    /// (by session version), meters from survival values. Rebuilds text only when its source changed.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] Text promptText;
        [SerializeField] Text promptDetailText;
        [SerializeField] Text objectivesText;
        [SerializeField] Text toastText;
        [SerializeField] Text captionText;
        [SerializeField] Text healthText;
        [SerializeField] Text staminaText;
        [SerializeField] Image healthFill;
        [SerializeField] Image staminaFill;
        [SerializeField] Image crosshair;
        [SerializeField] Image damageFlash;
        [SerializeField] Image toastBackground;
        [SerializeField] Color availableColor = new Color(1f, 1f, 1f);
        [SerializeField] Color blockedColor = new Color(1f, 0.72f, 0.45f);

        GameSession session;
        int promptRevision = -1;
        int objectivesVersion = -1;
        int shownHealth = -1, shownStamina = -1;
        bool shownExhausted;
        float toastUntil, captionUntil;
        readonly StringBuilder builder = new StringBuilder(256);

        public string ObjectivesText => objectivesText != null ? objectivesText.text : string.Empty;
        public string PromptText => promptText != null ? promptText.text : string.Empty;
        public string LastToast { get; private set; }
        public string LastCaption { get; private set; }

        public void Bind(GameSession owner)
        {
            session = owner;
            if (toastText != null) toastText.text = string.Empty;
            if (captionText != null) captionText.text = string.Empty;
        }

        public void SetVisible(bool visible)
        {
            if (group != null) group.alpha = visible ? 1f : 0f;
        }

        void Update()
        {
            if (session == null || session.State == null) return;
            UpdatePrompt();
            UpdateObjectives();
            UpdateMeters();
            var now = Time.unscaledTime;
            if (toastText != null && toastText.text.Length > 0 && now > toastUntil) toastText.text = string.Empty;
            if (captionText != null && captionText.text.Length > 0 && now > captionUntil) captionText.text = string.Empty;
            if (toastBackground != null) toastBackground.enabled = toastText != null && toastText.text.Length > 0;
            if (damageFlash != null)
            {
                var since = Time.time - session.State.Survival.LastDamageTime;
                var c = damageFlash.color;
                c.a = Mathf.Clamp01(0.35f - since * 0.7f);
                damageFlash.color = c;
            }
        }

        void UpdatePrompt()
        {
            var interactor = session.Interactor;
            if (interactor.PromptRevision == promptRevision) return;
            promptRevision = interactor.PromptRevision;
            var prompt = interactor.CurrentPrompt;
            if (prompt.IsNone)
            {
                promptText.text = string.Empty;
                promptDetailText.text = string.Empty;
                if (crosshair != null) crosshair.color = new Color(1f, 1f, 1f, 0.5f);
                return;
            }
            // Availability is shown by wording and the [E] key hint, not by colour alone.
            promptText.text = prompt.Available ? "[E]  " + prompt.Action : "( locked )  " + prompt.Action;
            promptText.color = prompt.Available ? availableColor : blockedColor;
            promptDetailText.text = prompt.Detail ?? string.Empty;
            promptDetailText.color = promptText.color;
            if (crosshair != null) crosshair.color = prompt.Available ? Color.white : blockedColor;
        }

        void UpdateObjectives()
        {
            if (session.State.Version == objectivesVersion) return;
            objectivesVersion = session.State.Version;
            builder.Clear();
            builder.Append("OBJECTIVES");
            var shown = 0;
            foreach (var objective in session.Config.Objectives)
            {
                if (objective == null || objective.IsComplete(session.State.Progression) || !objective.IsVisible(session.State.Progression)) continue;
                builder.Append("\n> ").Append(objective.Text);
                if (++shown == 3) break;
            }
            if (shown == 0) builder.Append("\n> Wait by the radio.");
            objectivesText.text = builder.ToString();
        }

        void UpdateMeters()
        {
            var s = session.State.Survival;
            if (healthFill != null) healthFill.fillAmount = s.Health / s.MaxHealth;
            if (staminaFill != null) staminaFill.fillAmount = s.Stamina / s.MaxStamina;
            var health = Mathf.CeilToInt(s.Health);
            var stamina = Mathf.CeilToInt(s.Stamina);
            if (health != shownHealth)
            {
                shownHealth = health;
                healthText.text = "HEALTH " + health;
            }
            if (stamina != shownStamina || s.Exhausted != shownExhausted)
            {
                shownStamina = stamina;
                shownExhausted = s.Exhausted;
                staminaText.text = s.Exhausted ? "STAMINA " + stamina + "  (winded)" : "STAMINA " + stamina;
            }
        }

        public void ShowToast(string message, FeedbackKind kind)
        {
            if (toastText == null) return;
            string prefix;
            Color color;
            switch (kind)
            {
                case FeedbackKind.Success: prefix = "+ "; color = new Color(0.65f, 1f, 0.7f); break;
                case FeedbackKind.Blocked: prefix = "x  "; color = blockedColor; break;
                case FeedbackKind.Pickup: prefix = "+ "; color = new Color(0.8f, 0.95f, 1f); break;
                case FeedbackKind.Damage: prefix = "!  "; color = new Color(1f, 0.55f, 0.5f); break;
                default: prefix = string.Empty; color = Color.white; break;
            }
            LastToast = message;
            toastText.text = prefix + message;
            toastText.color = color;
            toastUntil = Time.unscaledTime + Mathf.Clamp(2f + message.Length * 0.045f, 3f, 8f);
        }

        /// <summary>Captions: the speaker label is always shown, e.g. "RECORDED" vs "LIVE".</summary>
        public void ShowCaption(string speaker, string line, float seconds)
        {
            if (captionText == null) return;
            LastCaption = line;
            captionText.text = string.IsNullOrEmpty(speaker) ? line : "[" + speaker + "]  " + line;
            captionUntil = Time.unscaledTime + seconds;
        }
    }
}
