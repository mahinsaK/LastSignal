using UnityEngine;

namespace LastSignal
{
    /// <summary>Lightweight authored-joint locomotion for our original stylized survivor; replaceable by a rigged model.</summary>
    public sealed class SurvivorVisual : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] Transform torso, leftArm, rightArm, leftLeg, rightLeg, leftKnee, rightKnee;
        float phase, blend;
        void Awake() { if (player == null) player = GetComponentInParent<PlayerController>(); }
        void LateUpdate()
        {
            if (player == null) return;
            var speed = player.MotionActive ? player.HorizontalSpeed : 0f;
            blend = Mathf.MoveTowards(blend, Mathf.Clamp01(speed / 4.2f), Time.deltaTime * 5f);
            phase += Time.deltaTime * speed * 2.5f;
            float swing = Mathf.Sin(phase) * (player.IsSprinting ? 38f : 26f) * blend;
            if (leftLeg) leftLeg.localRotation = Quaternion.Euler(swing, 0, 0);
            if (rightLeg) rightLeg.localRotation = Quaternion.Euler(-swing, 0, 0);
            if (leftArm) leftArm.localRotation = Quaternion.Euler(-swing * 0.8f, 0, -8f);
            if (rightArm) rightArm.localRotation = Quaternion.Euler(swing * 0.8f, 0, 8f);
            if (leftKnee) leftKnee.localRotation = Quaternion.Euler(Mathf.Max(0, -swing) * 0.75f, 0, 0);
            if (rightKnee) rightKnee.localRotation = Quaternion.Euler(Mathf.Max(0, swing) * 0.75f, 0, 0);
            if (torso) torso.localPosition = new Vector3(0, 0.95f + Mathf.Abs(Mathf.Sin(phase)) * 0.025f * blend, 0);
        }
    }
}
