using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using LastSignal;
public static class BuildCoastalPreview {
 static Terrain terrain;
 static float Height(float x,float z)=>terrain.SampleHeight(new Vector3(x,0,z))+terrain.transform.position.y;
 static void Ground(GameObject go,float x,float z){go.transform.position=new Vector3(x,Height(x,z)-.04f,z);}
 public static string Main(){
  if(EditorApplication.isPlaying||SceneManager.GetActiveScene().isDirty)throw new Exception("Stop play mode and preserve unsaved edits first.");
  string dest="Assets/_LastSignal/Scenes/Previews/Scene5_CoastalPreview.unity";
  if(AssetDatabase.LoadAssetAtPath<SceneAsset>(dest)!=null)throw new Exception("Preview exists; refusing to overwrite.");
  if(!AssetDatabase.CopyAsset("Assets/_LastSignal/Scenes/Previews/Scene5_RemyMovement.unity",dest))throw new Exception("Scene copy failed");
  var scene=EditorSceneManager.OpenScene(dest,OpenSceneMode.Single);terrain=UnityEngine.Object.FindAnyObjectByType<Terrain>();
  var root=new GameObject("Coastal asset preview — WaterWorks + Yughues");
  const string folder="Assets/_LastSignal/Art/CoastalPreview";
  if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/_LastSignal/Art","CoastalPreview");
  var mat=new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/WaterWorks/Materials/SSR_Water_Bright.mat")){name="Coastal_WaterWorks"};
  mat.SetColor("_Color",new Color(.015f,.21f,.29f,1));mat.SetColor("_EdgeColor",new Color(.07f,.43f,.36f,1));
  mat.SetFloat("_NormalStrength",.13f);mat.SetFloat("_Normal_Strength",.13f);mat.SetFloat("_ScreenSpaceReflections",1);
  AssetDatabase.CreateAsset(mat,folder+"/Coastal_WaterWorks.mat");
  var water=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/WaterWorks/Water_Plane.prefab"));
  water.name="WaterWorks ocean — surface only";water.transform.SetParent(root.transform);water.transform.position=new Vector3(1250,25,1250);water.transform.localScale=new Vector3(1000,1,1000);
  foreach(var c in water.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(c);
  water.GetComponent<MeshRenderer>().sharedMaterial=mat;
  var palmsRoot=new GameObject("Palms — imported Yughues models");palmsRoot.transform.SetParent(root.transform);
  var bushesRoot=new GameObject("Bushes — imported Yughues models");bushesRoot.transform.SetParent(root.transform);
  var palms=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Yughues Free Palm Trees/Prefabs"}).Select(g=>AssetDatabase.GUIDToAssetPath(g)).Where(p=>p.Contains("TwoSided")).OrderBy(p=>p).Select(p=>AssetDatabase.LoadAssetAtPath<GameObject>(p)).ToArray();
  var bushes=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/YughuesFreeBushes2018/Prefabs"}).Select(g=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
  var random=new System.Random(510);int palmCount=0,bushCount=0;
  var placed=new System.Collections.Generic.List<Vector2>();
  // Groups inland of the shoreline; preserve an east-west route through the preview.
  var clusters=new[]{new Vector2(1955,2325),new Vector2(2010,2300),new Vector2(2070,2315),new Vector2(2130,2345),new Vector2(2170,2310),new Vector2(1895,2350),new Vector2(1970,2400)};
  foreach(var center in clusters){
   for(int i=0;i<7;i++){
    float x=center.x+(float)(random.NextDouble()-.5)*38,z=center.y+(float)(random.NextDouble()-.5)*36;
    if(Mathf.Abs(z-2360)<9||z>2450||Height(x,z)<26||terrain.terrainData.GetSteepness(x/2500,z/2500)>20)continue;
    var point=new Vector2(x,z);if(placed.Any(p=>Vector2.Distance(p,point)<7))continue;placed.Add(point);
    var tree=(GameObject)PrefabUtility.InstantiatePrefab(palms[random.Next(palms.Length)]);tree.transform.SetParent(palmsRoot.transform);tree.transform.localScale=Vector3.one*(.63f+(float)random.NextDouble()*.3f);tree.transform.rotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);Ground(tree,x,z);
    // A narrow trunk collider keeps both Remy and the camera out of the base; leaves are nonblocking.
    var trunk=tree.AddComponent<CapsuleCollider>();trunk.radius=.3f;trunk.height=7;trunk.center=new Vector3(0,3.5f,0);palmCount++;
   }
   for(int i=0;i<22;i++){
    float x=center.x+(float)(random.NextDouble()-.5)*55,z=center.y+(float)(random.NextDouble()-.5)*50;
    if(Mathf.Abs(z-2360)<7||z>2450||Height(x,z)<26||terrain.terrainData.GetSteepness(x/2500,z/2500)>20)continue;
    var bush=(GameObject)PrefabUtility.InstantiatePrefab(bushes[random.Next(bushes.Length)]);bush.transform.SetParent(bushesRoot.transform);bush.transform.localScale=Vector3.one*(.8f+(float)random.NextDouble()*.6f);bush.transform.rotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);Ground(bush,x,z);bushCount++;
   }
  }
  var player=UnityEngine.Object.FindAnyObjectByType<PlayerController>();var spawn=new Vector3(2040,Height(2040,2360)+.08f,2360);const float yaw=260;
  player.transform.SetPositionAndRotation(spawn,Quaternion.Euler(0,yaw,0));player.CameraPivot.rotation=Quaternion.Euler(12,yaw,0);
  var preview=UnityEngine.Object.FindAnyObjectByType<IslandMovementPreview>();var so=new SerializedObject(preview);so.FindProperty("spawn").vector3Value=spawn;so.FindProperty("spawnYaw").floatValue=yaw;so.FindProperty("previewTitle").stringValue="Scene 5 — coastal asset preview";so.ApplyModifiedPropertiesWithoutUndo();
  var camera=Camera.main;camera.farClipPlane=6500;camera.GetUniversalAdditionalCameraData().requiresColorTexture=true;camera.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
  player.GetComponentInChildren<ThirdPersonCamera>().Snap();
  RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.00012f;RenderSettings.fogColor=new Color(.65f,.75f,.8f);
  foreach(var l in UnityEngine.Object.FindObjectsByType<Light>()){l.lightmapBakeType=LightmapBakeType.Realtime;if(l.type==LightType.Directional){l.transform.rotation=Quaternion.Euler(34,-35,0);l.intensity=1.35f;l.color=new Color(1,.94f,.83f);}}
  Lightmapping.bakeOnSceneLoad=Lightmapping.BakeOnSceneLoadMode.Never;
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  Selection.activeGameObject=player.gameObject;SceneView.lastActiveSceneView?.Frame(new Bounds(spawn+Vector3.up*3,Vector3.one*25),false);
  return "Created "+dest+"; spawn="+spawn+"; sea=25m; palms="+palmCount+"; bushes="+bushCount+". Water collider removed; original Scene 5 terrain shared unchanged.";
 }
}
