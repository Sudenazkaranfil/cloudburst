# AI log

How AI tools were used while building Cloudburst. One line per task, written at the time.

| Date | Tool | Task | What the AI did | What I fixed or rejected | Time |
|---|---|---|---|---|---|
| 2026-12-23 | – | Setup | Unity 6.3 LTS, Rider, Air, Junie and GitHub set up. Fixed Unity licence error (deleted `C:\ProgramData\Unity`) and Burst error 4551 (Smart App Control; Burst disabled). | – | 3 h |
| 2026-12-25 | Junie (Air) | Task 1a: clouds + wind | Wrote GameConfig, Cloud, CloudSpawner, WindInput, WindFalloff + tests (9.5 min). Did not claim tests passed when it couldn't run them. | Fixed duplicate references in test asmdef; tuned sink speed, wind strength and drag after playtest. | 1 h |