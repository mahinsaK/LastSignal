using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEditor;
public static class CheckRemyAnimations {
 [Serializable] public class ClipResult {public string file;public string clip;public float seconds;public float fps;public bool humanoid;public bool loop;public Vector3 averageSpeed;public int meshes;public float testedBoneRotationDegrees;}
 [Serializable] public class Result {public bool avatarValid;public ClipResult[] clips;}
 public static string Main() {
  const string root="Assets/ThirdParty/Mixamo/Remy";
  AssetDatabase.Refresh();
  var avatar=AssetDatabase.LoadAllAssetsAtPath(root+"/Remy.fbx").OfType<Avatar>().First();
  if(!avatar.isValid || !avatar.isHuman)throw new Exception("Invalid base avatar");
  var results=new List<ClipResult>();
  foreach(var guid in AssetDatabase.FindAssets("",new[]{root+"/Animations"})) {
   var path=AssetDatabase.GUIDToAssetPath(guid);if(!path.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase))continue;var mi=(ModelImporter)AssetImporter.GetAtPath(path);
   mi.animationType=ModelImporterAnimationType.Human;mi.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;mi.sourceAvatar=avatar;mi.importAnimation=true;
   mi.animationCompression=ModelImporterAnimationCompression.Off;
   var clips=mi.defaultClipAnimations;
   foreach(var c in clips) c.loopTime=path.Contains("Breathing Idle") || path.EndsWith("@Walking.fbx") || path.EndsWith("@Running.fbx") || path.EndsWith("@Running-2.fbx") || path.Contains("Injured Walking");
   mi.clipAnimations=clips;mi.SaveAndReimport();
   var assets=AssetDatabase.LoadAllAssetsAtPath(path);
   foreach(var clip in assets.OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__"))) {
    if(!clip.isHumanMotion || clip.length<=0)throw new Exception("Invalid animation: "+path);
    var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(root+"/Remy.fbx"));
    go.hideFlags=HideFlags.HideAndDontSave;
    var anim=go.GetComponent<Animator>();anim.avatar=avatar;anim.cullingMode=AnimatorCullingMode.AlwaysAnimate;
    var graph=PlayableGraph.Create("RemyClipCheck");graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
    float angle=0;
    try {
     var playable=AnimationClipPlayable.Create(graph,clip);var output=AnimationPlayableOutput.Create(graph,"Remy",anim);output.SetSourcePlayable(playable);graph.Play();graph.Evaluate(0);
     var bone=anim.GetBoneTransform(HumanBodyBones.LeftUpperLeg);var q=bone.localRotation;
     graph.Evaluate(Mathf.Min(.37f,clip.length*.35f));angle=Quaternion.Angle(q,bone.localRotation);
     foreach(var tr in go.GetComponentsInChildren<Transform>())if(float.IsNaN(tr.position.x)||float.IsInfinity(tr.position.y))throw new Exception("Nonfinite pose "+path);
    } finally {graph.Destroy();UnityEngine.Object.DestroyImmediate(go);}
    results.Add(new ClipResult {file=path.Split('/').Last(),clip=clip.name,seconds=clip.length,fps=clip.frameRate,humanoid=clip.isHumanMotion,loop=clip.isLooping,averageSpeed=clip.averageSpeed,meshes=assets.OfType<Mesh>().Count(),testedBoneRotationDegrees=angle});
   }
  }
  AssetDatabase.SaveAssets();
  if(results.Count!=15) throw new Exception("Expected 15 clips, found "+results.Count);
  return "Validated "+results.Count+" clips against Remy avatar\n"+string.Join("\n",results.Select(r=>r.file+" | "+r.seconds.ToString("F2")+"s | "+r.fps+"fps | humanoid="+r.humanoid+" | loop="+r.loop+" | avgSpeed="+r.averageSpeed+" | meshes="+r.meshes+" | legPoseChange="+r.testedBoneRotationDegrees.ToString("F1")));
 }
}
