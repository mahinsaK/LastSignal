using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LastSignal.EditorTools
{
    /// <summary>
    /// Rerunnable setup for Remy's animator: locomotion playback speeds that match the movement speeds, and the
    /// surface Swim state. Jump states are left exactly as configured (see AgentScripts/ConnectThreeJumpVariants.cs).
    /// </summary>
    public static class RemyAnimatorSetup
    {
        public const string ControllerPath = "Assets/ThirdParty/Mixamo/Remy/RemyLocomotion.controller";
        const string SwimClipPath = "Assets/ThirdParty/Mixamo/Remy/Animations/Remy@Swimming.fbx";

        /// <summary>Movement speeds chosen for the 2.5 km coastal island (m/s).</summary>
        public const float WalkSpeed = 2.2f, RunSpeed = 6f;
        /// <summary>
        /// Natural root travel of the Mixamo clips at Remy's in-game scale, measured with AgentScripts/MeasureRemyStride.cs
        /// (walk 1.65 m/s; run 5.39 m/s). Playback is scaled by target / natural so the feet do not slide.
        /// </summary>
        public const float NaturalWalk = 1.65f, NaturalRun = 5.39f;

        [MenuItem("Last Signal/Setup/Configure Remy Animator (speeds + swim)")]
        public static void Menu() => Debug.Log("[LastSignal] " + Configure());

        public static string Configure()
        {
            var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ac == null) return $"Skipped: {ControllerPath} is missing (the Mixamo pack is kept local; import it first).";
            var sm = ac.layers[0].stateMachine;
            var locomotion = sm.states.First(s => s.state.name == "Locomotion").state;

            // Locomotion blend tree: scale walk/run playback to the chosen speeds.
            if (locomotion.motion is BlendTree tree)
            {
                var children = tree.children;
                for (var i = 0; i < children.Length; i++)
                {
                    var name = children[i].motion != null ? children[i].motion.name : "";
                    if (name == "Walking") children[i].timeScale = WalkSpeed / NaturalWalk;
                    else if (name == "Running") children[i].timeScale = RunSpeed / NaturalRun;
                }
                tree.children = children;
                EditorUtility.SetDirty(tree);
            }

            // Swim state, entered from anywhere while the Swimming bool is set.
            if (!ac.parameters.Any(p => p.name == "Swimming")) ac.AddParameter("Swimming", AnimatorControllerParameterType.Bool);
            if (!ac.parameters.Any(p => p.name == "SwimRate"))
            {
                ac.AddParameter(new AnimatorControllerParameter { name = "SwimRate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            }
            var clip = AssetDatabase.LoadAllAssetsAtPath(SwimClipPath).OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if (clip == null) return "Speeds updated, but the Swimming clip is missing: " + SwimClipPath;

            var swim = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Swim") ?? sm.AddState("Swim", new Vector3(520, 260, 0));
            swim.motion = clip;
            swim.speed = 1f;
            swim.speedParameter = "SwimRate";
            swim.speedParameterActive = true;
            swim.writeDefaultValues = locomotion.writeDefaultValues;
            swim.iKOnFeet = false;

            foreach (var t in sm.anyStateTransitions.Where(t => t.destinationState == swim).ToArray()) sm.RemoveAnyStateTransition(t);
            var enter = sm.AddAnyStateTransition(swim);
            enter.canTransitionToSelf = false;
            enter.hasExitTime = false;
            enter.hasFixedDuration = true;
            enter.duration = 0.3f;
            enter.AddCondition(AnimatorConditionMode.If, 0f, "Swimming");

            foreach (var t in swim.transitions.ToArray()) swim.RemoveTransition(t);
            var leave = swim.AddTransition(locomotion);
            leave.hasExitTime = false;
            leave.hasFixedDuration = true;
            leave.duration = 0.35f;
            leave.AddCondition(AnimatorConditionMode.IfNot, 0f, "Swimming");

            EditorUtility.SetDirty(ac);
            AssetDatabase.SaveAssets();
            return $"Remy animator: walk x{WalkSpeed / NaturalWalk:0.00}, run x{RunSpeed / NaturalRun:0.00} playback; Swim state wired (Swimming/SwimRate).";
        }

        /// <summary>Applies the chosen speeds to every player in the open scene (motor and animation mapping).</summary>
        public static int ApplySpeedsToOpenScene()
        {
            var count = 0;
            foreach (var player in Object.FindObjectsByType<PlayerController>(FindObjectsInactive.Include))
            {
                if (player.GetComponentInChildren<RemyLocomotion>(true) == null) continue; // the old procedural survivor keeps its own tuning
                BuildKit.Wire(player, so => { so.Num("walkSpeed", WalkSpeed); so.Num("sprintSpeed", RunSpeed); });
                count++;
            }
            foreach (var remy in Object.FindObjectsByType<RemyLocomotion>(FindObjectsInactive.Include))
                BuildKit.Wire(remy, so => { so.Num("walkSpeed", WalkSpeed); so.Num("runSpeed", RunSpeed); });
            return count;
        }
    }
}
