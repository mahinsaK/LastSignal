using UnityEngine;

namespace LastSignal
{
    /// <summary>A safe respawn point. Entering its trigger makes it current. Spawn pose is this transform.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class Checkpoint : MonoBehaviour
    {
        [SerializeField] GameSession session;
        [SerializeField] string displayName = "Safe spot";
        [SerializeField] bool announce = true;

        public string DisplayName => displayName;
        public bool Announce => announce;
        public Vector3 SpawnPosition => transform.position;
        public Quaternion SpawnRotation => transform.rotation;

        void Reset() => GetComponent<Collider>().isTrigger = true;

        void OnTriggerEnter(Collider other)
        {
            if (session != null && session.Mode == GameMode.Playing && other.GetComponent<PlayerController>() != null)
                session.ReachCheckpoint(this);
        }
    }
}
