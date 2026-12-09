# Architecture

All game code lives in `Assets/_LastSignal/` (namespace `LastSignal`). There are four assemblies:

| Assembly | Folder | Purpose |
|---|---|---|
| `LastSignal.Runtime` | `Runtime/` | Game code. Depends only on Input System and uGUI. |
| `LastSignal.Editor` | `Editor/` | Setup tools, the Island_v2 builder, the UI builder, the scene validator. |
| Tests | `Tests/EditMode`, `Tests/PlayMode` | 31 EditMode tests (pure logic plus scene validation) and 7 PlayMode tests that drive `Island_v2` with simulated keyboard input. |

## Scenes

- `Scenes/Island_v2.unity` is the game. `Editor/CoastalIslandBuilder.cs` builds it from the coastal preview, adding the session, input, interaction, HUD and menus, checkpoint, map modal and water. Rebuilding backs up the current file to `Scenes/Backups/` first.
- `Scenes/Previews/Scene5_CoastalPreview.unity` is the art and movement preview: terrain, ocean, foliage and Remy, driven by `IslandMovementPreview` with no survival or mission state.
- The mission objects (camp, bridge, station) are not placed on the new island yet. The empty `_Level/Mission (not placed yet…)` group marks where they go.

## Data and state are kept apart

- **Definitions** are ScriptableObjects in `Data/`. They are authored content and never change at runtime: `FactDefinition`, `ItemDefinition`, `ClueDefinition`, `ObjectiveDefinition`, and `GameConfig`, which registers all of them and holds the survival tuning, premise and ending lines.
- **Session state** is plain C# in `Runtime/Session/`. A `SessionState` holds the inventory, progression facts, clue journal and survival meters, plus a `Version` counter that the UI watches. It is created on scene load and dropped on restart.
- **Restart** reloads the scene, so there is no state to reset by hand. **There is no save or load.**

## Flow

`GameSession` (`Runtime/Core/`) is the composition root and runs first (`[DefaultExecutionOrder(-100)]`). It owns:

- the **mode**: Title, Playing, Paused, Modal, Collapsed, Ending or Won. One `SetMode` call sets time scale, cursor lock, the input context and audio pause together.
- the **input context**: `InputRouter` switches between the Player and UI action maps and ignores a second switch in the same frame. All gameplay input, including Map and Zoom, goes through it.
- every **interaction**, through one entry point, `TryInteract`.
- checkpoints, respawn, collapse and recovery, a fall-through safety net (`respawnBelowY`), and the rescue ending.

Progression is driven by **facts**: stable string IDs such as `bridge.restored` that are set once. Objectives define `showWhen` and `completeWhen` in terms of facts. `FactVisual` shows, hides, recolours or moves objects when a fact turns true.

## Player, camera and water

- `PlayerController` is a CharacterController motor: camera-relative movement, sprint, jump with coyote time, wading and surface swimming. Walk 2.2 m/s, run 6.0 m/s on Island_v2.
- `RemyLocomotion` feeds the Mixamo animator from the motor's real velocity (the motor owns position), selects one of three jump variants at takeoff, plants feet with IK on land, and switches to the Swim state with a visual lift in deep water. `Editor/RemyAnimatorSetup.cs` sets walk/run playback to `target speed ÷ natural clip speed` so feet don't slide.
- `ThirdPersonCamera` is a collision-aware boom. It is kept above the water surface while the pivot is above it. `UnderwaterView` adds fog and a tint if the camera ever goes below.
- **Water:** `WaterBody` marks a flat surface (the WaterWorks ocean, which has no collider). `SwimRules` is pure logic: wading below 1.35 m of water at the feet, swimming above it, back to wading below 1.15 m. While swimming the feet float 1.4 m under the surface. `ShoreSearch` samples terrain heights in rings to find the nearest land: past `warnDistance` the player is warned, past `limitDistance` the outward part of the swim is removed and the player is pushed toward land. All values are in `SwimSettings` on the PlayerController.

## Interaction

- The `Interactor` casts from the real camera, ignores the player, respects the nearest obstruction, then checks the survivor's reach and line of sight. Camera distance cannot extend the reach.
- Every interactable is **idempotent**. Repeating an action, or doing things in the wrong order, gives a message and never corrupts state.

| Component | Use |
|---|---|
| `PickupInteractable` | Gives an item, optionally adds a clue. Sets fact `pickup:<id>`. |
| `ContainerInteractable` | Crate. Gives several items and an optional note, once. Sets fact `container:<id>`. |
| `ClueInteractable` | Readable note or evidence. Opens the reader and can set a fact. |
| `RepairSocket` | Consumes the required items in one step, checks prerequisite facts, then sets a result fact. |
| `PowerPanel`, `BreakerSwitch`, `StartLever` | The power puzzle, backed by the pure `PowerGridModel`. |
| `RadioConsole`, `RadioStation`, `TuningView` | The tuning puzzle, backed by the pure `TuningModel`. |
| `OneWayGate`, `RecoveryPoint` | Shortcut gate that opens from one side; a spring that restores health and stamina on a cooldown. |

These are not placed in Island_v2 yet.

## Survival

`SurvivalState` holds health and stamina:

- Sprinting and jumping cost stamina. If stamina runs out, you can't sprint until it recovers.
- Swimming always drains stamina (faster when swimming fast) and never refills it. With none left, health drains until the survivor reaches shallow water.
- Hazards available for the mission: `HazardVolume` (damage over time, such as steam) and `FallVolume`.
- At 0 health the player collapses, wakes at the last checkpoint with 60% health, and keeps all progress.

## UI

`GameUI` (built by `Editor/UIBuilder.cs`) owns the title, HUD, pause, help, reader, journal, tuning, collapse and win panels. Modal panels put the session in Modal mode, which disables world input. `IslandMapView` builds its own uGUI canvases at runtime: a corner minimap under the HUD and a full map above it. In the game it is a GameUI modal (M or Esc closes it); in previews it manages its own input context.

## Extension points

- **Place the mission on Island_v2:** put the official assets and interactables under `_Level`, add checkpoints along the route, then run **Validate Open Scene**. Once a `RadioStation` is placed, validate with the mission required (`SceneValidator.ValidateOpenScene(true)`).
- **New item or clue:** create the asset under `Data/Items` or `Data/Clues` (or add it to `ContentDefinitions`), register it in `GameConfig`, place the interactable, validate.
- **New puzzle:** keep the rules in a plain C# model, as `PowerGridModel` and `TuningModel` do, so EditMode tests can cover it. The MonoBehaviour only presents the model and sets a fact.
- **Audio:** sounds are generated placeholders (`ProceduralAudio`). Replace them by assigning clips on `FeedbackPresenter` and `TuningView`. Captions are already in place.
- **Hand edits to Island_v2:** fine, but **Build Island v2** replaces them (after a backup). Once the mission is placed by hand, stop rebuilding and treat the scene as the source of truth.
