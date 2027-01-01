# Cloudburst – agent guidelines

These rules apply to every AI agent working in this repo (Junie, Claude Code, others).

## The game
- Booth mini game for the Cloud9 x JetBrains "Sky's The Limit" hackathon (Category 3: Event Mini Game).
- One session = 60 seconds, then a score screen. Must reset cleanly between players and stay smooth for hours.
- Core loop: the player holds and drags anywhere to create wind. Clouds of the same colour that touch merge
  (tier 1 + 1 = 2, 2 + 1 = 3). When the merged tier would reach 4 or more, the clouds burst into a Storm:
  a flash, nearby clouds are pushed away and the player gains a big altitude bonus.
- Score = altitude in metres. Clouds slowly sink; a cloud that crosses the flight line (near the bottom) costs altitude.
- The sky changes as altitude grows: troposphere -> stratosphere -> near space.
- Controls: mouse or touch only. No keyboard, no tutorial text needed to play.

## Tech
- Unity 6.3 LTS (6000.3.10f1), URP 2D, C#, new Input System (pointer input, works for mouse and touch).
- Targets: Windows standalone (booth) and WebGL (judges). Portrait, reference resolution 1080x1920.
- Burst is disabled (Windows Smart App Control blocks Burst JIT DLLs). Do not add Burst or Jobs code.

## Architecture rules
- Project files live under `Assets/_Project/` in `Scripts/`, `Prefabs/`, `Scenes/`, `Art/`, `Audio/`, `Config/`.
- Namespaces: `Cloudburst.Core`, `Cloudburst.Gameplay`, `Cloudburst.UI`, `Cloudburst.Booth`.
- Every tunable number (forces, radii, spawn rate, timings, scores) lives in the `GameConfig` ScriptableObject.
  No magic numbers in MonoBehaviours.
- Rules and maths (merge rules, scoring, difficulty curve) go in plain C# classes without UnityEngine dependencies
  where possible, and are covered by EditMode tests (Unity Test Framework).
- Systems talk through C# events. No `FindObjectOfType` in Update. Only `GameManager` may be a singleton.
- Physics: `Rigidbody2D` + `CircleCollider2D`, forces applied in `FixedUpdate`.
- Pool clouds and effects instead of Instantiate/Destroy every time (the booth runs for hours).

## How to work
- Small, focused changes: one feature per task.
- At the end of every task, write:
  1. what you changed and why (short),
  2. the exact Unity Editor steps the human must do (scene objects, prefabs, Inspector fields), numbered.
- Do not edit `.unity` scene or `.prefab` YAML files directly; describe the Editor steps instead.
- Add or update EditMode tests for every logic change. Tests must pass.
- Do not add packages without asking first.
- English identifiers and comments. Keep the code easy for a junior developer to read; no clever tricks.
- Art: simple placeholder shapes are fine for now. Final assets must be CC0 (for example Kenney) or made by us.
- Never create or edit `.meta` files; Unity generates them.
