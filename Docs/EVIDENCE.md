# Test and build evidence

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
