using UnityEngine;

namespace LastSignal
{
    public enum FeedbackKind { Info, Success, Blocked, Pickup, Damage }

    /// <summary>
    /// One place for action feedback: a HUD toast (with a text prefix so meaning never depends on colour) and a
    /// distinct sound per kind. Successful and blocked actions always sound and read differently.
    /// </summary>
    public sealed class FeedbackPresenter : MonoBehaviour
    {
        [SerializeField] AudioSource uiSource;
        [Header("Optional overrides (procedural placeholders are used when empty)")]
        [SerializeField] AudioClip successClip;
        [SerializeField] AudioClip blockedClip;
        [SerializeField] AudioClip pickupClip;
        [SerializeField] AudioClip damageClip;
        [SerializeField] AudioClip clickClip;
        [SerializeField] AudioClip infoClip;

        GameSession session;
        float nextDamageSound;

        void Awake()
        {
            if (successClip == null) successClip = ProceduralAudio.Tones("success", 0.35f, (660f, 0.09f), (990f, 0.16f));
            if (blockedClip == null) blockedClip = ProceduralAudio.Buzz("blocked", 110f, 0.22f, 0.35f);
            if (pickupClip == null) pickupClip = ProceduralAudio.Tones("pickup", 0.3f, (880f, 0.06f), (1320f, 0.08f));
            if (damageClip == null) damageClip = ProceduralAudio.Noise("damage", 0.25f, 0.5f, 0.85f, false);
            if (clickClip == null) clickClip = ProceduralAudio.Tones("click", 0.25f, (2400f, 0.015f));
            if (infoClip == null) infoClip = ProceduralAudio.Tones("info", 0.18f, (740f, 0.07f));
            if (uiSource != null)
            {
                uiSource.ignoreListenerPause = true;
                uiSource.spatialBlend = 0f;
            }
        }

        public void Bind(GameSession owner) => session = owner;

        public void Info(string message) => Show(FeedbackKind.Info, message, infoClip);
        public void Success(string message) => Show(FeedbackKind.Success, message, successClip);
        public void Blocked(string message) => Show(FeedbackKind.Blocked, message, blockedClip);
        public void Pickup(string message) => Show(FeedbackKind.Pickup, message, pickupClip);

        public void Damage(string message)
        {
            Show(FeedbackKind.Damage, message, null);
            PlayDamage();
        }

        public void PlayDamage()
        {
            if (Time.unscaledTime < nextDamageSound) return;
            nextDamageSound = Time.unscaledTime + 0.6f;
            Play(damageClip);
        }

        public void Click() => Play(clickClip);

        public void Play(AudioClip clip)
        {
            if (uiSource != null && clip != null) uiSource.PlayOneShot(clip);
        }

        void Show(FeedbackKind kind, string message, AudioClip clip)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (session != null && session.UI != null) session.UI.Hud.ShowToast(message, kind);
            Play(clip);
        }
    }
}
