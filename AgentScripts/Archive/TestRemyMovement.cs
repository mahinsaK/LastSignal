using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using LastSignal;
public static class TestRemyMovement {
 static async Task Wait(float seconds) {float until=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<until)await Task.Delay(20);}
 static void Check(bool value,string failure) {if(!value)throw new Exception(failure);}
 public static async Task<string> Main() {
  Application.runInBackground=true;
  var p=UnityEngine.Object.FindAnyObjectByType<PlayerController>();var cc=p.GetComponent<CharacterController>();var follow=p.GetComponentInChildren<ThirdPersonCamera>();var a=p.GetComponentInChildren<Animator>();var vis=p.GetComponentInChildren<RemyLocomotion>();
  Check(p!=null && p.MotionActive,"Preview input not active");
  var start=p.transform.position;await Wait(.6f);
  Check(cc.isGrounded,"Player does not ground on TerrainCollider");
  Check(a.avatar.isValid && a.avatar.isHuman,"Invalid avatar");Check(a.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"),"Locomotion animator state inactive");
  var k=InputSystem.AddDevice<Keyboard>();float walk=0,run=0,walkBlend=0,runBlend=0,walkPose=0,jump=0,idle=0;var bone=a.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
  try {
   InputSystem.QueueStateEvent(k,new KeyboardState(Key.W));await Wait(.6f);walk=vis.CurrentSpeed;walkBlend=a.GetFloat("Speed");var q=bone.localRotation;await Wait(.15f);walkPose=Quaternion.Angle(q,bone.localRotation);
   Check(walk>1 && walk<2.2f && walkBlend>.3f,"Walking speed/blend failed");Check(walkPose>2,"Walking bones not animating");
   InputSystem.QueueStateEvent(k,new KeyboardState(Key.W,Key.LeftShift));await Wait(.65f);run=vis.CurrentSpeed;runBlend=a.GetFloat("Speed");Check(run>3.5f && runBlend>.8f,"Running speed/blend failed");
   InputSystem.QueueStateEvent(k,new KeyboardState());await Wait(.5f);float y=p.transform.position.y;
   InputSystem.QueueStateEvent(k,new KeyboardState(Key.Space));await Wait(.2f);jump=p.transform.position.y-y;Check(jump>.25f,"Jump failed");
   InputSystem.QueueStateEvent(k,new KeyboardState());await Wait(1.1f);idle=a.GetFloat("Speed");Check(idle<.05f && cc.isGrounded,"Idle/landing did not recover");
   Check(Vector3.Distance(follow.transform.position,p.transform.position+Vector3.up*1.5f)<.1f,"Camera follow disconnected");Check(follow.Distance>1,"Camera unexpectedly embedded in player/terrain");
  } finally {InputSystem.QueueStateEvent(k,new KeyboardState());InputSystem.RemoveDevice(k);p.Teleport(start,Quaternion.identity);}
  return "PASS: terrain grounding; idle/walk/run transitions; visible leg animation; jumping and landing; camera following. Walk="+walk+", run="+run+", blend="+walkBlend+"/"+runBlend+", leg movement="+walkPose+"deg, jump rise="+jump+", idle="+idle;
 }
}
