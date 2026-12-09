using UnityEngine;
namespace LastSignal
{
    /// <summary>Feeds the humanoid animator from actual motor velocity. Movement owns root position.</summary>
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(Animator))]
    public sealed class RemyLocomotion : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [Tooltip("Motor speeds that map to the walk (blend 0.5) and run (blend 1) animations. Keep equal to the PlayerController speeds.")]
        [SerializeField] float walkSpeed = 2.2f, runSpeed = 6f;
        [Tooltip("While swimming the capsule floats deep; lift the model so the head is just above the surface (m).")]
        [SerializeField] float swimVisualLift = 0.75f;
        [SerializeField] float swimLiftSpeed = 2.5f;
        Animator animator;
        CharacterController motor;
        Vector3 restLocalPosition;
        float lift;
        bool hasSwimParams;
        readonly RaycastHit[] footHits = new RaycastHit[8];
        static readonly int Speed = Animator.StringToHash("Speed");
        static readonly int JumpStyle = Animator.StringToHash("JumpStyle");
        static readonly int Jump = Animator.StringToHash("Jump");
        static readonly int Grounded = Animator.StringToHash("Grounded");
        static readonly int Swimming = Animator.StringToHash("Swimming");
        static readonly int SwimRate = Animator.StringToHash("SwimRate");
        public float CurrentSpeed { get; private set; }
        public bool AnimatorSwimming => hasSwimParams && animator.GetBool(Swimming);
        void Awake()
        {
            animator = GetComponent<Animator>();
            if (player == null) player = GetComponentInParent<PlayerController>();
            motor = player != null ? player.GetComponent<CharacterController>() : null;
            animator.applyRootMotion = false;
            restLocalPosition = transform.localPosition;
            foreach (var p in animator.parameters) if (p.nameHash == Swimming) hasSwimParams = true;
        }
        void OnAnimatorIK(int layerIndex)
        {
            if (motor == null || !motor.isGrounded || player.JustJumped || player.IsSwimming) return;
            FitFoot(AvatarIKGoal.LeftFoot, animator.leftFeetBottomHeight * transform.lossyScale.y);
            FitFoot(AvatarIKGoal.RightFoot, animator.rightFeetBottomHeight * transform.lossyScale.y);
        }
        void FitFoot(AvatarIKGoal goal, float soleHeight)
        {
            var foot = animator.GetIKPosition(goal);
            // Exclude our CharacterController when finding the terrain under the animated foot.
            int count = Physics.RaycastNonAlloc(foot + Vector3.up * .5f, Vector3.down, footHits, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool found = false; RaycastHit ground = default;
            for (int i = 0; i < count; i++)
            {
                var hit = footHits[i];
                if (!hit.transform.IsChildOf(player.transform) && (!found || hit.distance < ground.distance)) { ground = hit; found = true; }
            }
            if (!found) return;
            var rotation = animator.GetIKRotation(goal);
            var target = ground.point + ground.normal * (soleHeight + .01f);
            float clearance = foot.y - target.y;
            // Correct planted feet; leave swinging feet free to lift naturally.
            float weight = 1f - Mathf.InverseLerp(.04f, .18f, clearance);
            animator.SetIKPositionWeight(goal, weight);
            animator.SetIKRotationWeight(goal, weight * .65f);
            animator.SetIKPosition(goal, target);
            animator.SetIKRotation(goal, Quaternion.FromToRotation(rotation * Vector3.up, ground.normal) * rotation);
        }
        void Update()
        {
            if (motor == null) return;
            var v = motor.velocity; v.y = 0;
            CurrentSpeed = player.MotionActive ? v.magnitude : 0f;
            float blend = CurrentSpeed <= walkSpeed ? CurrentSpeed / walkSpeed * .5f
                : Mathf.Lerp(.5f, 1f, Mathf.InverseLerp(walkSpeed, runSpeed, CurrentSpeed));
            animator.SetFloat(Speed, blend, .12f, Time.deltaTime);
            var swimming = player.IsSwimming;
            animator.SetBool(Grounded, (motor.isGrounded || swimming) && !player.JustJumped);
            if (hasSwimParams)
            {
                animator.SetBool(Swimming, swimming);
                // Slow strokes while treading water, full strokes at fast-swim speed.
                var rate = Mathf.Lerp(.45f, 1.25f, Mathf.InverseLerp(0f, player.Swim.fastSwimSpeed, CurrentSpeed));
                animator.SetFloat(SwimRate, rate, .2f, Time.deltaTime);
                if (swimming) animator.ResetTrigger(Jump);
            }
            lift = Mathf.MoveTowards(lift, swimming && hasSwimParams ? swimVisualLift : 0f, swimLiftSpeed * Time.deltaTime);
            transform.localPosition = restLocalPosition + Vector3.up * lift;
            if (player.JustJumped)
            {
                // Capture the variant at takeoff; releasing movement midair must not change the jump.
                animator.SetInteger(JumpStyle, player.IsSprinting && CurrentSpeed > 2.5f ? 2 : CurrentSpeed > .2f ? 1 : 0);
                animator.SetTrigger(Jump);
            }
        }
    }
}
