# Gridforge: Pitwall

Original native Android formula team management game built in Godot 4.7.2. Not affiliated with Formula 1, FIA, or any real motorsport series. All teams, drivers and the circuit are fictional.

## Alpha 0.1: playable race loop

- 20 open-wheel cars; two Gridforge drivers managed independently.
- Sagara International Circuit, a 2.38 km custom 3D track.
- Choose initial tyres and race distance (3, 6 or 12 laps).
- Live 3D race with four camera views, timing tower and track map.
- Pace commands, fuel and ERS management, tyre wear and AI pit strategy.
- Queue a pit stop, choose tyre compound and cancel before pit entry.
- Pause and change time scale (1×, 2×, 4×, 8×).
- Finish classification, team points and earnings.
- Spend earnings on aero upgrades, which affect car pace; career saved on device.
- Offline, landscape, arm64 Android.

## Android playtest

Open **Actions → Android playtest → successful run → Artifacts → gridforge-android-0.1.0**. Download and extract the artifact, then install the APK. This is a debug build, not a Play Store release. Each Actions run generates a fresh debug signing key, so uninstall previous playtest APKs before installing a build if Android reports a signature conflict (this deletes its locally saved career).

## Engine and tests

The source lives in this repository. `project.godot` opens the Godot project. GitHub Actions imports assets, executes deterministic simulation and scene integration tests, then signs and exports the arm64 APK.

```sh
godot --headless --editor --path . --import --quit
godot --headless --path . --script res://tests/test_race.gd
godot --headless --path . -- --smoke-test
```

## Development roadmap

1. **Race alpha (this version):** one circuit, race strategy, results and basic team progression.
2. Race weekends: practice, qualifying, grid penalties, rain and safety cars.
3. Multiple original circuits, calendar, season standings, driver contracts and staff.
4. Improved AI overtaking, tyre temperatures, damage, reliability and race broadcast cameras.
5. Mobile graphics presets, touch usability, device profiling and release signing.

This is a vertical slice, not a full season simulator. The race engine uses deterministic progress and lane-based overtaking, not a full vehicle physics model. Only one circuit is available. Performance on individual handsets needs device testing.

## Asset credits

See [ASSETS.md](ASSETS.md) for license and modifications.
