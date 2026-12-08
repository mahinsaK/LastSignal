# Task list

This is the only task list. Highest priority first. The posted Round 1 deadline is **10 Dec 2026, 00:00 Sri Lanka time**; the organizers advise uploading on 9 Dec.

## Needs a decision or action from the team

1. **Resolve where to submit.** The rules ask for a Google Drive folder (build, 5-minute video, document, full project); the FAQ asks for a public GitHub repo and a video link. Get the organizers' written answer. Until then, publish nothing and keep the raw Fab assets private.
2. **Windows build:** decide whether the Windows build module will be installed (Unity Hub > Installs > 6000.6.10f1 > Add modules > Windows Build Support (Mono)). Until a Windows build runs on a Windows machine, Windows is **untested**.
3. **Play the full route yourselves** in the macOS build, and note anything confusing.
4. **Record the 5-minute gameplay video** from the packaged build (macOS screen recording with Shift-Cmd-5 is enough).
5. **Write the supporting document** from these docs: controls, setup, team contributions, asset sources, AI assistance and limitations.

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
