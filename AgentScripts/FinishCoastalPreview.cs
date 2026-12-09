using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class FinishCoastalPreview {
 public static string Main(){
  if(EditorApplication.isPlaying||GameObject.Find("Foreground foliage groups")!=null)throw new Exception("Stop Play; run foreground setup only once.");
  var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(!scene.path.EndsWith("Scene5_CoastalPreview.unity"))throw new Exception("Coastal preview required");
  var t=UnityEngine.Object.FindAnyObjectByType<Terrain>();var root=new GameObject("Foreground foliage groups");root.transform.SetParent(GameObject.Find("Coastal asset preview — WaterWorks + Yughues").transform);
  var palm=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Yughues Free Palm Trees/Prefabs/PalmTreeSingleStraightTwoSided.prefab");var bent=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Yughues Free Palm Trees/Prefabs/PalmTreeSingleBendedTwoSided.prefab");
  var bushes=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/YughuesFreeBushes2018/Prefabs"}).Select(g=>AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g))).ToArray();var rng=new System.Random(523);
  int pc=0,bc=0;
  foreach(var center in new[]{new Vector2(2010,2166),new Vector2(2020,2210)}){
   foreach(var offset in new[]{new Vector2(-6,-4),new Vector2(4,2),new Vector2(-10,8),new Vector2(10,-8)}){
    var p=center+offset;var go=(GameObject)PrefabUtility.InstantiatePrefab(pc%2==0?palm:bent);go.transform.SetParent(root.transform);go.transform.position=new Vector3(p.x,t.SampleHeight(new Vector3(p.x,0,p.y))-.04f,p.y);go.transform.localScale=Vector3.one*(.65f+(float)rng.NextDouble()*.22f);go.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);
    foreach(var m in go.GetComponentsInChildren<MeshFilter>())if(m.name.ToLower().Contains("trunk")){var c=m.gameObject.AddComponent<MeshCollider>();c.sharedMesh=m.sharedMesh;}pc++;
   }
   for(int i=0;i<32;i++){
    float x=center.x+(float)(rng.NextDouble()-.5)*28,z=center.y+(float)(rng.NextDouble()-.5)*22;float h=t.SampleHeight(new Vector3(x,0,z));if(h<35.25f)continue;
    var go=(GameObject)PrefabUtility.InstantiatePrefab(bushes[rng.Next(bushes.Length)]);go.transform.SetParent(root.transform);go.transform.position=new Vector3(x,h-.03f,z);go.transform.localScale=Vector3.one*(1+(float)rng.NextDouble()*.5f);go.transform.rotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);bc++;
   }
  }
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);return "Added foreground groups: "+pc+" palms, "+bc+" bushes. Total palms=45.";
 }
}
