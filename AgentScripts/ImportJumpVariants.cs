using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
public static class ImportJumpVariants {
 public static string Main(){
  const string dir="Assets/ThirdParty/Mixamo/Remy/Animations/";
  var avatar=AssetDatabase.LoadAllAssetsAtPath("Assets/ThirdParty/Mixamo/Remy/Remy.fbx").OfType<Avatar>().First();
  string result="";
  foreach(var name in new[]{"Idle Jump","Walking Jump"}){
   string path=dir+"Remy@"+name+".fbx";File.Copy("/Users/mahinsak/Downloads/Remy Animations/Jumping/Remy@"+name+".fbx",path,true);AssetDatabase.ImportAsset(path);
   var mi=(ModelImporter)AssetImporter.GetAtPath(path);mi.animationType=ModelImporterAnimationType.Human;mi.avatarSetup=ModelImporterAvatarSetup.CopyFromOther;mi.sourceAvatar=avatar;mi.importAnimation=true;mi.animationCompression=ModelImporterAnimationCompression.Off;
   var clips=mi.defaultClipAnimations;foreach(var c in clips){c.loopTime=false;c.lockRootPositionXZ=false;c.keepOriginalPositionXZ=false;c.lockRootHeightY=false;c.heightFromFeet=true;c.keepOriginalPositionY=false;c.lockRootRotation=true;c.keepOriginalOrientation=true;}
   mi.clipAnimations=clips;mi.SaveAndReimport();
   var clip=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));if(!clip.isHumanMotion)throw new Exception("Invalid humanoid clip: "+name);result+=name+": "+clip.length+"s, "+clip.frameRate+" FPS\n";
  }return result+"Existing running-jump file was not overwritten.";
 }
}
