# AI log

How AI tools were used while building Cloudburst. One line per task. Times are approximate, from my session notes.

| Date | Tool | Task | What the AI did | What I fixed or rejected | Time |
|---|---|---|---|---|---|
| 2026-12-23 | – | Setup | Unity 6.3 LTS, Rider, Air, Junie and GitHub set up. | Fixed Unity licence error (deleted `C:\ProgramData\Unity`) and Burst error 4551 (Windows Smart App Control; Burst disabled). | 3 h |
| 2026-12-25 | Junie (Air) | Task 1a: clouds + wind | GameConfig, Cloud, CloudSpawner, WindInput, WindFalloff + tests (Junie worked 9.5 min). Said clearly that it could not run the tests instead of claiming they passed. | Fixed duplicate references in the test asmdef by hand. Refused a Unity batch-mode command (project was open, wrong path). Tuned sink speed, wind strength and drag. | 0.5 h |
| 2026-12-25 | Junie (Air) | Task 1b: merge + storm | MergeRules (pure C#) + tests, merge handling, storm push, ScreenFlash, initial clouds. Tests green. | Playtest: wind radius 3 pushed too many clouds, tuned to 1.5. | 1.5 h |
| 2026-12-26 | Junie (Air) | Task 1c: session loop | GameManager states, ScoreRules + DifficultyCurve with tests, flight line, TMP HUD, ready / game over screens, wind ring. | Built the UI in the Editor myself; fixed TMP text boxes that wrapped. | 2 h |
| 2026-12-26 | Junie (Air) | Task 1d: playtest fixes | Fixed restart starting at 100 m (overlapping initial clouds), sinking no longer overwrites wind, smoothed wind, floating +/- score text. Checked the build with dotnet. | Wind still felt weak, then too strong: tuned strength, radius, drag and sink response by playtesting. | 0.5 h |
| 2026-12-28 | Junie (Air) | Task 1e: wind-gated merges | Merges only when a cloud was pushed by wind (charged), charge glow, overlap-safe spawns, tests (Junie worked 12 min). | Refused a command that would force-close processes; stopped Junie searching for a test runner; ran tests in Unity myself. | 0.5 h |
| 2026-12-28 | – | Design note | Playtest: clouds merged on their own and the player just waited. Made merges depend on the player's wind. The game started to feel fun. | – | – |
| 2026-12-28 | – | Credits | 5 Junie tasks so far used about 1–2% of the AI Ultimate quota. | – | – |
| 2026-12-28 | Junie (Air) | Task 2a: visual pass | Sky gradient by altitude, stars, jet with contrail, zone label, AltitudeVisualRules + tests (Junie worked 10 min). | First procedural circle clouds looked too plain; replaced them with drawn sprites. Created the star Circle sprite myself. | 0.5 h |
| 2026-12-28 | Claude (chat) | Original art | Drew the jet and three cloud tier sprites as PNGs with code (Cairo), in the project's flat style. White sprites, tinted in game. | Chose drawn sprites over an old asset pack to keep one consistent style. | 0.2 h |
| 2026-12-28 | Junie (Air) | Task 2a.1: cloud sprites | Swapped procedural puffs for tinted tier sprites sized to the collider, kept glow and pop, added tests (Junie worked 17.5 min). | Assigned the tier sprites in GameConfig. | 0.3 h |