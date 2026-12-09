using UnityEditor;
public static class ImportIslandEnvironment {
 public static string Main(){
  AssetDatabase.ImportPackage("/Users/mahinsak/Library/Unity/Asset Store-5.x/Nobiax Yughues/3D ModelsVegetationTrees/Yughues Free Palm Trees.unitypackage",false);
  AssetDatabase.ImportPackage("/Users/mahinsak/Library/Unity/Asset Store-5.x/Nobiax Yughues/3D ModelsVegetationPlants/Yughues Free Bushes.unitypackage",false);
  AssetDatabase.ImportPackage("/private/tmp/LastSignal-WaterWorks-Surface.unitypackage",false);
  return "Import requested: palms, bushes, WaterWorks surface. Legacy underwater feature archived.";
 }
}
