---
tags: [knight-vs-archer, project-memory]
---

# Knight vs Archer project memory

[[CHANGELOG|Changelog]]

## Poses, Axeman and balance (2.0.0)

Holds: `DuelRules.Hold(Grip, Yaw, Lift, Length)` with `SwordStance(Line, shield, knight)` and `SwordWindup(Line, shield, knight)` gives the sword grip near the body and the blade direction per guard line. `Fighter.HoldPose` converts a hold into hand/tip targets and is used by `StanceTarget`, `CuePose` (settle starts at 52% of the wind-up) and by `BipedSkin.PoseFalchion`/`PoseToolArm`, `FighterModel.Carry` for the single-edged fighters. `Fighter.SweepPose` is the active sweep target for every melee side: shield bearers push the sword hand `sweep*.30f` forward when the cut passes their left side. `Fighter.ShieldOpen` rises at 9/s during a Left-cut wind-up and falls at 6/s; `Fighter.ShieldPose` moves the shield out by `ShieldOpen*(1-GuardBlend)` (right -.16, forward -.06, up +.04, yaw -30). Knight wrist clamp stays 85 degrees.

Axeman: `ShieldPose` has a `viking` branch (idle `right*Lerp(-.38,-.11,GuardBlend)+Facing*Lerp(.25,.58,GuardBlend)`, `y=1.11..1.22`, yaw `-20..0`) and `FighterModel.Pose` adds `shieldTilt=Lerp(-5,0,GuardBlend)*(1-ShieldOpen)` for him. The round shield is procedural in `FighterModel` (`Plate("Shield collision hull", Circle(.41,32), .08)`, rim, bands, seams, ring, cross bars, boss, rivets, back brace) and is not in the FBX. `Model Preview/company.py` adds the brow band, vambraces, pouch and seax when run as `-- Axeman`; it regenerates `Model Preview/Company/Axeman.blend` and `Axeman_Company.fbx` (~99.8k tris). Do not add a mail aventail to the helm; it covers the face like a veil. `-kva-gallery -kva-stance` writes 112 PNGs (640x760) to `%TEMP%\kva-stance`: `{Side}-{Line}{"","-wind","-settle","-hit"}.png` for Knight, Lion, Swordsman, Huscarl, Axeman, Mercenary and Elmin.

Balance: `DuelRules.DamageSpread=.10f` and `Variance()` (Random.Range(.9,1.1)) multiply every landed blow in `DuelGame.Deal` and `HitBard`; arrows and bolts go through `Deal`, so they roll too. `DuelRules.Melee(Side)` scales ranged hands (Crossbowman .80, Archer .65). `DuelSettings.healthVersion=2`; `FromSaved` lifts values that still equal a pre-2.0.0 default to the new default and keeps custom values. Defaults in 2.0.0 (superseded for four fighters in 2.0.1, see above): Knight 150/110, Lion 150/110, Axeman 140/120, Mercenary 115/105, Huscarl 125/115, Swordsman 100/120, Crossbowman 110/100, Archer 110/120, Elmin 180/115. Shields: Lion 90%, Knight 100%, Axeman 80% of the slider. Strike tables: `SwordMoves` (Knight), `LionMoves`, `PollaxeMoves`, `AxeMoves`, `FalchionMoves` (Swordsman), `HuscarlMoves` (split out in 2.0.0), `Fists`, and `Moves` as the ranged fallback. Arrow hits on a shield drain `2+speed*.30f`; bolt `BoltSpeed` is 26..52 with pierce .60; arrow pierce is `.22*Draw`. Crossbow timings in `Fighter.Simulate`: nock 4.2, draw 1.0s, cooldown .80s. Armor (head/torso/arm/leg): Knight .51/.48/.29/.33, Lion .50/.44/.28/.32, Mercenary .44/.36/.24/.29, Axeman .42/.36/.24/.28, Huscarl .39/.20/.16/.12, Swordsman .12/.22/.12/.14, Crossbowman .16/.30/.14/.16, Archer .09/.19/.10/.12, Elmin 0. Speeds (sprint/run): Elmin 6.20/3.90, Lion 5.90/3.74, Axeman 5.90/3.62, Knight 5.74/3.52, Mercenary 6.00/3.82, Huscarl 6.10/3.95, Swordsman 6.40/4.20, Crossbowman 6.30/4.12, Archer 6.55/4.36.

Benchmark: `-kva-balance` (72 matches), `-kva-lion` (84), `-kva-elmin` (72) and `-kva-matrix` (570, every ordered melee pairing plus both archers). The 2.0.0 round-6 matrix: melee overall 43.6% (Huscarl) to 58.6% (Elmin), Knight 57.9, Mercenary 53.6, Lion 52.9, Swordsman 50.0, Axeman 45.0; Archer 42.5%, Crossbowman 37.5% (they beat Mercenary and Swordsman, lose to shields). Single ordered pairings are 10 trials, so treat +-3 as noise. `DuelSmoke` checks the variance spread (4000 samples), the old-default migration and Huscarl 125/115.

## Polish, UI and 2.0.1 health pass (2.0.1)

Health: `DuelSettings.healthVersion=3`. Defaults changed from 2.0.0: Elmin 180->190, Mercenary 115->120, Huscarl 125->130, Axeman 140->150 (Knight 150, Lion 150, Swordsman 100, Archer 110, Crossbowman 110 unchanged). `FromSaved` migrates only values that still equal the 2.0.0 defaults; custom values are kept. `DuelSmoke` checks the migration and the new defaults.

Benchmark 2.0.1 (570-match matrix): Knight 55.7%, Lion 50.7%, Axeman 53.6%, Mercenary 52.9%, Swordsman 45.7%, Huscarl 45.0%, Elmin 59.3%; Archer 40.0%, Crossbowman 37.5%. `-kva-balance` default six pairings: Knight>Archer 10/2, Mercenary<Archer 5/7, Knight<Mercenary 4/8, Axeman>Archer 9/3, Swordsman<Knight 4/8, Crossbowman=Knight 6/6.

Torches: ruined-wall braziers in `DuelArena` stand on the floor: stone base at `p-Vector3.up*2.02f`, iron post `2.02` long at `p-Vector3.up*1.04f`, iron bowl at `p`, with the ember and light unchanged. Never shorten the post below the wall height; ruined walls have courses 1-7.

Elmin hands: `BipedSkin` caches `palmAxis[i]` (figure-local palm vector in the hand bone's frame) for `Side.Elmin`. In the Elmin arm branch the wrist is aimed at the target, then rolled so the palm axis points `(-sign*.90, -.34, -.22)` (projected off the forearm axis, clamped to 110 degrees). `Boxing.Hand` rest is `side*.23, 1.49+bob, side<0?.45:.36`; stance lead/guard goals are `(-.50,1.44,.30)` / `(.50,1.44,.30)`. First-person camera anchor is `y 1.84`, default FOV 66; `DuelCamera.Yaw/Pitch` are degrees.

Huscarl left hand: `Hand_L` fingers were baked 90 degrees forward by the old `rig_freelance.py`. They are now authored straight (wrist z .917, tips z ~.747); `Hand_L` tail is `(0.2638,-0.0474,0.7469)`. Both `Model Preview/Huscarl.blend` and `Resources/Characters/Huscarl_Company.fbx` carry the fix and `rig_freelance.py` no longer bends the hand. The original GLB is not in Downloads; edit the blend directly if more changes are needed.

UI: `DuelInterface` uses Palatino Linotype for display serif and Bahnschrift (fallback Segoe UI) for labels, procedural gradient plates and a 32px diamond texture. Main menu: masthead overline, stacked Knight/vs./Archer title, 2-column fighter cards (256x46, step 48) from `y+204`, battleground/opponent at `y+470`, actions at `y+522`/`y+590`, footer at `y+658`, `VersionStamp()` bottom-right reads `Application.version`. Settings tabs are 136x36 underline tabs at `p.y+102`, step 144; viewport at `p.y+152`, footer at `p.yMax-70`. Pause panel is 440 wide (`448` training / `344` otherwise). `Modal()` adds a double frame and a top diamond gem; all panels share it.

Particles: `DuelFx` (`Runtime/DuelFx.cs`) builds a 64x64 procedural soft glow texture and a cached material cloned from `Resources/DuelParticles` with `_MainTex` set. `DuelGame.CreateEffects`, `Loose` trails and `DuelArena.Air` all use `DuelFx.Material`. Sparks use Stretch with `lengthScale 2.4`, random heat colours, alpha fade and size shrink; ash uses Billboard with size .06-.135, noise swirl, rotation and `Simulate(5.5f)` pre-warm; rain is a fading Stretch with light noise. `-kva-gallery -kva-ui` writes `kva-ui-fp-{center,left,right,left-turn,right-turn}.png` and `kva-ui-pause.png` to the temp folder (first-person Elmin looks around with `View.Lock=false`, pitch 16 degrees).

## Attack telegraph (1.9.7)

`DuelRules.Windup(Line)` returns the held cue angle and height for each guard line (right, left, up, down). `Fighter.CuePose` turns it into hand and tip targets and settles into the true swing start during the last quarter of the wind-up. `BladePose` (Knight, Archer, Crossbowman), `PollaxePose.Sample`, `Boxing.Hand` and `FighterModel.Carry` (single-edged fighters) all use it while `AttackTime < Wind`; active frames `[Wind, Wind + Active]` and the `Sweep` hit path are unchanged, and the pose is continuous at `Wind`. `Fighter.Swings` increments in `BeginStrike` (not on feints). `DuelBrain.Choose` schedules one `readAt` reaction beat inside each wind-up (`Reaction[scale] * .55...95`) so the defender can raise a matching guard, and `Hold` keeps that guard until the swing resolves. `DuelSmoke.Telegraph` and `TelegraphGuard` cover the cue directions, the hand-off at `Wind`, and the AI's wind-up guard rate.

## Resting stance, Knight grip and armor polish (1.9.8)

`DuelRules.Stance(Line)` gives the resting cue (Up `(0,2.10)`, Down `(0,.52)`, Left `(-74,1.44)`, Right `(74,1.44)`). `Fighter.ReadyPose` lerps toward `GuardWeights(GuardLine)` at rate 16; `Fighter.Stance` moves to 1 while `canMove && !Attack.HasValue && DodgeLeft==0 && Swap==0 && !Bow` (4.8 up, 10 down). `StanceTarget`/`StanceBlend` turn it into hand/tip targets. Stance is applied in the **idle base** of `BladePose`, `PollaxePose.Sample` idle, `FighterModel.Carry` and `Boxing.Hand` (lead fist) before the attack branch, so a swing starts from the held pose; `DuelSnapshot` stores `readyPose` and `stance`. `DuelSmoke.Stance` covers all six melee sides in all four lines plus Elmin's lead fist; `DuelSmoke.TelegraphGuard` covers the AI read; the wrist guard-release check sets `sword.Stance=0` before comparing the idle palm. `-kva-gallery -kva-stance` writes `kva-stance/{Side}-{Line}.png` (760x900).

Knight grip: `BipedSkin` derives the gauntlet palm, grip axis and flat from the `Hand_R` rest pose (`KnightRig`, `KnightPalm`, `KnightGrip`, `KnightFlat`, `SwordTip=.949`, `GripCentre=-.005`). `BipedSkin.Pose(..., Vector3? swordAim)` rotates `Hand_R` toward the aim (clamped at 85 degrees); `FighterModel.Pose` with `knightGrip` (any knight-rig fighter without a bow) places the sword at `palm - blade*(GripCentre*length)` and scales the blade by `Distance(palm,tip)/.949`. Smoke checks palm off-axis/along < .02 m and blade-vs-fist < 35 degrees (measured 13.7).

Armor polish: `BipedSkin.DetailMaps()` builds a 256px tileable detail normal and gloss map (sinusoid streaks), applied to materials with metal >= .6 (`_NORMALMAP`, `_METALLICGLOSSMAP`, bump .025 for `Mat_BladeSteel`/`Mat_BrightEdgeSteel`, .08 otherwise). `Recolor` gloss/metal values were raised for the steel, plate, chainmail, brass and iron entries. `rig_knight.py` `regalia(body, False)` adds the gilded belt band, gorget ring, breastplate/pauldron/tasset/knee studs and tasset gold edge; rebuild with `--body-only`.

## Castle and clothing (1.9.6)

DuelArena.Tower creates convex masonry colliders. Wall meshes are batched per wall so the local lights remain stable in forward rendering. The smoke suite checks 24 tower approaches and the point lights. Use -kva-gallery -kva-portraits -kva-lamps for close-ups and a camera distance sweep.
Run rig_knight.py with -- <project folder> --body-only for the Knight armor and cape. Run company.py with -- Archer Crossbowman for the ranged clothing. The Huscarl's closed footwear is built in rig_freelance.py.

## Huscarl (1.9.5)

Run rig_freelance.py from Model Preview in Blender with medieval_mercenary_hero.glb in Downloads. This creates Huscarl.blend, Huscarl_Company.fbx and texture maps. WindowsBuild.PrepareHuscarl creates the Standard materials. The right glove and falchion are attached in Unity. Side.Huscarl uses the live BipedSkin solver and falchion move set. Use -kva-gallery -kva-huscarl -kva-film to render the combat study.

## Lion Knight (1.9.4)

Run lion_finish.py from Model Preview to rebuild the painted shield texture. LionKit generates the curved shield and adds the gauntlet at Hand_R in Unity. The Blender model ends at the right cuff.

The uploaded 20261122064854_474f233b.fbx is the source for Model Preview/Lion Knight.blend. Run rig_lion.py in Blender from Model Preview to regenerate Lion_Company.fbx and the three maps. WindowsBuild.PrepareLion configures LionPlate.mat for the Standard shader. The internal enum is Side.Lion. Use -kva-gallery -kva-lion -kva-film for a motion study or -kva-balance -kva-lion for 84 seeded matches.

## Projectile attachments (1.9.2)

BipedSkin.ImpactBone selects the struck segment. DuelGame.Projectile stores an offset and orientation relative to that bone, independent of first-person head scaling. Update the visual after posing the fighter and before capturing replay frames. DuelSnapshot uses the recorded attachment flag so shots still fly before impact in replay.

## Elmin (1.9.2)

The shirted version lives in `Model Preview/Elmin 5`. Run rig.py in Blender from that directory to rebuild Elmin_Rigged.blend and the skinned Elmin_Company.fbx from Elmin_Tee.glb. The two PNG atlases must also be in Resources/Characters. The shirtless model stays separate.

Boxing.cs provides the hand curves for Fighter.BladePose and BipedSkin. Fighter.ConnectPunch manages Momentum. DuelGame resolves the bonus after contact. Use the Windows player with `-batchmode -nographics -kva-smoke` for regression tests or `-batchmode -nographics -kva-balance -kva-elmin` for 72 seeded matches. Use `-kva-gallery -kva-elmin -kva-film` for a motion study in the temporary ElminMotion folder.

## 1.6.1 combat regression notes

Preserve bow press and release events across physics steps in DuelGame.SampleDraw. Initial sphere overlaps can return a contact at the world origin. Use the closest collider point before checking for cover. DuelSmoke tests circling at 0.72 m and 1.21 m, a close parry, sustained draw and rapid taps.

## 1.8.0 Falls and music

BipedSkin.Collapse uses Fighter.Death for deterministic posing in the live match and replay. CourtBard tracks hit and fall times against the round visual clock. Arena reuse calls Bard.Reset at round start. DuelAudio fades the battle mix when the musician falls. Use `-kva-gallery -kva-falls` to review 48 frames per character at 30 samples per second and export raw mono cue samples at 24 kHz in the temporary kva-falls directory.

## 1.7.10 Settings reset

DuelSettings.RestoreDefaults overwrites the existing settings object from a fresh instance so the armory retains its reference. DuelGame reapplies the default window size, VSync, cap and audio, then saves only the settings key. DuelSmoke checks the full serialized result and preservation of the active round snapshot.

## 1.7.9 Settings sliders

DuelInterface.Fields uses Amount for numeric ranges and Steps for ordered choices. The track handles wheel input while labels leave page scrolling available. DuelSmoke.SliderStudy tests the same slider input handler with simulated drag and wheel values, without writing settings to disk. The FPS slider is available when VSync is off.

## 1.7.8 Frame timing

DuelSettings.vSync defaults to true, including for older saves. fpsCap stores the independent manual limit. DuelGame.SyncInterval selects 60 FPS on compatible displays and otherwise synchronizes to the display refresh rate. The Windows display test exercises VSync, all manual caps and re-enabling VSync.

## 1.7.7 Display and sound

DuelSettings stores displayMode, windowWidth, windowHeight and fpsCap. Use -1 for Unlimited. DuelGame applies the display controls immediately from both settings screens. Run the Windows player with `-screen-fullscreen 0 -kva-smoke -kva-display-test` to cycle display modes and measure the caps on the graphics device. The headless suite checks serialization and the bard volume curve. DuelAudio.BardGain uses listener distance and leaves the distant mix unchanged.

## 1.7.6 Court bard

Run Blender in background mode with `--python "Model Preview/Bard/court_bard.py"` to regenerate Court Bard.blend and CourtBard.fbx from the original seated OBJ and MTL. CourtBard.cs poses the skinned mesh from DuelAudio.SongTime. The movement uses the 100 BPM pulse of Medieval Story. DuelArena.BardStand owns the east platform and its collider. The musician is scenery and does not take a fighter slot.

Use `-kva-gallery -kva-bard` for portraits in the temporary kva-bard directory. Add `-kva-bard-film` for 240 courtyard frames at 30 fps. Audio for the preview comes from the first eight seconds of Medieval Story.

## 1.7.5 Knight heraldry

`chest_badge` in `Model Preview/rig_knight.py` fits the emblem to the original breastplate before skinning. The editable rig and Unity body contain the badge. Leave the unrigged source plain to avoid generating a second badge. The player captures `company-Knight-chest.png` with `-kva-gallery -kva-portraits`.

## 1.7.4 Swordsman wrist

Keep the 35-degree finger angle in the Blender glove generator in sync with BipedSkin.GloveSpan. PoseFalchion uses a stable reference for hand roll and limits wrist bend to 42 degrees. The original grip centre test missed wrist flips, so DuelSmoke.WristStudy also measures hand rotation, bend and slip. Use `-batchmode -nographics -kva-smoke -kva-wrist` for the focused test. Watch `Model Preview/Company/Swordsman wrist.mp4` for standing and running.

## 1.7.3 poses and equipment

Fighter.AnimateGuard blends four sword guard weights. DuelSnapshot stores them with the guard direction and impact pulse. FighterModel.Carry handles visual poses. The gameplay sweep still uses Fighter.BladePose. The half-speed study and Unity close-ups are in `Model Preview/Company`. Regenerate the Mercenary armour with `rig_mercenary.py` and the project path followed by `--refresh-armour`.

## 1.7.2 art notes

The Swordsman wears a quilted doublet and short cloak. The Axeman’s decorative axe mesh lives in FighterModel.BuildAxe. Both rigged gloves use the palm offset in BipedSkin.PoseSwordArm. Review the grip with `-kva-gallery -kva-portraits` and rerun the swing tests after changes to the glove or skeleton.

## 1.7 roster notes

The roster has six fighters. The Axeman (bearded axe and round shield) uses the Knight brain and shield rules, the Swordsman (falchion, unshielded) the Mercenary brain and parry rules, and the Crossbowman the Archer brain with `DuelRules.BoltSpeed`, a .55 gravity scale and bolts that pierce .55 of armour. All six bodies are now skinned. The three additions and Archer load *_Company.fbx bodies through BipedSkin. Run Blender with `--background --python "Model Preview/company.py"` to regenerate them and their editable scenes in `Model Preview/Company/`. `DuelRules.GetRival` maps `OpponentChoice` to `Side` by name: never cast by offset, because `Side` holds `Spectator` at index 2. DuelSmoke asserts the whole opponent table.

## Current project

The standalone game is a Windows x64 Unity project in `Unity/`. The scene is `Unity/Assets/KnightVsArcher/Scenes/Duel.unity`, and the editor version is **6000.6.8f1**.

- The Gothic Knight, Mercenary and Archer editable rigs and regeneration scripts live in `Model Preview/`. The generated archer scene, its two generator scripts and its exports are in `Model Preview/Archer Generated/`; `Model Preview/rig_archer.py` turns `Archer_v3.blend` into the rigged FBXs. The rigged FBXs and equipment export to Unity’s `Resources/Characters/`.
- `DuelGait.cs` calculates directional steps, airborne stance, and landing. `Fighter.cs` owns foot contact, jump impulse, stamina, and bow state. `BipedSkin.cs` retargets the skinned Knight, Mercenary and Archer to the live joint goals. `PollaxePose.cs` is shared by weapon visuals and collision timing.
- `FighterModel.cs` poses the rigged Archer (body from `Model Preview/company.py` and bow from `Model Preview/rig_archer.py`, driven via `BipedSkin`) plus the live arrow, string, and procedural quiver/scabbard; it falls back to the original primitive-built archer if the FBXs are missing. `ArmoryDisplay.cs` stages the live menu backdrop. `DuelInterface.cs` draws the fighter and arena selector, HUD, and settings.
- **Space** jumps, **Ctrl** dodges, **Shift+Ctrl** rolls, **G** cancels a draw, and **Q** switches the Archer's or Crossbowman's weapon. Mercenary uses **F** for the butt strike and **right mouse** to parry, as does the Swordsman with the pommel strike. Use Settings → Controls to rebind and Settings → Battle to set the opponent.
- The current Windows build is the newest `Unity/Builds/Windows-<version>/` folder. The version is typed once, as `version` in `Editor/WindowsBuild.cs`; **Knight vs Archer → Build Windows** names the folder from it and writes it to Player Settings. The field guide label follows Player Settings.
- The two supplied melee recordings are in `Unity/Assets/KnightVsArcher/Resources/CombatAudio/`. `DuelGame.cs` routes confirmed melee contacts and `DuelAudio.cs` handles spatial playback and sample lead-in.
- The smoke test needs no build: **Knight vs Archer → Run smoke test**, or `-executeMethod KnightVsArcher.SmokeTest.Run` on a batchmode editor, which exits 0 on a pass and 3 on a failure. A finished build takes `-batchmode -nographics -kva-smoke`. Logs should end in `KVA native smoke: PASS`.

- In 1.4, the four flank obstacles use world colliders in DuelArena. DuelBrain steers around them. DuelGame checks for obstructions before resolving melee damage.
- Run the standalone player with `-kva-gallery` to save previews of all six fighters, settings and the four venues in the Windows temporary folder.

- In 1.5, DuelRules maps four directions to techniques. DuelGame reads mouse flicks and arrow bindings, tracks relative movement between swing samples and displays contact outcomes through DuelInterface. The native tests cover both directions of orbit, all three fighters, matched guards, misses and sprinting.

- In 1.6, Gauntlet in DuelRules owns the four-stage run. Left Alt walks and G feints early. DuelArena generates mirrored camps and two supply chests. DuelAudio streams the two credited music tracks.
- The native benchmark runs with `-batchmode -nographics -kva-balance`. Use `-kva-gallery -kva-motion` for a 24 fps rig comparison. The rendered MP4 lives in the current Windows build's Previews folder.

## Notes and history

The two Markdown notes in `Notes/` are the source of truth. The Obsidian vault is `E:\Obsidiann`, and its `Knight vs Archer` folder is a symlink to this `Notes/` directory, so there is one copy of each note and edits from either side affect the same files. Git tracks the Unity source, Blender source, changelog, and project memory. Unity’s generated Library and build output are ignored.
