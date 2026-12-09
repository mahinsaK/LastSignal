using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
public static class UpdateJumpAssets {
 public static string Main() {
  const string dir="Assets/ThirdParty/Mixamo/Remy/Animations/";
  var old=dir+"Remy@Running Jump.fbx";var climb=dir+"Remy@Running Jump climb up.fbx";
  if(!File.Exists(climb)){var error=AssetDatabase.MoveAsset(old,climb);if(!string.IsNullOrEmpty(error))throw new Exception(error);}
  foreach(var name in new[]{"Remy@Jump.fbx","Remy@Running Jump.fbx","Remy@Jumping Down climb down.fbx"}){var src="/Users/mahinsak/Downloads/"+name;if(!File.Exists(src))src="/Users/mahinsak/Downloads/Remy Animations/"+name;File.Copy(src,dir+name,true);}
  AssetDatabase.Refresh();var avatar=AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/Mixamo/Remy/Remy.fbx").OfType<Avatar>().First();
  string report="";
  foreach(var name in new[]{"Remy@Jump.fbx","Remy@Running Jump.fbx","Remy@Jumping Down climb down.fbx","Remy@Running Jump climb up.fbx"}) {
   var path=dir+name;var mi=(ModelImporter)AssetImporter.GetAtPath(path);mi.animationType=ModelImporterAnimationType.Human;mi.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;mi.sourceAvatar=avatar;mi.importAnimation=true;mi.animationCompression=ModelImporterAnimationCompression.Off;
   var clips=mi.defaultClipAnimations;
   foreach(var c in clips){c.loopTime=false;c.lockRootPositionXZ=false;c.lockRootHeightY=false;c.lockRootRotation=true;c.keepOriginalOrientation=true;c.keepOriginalPositionXZ=false;c.heightFromFeet=!name.Contains("climb");c.keepOriginalPositionY=name.Contains("climb");}
   mi.clipAnimations=clips;mi.SaveAndReimport();
   var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
   if(!clip.isHumanMotion)throw new Exception("Not humanoid: "+name);
   report+=name+" | "+clip.length+"s | "+clip.frameRate+"fps | humanoid="+clip.isHumanMotion+"\n";
  }
  return report;
 }
}
