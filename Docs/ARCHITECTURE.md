# Architecture

All game code lives in `Assets/_LastSignal/` (namespace `LastSignal`). There are three assemblies:

| Assembly | Folder | Purpose |
|---|---|---|
| `LastSignal.Runtime` | `Runtime/` | Game code. Depends only on Input System and uGUI. |
| `LastSignal.Editor` | `Editor/` | Setup tool, level and UI builders, scene validator. |
| Tests | `Tests/EditMode`, `Tests/PlayMode` | 24 EditMode tests and 9 PlayMode tests. |

## Data and state are kept apart

- **Definitions** are ScriptableObjects in `Data/`. They are authored content and never change at runtime: `FactDefinition`, `ItemDefinition`, `ClueDefinition`, `ObjectiveDefinition`, and `GameConfig`, which registers all of them and holds the survival tuning, premise and ending lines.
- **Session state** is plain C# in `Runtime/Session/`. A `SessionState` holds the inventory, progression facts, clue journal and survival meters, plus a `Version` counter that the UI watches. It is created on scene load and dropped on restart.
- **Restart** reloads the scene, so there is no state to reset by hand. **There is no save or load.** Only in-session state exists.

## Flow

`GameSession` (`Runtime/Core/`) is the composition root and runs first (`[DefaultExecutionOrder(-100)]`). It owns:

- the **mode**: Title, Playing, Paused, Modal, Collapsed, Ending or Won. One `SetMode` call sets time scale, cursor lock, the input context and audio pause together.
- the **input context**: `InputRouter` switches between the Player and UI action maps and ignores a second switch in the same frame.
- every **interaction**, through one entry point, `TryInteract`.
- checkpoints, respawn, collapse and recovery, and the rescue ending.

Progression is driven by **facts**: stable string IDs such as `bridge.restored` that are set once (`ProgressionState.Set` returns true only the first time). Objectives define `showWhen` and `completeWhen` in terms of facts. World changes observe facts too: `FactVisual` shows, hides, recolours or moves objects when a fact turns true. It also reads the current facts on start, so the order things load in doesn't matter.

## Interaction

- The `Interactor` makes one raycast per frame from the camera and asks the hit `IInteractable` for `GetPrompt` (Ready, Blocked with a reason, or None).
- Pressing Interact calls `GameSession.TryInteract`, which calls `Interact`.
- Every interactable is **idempotent**. Repeating an action, or doing things in the wrong order, gives a message and never corrupts state.

| Component | Use |
|---|---|
| `PickupInteractable` | Gives an item, optionally adds a clue. Sets fact `pickup:<id>`. |
| `ContainerInteractable` | Crate. Gives several items and an optional note, once. Sets fact `container:<id>`. |
| `ClueInteractable` | Readable note or evidence. Opens the reader and can set a fact. |
| `RepairSocket` | Consumes the required items in one step, checks prerequisite facts, then sets a result fact. Used for the winch, the rack module and the power lead. |
| `PowerPanel`, `BreakerSwitch`, `StartLever` | The power puzzle, backed by the pure `PowerGridModel`. |
| `RadioConsole`, `RadioStation`, `TuningView` | The tuning puzzle, backed by the pure `TuningModel`. |
| `OneWayGate`, `RecoveryPoint` | Shortcut gate that opens from one side; a spring that restores health and stamina on a cooldown. |

## Survival

`SurvivalState` holds health and stamina:

- Sprinting and jumping cost stamina. If stamina runs out, you can't sprint until it recovers.
- **Hazards:** steam vents (`HazardVolume`), falls into the ravine (`FallVolume`), and contact with the patrol agent.
- **Recovery:** first-aid kits (H key), the spring, and natural stamina regeneration.
- At 0 health the player collapses, wakes at the last checkpoint with 60% health, and keeps all progress.

## Placeholder AI (optional, isolated)

- `PatrolBrain` is a plain C# state machine with four states: Patrol, Investigate, Pursue and Return.
- `PatrolAgent` adds sight (a view cone plus a line-of-sight check) and hearing (louder when sprinting) and moves on a NavMesh it builds at runtime for its own territory.
- It guards the west route only. The centre and east routes skip it, and the Pause toggle turns it off. **No progression fact depends on it.** It is labelled as a placeholder in-world.

## Extension points

- **New item or clue:**
  1. Create the asset under `Data/Items` or `Data/Clues` (or add it to `ContentDefinitions`).
  2. Register it in `GameConfig`.
  3. Place a `PickupInteractable`, `ContainerInteractable` or `ClueInteractable` and set its references in the Inspector.
  4. Run **Validate Island Scene**.
- **New repair step:** create a `FactDefinition`, add a `RepairSocket` with the required items, prerequisite facts and result fact, then add `FactVisual`s for the visible change and an `ObjectiveDefinition` for the HUD.
- **New puzzle:** keep the rules in a plain C# model, as `PowerGridModel` and `TuningModel` do, so EditMode tests can cover it. The MonoBehaviour should only present the model and set a fact.
- **Audio:** sounds are generated placeholders (`ProceduralAudio`). Replace them by assigning clips on `FeedbackPresenter` and `TuningView`. Captions are already in place.
- **Level layout:** `Editor/LevelBuilder.cs` generates the whole island. Hand-editing the scene is fine, but **Rebuild Island Scene** would replace those edits (it backs them up first).


## Third-person update (9 December 2026)

`PlayerController` now uses the orbit yaw for camera-relative movement and turns the player toward travel. `ThirdPersonCamera` positions the existing camera from an orbit pivot, filters the player's own collider from obstruction checks, pulls in immediately, and eases back out. `SurvivorVisual` animates the original stylized character's joints from actual movement speed; it is independently replaceable by a rigged model.

The third-person `Interactor` casts from the real camera, ignores the player, respects the nearest world obstruction, then checks player reach and line of sight. Camera distance cannot extend the pickup range.

`IslandVisualUpgrade` is an explicitly invoked Editor art pass. It backs up the scene, keeps gameplay positions and references, creates serialized original meshes/materials and a survivor prefab, and combines decorative vegetation by material. Editable source vegetation is retained disabled. Its application marker prevents accidental duplicate placement. To edit vegetation, modify the source groups and deliberately regenerate combined meshes; re-enabling sources without disabling the combined meshes would render duplicates. Never use the full foundation rebuild to preserve hand edits; that operation still regenerates the scene after backup.

Gameplay has a 60 FPS target and VSync disabled. This is a current fixed default, not yet a user-configurable graphics setting or a measured performance guarantee.
