# GRIDFORGE critical/high backlog: source audit, 4 December 2026

Baseline verified remotely and locally: `397f0392dcb40c1e4d3e901b9cdfc9c1c8d41aa4`, branch `rracing-v031-source`.
Source changes below are implemented, but this is **not completion or device acceptance of the entire backlog**.
Historical documents describe different versions; their test totals and screenshots are not evidence for this revision.

## Implemented fixes

| Priority / area | Concrete change | Remaining acceptance or feature work |
| --- | --- | --- |
| Critical: audio V2 | Corrected sample-browser `SoundSample`/`MobileSoundSample` type mismatch. Both sides of an engine crossfade track RPM, and their combined gain is bounded. Decode timeout and background/disable silencing added. | Listen to idle, launch, up/down shifts and coast on device. Pitch is estimated, not OEM telemetry; existing perspective fallbacks remain. |
| Critical: import V2 | Single concurrent install; 8 MiB archive ceiling in picker and importer; 64 KiB picker buffer; exact entry count; bounded samples, finite metadata and safe relative paths. Preserve hash verification and staged install. Recover previous complete pack after interrupted directory swap. | Actual V2 ZIP was not supplied to this workspace. Its byte hashes, WAV decoding, Android picker lifecycle, storage-full and process-kill behavior have not been exercised. |
| Critical: performance | Bound queued simulation time to four seconds. Practice/qualifying and formation now use the same 7 ms per-frame budget approach as race. Formation timing/map refresh reduced from every frame to 10 Hz. Cache session map team colors. | This limits catch-up debt, not the cost of an individual tick. Under overload effective simulation speed drops instead of accumulating unlimited debt. CPU/GPU, RAM, thermals, p95 and 60 FPS remain unmeasured. |
| Critical: motion / Bahrain | Recompute lateral separation after collision reservation changes lanes, avoiding an unnecessary longitudinal hold. Guard invalid timestep and venue/atlas data. | Existing line, kerb, grid, pit and asset geometry preserved. No new surveyed Bahrain mesh. Clearance, steering, clipping and pit transitions require simulation and visual checks. |
| High: AI / race control | Reject retired cars as new incident victims or moving contact participants. Validate qualifying grid IDs before penalty indexing. | Existing overtaking, defending, SC/VSC and red-flag models remain approximations. Fairness, legal-order enforcement, impeding and multi-seed full-race outcomes were not run. |
| High: cameras / visuals | Guard invalid focus IDs; refresh audio after focus/simulation changes; recreate lost rear-mirror render target after graphics-context loss. | Broadcast/onboard/orbit transitions, night lighting, shadow and reflection quality need actual rendering acceptance. |
| High: damage | Reviewed existing wing deformation/reset order, cloned-mesh cleanup and pooled debris. No new damage model in this patch. | Physical damage, tyre effects, sparks and body deformation fidelity are not signed off. |
| High: HUD / radio | Read all unseen race-control events so a later finish/pit event cannot hide an earlier flag announcement. Session map uses lane-aware presentation coordinates; race map follows red-flag pit presentation. Stop speech during pause/background and preserve commentary overlay time. | 22/24-row tower already exists. Touch layout, overlapping event priorities and voice behavior need device checks. No new recorded radio library. |
| High: management / saves | Validate absent save arrays; restore a valid backup on missing/corrupt primary; never overwrite that recovery copy with the corrupt primary; flush temporary save before replacement. Display recovery notice. Save career/preferences on background. | Existing setup, ERS, fuel, tyre and economy remain. Full F1 Manager feature parity and migration from legacy Java saves are not implemented. |
| High: sessions | Budget managed sessions/formation, pause live sessions on background, and suspend fast-simulation coroutines while backgrounded. | Full persistent snapshots of an unfinished practice/qualifying/formation/race are **not implemented**. Background career save stores career progress, not the running weekend. |
| High: updates | Refuse version comparison when installed version cannot be parsed. | No update service migration, new release, or Codemagic integration. Existing channel still reads successful Unity artifacts from `main`; downloading/installing needs later Android checks. |

## Static verification

`scripts/check_source_static.py` parses Unity C#/Java source and validates JSON, audio metadata/provenance, venue coordinate/atlas structure and workflow event types. Dependencies: tree-sitter 0.27.0, tree-sitter-c-sharp 0.24.0, tree-sitter-java 0.23.5, PyYAML 6.0.4. These were installed as ready-made wheels outside the repository; no game compilation occurred.

Observed result: 79 C#/Java files parse; 7 JSON files parse; 89 mobile sample records have valid metadata and original-catalog provenance; 25 source venue geometries pass structural checks. The 25 stored source records include the legacy calendar data, not a change to the active 24-round Unity calendar.

Parser success does not establish C# type correctness, Unity API compatibility, simulation behavior, visual quality, audible quality or device performance. The sample-browser type mismatch was found by manual call-site review. `git diff --check` also passes. Existing executable CoreTests, Unity editor checks, converters and runtime tests were not run.

## No-build publication

All nine workflows have only `push` and/or `workflow_dispatch` triggers. `rracing-source-qa.yml` and `unity-android.yml` listen to this branch; the other push workflows target `main`. Every new commit contains `[skip ci]`, which [GitHub documents as skipping push workflows](https://docs.github.com/en/actions/how-tos/manage-workflow-runs/skip-workflow-runs). No dispatch, PR, tag or release is created. Workflow files, signing configuration, application version, RRacing assets and legacy engines are unchanged. Codemagic remains a future option only.

## Implementation batches

- `ad868b5f8ad68d196e6ca1c936b6f4d2c6b7838c`: mobile audition/import/crossfade fixes.
- `1c514155f37c53b83b47d6904f77161a6e6e8f67`: traffic reservation, geometry validation and camera lifecycle.
- `29222b7d73d52b5cd09bfae4b5d0bbbe99ea5982`: session budgets, pause, HUD, career recovery and update guard.
- `1542ce291f81eeab9c9d20df4a761b0f2a6b33ad`: recover interrupted soundpack swaps at startup.

Next acceptance work requires the actual V2 archive plus explicitly authorized runtime/device verification. The remaining larger features listed above must not be described as completed by this patch.
