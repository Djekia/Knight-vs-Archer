---
tags: [knight-vs-archer, project-memory]
---

# Knight vs Archer project memory

[[CHANGELOG|Changelog]]

## Current project

The standalone game is a Windows x64 Unity project in `Unity/`. The scene is `Unity/Assets/KnightVsArcher/Scenes/Duel.unity`, and the editor version is **6000.6.8f1**.

- The Gothic Knight and Mercenary editable rigs and regeneration scripts live in `Model Preview/`. The rigged FBXs and equipment export to Unity’s `Resources/Characters/`.
- `DuelGait.cs` calculates directional steps, airborne stance, and landing. `Fighter.cs` owns foot contact, jump impulse, stamina, and bow state. `BipedSkin.cs` retargets the skinned Knight and Mercenary to the live joint goals. `PollaxePose.cs` is shared by weapon visuals and collision timing.
- `FighterModel.cs` poses the archer’s limbs, arrow, string, and bow. `ArmoryDisplay.cs` stages the live menu backdrop. `DuelInterface.cs` draws the broadside, HUD, and settings.
- **Space** jumps, **Ctrl** dodges, **Shift+Ctrl** rolls, **G** cancels an archer draw, and **Q** switches archer weapons. Mercenary uses **F** for the butt strike and **right mouse** to parry. Use Settings → Controls to rebind and Settings → Battle to set the opponent.
- The Windows build path for 1.2 is `Unity/Builds/Windows-1.2/Knight vs Archer.exe`. The build menu is **Knight vs Archer → Build Windows**.
- The smoke test uses `-batchmode -nographics -kva-smoke`. Logs should end in `KVA native smoke: PASS`.

## Notes and history

The two Markdown notes in `Notes/` are the source of truth. The local Obsidian vault opens that same directory through its `Knight vs Archer` folder. Edits from either side affect the same files. Git tracks the Unity source, Blender source, changelog, and project memory. Unity’s generated Library and build output are ignored.
