# Gridforge Pitwall — v0.4.1
Native Android / Java 17 / LibGDX 1.13.1, OpenGL ES 3 and glTF/PBR (gdx-gltf 2.2.1). No Godot runtime in the new APK.

The previous Godot project remains at the repository root as a fallback, separate from the new app. Landscape, offline, local preferences and race results. 25 event layouts, 22 drivers, 5 tyre compounds, AI pit decisions, independent pace/fuel/battery commands, dynamic rain, live timing and sectors, pit strategy chart, and four cameras. Choose 12-lap, half or full GP. Both 2026 models support independent front/rear flap hinges, rolling wheels and front steering. Physical regulation-inspired simplifications and estimates, not FIA software. Circuit geography and source details in ASSETS.md; telemetry/terrain coverage differs by venue, buildings are generalized geometry. 
   
Build: `gradle -p native :core:test :android:assembleDebug` (JDK 17, Gradle 8.9, Android SDK 35).
Desktop: `gradle -p native :desktop:run`. CI captures actual frames using `--preview`.
Android debug APK is built and signed by GitHub Actions: Native LibGDX Android.
   
Balanced, High, Ultra use increasing render distance and near-car model complexity. Target 60 fps, not a measured guarantee on POCO F3; verify on actual hardware. Frame-rate telemetry available in race HUD. No external network needed during play.

## 0.4.1 Weekend operations
Independent original mobile race interface, selectable practice setup feedback and simulated qualifying, editable multi-stop strategy and fuel loading, automatic pit calls, fresh tyre inventory, tactics including overtaking/defence and tyre conservation, history charts, and in-game settings. The 3D view uses a scalable framebuffer independently of the full-resolution UI. Targets 60 fps but performance depends on device; adaptive scale can be toggled.
