using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class FixRemyMotion {
 public static string Main() {
  foreach(var file in new[]{"Breathing Idle","Walking","Running","Jump"}) {
   var path="Assets/ThirdParty/Mixamo/Remy/Animations/Remy@"+file+".fbx";var mi=(ModelImporter)AssetImporter.GetAtPath(path);var clips=mi.clipAnimations;
   foreach(var c in clips){c.lockRootPositionXZ=false;c.keepOriginalPositionXZ=false;c.lockRootRotation=true;c.keepOriginalOrientation=true;c.heightFromFeet=true;c.keepOriginalPositionY=false;c.lockRootHeightY=file!="Jump";c.loopPose=file!="Jump";c.loopTime=file!="Jump";}
   mi.clipAnimations=clips;mi.SaveAndReimport();
  }
  var ac=AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/ThirdParty/Mixamo/Remy/RemyLocomotion.controller");
  if(!ac.parameters.Any(p=>p.name=="Jump"))ac.AddParameter("Jump",AnimatorControllerParameterType.Trigger);
  var sm=ac.layers[0].stateMachine;var locomotion=sm.states.First(s=>s.state.name=="Locomotion").state;locomotion.iKOnFeet=false;
  var layers=ac.layers;layers[0].iKPass=true;ac.layers=layers;
  var jump=sm.states.FirstOrDefault(s=>s.state.name=="Jump").state;
  if(jump==null)jump=sm.AddState("Jump");
  jump.motion=AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/Mixamo/Remy/Animations/Remy@Jump.fbx").OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));jump.speed=2.5f;jump.writeDefaultValues=false;
  foreach(var t in locomotion.transitions)if(t.destinationState==jump)locomotion.RemoveTransition(t);
  foreach(var t in jump.transitions)jump.RemoveTransition(t);
  var enter=locomotion.AddTransition(jump);enter.hasExitTime=false;enter.hasFixedDuration=true;enter.duration=.06f;enter.offset=.1f;enter.AddCondition(AnimatorConditionMode.If,0,"Jump");
  var land=jump.AddTransition(locomotion);land.hasExitTime=false;land.hasFixedDuration=true;land.duration=.1f;land.AddCondition(AnimatorConditionMode.If,0,"Grounded");
  EditorUtility.SetDirty(ac);AssetDatabase.SaveAssets();
  EditorSceneManager.OpenScene("Assets/_LastSignal/Scenes/Previews/Scene5_RemyMovement.unity");
  return "Extracted horizontal travel from body pose; configured feet-based root height; added jump/landing states and enabled IK.";
 }
}
