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
- **No AI image, model or audio generation was used.**
- Note this in the submission document under AI assistance and team contributions.
