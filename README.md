<div align="center">

![Knight vs Archer](Model%20Preview/Archer%20Generated/rigged_ingame_arena.png)

# ⚔ Knight vs Archer

**A medieval melee duel game built in Unity 6 — nine fighters, directional combat, shields, armour and stamina, a court bard, and physics-driven poses.**

![Unity](https://img.shields.io/badge/Unity-6000.6.8f1-000000?logo=unity&logoColor=white)
![Version](https://img.shields.io/badge/version-2.0.1-c0392b)
![Platform](https://img.shields.io/badge/platform-Windows-555)
![License](https://img.shields.io/badge/license-MIT-2e7d32)

</div>

---

## About

**Knight vs Archer** is a standalone 1v1 duelling game for Windows. Pick one of nine fighters, read the opponent's guard, and fight across four arenas — from the Knight's longsword and shield to the Archer's longbow, Elmin's bare fists, and the Mercenary's two-handed pollaxe.

The game is a small, self-contained Unity project: a procedural pose solver and gait/IK system drive skinned Blender rigs, combat is a set of tunable attack tables in `DuelRules.cs`, and a light depth-based post stack adds occlusion and camera-motion blur in the built-in render pipeline.

## Highlights

- **9 fighters** — Knight, Lion Knight, Axeman, Mercenary, Huscarl, Swordsman, Elmin, Archer and Crossbowman, each with its own health, stamina, shield, armour table, reach and feel.
- **Directional combat** — pick a cut line (left, right, up, down) and the wind-up telegraphs it; read the opponent's stance and guard, parry, riposte, or sprint into a running cut.
- **Shields, armour & stamina** — per-body-part armour, shield durability, stamina costs, feints, and ±10% damage spread on every landed blow.
- **Ranged vs melee** — the Archer draws and looses arrows; the Crossbowman fires a flat, armour-piercing bolt; both carry a sidearm for the clinch.
- **Elmin's Momentum** — chain alternating punches and finish with an uppercut or haymaker for bonus damage and stamina.
- **The court bard** — a musician on the eastern platform whose song stops when he drops.
- **Gauntlet, training & spectator AI** — climb the gauntlet, spar in training, or watch an AI duel.
- **4 arenas** — Ashen Ruins, Castle Courtyard, Pinewood Clearing and Tournament Grounds, with their own weather and time-of-day lighting.
- **Full settings** — health, stamina, shield and AI sliders, graphics (windowed / fullscreen / borderless, VSync, FPS cap), audio, and rebindable keyboard and mouse controls.

## The roster

| Fighter | Health | Stamina | Shield | Feel |
| --- | --- | --- | --- | --- |
| Knight | 150 | 110 | 100% | Balanced longsword; best thrust and riposte of the swords. |
| Lion Knight | 150 | 110 | 90% | Heavy falchion — hardest-hitting sword table, slightly shorter thrust. |
| Axeman | 150 | 120 | 80% | Short reach, heavy axe heads, strong overhead chop. |
| Mercenary | 120 | 105 | none | Longest reach (pollaxe) and heaviest blows; braces one light hit. |
| Huscarl | 130 | 115 | none | Heavy falchion, longer and harder than the Swordsman, slower to recover. |
| Swordsman | 100 | 120 | none | Fastest melee cuts, cheapest swings, lowest damage per hit. |
| Elmin | 190 | 115 | none | Bare-knuckle brawler with Momentum chains. |
| Archer | 110 | 120 | none | Quickest fighter; longbow at range, weak sidearm in a clinch. |
| Crossbowman | 110 | 100 | none | Slow span, armour-piercing bolt; better swordsman of the two ranged hands. |

*Defaults from 2.0.1 — every health and stamina value can be changed in Settings → Battle.*

## Screenshots

<p align="center">
  <img src="Model%20Preview/Company/Knight.png" width="32%" alt="Knight">
  <img src="Model%20Preview/Company/Archer.png" width="32%" alt="Archer">
  <img src="Model%20Preview/Bard/CastleCourtyard.png" width="32%" alt="The court bard">
</p>

<p align="center">
  <img src="Model%20Preview/Bard/AshenRuins.png" width="49%" alt="Ashen Ruins">
  <img src="Model%20Preview/Archer%20Generated/current_ingame_arena.png" width="49%" alt="Duel in the arena">
</p>

*Character portraits, the court bard, and a duel in progress.*

## Controls

| Input | Action |
| --- | --- |
| `W A S D` | Move or circle a locked target |
| Mouse flick while locked / arrow keys | Choose attack or guard direction |
| Left mouse | Cut from the selected direction · press during the riposte prompt to counter |
| Left mouse as Archer / Crossbowman | Hold to draw, release to fire |
| Right mouse | Raise shield, aim bow or crossbow, or parry with an unshielded blade |
| `1`–`5` | Vertical, diagonal, thrust, heavy and quick attacks |
| `F` / `Q` | Shield bash, pommel strike, pollaxe butt strike / switch weapon as Archer or Crossbowman |
| `Shift` / `Space` / `Ctrl` | Sprint / jump / directional dodge (hold `Shift` + `Ctrl` to roll) |
| `T` / `C` | Melee target lock / camera mode |
| `V` / `X` | Slow motion / arrow camera |
| `R` / `Esc` | Restart / pause |

Full move lists per fighter are in [`Unity/README.md`](Unity/README.md#controls).

## Play & build

**Play:** open the newest `Unity/Builds/Windows-<version>/Knight vs Archer.exe` (keep it beside its data folder). Builds are not committed — the folder is gitignored, so a fresh clone needs a build first.

**Build from source:** open the `Unity/` folder in **Unity 6000.6.8f1**, open `Assets/KnightVsArcher/Scenes/Duel.unity`, then use **Knight vs Archer → Build Windows**. The build lands in `Builds/Windows-<version>/`; the version is set once in `Assets/KnightVsArcher/Editor/WindowsBuild.cs`. A headless smoke test is available from **Knight vs Archer → Run smoke test**.

## Repository layout

| Path | What's inside |
| --- | --- |
| `Unity/` | The Unity 6 project — gameplay, UI, procedural animation, arenas, build tooling |
| `Model Preview/` | Character portraits, Blender rigs (`.blend`), FBX sources and preview clips |
| `Notes/` | [Changelog](Notes/CHANGELOG.md) and [project memory](Notes/Project%20Memory.md) |

## Music & credits

The game streams two pieces by **Frank Schröter** — *Medieval Dream* (2022) and *Medieval Story* (2021) — licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Sources and combat SFX credits are in [`Unity/Music Credits.txt`](Unity/Music%20Credits.txt).

## License

Code and project files are released under the [MIT License](LICENSE). The music above remains under its own CC BY 4.0 license. Third-party model, texture and audio assets keep their original terms where applicable.

---

More: [Unity project README](Unity/README.md) · [Changelog](Notes/CHANGELOG.md) · [Project memory](Notes/Project%20Memory.md) · [Editable knight rig](Model%20Preview/Gothic%20Knight%20Rigged.blend) · [Editable mercenary rig](Model%20Preview/Mercenary%20Rigged.blend) · [Watch the court bard](Model%20Preview/Bard/Performance.mp4)
