# Gridforge Pitwall — Unity migration 0.6.0
Active development target: Unity 6.0.66f1, Android ARM64 IL2CPP. The verified LibGDX 0.5.3 and historical Godot are retained unchanged. Unity does not overwrite the native app (different package identifier) or its saves. This is migration work, not a claim of an already playable APK.

## Build
Open `unity/` in Unity 6000.0.66f1 with Android Build Support, select **Gridforge > Prepare Project and Open Pitwall**. This imports the repository's two licensed GLB models through Unity glTFast and decompresses the 25 existing geographic venues. Press Play. Batch method `Gridforge.Editor.UnityBuild.BuildAndroid` prepares and builds an ARM64 APK. GitHub Actions workflow **Unity Android Migration** always runs the C# regression suite and only runs licensed Unity build if configured. Use GameCI's legitimate activation process https://game.ci/docs/github/activation/. Never put credentials in source or chat.

## Implemented migration scope
- Independent C# port of Java RaceSim, RaceControl, Weekend, Career, Track and Java deterministic RNG; 22/24 grid, actual pit positions, compounds, battery, wetness, aero, pit strategy, race finish and career points.
- Native Unity player, 3D geometry constructed from actual geographic path and elevation, kerbs, pit markings and two existing CC BY 4.0 independent models; imported wheel/front/rear flap nodes drive animation. Camera trackside/chase/onboard/aerial. New distinct midnight/teal management HUD, safe area and retained UI controls.
- Team picker, custom 12th team, weekend setup/qualifying/strategy, race commands, standings, career development, personnel, finance, versioned Unity saves, graphics presets, FPS/p95/memory profiler.
- Existing models and surface source retained; no proprietary game assets. Environment migration lacks mapped buildings/trees/roads and detail, per-team unique models, driver animation, and Unity visual benchmark until editor is actually run. Old Java save migration remains a separate requirement; old app ID and data are not overwritten. Build, Unity scenes and imported assets must be verified with licensed runner before declaring game playable. Unity built-in rendering is provisional; URP quality/optimization pass follows visual testing.

## Regression
`dotnet run --project unity/CoreTests/Gridforge.CoreTests.csproj -- assets` runs the independent logic against actual roster and all 25 track datasets. No Unity credential needed for this test. Test the HUD and 60 FPS on a POCO F3 only after verified APK exists. Profiler is approximate, no GPU timing/draw-call instrumentation yet. Existing JS/Godot/Java files and assets not removed.

## Asset credits
See ../ASSETS.md. The existing two licensed 2026-inspired car models are by Tyler_Dave and CarlosCG31; independent adaptations preserve CC BY 4.0. Circuit data derived from OpenStreetMap contributors (ODbL), OpenF1 and other credited geographic sources. No licensed F1 Manager game assets or exact proprietary UI are used.
