---
tags: [knight-vs-archer, changelog]
---

# Knight vs Archer changelog

## 2.0.1 - 2026-12-23

- Fixed the floating torches on Ashen Ruins: the braziers along the ruined walls now stand on full-height iron posts that reach the ground instead of a short shaft hung at mid-wall.
- New default health: Elmin 190, Mercenary 120, Huscarl 130, Axeman 150. Saves at the 2.0.0 defaults migrate automatically (`healthVersion` 3); custom values are kept.
- Elmin's fists now keep the knuckles forward and thumbs tucked through forearm twist, and the resting and guarding targets sit closer to the body, so the hands no longer roll sideways when turning or looking left and right.
- The Huscarl's left hand no longer folds forward at the wrist: the fingers were un-bent in `Huscarl.blend`/`Huscarl_Company.fbx` and now hang straight down along the forearm. `rig_freelance.py` was updated to match for future rigs.
- Redesigned the menus, HUD and typography: Palatino Linotype display titles with Bahnschrift labels, gradient plates, oxblood fighter cards with heraldic diamond markers, an underline tab bar in Settings, framed modals and a new pause panel, brighter HUD plates and bars, and a `Knight vs Archer · v2.0.1` stamp in the bottom-right of the main menu. The live character preview is unchanged.
- Upgraded particles: a procedural soft-glow sprite is shared by sparks, dust, ash and rain; combat sparks vary in heat and fade and shrink over their life; windblown ash swirls with noise and is pre-warmed; rain streaks fade at both ends.
- Added `-kva-gallery -kva-ui` to capture Elmin's first-person hands looking left and right and the pause panel.
- 2.0.1 round-robin benchmark (570 matches): Knight 55.7%, Lion 50.7%, Axeman 53.6%, Mercenary 52.9%, Swordsman 45.7%, Huscarl 45.0%, Elmin 59.3%; Archer 40.0%, Crossbowman 37.5%.

## 2.0.0 - 2026-12-23

- Reworked the resting and wind-up poses for the Lion Knight, Knight, Swordsman and Huscarl. The weapon hand stays near the body with a bent elbow and the blade aims at the selected line (right, left, up or down) instead of locking sideways. Shield bearers swing the shield aside as a left cut starts and keep the sword hand in front of it through the sweep, so the arm no longer clips through the boards.
- The Axeman carries his round shield naturally now: it sits in front of the left shoulder with a bent elbow at rest and squares up across the body to guard. The shield was rebuilt with an iron rim, brass bands, plank seams, a riveted boss and back straps. The Axeman also gained a riveted steel brow band, leather vambraces with splints and studs, a belt pouch and a sheathed seax.
- Every landed blow now varies by up to ±10% around its listed damage.
- Rebalanced default health, stamina, armor, speeds and strike tables for all nine fighters so the roster is fair while each fighter keeps a distinct feel. The Huscarl has his own heavy falchion table, separate from the Swordsman's fast cuts. Arrows hitting a shield cost it more durability, bolts fly faster and pierce 60% of armor, arrows pierce with the draw, and ranged fighters swing steel at reduced power in a clinch.
- Existing saves carry over: settings still equal to an old default move to the new default, custom values are kept.
- Added a `-kva-balance -kva-matrix` round-robin benchmark (570 seeded matches) and smoke checks for the damage spread and the 2.0.0 save migration.

## 1.9.8 - 2026-12-23

- The resting pose now shows the selected cut direction before any attack starts. Every fighter's weapon or lead fist leans toward the chosen guard line (right, left, up or down) and returns to neutral when the guard is dropped.
- Fixed the Knight's sword grip: the hilt now sits inside the gauntlet palm, and the blade follows the fist through every swing instead of floating beside it.
- Gave the Knight and Mercenary armor brighter, more metallic polish with a subtle forged-metal grain, and added gilded bands, a gorget ring and rivet studs to the Knight's plate.
- The smoke suite now checks the resting stance for all melee fighters, the Knight's palm-to-grip fit and wrist follow, and the wind-up telegraph and AI guard read. Added a `-kva-gallery -kva-stance` capture mode.

## 1.9.7 - 2026-12-23

- Attack wind-ups now show the coming guard line: before a cut the weapon or fist is held right, left, up or down, then settles into the unchanged swing. The direction reads from the pose as well as the compass.
- The defending AI takes one reaction beat inside the visible wind-up and keeps a raised guard until the swing resolves, so telegraphed cuts can be blocked.
- Added AGENTS.md for contributors and ignored transient logs and bytecode.

## 1.9.6 - 2026-12-14

- Blocked entry into the round corner towers in Castle Courtyard and Ashen Ruins.
- Stabilized wall and stage lighting and softened torch brightness.
- Rebuilt the Huscarl's boots with closed uppers and soles.
- Added fluted breastplate details, helmet trim and embroidered cape heraldry to the original Knight.
- Gave the Archer green hose and laced russet boots. The Crossbowman now wears gathered indigo trousers and taller dark boots with brass fasteners.

## 1.9.5 - 2026-12-13

- Added the Huscarl as a playable mercenary and AI opponent. He carries a falchion, wears a helmet and leather armor, and starts with 115 health and 115 stamina.
- Added a four-stage Huscarl Gauntlet and separate health and stamina sliders.

## 1.9.4 - 2026-12-13

- Rebuilt the Lion Knight's gauntlet and linked wrist rotation to the sword during attacks and movement.
- Slimmed the shield, matched its collision shape to the curved face, and painted it with the tabard's lion.

## 1.9.3 - 2026-12-13

- Added 5 meters of starting separation to every Gauntlet stage. The four starting distances are now 10, 20, 15 and 13 meters.
- Added the Lion Knight as a separate fighter and opponent with a falchion, heater shield and his own health and stamina settings. The original Knight is still available.

## 1.9.2 - 2026-12-13

- Embedded arrows and bolts now follow the struck body part through movement, death and replay for both fighters.
- Refined Elmin's shirted model in Blender using the new portraits. Updated his eyes, brow, nose, jaw, expression and stubble.

## 1.9.1 - 2026-12-13

- Reshaped Elmin's face using the supplied portraits. His palms now flow into his wrists and each curled finger has a continuous surface.
- Raised Elmin's default health from 150 to 180. Older saves at 150 migrate to 180. Other health settings carry over.
- Removed Field guide and Train as from the battle pause panel. The main menu still has the guide and fighter selection.

## 1.9.0 - 2026-12-13

- Added Elmin in his black athletic shirt as a playable fighter and AI rival. His 53-bone rig uses clenched hands and a staggered stance.
- Added eleven unarmed attacks, directional guards, a stamina-draining body shot, a shield shove and a two-hit Momentum chain. The HUD shows when a finisher is ready.
- Added health and stamina sliders for Elmin, a field guide entry and dedicated impact audio.

## 1.8.0 – 2026-12-13

- Gave the bard 50 HP and a seated collapse. A fallen bard stops playing until the next round. Hitting him does not affect duel scores.
- Replaced the rigid fall with animated knee, hip, shoulder and head movement for all six fighters. The end camera follows the fall.
- Added separate victory and defeat calls and a landing sound.

## 1.7.10 – 2026-12-13

- Added Reset to defaults to every settings tab with a confirmation screen. It restores all five tabs, including keybindings, while preserving match history and Gauntlet records.
- Fixed the hint overlapping the keybinding reset button.

## 1.7.9 – 2026-12-13

- Replaced click-to-cycle values in Battle, Graphics, Camera and Audio with horizontal sliders. Drag, scroll or use the arrow keys to adjust values in either direction.
- Added 1% volume steps and kept switches and category choices as buttons. Scroll over a label to move down a long settings page.

## 1.7.8 – 2026-12-13

- Restored VSync by default with a 60 FPS target. Switch it off in Settings → Graphics to use a manual FPS cap.
- Kept the last manual cap when VSync is on. Older settings pick up the new VSync default automatically.

## 1.7.7 – 2026-12-13

- Added Windowed, Fullscreen (exclusive) and Borderless fullscreen to Settings → Graphics. Switching back to Windowed restores the previous size within the display bounds.
- Added 15, 30, 60, 120 and Unlimited FPS choices. The default is 120 FPS. Disabled forced VSync so the selected limit can take effect.
- Raised the bard's music volume by up to 32% within 3.5 metres of the stage. The boost fades out by 10 metres.

## 1.7.6 – 2026-12-13

- Added a seated bard by the eastern boundary of all four arenas. A lantern lights his rug and wooden stage.
- Reworked his face, hair and costume. Animated both hands, individual fingers, foot tapping, head turns, blinking and feather movement.
- Timed the performance to Frank Schröter’s existing recording of Medieval Story. The mix becomes directional near the stage and still follows the music slider.
- Added a bard placement and animation check to each Gauntlet stage.

## 1.7.5 – 2026-12-12

- Added a small crimson shield with a raised gold cross and beveled rim to the Knight's breastplate. The badge uses the same colors as his shield and follows the chest bone.
- Added full-length and chest portraits of the Knight to the Unity gallery.
- The smoke suite now runs inside the editor through **Knight vs Archer → Run smoke test**, without a player build; batchmode exits 0 on a pass and 3 on a failure.
- The release version is typed once in `Editor/WindowsBuild.cs`: it names the build folder and reaches the game through Player Settings, so the field guide label follows automatically.

## 1.7.4 – 2026-12-12

- Fixed the Swordsman's bent right wrist at rest and while running. Reshaped the glove, raised the resting grip and reduced the swing of the right arm.
- Stabilized hand rotation during thrusts and guard changes. Added checks for wrist bend, abrupt rotation and grip alignment while moving, changing speed, guarding and attacking.
- Adjusted the lower tunic to follow the thighs during a sprint.

## 1.7.3 – 2026-12-12

- Updated the axe silhouette and finish. The Axeman rests it over his shoulder and brings it forward while running or guarding.
- Simplified the Swordsman’s falchion, updated its idle and swing poses, and added hand, elbow and torso motion to the four guards. Replays now preserve guard direction and parry reactions.
- Added a sun badge to the Mercenary’s brigandine, bright knee borders, greave details and small metallic accents on the boots. Kept the existing rig and animation clips.
- Added tests for guard motion, hand placement, recovery and valid axe geometry.

## 1.7.2 – 2026-12-12

- Replaced the Swordsman’s plate and helmet with light quilted armour, a short cloak and leather trim. Kept existing combat stats.
- Closed the sword and axe hands around their grips. Updated elbow and wrist poses and added five sampled Swordsman grip tests.
- Rebuilt the Axeman’s axe with a curved silver border, blued face, brass decoration and wrapped handle.

## 1.7.1 – 2026-12-12

- Replaced the Axeman, Swordsman and Crossbowman primitive bodies with skinned models. Each has distinct headgear, armour, clothing and footwear.
- Rebuilt the Archer’s face and hair, lowered the scarf and added hood stitching, a leaf brooch and layered boots. Updated the hand targets for all four models.
- Added editable Blender scenes, an in-game portrait capture mode and checks for a live skinned mesh on every fighter.

## 1.7.0 – 2026-12-12

- Added three fighters. The Axeman carries a bearded axe and a round shield, the Swordsman a falchion and no shield, and the Crossbowman spans a crossbow that fires a flat, armour-piercing bolt. Each can be selected, faced as an opponent and met in Gauntlet runs.
- Added a starting bolt count and health and stamina settings for the new fighters under Settings → Battle. Results count arrows and bolts together.
- Extended the native checks to cover the six-fighter roster, the full opponent table, the new move sets, the falchion parry and the crossbow's span and bolt.
- Tracked the model sources the notes and build steps depend on: `Model Preview/rig_archer.py`, `Model Preview/Archer Generated/` (generators, blends, exports, previews) and `Model Preview/Mercenary.blend` with its reference renders. Local shortcuts (`*.lnk`) are ignored.

## 1.6.1 – 2026-12-12

- Fixed missed hits in a clinch when a swing begins inside a hitbox. Close swings check the inner arc and respect cover, parries, dodges and shields.
- Fixed dropped bow releases between physics steps. Hold left mouse to draw and release to shoot. A tap fires a light shot once the arrow is ready.
- Reduced health and stamina panels, timer, equipment label and key hints. Added a compact draw indicator.

## 1.6.0 – 2026-12-12

- Reworked the gait cycle with opposing arm swing, heel contact, toe roll, knee recovery, hip sway and speed-dependent stride length. Hold Left Alt for a measured walk.
- Arrow multipliers changed from 1.48 to 1.95 for the head, 0.73 to 0.48 for arms and 0.84 to 0.56 for legs. Torso damage stays at 1.0. Leg hit regions follow the gait and hit feedback identifies the body region.
- Added a four-stage Gauntlet, camp choices, persistent best scores, a moving training target and a field guide. Added early feints and a stamina-powered Mercenary brace.
- Added mirrored camps with barrels or pavilions and two single-use stamina chests. Layouts vary between new matches.
- Replaced the old 16-second tone loop with Medieval Dream and Medieval Story by Frank Schröter. Added music crossfades, impact ducking, spatial footfalls, movement cues and environmental reverb. See Unity/Music Credits.txt.
- Tuned Mercenary and Archer AI engagement, recovery and spacing. Extended the standalone tests to cover gait, body regions, Gauntlet progression and a 36-match AI comparison.

## 1.5.0 – 2026-12-12

- Fixed lost motion between melee samples. Sweeps now include both endpoints and account for movement by both fighters. Turning follows the target during wind-up and slows during the active swing.
- Added four attack and guard directions, a direction indicator, directional AI defense and contact feedback. Adjusted stamina recovery, exhaustion, full bow draw cost and attack damage.
- Reworked locked strafing, close camera framing and wall clearance. Player cameras disable motion blur. Graphics presets use full resolution.
- Updated foot placement, gait timing, jump poses, stance changes and torso movement during attacks.

## 1.4.0 – 2026-12-12

- Choose a fighter, battleground and rival from a candlelit armory. The selected fighter appears alone on the dais.
- Added a compass inlay and viewing galleries to the courtyard and tournament grounds. Added a ridgeline, blended earth textures and repaired unsupported masonry in Ashen Ruins. All four maps have cover on their flanks and a clear central lane. AI fighters seek a new angle when blocked.
- Added timed guards, a visible riposte window, counters while guarding and a short input buffer for follow-up attacks.
- Reworked attack anticipation, torso rotation, recoil, foot spacing and roll pivots. Attached the Archer’s equipment to the skeleton and added belt and boot details.
- Adjusted armor and cloth materials, camera framing and HUD legibility. Added native combat checks and rendered previews for every venue.

## 1.3.0 – 2026-12-12

- Replaced the primitive-built Archer body with the generated skinned ranger (hood, mask, layered eyes/brows/nose, shaped jerkin, hands with fingers), rigged in Blender (`Model Preview/rig_archer.py`) and driven by the existing gait/hand targets through `BipedSkin`. The longbow visual is the generated yew bow; string pull, nock arrow, ammo quiver, and scabbard sword stay procedural and animated. Falls back to the original procedural Archer if the rig FBXs are missing.
- Native checks now assert the Archer's generated skinned rig loads, alongside the existing draw/release/AI/replay coverage.

## 1.2.1 – 2026-12-12

- Added the supplied Zapsplat metal sword strike and liamg_sfx axe impact to confirmed melee contacts.
- Moved weapon swings to the active strike frames. Impact voices play from the point of contact and follow the combat volume setting.
- Skipped the axe recording’s quiet lead-in during playback. Arrows and pollaxe butt strikes keep distinct sounds.

## 1.2.0 – 2026-12-12

- Added the Mercenary as a playable fighter and AI opponent, with a two-handed pollaxe, sweeps, overhead chops, a spike thrust, a butt strike, and melee parries.
- Skinned the refined Mercenary to 65 bones, including articulated fingers and optional IK controls, and created nine editable Blender clips.
- Added a Mercenary selection to the main menu and training, and added opponent selection in Battle settings. HUD, score, results, and replay follow the current entrants.
- Added native checks for the Mercenary import, pollaxe timing and reach, parry and riposte, match selection, and replay capture.

## 1.1.0 – 2026-12-11

- Skinned the Gothic knight’s armor and cape to an articulated skeleton, exported the set to Unity, and added six editable Blender animation studies.
- Reworked directional walking, sprinting, knee and elbow articulation, jump takeoff, airborne poses, and landing compression.
- Added archer nocking, bow limb flex, draw tracking, release follow-through, and a distinct weapon swap pose.
- Added **Space** to jump, **Ctrl** to dodge, and **G** to cancel an archer draw. Hold the right mouse button to aim with its own sensitivity setting. Existing custom bindings migrate.
- Replaced the illustrated main menu with a tournament broadside over a live armory built from the in-game models.
- Added native checks for the imported skin, sprint, jump and landing, and the archer’s draw, cancel, and release sequence.

## 1.0.0

- First native Windows Unity build with playable Knight and Archer, AI duels, training, four arenas, configurable starting distances, and the final-exchange replay.
- Removed the browser edition from the game folder.
