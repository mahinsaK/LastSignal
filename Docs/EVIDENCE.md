# Test and build evidence

**Historical foundation results below.** For the subsequent third-person/island changes and new verification, read [THIRD_PERSON_UPGRADE.md](THIRD_PERSON_UPGRADE.md). The original build described below remains the fallback app.

All results below are from one machine: MacBook Air, Apple M5, 16 GB, macOS, Unity 6000.6.10f1. **Nothing has been tested on Windows.**

## Automated tests

Run from the Editor's Test Runner or with `unity command test run --mode editor|playmode --filter LastSignal`.

| Suite | Result | Notes |
|---|---|---|
| EditMode | 24/24 passed | Inventory, facts, objectives, power grid model, tuning model, patrol brain, definitions |
| PlayMode | 9/9 passed, 38.6 s | Includes a 30.1 s full-route test |

The full-route PlayMode test drives the whole game to the rescue ending. It covers:
- wrong-order and repeated actions
- restarting
- collapsing and waking at a checkpoint
- first aid
- pause and modal input
- steam vents
- the ravine fall
- the placeholder agent
- the wildlife option

## Scene validation

`Last Signal > Validate Island Scene` reports **VALID** for `Assets/_LastSignal/Scenes/Island.unity`. It checks that the required objects, the stable IDs and all four official assets are present and wired up.

## macOS build (9 Dec 2026)

| Item | Value |
|---|---|
| Target | StandaloneOSX, built from the open Editor |
| Result | Succeeded, 0 errors |
| Build time | 240 s |
| Size | 126 MB (`Builds/macOS/LastSignal.app`, git-ignored) |
| Architecture | **arm64 only** (Apple Silicon). Intel Macs are not supported yet. Universal is deferred to the final build |
| Warnings | 345. All are shader warnings from the `com.unity.ai.inference` (Sentis) package, none from game code |

**Launch outside Unity.** The app was opened twice from Finder/`open`:
- It started on Metal (Apple M5) at the native resolution, 2940×1846.
- It loaded the scene with no errors or exceptions in `~/Library/Logs/DefaultCompany/Last Signal/Player.log`.
- The user confirmed that the title screen and game looked right.
- The app makes no network calls for gameplay.

**Settings in the build:**
- Quality level "PC"
- VSync off, no frame-rate cap
- Fullscreen Window at native resolution

## Performance

The packaged build has **not been profiled yet**, and no frame rate is claimed. Editor-only samples varied too much to quote. The biggest known cost is the 1M-triangle cable mesh (see [TASKS.md](TASKS.md)).

## Measured official assets

| Asset | Triangles | Notes |
|---|---|---|
| Power cable | ~1,000,000 (559,679 verts, 32-bit index) | 63 MB FBX; 8K textures reduced to 2K |
| Ampfilter (radio pack) | 23,500 | |
| Bridge | 21,000 | Base colour/normal textures missing from the pack |
| Military radio | 13,000 | No textures in the pack |
| Crate | 268 | |

## Known limitations

- No save/load. Progress lasts only for the session; settings are kept in PlayerPrefs.
- Menus need the mouse. Gamepad menu navigation is off.
- Art and audio are placeholders, and there is no ambient sound.
- The UI uses legacy uGUI Text, not TextMeshPro.
- The bridge uses a placeholder wood material because its textures are missing.
- The cable mesh is far heavier than it needs to be.
- The macOS build is arm64 only. Windows is untested and its build module isn't installed.
- The packaged build hasn't been profiled.
- The placeholder patrol agent is a capsule. The route doesn't depend on it.
- Where to submit (Google Drive or public GitHub) is still unresolved. Nothing has been published.


## Coastal asset preview — 10 December 2026

Scene: `Assets/_LastSignal/Scenes/Previews/Scene5_CoastalPreview.unity`. This is a separate asset-review scene, copied from `Scene5_RemyMovement`; it is not the mission route or a new packaged build. The shared Scene 5 terrain data is unchanged. Preview spawn is (2040, 36.44, 2180), facing 285 degrees; ocean level is 35m, below the original central-basin spawn (~41m).

- Imported WaterWorks ocean surface and Yughues foliage render in the current Unity 6000.6 / URP 17 / Metal Editor. Surface Shader Graph reports supported=True and zero shader errors. The incompatible legacy underwater assets are archived outside Assets, not enabled.
- Placed 45 palms and 206 bushes in a limited coastal area, leaving a walking corridor. Accurate trunk mesh colliders replace initial approximate capsule colliders. Water has no collider.
- `AgentScripts/TestRemyThreeJumps.cs` passed idle, walking and running jump selection, variant retention after input release, and grounded return on the coastal terrain.
- `AgentScripts/VerifyCoastalPreview.cs` passed: 6.66m continuous walk, smallest forward sample 0.198m, sprint speed 4.80m/s, grounded at completion; 53 trunk mesh colliders and a trunk raycast passed. No missing scripts or unsupported renderer material shaders; camera depth/opaque textures enabled; no ocean collider. Result: `Docs/Verification/CoastalPreview-20261210.txt`.
- Diagnostic attempts before the final check exposed test-harness problems: unsupported ClosestPoint on a non-convex mesh collider, then interrupted/disabled preview input initialization. These were not recorded as passes. The final check reloads the saved scene and explicitly binds gameplay input, restoring temporary settings afterward.

This checks the local Editor preview. It does not establish packaged performance, whole-island vegetation coverage, underwater rendering, swimming, or completion of the new map's mission/story integration.


## Approved coast option A — 10 December 2026

User selected A (higher coast, dry central valley) from an AI-generated concept comparison. Applied to `Scene5_CoastalPreview.unity`: sea raised from 35m to 39.5m. A uniform sample across the terrain changed submerged area from 8.3% to 16.0%; this percentage is the terrain rectangle, not the entire ocean plane. The original basin sample remains dry at 40.93m. This is a terrain-constrained implementation of the concept, not a pixel-exact reproduction of the generated illustration. Terrain geometry remains unchanged.

Relocated all 251 foliage instances onto dry terrain; zero bases below sea level. Preview spawn changed to (2040, 40.98, 2000), facing 285 degrees. Updated minimap chart and beach-start marker. Preserved prior scene as `ThirdPartySourceArchive/SceneBackups/Scene5_CoastalPreview-before-optionA.unity`. Checks limited to new shoreline, dry placement and visual review; previous movement/jump/collision checks were not rerun. Result: `Docs/Verification/HigherCoastA-20261210.txt`.
