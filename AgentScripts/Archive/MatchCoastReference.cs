using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using LastSignal;
public static class MatchCoastReference {
 static float Ellipse(float x,float z,float cx,float cz,float rx,float rz){float a=(x-cx)/rx,b=(z-cz)/rz;return (Mathf.Sqrt(a*a+b*b)-1)*Mathf.Min(rx,rz);}
 public static string Main(){
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.isDirty||!scene.path.EndsWith("Scene5_CoastalPreview.unity"))throw new Exception("Clean stopped coastal scene required");
  var terrain=UnityEngine.Object.FindAnyObjectByType<Terrain>();var source=AssetDatabase.LoadAssetAtPath<TerrainData>("Assets/Free Island Collection/Environment/Terrain/Terrains/Terrain 5.asset");
  const string terrainPath="Assets/_LastSignal/Art/CoastalPreview/Scene5_CoastA_Terrain.asset";

  Directory.CreateDirectory("ThirdPartySourceArchive/SceneBackups");if(!File.Exists("ThirdPartySourceArchive/SceneBackups/Scene5-before-coast-sculpt.unity"))File.Copy(scene.path,"ThirdPartySourceArchive/SceneBackups/Scene5-before-coast-sculpt.unity",false);
  var data=AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);bool newData=data==null;if(newData)data=UnityEngine.Object.Instantiate(source);data.name="Scene5 Coast A — private terrain";
  int n=data.heightmapResolution;var heights=source.GetHeights(0,0,n,n);var distance=new float[n,n];float cell=data.size.x/(n-1),diagonal=cell*1.41421356f;
  for(int z=0;z<n;z++)for(int x=0;x<n;x++)distance[z,x]=heights[z,x]*data.size.y>=55?0:100000;
  for(int z=0;z<n;z++)for(int x=0;x<n;x++){
   float d=distance[z,x];if(x>0)d=Mathf.Min(d,distance[z,x-1]+cell);if(z>0){d=Mathf.Min(d,distance[z-1,x]+cell);if(x>0)d=Mathf.Min(d,distance[z-1,x-1]+diagonal);if(x<n-1)d=Mathf.Min(d,distance[z-1,x+1]+diagonal);}distance[z,x]=d;
  }
  for(int z=n-1;z>=0;z--)for(int x=n-1;x>=0;x--){
   float d=distance[z,x];if(x<n-1)d=Mathf.Min(d,distance[z,x+1]+cell);if(z<n-1){d=Mathf.Min(d,distance[z+1,x]+cell);if(x>0)d=Mathf.Min(d,distance[z+1,x-1]+diagonal);if(x<n-1)d=Mathf.Min(d,distance[z+1,x+1]+diagonal);}distance[z,x]=d;
  }
  float water=GameObject.Find("WaterWorks ocean — surface only").transform.position.y;int changed=0,wet=0,oldWet=0;float maxMountainDelta=0;
  for(int z=0;z<n;z++)for(int x=0;x<n;x++){
   float wx=x*cell,wz=z*cell,old=heights[z,x]*data.size.y;
   // Keep a narrow beach around mountain foothills and protect the chosen inner sandy valley.
   float coast=distance[z,x]-38;
   coast=Mathf.Min(coast,Ellipse(wx,wz,1750,1600,550,650));
   coast=Mathf.Min(coast,Ellipse(wx,wz,1900,1990,345,290));
   coast=Mathf.Min(coast,Ellipse(wx,wz,1625,1150,350,425));
   float next=old;
   if(old<55){
    if(coast>0)next=Mathf.Min(old,water-Mathf.Min(30,coast*.2f));
    else if(coast>-24){float blend=Mathf.SmoothStep(0,1,-coast/24);next=Mathf.Min(old,Mathf.Lerp(water,old,blend));}
   }
   heights[z,x]=next/data.size.y;if(Mathf.Abs(next-old)>.005f)changed++;if(next<water)wet++;if(old<water)oldWet++;if(old>=55)maxMountainDelta=Mathf.Max(maxMountainDelta,Mathf.Abs(next-old));
  }
  data.SetHeights(0,0,heights);
  // TerrainData instantiation resets native splat textures; explicitly preserve all original layer weights.
  for(int az=0;az<source.alphamapHeight;az+=256)for(int ax=0;ax<source.alphamapWidth;ax+=256){int aw=Mathf.Min(256,source.alphamapWidth-ax),ah=Mathf.Min(256,source.alphamapHeight-az);data.SetAlphamaps(ax,az,source.GetAlphamaps(ax,az,aw,ah));}
  data.SetBaseMapDirty();
  if(newData)AssetDatabase.CreateAsset(data,terrainPath);terrain.terrainData=data;terrain.GetComponent<TerrainCollider>().terrainData=data;terrain.Flush();
  int relocated=0;foreach(string group in new[]{"Palms — imported Yughues models","Bushes — imported Yughues models","Foreground foliage groups"})foreach(Transform item in GameObject.Find(group).transform){
   var p=item.position;float ground=terrain.SampleHeight(p);if(ground<water+.4f){Vector3 best=Vector3.zero;float score=float.MaxValue;for(float dz=-140;dz<=140;dz+=5)for(float dx=-140;dx<=140;dx+=5){float g=terrain.SampleHeight(p+new Vector3(dx,0,dz));if(g<water+.6f)continue;float cost=dx*dx+dz*dz;if(cost<score){score=cost;best=new Vector3(p.x+dx,g-.04f,p.z+dz);}}if(score==float.MaxValue)throw new Exception("No dry foliage position nearby");item.position=best;relocated++;}else{p.y=ground-.04f;item.position=p;}
  }
  var boot=UnityEngine.Object.FindAnyObjectByType<IslandMovementPreview>();var bs=new SerializedObject(boot);var spawn=bs.FindProperty("spawn").vector3Value;spawn.y=terrain.SampleHeight(spawn)+.08f;if(spawn.y<water+.4f)throw new Exception("Spawn would flood");bs.FindProperty("spawn").vector3Value=spawn;bs.ApplyModifiedPropertiesWithoutUndo();
  var player=UnityEngine.Object.FindAnyObjectByType<PlayerController>();player.transform.position=spawn;player.GetComponentInChildren<ThirdPersonCamera>().Snap();var map=UnityEngine.Object.FindAnyObjectByType<IslandMapView>();if(map!=null){var ms=new SerializedObject(map);ms.FindProperty("startPosition").vector3Value=spawn;ms.ApplyModifiedPropertiesWithoutUndo();}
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

  float basinBefore=source.GetInterpolatedHeight(1625/2500f,1175/2500f),basinAfter=data.GetInterpolatedHeight(1625/2500f,1175/2500f);
  if(maxMountainDelta>.001f||Mathf.Abs(basinAfter-basinBefore)>.001f)throw new Exception("Protected mountains/valley changed: mountain="+maxMountainDelta+", basin="+basinBefore+"->"+basinAfter);
  EditorUtility.SetDirty(data);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
  string result="Private coastline sculpt: original="+AssetDatabase.GetAssetPath(source)+" unchanged; new="+terrainPath+"; water coverage "+(oldWet*100f/(n*n)).ToString("F1")+"% -> "+(wet*100f/(n*n)).ToString("F1")+"%; changed height samples="+changed+"; mountain delta="+maxMountainDelta+"; valley "+basinBefore.ToString("F2")+"->"+basinAfter.ToString("F2")+"; foliage relocated="+relocated+"; chart updated.";
  File.WriteAllText("Docs/Verification/CoastReference-20261210.txt",result);return result;
 }
}
