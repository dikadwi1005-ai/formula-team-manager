# Gridforge: Pitwall

Original native Android formula racing team management game built in Godot 4.7.2. Not affiliated with Formula 1, FIA, or any real motorsport series. The teams, drivers and liveries are fictional. Course geometry is based on attributed real-world surveys.

## Alpha 0.2.1: real-track racing & tactical AI

- Two real-world circuit geometries: **Sepang (5.538 km)** and **Monza (5.791 km)**, with survey-derived centerlines and variable road widths.
- 20 open-wheel cars: highest-detail LOD0 cars for the two managed drivers, detailed LOD1 rivals; independent team colors, rotating wheels, tyre compound rings and animated DRS flaps.
- Reconstructed pit lanes, starting grid, curbs, rubbered racing line, runoffs, photographic asphalt, ground and sky materials, garages, grandstands, barriers and scenery. Environment layouts and elevation are approximations.
- Curvature-derived speed profile with anticipated braking, acceleration limited by speed, tactical passing lanes, defense, slipstream, DRS eligibility, lane/longitudinal separation, tyre thermal/grip and degradation effects.
- AI plans stops based on wear, remaining distance and compound; changes pace and ERS with traffic, temperature and fuel.
- Choose circuit, starting tyres and 3, 6 or 12 laps. Short-format races use adapted wear rates.
- Independent controls for two drivers: conserve/normal/push, harvest/auto/deploy and pit call with tyre choice.
- Four live cameras (chase, fixed trackside TV, aerial and front), classification, telemetry, pitwall radio and circuit minimap.
- Pause; 1×, 2×, 4×, 8× race speed. Results, constructor points, earnings, car development and on-device career save.
- Offline, landscape, native ARM64 Android.

## Android playtest

Open **Actions → Android playtest → successful run → Artifacts → gridforge-android-0.2.1**. Download and extract the artifact, then install the APK. This is a debug build, not a Play Store release. Each Actions run generates a fresh debug signing key, so uninstall previous playtest APKs before installing a build if Android reports a signature conflict (this deletes its locally saved career).

## Engine and tests

The source lives in this repository. `project.godot` opens the Godot project. GitHub Actions imports the assets, executes simulation and integration tests, smoke-tests the game, then signs and exports the native ARM64 APK.

```sh
godot --headless --editor --path . --import --quit
godot --headless --path . --script res://tests/test_race.gd
godot --headless --path . -- --smoke-test
```

## Development roadmap

1. **Race alpha 0.2 (this version):** real-world course data, detailed formula models, tactical race AI, two tracks, strategy and team progression.
2. Practice, qualifying, weather and wet tyres, incidents, safety cars and race penalties.
3. Season calendar, standings, driver contracts, staff and more development resources.
4. Improved track-specific scenery, authentic independent audio and broadcast direction, physics-based car handling.
5. Android graphics settings, physical-device profiling and release signing.

This remains a race-management vertical slice, not a full season simulator. The race engine estimates vehicle performance, lane-space and tyre behavior rather than simulating complete rigid-body dynamics. The data does not include elevation, official pit routes/speed zones or current circuit signage. Performance on individual handsets needs device testing.

See [ASSETS.md](ASSETS.md) and the in-game credits for license and modifications.
