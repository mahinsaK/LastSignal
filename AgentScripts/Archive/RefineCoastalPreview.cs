using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using LastSignal;
public static class RefineCoastalPreview {
 public static string Main(){
  if(EditorApplication.isPlaying)throw new Exception("Stop play mode first");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(!scene.path.EndsWith("Scene5_CoastalPreview.unity"))throw new Exception("Coastal preview required");
  var t=UnityEngine.Object.FindAnyObjectByType<Terrain>();var root=GameObject.Find("Coastal asset preview — WaterWorks + Yughues");
  var water=GameObject.Find("WaterWorks ocean — surface only");water.transform.position=new Vector3(1250,35,1250);
  foreach(var name in new[]{"Palms — imported Yughues models","Bushes — imported Yughues models"})foreach(Transform child in GameObject.Find(name).transform){
   var p=child.position;p.z-=185;p.y=t.SampleHeight(p)-.04f;child.position=p;
   foreach(var c in child.GetComponents<Collider>())UnityEngine.Object.DestroyImmediate(c);
   if(name.StartsWith("Palms"))foreach(var m in child.GetComponentsInChildren<MeshFilter>())if(m.name.ToLower().Contains("trunk")){var c=m.gameObject.AddComponent<MeshCollider>();c.sharedMesh=m.sharedMesh;}
  }
  var player=UnityEngine.Object.FindAnyObjectByType<PlayerController>();var spawn=new Vector3(2040,0,2180);spawn.y=t.SampleHeight(spawn)+.08f;const float yaw=285;
  player.transform.SetPositionAndRotation(spawn,Quaternion.Euler(0,yaw,0));player.CameraPivot.rotation=Quaternion.Euler(12,yaw,0);
  var boot=new SerializedObject(UnityEngine.Object.FindAnyObjectByType<IslandMovementPreview>());boot.FindProperty("spawn").vector3Value=spawn;boot.FindProperty("spawnYaw").floatValue=yaw;boot.ApplyModifiedPropertiesWithoutUndo();player.GetComponentInChildren<ThirdPersonCamera>().Snap();
  RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.5f,.6f,.7f);RenderSettings.ambientEquatorColor=new Color(.32f,.36f,.32f);RenderSettings.ambientGroundColor=new Color(.16f,.15f,.12f);
  foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{"Assets/Yughues Free Palm Trees/Materials"})){var mat=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));mat.SetColor("_BaseColor",Color.white);EditorUtility.SetDirty(mat);}
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();return "Sea=35m; spawn="+spawn+"; accurate trunk mesh colliders; dry central basin retained.";
 }
}
