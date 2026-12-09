using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
public static class PrepareEnvironmentAssets {
 public static string Main(){
  AssetDatabase.Refresh();int count=0;
  foreach(var folder in new[]{"Assets/Yughues Free Palm Trees/Materials","Assets/YughuesFreeBushes2018/Materials"})foreach(var guid in AssetDatabase.FindAssets("t:Material",new[]{folder})){
   var m=AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));var tex=m.GetTexture("_MainTex");var bump=m.GetTexture("_BumpMap");var color=m.HasProperty("_Color")?m.GetColor("_Color"):Color.white;float cutoff=m.HasProperty("_Cutoff")?m.GetFloat("_Cutoff"):.4f;
   bool leaves=!m.name.ToLower().Contains("trunk");m.shader=Shader.Find("Universal Render Pipeline/Lit");m.SetTexture("_BaseMap",tex);m.SetColor("_BaseColor",color);m.SetTexture("_BumpMap",bump);m.SetFloat("_Smoothness",.12f);m.SetFloat("_Metallic",0);m.SetFloat("_Surface",0);m.SetFloat("_AlphaClip",leaves?1:0);m.SetFloat("_Cutoff",cutoff);m.SetFloat("_Cull",leaves?0:2);m.enableInstancing=true;
   if(leaves){m.EnableKeyword("_ALPHATEST_ON");m.SetOverrideTag("RenderType","TransparentCutout");m.renderQueue=2450;}
   else {m.DisableKeyword("_ALPHATEST_ON");m.renderQueue=2000;}
   if(bump!=null)m.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(m);count++;
  }
  var prefab=PrefabUtility.LoadPrefabContents("Assets/WaterWorks/Water_Plane.prefab");GameObjectUtility.RemoveMonoBehavioursWithMissingScript(prefab);PrefabUtility.SaveAsPrefabAsset(prefab,"Assets/WaterWorks/Water_Plane.prefab");PrefabUtility.UnloadPrefabContents(prefab);
  AssetDatabase.SaveAssets();
  var paths=AssetDatabase.GetAllAssetPaths().Where(p=>p.StartsWith("Assets/Yughues Free Palm Trees/")||p.StartsWith("Assets/YughuesFreeBushes2018/")).ToList();AssetDatabase.ForceReserializeAssets(paths,ForceReserializeAssetsOptions.ReserializeAssetsAndMetadata);
  var water=AssetDatabase.LoadAssetAtPath<Material>("Assets/WaterWorks/Materials/SSR_Water_Bright.mat");
  string result="Converted "+count+" foliage materials; WaterWorks surface shader="+water.shader.name+", supported="+water.shader.isSupported+", errors="+ShaderUtil.GetShaderMessages(water.shader).Count(x=>x.severity==UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error)+"\n";
  foreach(var g in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Yughues Free Palm Trees/Prefabs","Assets/YughuesFreeBushes2018/Prefabs"})){var p=AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));var rs=p.GetComponentsInChildren<Renderer>();var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);result+=p.name+" "+b.size+"\n";}
  return result;
 }
}
