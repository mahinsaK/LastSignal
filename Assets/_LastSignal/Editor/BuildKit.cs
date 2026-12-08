using System;
using UnityEditor;
using UnityEngine;

namespace LastSignal.EditorTools
{
    /// <summary>Small helpers for the explicit setup tool: assets, primitives, labels and serialized-field wiring.</summary>
    internal static class BuildKit
    {
        public const string Root = "Assets/_LastSignal";
        public const int IgnoreRaycastLayer = 2;

        static Font font;
        public static Font Font => font != null ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // ------------------------------------------------------------ assets

        public static T LoadOrCreate<T>(string path, Func<T> create) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            EnsureFolder(System.IO.Path.GetDirectoryName(path).Replace('\\', '/'));
            var asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            var parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
        }

        static Shader lit;
        static Shader Lit => lit != null ? lit : lit = Shader.Find("Universal Render Pipeline/Lit");

        /// <summary>Creates a URP Lit material if it does not exist. Existing materials are left untouched (hand edits win).</summary>
        public static Material Mat(string name, Color color, float smoothness = 0.15f, Texture baseMap = null, Texture normal = null,
            Texture occlusion = null, Color? emission = null, float metallic = 0f)
        {
            return LoadOrCreate($"{Root}/Materials/{name}.mat", () =>
            {
                var m = new Material(Lit) { name = name };
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Smoothness", smoothness);
                m.SetFloat("_Metallic", metallic);
                if (baseMap != null) m.SetTexture("_BaseMap", baseMap);
                if (normal != null)
                {
                    m.SetTexture("_BumpMap", normal);
                    m.EnableKeyword("_NORMALMAP");
                }
                if (occlusion != null)
                {
                    m.SetTexture("_OcclusionMap", occlusion);
                    m.EnableKeyword("_OCCLUSIONMAP");
                }
                if (emission.HasValue)
                {
                    m.SetColor("_EmissionColor", emission.Value);
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                if (color.a < 1f)
                {
                    m.SetFloat("_Surface", 1f);
                    m.SetFloat("_Blend", 0f);
                    m.SetOverrideTag("RenderType", "Transparent");
                    m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    m.SetFloat("_ZWrite", 0f);
                    m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                }
                return m;
            });
        }

        public static Material ParticleMat(string name, Color color)
        {
            return LoadOrCreate($"{Root}/Materials/{name}.mat", () =>
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")) { name = name };
                m.SetColor("_BaseColor", color);
                m.SetFloat("_Surface", 1f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                return m;
            });
        }

        // ------------------------------------------------------------ scene objects

        public static GameObject Group(string name, Transform parent = null, Vector3 position = default)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            return go;
        }

        public static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material,
            bool collider = true, Vector3 euler = default, bool isStatic = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = scale;
            if (material != null) go.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        public static GameObject Box(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool collider = true, Vector3 euler = default) =>
            Prim(PrimitiveType.Cube, name, parent, position, size, material, collider, euler);

        /// <summary>Collision-only box (no renderer).</summary>
        public static BoxCollider Blocker(string name, Transform parent, Vector3 position, Vector3 size, Vector3 euler = default)
        {
            var go = Group(name, parent, position);
            go.transform.localRotation = Quaternion.Euler(euler);
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        public static T Trigger<T>(string name, Transform parent, Vector3 position, Vector3 size) where T : Component
        {
            var go = Group(name, parent, position);
            go.layer = IgnoreRaycastLayer;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            return go.AddComponent<T>();
        }

        public static TextMesh Label(string name, Transform parent, Vector3 position, string text, float height = 0.12f,
            Color? color = null, Vector3 euler = default, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var go = Group(name, parent, position);
            go.transform.localRotation = Quaternion.Euler(euler);
            var mesh = go.AddComponent<TextMesh>();
            mesh.font = Font;
            mesh.fontSize = 64;
            mesh.characterSize = height / 10f;
            mesh.anchor = anchor;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color ?? Color.white;
            mesh.text = text;
            go.GetComponent<MeshRenderer>().sharedMaterial = Font.material;
            return mesh;
        }

        public static GameObject Model(string assetPath, string name, Transform parent, Vector3 position, Vector3 euler, float uniformScale, Material overrideMaterial = null)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (asset == null) throw new InvalidOperationException($"Missing model {assetPath}. Re-import the official assets (see Docs/ASSETS.md).");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.name = name;
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = Vector3.one * uniformScale;
            if (overrideMaterial != null)
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    for (var i = 0; i < mats.Length; i++) mats[i] = overrideMaterial;
                    r.sharedMaterials = mats;
                }
            return go;
        }

        public static Bounds RendererBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>();
            var b = renderers.Length > 0 ? renderers[0].bounds : new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }

        // ------------------------------------------------------------ serialized wiring

        public static void Wire(UnityEngine.Object target, Action<SerializedObject> edit)
        {
            var so = new SerializedObject(target);
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static SerializedProperty P(this SerializedObject so, string path)
        {
            var p = so.FindProperty(path);
            if (p == null) throw new ArgumentException($"{so.targetObject.GetType().Name} has no serialized field '{path}'.");
            return p;
        }

        public static void Ref(this SerializedObject so, string path, UnityEngine.Object value) => so.P(path).objectReferenceValue = value;
        public static void Str(this SerializedObject so, string path, string value) => so.P(path).stringValue = value;
        public static void Num(this SerializedObject so, string path, float value) => so.P(path).floatValue = value;
        public static void Int(this SerializedObject so, string path, int value) => so.P(path).intValue = value;
        public static void Bool(this SerializedObject so, string path, bool value) => so.P(path).boolValue = value;

        public static void Refs(this SerializedObject so, string path, params UnityEngine.Object[] values)
        {
            var p = so.P(path);
            p.arraySize = values.Length;
            for (var i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        public static void Grants(this SerializedObject so, string path, params (ItemDefinition item, int count)[] grants)
        {
            var p = so.P(path);
            p.arraySize = grants.Length;
            for (var i = 0; i < grants.Length; i++)
            {
                var e = p.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("item").objectReferenceValue = grants[i].item;
                e.FindPropertyRelative("count").intValue = grants[i].count;
            }
        }
    }
}
