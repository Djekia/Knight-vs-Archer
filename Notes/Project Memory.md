---
tags: [knight-vs-archer, project-memory]
---

# Knight vs Archer project memory

[[CHANGELOG|Changelog]]

## Current project

The standalone game is a Windows x64 Unity project in `Unity/`. The scene is `Unity/Assets/KnightVsArcher/Scenes/Duel.unity`, and the editor version is **6000.6.8f1**.

- The Gothic Knight and Mercenary editable rigs and regeneration scripts live in `Model Preview/`. The rigged FBXs and equipment export to Unity’s `Resources/Characters/`.
- `DuelGait.cs` calculates directional steps, airborne stance, and landing. `Fighter.cs` owns foot contact, jump impulse, stamina, and bow state. `BipedSkin.cs` retargets the skinned Knight and Mercenary to the live joint goals. `PollaxePose.cs` is shared by weapon visuals and collision timing.
- `FighterModel.cs` poses the rigged Archer (generated body/bow from `Model Preview/rig_archer.py`, driven via `BipedSkin`) plus the live arrow, string, and procedural quiver/scabbard; it falls back to the original primitive-built archer if the FBXs are missing. `ArmoryDisplay.cs` stages the live menu backdrop. `DuelInterface.cs` draws the fighter and arena selector, HUD, and settings.
- **Space** jumps, **Ctrl** dodges, **Shift+Ctrl** rolls, **G** cancels an archer draw, and **Q** switches archer weapons. Mercenary uses **F** for the butt strike and **right mouse** to parry. Use Settings → Controls to rebind and Settings → Battle to set the opponent.
- The current Windows build is `Unity/Builds/Windows-1.5.0/Knight vs Archer.exe`. The build menu is **Knight vs Archer → Build Windows**.
- The two supplied melee recordings are in `Unity/Assets/KnightVsArcher/Resources/CombatAudio/`. `DuelGame.cs` routes confirmed melee contacts and `DuelAudio.cs` handles spatial playback and sample lead-in.
- The smoke test uses `-batchmode -nographics -kva-smoke`. Logs should end in `KVA native smoke: PASS`.

- In 1.4, the four flank obstacles use world colliders in DuelArena. DuelBrain steers around them. DuelGame checks for obstructions before resolving melee damage.
- Run the standalone player with `-kva-gallery` to save previews of all three fighters, settings and the four venues in the Windows temporary folder.

- In 1.5, DuelRules maps four directions to techniques. DuelGame reads mouse flicks and arrow bindings, tracks relative movement between swing samples and displays contact outcomes through DuelInterface. The native tests cover both directions of orbit, all three fighters, matched guards, misses and sprinting.

## Notes and history

The two Markdown notes in `Notes/` are the source of truth. The local Obsidian vault opens that same directory through its `Knight vs Archer` folder. Edits from either side affect the same files. Git tracks the Unity source, Blender source, changelog, and project memory. Unity’s generated Library and build output are ignored.
