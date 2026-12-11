# Knight vs Archer · Unity edition

Open **Builds/Windows-1.2/Knight vs Archer.exe** to play. Keep the executable and its adjacent files together. This is a standalone Windows x64 Unity player.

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
| F / Q | Shield bash as Knight, pollaxe butt strike as Mercenary / switch weapon as Archer |
| Shift / Space / Ctrl | Sprint / jump / directional dodge. Hold Shift and press Ctrl to roll. |
| T / C | Knight and Mercenary target lock / camera mode |
| V / X | Slow motion / arrow camera |
| R / Esc | Restart / pause |

In Spectator mode, **C** toggles free flight and cinematic view. **E** climbs and **Z** descends. In Training, pause to switch fighters or enable sparring. Settings and keyboard or mouse bindings are stored locally.

Choose **Play as Mercenary** to use the two-handed pollaxe. **Left click** sweeps, **1** chops overhead, **3** thrusts with the spike, **F** strikes with the butt at close range, and **right mouse** parries melee attacks. Use **Settings → Battle → Opponent** to choose the Knight or Archer. You can also choose the Mercenary as an AI opponent, including in Spectator mode.

## Project layout

- **DuelGame.cs** owns round flow, projectile and melee casts, statistics, and replay.
- **Fighter.cs** handles Rigidbody locomotion, stamina, hit regions, shields, and attacks.
- **DuelBrain.cs** holds difficulty-dependent tactical decisions.
- **DuelArena.cs** builds four arena layouts with PhysX boundaries, weather, and time-of-day lighting.
- **BipedSkin.cs** retargets the skinned Knight and Mercenary to live joint goals. The sword, shield, and pollaxe use the exported equipment geometry with the game’s weapon pivots. **PollaxePose.cs** shares weapon poses between the two-handed rig and the hit sweeps.
- **DuelGait.cs** computes planted steps, two-bone IK targets, jump poses, and landing compression. **FighterModel.cs** builds and animates the archer, including nocking, bow flex, draw and recovery.
- **ArmoryDisplay.cs** stages the menu’s live armory scene. **DuelInterface.cs** draws the tournament broadside and the controls.
- **DuelRules.cs** contains tunable attacks, fighter defaults, and input settings.
- **DuelPost.cs** and its shader implement lightweight depth-based occlusion and camera-motion blur in the built-in render pipeline.

The game uses physics-driven pose animation. The Knight’s editable Blender rig includes six named FK clips in the Action Editor. The Mercenary rig has 65 bones, including articulated fingers, optional hand and foot IK controls, and nine named clips. The Blender clips can be inspected and edited independently of the game’s live pose solver. Character hit regions and arrow penetration are gameplay approximations.

Both rigs open on their idle action. To regenerate a rig and its Unity FBXs, run Blender with `--background --python "Model Preview/rig_knight.py" -- <project-folder>` or `--background --python "Model Preview/rig_mercenary.py" -- <project-folder>` from the repository root. This overwrites the generated rig and FBXs.

## Native smoke test

```powershell
& '.\Builds\Windows-1.2\Knight vs Archer.exe' -batchmode -nographics -kva-smoke -logFile "$env:TEMP\kva-native-smoke.log"
```

The test covers all three fighters, pollaxe active frames and parries, selectable opponents, jumping, bow draw and release, AI combat, results, and replay. It reports pass or failure to the log and exits automatically.
