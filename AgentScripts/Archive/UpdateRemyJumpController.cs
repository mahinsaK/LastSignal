using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
public static class UpdateRemyJumpController {
 static AnimationClip Clip(string file)=>AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/Mixamo/Remy/Animations/Remy@"+file+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
 public static string Main(){
  var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/ThirdParty/Mixamo/Remy/RemyLocomotion.controller");
  if(!ac.parameters.Any(p=>p.name=="Running"))ac.AddParameter("Running",AnimatorControllerParameterType.Bool);
  var sm=ac.layers[0].stateMachine;var locomotion=sm.states.First(s=>s.state.name=="Locomotion").state;var jump=sm.states.First(s=>s.state.name=="Jump").state;
  var running=sm.states.FirstOrDefault(s=>s.state.name=="RunningJump").state;if(running==null)running=sm.AddState("RunningJump");
  jump.motion=Clip("Jump");jump.speed=2.5f;jump.writeDefaultValues=false;
  running.motion=Clip("Running Jump");running.speed=1.3f;running.writeDefaultValues=false;
  foreach(var t in locomotion.transitions)if(t.destinationState==jump||t.destinationState==running)locomotion.RemoveTransition(t);
  foreach(var target in new[]{jump,running}){
   foreach(var t in target.transitions)target.RemoveTransition(t);
   bool isRun=target==running;var enter=locomotion.AddTransition(target);enter.hasExitTime=false;enter.hasFixedDuration=true;enter.duration=.06f;enter.offset=isRun?0f:.1f;
   enter.AddCondition(AnimatorConditionMode.If,0,"Jump");enter.AddCondition(isRun?AnimatorConditionMode.If:AnimatorConditionMode.IfNot,0,"Running");
   var land=target.AddTransition(locomotion);land.hasExitTime=false;land.hasFixedDuration=true;land.duration=.1f;land.AddCondition(AnimatorConditionMode.If,0,"Grounded");
  }
  EditorUtility.SetDirty(ac);AssetDatabase.SaveAssets();
  return "Jump state: "+AssetDatabase.GetAssetPath(jump.motion)+"\nRunningJump state: "+AssetDatabase.GetAssetPath(running.motion)+"\nClimb Up/Down remain separate source animations.";
 }
}
