using UnityEngine;

namespace LastSignal
{
    /// <summary>Keeps a world label readable by turning it toward the main camera.</summary>
    public sealed class Billboard : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }
    }
}
