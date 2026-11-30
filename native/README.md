# Gridforge Pitwall — v0.5.2
Native Android / Java 17 / LibGDX 1.13.1, OpenGL ES 3 and glTF/PBR (gdx-gltf 2.2.1). No Godot runtime in the new APK.

The previous Godot project remains at the repository root as a fallback, separate from the new app. Landscape, offline, local preferences and race results. 25 event layouts, 22 drivers, 5 tyre compounds, AI pit decisions, independent pace/fuel/battery commands, dynamic rain, live timing and sectors, pit strategy chart, and four cameras. Choose 12-lap, half or full GP. Both 2026 models support independent front/rear flap hinges, rolling wheels and front steering. Physical regulation-inspired simplifications and estimates, not FIA software. Circuit geography and source details in ASSETS.md; telemetry/terrain coverage differs by venue, buildings are generalized geometry. 
   
Build: `gradle -p native :core:test :android:assembleDebug` (JDK 17, Gradle 8.9, Android SDK 35).
Desktop: `gradle -p native :desktop:run`. CI captures actual frames using `--preview`.
Android debug APK is built and signed by GitHub Actions: Native LibGDX Android.
   
Balanced, High, Ultra use increasing render distance and near-car model complexity. Target 60 fps, not a measured guarantee on POCO F3; verify on actual hardware. Frame-rate telemetry available in race HUD. No external network needed during play.

## 0.4.1 Weekend operations
Independent original mobile race interface, selectable practice setup feedback and simulated qualifying, editable multi-stop strategy and fuel loading, automatic pit calls, fresh tyre inventory, tactics including overtaking/defence and tyre conservation, history charts, and in-game settings. The 3D view uses a scalable framebuffer independently of the full-resolution UI. Targets 60 fps but performance depends on device; adaptive scale can be toggled.


## 0.4.2 Race director & roster
- Real-world **opening-season 2026** driver names, race numbers and team names as factual data, with all 11 teams selectable. The game is unofficial; badges, interface, car paint and strategy ratings are independently designed. No commercial game assets or official team logos.
- Roster references: [2026 line-up](https://www.formula1.com/en/latest/article/who-are-the-2026-formula-1-drivers.3mVj9UTWK7Puz2QuScnzuz), [confirmed 2026 driver numbers](https://www.formula1.com/en/latest/article/all-the-2026-f1-driver-numbers-confirmed-in-full.5rh7o9mPntG7NerzVk9onc). This is a fixed January 2026 snapshot, not a live driver database.
- Race director records local yellows, virtual safety car releases, pits, weather and lead changes. Virtual safety periods restrict pace, active aero and passing attempts, and reduce estimated pit-loss time; rivals evaluate strategic stops. This is a simplified simulation, not an official safety-car regulation implementation.
- Both-driver quick controls, new timing tower and team-picker, engineer decision support, forecast graph, closer chase camera, fixed trackside TV views, start grid and pit stall markings, wet asphalt tint and lighting.
- Existing original independent meshes and geographic circuit reconstructions retained. Ultra/60 FPS is a target, not an on-device benchmark.


## 0.4.3 Immersive mobile race desk
- Native race visuals fill the full-width canvas. Compact live timing and track-status HUDs overlay the 3D broadcast; optional hide-HUD camera mode. Eleven accessible timing rows per page retain all 22 drivers.
- Independent, permanently visible driver control decks, each with selectable pace, tactics and pit screens. No switching through a single shared driver panel. Driver-specific pace, fuel and ERS commands are exercised through actual touch hit targets by the desktop preview test.
- Original warm graphite/orange race visual identity with distinct intensity colors and compact weekend progress navigation. Two-driver stint comparison and projected race times are visible together, with live progress and forecast indication.
- Rendering remains scalable for mobile; graphical frame rate on a physical POCO F3 is not benchmarked.

## 0.5.0 Team principal career
- A persistent per-team career across the existing 25-event alternate calendar, with 22-driver and 11-constructor standings, race payouts, spending cap, commercial agreements, driver morale/coaching, engineering staff, facility upgrades and component designs. These affect qualifying, race pace, thermal management and pit time; rival development evolves each third round. Season rollover preserves infrastructure. Quick races remain outside career standings.
- Interactive headquarters and final classification; starts on TV camera, revised track furniture, detailed mapped facades, rubbered racing line, smaller kerb segments and guardrail detailing. Only the selected car gets the high-detail model; paused frames are reused when camera and scene are unchanged.
- Power delivery faults can affect lap pace and be repaired during a pit stop. Original models and generalized track geography retained; no commercial-game assets. Physical-device performance is unverified.

## 0.5.1 Presentation pass
- Cached 3D portrait of the chosen team's car in headquarters; closer trackside camera anchors to prevent mapped buildings obstructing the view.

## 0.5.2 Presentation refinement
- Closer car showroom framing and cache invalidation on app resume.
