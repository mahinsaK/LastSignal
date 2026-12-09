using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
public static class RepairFreeIslands
{
 public static string Main()
 {
  const string root="Assets/Free Island Collection";
  var current=SceneManager.GetActiveScene();
  if(current.isDirty) throw new Exception("Active scene has unsaved edits. Preserve those before repairing the demo scenes.");
  Lightmapping.Cancel();
  AssetDatabase.Refresh();
  foreach(var guid in AssetDatabase.FindAssets("t:LightingSettings",new[]{root})) {
   var a=AssetDatabase.LoadAssetAtPath<LightingSettings>(AssetDatabase.GUIDToAssetPath(guid));
   if(a!=null) {a.realtimeGI=false; a.bakedGI=false; EditorUtility.SetDirty(a);}
  }
  string dir="Assets/_LastSignal/Materials";
  string mp=dir+"/FreeIsland_TerrainURP.mat";
  var shader=Shader.Find("Universal Render Pipeline/Terrain/Lit");
  if(shader==null || !shader.isSupported) throw new Exception("URP Terrain Lit shader is not available.");
  var mat=AssetDatabase.LoadAssetAtPath<Material>(mp);
  if(mat==null) {mat=new Material(shader); AssetDatabase.CreateAsset(mat,mp);}
  var report=new List<string>();
  for(int i=1;i<=5;i++) {
   string path=root+"/Scenes/Scene "+i+".unity";
   var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
   var settings=Lightmapping.lightingSettings;
   if(settings!=null) {settings.realtimeGI=false; settings.bakedGI=false;EditorUtility.SetDirty(settings);}
   Lightmapping.bakeOnSceneLoad=Lightmapping.BakeOnSceneLoadMode.Never;
   foreach(var go in scene.GetRootGameObjects()) foreach(var t in go.GetComponentsInChildren<Terrain>(true)) {
    t.materialTemplate=mat;
    t.drawInstanced=true;
    var d=t.terrainData;
    if(d==null || d.terrainLayers.Length==0) throw new Exception("Missing terrain data/layers: "+path);
    var bad=d.terrainLayers.Count(l=>l==null || l.diffuseTexture==null);
    if(bad>0) throw new Exception("Missing diffuse textures: "+path);
    EditorUtility.SetDirty(t); EditorUtility.SetDirty(d);
    report.Add("Scene "+i+": "+d.heightmapResolution+" heightmap, "+d.terrainLayers.Length+" valid layers, size "+d.size);
   }
   foreach(var go in scene.GetRootGameObjects()) foreach(var tr in go.GetComponentsInChildren<Transform>(true)) GameObjectUtility.RemoveMonoBehavioursWithMissingScript(tr.gameObject);
   EditorSceneManager.MarkSceneDirty(scene);
   EditorSceneManager.SaveScene(scene);
  }
  AssetDatabase.SaveAssets();
  var paths=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith(root+"/") || p.StartsWith("Assets/_TerrainAutoUpgrade/")).ToList();
  AssetDatabase.ForceReserializeAssets(paths,ForceReserializeAssetsOptions.ReserializeAssetsAndMetadata);
  AssetDatabase.SaveAssets();
  EditorSceneManager.OpenScene(root+"/Scenes/Scene 1.unity",OpenSceneMode.Single);
  return string.Join("\n",report)+"\nUpgraded imported assets; no baking; URP terrain material assigned. Scene 1 open.";
 }
}
