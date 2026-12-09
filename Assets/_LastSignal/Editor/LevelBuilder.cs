using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace LastSignal.EditorTools
{
    /// <summary>
    /// Builds the first version of the Island scene: three areas (beach/camp, ravine/bridge, station) with temporary
    /// geometry, the four official assets in their gameplay roles, and every system wired through serialized fields.
    /// Run once; afterwards the scene is the authored source of truth.
    /// Layout: +Z is north. Beach and camp z -70..-6, ravine z -6..6, jungle z 6..32, station z 34..60.
    /// </summary>
    internal sealed class LevelBuilder
    {
        const string Official = BuildKit.Root + "/Art/Official";
        readonly ContentDefinitions c;
        GameSession session;
        Transform level;

        Material sand, grass, rock, cliff, water, wood, darkWood, metal, olive, paper, tent, steamRock, lampOff, lampOn, red, white,
            radioBody, radioPanel, crateMat, cableMat, bridgeWood, generatorGreen, agentCalm, agentAlert, glowAmber;

        public LevelBuilder(ContentDefinitions content) => c = content;

        public void Build(InputActionsRef input)
        {
            CreateMaterials();
            var root = BuildKit.Group("_Systems").transform;
            session = root.gameObject.AddComponent<GameSession>();
            var router = root.gameObject.AddComponent<InputRouter>();
            BuildKit.Wire(router, so => so.Ref("actions", input.Asset));
            var feedback = root.gameObject.AddComponent<FeedbackPresenter>();
            var uiSource = root.gameObject.AddComponent<AudioSource>();
            uiSource.playOnAwake = false;
            BuildKit.Wire(feedback, so => so.Ref("uiSource", uiSource));

            level = BuildKit.Group("_Level").transform;
            BuildLighting();
            var player = BuildPlayer(out var interactor);
            var startCheckpoint = BuildTerrain();
            BuildCamp();
            BuildRavine();
            BuildJungle();
            var agent = BuildPatrolAgent();
            BuildStation();
            BuildScenery();

            var ui = UIBuilder.Build(null, out _);
            BuildKit.Wire(session, so =>
            {
                so.Ref("config", c.Config);
                so.Ref("input", router);
                so.Ref("player", player);
                so.Ref("interactor", interactor);
                so.Ref("ui", ui);
                so.Ref("feedback", feedback);
                so.Ref("startCheckpoint", startCheckpoint);
                so.Refs("patrolAgents", agent);
            });
            IslandVisualUpgrade.ApplyToOpenScene();
        }

        // ------------------------------------------------------------ materials

        void CreateMaterials()
        {
            sand = BuildKit.Mat("Sand", new Color(0.86f, 0.79f, 0.6f));
            grass = BuildKit.Mat("JungleFloor", new Color(0.29f, 0.42f, 0.2f));
            rock = BuildKit.Mat("Rock", new Color(0.42f, 0.4f, 0.37f));
            cliff = BuildKit.Mat("Cliff", new Color(0.35f, 0.32f, 0.29f));
            water = BuildKit.Mat("Ocean", new Color(0.1f, 0.36f, 0.48f, 0.85f), 0.9f);
            wood = BuildKit.Mat("Wood", new Color(0.52f, 0.38f, 0.24f));
            darkWood = BuildKit.Mat("DarkWood", new Color(0.3f, 0.21f, 0.13f));
            metal = BuildKit.Mat("MetalDark", new Color(0.22f, 0.23f, 0.24f), 0.45f, metallic: 0.6f);
            olive = BuildKit.Mat("OliveCanvas", new Color(0.33f, 0.36f, 0.22f));
            paper = BuildKit.Mat("Paper", new Color(0.93f, 0.91f, 0.84f));
            tent = BuildKit.Mat("TentCanvas", new Color(0.55f, 0.5f, 0.36f));
            steamRock = BuildKit.Mat("VentRock", new Color(0.3f, 0.27f, 0.25f));
            lampOff = BuildKit.Mat("LampOff", new Color(0.18f, 0.18f, 0.16f));
            lampOn = BuildKit.Mat("LampOn", new Color(1f, 0.86f, 0.5f), emission: new Color(2.2f, 1.7f, 0.8f));
            glowAmber = BuildKit.Mat("IndicatorOn", new Color(0.6f, 1f, 0.6f), emission: new Color(0.8f, 2.2f, 0.8f));
            red = BuildKit.Mat("SignalRed", new Color(0.8f, 0.12f, 0.1f), emission: new Color(2f, 0.2f, 0.15f));
            white = BuildKit.Mat("PaintWhite", new Color(0.85f, 0.85f, 0.82f));
            radioBody = BuildKit.Mat("RadioOliveDrab", new Color(0.27f, 0.3f, 0.2f), 0.35f, metallic: 0.3f);
            radioPanel = BuildKit.Mat("RadioPanelBlack", new Color(0.08f, 0.08f, 0.08f), 0.4f);
            bridgeWood = BuildKit.Mat("BridgeWood_Placeholder", new Color(0.48f, 0.36f, 0.24f));
            generatorGreen = BuildKit.Mat("GeneratorGreen", new Color(0.2f, 0.33f, 0.24f), 0.3f, metallic: 0.4f);
            agentCalm = BuildKit.Mat("AgentPlaceholderCalm", new Color(0.55f, 0.45f, 0.75f));
            agentAlert = BuildKit.Mat("AgentPlaceholderAlert", new Color(0.95f, 0.55f, 0.15f), emission: new Color(0.6f, 0.3f, 0.05f));

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Official}/Crate/Textures/Crate_Albedo.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Official}/Crate/Textures/Crate_Normal.png");
            var ao = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Official}/Crate/Textures/Crate_AO.png");
            crateMat = BuildKit.Mat("Official_Crate", Color.white, 0.2f, albedo, normal, ao);
            var cBase = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Official}/PowerCable/Textures/PowerCable_2K_BaseColor.jpg");
            var cNormal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Official}/PowerCable/Textures/PowerCable_2K_Normal.jpg");
            var cAo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Official}/PowerCable/Textures/PowerCable_2K_AO.jpg");
            cableMat = BuildKit.Mat("Official_PowerCable", Color.white, 0.3f, cBase, cNormal, cAo);
        }

        // ------------------------------------------------------------ lighting and player

        void BuildLighting()
        {
            var sunGo = BuildKit.Group("Sun", level);
            sunGo.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.93f, 0.8f);
            sun.intensity = 1.4f;
            sun.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.65f, 0.75f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.48f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.22f, 0.2f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.68f, 0.76f, 0.8f);
            RenderSettings.fogStartDistance = 40f;
            RenderSettings.fogEndDistance = 170f;
            RenderSettings.sun = sun;
        }

        PlayerController BuildPlayer(out Interactor interactor)
        {
            var go = BuildKit.Group("Player");
            go.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -62f), Quaternion.identity);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.4f;
            cc.slopeLimit = 50f;
            var player = go.AddComponent<PlayerController>();
            interactor = go.AddComponent<Interactor>();

            var pivot = BuildKit.Group("CameraPivot", go.transform, new Vector3(0f, 1.65f, 0f));
            pivot.tag = "MainCamera";
            var cam = pivot.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 260f;
            cam.fieldOfView = 70f;
            pivot.AddComponent<AudioListener>();
            pivot.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();

            BuildKit.Wire(player, so => so.Ref("cameraPivot", pivot.transform));
            var view = pivot.transform;
            BuildKit.Wire(interactor, so =>
            {
                so.Ref("viewOrigin", view);
                so.P("mask").intValue = ~(1 << BuildKit.IgnoreRaycastLayer);
            });
            return player;
        }

        Checkpoint MakeCheckpoint(string name, Vector3 position, float yaw, Vector3 size, bool announce = true)
        {
            var cp = BuildKit.Trigger<Checkpoint>("Checkpoint_" + name.Replace(' ', '_'), level.Find("Checkpoints") ?? BuildKit.Group("Checkpoints", level).transform,
                position, size);
            cp.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            BuildKit.Wire(cp, so =>
            {
                so.Ref("session", session);
                so.Str("displayName", name);
                so.Bool("announce", announce);
            });
            return cp;
        }

        // ------------------------------------------------------------ terrain

        Checkpoint BuildTerrain()
        {
            var t = BuildKit.Group("Terrain", level).transform;
            BuildKit.Box("BeachSand", t, new Vector3(0f, -5f, -59f), new Vector3(90f, 10f, 22f), sand);
            BuildKit.Box("CampGround", t, new Vector3(0f, -5f, -27f), new Vector3(90f, 10f, 42f), grass);
            BuildKit.Box("NorthGround", t, new Vector3(0f, -5f, 38f), new Vector3(90f, 10f, 64f), grass);
            BuildKit.Box("RavineFloor", t, new Vector3(0f, -15f, 0f), new Vector3(90f, 2f, 12f), rock);
            for (var i = 0; i < 6; i++)
                BuildKit.Box("RavineRock" + i, t, new Vector3(-35f + i * 14f, -12.5f, (i % 2 == 0 ? -2.5f : 2.5f)), new Vector3(5f, 3f, 4f), rock, euler: new Vector3(0, i * 23f, 8f));
            var ocean = BuildKit.Prim(PrimitiveType.Plane, "Ocean", t, new Vector3(0f, -0.4f, -150f), new Vector3(60f, 1f, 16f), water, collider: false);
            ocean.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            // World bounds: surf, cliffs and the north wall.
            BuildKit.Blocker("SurfLimit", t, new Vector3(0f, 3f, -70.5f), new Vector3(92f, 8f, 1f));
            BuildKit.Box("CliffWest", t, new Vector3(-46f, 2f, 0f), new Vector3(2f, 14f, 142f), cliff);
            BuildKit.Box("CliffEast", t, new Vector3(46f, 2f, 0f), new Vector3(2f, 14f, 142f), cliff);
            BuildKit.Box("CliffNorth", t, new Vector3(0f, 2f, 71f), new Vector3(94f, 14f, 2f), cliff);

            var fall = BuildKit.Trigger<FallVolume>("RavineFallVolume", t, new Vector3(0f, -9f, 0f), new Vector3(90f, 6f, 12f));
            BuildKit.Wire(fall, so => so.Ref("session", session));
            var outOfBounds = BuildKit.Trigger<FallVolume>("OutOfBoundsVolume", t, new Vector3(0f, -30f, 0f), new Vector3(400f, 10f, 400f));
            BuildKit.Wire(outOfBounds, so => { so.Ref("session", session); so.Num("damage", 0f); });

            var start = MakeCheckpoint("Beach", new Vector3(0f, 0.05f, -62f), 0f, new Vector3(10f, 4f, 6f), announce: false);
            MakeCheckpoint("Camp", new Vector3(0f, 0.05f, -26f), 0f, new Vector3(16f, 4f, 6f));
            MakeCheckpoint("Ravine edge", new Vector3(0f, 0.05f, -10f), 0f, new Vector3(12f, 4f, 4f));
            MakeCheckpoint("Far side of the bridge", new Vector3(0f, 0.05f, 9.5f), 0f, new Vector3(10f, 4f, 4f));
            MakeCheckpoint("Station yard", new Vector3(0f, 0.05f, 36f), 0f, new Vector3(20f, 4f, 4f));
            return start;
        }

        // ------------------------------------------------------------ area 1: beach and camp

        void BuildCamp()
        {
            var camp = BuildKit.Group("Area1_BeachCamp", level).transform;

            // Tent and table: the evidence vignette of an interrupted evacuation.
            BuildKit.Box("TentBody", camp, new Vector3(-7f, 1.1f, -31f), new Vector3(4f, 2.2f, 3.2f), tent);
            BuildKit.Box("TentRoof", camp, new Vector3(-7f, 2.3f, -31f), new Vector3(4.4f, 0.25f, 3.6f), olive, euler: new Vector3(0, 0, 4));
            BuildKit.Box("Table", camp, new Vector3(0f, 0.45f, -34f), new Vector3(1.8f, 0.9f, 0.9f), wood);
            BuildKit.Prim(PrimitiveType.Cylinder, "OverturnedStool", camp, new Vector3(1.6f, 0.25f, -33f), new Vector3(0.45f, 0.25f, 0.45f), darkWood, euler: new Vector3(90f, 20f, 0f));
            BuildKit.Model($"{Official}/Radio/SM_Headphones.fbx", "Official_Headphones_Decor", camp, new Vector3(0.65f, 0.9f, -33.85f), new Vector3(0f, 25f, 0f), 1f, radioPanel);
            BuildKit.Model($"{Official}/Radio/SM_RadioBattery.fbx", "Official_RadioBattery_Dead_Decor", camp, new Vector3(-0.75f, 0.9f, -33.75f), new Vector3(270f, 40f, 0f), 1f, radioBody);

            var recorder = BuildKit.Box("CassetteRecorder", camp, new Vector3(-0.2f, 0.98f, -34.05f), new Vector3(0.34f, 0.16f, 0.22f), radioPanel);
            Clue(recorder, "Cassette recorder", c.Recording, c.CampInvestigated);
            var note = BuildKit.Box("NoteUnderMug", camp, new Vector3(0.35f, 0.905f, -34.15f), new Vector3(0.24f, 0.01f, 0.32f), paper);
            BuildKit.Prim(PrimitiveType.Cylinder, "Mug", note.transform.parent, new Vector3(0.42f, 0.96f, -34.1f), new Vector3(0.09f, 0.05f, 0.09f), white, collider: false);
            Clue(note, "Note under a mug", c.CampNote, c.CampInvestigated);
            var pack = BuildKit.Box("HalfPackedBag", camp, new Vector3(-1.6f, 0.3f, -35.3f), new Vector3(0.55f, 0.6f, 0.35f), olive, euler: new Vector3(0f, 35f, 12f));
            Clue(pack, "Half-packed bag", c.AbandonedPack, c.CampInvestigated);

            // Floodlight aimed at the sea, fed by the station's lead (the official power cable).
            var lamp = BuildKit.Group("Floodlight", camp, new Vector3(4.5f, 0f, -42f)).transform;
            BuildKit.Prim(PrimitiveType.Cylinder, "Pole", lamp, new Vector3(0f, 1.1f, 0f), new Vector3(0.12f, 1.1f, 0.12f), metal);
            var head = BuildKit.Box("LampHead", lamp, new Vector3(0f, 2.3f, -0.15f), new Vector3(0.6f, 0.45f, 0.35f), metal, euler: new Vector3(15f, 0f, 0f));
            Clue(head.transform.parent.gameObject, "Floodlight", c.Floodlight, c.CampInvestigated, addCollider: false);
            lamp.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.8f, 2.6f, 0.8f);
            ((BoxCollider)lamp.GetComponent<Collider>()).center = new Vector3(0f, 1.3f, 0f);
            BuildKit.Prim(PrimitiveType.Cylinder, "EmptyFuelDrum", camp, new Vector3(6.2f, 0.6f, -40.5f), new Vector3(0.7f, 0.6f, 0.7f), red);

            var cable = BuildKit.Group("Pickup_StationPowerLead", camp, new Vector3(5.2f, 0.02f, -41.2f));
            BuildKit.Model($"{Official}/PowerCable/PowerCable_Raw.fbx", "Official_PowerCable", cable.transform, Vector3.zero, new Vector3(0f, 30f, 0f), 1.6f, cableMat);
            var cableCol = cable.AddComponent<BoxCollider>();
            cableCol.center = new Vector3(0f, 0.15f, 0f);
            cableCol.size = new Vector3(1.1f, 0.35f, 0.8f);
            var pickup = cable.AddComponent<PickupInteractable>();
            BuildKit.Wire(pickup, so =>
            {
                so.Str("displayName", "Station power lead");
                so.Str("placementId", "camp.power_lead");
                so.Ref("item", c.Cable);
                so.Ref("clueOnPickup", c.Floodlight);
            });

            // Supply crate: official crate holding the winch crank and first aid.
            var crate = Crate("SupplyCrate", camp, new Vector3(-3f, 0f, -37.5f), 20f, "camp.supply_crate", "supply crate", null,
                (c.Crank, 1), (c.FirstAid, 2));
            BuildKit.Label("CrateStencil", crate.transform, new Vector3(0f, 0.6f, -0.5f), "CAMP SUPPLIES", 0.09f, new Color(0.15f, 0.1f, 0.05f), new Vector3(0, 0, 0));

            // Recovery source: freshwater spring.
            var spring = BuildKit.Group("FreshwaterSpring", camp, new Vector3(-15f, 0f, -29f)).transform;
            BuildKit.Prim(PrimitiveType.Cylinder, "Pool", spring, new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.03f, 2.4f), water, collider: false);
            for (var i = 0; i < 6; i++)
            {
                var a = i * Mathf.PI / 3f;
                BuildKit.Prim(PrimitiveType.Sphere, "Stone" + i, spring, new Vector3(Mathf.Cos(a) * 1.4f, 0.15f, Mathf.Sin(a) * 1.4f), new Vector3(0.6f, 0.4f, 0.5f), rock, collider: false);
            }
            var springCol = spring.gameObject.AddComponent<BoxCollider>();
            springCol.size = new Vector3(2.4f, 0.5f, 2.4f);
            var recovery = spring.gameObject.AddComponent<RecoveryPoint>();
            BuildKit.Wire(recovery, so => so.Str("displayName", "Freshwater spring"));
            BuildKit.Label("SpringSign", spring, new Vector3(0f, 1.4f, 1.4f), "FRESH WATER", 0.25f, Color.white, new Vector3(0, 180, 0)).gameObject.AddComponent<Billboard>();

            Signpost(camp, new Vector3(1.5f, 0f, -22f), "KESTREL RELAY STATION\nnorth, across the ravine\n(follow the mast)");
        }

        // ------------------------------------------------------------ area 2: ravine and bridge

        void BuildRavine()
        {
            var area = BuildKit.Group("Area2_RavineBridge", level).transform;

            // Official bridge, hanging from its north anchor until winched back up.
            var pivot = BuildKit.Group("BridgePivot", area, new Vector3(0f, 0f, 6.5f)).transform;
            pivot.localRotation = Quaternion.Euler(-78f, 0f, 0f);
            var bridge = BuildKit.Model($"{Official}/Bridge/Bridge.fbx", "Official_Bridge", pivot, Vector3.zero, Vector3.zero, 1f);
            foreach (var r in bridge.GetComponentsInChildren<Renderer>(true))
            {
                var n = r.gameObject.name.ToLowerInvariant();
                if (n.Contains("earth") || n.Contains("water") || n.Contains("bucket")) r.gameObject.SetActive(false);
                else r.sharedMaterial = bridgeWood;
            }
            // Fit the span: measure the bridge mesh in pivot space with the pivot level, then restore the hang.
            pivot.localRotation = Quaternion.identity;
            var bounds = BuildKit.RendererBounds(bridge);
            var scale = 14f / Mathf.Max(0.01f, bounds.size.z);
            bridge.transform.localScale = Vector3.one * scale;
            bounds = BuildKit.RendererBounds(bridge);
            bridge.transform.position += new Vector3(-bounds.center.x, -DeckHeight(bridge), pivot.position.z - bounds.max.z + 0.3f);
            bounds = BuildKit.RendererBounds(bridge);

            var deck = BuildKit.Blocker("DeckCollider", pivot, new Vector3(0f, -0.15f, -7f), new Vector3(2.4f, 0.3f, 14.2f));
            var railL = BuildKit.Blocker("RailColliderWest", pivot, new Vector3(-1.35f, 0.6f, -7f), new Vector3(0.2f, 1.5f, 14.2f));
            var railR = BuildKit.Blocker("RailColliderEast", pivot, new Vector3(1.35f, 0.6f, -7f), new Vector3(0.2f, 1.5f, 14.2f));
            deck.enabled = railL.enabled = railR.enabled = false;
            pivot.localRotation = Quaternion.Euler(-78f, 0f, 0f);

            BuildKit.Box("SouthAnchorPostW", area, new Vector3(-1.5f, 0.6f, -6.6f), new Vector3(0.3f, 1.2f, 0.3f), darkWood);
            BuildKit.Box("SouthAnchorPostE", area, new Vector3(1.5f, 0.6f, -6.6f), new Vector3(0.3f, 1.2f, 0.3f), darkWood);

            var winch = BuildKit.Group("BridgeWinch", area, new Vector3(2.6f, 0f, -7.6f)).transform;
            BuildKit.Box("WinchFrame", winch, new Vector3(0f, 0.5f, 0f), new Vector3(0.8f, 1f, 0.8f), metal);
            BuildKit.Prim(PrimitiveType.Cylinder, "WinchDrum", winch, new Vector3(0f, 1.05f, 0f), new Vector3(0.5f, 0.35f, 0.5f), darkWood, euler: new Vector3(0, 0, 90));
            var crankVisual = BuildKit.Box("CrankFitted", winch, new Vector3(0.55f, 1.05f, 0f), new Vector3(0.08f, 0.5f, 0.08f), metal, collider: false);
            var winchCol = winch.gameObject.AddComponent<BoxCollider>();
            winchCol.center = new Vector3(0f, 0.7f, 0f);
            winchCol.size = new Vector3(1f, 1.4f, 1f);
            var socket = winch.gameObject.AddComponent<RepairSocket>();
            BuildKit.Wire(socket, so =>
            {
                so.Str("displayName", "Bridge winch");
                so.Str("verb", "Fit crank and wind");
                so.Grants("requiredItems", (c.Crank, 1));
                so.Ref("resultFact", c.BridgeRestored);
                so.Str("completedText", "The bridge is locked onto its anchor.");
                so.Str("successMessage", "You fit the crank and wind. The bridge swings up and locks onto its anchor.");
            });
            BuildKit.Label("WinchSign", winch, new Vector3(0f, 1.9f, -0.2f), "BRIDGE WINCH\ncrank kept in camp supply crate", 0.16f, new Color(1f, 0.95f, 0.8f), new Vector3(0, 0, 0)).gameObject.AddComponent<Billboard>();

            var bridgeVisual = pivot.gameObject.AddComponent<FactVisual>();
            BuildKit.Wire(bridgeVisual, so =>
            {
                so.Ref("session", session);
                so.Ref("fact", c.BridgeRestored);
                so.Refs("showWhenSet", crankVisual);
                so.Ref("pivot", pivot);
                so.P("setLocalEuler").vector3Value = Vector3.zero;
                so.Num("motionSeconds", 2.5f);
                so.Refs("enableAfterMotion", deck, railL, railR);
            });
            crankVisual.SetActive(false);

            Signpost(area, new Vector3(-3f, 0f, -8.5f), "DANGER\nRavine. Bridge down.");
        }

        /// <summary>Deck height of the bridge mesh: the lowest broad surface. Uses the mesh minimum as a first estimate.</summary>
        static float DeckHeight(GameObject bridge)
        {
            var b = BuildKit.RendererBounds(bridge);
            return b.min.y + 0.05f;
        }

        // ------------------------------------------------------------ jungle: three crossings of the ridge

        void BuildJungle()
        {
            var area = BuildKit.Group("Area2b_JungleRidge", level).transform;

            // Operator's cache: second official crate holding the transceiver module.
            Crate("CacheCrate", area, new Vector3(-9f, 0f, 12f), -25f, "jungle.operator_cache", "operator's cache", c.CacheTag, (c.Module, 1));
            Signpost(area, new Vector3(-6.5f, 0f, 10f), "OPERATOR'S CACHE");

            // Ridge with a west gap (long way, patrol territory), steam vents in the middle, and a gate in the east.
            BuildKit.Box("RidgeWest", area, new Vector3(-15.5f, 2f, 21f), new Vector3(25f, 4f, 2.5f), cliff);
            BuildKit.Box("RidgeMid", area, new Vector3(8.5f, 2f, 21f), new Vector3(11f, 4f, 2.5f), cliff);
            BuildKit.Box("RidgeEast", area, new Vector3(31.5f, 2f, 21f), new Vector3(27f, 4f, 2.5f), cliff);
            BuildKit.Box("VentWallW", area, new Vector3(-3.5f, 2f, 21f), new Vector3(1f, 4f, 14f), cliff);
            BuildKit.Box("VentWallE", area, new Vector3(3.5f, 2f, 21f), new Vector3(1f, 4f, 14f), cliff);

            var vents = BuildKit.Group("SteamVents", area, new Vector3(0f, 0f, 21f)).transform;
            BuildKit.Box("VentFloor", vents, new Vector3(0f, 0.02f, 0f), new Vector3(6f, 0.04f, 10f), steamRock, collider: false);
            var hazard = BuildKit.Trigger<HazardVolume>("SteamHazard", vents, new Vector3(0f, 1.2f, 0f), new Vector3(6f, 2.6f, 9f));
            BuildKit.Wire(hazard, so => so.Ref("session", session));
            var steamMat = BuildKit.ParticleMat("SteamParticles", new Color(1f, 1f, 1f, 0.35f));
            for (var i = 0; i < 3; i++) Steam(vents, new Vector3(i == 1 ? 1f : -1f, 0f, -3f + i * 3f), steamMat);
            Signpost(area, new Vector3(-2.2f, 0f, 14.5f), "DANGER: STEAM VENTS\nShort way to the station.\nIt will hurt. Sprint through.");
            Signpost(area, new Vector3(-24f, 0f, 14f), "Long way round (west)");

            // Shortcut gate: only opens from the station side (north).
            var gateRoot = BuildKit.Group("ShortcutGate", area, new Vector3(16f, 0f, 21f)).transform;
            var hinge = BuildKit.Group("Hinge", gateRoot, new Vector3(-2f, 0f, 0f)).transform;
            var door = BuildKit.Box("GateDoor", hinge, new Vector3(2f, 1.6f, 0f), new Vector3(4f, 3.2f, 0.25f), darkWood);
            BuildKit.Box("Bar", hinge, new Vector3(2f, 1.6f, 0.25f), new Vector3(3.6f, 0.2f, 0.2f), metal, collider: false);
            var gate = door.AddComponent<OneWayGate>();
            BuildKit.Wire(gate, so =>
            {
                so.Str("displayName", "Barred gate");
                so.Ref("openFact", c.GateOpen);
            });
            // The gate's "inside" is north: rotate the interactable's frame so +forward points north.
            door.transform.rotation = Quaternion.identity;
            var gateVisual = gateRoot.gameObject.AddComponent<FactVisual>();
            BuildKit.Wire(gateVisual, so =>
            {
                so.Ref("session", session);
                so.Ref("fact", c.GateOpen);
                so.Ref("pivot", hinge);
                so.P("setLocalEuler").vector3Value = new Vector3(0f, -100f, 0f);
                so.Num("motionSeconds", 1.2f);
            });
            BuildKit.Label("GateSignSouth", gateRoot, new Vector3(0f, 3.6f, -0.3f), "STATION - staff gate", 0.2f, Color.white, new Vector3(0, 0, 0));
        }

        void Steam(Transform parent, Vector3 position, Material material)
        {
            var go = BuildKit.Group("Steam", parent, position);
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 2.2f;
            main.startSpeed = 1.6f;
            main.startSize = 1.6f;
            main.maxParticles = 40;
            main.startColor = new Color(1f, 1f, 1f, 0.35f);
            var emission = ps.emission;
            emission.rateOverTime = 9f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.6f;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.5f, 0f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }

        PatrolAgent BuildPatrolAgent()
        {
            var area = level.Find("Area2b_JungleRidge");
            var home = new Vector3(-34f, 0f, 18f);
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "PlaceholderPatrolAgent";
            go.transform.SetParent(area, false);
            go.transform.position = home + Vector3.up * 1f;
            Object.DestroyImmediate(go.GetComponent<Collider>()); // senses by distance and line of sight; never blocks the player
            go.GetComponent<Renderer>().sharedMaterial = agentCalm;
            BuildKit.Box("FacingMarker", go.transform, new Vector3(0f, 0.35f, 0.45f), new Vector3(0.5f, 0.15f, 0.2f), radioPanel, collider: false);
            var nav = go.AddComponent<NavMeshAgent>();
            nav.baseOffset = 1f;
            nav.radius = 0.45f;
            nav.height = 2f;
            nav.angularSpeed = 300f;
            nav.acceleration = 12f;
            nav.stoppingDistance = 0.3f;
            nav.enabled = false;
            var label = BuildKit.Label("StateLabel", go.transform, new Vector3(0f, 1.6f, 0f), "PLACEHOLDER AGENT\nPATROLLING", 0.22f, new Color(1f, 0.95f, 0.7f));
            label.gameObject.AddComponent<Billboard>();

            var waypoints = new List<Object>();
            var wps = BuildKit.Group("PatrolWaypoints", area).transform;
            foreach (var p in new[] { new Vector3(-39f, 0f, 12f), new Vector3(-30f, 0f, 11f), new Vector3(-30f, 0f, 28f), new Vector3(-40f, 0f, 29f) })
                waypoints.Add(BuildKit.Group("Waypoint", wps, p).transform);

            var agent = go.AddComponent<PatrolAgent>();
            BuildKit.Wire(agent, so =>
            {
                so.Refs("waypoints", waypoints.ToArray());
                so.P("territory").boundsValue = new Bounds(new Vector3(-34f, 0f, 20f), new Vector3(22f, 6f, 26f));
                so.Ref("stateLabel", label);
                so.Ref("body", go.GetComponent<Renderer>());
                so.Ref("calmMaterial", agentCalm);
                so.Ref("alertMaterial", agentAlert);
                so.P("sightBlockers").intValue = ~(1 << BuildKit.IgnoreRaycastLayer);
            });
            Signpost(area, new Vector3(-24f, 0f, 26f), "PLACEHOLDER BEHAVIOUR DEMO\nPatrol agent territory");
            return agent;
        }

        // ------------------------------------------------------------ area 3: communication station

        void BuildStation()
        {
            var st = BuildKit.Group("Area3_Station", level).transform;
            var origin = new Vector3(0f, 0f, 46f);
            var building = BuildKit.Group("Building", st, origin).transform;
            const float w = 12f, d = 9f, h = 3.2f;
            BuildKit.Box("Floor", building, new Vector3(0f, 0.05f, 0f), new Vector3(w, 0.1f, d), darkWood);
            BuildKit.Box("WallNorth", building, new Vector3(0f, h / 2f, d / 2f), new Vector3(w, h, 0.3f), white);
            BuildKit.Box("WallWest", building, new Vector3(-w / 2f, h / 2f, 0f), new Vector3(0.3f, h, d), white);
            BuildKit.Box("WallEast", building, new Vector3(w / 2f, h / 2f, 0f), new Vector3(0.3f, h, d), white);
            BuildKit.Box("WallSouthW", building, new Vector3(-3.5f, h / 2f, -d / 2f), new Vector3(5f, h, 0.3f), white);
            BuildKit.Box("WallSouthE", building, new Vector3(3.5f, h / 2f, -d / 2f), new Vector3(5f, h, 0.3f), white);
            BuildKit.Box("Lintel", building, new Vector3(0f, h - 0.3f, -d / 2f), new Vector3(2f, 0.6f, 0.3f), white);
            BuildKit.Box("Roof", building, new Vector3(0f, h + 0.1f, 0f), new Vector3(w + 0.6f, 0.2f, d + 0.6f), metal);
            BuildKit.Label("StationName", building, new Vector3(0f, h + 0.6f, -d / 2f - 0.2f), "KESTREL RELAY STATION", 0.45f, Color.white, new Vector3(0, 0, 0));

            // Radio mast: the landmark visible from the beach; its beacon lights when power returns.
            BuildKit.Prim(PrimitiveType.Cylinder, "RadioMast", st, new Vector3(-3f, 9f, 53f), new Vector3(0.35f, 9f, 0.35f), metal);
            var beaconOff = BuildKit.Prim(PrimitiveType.Sphere, "MastBeaconOff", st, new Vector3(-3f, 18.3f, 53f), Vector3.one * 0.7f, lampOff, collider: false);
            var beaconOn = BuildKit.Prim(PrimitiveType.Sphere, "MastBeaconOn", st, new Vector3(-3f, 18.3f, 53f), Vector3.one * 0.7f, red, collider: false);

            var station = BuildKit.Group("RadioStationCoordinator", st, origin).AddComponent<RadioStation>();
            BuildKit.Wire(station, so =>
            {
                so.Ref("moduleFact", c.ModuleInstalled);
                so.Ref("cableFact", c.CableInstalled);
                so.Ref("powerFact", c.PowerOn);
                so.Ref("diagnosedFact", c.Diagnosed);
                so.Ref("transmittedFact", c.Transmitted);
                var sources = so.P("sources");
                sources.arraySize = 3;
                SetSource(sources.GetArrayElementAtIndex(0), 27.25f, "Repeating tone. An automated beacon. No voice.", false);
                SetSource(sources.GetArrayElementAtIndex(1), 27.65f, "Open carrier. Someone is listening on this channel.", true);
                SetSource(sources.GetArrayElementAtIndex(2), 28.40f, "Weather-fax chatter, far away. Not a voice channel.", false);
            });

            // Desk with the official military radio.
            BuildKit.Box("RadioDesk", building, new Vector3(0f, 0.45f, 3.7f), new Vector3(3.2f, 0.9f, 1f), wood);
            var radio = BuildKit.Model($"{Official}/Radio/SM_Radio.fbx", "Official_MilitaryRadio", building, new Vector3(0f, 0.9f, 3.75f), new Vector3(270f, 180f, 0f), 2.2f, radioBody);
            // World-aligned hitbox: the FBX root carries an import rotation, so its local axes are not the world's.
            var rb = BuildKit.RendererBounds(radio);
            var radioHit = BuildKit.Blocker("RadioHitbox", st, rb.center, rb.size * 1.15f);
            BuildKit.Wire(radioHit.gameObject.AddComponent<RadioConsole>(), so => so.Ref("station", station));
            var radioLampOff = BuildKit.Box("RadioPowerLampOff", building, new Vector3(0.5f, 1.25f, 3.45f), Vector3.one * 0.06f, lampOff, collider: false);
            var radioLampOn = BuildKit.Box("RadioPowerLampOn", building, new Vector3(0.5f, 1.25f, 3.45f), Vector3.one * 0.06f, glowAmber, collider: false);
            BuildKit.Label("RadioLabel", building, new Vector3(0f, 1.55f, 4.25f), "FIELD RADIO", 0.14f, Color.white, new Vector3(0, 0, 0));

            var logbook = BuildKit.Box("Logbook", building, new Vector3(-1.15f, 0.92f, 3.6f), new Vector3(0.3f, 0.04f, 0.4f), olive, euler: new Vector3(0, 12, 0));
            Clue(logbook, "Station logbook", c.Logbook, null);

            // Rack with slot 2: install the transceiver module (official Ampfilter mesh).
            var rack = BuildKit.Group("TransceiverRack", building, new Vector3(3.6f, 0f, 3.8f)).transform;
            BuildKit.Box("RackFrame", rack, new Vector3(0f, 1f, 0f), new Vector3(1.1f, 2f, 0.7f), metal);
            BuildKit.Label("RackLabel", rack, new Vector3(0f, 2.2f, -0.36f), "RACK\nSLOT 2: AMP MODULE", 0.12f, Color.white, new Vector3(0, 0, 0));
            var slotEmpty = BuildKit.Box("Slot2Empty", rack, new Vector3(0f, 1.1f, -0.33f), new Vector3(0.9f, 0.45f, 0.05f), radioPanel, collider: false);
            var moduleInstalled = BuildKit.Model($"{Official}/Radio/SM_Ampfilter.fbx", "Official_Ampfilter_Installed", rack, new Vector3(0f, 0.92f, -0.3f), new Vector3(270f, 180f, 0f), 1.4f, radioBody);
            moduleInstalled.SetActive(false);
            var rackCol = rack.gameObject.AddComponent<BoxCollider>();
            rackCol.center = new Vector3(0f, 1f, 0f);
            rackCol.size = new Vector3(1.2f, 2f, 0.8f);
            var rackSocket = rack.gameObject.AddComponent<RepairSocket>();
            BuildKit.Wire(rackSocket, so =>
            {
                so.Str("displayName", "Rack slot 2");
                so.Str("verb", "Install module");
                so.Grants("requiredItems", (c.Module, 1));
                so.Ref("resultFact", c.ModuleInstalled);
                so.Str("completedText", "The amp module is seated in slot 2.");
                so.Str("successMessage", "The module slides into slot 2 and the connector clicks home.");
            });
            Visual(rack.gameObject, c.ModuleInstalled, show: new[] { moduleInstalled }, hide: new[] { slotEmpty });

            // Diagnosis panel and wiring sketch on the walls.
            var diag = BuildKit.Box("StatusPanel", building, new Vector3(-5.75f, 1.5f, 0.5f), new Vector3(0.12f, 1f, 1.4f), radioPanel);
            BuildKit.Wire(diag.AddComponent<StationDiagnostics>(), so => so.Ref("station", station));
            BuildKit.Label("StatusPanelLabel", building, new Vector3(-5.65f, 2.15f, 0.5f), "STATION STATUS", 0.13f, Color.white, new Vector3(0, -90, 0));
            var wiring = BuildKit.Box("WiringSketch", building, new Vector3(5.8f, 1.6f, -1f), new Vector3(0.03f, 0.7f, 0.9f), paper);
            Clue(wiring, "Wiring sketch", c.Wiring, null);

            // Interior lamp: dark until power.
            var lampGo = BuildKit.Group("InteriorLamp", building, new Vector3(0f, 2.9f, 0.5f));
            var lampLight = lampGo.AddComponent<Light>();
            lampLight.type = LightType.Point;
            lampLight.range = 10f;
            lampLight.intensity = 3f;
            lampLight.color = new Color(1f, 0.88f, 0.65f);
            var bulbOff = BuildKit.Prim(PrimitiveType.Sphere, "BulbOff", building, new Vector3(0f, 3f, 0.5f), Vector3.one * 0.25f, lampOff, collider: false);
            var bulbOn = BuildKit.Prim(PrimitiveType.Sphere, "BulbOn", building, new Vector3(0f, 3f, 0.5f), Vector3.one * 0.25f, lampOn, collider: false);

            // Generator, power lead socket, breaker panel and start lever (outside, east).
            var yard = BuildKit.Group("GeneratorYard", st, new Vector3(10f, 0f, 44f)).transform;
            var gen = BuildKit.Box("Generator", yard, new Vector3(0f, 0.7f, -2f), new Vector3(2.2f, 1.4f, 1.3f), generatorGreen);
            BuildKit.Label("GeneratorPlateText", yard, new Vector3(0f, 1.05f, -2.67f), "GENERATOR G-4\nMAX OUTPUT 4 kW", 0.11f, new Color(1f, 0.95f, 0.75f), new Vector3(0, 0, 0));
            var plate = BuildKit.Box("GeneratorPlate", yard, new Vector3(0f, 1.05f, -2.66f), new Vector3(0.8f, 0.3f, 0.02f), metal);
            Clue(plate, "Generator plate", c.GeneratorPlate, null);

            var socketGo = BuildKit.Box("LeadSocket", yard, new Vector3(-1.2f, 0.9f, -2f), new Vector3(0.25f, 0.35f, 0.35f), radioPanel);
            var leadSocket = socketGo.AddComponent<RepairSocket>();
            BuildKit.Wire(leadSocket, so =>
            {
                so.Str("displayName", "Generator output socket");
                so.Str("verb", "Connect lead");
                so.Grants("requiredItems", (c.Cable, 1));
                so.Ref("resultFact", c.CableInstalled);
                so.Str("completedText", "The power lead runs from the generator to the station.");
                so.Str("successMessage", "You plug the armoured lead in and run it to the station's junction box.");
            });
            BuildKit.Label("SocketLabel", yard, new Vector3(-1.2f, 1.35f, -2f), "OUTPUT\n(lead missing)", 0.09f, Color.white, new Vector3(0, -90, 0)).gameObject.AddComponent<Billboard>();
            var installedLead = BuildKit.Group("InstalledPowerLead", yard);
            BuildKit.Model($"{Official}/PowerCable/PowerCable_Raw.fbx", "Official_PowerCable_Installed", installedLead.transform, new Vector3(-1.7f, 0.02f, -1.4f), new Vector3(0, 70, 0), 1.6f, cableMat);
            var line = installedLead.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 4;
            line.SetPositions(new[]
            {
                yard.TransformPoint(new Vector3(-1.33f, 0.9f, -2f)), yard.TransformPoint(new Vector3(-2f, 0.05f, -1.8f)),
                yard.TransformPoint(new Vector3(-3.6f, 0.05f, -0.5f)), yard.TransformPoint(new Vector3(-3.85f, 1.2f, -0.5f)),
            });
            line.widthMultiplier = 0.07f;
            line.sharedMaterial = cableMat;
            line.generateLightingData = true;
            line.shadowCastingMode = ShadowCastingMode.Off;
            BuildKit.Box("JunctionBox", st, new Vector3(6.3f, 1.2f, 43.5f), new Vector3(0.2f, 0.5f, 0.4f), metal);
            installedLead.SetActive(false);
            Visual(socketGo, c.CableInstalled, show: new[] { installedLead });

            BuildPowerPanel(yard, station, new[] { bulbOn, beaconOn, radioLampOn, lampGo }, new[] { bulbOff, beaconOff, radioLampOff });

            // Station-side gate hint: the shortcut back to camp.
            Signpost(st, new Vector3(16f, 0f, 24.5f), "Staff gate to the bridge\n(lift the bar)");
        }

        void BuildPowerPanel(Transform yard, RadioStation station, GameObject[] poweredOn, GameObject[] poweredOff)
        {
            var board = BuildKit.Group("BreakerPanel", yard, new Vector3(0f, 0f, 3.5f)).transform;
            board.localRotation = Quaternion.Euler(0f, 180f, 0f); // faces south, toward the generator
            BuildKit.Box("Backboard", board, new Vector3(0f, 1.5f, -0.1f), new Vector3(4.4f, 2f, 0.15f), metal);
            var display = BuildKit.Label("LoadDisplay", board, new Vector3(0f, 2.75f, 0f), "LOAD", 0.16f, new Color(1f, 0.9f, 0.6f), new Vector3(0, 180, 0));
            BuildKit.Label("PanelTitle", board, new Vector3(0f, 3.15f, 0f), "STATION BREAKERS", 0.18f, Color.white, new Vector3(0, 180, 0));

            var specs = new[]
            {
                new CircuitSpec { letter = "A", symbol = "", label = "FLOODLIGHTS", loadKw = 3, startsOn = true },
                new CircuitSpec { letter = "B", symbol = "", label = "RADIO ROOM", loadKw = 2, startsOn = false, requiredForTransmit = true },
                new CircuitSpec { letter = "C", symbol = "", label = "WATER PUMP", loadKw = 2, startsOn = true },
                new CircuitSpec { letter = "D", symbol = "", label = "WORKSHOP", loadKw = 1, startsOn = false, requiredForTransmit = true },
            };
            var panel = board.gameObject.AddComponent<PowerPanel>();
            var switches = new List<Object>();
            for (var i = 0; i < specs.Length; i++)
            {
                var x = -1.5f + i * 1f;
                var sw = BuildKit.Group("Breaker_" + specs[i].letter, board, new Vector3(x, 1.3f, 0f)).transform;
                BuildKit.Box("Housing", sw, Vector3.zero, new Vector3(0.5f, 0.7f, 0.12f), radioPanel, collider: false);
                var handlePivot = BuildKit.Group("Handle", sw, new Vector3(0f, 0f, 0.08f)).transform;
                BuildKit.Box("Lever", handlePivot, new Vector3(0f, 0.15f, 0f), new Vector3(0.12f, 0.3f, 0.1f), white, collider: false);
                var lamp = BuildKit.Prim(PrimitiveType.Sphere, "Lamp", sw, new Vector3(0f, -0.45f, 0.07f), Vector3.one * 0.1f, lampOff, collider: false);
                var label = BuildKit.Label("Label", sw, new Vector3(0f, 0.75f, 0.05f), specs[i].letter, 0.1f, Color.white, new Vector3(0, 180, 0));
                var col = sw.gameObject.AddComponent<BoxCollider>();
                col.size = new Vector3(0.6f, 1.2f, 0.3f);
                col.center = new Vector3(0f, 0.2f, 0f);
                var breaker = sw.gameObject.AddComponent<BreakerSwitch>();
                var index = i;
                BuildKit.Wire(breaker, so =>
                {
                    so.Ref("panel", panel);
                    so.Int("circuitIndex", index);
                    so.Ref("handle", handlePivot);
                    so.Ref("label", label);
                    so.Ref("lamp", lamp.GetComponent<Renderer>());
                    so.Ref("lampOn", glowAmber);
                    so.Ref("lampOff", lampOff);
                });
                switches.Add(breaker);
            }

            var lever = BuildKit.Group("StartLever", board, new Vector3(-2.6f, 1.1f, 0f)).transform;
            BuildKit.Box("LeverBase", lever, Vector3.zero, new Vector3(0.3f, 0.3f, 0.2f), metal, collider: false);
            BuildKit.Box("LeverArm", lever, new Vector3(0f, 0.35f, 0.05f), new Vector3(0.08f, 0.7f, 0.08f), red, collider: false);
            BuildKit.Label("LeverLabel", lever, new Vector3(0f, 0.95f, 0f), "START", 0.12f, Color.white, new Vector3(0, 180, 0));
            var leverCol = lever.gameObject.AddComponent<BoxCollider>();
            leverCol.size = new Vector3(0.5f, 1.1f, 0.4f);
            leverCol.center = new Vector3(0f, 0.3f, 0f);
            BuildKit.Wire(lever.gameObject.AddComponent<StartLever>(), so => so.Ref("panel", panel));

            BuildKit.Wire(panel, so =>
            {
                so.Int("capacityKw", 4);
                so.Ref("cableFact", c.CableInstalled);
                so.Ref("powerFact", c.PowerOn);
                so.Ref("loadDisplay", display);
                so.Refs("switches", switches.ToArray());
                var p = so.P("circuits");
                p.arraySize = specs.Length;
                for (var i = 0; i < specs.Length; i++)
                {
                    var e = p.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("letter").stringValue = specs[i].letter;
                    e.FindPropertyRelative("symbol").stringValue = specs[i].symbol;
                    e.FindPropertyRelative("label").stringValue = specs[i].label;
                    e.FindPropertyRelative("loadKw").intValue = specs[i].loadKw;
                    e.FindPropertyRelative("startsOn").boolValue = specs[i].startsOn;
                    e.FindPropertyRelative("requiredForTransmit").boolValue = specs[i].requiredForTransmit;
                }
            });

            foreach (var go in poweredOn) go.SetActive(false);
            Visual(board.gameObject, c.PowerOn, show: poweredOn, hide: poweredOff);
        }

        static void SetSource(SerializedProperty e, float mhz, string description, bool rescue)
        {
            e.FindPropertyRelative("frequencyMHz").floatValue = mhz;
            e.FindPropertyRelative("description").stringValue = description;
            e.FindPropertyRelative("isRescueChannel").boolValue = rescue;
        }

        // ------------------------------------------------------------ scenery placeholders

        void BuildScenery()
        {
            var scenery = BuildKit.Group("Scenery_Placeholder", level).transform;
            var trunkMat = BuildKit.Mat("PalmTrunk", new Color(0.45f, 0.36f, 0.25f));
            var leafMat = BuildKit.Mat("PalmLeaves", new Color(0.2f, 0.45f, 0.18f));
            var random = new System.Random(2026);
            var placed = 0;
            for (var attempt = 0; attempt < 400 && placed < 70; attempt++)
            {
                var p = new Vector3((float)(random.NextDouble() * 84 - 42), 0f, (float)(random.NextDouble() * 120 - 52));
                if (!TreeAllowed(p)) continue;
                var tree = BuildKit.Group("Palm", scenery, p).transform;
                var height = 4f + (float)random.NextDouble() * 3f;
                var lean = (float)(random.NextDouble() * 14 - 7);
                BuildKit.Prim(PrimitiveType.Capsule, "Trunk", tree, new Vector3(0f, height / 2f, 0f), new Vector3(0.35f, height / 2f, 0.35f), trunkMat, euler: new Vector3(lean, 0, lean * 0.5f));
                BuildKit.Prim(PrimitiveType.Sphere, "Canopy", tree, new Vector3(lean * 0.03f, height, 0f), new Vector3(3.2f, 0.9f, 3.2f), leafMat, collider: false);
                placed++;
            }
            for (var i = 0; i < 18; i++)
            {
                var p = new Vector3((float)(random.NextDouble() * 84 - 42), 0f, (float)(random.NextDouble() * 120 - 52));
                if (!TreeAllowed(p)) continue;
                var s = 0.8f + (float)random.NextDouble() * 1.6f;
                BuildKit.Prim(PrimitiveType.Sphere, "Boulder", scenery, p + Vector3.up * s * 0.3f, new Vector3(s * 1.4f, s, s * 1.2f), rock);
            }
        }

        static bool TreeAllowed(Vector3 p)
        {
            if (p.z > -9f && p.z < 9f) return false;                          // ravine and its edges
            if (Mathf.Abs(p.x) < 6f) return false;                            // main north-south path
            if (p.z < -46f) return false;                                     // open beach
            if (p.x > -12f && p.x < 9f && p.z > -44f && p.z < -24f) return false;  // camp clearing
            if (p.x > -19f && p.x < -11f && p.z > -33f && p.z < -25f) return false; // spring
            if (p.x > -13f && p.x < -5f && p.z > 9f && p.z < 15f) return false;  // cache
            if (p.z > 18f && p.z < 24f) return false;                         // ridge line
            if (p.x > -42f && p.x < -26f && p.z > 8f && p.z < 32f) return false; // patrol territory (keep the NavMesh simple)
            if (p.x > 12f && p.x < 20f && p.z > 14f && p.z < 32f) return false;  // gate approach
            if (p.z > 32f && p.x > -9f && p.x < 16f) return false;           // station grounds
            return true;
        }

        // ------------------------------------------------------------ helpers

        GameObject Crate(string name, Transform parent, Vector3 position, float yaw, string id, string displayName, ClueDefinition note,
            params (ItemDefinition item, int count)[] contents)
        {
            var root = BuildKit.Group(name, parent, position);
            root.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            BuildKit.Model($"{Official}/Crate/Crate.fbx", "Official_WoodenCrate", root.transform, Vector3.zero, Vector3.zero, 4f, crateMat);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.48f, 0f);
            col.size = new Vector3(0.98f, 0.98f, 0.98f);
            var container = root.AddComponent<ContainerInteractable>();
            BuildKit.Wire(container, so =>
            {
                so.Str("displayName", displayName);
                so.Str("containerId", id);
                so.Grants("contents", contents);
                so.Ref("noteInside", note);
            });
            return root;
        }

        void Clue(GameObject go, string displayName, ClueDefinition clue, FactDefinition factOnRead, bool addCollider = true)
        {
            if (addCollider && go.GetComponent<Collider>() == null) go.AddComponent<BoxCollider>();
            var ci = go.AddComponent<ClueInteractable>();
            BuildKit.Wire(ci, so =>
            {
                so.Str("displayName", displayName);
                so.Ref("clue", clue);
                so.Ref("factOnRead", factOnRead);
            });
        }

        void Visual(GameObject host, FactDefinition fact, GameObject[] show = null, GameObject[] hide = null)
        {
            var v = host.AddComponent<FactVisual>();
            BuildKit.Wire(v, so =>
            {
                so.Ref("session", session);
                so.Ref("fact", fact);
                so.Refs("showWhenSet", show ?? new GameObject[0]);
                so.Refs("hideWhenSet", hide ?? new GameObject[0]);
            });
        }

        void Signpost(Transform parent, Vector3 position, string text)
        {
            var post = BuildKit.Group("Sign", parent, position).transform;
            BuildKit.Box("Post", post, new Vector3(0f, 0.8f, 0f), new Vector3(0.12f, 1.6f, 0.12f), darkWood);
            BuildKit.Box("Board", post, new Vector3(0f, 1.55f, 0f), new Vector3(1.8f, 0.8f, 0.06f), wood, collider: false);
            var label = BuildKit.Label("Text", post, new Vector3(0f, 1.55f, -0.04f), text, 0.11f, new Color(0.1f, 0.07f, 0.04f));
            label.transform.localRotation = Quaternion.identity;
            var back = BuildKit.Label("TextBack", post, new Vector3(0f, 1.55f, 0.04f), text, 0.11f, new Color(0.1f, 0.07f, 0.04f));
            back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }
    }

    internal readonly struct InputActionsRef
    {
        public readonly UnityEngine.InputSystem.InputActionAsset Asset;
        public InputActionsRef(UnityEngine.InputSystem.InputActionAsset asset) => Asset = asset;
    }
}
