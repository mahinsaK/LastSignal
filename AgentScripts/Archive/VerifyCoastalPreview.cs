using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using LastSignal;
public static class VerifyCoastalPreview {
 static async Task Wait(float seconds){float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end)await Task.Delay(20);}
 public static async Task<string> Main(){
  if(!UnityEditor.EditorApplication.isPlaying)throw new Exception("This check requires Play mode.");
  var p=UnityEngine.Object.FindAnyObjectByType<PlayerController>();var t=UnityEngine.Object.FindAnyObjectByType<Terrain>();var cc=p.GetComponent<CharacterController>();var water=GameObject.Find("WaterWorks ocean — surface only");
  if(water.GetComponentsInChildren<Collider>().Length!=0)throw new Exception("Ocean has a collider");
  if(!Camera.main.GetUniversalAdditionalCameraData().requiresDepthTexture||!Camera.main.GetUniversalAdditionalCameraData().requiresColorTexture)throw new Exception("Required water textures disabled");
  int missing=0;foreach(var tr in UnityEngine.Object.FindObjectsByType<Transform>())missing+=UnityEditor.GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);if(missing>0)throw new Exception("Missing scripts: "+missing);
  var unsupported=UnityEngine.Object.FindObjectsByType<Renderer>().SelectMany(r=>r.sharedMaterials).Where(m=>m!=null&&!m.shader.isSupported).ToArray();if(unsupported.Length>0)throw new Exception("Unsupported material shader");
  var bg=InputSystem.settings.backgroundBehavior;var editor=InputSystem.settings.editorInputBehaviorInPlayMode;var background=Application.runInBackground;
  InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;Application.runInBackground=true;
  var router=UnityEngine.Object.FindAnyObjectByType<InputRouter>();var previousContext=router.Current;p.BindPreview(router);router.SetContext(InputRouter.Context.Gameplay);var boot=UnityEngine.Object.FindAnyObjectByType<IslandMovementPreview>();bool bootEnabled=boot.enabled;boot.enabled=false;
  var k=InputSystem.AddDevice<Keyboard>();var spawn=p.transform.position;var yaw=p.transform.rotation;var direction=yaw*Vector3.forward;float distance=0,speed=0,minStep=float.MaxValue;
  try{
   p.Teleport(spawn,yaw);await Wait(.3f);var start=p.transform.position;var prev=start;InputSystem.QueueStateEvent(k,new KeyboardState(Key.W));
   for(int i=0;i<30;i++){await Wait(.12f);float step=Vector3.Dot(p.transform.position-prev,direction);if(i>3)minStep=Mathf.Min(minStep,step);prev=p.transform.position;}
   distance=Vector3.Dot(p.transform.position-start,direction);InputSystem.QueueStateEvent(k,new KeyboardState(Key.W,Key.LeftShift));await Wait(.8f);speed=p.HorizontalSpeed;
   InputSystem.QueueStateEvent(k,new KeyboardState());await Wait(.3f);
   if(distance<5||minStep<-.02f||speed<4.5f||!cc.isGrounded)throw new Exception("Corridor movement failed: "+distance+", step="+minStep+", speed="+speed+", grounded="+cc.isGrounded);
  }finally{InputSystem.RemoveDevice(k);InputSystem.settings.backgroundBehavior=bg;InputSystem.settings.editorInputBehaviorInPlayMode=editor;Application.runInBackground=background;p.Teleport(spawn,yaw);boot.enabled=bootEnabled;router.SetContext(previousContext);}
  int trunks=GameObject.Find("Coastal asset preview — WaterWorks + Yughues").GetComponentsInChildren<MeshCollider>().Length;
  var trunk=GameObject.Find("Foreground foliage groups").GetComponentsInChildren<MeshCollider>()[0];var bounds=trunk.bounds;
  bool hit=false;Physics.SyncTransforms();for(int y=1;y<20&&!hit;y++)for(int z=1;z<12&&!hit;z++){var start=new Vector3(bounds.min.x-1,Mathf.Lerp(bounds.min.y,bounds.max.y,y/20f),Mathf.Lerp(bounds.min.z,bounds.max.z,z/12f));RaycastHit info;hit=trunk.Raycast(new Ray(start,Vector3.right),out info,bounds.size.x+2);}if(!hit)throw new Exception("Trunk raycast query failed");
  string result="PASS coastal preview: missing scripts=0, supported renderer materials, ocean collider absent, depth/opaque textures enabled; walk distance="+distance.ToString("F2")+"m, minimum forward sample="+minStep.ToString("F3")+"m, sprint speed="+speed.ToString("F2")+"m/s, grounded; "+trunks+" trunk mesh colliders and collision query passed.";
  System.IO.Directory.CreateDirectory("Docs/Verification");System.IO.File.WriteAllText("Docs/Verification/CoastalPreview-20261210.txt",result);return result;
 }
}
