using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using LastSignal;
public static class TestRemyContinuousMotion {
 static async Task Wait(float s){float end=Time.realtimeSinceStartup+s;while(Time.realtimeSinceStartup<end)await Task.Delay(20);}
 public static async Task<string> Main() {
  Application.runInBackground=true;var previousEditor=InputSystem.settings.editorInputBehaviorInPlayMode;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;var previousBackground=InputSystem.settings.backgroundBehavior;InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;var p=UnityEngine.Object.FindAnyObjectByType<PlayerController>();var a=p.GetComponentInChildren<Animator>();var t=UnityEngine.Object.FindAnyObjectByType<Terrain>();var cc=p.GetComponent<CharacterController>();
  var hips=a.GetBoneTransform(HumanBodyBones.Hips);var left=a.GetBoneTransform(HumanBodyBones.LeftFoot);var right=a.GetBoneTransform(HumanBodyBones.RightFoot);
  var k=InputSystem.AddDevice<Keyboard>();var start=p.transform.position;float traveled=0,minStep=100,maxBodyStep=0,maxFootGap=0,runSpeed=0;bool jumped=false,landed=false;var prev=start;Vector3 bodyPrev=hips.position-p.transform.position;
  try {
   InputSystem.QueueStateEvent(k,new KeyboardState(Key.W));
   for(int i=0;i<70;i++){
    await Wait(.12f);var pos=p.transform.position;float step=Vector3.Dot(pos-prev,Vector3.forward);if(i>4)minStep=Mathf.Min(minStep,step);prev=pos;
    var body=hips.position-pos;if(i>4)maxBodyStep=Mathf.Max(maxBodyStep,Vector3.ProjectOnPlane(body-bodyPrev,Vector3.up).magnitude);bodyPrev=body;
    float l=left.position.y-a.leftFeetBottomHeight*a.transform.lossyScale.y-t.SampleHeight(left.position)-t.transform.position.y;
    float r=right.position.y-a.rightFeetBottomHeight*a.transform.lossyScale.y-t.SampleHeight(right.position)-t.transform.position.y;
    if(i>4)maxFootGap=Mathf.Max(maxFootGap,Mathf.Abs(Mathf.Min(l,r)));
   }
   traveled=Vector3.Distance(start,p.transform.position);
   InputSystem.QueueStateEvent(k,new KeyboardState(Key.W,Key.LeftShift));await Wait(.6f);runSpeed=p.HorizontalSpeed;
   InputSystem.QueueStateEvent(k,new KeyboardState(Key.W,Key.Space));
   for(int i=0;i<10;i++){await Wait(.04f);jumped|=a.GetCurrentAnimatorStateInfo(0).IsName("Jump")||a.GetNextAnimatorStateInfo(0).IsName("Jump");}
   InputSystem.QueueStateEvent(k,new KeyboardState());await Wait(1.1f);landed=cc.isGrounded&&a.GetCurrentAnimatorStateInfo(0).IsName("Locomotion");
  }finally{InputSystem.QueueStateEvent(k,new KeyboardState());InputSystem.RemoveDevice(k);InputSystem.settings.backgroundBehavior=previousBackground;InputSystem.settings.editorInputBehaviorInPlayMode=previousEditor;p.Teleport(start,Quaternion.identity);}
  string result="distance="+traveled+", smallest forward step="+minStep+", largest body relative step="+maxBodyStep+", max planted foot gap="+maxFootGap+", run="+runSpeed+", jump state="+jumped+", landed="+landed+", foot bottom="+a.leftFeetBottomHeight;
  if(traveled<10||minStep<-.02f||maxBodyStep>.25f||!jumped||!landed||maxFootGap>.16f)throw new Exception(result);
  return "PASS: "+result;
 }
}
