# Task list

This is the only task list. Highest priority first. The posted Round 1 deadline was **10 Dec 2026, 00:00 Sri Lanka time**.

## Needs a decision or action from the team

1. **Where the mission goes on the new island.** Pick the spots on the Coast A island for the camp, the ravine and bridge, the jungle cache and the hilltop radio station (the map's E/N coordinates are enough). The mission systems are ready to place.
2. **Sprint stamina on a 2.5 km island.** Sprinting still drains 20 stamina/s, so a full bar gives about 5 s of running at 6 m/s before you're winded. That suited the old small map. Decide whether to lower the drain (for example 8/s, about 12 s of running).
3. **Play `Island_v2` yourselves** and note how walking, running, swimming and the map feel.
4. **Resolve where to submit.** The rules ask for a Google Drive folder (build, 5-minute video, document, full project); the FAQ asks for a public GitHub repo and a video link. Until it's answered, publish nothing and keep the raw Fab, Asset Store and Mixamo assets private.
5. **Windows build:** decide whether the Windows build module will be installed. Until a Windows build runs on a Windows machine, Windows is **untested**.

## Next improvements (code and content)

1. **Place the mission on Island_v2:** camp (note, recording, supply crate, power lead), bridge and winch, jungle cache, station (status panel, rack, generator lead, power panel, radio). Add checkpoints along the route and a full-route PlayMode test again (the old one was removed with the old scene).
2. **Foliage at island scale:** the 251 palms and bushes are individual GameObjects around the beach. Before spreading foliage across the island, move it to the terrain tree/detail system or GPU-instanced batches, then measure frame time.
3. **Gamepad menu navigation.** Buttons need the mouse because `sendNavigationEvents` is off. Turn it on per panel and give each panel a first selected button.
4. **Audio:** replace the generated placeholder sounds with licensed clips, and add ambience (surf, wind, jungle) and a swimming/splash sound.
5. **Bridge textures:** the official bridge's `Bridge_BaseColor` and `Bridge_Normal` textures were missing from the download.
6. **Cable mesh:** decimate the 1M-triangle scan to about 20–50k triangles in a DCC tool and bake normals (63 MB FBX).
7. **Climbing:** Remy's climb-up and climb-down clips are imported but not used. Ledge detection and traversal movement remain.
8. **UI text:** move to TextMeshPro for sharper text and better scaling.
9. **Save/load (optional):** facts, inventory and the clue journal are serializable IDs, so a JSON save would be small.
