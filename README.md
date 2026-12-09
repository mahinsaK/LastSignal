# Last Signal

A third-person survival adventure for GAMORA Round 1. You wake on a tropical island after a boat accident. You find out what happened at an abandoned camp, restore a collapsed bridge, then repair, power and tune a hilltop radio station to call for rescue.

- Engine: Unity **6000.6.10f1**, URP 17.6, Input System 1.20.1, uGUI 2.6. Do not upgrade the Editor.
- Scene: `Assets/_LastSignal/Scenes/Island.unity`. It is the only scene in the build list.
- Code: `Assets/_LastSignal/`, namespace `LastSignal`.
- Tested platform: **macOS (Apple silicon) only.** Windows has not been built or tested.

## Run it

1. Open the `LastSignal` folder in Unity Hub with Editor 6000.6.10f1.
2. Open `Assets/_LastSignal/Scenes/Island.unity` and press Play. The title screen appears. Choose **Start**.
3. Packaged build: open `Builds/macOS/LastSignal.app`. Builds are git-ignored, so rebuild with **File > Build Profiles > macOS**, or see [Docs/EVIDENCE.md](Docs/EVIDENCE.md).

## Setup tools (rerunnable)

| Menu | What it does |
|---|---|
| **Last Signal > Setup > Build Foundation (safe, keeps existing scene)** | Creates any missing data assets, materials and input settings, and applies the official-asset import settings. Existing assets and the existing scene are left untouched. |
| **Last Signal > Setup > Rebuild Island Scene (backs up current first)** | Copies the current scene to `Scenes/Backups/Island_<timestamp>.unity`, then regenerates `Island.unity` from `LevelBuilder`. |
| **Last Signal > Validate Island Scene** | Reports missing references, missing scripts, duplicate IDs, unregistered items and clues, and puzzle wiring errors. |

The same tools run headless through the Unity CLI bridge. The scripts in `AgentScripts/` sit outside `Assets` and are not part of the game:

```sh
unity command script run --file AgentScripts/RunSetup.cs --args '[false]'   # true = rebuild scene
unity command script run --file AgentScripts/Validate.cs
unity command test run --mode editor   --filter LastSignal
unity command test run --mode playmode --filter LastSignal --async-tests true
```

## Controls

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move / orbit camera | WASD / mouse | Left / right stick |
| Camera distance | Mouse wheel | — |
| Sprint (uses stamina) | Left Shift | Left stick press |
| Jump | Space | South button |
| Interact | E | North button |
| Journal (clues and inventory) | J or Tab | Select |
| Use first-aid kit | H | D-pad up |
| Pause / back | Esc | Start |
| Radio tuning | A / D or arrows to tune (hold Shift for coarse steps), Enter to transmit, Esc to leave | Stick / D-pad to tune, South button to transmit |

Look sensitivity, master volume, invert Y and the optional patrol agent are controls on the **Pause** panel. They are stored in PlayerPrefs. Game progress is **not** saved: a session lasts until you quit or restart.

## Documentation

- [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md): how the systems fit together and how to extend them
- [Docs/STORY.md](Docs/STORY.md): working story assumptions and the route
- [Docs/CREDITS.md](Docs/CREDITS.md): asset sources, changes made, and AI-assistance disclosure
- [Docs/EVIDENCE.md](Docs/EVIDENCE.md): tests, build, performance observations, known limitations
- [Docs/TASKS.md](Docs/TASKS.md): the single prioritized task list

## Third-person island update

See [Docs/THIRD_PERSON_UPGRADE.md](Docs/THIRD_PERSON_UPGRADE.md) for the survivor model, camera, island art, verification evidence, and authoring workflow. The original macOS app remains the earlier first-person build; the separate upgraded preview is `Builds/macOS/LastSignal-ThirdPerson.app`.


### Current free-asset environment preview

Open `Assets/_LastSignal/Scenes/Previews/Scene5_CoastalPreview.unity` and press Play. This separate scene combines Free Island Collection Scene 5, Mixamo Remy, Yughues palms/bushes, and the WaterWorks ocean surface. WASD moves, mouse orbits, Shift runs, Space jumps, R returns to spawn, and Esc releases the cursor. Click the Game view to resume after Esc.

Only a small coastal area is arranged for asset review. Underwater effects/swimming and the new map's mission integration are unfinished. The original imported Scene 5 and `Scene5_RemyMovement.unity` are preserved.
