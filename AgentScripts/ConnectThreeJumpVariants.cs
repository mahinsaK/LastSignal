using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
public static class ConnectThreeJumpVariants {
 static AnimationClip Clip(string file)=>AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/Mixamo/Remy/Animations/Remy@"+file+".fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
 public static string Main(){
  var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/ThirdParty/Mixamo/Remy/RemyLocomotion.controller");
  if(!ac.parameters.Any(p=>p.name=="JumpStyle"))ac.AddParameter("JumpStyle",AnimatorControllerParameterType.Int);
  var sm=ac.layers[0].stateMachine;var locomotion=sm.states.First(s=>s.state.name=="Locomotion").state;
  var idle=sm.states.First(s=>s.state.name=="Jump").state;idle.motion=Clip("Idle Jump");idle.speed=3f;idle.writeDefaultValues=false;
  var walk=sm.states.FirstOrDefault(s=>s.state.name=="WalkingJump").state;if(walk==null)walk=sm.AddState("WalkingJump");walk.motion=Clip("Walking Jump");walk.speed=1.1f;walk.writeDefaultValues=false;
  var run=sm.states.First(s=>s.state.name=="RunningJump").state;
  // Keep the approved running motion and its playback rate unchanged.
  var states=new[]{idle,walk,run};
  foreach(var t in locomotion.transitions)if(states.Contains(t.destinationState))locomotion.RemoveTransition(t);
  for(int i=0;i<states.Length;i++){
   var state=states[i];foreach(var t in state.transitions)state.RemoveTransition(t);
   var enter=locomotion.AddTransition(state);enter.hasExitTime=false;enter.hasFixedDuration=true;enter.duration=.06f;enter.offset=i==0?.1f:0f;enter.AddCondition(AnimatorConditionMode.If,0,"Jump");enter.AddCondition(AnimatorConditionMode.Equals,i,"JumpStyle");
   var land=state.AddTransition(locomotion);land.hasExitTime=false;land.hasFixedDuration=true;land.duration=.1f;land.AddCondition(AnimatorConditionMode.If,0,"Grounded");
  }
  int old=Array.FindIndex(ac.parameters,p=>p.name=="Running");if(old>=0)ac.RemoveParameter(old);
  EditorUtility.SetDirty(ac);AssetDatabase.SaveAssets();
  return string.Join("\n",states.Select(s=>s.name+" -> "+AssetDatabase.GetAssetPath(s.motion)+" (rate "+s.speed+")"));
 }
}
