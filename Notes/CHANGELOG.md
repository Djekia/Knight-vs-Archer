---
tags: [knight-vs-archer, changelog]
---

# Knight vs Archer changelog

## Unreleased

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
