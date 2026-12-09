using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using LastSignal;
public static class AddIslandMap {
 static void Set(UnityEngine.Object target,string key,UnityEngine.Object value){var so=new SerializedObject(target);so.FindProperty(key).objectReferenceValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
 public static string Main(){
  if(EditorApplication.isPlaying||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Stop Play and preserve unsaved scene edits first.");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(!scene.path.EndsWith("Scene5_CoastalPreview.unity"))throw new Exception("Coastal preview required");
  var terrain=UnityEngine.Object.FindAnyObjectByType<Terrain>();var data=terrain.terrainData;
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
  var go=GameObject.Find("Island map");if(go==null)go=new GameObject("Island map");var map=go.GetComponent<IslandMapView>();if(map==null)map=go.AddComponent<IslandMapView>();
  var player=UnityEngine.Object.FindAnyObjectByType<PlayerController>();var input=UnityEngine.Object.FindAnyObjectByType<InputRouter>();var boot=UnityEngine.Object.FindAnyObjectByType<IslandMovementPreview>();
  Set(map,"player",player.transform);Set(map,"terrain",terrain);Set(map,"input",input);Set(map,"chart",AssetDatabase.LoadAssetAtPath<Texture2D>(path));Set(boot,"map",map);
  var so=new SerializedObject(map);so.FindProperty("startPosition").vector3Value=new SerializedObject(boot).FindProperty("spawn").vector3Value;so.ApplyModifiedPropertiesWithoutUndo();
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  const string swim="Assets/ThirdParty/Mixamo/Remy/Animations/Remy@Swimming.fbx";
  if(!File.Exists(swim))File.Copy("/Users/mahinsak/Downloads/Remy Animations/swimming/Remy@Swimming.fbx",swim);
  AssetDatabase.ImportAsset(swim);var mi=(ModelImporter)AssetImporter.GetAtPath(swim);mi.animationType=ModelImporterAnimationType.Human;mi.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;mi.sourceAvatar=AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/Mixamo/Remy/Remy.fbx").OfType<Avatar>().First();mi.importAnimation=true;mi.animationCompression=ModelImporterAnimationCompression.Off;
  var clips=mi.defaultClipAnimations;foreach(var c in clips){c.loopTime=true;c.loopPose=true;c.lockRootPositionXZ=false;c.keepOriginalPositionXZ=false;c.lockRootHeightY=true;c.heightFromFeet=false;c.keepOriginalPositionY=true;c.lockRootRotation=true;c.keepOriginalOrientation=true;}mi.clipAnimations=clips;mi.SaveAndReimport();
  var clip=AssetDatabase.LoadAllAssetsAtPath(swim).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));if(!clip.isHumanMotion)throw new Exception("Swimming clip is not humanoid");
  return "Added live minimap + M full map; north +Z, sea="+sea+"m; chart1024px. New swimming clip imported as humanoid loop: "+clip.length+"s at "+clip.frameRate+" FPS. Swimming gameplay not connected.";
 }
}
