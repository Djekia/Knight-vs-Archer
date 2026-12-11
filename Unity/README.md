
# Knight vs Archer · Unity edition

Open **Builds/Windows/Knight vs Archer.exe** to play. Keep the executable and its adjacent files together. This is a standalone Windows x64 Unity player.

To edit the game, open this folder as a Unity project in **6000.6.8f1**. Open **Assets/KnightVsArcher/Scenes/Duel.unity** and press Play. To rebuild on Windows, use **Knight vs Archer → Build Windows** from the Unity editor menu.

## Controls

| Input | Action |
| --- | --- |
| W A S D and mouse | Move and aim |
| Left mouse | Slash. Sprint for a running cut or attack immediately after a block for a riposte. |
| Left mouse as Archer with bow | Hold to draw, release to fire |
| Right mouse | Raise shield, aim bow, or parry with short sword |
| 1 / 2 / 3 / 4 / 5 | Vertical, diagonal, thrust, heavy, and quick attacks |
| F / Q | Shield bash as Knight / switch weapon as Archer |
| Shift / Space | Sprint / directional dodge. Hold Shift for a roll. |
| T / C | Knight target lock / camera mode |
| V / X | Slow motion / arrow camera |
| R / Esc | Restart / pause |

In Spectator mode, **C** toggles free flight and cinematic view. **E** climbs and **Z** descends. In Training, pause to switch fighters or enable sparring. Settings and keyboard or mouse bindings are stored locally.

## Project layout

- **DuelGame.cs** owns round flow, projectile and melee casts, statistics, and replay.
- **Fighter.cs** handles Rigidbody locomotion, stamina, hit regions, shields, and attacks.
- **DuelBrain.cs** holds difficulty-dependent tactical decisions.
- **DuelArena.cs** builds four arena layouts with PhysX boundaries, weather, and time-of-day lighting.
- **FighterModel.cs** builds procedural articulated character meshes, weapons, and cloth. To replace the art with authored rigs, mount a retargetable rig beneath `Figure` and drive its poses from the same state. Keep the weapon endpoints, shield collider, and per-region colliders synchronized when changing animations.
- **DuelRules.cs** contains tunable attacks, fighter defaults, and input settings.
- **DuelPost.cs** and its shader implement lightweight depth-based occlusion and camera-motion blur in the built-in render pipeline.

The project uses original procedural models and pose animation. Character hit regions and arrow penetration are gameplay approximations. Death uses a procedural fall and dropped equipment. Ragdolls, cinematic depth of field, and licensed motion capture are outside the current implementation.

## Native smoke test

```powershell
& '.\Builds\Windows\Knight vs Archer.exe' -batchmode -nographics -kva-smoke -logFile "$env:TEMP\kva-native-smoke.log"
```

The player checks configured spawning distances, a swept arrow striking a raised shield, an unblocked body hit, sword timing, AI combat, results, and replay. It reports pass or failure to the log and exits automatically.
