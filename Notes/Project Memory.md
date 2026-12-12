---
tags: [knight-vs-archer, project-memory]
---

# Knight vs Archer project memory

[[CHANGELOG|Changelog]]

## 1.6.1 combat regression notes

Preserve bow press and release events across physics steps in DuelGame.SampleDraw. Initial sphere overlaps can return a contact at the world origin. Use the closest collider point before checking for cover. DuelSmoke tests circling at 0.72 m and 1.21 m, a close parry, sustained draw and rapid taps.

## Current project

The standalone game is a Windows x64 Unity project in `Unity/`. The scene is `Unity/Assets/KnightVsArcher/Scenes/Duel.unity`, and the editor version is **6000.6.8f1**.

- The Gothic Knight, Mercenary and Archer editable rigs and regeneration scripts live in `Model Preview/`. The generated archer scene, its two generator scripts and its exports are in `Model Preview/Archer Generated/`; `Model Preview/rig_archer.py` turns `Archer_v3.blend` into the rigged FBXs. The rigged FBXs and equipment export to Unity’s `Resources/Characters/`.
- `DuelGait.cs` calculates directional steps, airborne stance, and landing. `Fighter.cs` owns foot contact, jump impulse, stamina, and bow state. `BipedSkin.cs` retargets the skinned Knight, Mercenary and Archer to the live joint goals. `PollaxePose.cs` is shared by weapon visuals and collision timing.
- `FighterModel.cs` poses the rigged Archer (generated body/bow from `Model Preview/rig_archer.py`, driven via `BipedSkin`) plus the live arrow, string, and procedural quiver/scabbard; it falls back to the original primitive-built archer if the FBXs are missing. `ArmoryDisplay.cs` stages the live menu backdrop. `DuelInterface.cs` draws the fighter and arena selector, HUD, and settings.
- **Space** jumps, **Ctrl** dodges, **Shift+Ctrl** rolls, **G** cancels an archer draw, and **Q** switches archer weapons. Mercenary uses **F** for the butt strike and **right mouse** to parry. Use Settings → Controls to rebind and Settings → Battle to set the opponent.
- The current Windows build is `Unity/Builds/Windows-1.6.1/Knight vs Archer.exe`. The build menu is **Knight vs Archer → Build Windows**.
- The two supplied melee recordings are in `Unity/Assets/KnightVsArcher/Resources/CombatAudio/`. `DuelGame.cs` routes confirmed melee contacts and `DuelAudio.cs` handles spatial playback and sample lead-in.
- The smoke test uses `-batchmode -nographics -kva-smoke`. Logs should end in `KVA native smoke: PASS`.

- In 1.4, the four flank obstacles use world colliders in DuelArena. DuelBrain steers around them. DuelGame checks for obstructions before resolving melee damage.
- Run the standalone player with `-kva-gallery` to save previews of all three fighters, settings and the four venues in the Windows temporary folder.

- In 1.5, DuelRules maps four directions to techniques. DuelGame reads mouse flicks and arrow bindings, tracks relative movement between swing samples and displays contact outcomes through DuelInterface. The native tests cover both directions of orbit, all three fighters, matched guards, misses and sprinting.

- In 1.6, Gauntlet in DuelRules owns the four-stage run. Left Alt walks and G feints early. DuelArena generates mirrored camps and two supply chests. DuelAudio streams the two credited music tracks.
- The native benchmark runs with `-batchmode -nographics -kva-balance`. Use `-kva-gallery -kva-motion` for a 24 fps rig comparison. The rendered MP4 lives in the current Windows build's Previews folder.

## Notes and history

The two Markdown notes in `Notes/` are the source of truth. The Obsidian vault is `E:\Obsidiann`, and its `Knight vs Archer` folder is a symlink to this `Notes/` directory, so there is one copy of each note and edits from either side affect the same files. Git tracks the Unity source, Blender source, changelog, and project memory. Unity’s generated Library and build output are ignored.
