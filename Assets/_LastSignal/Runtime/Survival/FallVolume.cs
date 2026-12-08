using UnityEngine;

namespace LastSignal
{
    /// <summary>Catches the player at the bottom of the ravine (or out of bounds): damage, then back to the checkpoint.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class FallVolume : MonoBehaviour
    {
        [SerializeField] GameSession session;
        [SerializeField] float damage = 20f;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (session != null && other.GetComponent<PlayerController>() != null) session.HandleFall(damage);
        }
    }
}
