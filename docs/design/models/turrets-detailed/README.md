# Turret detail references (ChatGPT, 30 Nov 2026)

Detail paintings over the renders in `../turrets-blender/`, made by ChatGPT from the owner's prompt and matched to
`docs/design/ART_BIBLE.md`: same camera, form and silhouette, only small fittings and wear added.

- `turret-*.png`, `gunTurret-*.png`, `mortar-*.png`, `pulseTurret-*.png`: levels 1, 5 and 9 (eras I, II, III).
- `turrets-detail-guide.pdf`: one page per model with its modelling table.
- `turrets-detail-list.csv`: the same 135 details as one table (file, detail, where, relative size, material, count).

Claude Code modelled these details in `scripts/blender/build_summer_harbour.py` (`turret_details` and the
per-type functions after `turret()`), for every turret level. Renders of the result: `../turrets-modelled/`.
