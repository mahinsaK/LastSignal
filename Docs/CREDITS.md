# Credits, asset sources and AI disclosure

## Official competition assets

These are the four assets supplied for the GAMORA topic. The originals are in `Gamora/downloaded assets/` (outside this project); the copies used in the game are in `Assets/_LastSignal/Art/Official/`.

| Asset | Source | Used as | Changes made |
|---|---|---|---|
| Wooden Crate (low-poly PBR) | [Fab listing](https://www.fab.com/listings/22727fd0-7c3d-4a4b-9925-60fab76f7abb) | Camp supply crate (winch crank and first aid) and jungle operator's cache (transceiver module) | Mesh is 268 triangles and 0.24 m tall, so it is scaled 4× in the scene. The five PNG maps are copied unchanged. Import capped at 1024 px; AO, roughness and metalness imported as linear (non-sRGB). |
| Bridge | [Fab listing](https://www.fab.com/listings/71b99663-eed6-40e0-9674-96b218efc974) | Ravine bridge, hanging and then winched back | About 21k triangles. The FBX's Earth, Water and Bucket sub-meshes are hidden. The textures the FBX expects (`Bridge_BaseColor/Normal.jpg`, `Bucket_*.jpg`) were **not in the download**, so a placeholder wood material is used. Fitted to a 14 m span. |
| Power Cable (`vgyiea1aw`, raw scan) | [Fab listing](https://www.fab.com/listings/629d72bb-c265-44ee-be42-9b943465eaa7) | The lead at the beach floodlight, and the same lead connected at the generator | 1,000,000 triangles and 559,679 vertices (32-bit index buffer), a 0.58 m coil scaled 1.6×. The 8K maps were downscaled to **2K with macOS `sips`** (AO, BaseColor, Normal, Roughness); the unused maps were not copied. Mesh compression is set to Medium. Only one cable instance is visible at a time. |
| Military Radio pack | [Fab listing](https://www.fab.com/listings/3ede1715-cfb0-4645-9afa-0e3122e733ab) | `SM_Radio`: final transmitter. `SM_Ampfilter`: the installed module in rack slot 2. `SM_Headphones` and `SM_RadioBattery`: camp decoration. | No textures were supplied, so flat placeholder materials are used. The radio uses a separate world-aligned box hitbox for interaction. |

All model imports have Read/Write disabled and no cameras, lights or animation imported. `Last Signal > Setup > Build Foundation` reapplies these settings.

**Licence and redistribution:** these are Fab assets under the [Fab EULA](https://www.fab.com/eula). Raw copies, including the 63 MB cable FBX, are committed to this **local** git repository only. Nothing has been published. Before uploading the project anywhere public (for example a public GitHub repository, as one version of the rules asks), check the Fab licence terms and the organizers' instructions on whether the source assets may be included.

## Everything else

- Terrain, palms, rocks, buildings, the generator, signs, the placeholder agent and all UI are Unity primitives built by `Editor/LevelBuilder.cs` and `Editor/UIBuilder.cs`.
- Sounds are generated in code (`ProceduralAudio`); no audio files are used.
- The font is Unity's built-in `LegacyRuntime.ttf`.
- There are no third-party packages beyond Unity's own: URP, Input System, uGUI, Test Framework, AI Assistant and the Unity Pipeline/CLI bridge.

## AI assistance disclosure

- **Built by Claude (Anthropic), working as an agent in Claude Code:**
  - all C# code: runtime, editor tools and tests
  - the generated Island scene and UI
  - the asset import settings and texture downscaling
  - the placeholder story text
  - these documents
- **How:** Claude drove the Unity Editor through the Unity CLI/Pipeline bridge to recompile, run the setup tool, run tests, capture screenshots and build. The user set the brief, the constraints and the creative direction, and playtested in the Editor.
- **Not AI-generated:** the four official assets above.
- At the original foundation stage, no separate image/model/audio generation service was used. See the subsequent Codex contribution below for original procedural model and environment geometry.
- Note this in the submission document under AI assistance and team contributions.


## Codex contribution: third-person island pass, 9 December 2026

Codex (OpenAI) implemented camera-relative movement, the collision-aware follow camera, third-person interaction reach, the original survivor prefab and procedural joint animation, original procedural palm/fern/rock/trail meshes, a coastal water shader, lighting and HUD adjustments, vegetation consolidation, three integration tests, and this update documentation. No external character/controller template or newly downloaded asset was used. The survivor and new environment geometry are AI-assisted, code-authored art and should be disclosed as such. The existing four organizer assets remain from their original creators.


## Selected free assets — Scene 5 / Remy movement preview

- Free Island Collection, Bicameral Studios: https://assetstore.unity.com/packages/3d/environments/landscapes/free-island-collection-104753 . Scene 5 selected by the user. Imported source scenes upgraded for Unity 6 URP; realtime baking disabled; terrain uses a URP Terrain/Lit material. Movement preview copies Scene 5 and shares its terrain data without modifying terrain shape.
- Remy character and 15 animation downloads, Adobe Mixamo: https://www.mixamo.com/ . Downloaded by the user, imported as humanoid with extracted textures. Character preview scaled to 1.75m. Breathing Idle, Walking and Running form the locomotion blend tree. Character movement/camera/preview integration is AI-assisted project code. Mixamo terms apply; these assets are not declared CC0.


## Coastal asset preview — 10 December 2026

`Assets/_LastSignal/Scenes/Previews/Scene5_CoastalPreview.unity` combines the user-selected Scene 5 terrain and Mixamo Remy with these user-downloaded free Asset Store packs:

- **Yughues Free Palm Trees**, Nobiax / Yughues: 45 placed prefab instances, using the imported two-sided models. Materials converted to URP/Lit, textures preserved, alpha clipping and two-sided foliage enabled. Imported trunk meshes provide 53 colliders across the single/multiple-trunk variants.
- **Yughues Free Bushes**, Nobiax / Yughues: `YughuesFreeBushes2018`, 206 placed prefab instances. Materials converted to URP/Lit with alpha clipping.
- **WaterWorks**, GapperGames Studios: ocean surface prefab and `SSR_Water` Shader Graph. A project material copy adjusts surface colors; preview water is at Y=35m and has no walking collider. Depth and opaque camera textures are enabled.

These are existing creator assets acquired free by the user, not original AI-generated models and not declared CC0. The original Asset Store package downloads remain unchanged.

WaterWorks' legacy underwater renderer uses URP APIs unavailable in this project, and its old volumetric shader failed compilation on Metal/URP 17. The incompatible renderer, underwater shader/HLSL/material and its settings component are preserved outside `Assets` in `ThirdPartySourceArchive/WaterWorksLegacy`. The preview uses the supported above-water surface only; no underwater effect or swimming implementation is claimed.

Codex integrated and placed the assets, converted foliage materials, added trunk collisions, configured the separate preview, and performed the checks recorded in EVIDENCE. Scene 5 terrain shape and the prior movement preview remain unchanged.
