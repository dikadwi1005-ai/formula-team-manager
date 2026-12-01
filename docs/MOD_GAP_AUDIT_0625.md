# Re-audit of user-provided mods — v0.6.25 (independent implementation)

## Method and evidence
- The four earlier supplied archives are present. TimingTower and BigLogos
  contain only cooked .pak packages (no portable source/mesh). TeamCams
  contains a README and Lua files; FormationLap has a substantial user
  manual and update notes. Function descriptions were assessed from the
  manuals; code, assets and presets are not copied or executed.
- Season Update is available as its earlier 1,029-entry filename/size
  inventory, including 92 relevant package families (see
  SEASON_MODEL_INVENTORY.md). Cooked package labels are not evidence of
  recoverable meshes, exact textures, physics values or animations.
- RRacing V5 and separate commentary voice archives were not present in
  the inspected input set. No new engine audio samples were identified.

## Gap inventory and priority

| Source / area | Current independent implementation | Remaining work |
|---|---|---|
| TeamCams | Team profiles, 11 camera modes, car-local anchors, new 11-control editor in this version | Verify optical calibration on every team and track, clipping near halo/wing, optional export/import of own settings |
| Timing tower | 22/24 rows, 7 selectable metrics, pit marker, fastest lap, position delta | True transponder-style time gaps using crossing history rather than distance approximation; sector colors/deltas, pit stop loss and detailed tyre information |
| Team identity | Original mark + actual team code | Independently cleared graphic assets and higher-quality original typography/identity, full team consistency across menus |
| FormationLap normal | Staggered release, warming, settled grid, skip, per-driver status | Pit-lane starters, more accurate approach and start presentation |
| FormationLap wet/start/restart | VSC and local yellow only | Physical safety car model, escort/queue, wet standing/rolling starts, restart after red flag, controlled release; must not teleport cars or corrupt classification or resource state |
| FormationLap map | New optional live race map this version | Safety-car marker once physical SC state exists; neutralization zones |
| Season Update chassis/animation | 12 independently licensed/derived meshes, articulated cockpit wheel and aero, driver head/helmet | Higher-quality independent helmet patterns, fitted cockpit details and human rigs; actual wheel removal/jacking, complete crew choreography |
| Season Update team packages / HQ | Team-colored garage, original equipment and crew | Team-specific interior geometry and textures, monitor data, engineering desks, pit wall, driver apparel and HQ facilities |
| Season Update circuit / zones | Authored Bahrain circuit, existing generic active-aero straight gating | Independently sourced real zone boundaries per venue, signage, flags, physical safety car, environment detail; package names alone do not provide zone coordinates |
| Season Update database | Existing 2026 roster, generic strengths, strategy/wear/traffic and setup systems | Independent team/power-unit performance calibration, stronger AI, practice feedback, development and tyre/energy balancing; actual cooked database values not accessible |
| Audio | Existing generic licensed sampled engine families, event captions | Legitimate distinct recorded 2026 engine banks, commentary recording or optional TTS; IntroAudio package is not confirmed engine audio |

## Changes actually implemented in v0.6.25
- A mobile touch editor available under Camera > EDIT ONBOARD. Eleven
  bounded parameters control position, pitch/yaw/roll, lens, horizon lock,
  pitch and yaw stabilization, and suspension-derived vibration. Saved
  settings are local and independent for each team and camera mode; both
  drivers share the team setting. Cancel and reset are reversible.
- Optional race/formation map based on the actual track route and each
  simulated car's real lane and station. The existing session map now also
  depicts the pit lane. No safety-car marker until a physical SC exists.
- New core and Unity startup regression checks for camera bounds,
  independent team/mode keys, actual local mount/lens adjustment and restore.
- No copied mod code, graphics, meshes or camera tune values. Preserve
  default optics, APK identity and signing / update channel.
