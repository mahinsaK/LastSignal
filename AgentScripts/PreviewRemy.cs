using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
public static class PreviewRemy {
 public static string Main() {
  var active=SceneManager.GetActiveScene();
  if(active.isDirty) return "Preview not created: active scene has unsaved user changes. Remy is imported and ready.";
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var model=PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Mixamo/Remy/Remy.fbx")) as GameObject;
  model.name="Remy_Preview";
  var b=new Bounds();bool first=true;
  foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()) {
   var mesh=new Mesh(); r.BakeMesh(mesh);
   foreach(var v in mesh.vertices) {var p=r.transform.TransformPoint(v);if(first){b=new Bounds(p,Vector3.zero);first=false;}else b.Encapsulate(p);}
   UnityEngine.Object.DestroyImmediate(mesh);
  }
  float scale=1.75f/b.size.y;model.transform.localScale*=scale;
  model.transform.position=new Vector3(-b.center.x*scale,-b.min.y*scale,-b.center.z*scale);
  var stage=GameObject.CreatePrimitive(PrimitiveType.Cube);stage.name="Preview Ground";stage.transform.position=new Vector3(0,-.06f,0);stage.transform.localScale=new Vector3(8,.1f,8);
  var mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));mat.color=new Color(.24f,.27f,.25f);
  AssetDatabase.CreateAsset(mat,"Assets/ThirdParty/Mixamo/Remy/PreviewGround.mat");stage.GetComponent<Renderer>().sharedMaterial=mat;
  var sun=new GameObject("Preview Light").AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=2;sun.transform.rotation=Quaternion.Euler(40,-35,0);
  RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.5f,.5f,.5f);
  var cam=new GameObject("Main Camera").AddComponent<Camera>();cam.tag="MainCamera";cam.transform.position=new Vector3(2,1.25f,4);cam.transform.LookAt(new Vector3(0,.95f,0));cam.fieldOfView=32;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.18f,.21f,.24f);
  Lightmapping.lightingSettings=new LightingSettings {bakedGI=false,realtimeGI=false};
  Lightmapping.bakeOnSceneLoad=Lightmapping.BakeOnSceneLoadMode.Never;
  if(!AssetDatabase.IsValidFolder("Assets/_LastSignal/Scenes/Previews"))AssetDatabase.CreateFolder("Assets/_LastSignal/Scenes","Previews");
  var path="Assets/_LastSignal/Scenes/Previews/RemyPreview.unity";
  EditorSceneManager.SaveScene(scene,path);
  Selection.activeGameObject=model;
  if(SceneView.lastActiveSceneView!=null)SceneView.lastActiveSceneView.Frame(new Bounds(new Vector3(0,.9f,0),new Vector3(2,2,2)),false);
  AssetDatabase.SaveAssets();
  return "Saved "+path+". Original mesh height="+b.size.y+"m. Preview height=1.75m. No animation/controller added.";
 }
}
