# Knight vs Archer · Unity edition

Open **Builds/Windows-1.1/Knight vs Archer.exe** to play. Keep the executable and its adjacent files together. This is a standalone Windows x64 Unity player.

To edit the game, open this folder as a Unity project in **6000.6.8f1**. Open **Assets/KnightVsArcher/Scenes/Duel.unity** and press Play. To rebuild on Windows, use **Knight vs Archer → Build Windows** from the Unity editor menu.

## Controls

| Input | Action |
| --- | --- |
| W A S D and mouse | Move and aim |
| Left mouse | Slash. Sprint for a running cut or attack immediately after a block for a riposte. |
| Left mouse as Archer with bow | Hold to draw, release to fire |
| Right mouse | Raise shield, aim bow, or parry with short sword |
| G | Cancel the current bow draw |
| 1 / 2 / 3 / 4 / 5 | Vertical, diagonal, thrust, heavy, and quick attacks |
| F / Q | Shield bash as Knight / switch weapon as Archer |
| Shift / Space / Ctrl | Sprint / jump / directional dodge. Hold Shift and press Ctrl to roll. |
| T / C | Knight target lock / camera mode |
| V / X | Slow motion / arrow camera |
| R / Esc | Restart / pause |

In Spectator mode, **C** toggles free flight and cinematic view. **E** climbs and **Z** descends. In Training, pause to switch fighters or enable sparring. Settings and keyboard or mouse bindings are stored locally.

## Project layout

- **DuelGame.cs** owns round flow, projectile and melee casts, statistics, and replay.
- **Fighter.cs** handles Rigidbody locomotion, stamina, hit regions, shields, and attacks.
- **DuelBrain.cs** holds difficulty-dependent tactical decisions.
- **DuelArena.cs** builds four arena layouts with PhysX boundaries, weather, and time-of-day lighting.
- **GothicSkin.cs** retargets the authored Gothic Knight’s skinned armor and cape to the live joint goals. The sword and shield use the model’s exported geometry with the game’s weapon pivots.
- **DuelGait.cs** computes planted steps, two-bone IK targets, jump poses, and landing compression. **FighterModel.cs** builds and animates the archer, including nocking, bow flex, draw and recovery.
- **ArmoryDisplay.cs** stages the menu’s live armory scene. **DuelInterface.cs** draws the tournament broadside and the controls.
- **DuelRules.cs** contains tunable attacks, fighter defaults, and input settings.
- **DuelPost.cs** and its shader implement lightweight depth-based occlusion and camera-motion blur in the built-in render pipeline.

The game uses physics-driven pose animation. The editable Blender rig includes six named FK clips in the Action Editor. Its optional IK controls are in the armature’s **Controls • optional IK** bone collection. The Blender clips can be inspected and edited independently of the game’s live pose solver. Character hit regions and arrow penetration are gameplay approximations.

The rig opens on the idle action. To regenerate the Unity FBXs from the original model, run Blender with `--background --python "Model Preview/rig_knight.py" -- <project-folder>` from the repository root. This overwrites the generated rig and FBXs.

## Native smoke test

```powershell
& '.\Builds\Windows-1.1\Knight vs Archer.exe' -batchmode -nographics -kva-smoke -logFile "$env:TEMP\kva-native-smoke.log"
```

The player checks spawning distances, knight skin import, the archer’s running and jump-to-land transition, draw cancellation and release, shield and body hits, sword timing, AI combat, results, and replay. It reports pass or failure to the log and exits automatically.
