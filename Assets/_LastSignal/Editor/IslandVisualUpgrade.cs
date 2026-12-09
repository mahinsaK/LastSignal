using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace LastSignal.EditorTools
{
    /// <summary>Explicit additive art pass. Keeps the authored gameplay layout, IDs, collision and progression.</summary>
    public static class IslandVisualUpgrade
    {
        const string Root = "Assets/_LastSignal";
        static readonly string Art = Root + "/Art/SurvivorIsland";
        static Material bark, leaf, fern, stone, warmStone, sand, path, foam, skin, jacket, trousers, boots, hair, pack;
        static Mesh rockMesh, frondMesh, trunkMesh;

        [MenuItem("Last Signal/Visuals/Apply third-person and island pass")]
        public static void ApplyMenu() => Debug.Log(Apply());

        public static string Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before applying the art pass.");
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.name != "Island") throw new InvalidOperationException("Open the Island scene first.");
            if (scene.isDirty) throw new InvalidOperationException("Save your current scene edits before applying this pass.");
            if (GameObject.Find("_IslandArt") != null) return "Island art already applied; existing authored objects kept.";
            BuildKit.EnsureFolder(Root + "/Scenes/Backups");
            AssetDatabase.CopyAsset(scene.path, Root + "/Scenes/Backups/Island_before_thirdperson_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".unity");
            ApplyToOpenScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return "Saved third-person survivor, collision-aware camera, tropical island art and compact HUD. Gameplay objects retained.";
        }

        // Also called by the explicit foundation generator, so future rebuilds keep the new perspective.
        public static void ApplyToOpenScene()
        {
            if (GameObject.Find("_IslandArt") != null) return;
            BuildKit.EnsureFolder(Art);
            Materials(); Meshes();
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player == null) throw new InvalidOperationException("No PlayerController in scene.");
            Character(player);
            EnvironmentArt();
            ConsolidateDecorations();
            Presentation();
        }

        static Material Mat(string name, Color color, float smooth = 0.12f) => BuildKit.Mat("Island_" + name, color, smooth);
        static void Materials()
        {
            bark = Mat("PalmBark", new Color(.32f,.23f,.14f));
            leaf = Mat("PalmGreen", new Color(.16f,.35f,.20f));
            fern = Mat("FernGreen", new Color(.28f,.45f,.20f));
            stone = Mat("Basalt", new Color(.26f,.32f,.31f));
            warmStone = Mat("WeatheredRock", new Color(.42f,.46f,.37f));
            sand = Mat("WarmSand", new Color(.75f,.63f,.43f));
            path = Mat("Trail", new Color(.48f,.41f,.27f));
            foam = Mat("SurfFoam", new Color(.7f,.87f,.81f));
            skin = Mat("Skin", new Color(.61f,.38f,.24f));
            jacket = Mat("OchreJacket", new Color(.79f,.32f,.12f));
            trousers = Mat("Trousers", new Color(.12f,.20f,.24f));
            boots = Mat("Boots", new Color(.09f,.10f,.095f));
            hair = Mat("Hair", new Color(.07f,.055f,.04f));
            pack = Mat("CanvasPack", new Color(.28f,.36f,.25f));
        }
        static Mesh SaveMesh(string name, List<Vector3> vertices, List<int> triangles)
        {
            var assetPath = Art + "/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (mesh != null) return mesh;
            mesh = new Mesh {name=name};
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, assetPath); return mesh;
        }
        static void Meshes()
        {
            // Irregular rings create faceted rock faces instead of smooth spheres.
            var v = new List<Vector3>(); var t = new List<int>();
            for (int row=0;row<4;row++) for(int i=0;i<9;i++)
            {
                float a=i*Mathf.PI*2/9; float radius=(row==0?.8f:row==3?.38f:1f)*(1f+.12f*Mathf.Sin(i*9.3f+row*3.7f));
                v.Add(new Vector3(Mathf.Cos(a)*radius, row/3f, Mathf.Sin(a)*radius));
            }
            for(int row=0;row<3;row++) for(int i=0;i<9;i++)
            { int a=row*9+i,b=row*9+(i+1)%9,c=(row+1)*9+i,d=(row+1)*9+(i+1)%9;
                t.AddRange(new[]{a,c,b,b,c,d}); }
            v.Add(new Vector3(0,1.08f,0));
            for(int i=0;i<9;i++)t.AddRange(new[]{27+i,36,27+(i+1)%9});
            // Duplicate face vertices for an intentional flat-shaded art style.
            var flat=new List<Vector3>();var ft=new List<int>();
            foreach(int index in t){ft.Add(flat.Count);flat.Add(v[index]);}
            rockMesh=SaveMesh("FacetedBasalt",flat,ft);
            v.Clear();t.Clear();
            for(int i=0;i<=6;i++)
            {
                float f=i/6f;float width=Mathf.Sin(f*Mathf.PI)*.36f;
                float y=Mathf.Sin(f*Mathf.PI)*.32f-f*f*.65f;
                v.Add(new Vector3(-width,y,f*3f));v.Add(new Vector3(width,y,f*3f));
            }
            for(int i=0;i<6;i++){int a=i*2;t.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3,a+1,a+2,a,a+3,a+2,a+1});}
            flat.Clear();ft.Clear();foreach(int index in t){ft.Add(flat.Count);flat.Add(v[index]);}
            frondMesh=SaveMesh("PalmFrondLit",flat,ft);
            v.Clear();t.Clear();
            for(int row=0;row<=6;row++)for(int i=0;i<7;i++)
            {
                float f=row/6f,a=i*Mathf.PI*2/7; float radius=Mathf.Lerp(.27f,.12f,f);
                v.Add(new Vector3(Mathf.Cos(a)*radius+f*f*.55f,f*6f,Mathf.Sin(a)*radius));
            }
            for(int row=0;row<6;row++)for(int i=0;i<7;i++)
            {int a=row*7+i,b=row*7+(i+1)%7,c=a+7,d=b+7;t.AddRange(new[]{a,c,b,b,c,d});}
            trunkMesh=SaveMesh("CurvedPalmTrunk",v,t);
        }
        static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material material, Vector3 pos, Vector3 scale, Vector3 angles=default)
        {
            var go=BuildKit.Group(name,parent,pos);go.transform.localScale=scale;go.transform.localRotation=Quaternion.Euler(angles);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic|StaticEditorFlags.OccludeeStatic);
            return go;
        }
        static Transform Piece(string name,Transform parent,Vector3 pos,Vector3 scale,Material mat,PrimitiveType type=PrimitiveType.Capsule)
        {
            return BuildKit.Prim(type,name,parent,pos,scale,mat,collider:false,isStatic:false).transform;
        }
        static void Character(PlayerController player)
        {
            var pivot=player.CameraPivot;
            var cam=pivot.GetComponent<Camera>();
            if(cam==null)cam=pivot.GetComponentInChildren<Camera>();
            // Preserve the existing camera component and all references to its transform.
            var orbit=BuildKit.Group("OrbitPivot",player.transform,new Vector3(0,1.5f,0)).transform;
            orbit.rotation=Quaternion.Euler(12,player.transform.eulerAngles.y,0);
            cam.transform.SetParent(orbit,false);cam.transform.localPosition=new Vector3(.45f,.15f,-4f);cam.transform.localRotation=Quaternion.identity;
            cam.fieldOfView=60;cam.nearClipPlane=.08f;
            var follow=orbit.gameObject.AddComponent<ThirdPersonCamera>();
            BuildKit.Wire(follow,so=>{so.Ref("followTarget",player.transform);so.Ref("view",cam);});
            BuildKit.Wire(player,so=>so.Ref("cameraPivot",orbit));
            BuildKit.Wire(player.GetComponent<Interactor>(),so=>so.Ref("viewOrigin",cam.transform));
            var visual=BuildKit.Group("Survivor",player.transform).transform;
            var torso=BuildKit.Group("Body",visual,new Vector3(0,.95f,0)).transform;
            Piece("Jacket",torso,new Vector3(0,.29f,0),new Vector3(.46f,.37f,.28f),jacket);
            Piece("Hem",torso,new Vector3(0,.02f,0),new Vector3(.38f,.14f,.24f),trousers);
            Piece("Collar",torso,new Vector3(0,.58f,0),new Vector3(.23f,.1f,.22f),boots);
            Piece("Head",torso,new Vector3(0,.72f,.015f),new Vector3(.25f,.30f,.25f),skin,PrimitiveType.Sphere);
            Piece("Hair",torso,new Vector3(0,.82f,-.015f),new Vector3(.26f,.16f,.25f),hair,PrimitiveType.Sphere);
            Piece("Nose",torso,new Vector3(0,.71f,.14f),new Vector3(.055f,.06f,.065f),skin,PrimitiveType.Sphere);
            for(int i=-1;i<=1;i+=2)Piece("Eye",torso,new Vector3(i*.065f,.75f,.128f),new Vector3(.025f,.025f,.018f),boots,PrimitiveType.Sphere);
            Piece("Backpack",torso,new Vector3(0,.28f,-.235f),new Vector3(.34f,.46f,.20f),pack,PrimitiveType.Cube);
            for(int i=-1;i<=1;i+=2)Piece("PackStrap",torso,new Vector3(i*.15f,.30f,.145f),new Vector3(.055f,.46f,.035f),pack,PrimitiveType.Cube);
            Piece("Belt",torso,new Vector3(0,.02f,0),new Vector3(.40f,.06f,.28f),boots,PrimitiveType.Cube);
            var arms=new Transform[2];var legs=new Transform[2];var knees=new Transform[2];
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                var arm=BuildKit.Group(i==0?"LeftShoulder":"RightShoulder",torso,new Vector3(side*.30f,.49f,0)).transform;arms[i]=arm;
                Piece("Sleeve",arm,new Vector3(0,-.16f,0),new Vector3(.15f,.18f,.16f),jacket);
                Piece("Shoulder",arm,new Vector3(0,-.025f,0),new Vector3(.21f,.23f,.22f),jacket,PrimitiveType.Sphere);
                Piece("Forearm",arm,new Vector3(0,-.41f,.02f),new Vector3(.105f,.13f,.11f),skin);
                Piece("Hand",arm,new Vector3(0,-.55f,.025f),new Vector3(.11f,.12f,.10f),skin,PrimitiveType.Sphere);
                var leg=BuildKit.Group(i==0?"LeftHip":"RightHip",visual,new Vector3(side*.125f,.96f,0)).transform;legs[i]=leg;
                Piece("Thigh",leg,new Vector3(0,-.22f,0),new Vector3(.18f,.23f,.19f),trousers);
                var knee=BuildKit.Group("Knee",leg,new Vector3(0,-.43f,0)).transform;knees[i]=knee;
                Piece("Shin",knee,new Vector3(0,-.19f,0),new Vector3(.14f,.19f,.15f),trousers);
                Piece("Boot",knee,new Vector3(0,-.40f,.055f),new Vector3(.18f,.16f,.30f),boots,PrimitiveType.Cube);
            }
            var motion=visual.gameObject.AddComponent<SurvivorVisual>();
            BuildKit.Wire(motion,so=>{so.Ref("player",player);so.Ref("torso",torso);so.Ref("leftArm",arms[0]);so.Ref("rightArm",arms[1]);so.Ref("leftLeg",legs[0]);so.Ref("rightLeg",legs[1]);so.Ref("leftKnee",knees[0]);so.Ref("rightKnee",knees[1]);});
            // The model hierarchy is inspectable and replaceable independently of the controller.
            BuildKit.EnsureFolder(Root+"/Prefabs/Player");
            PrefabUtility.SaveAsPrefabAssetAndConnect(visual.gameObject,Root+"/Prefabs/Player/Survivor.prefab",InteractionMode.AutomatedAction);
            // Do not serialize a prefab reference back to its containing scene player.
        }
        static bool PlantAllowed(Vector3 p)
        {
            if(p.z>-10&&p.z<10)return false;
            if(Mathf.Abs(p.x)<7)return false;
            if(p.z < -47)return false;
            if(p.x>-13&&p.x<10&&p.z>-45&&p.z< -23)return false;
            if(p.x> -20&&p.x< -10&&p.z> -34&&p.z< -24)return false;
            if(p.x> -14&&p.x< -4&&p.z>8&&p.z<16)return false;
            if(p.z>17&&p.z<25)return false;
            if(p.x> -43&&p.x< -25&&p.z>7&&p.z<33)return false;
            if(p.x>11&&p.x<21&&p.z>13&&p.z<33)return false;
            if(p.z>32&&p.x> -10&&p.x<17)return false;
            return true;
        }
        static float Rand(System.Random rng,float min,float max)=>(float)rng.NextDouble()*(max-min)+min;
        static void EnvironmentArt()
        {
            var old=GameObject.Find("_Level/Scenery_Placeholder");if(old!=null)Object.DestroyImmediate(old);
            var art=BuildKit.Group("_IslandArt").transform;
            var palms=BuildKit.Group("CoastalPalms",art).transform;
            var random=new System.Random(927);
            for(int i=0;i<105;i++)
            {
                var p=new Vector3(Rand(random,-42,42),0,Rand(random,-48,68));if(!PlantAllowed(p))continue;
                Palm(palms,p,Rand(random,.72f,1.35f),Rand(random,0,360));
            }
            // Beach silhouettes stay clear of the spawn and interaction route.
            Palm(palms,new Vector3(-19,0,-58),1.35f,70);Palm(palms,new Vector3(21,0,-55),1.1f,240);
            var undergrowth=BuildKit.Group("Undergrowth",art).transform;
            for(int i=0;i<160;i++)
            {
                var p=new Vector3(Rand(random,-42,42),.02f,Rand(random,-46,68));if(!PlantAllowed(p))continue;
                var bush=BuildKit.Group("Fern",undergrowth,p).transform;bush.rotation=Quaternion.Euler(0,Rand(random,0,360),0);
                for(int f=0;f<5;f++)MeshObject("Frond",bush,frondMesh,fern,Vector3.zero,Vector3.one*Rand(random,.16f,.29f),new Vector3(-20,f*72,0));
            }
            var rocks=BuildKit.Group("RockyHeadlands",art).transform;
            // Retain collision boundaries but replace the visible rectangular walls with overlapping outcrops.
            foreach(var name in new[]{"CliffWest","CliffEast","CliffNorth"})
            {var go=GameObject.Find("_Level/Terrain/"+name);if(go!=null)go.GetComponent<Renderer>().enabled=false;}
            for(int side=-1;side<=1;side+=2)for(int i=0;i<18;i++)
            {
                float z=-66+i*8;float h=Rand(random,8,17);
                MeshObject("BasaltHeadland",rocks,rockMesh,i%3==0?warmStone:stone,new Vector3(side*Rand(random,49,55),-1,z),new Vector3(Rand(random,8,13),h,Rand(random,7,12)),new Vector3(0,Rand(random,0,360),0));
            }
            for(int i=0;i<10;i++)MeshObject("NorthRidge",rocks,rockMesh,stone,new Vector3(-50+i*11,-1,80),new Vector3(12,Rand(random,12,23),13),new Vector3(0,i*39,0));
            for(int i=0;i<28;i++)
            {
                var p=new Vector3(Rand(random,-42,42),-.1f,Rand(random,-60,68));if(!PlantAllowed(p)&&p.z> -48)continue;
                if(Mathf.Abs(p.x)<9)continue;
                MeshObject("Outcrop",rocks,rockMesh,warmStone,p,new Vector3(Rand(random,.8f,2.8f),Rand(random,.6f,2),Rand(random,1,2.8f)),new Vector3(0,Rand(random,0,360),0));
            }
            var terrain=GameObject.Find("_Level/Terrain");
            foreach(var renderer in terrain.GetComponentsInChildren<Renderer>())
            {
                if(renderer.name=="CampGround"||renderer.name=="NorthGround") renderer.sharedMaterial=Mat("ForestFloor",new Color(.28f,.34f,.21f));
                if(renderer.name=="BeachSand")renderer.sharedMaterial=sand;
            }
            Trail(art,"CampTrail",-59,-10,0,3.1f,path);
            Trail(art,"NorthTrail",8,17,0,2.6f,path);
            Trail(art,"StationTrail",26,58,0,3.3f,path);
            // Layered surf and a curved wet-sand edge across the beach.
            Trail(art,"Shoreline",-71,-68,0,45,foam,true);
            var ocean=GameObject.Find("_Level/Terrain/Ocean");
            if(ocean!=null){ocean.transform.localScale=new Vector3(70,1,40);ocean.transform.localPosition=new Vector3(0,-.25f,-170);
                var shader=Shader.Find("LastSignal/CoastalWater");if(shader!=null){var mat=AssetDatabase.LoadAssetAtPath<Material>(Art+"/CoastalWater.mat");if(mat==null){mat=new Material(shader);AssetDatabase.CreateAsset(mat,Art+"/CoastalWater.mat");}ocean.GetComponent<Renderer>().sharedMaterial=mat;}}
            var sun=GameObject.Find("_Level/Sun").GetComponent<Light>();sun.transform.rotation=Quaternion.Euler(24,-52,0);sun.color=new Color(1,.81f,.57f);sun.intensity=1.5f;
            RenderSettings.ambientSkyColor=new Color(.49f,.65f,.70f);RenderSettings.ambientEquatorColor=new Color(.38f,.45f,.35f);RenderSettings.ambientGroundColor=new Color(.19f,.22f,.20f);
            RenderSettings.fogColor=new Color(.54f,.72f,.73f);RenderSettings.fogStartDistance=45;RenderSettings.fogEndDistance=190;
            var skyShader=Shader.Find("Skybox/Procedural");
            if(skyShader!=null){var sky=BuildKit.LoadOrCreate(Art+"/CoastalSky.mat",()=>new Material(skyShader));sky.SetColor("_SkyTint",new Color(.48f,.60f,.65f));sky.SetColor("_GroundColor",new Color(.33f,.39f,.35f));sky.SetFloat("_AtmosphereThickness",1.15f);sky.SetFloat("_Exposure",1.1f);RenderSettings.skybox=sky;}
            // Replace the camp's solid cube table with visible legs, leaving every clue in its authored position.
            var table=GameObject.Find("_Level/Area1_BeachCamp/Table");
            if(table!=null){table.transform.localPosition=new Vector3(0,.82f,-34);table.transform.localScale=new Vector3(1.8f,.16f,.9f);
                for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2)BuildKit.Box("TableLeg",table.transform.parent,new Vector3(i*.73f,.4f,-34+j*.30f),new Vector3(.11f,.8f,.11f),bark);}
            // Existing tent colliders stay; canvas panels make the shelter readable as an abandoned field camp.
            var roof=GameObject.Find("_Level/Area1_BeachCamp/TentRoof");
            if(roof!=null){roof.transform.localScale=new Vector3(4.7f,.16f,3.7f);roof.transform.localPosition=new Vector3(-7,2.5f,-31);roof.transform.localRotation=Quaternion.Euler(0,0,10);}
            foreach(var label in Object.FindObjectsByType<TextMesh>(FindObjectsInactive.Include))
                if(label.GetComponent<Billboard>()!=null)label.characterSize*=1.65f;
        }
        static void Palm(Transform parent,Vector3 position,float scale,float yaw)
        {
            var tree=BuildKit.Group("CoconutPalm",parent,position).transform;tree.localScale=Vector3.one*scale;tree.rotation=Quaternion.Euler(0,yaw,0);
            MeshObject("Trunk",tree,trunkMesh,bark,Vector3.zero,Vector3.one);
            for(int f=0;f<9;f++)MeshObject("Frond",tree,frondMesh,f%3==0?fern:leaf,new Vector3(.55f,6,0),new Vector3(1,1,1+(f%3)*.13f),new Vector3(f%2==0?-7:12,f*40,0));
        }
        static void Trail(Transform parent,string name,float z0,float z1,float x,float width,Material mat,bool shoreline=false)
        {
            var v=new List<Vector3>();var t=new List<int>();
            int steps=shoreline?32:20;
            for(int i=0;i<=steps;i++)
            {
                float f=i/(float)steps,z=Mathf.Lerp(z0,z1,f);
                if(shoreline){float xx=Mathf.Lerp(-width,width,f);float edge=Mathf.Sin(f*10)*.5f+Mathf.Sin(f*23)*.18f;v.Add(new Vector3(xx,.012f,z0+edge));v.Add(new Vector3(xx,.014f,z1+edge));}
                else{float centre=x+Mathf.Sin(f*5)*.6f,w=width+Mathf.Sin(i*3.4f)*.2f;v.Add(new Vector3(centre-w,.015f,z));v.Add(new Vector3(centre+w,.015f,z));}
            }
            for(int i=0;i<steps;i++){int a=i*2;if(shoreline)t.AddRange(new[]{a,a+1,a+2,a+1,a+3,a+2});else t.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3});}
            MeshObject(name,parent,SaveMesh(name,v,t),mat,Vector3.zero,Vector3.one);
        }
        
        public static string FinishArt()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play mode.");
            Materials();Meshes();
            foreach(var filter in GameObject.Find("_IslandArt").GetComponentsInChildren<MeshFilter>())
                if(filter.sharedMesh!=null && filter.sharedMesh.name=="PalmFrond")filter.sharedMesh=frondMesh;
            var visual=Object.FindAnyObjectByType<SurvivorVisual>();
            if(visual!=null)foreach(var joint in new[]{"LeftShoulder","RightShoulder"})
            {
                var arm=visual.transform.Find("Body/"+joint);
                if(arm!=null && arm.Find("Shoulder")==null)Piece("Shoulder",arm,new Vector3(0,-.025f,0),new Vector3(.21f,.23f,.22f),jacket,PrimitiveType.Sphere);
            }
            // Preserve a reusable updated model, including the scene override that binds the controller.
            if(visual!=null)PrefabUtility.ApplyPrefabInstance(visual.gameObject,InteractionMode.AutomatedAction);
            ConsolidateDecorations();
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            return "Palm normals corrected; shoulder geometry added; decorative vegetation combined by material.";
        }
        static void ConsolidateDecorations()
        {
            var art=GameObject.Find("_IslandArt").transform;
            if(art.Find("CombinedVegetation")!=null)return;
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var sourceName in new[]{"CoastalPalms","Undergrowth"})
            {
                var source=art.Find(sourceName);if(source==null)continue;
                foreach(var filter in source.GetComponentsInChildren<MeshFilter>())
                {
                    var renderer=filter.GetComponent<MeshRenderer>();
                    if(filter.sharedMesh==null||renderer==null)continue;
                    if(!groups.TryGetValue(renderer.sharedMaterial,out var list))groups[renderer.sharedMaterial]=list=new List<CombineInstance>();
                    list.Add(new CombineInstance{mesh=filter.sharedMesh,transform=art.worldToLocalMatrix*filter.transform.localToWorldMatrix});
                }
                source.gameObject.SetActive(false); // Keep editable authoring sources; only the combined meshes render.
            }
            var combinedRoot=BuildKit.Group("CombinedVegetation",art).transform;
            foreach(var entry in groups)
            {
                var meshPath=Art+"/Combined_"+entry.Key.name+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if(mesh==null){mesh=new Mesh{name="Combined_"+entry.Key.name,indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(entry.Value.ToArray(),true,true);AssetDatabase.CreateAsset(mesh,meshPath);}
                MeshObject(entry.Key.name,combinedRoot,mesh,entry.Key,Vector3.zero,Vector3.one);
            }
        }

        static void Presentation()
        {
            var hud=Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            var bg=hud.transform.Find("ToastBg");if(bg!=null)BuildKit.Wire(hud,so=>so.Ref("toastBackground",bg.GetComponent<Image>()));
            var objectiveBg=hud.transform.Find("ObjectivesBg").GetComponent<RectTransform>();objectiveBg.anchoredPosition=new Vector2(295,-78);objectiveBg.sizeDelta=new Vector2(540,108);objectiveBg.GetComponent<Image>().color=new Color(.035f,.09f,.10f,.78f);
            var objective=hud.transform.Find("Objectives").GetComponent<Text>();objective.rectTransform.anchoredPosition=new Vector2(295,-78);objective.rectTransform.sizeDelta=new Vector2(505,90);objective.fontSize=23;
            var allText=Object.FindObjectsByType<Text>(FindObjectsInactive.Include);
            foreach(var text in allText)
            {
                if(text.name=="Game"){text.fontSize=90;text.color=new Color(.93f,.88f,.72f);}
                if(text.name=="Prototype")text.text="KESTREL RELAY  /  A SURVIVOR'S LAST CALL";
                if(text.name=="Premise"){text.fontSize=26;}
            }
        }
    }
}
