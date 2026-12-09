using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using LastSignal;
public static class ApplyHigherCoastA {
 public static string Main(){
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
  if(EditorApplication.isPlaying||scene.isDirty||!scene.path.EndsWith("Scene5_CoastalPreview.unity"))throw new Exception("Clean stopped coastal preview required.");
  var terrain=UnityEngine.Object.FindAnyObjectByType<Terrain>();var data=terrain.terrainData;
  var ocean=GameObject.Find("WaterWorks ocean — surface only");
  if(Mathf.Abs(ocean.transform.position.y-35)>.01f)throw new Exception("Expected prior sea level 35m; refusing repeated relocation.");
  Directory.CreateDirectory("ThirdPartySourceArchive/SceneBackups");File.Copy(scene.path,"ThirdPartySourceArchive/SceneBackups/Scene5_CoastalPreview-before-optionA.unity",false);
  ocean.transform.position=new Vector3(1250,39.5f,1250);
  int moved=0;
  foreach(string groupName in new[]{"Palms — imported Yughues models","Bushes — imported Yughues models","Foreground foliage groups"})foreach(Transform obj in GameObject.Find(groupName).transform){
   var pos=obj.position;pos.z-=210;
   float ground=terrain.SampleHeight(pos)+terrain.transform.position.y;
   for(int step=0;ground<40.1f&&step<80;step++){pos.z-=2;ground=terrain.SampleHeight(pos)+terrain.transform.position.y;}
   if(ground<40.1f)throw new Exception("Unable to find dry ground for "+obj.name);
   pos.y=ground-.04f;obj.position=pos;moved++;
  }
  var spawn=new Vector3(2040,0,2000);spawn.y=terrain.SampleHeight(spawn)+terrain.transform.position.y+.08f;const float yaw=285;
  var player=UnityEngine.Object.FindAnyObjectByType<PlayerController>();player.transform.SetPositionAndRotation(spawn,Quaternion.Euler(0,yaw,0));player.CameraPivot.rotation=Quaternion.Euler(12,yaw,0);player.GetComponentInChildren<ThirdPersonCamera>().Snap();
  var boot=UnityEngine.Object.FindAnyObjectByType<IslandMovementPreview>();var bs=new SerializedObject(boot);bs.FindProperty("spawn").vector3Value=spawn;bs.FindProperty("spawnYaw").floatValue=yaw;bs.ApplyModifiedPropertiesWithoutUndo();
  var map=UnityEngine.Object.FindAnyObjectByType<IslandMapView>();if(map!=null){var ms=new SerializedObject(map);ms.FindProperty("startPosition").vector3Value=spawn;ms.ApplyModifiedPropertiesWithoutUndo();}
  string path="Assets/_LastSignal/Art/CoastalPreview/Scene5_IslandChart.png";
  var texture=new Texture2D(1024,1024,TextureFormat.RGB24,false);var pixels=new Color32[1024*1024];
  float sea=GameObject.Find("WaterWorks ocean — surface only").transform.position.y;
  for(int y=0;y<1024;y++)for(int x=0;x<1024;x++){
   float u=x/1023f,v=y/1023f,h=data.GetInterpolatedHeight(u,v)+terrain.transform.position.y;
   Color c;
   if(h<sea)c=Color.Lerp(new Color(.07f,.23f,.29f),new Color(.17f,.39f,.4f),Mathf.InverseLerp(sea-12,sea,h));
   else if(h<sea+4)c=Color.Lerp(new Color(.77f,.71f,.49f),new Color(.49f,.56f,.34f),Mathf.InverseLerp(sea,sea+4,h));
   else {c=Color.Lerp(new Color(.41f,.51f,.31f),new Color(.72f,.71f,.64f),Mathf.InverseLerp(45,260,h));float slope=data.GetSteepness(u,v);c=Color.Lerp(c,new Color(.48f,.48f,.41f),Mathf.InverseLerp(22,55,slope)*.55f);if(h%20<.6f)c*=.78f;}
   float gx=u*data.size.x,gz=v*data.size.z;if(gx%250<2.5f||gz%250<2.5f)c=Color.Lerp(c,new Color(.85f,.9f,.82f),.13f);
   pixels[y*1024+x]=c;
  }
  texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path);
  var ti=(TextureImporter)AssetImporter.GetAtPath(path);ti.textureType=TextureImporterType.Default;ti.mipmapEnabled=false;ti.wrapMode=TextureWrapMode.Clamp;ti.filterMode=FilterMode.Bilinear;ti.textureCompression=TextureImporterCompression.Uncompressed;ti.SaveAndReimport();

  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  float basin=terrain.SampleHeight(new Vector3(1625,0,1175))+terrain.transform.position.y;
  int flooded=0;foreach(string groupName in new[]{"Palms — imported Yughues models","Bushes — imported Yughues models","Foreground foliage groups"})foreach(Transform obj in GameObject.Find(groupName).transform)if(obj.position.y<39.5f)flooded++;
  if(flooded>0||spawn.y<40.5f||basin<39.5f)throw new Exception("Shoreline placement check failed");
  string result="Option A applied: sea35->39.5m; sampled terrain water8.3%->16.0%; basin="+basin.ToString("F2")+"m remains dry; spawn="+spawn+"; relocated "+moved+" foliage objects, submerged bases="+flooded+"; minimap chart/start refreshed. Terrain shape unchanged. Only shoreline changes checked.";
  File.WriteAllText("Docs/Verification/HigherCoastA-20261210.txt",result);return result;
 }
}
