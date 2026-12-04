# GRIDFORGE continuation — 5 December 2026

Branch: `rracing-v031-source`. Continuation base: `f82bb753c1e315965022294269f426c778a0db80`, following the original `397f0392` audit. This document supersedes the implementation status, but not the unperformed device acceptance, in `STATIC_BACKLOG_AUDIT_2026_12_04.md`.

## Implemented source changes

- **Session continuity:** one unfinished weekend per selected team, covering setup, active/completed practice and qualifying, formation, lights, race, safety-car and red-flag state. Capture includes random generators, timing history, strategy, damage and component state. Resume rebuilds immutable track/roster context and starts paused; opening cinematic progress is intentionally skipped. Camera mode and focus are restored.
- **Checkpoint persistence:** detached state, flat JSON wire format, SHA-256 envelope, bounded gzip decoding, flushed temporary file and atomic replacement with backup recovery. Context fingerprints and exact field schemas reject incompatible files without overwriting them. Save every 45 real seconds, on background and explicitly before leaving a live session. Completion markers prevent reopening an already recorded race. Failed career writes retain the preceding checkpoint.
- **Strategy and management:** AI estimates remaining stint cost, tyre stock, weather, pit loss, compound obligations and repair cost. Evaluation is staggered rather than recalculated every physics tick. Live pit controls expose automatic calls, next stop lap and front-wing replacement. These are independent estimates, not telemetry or a full strategy optimizer.
- **Race control:** restrict forward progress relative to a competitor ahead under yellow/VSC, extending the existing SC safeguard. Incident vehicles remain passable. This does not constitute full sporting-regulation certification.
- **Damage:** front-wing replacement is optional and charged only when performed. Tyre stops no longer erase body/rear-wing damage. AI no longer repeatedly boxes just to remove unserviceable structural damage.
- **Radio:** context-sensitive fuel, tyre, weather, wing and battery advice with repeat suppression, plus textual driver acknowledgements. Existing speech can read text; no recorded driver voice library was added.
- **Performance/cameras:** balanced quality reduces lights, shadow resolution/cascades and LOD bias without replacing assets. Checkpoint focus restoration uses the actual selected car. Snapshot capture still occurs on the main thread and must be profiled.
- **Updates:** selectable existing-artifact channels `main` and `rracing-v031-source`. Channel changes clear stale artifact/install state and are rejected while busy. Signature verification is unchanged. Selecting a channel cannot create or dispatch a build.
- **Legacy career conversion:** `scripts/migrate_legacy_career.py` accepts exported Java v2 JSON or a selected Android preferences XML key, maps stable roster IDs and validates numeric ranges. An explicit option maps the old 25-round calendar to 24 rounds. Input and existing destination saves are never overwritten. Custom-team identity is exported separately. App sandbox transfer remains manual; there is no automatic device import.

## Static verification only

- Tree-sitter parses 84 Unity C#/Java files, including added regression cases.
- Python migration syntax and linker XML parse.
- Seven JSON files, 89 V2 sample metadata/provenance entries and 25 stored venue records pass structural checks.
- Existing audio bank: 23 actual files pass hash/header/attribution checks, including 15 distinct seamless PCM loops. This is **not** verification of the missing V2 ZIP.
- Nine workflow files remain push/manual only. Every continuation commit uses `[skip ci]`; no workflow dispatch, PR, tag, release, APK, signing change or Codemagic invocation is part of this work.
- Added CoreTests cover checkpoint round-trip/next-step continuity, malformed references, wing replacement and tyre selection. They are **not run**, because running the project would compile it. Parser success is not a type check or behavioral test.

RRacing assets, track geometry, build settings and workflow definitions are preserved.

## Remaining limitations and acceptance

1. Actual V2 ZIP bytes are unavailable here. End-to-end import, original sample hashes, listening, perspective fallbacks and real engine timbre remain unchecked.
2. No Unity compilation, rendering, Android execution or simulation runs were authorized. All new functionality needs that acceptance later; it must not be labeled production-verified. Checkpoint restoration particularly needs IL2CPP stripping, full-distance sessions, storage-full, backup, process-kill and device-background checks. Background OS termination can interrupt the asynchronous write; the last completed checkpoint remains the recovery point.
3. Checkpoints use one slot per team; starting another weekend replaces that team's slot. Schema/code/data changes can make snapshots incompatible. There is no cross-version snapshot migration or cross-device sync. Cadence may lose up to 45 seconds, and an initial capture can cause a frame spike.
4. Bahrain geometry and RRacing art remain the supplied assets. Surveyed replacement geometry, new authored sparks/body deformation, lighting/art redesign and visual collision/kerb acceptance are not supplied by this patch.
5. AI balance, overtaking/defending fairness, SC/VSC order, red-flag transitions, pit double-stacking and full-race outcomes require multi-seed execution. The estimate does not search multi-stop sequences or forecast traffic/weather perfectly.
6. No claim of 60 FPS, lower thermals, measured p95 frame times or a specific memory budget. Existing frame budgets plus lower balanced graphics settings are source changes, not measured performance results.
7. Legacy migration has no real user export to validate and does not copy files between Android app sandboxes. Back up both applications before a later manual transfer. Management remains the existing parts, facilities, staff, coaching, sponsor and season economy; full F1 Manager parity is not implemented.
8. Recorded radio conversations, new external update hosting and Codemagic integration are not implemented. Codemagic remains a future option, never run here.
