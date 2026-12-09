# Last Signal

A third-person survival adventure for GAMORA Round 1. You wake on a tropical island after a boat accident. You find out what happened at an abandoned camp, restore a collapsed bridge, then repair, power and tune a hilltop radio station to call for rescue.

- Engine: Unity **6000.6.10f1**, URP 17.6, Input System 1.20.1, uGUI 2.6. Do not upgrade the Editor.
- Game scene: `Assets/_LastSignal/Scenes/Island_v2.unity`, the only scene in the build list. It is the Coast A island (Free Island Collection terrain, WaterWorks ocean, Yughues palms and bushes) with Mixamo Remy as the survivor and every game system wired in.
- **Current phase: foundation.** Movement, swimming, survival, HUD, menus, map, checkpoints and the mission systems are in place. The mission itself (camp, bridge, radio station) is **not placed on the island yet**, so the objectives on the HUD point at things that don't exist there.
- Code: `Assets/_LastSignal/`, namespace `LastSignal`.
- Tested platform: macOS (Apple silicon) Editor only. No player build of this version exists yet.

## Run it

1. Open the `LastSignal` folder in Unity Hub with Editor 6000.6.10f1.
2. Import the third-party packs if this is a fresh clone (see below).
3. Open `Assets/_LastSignal/Scenes/Island_v2.unity` and press Play. Choose **Start** on the title screen.

`Scenes/Previews/Scene5_CoastalPreview.unity` is the movement and asset preview the game scene is built from. It has no survival or mission systems.

## Third-party packs are kept out of git

Their models, textures, original terrains and demo scenes are git-ignored. Their `.meta` files (GUIDs and import settings) and the small text assets we edited are committed. On a fresh clone, import into the same folders: **Free Island Collection**, **Yughues Free Palm Trees**, **Yughues Free Bushes 2018**, **WaterWorks** (Asset Store), and Remy plus its animations from Mixamo into `Assets/ThirdParty/Mixamo/Remy/`. Sources are in [Docs/CREDITS.md](Docs/CREDITS.md).

## Setup tools (rerunnable)

| Menu | What it does |
|---|---|
| **Last Signal > Setup > Build Foundation** | Creates any missing data assets, applies the official-asset import settings, and puts Island_v2 in the build list. |
| **Last Signal > Setup > Configure Remy Animator** | Sets walk/run playback to match the movement speeds and wires the Swim state. |
| **Last Signal > Setup > Apply Water + Speeds to Coastal Preview** | Adds the water and speed settings to the preview scene. |
| **Last Signal > Setup > Build Island v2** | Backs up `Island_v2.unity`, then rebuilds it from the coastal preview with all systems. Hand edits in Island_v2 survive only in the backup. |
| **Last Signal > Validate Open Scene** | Reports missing references, missing scripts, duplicate IDs and wiring errors. |

Headless, through the Unity CLI bridge (scripts in `AgentScripts/` sit outside `Assets` and are not part of the game):

```sh
unity command script run --file AgentScripts/Validate.cs
unity command test run --mode editor   --filter LastSignal
unity command test run --mode playmode --filter LastSignal --async-tests true   # then: unity command test status
```

PlayMode tests play `Island_v2` inside the open Editor.

## Controls

| Action | Keyboard / mouse | Gamepad |
|---|---|---|
| Move / orbit camera | WASD / mouse | Left / right stick |
| Camera distance | Mouse wheel | Shoulder buttons |
| Sprint, or swim faster (uses stamina) | Left Shift | Left stick press |
| Jump | Space | South button |
| Interact | E | North button |
| Island map | M | D-pad down |
| Journal (clues and inventory) | J or Tab | Select |
| Use first-aid kit | H | D-pad up |
| Pause / back | Esc | Start |

Walk 2.2 m/s, run 6.0 m/s. Deep water switches to surface swimming: stamina drains, and with no stamina left health drains. Past 55 m from land you're warned; past 75 m the current pushes you back.

Look sensitivity, master volume and invert Y are on the **Pause** panel and stored in PlayerPrefs. Game progress is **not** saved.

## Documentation

- [Docs/ARCHITECTURE.md](Docs/ARCHITECTURE.md): how the systems fit together and how to extend them
- [Docs/STORY.md](Docs/STORY.md): working story assumptions and the planned route
- [Docs/CREDITS.md](Docs/CREDITS.md): asset sources, changes made, and AI-assistance disclosure
- [Docs/EVIDENCE.md](Docs/EVIDENCE.md): tests and verification actually performed, known limitations
- [Docs/TASKS.md](Docs/TASKS.md): the single prioritized task list
