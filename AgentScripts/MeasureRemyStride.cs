using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEditor;
public static class MeasureRemyStride {
 public static string Main(){string result="";var actual=UnityEngine.Object.FindAnyObjectByType<LastSignal.RemyLocomotion>();
 foreach(var file in new[]{"Walking","Running"}) {
  var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/ThirdParty/Mixamo/Remy/Remy.fbx"));go.hideFlags=HideFlags.HideAndDontSave;go.transform.position=Vector3.zero;go.transform.localScale=actual.transform.localScale;
  var a=go.GetComponent<Animator>();a.applyRootMotion=true;a.cullingMode=AnimatorCullingMode.AlwaysAnimate;
  var c=AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/Mixamo/Remy/Animations/Remy@"+file+".fbx").OfType<AnimationClip>().First(x=>!x.name.StartsWith("__preview__"));
  var graph=PlayableGraph.Create();graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var cp=AnimationClipPlayable.Create(graph,c);var output=AnimationPlayableOutput.Create(graph,"measure",a);output.SetSourcePlayable(cp);graph.Play();graph.Evaluate(0);var start=go.transform.position;
  for(int i=0;i<60;i++)graph.Evaluate(1f/60);
  result+=file+" root travel at actual scale="+(go.transform.position-start).magnitude+"m/s; clip speed="+c.averageSpeed+"\n";
  graph.Destroy();UnityEngine.Object.DestroyImmediate(go);
 }return result;}
}
