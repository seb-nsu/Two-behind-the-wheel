# Meshy-Arbeitsordner

Plan: [docs/MESHY_PLAN.md](../../docs/MESHY_PLAN.md).

- `MANIFEST.csv`: ein Eintrag je erzeugtem Asset (Herkunft für die Steam-KI-Prüfung). Status: `roh`, `ausgewählt`, `feinschliff`, `fertig`, `verworfen`.
- `prompts/`: Prompts, versioniert. `motion_prime.csv` = die 30 Text-to-Motion-prime-Clips (Abschnitt 4.9).
- Rohdaten (`<kategorie>/<asset_id>/`, FBX/GLB/PNG/Task-JSON) bleiben lokal und sind per `.gitignore` ausgeschlossen. Lokal: `E:\Claude\Two-behind-the-wheel\art\meshy\`.
