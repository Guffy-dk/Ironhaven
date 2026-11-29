# Turret reference renders (Blender, 30 Nov 2026)

The four turret types as they are in the game today, one image per model, at levels 1, 5 and 9 (one per era of the
art bible: 1–4 timber and tar, 5–8 brick and riveted iron, 9–11 concrete and steel).

- 2048 × 2048 PNG, transparent background, Cycles, close three-quarter view from above (about the game camera's pitch).
- The same scanned materials the game applies (`godot/assets/models/materials.json`), a low warm sun and a soft sky.
- Made by `scripts/blender/render_model_sheet.py` from the game's GLBs:
  `blender -b --python scripts/blender/render_model_sheet.py -- docs/design/models/turrets-blender 2048 turret-1 turret-5 ...`

| File | Model |
| --- | --- |
| `turret-1/5/9.png` | Sentry turret (`turret`), levels 1, 5, 9 |
| `gunTurret-1/5/9.png` | Gun turret (`gunTurret`), levels 1, 5, 9 |
| `mortar-1/5/9.png` | Mortar turret (`mortar`), levels 1, 5, 9 |
| `pulseTurret-1/5/9.png` | Pulse turret (`pulseTurret`), levels 1, 5, 9 |

These are references for the owner's detail pass, not evidence of the in-game look (the art bible's evidence is always
a game-camera screenshot with the HUD). Detailed versions painted over these go in `../turrets-detailed/` with the same
file names; Claude then adds the small details to the Blender models without changing their overall form.
