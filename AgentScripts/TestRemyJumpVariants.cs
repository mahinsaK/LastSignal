using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using LastSignal;
public static class TestRemyJumpVariants {
 static async Task Wait(float s){float until=Time.realtimeSinceStartup+s;while(Time.realtimeSinceStartup<until)await Task.Delay(20);}
 public static async Task<string> Main(){
  var bg=InputSystem.settings.backgroundBehavior;var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
  InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
  Application.runInBackground=true;var k=InputSystem.AddDevice<Keyboard>();var p=UnityEngine.Object.FindAnyObjectByType<PlayerController>();var a=p.GetComponentInChildren<Animator>();var spawn=p.transform.position;
  bool standing=false,running=false,landed=false;
  try {
   await Wait(.6f);InputSystem.QueueStateEvent(k,new KeyboardState(Key.Space));await Wait(.2f);standing=a.GetCurrentAnimatorStateInfo(0).IsName("Jump");
   InputSystem.QueueStateEvent(k,new KeyboardState());await Wait(1.1f);
   InputSystem.QueueStateEvent(k,new KeyboardState(Key.W,Key.LeftShift));await Wait(.65f);
   InputSystem.QueueStateEvent(k,new KeyboardState(Key.W,Key.LeftShift,Key.Space));await Wait(.2f);running=a.GetCurrentAnimatorStateInfo(0).IsName("RunningJump");
   InputSystem.QueueStateEvent(k,new KeyboardState());await Wait(1.1f);landed=p.GetComponent<CharacterController>().isGrounded&&a.GetCurrentAnimatorStateInfo(0).IsName("Locomotion");
  } finally {InputSystem.RemoveDevice(k);InputSystem.settings.backgroundBehavior=bg;InputSystem.settings.editorInputBehaviorInPlayMode=editor;p.Teleport(spawn,Quaternion.identity);}
  string result="standing jump="+standing+", running jump="+running+", landed/locomotion="+landed;
  if(!standing||!running||!landed)throw new Exception(result);return "PASS: "+result;
 }
}
