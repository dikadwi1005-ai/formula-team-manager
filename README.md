# Gridforge: Pitwall

**Active development: Unity 6 + C# for Android**. See [Unity migration](unity/README.md) and [migration scope](docs/UNITY_MIGRATION_0.md). The previous verified [native LibGDX 0.5.3](native/README.md) remains available as a fallback, and the original Godot project remains untouched at root. Unity APK is only produced after a successful licensed build. [GitHub Actions](https://github.com/dikadwi1005-ai/formula-team-manager/actions).

Independent offline formula race management simulation, not affiliated with F1, FIA, Frontier or teams. Actual geographic data and licensed independent models are credited in [ASSETS.md](ASSETS.md). Do not claim identity with or use extracted commercial game assets.

## Legacy notes

An original offline, native Android formula racing team management game built with Godot 4.7.2. Independent and not affiliated with Formula 1, FIA, EA, Frontier or teams.

## Alpha 0.3.1 — 2026 chassis & world calendar

- **Two actual independent 2026-style models:** Tyler_Dave's RB22 fan model and CarlosCG31's Formula F226. Rigged wheels, original fictional team paint, restored unbranded detail textures and two optimized meshes for mobile. No assets extracted from commercial games.
- **24 venues from the 2024/25 calendar + Sepang**. Bahrain, Shanghai, Monza, Monaco, Spa and 13 more have telemetry heights, actual terrain grids, mapped roads, landcover, building footprints and surroundings, with original 3D reconstruction. The remaining 7 including Sepang have real GPS geometry and approximate scenery. See ASSETS.md.
- Redesigned landscape race-control HUD: wider race broadcast, 20-car timing tower, four cameras, GPS minimap, two drivers, battery/fuel/tyre gauges, live team radio, pace and energy controls, pit calls and estimated pit loss/stint length.
- Calendar browser, team HQ, 3-lap sprint, 6-lap short race or real scheduled lap count. Pit entry and exit positions use mapped side/distance where available, including non-wrapping pits.
- Simulated rivals independently consider tyre life, estimated degradation cost, pit loss, compounds, undercut, and adjust pace and battery with traffic, fuel and temperature. Passing, defense, slipstream and energy-assisted overtakes use an independent race model.
- Offline management racing: two drivers, 20 fictional entrants, results, points, earnings, garage upgrade and on-device save.

## Android playtest

[Actions → Android playtest](https://github.com/dikadwi1005-ai/formula-team-manager/actions) → successful run → Artifacts → **gridforge-android-0.3.1**. Download and extract the APK; install the ARM64 debug build on an Android phone. A fresh signing key may require uninstalling the older APK, which also removes its local career data. This is not a Play Store release. Visual test output is available as **gridforge-preview-0.3.1** on the same run.

The source and runtime assets are in this repository, including all 25 venue datasets; the APK does not fetch models or maps over the network.

## Tests

```sh
godot --headless --editor --path . --import --quit
godot --headless --path . --script res://tests/test_race.gd
godot --headless --path . -- --smoke-test
```

The game remains an alpha race-management vertical slice. 2026 car geometry comes from independent public models; circuit visuals reconstruct real-world geographic data rather than laser scans. Exact pit lane shape/width, detailed landmarks and race engineering regulations, active wing motion, weather, practice/qualifying, full contracts/staff and further career systems are not complete. Battery-assisted overtaking is a simplified approximation, not exact FIA mode logic. Mobile frame rate needs on-device profiling.

See [ASSETS.md](ASSETS.md) for credits, database licensing and model changes.
