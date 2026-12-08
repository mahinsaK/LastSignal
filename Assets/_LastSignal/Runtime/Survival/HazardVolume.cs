using UnityEngine;

namespace LastSignal
{
    /// <summary>
    /// Damage over time while the player stands inside (steam vents). Recoverable: it never kills instantly, and a
    /// collapse returns the player to a checkpoint with everything they own.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public sealed class HazardVolume : MonoBehaviour
    {
        [SerializeField] GameSession session;
        [SerializeField] float damagePerSecond = 12f;
        [SerializeField] string warning = "Scalding steam! Get through quickly.";

        bool playerInside;
        float nextWarningTime;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (other.GetComponent<PlayerController>() != null) playerInside = true;
        }

        void OnTriggerExit(Collider other)
        {
            if (other.GetComponent<PlayerController>() != null) playerInside = false;
        }

        void Update()
        {
            if (!playerInside || session == null || session.Mode != GameMode.Playing) return;
            // A respawn teleport can skip OnTriggerExit; confirm the player is really still inside.
            var bounds = GetComponent<Collider>().bounds;
            bounds.Expand(1f);
            if (!bounds.Contains(session.Player.transform.position))
            {
                playerInside = false;
                return;
            }
            session.State.Survival.Damage(damagePerSecond * Time.deltaTime, Time.time);
            if (Time.time >= nextWarningTime)
            {
                nextWarningTime = Time.time + 2.5f;
                session.Feedback.Damage(warning);
            }
        }

        void OnDisable() => playerInside = false;
    }
}
