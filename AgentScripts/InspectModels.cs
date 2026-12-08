using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

// Read-only inspection of imported official models (run via `unity command script run`).
public static class InspectModels
{
    public static string Main()
    {
        var sb = new StringBuilder();
        foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/_LastSignal/Art/Official" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var imp = (ModelImporter)AssetImporter.GetAtPath(path);
            sb.AppendLine($"== {path} scale={imp.globalScale} useFileScale={imp.useFileScale} matImport={imp.materialImportMode} matLoc={imp.materialLocation}");
            long tris = 0, verts = 0;
            var b = new Bounds(); bool hb = false;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; if (m == null) continue;
                tris += m.triangles.Length / 3; verts += m.vertexCount;
                var wb = TransformBounds(mf.transform, m.bounds);
                if (!hb) { b = wb; hb = true; } else b.Encapsulate(wb);
                sb.AppendLine($"   mesh '{mf.name}' tris={m.triangles.Length / 3} verts={m.vertexCount} sub={m.subMeshCount} idx={m.indexFormat}");
            }
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                foreach (var mat in r.sharedMaterials)
                    sb.AppendLine($"   mat '{(mat ? mat.name : "null")}' shader={(mat ? mat.shader.name : "-")} tex={(mat && mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") ? mat.GetTexture("_BaseMap").name : (mat && mat.HasProperty("_MainTex") && mat.mainTexture ? mat.mainTexture.name : "none"))} col={(mat && mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor").ToString() : "")}");
            sb.AppendLine($"   TOTAL tris={tris} verts={verts} bounds center={b.center} size={b.size} rootRot={go.transform.localEulerAngles}");
            var embedded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Texture>().Select(t => t.name).ToArray();
            sb.AppendLine($"   embedded textures: {(embedded.Length == 0 ? "none" : string.Join(",", embedded))}");
        }
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_LastSignal/Art/Official" }))
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            long mem = UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t);
            sb.AppendLine($"tex {System.IO.Path.GetFileName(path)} {t.width}x{t.height} fmt={t.format} max={ti.maxTextureSize} type={ti.textureType} mem={mem / 1024}KB");
        }
        return sb.ToString();
    }

    static Bounds TransformBounds(Transform t, Bounds b)
    {
        var c = t.localToWorldMatrix.MultiplyPoint3x4(b.center);
        var e = b.extents; var m = t.localToWorldMatrix;
        var ext = new Vector3(
            Mathf.Abs(m.m00) * e.x + Mathf.Abs(m.m01) * e.y + Mathf.Abs(m.m02) * e.z,
            Mathf.Abs(m.m10) * e.x + Mathf.Abs(m.m11) * e.y + Mathf.Abs(m.m12) * e.z,
            Mathf.Abs(m.m20) * e.x + Mathf.Abs(m.m21) * e.y + Mathf.Abs(m.m22) * e.z);
        return new Bounds(c, ext * 2);
    }
}
