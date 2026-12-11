---
tags: [knight-vs-archer, project-memory]
---

# Knight vs Archer project memory

[[CHANGELOG|Changelog]]

## Current project

The standalone game is a Windows x64 Unity project in `Unity/`. The scene is `Unity/Assets/KnightVsArcher/Scenes/Duel.unity`, and the editor version is **6000.6.8f1**.

- The Gothic Knight source, editable rig, and regeneration script live in `Model Preview/`. The rigged FBX and normalized equipment export to Unity’s `Resources/Characters/`.
- `DuelGait.cs` calculates directional steps, airborne stance, and landing. `Fighter.cs` owns foot contact, jump impulse, stamina, and bow state. `GothicSkin.cs` retargets the skinned knight to the live joint goals.
- `FighterModel.cs` poses the archer’s limbs, arrow, string, and bow. `ArmoryDisplay.cs` stages the live menu backdrop. `DuelInterface.cs` draws the broadside, HUD, and settings.
- Match controls for 1.1 are **Space** to jump, **Ctrl** to dodge, **Shift+Ctrl** to roll, **G** to cancel a draw, **Q** to switch archer weapons, and right mouse to aim. Use Settings → Controls to rebind.
- The Windows build path for 1.1 is `Unity/Builds/Windows-1.1/Knight vs Archer.exe`. The build menu is **Knight vs Archer → Build Windows**.
- The smoke test uses `-batchmode -nographics -kva-smoke`. Logs should end in `KVA native smoke: PASS`.

## Notes and history

The two Markdown notes in `Notes/` are the source of truth. The local Obsidian vault opens that same directory through its `Knight vs Archer` folder. Edits from either side affect the same files. Git tracks the Unity source, Blender source, changelog, and project memory. Unity’s generated Library and build output are ignored.
