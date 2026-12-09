# Test and verification evidence

All results are from one machine: MacBook Air, Apple M5, 16 GB, macOS, Unity 6000.6.10f1. **Nothing has been tested on Windows. No player build of the current version exists.**

## Current foundation (10 December 2026)

| Check | Result |
|---|---|
| Compilation | 0 C# errors |
| EditMode tests | **31/31 passed**: inventory, facts, objectives, definitions, power grid and tuning models, swim rules, shore search, swim stamina, Island_v2 scene validation |
| Scene validation | `Island_v2.unity` passes (systems-only mode: a missing radio station is not reported until the mission is placed) |
| PlayMode tests | **Not run yet** on the final version. `Tests/PlayMode/IslandV2Tests.cs` (7 tests: boot, walk/run speeds and continuous motion, floating and swim animation, shore push-back, swimming back to land, map modal, fall-through safety) compiles but its results are not recorded here |
| Terrain asset | Two unused duplicate splat textures removed from `Scene5_CoastA_Terrain.asset` (98.7 MB → 56 MB); layer weights compared before and after: no change; reimport produced no warning |

Run the tests from the Test Runner or with `unity command test run --mode editor|playmode --filter LastSignal` (PlayMode needs `--async-tests true`, then `unity command test status`).

## Removed with the old game

The old primitive `Island.unity`, its art, the procedural survivor, the level builders, the patrol agent and the old macOS apps were deleted on 10 December 2026. Their test results (the full-route PlayMode test and the patrol tests) no longer apply. The full-route test should be rewritten once the mission is placed on Island_v2.

## Earlier preview checks (10 December 2026)

Recorded in `Docs/Verification/`: the coastal preview check (continuous walk, sprint, trunk collisions, no ocean collider) and the Coast A / higher-coast notes. Those were measured at the earlier speeds (walk 1.65, run 4.8 m/s).

## Measured official assets

| Asset | Triangles | Notes |
|---|---|---|
| Power cable | ~1,000,000 (559,679 verts, 32-bit index) | 63 MB FBX; 8K textures reduced to 2K |
| Ampfilter (radio pack) | 23,500 | |
| Bridge | 21,000 | Base colour/normal textures missing from the pack |
| Military radio | 13,000 | No textures in the pack |
| Crate | 268 | |

## Known limitations

- The mission is not placed on the new island; the HUD objectives point at things that aren't there yet.
- No performance measurement of Island_v2 yet (2.5 km terrain with a 2049² heightmap, 251 foliage GameObjects).
- Sprint stamina is still tuned for the old small map (about 5 s of running).
- No save/load. Settings are kept in PlayerPrefs.
- Menus need the mouse; gamepad menu navigation is off.
- Sounds are generated placeholders; there is no ambience or swimming sound.
- Swimming is surface-only. There is no diving; the underwater view only shows if the camera is forced below the surface.
- The UI uses legacy uGUI Text, not TextMeshPro.
- Where to submit (Google Drive or public GitHub) is unresolved. Nothing has been published.
