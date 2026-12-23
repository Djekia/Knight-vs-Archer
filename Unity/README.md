# Knight vs Archer · Unity edition

Open `Builds/Windows-<version>/Knight vs Archer.exe` to play; the newest `Windows-*` folder is the current build. Keep the executable and its adjacent files together. This is a standalone Windows x64 Unity player.

To edit the game, open this folder as a Unity project in **6000.6.8f1**. Open **Assets/KnightVsArcher/Scenes/Duel.unity** and press Play. To rebuild on Windows, use **Knight vs Archer → Build Windows** from the Unity editor menu. The build lands in `Builds/Windows-<version>/`. The version is typed once, as `version` in `Assets/KnightVsArcher/Editor/WindowsBuild.cs`, which also writes it to Player Settings.

## Lion Knight

Select Lion Knight in the bottom-right fighter slot. He has 150 health, 110 stamina and 90 shield points on default settings. He moves faster than the original Knight and uses the same directional controls. His Gauntlet opponents are the Axeman, Archer, Mercenary and Knight.

## Elmin

Select Elmin in the bottom row. At default settings he has 190 health and 115 stamina. He has no armor or shield. Get inside the opponent's reach before throwing a punch.

- Choose left or right and click for hooks, up for an overhand or down for an uppercut. Hold right mouse and match the incoming direction to guard. Click after a parry for a check hook. Sprint forward and click for a rush.
- 1 throws an overhand, 2 lands a body shot that drains 8 stamina, 3 throws a cross, 4 throws a haymaker and 5 jabs. F performs a two-handed shove.
- Try 5, 3, then 4. Land two alternating hits within 1.85 seconds, then land an uppercut or haymaker before Momentum fades. The finisher adds 12 damage and restores 10 stamina. Taking damage interrupts the chain.

## Fighter stats and damage spread

Every landed blow rolls within ±10% of its listed damage. The defaults below are the 2.0.1 balance values; all health and stamina values can be changed in Settings → Battle. Armor reduces damage to that body part (head / torso / arm / leg). Shield strength is a share of the Shield slider.

| Fighter | Health | Stamina | Shield | Armor H/T/A/L | Sprint / run (m/s) | Feel |
| --- | --- | --- | --- | --- | --- | --- |
| Knight | 150 | 110 | 100% | .51/.48/.29/.33 | 5.74 / 3.52 | Balanced longsword; the best thrust and riposte of the swords. |
| Lion Knight | 150 | 110 | 90% | .50/.44/.28/.32 | 5.90 / 3.74 | Heavy falchion: the hardest-hitting sword table, with a slightly shorter thrust. |
| Axeman | 150 | 120 | 80% | .42/.36/.24/.28 | 5.90 / 3.62 | Short reach, heavy axe heads, strong overhead chop and heavy cut. |
| Mercenary | 120 | 105 | none | .44/.36/.24/.29 | 6.00 / 3.82 | Longest reach (pollaxe) and heaviest blows; braces one light hit for 9 stamina. |
| Huscarl | 130 | 115 | none | .39/.20/.16/.12 | 6.10 / 3.95 | Heavy falchion: longer and harder than the Swordsman, slower to recover. |
| Swordsman | 100 | 120 | none | .12/.22/.12/.14 | 6.40 / 4.20 | Fastest melee cuts, cheapest swings, lowest damage per hit. |
| Elmin | 190 | 115 | none | none | 6.20 / 3.90 | Bare-knuckle brawler with 190 health, no armor and Momentum chains. |
| Archer | 110 | 120 | none | .09/.19/.10/.12 | 6.55 / 4.36 | Quickest fighter; longbow at range, weak sidearm in a clinch (65% melee). |
| Crossbowman | 110 | 100 | none | .16/.30/.14/.16 | 6.30 / 4.12 | Slow span, flat armour-piercing bolt; the better swordsman of the two ranged hands (80% melee). |

Shielded heavies beat archers, archers beat the unshielded swordsmen, the pollaxe out-reaches the falchion and the Swordsman out-cuts the Huscarl. Existing saves keep custom values; settings still equal to a pre-2.0.1 default move to the new default.

## Court bard and round endings

The musician on the eastern platform has 50 HP. Turn off target lock (T by default) to face him freely. His remaining health appears after a hit. His death silences the performance until the next round, including in training. It does not count as a duel victory or add damage to your score.

Fighters now stagger, drop and settle on the ground. You hear a short musical cue for victory or defeat and a separate landing sound. The combat volume slider controls these sounds.

## Reset to defaults

Select **Reset to defaults** in the top right of Settings, then choose **Reset all settings** to confirm. Cancel or press Escape to go back. The reset saves immediately and includes all five tabs. Match history and Gauntlet records are preserved. A paused round keeps its existing rules until you start a new match. For controls alone, use **Controls → Reset keybindings**.

## Settings sliders

Drag the handle left or right, or select a point on the track. Scroll up or right over a slider to raise its value, or down or left to lower it. Audio changes in 1% steps. Scroll over labels or empty space to move through long settings pages. Once a slider has focus, use the arrow keys for small changes and Home or End for the limits.

## Display and frame rate

Open **Settings → Graphics** from the main menu or pause screen. Click **Display mode** to cycle through Windowed, Fullscreen (exclusive) and Borderless fullscreen. Both fullscreen modes use the current display resolution. VSync starts on with a 60 FPS target. The synchronized rate depends on the monitor. Turn off **VSync** to choose 15, 30, 60, 120 or Unlimited under **FPS cap**. Switching VSync back on keeps your manual cap for later. These settings apply immediately and save when you leave settings.

## Starting a duel

Select one of the nine fighters, then click the battleground or opponent to cycle through available choices. **Begin duel** starts the selected match. **Training** uses the selected fighter. **Watch AI battle** follows the Knight against the configured spectator rival.

## Gauntlet and training

Choose **Gauntlet** to fight in four arenas with different opponents and weather. The fighters start 10, 20, 15 and 13 meters apart in stage order. A win carries remaining health into camp. Rest restores 50% of maximum health, while training restores 18% and adds 15 maximum stamina for the rest of the run. Supplies and shields refresh each stage. Your best score is saved separately for each fighter. A loss, draw or exit ends the run. The pause menu lets you restart from stage one.

In **Training**, pause to enable a moving target or sparring AI. Throughout the arenas, two gold-marked provision chests each restore up to 28 stamina once per round. Walk over one when missing at least 10 stamina.

## Directional combat

Flick the mouse while locked on or use the arrow keys in either camera control mode. Gold marks your selected direction. Left and right sweep from opposite sides, up cuts overhead and down rises from below. Your fighter's resting pose also follows the selected direction — the weapon or lead fist leans toward that line even before you attack — so the chosen cut is always visible. A red outer mark shows an incoming attack. The attacker's weapon also leans toward the coming line during the wind-up — right, left, up or down — before the cut starts, so the direction can be read from the pose. The defending AI watches for that wind-up and raises its guard in time to answer a telegraphed cut. Match the red mark's position and hold guard. The inner mark turns green while guarding. Sword and pollaxe parries require a match. A misplaced shield can still physically block but costs more durability and stamina and gives no counter.

Raise a matching guard within 180 ms of melee contact to reduce the stamina cost and stagger the attacker. Press the normal attack during the riposte prompt, even while holding guard. Press an attack during the last 160 ms of recovery to queue one follow-up.

Rest between exchanges to recover stamina. Standing still recovers 22 points per second, moving recovers 14 and holding guard recovers 3 at the default recovery setting. Dropping below 9 locks out sprinting until stamina reaches 26. A fully drawn bow costs 5 points per second.

## Controls

| Input | Action |
| --- | --- |
| Left Alt | Walk slowly while moving |
| W A S D | Move or circle a locked target |
| Mouse flick while locked / arrow keys | Choose attack or guard direction |
| Left mouse | Cut from the selected direction. Sprint forward with left selected for a running cut. Press during the riposte prompt to counter. |
| Left mouse as Archer or Crossbowman | Hold to draw, release to fire. Tap for a light shot. Right mouse is optional for aiming. |
| Right mouse | Raise shield, aim bow or crossbow, or parry with an unshielded blade |
| G | Cancel a bow draw or feint during the first 78% of a melee wind-up, except counters and running attacks |
| 1 / 2 / 3 / 4 / 5 | Vertical, diagonal, thrust, heavy, and quick attacks |
| F / Q | Shield bash as Knight or Axeman, pommel strike as Swordsman, pollaxe butt strike as Mercenary / switch weapon as Archer or Crossbowman |
| Shift / Space / Ctrl | Sprint / jump / directional dodge. Hold Shift and press Ctrl to roll. |
| T / C | Melee target lock / camera mode |
| V / X | Slow motion / arrow camera |
| R / Esc | Restart / pause |

In Spectator mode, **C** toggles free flight and cinematic view. **E** climbs and **Z** descends. In Training, pause to switch fighters or enable sparring. Settings and keyboard or mouse bindings are stored locally.

Choose **Mercenary** to use the two-handed pollaxe. **Left click** sweeps, **1** chops overhead, **3** thrusts with the spike, **F** strikes with the butt at close range, and **right mouse** parries melee attacks. Use **Settings → Battle → Opponent** to choose any of the other eight fighters as your rival, including in Spectator mode.

The **Axeman** carries a bearded axe and a round shield. He fights like the Knight with shorter reach, a lighter round shield (80% of the shield slider), leather-and-mail armor and a heavier axe move set built around overhead chops and heavy cuts. The **Swordsman** has no shield: it is the fastest fighter, parries with the falchion, and uses **F** for a pommel strike. The **Crossbowman** spans the crossbow slowly, then fires a flat, armour-piercing bolt that does not ricochet and pierces 60% of armor; arrows pierce 22% of the draw. **Q** switches to the short sword. Bolts are counted separately from arrows in Settings → Battle.

The Mercenary automatically spends 9 stamina to absorb one light interruption during a committed swing. Damage still applies. The field guide is available from the main and pause menus.

## Project layout

- **DuelGame.cs** owns round flow, projectile and melee casts, statistics, and replay.
- **Fighter.cs** handles Rigidbody locomotion, stamina, hit regions, shields, and attacks.
- **DuelBrain.cs** holds difficulty-dependent tactical decisions.
- **DuelArena.cs** builds four arena layouts with PhysX boundaries, weather, and time-of-day lighting.
- **BipedSkin.cs** retargets the skinned Knight, Mercenary, and Archer to live joint goals. The sword, shield, pollaxe, and archer’s longbow use the exported equipment geometry with the game’s weapon pivots. The Knight’s sword is seated in the gauntlet palm (grip point and axis taken from the rig’s rest pose) and its wrist follows the blade. Armored materials carry a generated forge-grain normal and gloss detail map. **PollaxePose.cs** shares weapon poses between the two-handed rig and the hit sweeps.
- **DuelGait.cs** computes planted steps, two-bone IK targets, jump poses, and landing compression. **FighterModel.cs** animates the rigged Archer (body from `Model Preview/company.py` and bow from `Model Preview/rig_archer.py`, driven by the game's gait and hand targets) while keeping the live bow string, nock arrow, ammo quiver, and scabbard sword procedural — including nocking, draw, and recovery. If the Archer FBXs are missing it falls back to the original primitive-built archer.
- **ArmoryDisplay.cs** stages the menu’s live armory scene. **DuelInterface.cs** draws the tournament broadside and the controls.
- **DuelRules.cs** contains tunable attacks, fighter defaults, and input settings.
- **DuelPost.cs** and its shader implement lightweight depth-based occlusion and camera-motion blur in the built-in render pipeline.

The game uses physics-driven pose animation. The Knight’s editable Blender rig includes six named FK clips in the Action Editor. The Mercenary rig has 65 bones, including articulated fingers, optional hand and foot IK controls, and nine named clips. The Blender clips can be inspected and edited independently of the game’s live pose solver. Character hit regions and arrow penetration are gameplay approximations.

The new Archer, Axeman, Swordsman and Crossbowman share the skeleton in `Model Preview/ranger_skeleton.py`. Run Blender with `--background --python "Model Preview/company.py"` to regenerate the four editable scenes in `Model Preview/Company` and their `*_Company.fbx` bodies in Unity. Append `-- Swordsman Axeman` to regenerate just those two characters. Save hand edits elsewhere before regenerating. Run the Windows player with `-kva-gallery -kva-portraits` for character close-ups and directional guards. Use `-kva-gallery -kva-guard-study` to capture 300 frames at 0.02 seconds per sample to `kva-guard-study` in the system temporary directory. Use `-kva-gallery -kva-wrist-study` for the Swordsman idle and running close-up in `kva-wrist-study`. Playback at 25 fps shows the transitions at half speed. To regenerate the Mercenary armour from the mesh generator, append `--refresh-armour` after the project path in the Mercenary rig command. This replaces the generated body in the refined scene before rigging.

 To regenerate a rig and its Unity FBXs, run Blender with `--background --python "Model Preview/rig_knight.py" -- <project-folder>` or `--background --python "Model Preview/rig_mercenary.py" -- <project-folder>` from the repository root. For the original Archer and its bow, first generate `Model Preview/Archer Generated/Archer_v3.blend` with `archer_generator_v3.py`, then run `--background --python "Model Preview/rig_archer.py" -- "Model Preview/Archer Generated/Archer_v3.blend" "."`. This overwrites the generated rig and FBXs.

## Music

The two stereo tracks stream from CombatAudio. See [Music Credits.txt](Music%20Credits.txt) for sources and licensing. The build copies these credits alongside the Windows executable.

## Combat audio

The two recordings live under `Assets/KnightVsArcher/Resources/CombatAudio/`. The build imports them as mono PCM for spatial playback.

- `SwordMetal.mp3` comes from the supplied Zapsplat recording `zapsplat_warfare_sword_strike_metal_could_be_shield_vibration_008_44502.mp3`.
- `PollaxeHit.wav` comes from the supplied liamg_sfx recording `322175__liamg_sfx__axe-impact-3.wav`.

## Smoke test

The checks run on the project's compiled scripts inside the editor, so no player build is needed. Choose **Knight vs Archer → Run smoke test** from the editor menu, or run it headlessly:

```powershell
& 'C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Unity.exe' -batchmode -nographics -projectPath . -executeMethod KnightVsArcher.SmokeTest.Run -logFile "$env:TEMP\kva-editor-smoke.log"
```

The test covers all nine fighters (including the Archer's generated skinned rig), pollaxe active frames and parries, selectable opponents, jumping, bow draw and release, the Axeman's shield block, the Swordsman's parry, the crossbow's span and bolt damage, the wind-up telegraph poses, the resting stance in every direction, the Knight's palm-to-grip fit and wrist follow, the AI's wind-up guard read, the ±10% damage spread, the 2.0.0 and 2.0.1 save migrations, AI combat, results, and replay. It reports pass or failure to the log, ends in `KVA native smoke: PASS`, and exits with code 0, or 3 when a check fails or the run stalls.

To check a finished build instead, run its player with the same checks. The newest `Windows-*` folder is the current build:

```powershell
$build = Get-ChildItem '.\Builds' -Directory -Filter 'Windows-*' | Sort-Object { [version]($_.Name -replace 'Windows-','') } | Select-Object -Last 1
& "$($build.FullName)\Knight vs Archer.exe" -batchmode -nographics -kva-smoke -logFile "$env:TEMP\kva-native-smoke.log"
```


Use `-batchmode -nographics -kva-balance` for 72 seeded AI matches across all venues and standard starting distances. Add `-kva-lion` (84 matches) or `-kva-elmin` (72 matches) for those rosters, or `-kva-matrix` for the full round robin (570 matches: every ordered melee pairing plus both archers). The simulation uses 100 physics steps per second and a 55-second match clock. Use `-kva-gallery` for rendered screenshots, `-kva-gallery -kva-ui` for Elmin's first-person hands looking left and right plus the pause panel, `-kva-gallery -kva-stance` for each melee fighter's resting pose in all four directions (`kva-stance` in the system temporary folder, 760x900 per image) or `-kva-gallery -kva-motion` for a 168-frame side view of the three live rigs under the system temporary folder.
