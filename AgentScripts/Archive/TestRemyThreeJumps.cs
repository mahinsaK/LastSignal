using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using LastSignal;
public static class TestRemyThreeJumps {
 static async Task Wait(float s){float end=Time.realtimeSinceStartup+s;while(Time.realtimeSinceStartup<end)await Task.Delay(20);}
 public static async Task<string> Main(){
  var bg=InputSystem.settings.backgroundBehavior;var editor=InputSystem.settings.editorInputBehaviorInPlayMode;
  InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
  Application.runInBackground=true;var k=InputSystem.AddDevice<Keyboard>();var p=UnityEngine.Object.FindAnyObjectByType<PlayerController>();var a=p.GetComponentInChildren<Animator>();var spawn=p.transform.position;
  string result="";
  try {
   var expected=new[]{"Jump","WalkingJump","RunningJump"};
   for(int i=0;i<3;i++) {
    InputSystem.QueueStateEvent(k,new KeyboardState());p.Teleport(spawn,Quaternion.identity);await Wait(.6f);
    if(i>0){InputSystem.QueueStateEvent(k,i==1?new KeyboardState(Key.W):new KeyboardState(Key.W,Key.LeftShift));await Wait(.6f);}
    InputSystem.QueueStateEvent(k,i==0?new KeyboardState(Key.Space):i==1?new KeyboardState(Key.W,Key.Space):new KeyboardState(Key.W,Key.LeftShift,Key.Space));await Wait(.16f);
    if(!a.GetCurrentAnimatorStateInfo(0).IsName(expected[i])||a.GetInteger("JumpStyle")!=i)throw new Exception("Wrong jump for case "+i);
    InputSystem.QueueStateEvent(k,new KeyboardState());await Wait(.1f);
    if(a.GetInteger("JumpStyle")!=i)throw new Exception("Variant changed after release");
    await Wait(1f);if(!p.GetComponent<CharacterController>().isGrounded||!a.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"))throw new Exception("Landing failed for "+expected[i]);
    result+="PASS "+expected[i]+": correct selection, retained after input release, landed.\n";
   }
  }finally{InputSystem.RemoveDevice(k);InputSystem.settings.backgroundBehavior=bg;InputSystem.settings.editorInputBehaviorInPlayMode=editor;p.Teleport(spawn,Quaternion.identity);}
  return result;
 }
}
