using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
public static class InspectRemy {
 public static string Main() {
  const string p="Assets/ThirdParty/Mixamo/Remy/Remy.fbx";
  AssetDatabase.Refresh();
  var importer=AssetImporter.GetAtPath(p) as ModelImporter;
  importer.animationType=ModelImporterAnimationType.Human;
  importer.avatarSetup=ModelImporterAvatarSetup.CreateFromThisModel;
  importer.SaveAndReimport();
  var go=AssetDatabase.LoadAssetAtPath<GameObject>(p);
  var avatar=AssetDatabase.LoadAllAssetsAtPath(p).OfType<Avatar>().FirstOrDefault();
  string texdir="Assets/ThirdParty/Mixamo/Remy/Textures";
  if(!AssetDatabase.IsValidFolder(texdir))AssetDatabase.CreateFolder("Assets/ThirdParty/Mixamo/Remy","Textures");
  var extracted=importer.ExtractTextures(texdir);AssetDatabase.Refresh();
  var rs=go.GetComponentsInChildren<SkinnedMeshRenderer>(true);
  return "Avatar valid="+avatar?.isValid+", humanoid="+avatar?.isHuman+", extractedTextures="+extracted+"\n"+string.Join("\n",rs.Select(r=>r.name+": vertices="+r.sharedMesh.vertexCount+", bones="+r.bones.Length+", bounds="+r.localBounds+", materials="+string.Join(",",r.sharedMaterials.Select(m=>m==null?"null":m.name+"/"+m.shader.name+"/texture="+m.mainTexture?.name))));
 }
}
