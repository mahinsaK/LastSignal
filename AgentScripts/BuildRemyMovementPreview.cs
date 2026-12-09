using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using LastSignal;
public static class BuildRemyMovementPreview
{
 static void Set(UnityEngine.Object target,string key,UnityEngine.Object value) {var so=new SerializedObject(target);so.FindProperty(key).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
 static void Float(UnityEngine.Object target,string key,float value) {var so=new SerializedObject(target);so.FindProperty(key).floatValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
 static AnimationClip Clip(string file) {
  var p="Assets/ThirdParty/Mixamo/Remy/Animations/Remy@"+file+".fbx";
  var imp=(ModelImporter)AssetImporter.GetAtPath(p);
  var settings=imp.clipAnimations;
  foreach(var c in settings){c.loopTime=true;c.lockRootPositionXZ=false;c.keepOriginalPositionXZ=false;c.lockRootHeightY=true;c.heightFromFeet=true;c.keepOriginalPositionY=false;c.loopPose=true;c.lockRootRotation=true;c.keepOriginalOrientation=true;}
  imp.clipAnimations=settings;imp.SaveAndReimport();
  return AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
 }
 public static string Main()
 {
  if(EditorApplication.isPlaying)throw new Exception("Exit Play mode first.");
  if(SceneManager.GetActiveScene().isDirty)throw new Exception("Active scene contains unsaved edits; preserve these first.");
  string preview="Assets/_LastSignal/Scenes/Previews/Scene5_RemyMovement.unity";
  if(AssetDatabase.LoadAssetAtPath<SceneAsset>(preview)!=null)throw new Exception("Movement preview already exists; do not overwrite authored changes.");
  var idle=Clip("Breathing Idle");var walk=Clip("Walking");var run=Clip("Running");
  string controllerPath="Assets/ThirdParty/Mixamo/Remy/RemyLocomotion.controller";
  var ac=AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
  ac.AddParameter("Speed",AnimatorControllerParameterType.Float);ac.AddParameter("Grounded",AnimatorControllerParameterType.Bool);
  var tree=new BlendTree {name="Idle Walk Run",blendType=BlendTreeType.Simple1D,blendParameter="Speed",useAutomaticThresholds=false};
  AssetDatabase.AddObjectToAsset(tree,ac);tree.AddChild(idle,0);tree.AddChild(walk,.5f);tree.AddChild(run,1);
  var state=ac.layers[0].stateMachine.AddState("Locomotion");state.motion=tree;state.writeDefaultValues=false;ac.layers[0].stateMachine.defaultState=state;
  if(!AssetDatabase.CopyAsset("Assets/Free Island Collection/Scenes/Scene 5.unity",preview))throw new Exception("Could not copy Scene 5");
  var scene=EditorSceneManager.OpenScene(preview,OpenSceneMode.Single);
  var terrain=UnityEngine.Object.FindAnyObjectByType<Terrain>();
  var data=terrain.terrainData;Vector3 spawn=Vector3.zero;float best=float.MaxValue;
  for(float x=.25f;x<=.75f;x+=.02f)for(float z=.25f;z<=.75f;z+=.02f){
   float slope=data.GetSteepness(x,z);if(slope>8)continue;
   float h=data.GetInterpolatedHeight(x,z);
   float cost=slope*2+h*.1f+Vector2.Distance(new Vector2(x,z),new Vector2(.5f,.5f))*20;
   if(cost<best){best=cost;spawn=terrain.transform.position+new Vector3(x*data.size.x,h+.08f,z*data.size.z);}
  }
  if(best==float.MaxValue)throw new Exception("No gently sloped spawn found.");
  var playerGo=new GameObject("Remy_Player");playerGo.transform.position=spawn;
  var cc=playerGo.AddComponent<CharacterController>();cc.height=1.75f;cc.radius=.28f;cc.center=new Vector3(0,.875f,0);cc.skinWidth=.02f;cc.minMoveDistance=0;cc.stepOffset=.28f;cc.slopeLimit=45;
  var motor=playerGo.AddComponent<PlayerController>();Float(motor,"walkSpeed",1.65f);Float(motor,"sprintSpeed",4.8f);
  var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Mixamo/Remy/Remy.fbx"));model.name="Remy_Visual";
  // Use the already inspected base-model scale/offset from the character preview.
  var b=new Bounds();bool first=true;
  foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()) {
   var mesh=new Mesh();r.BakeMesh(mesh);
   foreach(var v in mesh.vertices){var p=r.transform.TransformPoint(v);if(first){b=new Bounds(p,Vector3.zero);first=false;}else b.Encapsulate(p);}
   UnityEngine.Object.DestroyImmediate(mesh);
  }
  float scale=1.75f/b.size.y;var origScale=model.transform.localScale;
  model.transform.SetParent(playerGo.transform,false);model.transform.localScale=origScale*scale;model.transform.localPosition=new Vector3(-b.center.x*scale,-b.min.y*scale,-b.center.z*scale);
  var animator=model.GetComponent<Animator>();animator.runtimeAnimatorController=ac;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
  var visual=model.AddComponent<RemyLocomotion>();Set(visual,"player",motor);
  var pivot=new GameObject("OrbitPivot");pivot.transform.SetParent(playerGo.transform,false);pivot.transform.rotation=Quaternion.Euler(12,0,0);Set(motor,"cameraPivot",pivot.transform);
  var cam=Camera.main;if(cam==null){cam=new GameObject("Main Camera").AddComponent<Camera>();cam.tag="MainCamera";}
  cam.transform.SetParent(pivot.transform,true);cam.nearClipPlane=.08f;cam.farClipPlane=2000;cam.fieldOfView=60;
  if(cam.GetComponent<AudioListener>()==null)cam.gameObject.AddComponent<AudioListener>();
  var follow=pivot.AddComponent<ThirdPersonCamera>();Set(follow,"followTarget",playerGo.transform);Set(follow,"view",cam);follow.Snap();
  var systems=new GameObject("Movement Preview");var router=systems.AddComponent<InputRouter>();Set(router,"actions",AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions"));
  var boot=systems.AddComponent<IslandMovementPreview>();Set(boot,"input",router);Set(boot,"player",motor);Set(boot,"terrain",terrain);
  var so=new SerializedObject(boot);so.FindProperty("spawn").vector3Value=spawn;so.ApplyModifiedPropertiesWithoutUndo();
  Lightmapping.bakeOnSceneLoad=Lightmapping.BakeOnSceneLoadMode.Never;
  foreach(var light in UnityEngine.Object.FindObjectsByType<Light>())light.lightmapBakeType=LightmapBakeType.Realtime;
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  Selection.activeGameObject=playerGo;SceneView.lastActiveSceneView?.Frame(new Bounds(spawn+Vector3.up,Vector3.one*5),false);
  return "Created "+preview+" at "+spawn+". Core clips are in-place; root motion off; shared player motor, orbit camera, terrain collision. Original Scene 5 unchanged.";
 }
}
