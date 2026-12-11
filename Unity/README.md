# Knight vs Archer · Unity edition

Open **Builds/Windows-1.5.0/Knight vs Archer.exe** to play. Keep the executable and its adjacent files together. This is a standalone Windows x64 Unity player.

To edit the game, open this folder as a Unity project in **6000.6.8f1**. Open **Assets/KnightVsArcher/Scenes/Duel.unity** and press Play. To rebuild on Windows, use **Knight vs Archer → Build Windows** from the Unity editor menu.

## Starting a duel

Select a fighter, then click the battleground or opponent to cycle through available choices. **Begin duel** starts the selected match. **Training** uses the selected fighter. **Watch AI battle** follows the Knight against the configured spectator rival.

## Directional combat

Flick the mouse while locked on or use the arrow keys in either camera control mode. Gold marks your selected direction. Left and right sweep from opposite sides, up cuts overhead and down rises from below. A red outer mark shows an incoming attack. Match its position and hold guard. The inner mark turns green while guarding. Sword and pollaxe parries require a match. A misplaced shield can still physically block but costs more durability and stamina and gives no counter.

Raise a matching guard within 180 ms of melee contact to reduce the stamina cost and stagger the attacker. Press the normal attack during the riposte prompt, even while holding guard. Press an attack during the last 160 ms of recovery to queue one follow-up.

Rest between exchanges to recover stamina. Standing still recovers 22 points per second, moving recovers 14 and holding guard recovers 3 at the default recovery setting. Dropping below 9 locks out sprinting until stamina reaches 26. A fully drawn bow costs 5 points per second.

## Controls

| Input | Action |
| --- | --- |
| W A S D | Move or circle a locked target |
| Mouse flick while locked / arrow keys | Choose attack or guard direction |
| Left mouse | Cut from the selected direction. Sprint forward with left selected for a running cut. Press during the riposte prompt to counter. |
| Left mouse as Archer with bow | Hold to draw, release to fire |
| Right mouse | Raise shield, aim bow, or parry with short sword |
| G | Cancel the current bow draw |
| 1 / 2 / 3 / 4 / 5 | Vertical, diagonal, thrust, heavy, and quick attacks |
| F / Q | Shield bash as Knight, pollaxe butt strike as Mercenary / switch weapon as Archer |
| Shift / Space / Ctrl | Sprint / jump / directional dodge. Hold Shift and press Ctrl to roll. |
| T / C | Melee target lock / camera mode |
| V / X | Slow motion / arrow camera |
| R / Esc | Restart / pause |

In Spectator mode, **C** toggles free flight and cinematic view. **E** climbs and **Z** descends. In Training, pause to switch fighters or enable sparring. Settings and keyboard or mouse bindings are stored locally.

Choose **Mercenary** to use the two-handed pollaxe. **Left click** sweeps, **1** chops overhead, **3** thrusts with the spike, **F** strikes with the butt at close range, and **right mouse** parries melee attacks. Use **Settings → Battle → Opponent** to choose the Knight or Archer. You can also choose the Mercenary as an AI opponent, including in Spectator mode.

## Project layout

- **DuelGame.cs** owns round flow, projectile and melee casts, statistics, and replay.
- **Fighter.cs** handles Rigidbody locomotion, stamina, hit regions, shields, and attacks.
- **DuelBrain.cs** holds difficulty-dependent tactical decisions.
- **DuelArena.cs** builds four arena layouts with PhysX boundaries, weather, and time-of-day lighting.
- **BipedSkin.cs** retargets the skinned Knight, Mercenary, and Archer to live joint goals. The sword, shield, pollaxe, and archer’s longbow use the exported equipment geometry with the game’s weapon pivots. **PollaxePose.cs** shares weapon poses between the two-handed rig and the hit sweeps.
- **DuelGait.cs** computes planted steps, two-bone IK targets, jump poses, and landing compression. **FighterModel.cs** animates the rigged Archer (generated body/bow via `Model Preview/rig_archer.py`, driven by the game's gait and hand targets) while keeping the live bow string, nock arrow, ammo quiver, and scabbard sword procedural — including nocking, draw, and recovery. If the Archer FBXs are missing it falls back to the original primitive-built archer.
- **ArmoryDisplay.cs** stages the menu’s live armory scene. **DuelInterface.cs** draws the tournament broadside and the controls.
- **DuelRules.cs** contains tunable attacks, fighter defaults, and input settings.
- **DuelPost.cs** and its shader implement lightweight depth-based occlusion and camera-motion blur in the built-in render pipeline.

The game uses physics-driven pose animation. The Knight’s editable Blender rig includes six named FK clips in the Action Editor. The Mercenary rig has 65 bones, including articulated fingers, optional hand and foot IK controls, and nine named clips. The Blender clips can be inspected and edited independently of the game’s live pose solver. Character hit regions and arrow penetration are gameplay approximations.

All three rigs open on their idle action. To regenerate a rig and its Unity FBXs, run Blender with `--background --python "Model Preview/rig_knight.py" -- <project-folder>` or `--background --python "Model Preview/rig_mercenary.py" -- <project-folder>` from the repository root. For the Archer, first generate `Model Preview/Archer Generated/Archer_v3.blend` with `archer_generator_v3.py`, then run `--background --python "Model Preview/rig_archer.py" -- "Model Preview/Archer Generated/Archer_v3.blend" "."`. This overwrites the generated rig and FBXs.

## Combat audio

The two recordings live under `Assets/KnightVsArcher/Resources/CombatAudio/`. The build imports them as mono PCM for spatial playback.

- `SwordMetal.mp3` comes from the supplied Zapsplat recording `zapsplat_warfare_sword_strike_metal_could_be_shield_vibration_008_44502.mp3`.
- `PollaxeHit.wav` comes from the supplied liamg_sfx recording `322175__liamg_sfx__axe-impact-3.wav`.

## Native smoke test

```powershell
& '.\Builds\Windows-1.5.0\Knight vs Archer.exe' -batchmode -nographics -kva-smoke -logFile "$env:TEMP\kva-native-smoke.log"
```

The test covers all three fighters (including the Archer's generated skinned rig), pollaxe active frames and parries, selectable opponents, jumping, bow draw and release, AI combat, results, and replay. It reports pass or failure to the log and exits automatically.
