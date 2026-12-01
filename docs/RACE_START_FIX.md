# Start Race freeze — Android 0.6.1 hotfix

Owner reported that Start Race did not enter the race. 0.6.0 build run [46556808356](https://github.com/dikadwi1005-ai/formula-team-manager/actions/runs/46556808356) succeeded, including 4,059 road and 220 pit Unity collider samples and all 80 C# regressions, but had no runtime scene-start smoke test. Build success is not proof of Android launch. Device logs were not provided.

## Code finding and fix
The original button synchronously loaded all GLB models, built the track and instantiated every car on the Unity main thread before drawing the race HUD. It assigned the live simulation early, so a setup exception left a partially initialized world and repeated Update exceptions. The exact POCO F3 runtime exception remains unverified.

0.6.1 renders the loading page first, asynchronously loads the three model resources with per-resource 90-second watchdogs, stages geometry and one car per frame, and only commits the live simulation after every car and the camera are ready. Failure returns to a recoverable error screen with the stage and exception; career save remains unchanged. UI duplicate launch is guarded. Car hierarchy traversal is reduced from six searches to one. All prefabs, route geometry, textures, save schema, and race rules are retained. No procedural fallback for Bahrain.

## Regression build gate
- 80 existing .NET checks retained; 5 new RaceLoadGate success, failure, disposal and cancellation checks, expected total 85. Run: `dotnet run --project unity/CoreTests/Gridforge.CoreTests.csproj -- assets assets/authored/bahrain/bahrain_authored_route.json` after the normal authored asset preparation.
- Unity editor build validation loads the actual Resources prefabs and drives the same staged scene construction for Bahrain 22/24 cars and one other venue, then verifies a live simulation tick and camera. Also injects a renderer-free test car and verifies the startup gate does not activate the race. This is not a device test and does not reproduce asynchronous GPU texture upload.
- Version/build code 0.6.1/61; Android application ID stays the same. Install as an update if signature matches, do not delete old saves. Test Start Race, observe the stage text, Bahrain 22 and custom 24 cars, return-to-plan/retry, and complete a short race. If stuck, capture stage or `adb logcat -s Unity AndroidRuntime`.
- Performance: asset data and draw calls retained; startup work distributed over multiple frames; coroutine/state allocations only while loading. 0.6.0 build reported 76.7 MB uncompressed Bahrain assets, 15.4 MB detailed car, 0.56 MB grid car (build accounting, not runtime RAM). Startup and 60 FPS Balanced still need POCO F3 measurements. No result recorded before a successful start.

Status: code submitted for CI; APK 0.6.1 and device verification pending.

## CI result
[0.6.1 pipeline run 46563624120](https://github.com/dikadwi1005-ai/formula-team-manager/actions/runs/46563624120) — [C# regression 85/85 PASS](https://github.com/dikadwi1005-ai/formula-team-manager/actions/runs/46563624120/job/142357168029), including all 80 prior checks and 5 launch gate checks. Source art generation passed. The Unity Android build is running, and the new editor startup checks, APK publication and POCO F3 verification are not complete.
