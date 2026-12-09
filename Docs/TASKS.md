# Task list

This is the only task list. Highest priority first. The posted Round 1 deadline is **10 Dec 2026, 00:00 Sri Lanka time**; the organizers advise uploading on 9 Dec.

## Needs a decision or action from the team

1. **Resolve where to submit.** The rules ask for a Google Drive folder (build, 5-minute video, document, full project); the FAQ asks for a public GitHub repo and a video link. Get the organizers' written answer. Until then, publish nothing and keep the raw Fab assets private.
2. **Windows build:** decide whether the Windows build module will be installed (Unity Hub > Installs > 6000.6.10f1 > Add modules > Windows Build Support (Mono)). Until a Windows build runs on a Windows machine, Windows is **untested**.
3. **Play the full route yourselves** in the macOS build, and note anything confusing.
4. **Record the 5-minute gameplay video** from the packaged build (macOS screen recording with Shift-Cmd-5 is enough).
5. **Write the supporting document** from these docs: controls, setup, team contributions, asset sources, AI assistance and limitations.

## Update after third-person island pass

See [THIRD_PERSON_UPGRADE.md](THIRD_PERSON_UPGRADE.md). The perspective, visible survivor, foliage, rock boundaries, paths and lighting have received a first art pass. Reassess the older list below against the current scene; cable optimization and a full fresh-player traversal remain priorities.

## Next improvements (code and content)

1. **Gamepad menu navigation.** Buttons currently need the mouse, because `sendNavigationEvents` is off so keys stay with gameplay and tuning. Turn it on per panel and give each panel a first selected button.
2. **Audio:** replace the generated placeholder sounds (pickup, success, blocked, damage, click, recording hiss, radio static and carrier) with licensed clips. The hooks and captions already exist. There is no ambient sound yet (wind, surf, jungle), so add it.
3. **Environment art:** terrain, foliage and buildings are primitive placeholders. Add a sculpted terrain, vegetation, lighting and post-processing, then measure performance again.
4. **Bridge textures:** find the original `Bridge_BaseColor` and `Bridge_Normal` textures, or paint replacements.
5. **Cable mesh:** decimate the 1M-triangle scan to about 20–50k triangles in a DCC tool and bake normals. It is the largest asset by far (63 MB FBX).
6. **UI text:** move to TextMeshPro for sharper text and better scaling.
7. **Story and pacing:** have an outside player try it, then tune the clue wording, the hint timing and the hazard damage.
8. **Placeholder agent:** replace it with a creature model and animation, or cut it. The game does not depend on it.
9. **Save/load (optional):** the facts, inventory and clue journal are already serializable IDs. A JSON save would be small. It does not exist yet.


## Scene 5 Remy movement preview — 9 December 2026

Open `Assets/_LastSignal/Scenes/Previews/Scene5_RemyMovement.unity`, press Play, click Game. WASD moves; Shift runs; mouse orbits; wheel zooms; Space jumps; R returns to spawn; Esc releases cursor and pauses input; click resumes. Idle/walk/run use Remy's humanoid animations. Jump physics works but the downloaded jump clip is not wired yet. No story, puzzles, water or foliage were added to this preview.

Validation: `AgentScripts/TestRemyMovement.cs` exercised actual simulated keyboard input on Scene 5: grounded TerrainCollider; idle/walk/run transitions; moving leg bone; jump/landing; camera follow all passed. Measured walk 1.65 m/s, run 4.80 m/s, jump rise 0.92 m at the sample. Existing `LastSignal.Tests.ThirdPersonTests`: 3/3 passed. Player source compiled with 0 errors/warnings. A human traversal/play-feel check remains.


### Remy movement corrections — 10 December 2026

Corrected horizontal animation root extraction: forward travel had been baked into the skeleton, causing visible body resets at clip loop boundaries even while the motor advanced. Idle/walk/run now extract horizontal travel and the motor owns position. Running playback is calibrated to 4.8 m/s using measured natural clip travel of 5.39 m/s. Connected the downloaded Running Jump clip with an explicit jump trigger and grounded return transition. Added terrain-aware planted-foot IK with scaled sole offsets; reduced the preview CharacterController skin width from 0.08m to 0.02m and aligned capsule center.

`AgentScripts/TestRemyContinuousMotion.cs` passed with held W across multiple cycles: 15.95m travel, no backward sampled steps, maximum relative body displacement per sample 0.016m, maximum planted-foot sole gap 0.012m, jump animation state entered and returned to grounded locomotion. Independent idle shoe mesh check measured a lowest vertex 0.016m above terrain. Tests temporarily override Editor focus input routing and restore it; two focus-interrupted runs were not counted as gameplay passes. Steep and uneven terrain still needs human play-feel review. No claim of perfect foot locking or a complete traversal test.


### Revised jump/climb downloads — 10 December 2026

User identified the original Running Jump clip as ledge climbing and renamed it `Remy@Running Jump climb up.fbx`. Moved the existing Unity asset with AssetDatabase.MoveAsset to preserve its GUID, then imported the new `Remy@Jump.fbx`, new `Remy@Running Jump.fbx`, and `Remy@Jumping Down climb down.fbx`. The latter two were located under Downloads/Remy Animations after the user reorganized downloads. All four import as 30 FPS humanoid clips. Ordinary Space uses the new Jump clip; sprinting Space selects the new Running Jump clip. Climb Up/Down are available as source animations but are not wired into traversal: ledge detection, target alignment, clearance checks and traversal movement remain future work.


### Three jump variants — 10 December 2026

Imported `Remy@Idle Jump.fbx` and `Remy@Walking Jump.fbx` from Downloads/Remy Animations/Jumping. Current running jump file and playback speed (1.3) are preserved; the differently named file in Downloads was not used to overwrite it. `JumpStyle` is captured when the motor accepts a jump: 0 stationary, 1 walking, 2 sprinting. Explicit animator states use Idle Jump, Walking Jump, and the approved Running Jump. Releasing movement in midair does not change the variant. Climbing remains separate. Current controller setup helper: `AgentScripts/ConnectThreeJumpVariants.cs`.


### Coastal asset preview — 10 December 2026

Ready to review: `Scene5_CoastalPreview.unity` with Remy, WaterWorks surface, 45 imported palms and 206 bushes. Walk/run, all three jump variants, material support and trunk collisions checked in the Editor.

Next: user reviews the visual style and scale; choose free rocks, ground cover and camp/station props to match it; extend placement toward the chosen basin and decide playable distances. Detailed story/puzzles come after asset selection and environment layout, as requested. Swimming, underwater rendering, climbing traversal, mission migration and performance profiling remain unfinished.


### Coast A selected — 10 December 2026

User approved higher coast with the dry valley retained. Coastal preview now uses sea Y=39.5m, relocated foliage/start, and refreshed map. Review actual shoreline in Unity; the generated comparison was conceptual. Follow user's phase workflow: check new changes only; run a broader integration check once each phase is complete. Swimming clip is imported but swimming gameplay is still unconnected.
