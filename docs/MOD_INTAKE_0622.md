# v0.6.22 — independent broadcast and formation adaptation

Input audit (user-provided Drive folder): 2025TimingTower_v1.1.zip, BigLogosModV5.zip, FormationLap_v0.34.zip, TeamCams.rar. The first two contain cooked Unreal packages; FormationLap contains UE4SS Lua and a loader; TeamCams contains Lua and camera configuration. No standalone engine recordings, voice recordings or FBX/GLTF chassis were found in the archives' visible file inventories. No package, proprietary visual, audio, script or camera preset is shipped in Gridforge. The implementation is independent C# and existing licensed PCM / original graphics.

- Race tower: tap its heading to cycle leader gap, interval, last lap, best lap, tyre age and latest completed sector. Starting tyre display during formation; 22/24 rows and persistent visibility are unchanged. Gap still uses the race simulation's existing estimated timing, not real transponder measurements.
- Original team marks enlarged and tied to roster source identity (not rearranged grid slot). No imported official logo or livery.
- Ten cameras; independent stable team IDs, distinct approximate onboard anchors and optics, left/right nose views, car-local mounting without world-space interpolation, damped horizon and pitch. Camera settings are original tuning, not official telemetry or copied mod presets.
- Formation: phased field release/warm-up/grid reforming, settled count, skip to actual starting lights (not to race results). Grid release revs use the existing licensed recorded engine mixer, not a new sample. No effect on race time, fuel, tyre wear, classification or saves.
- Original English commentary captions use live race-control events, fastest laps and lead changes. No imported commentary recordings, synthetic voice or UE4SS.
- Unimplemented by this adaptation: physical safety car, wet rolling/standing-start procedures and red-flag restart (the current race director supports local yellow/VSC, not those full procedures); external season/AI packs have not arrived.
- Version code 82; application ID, signing configuration and update protocol unchanged.
- New core tests: metric cycling/values, team camera identity, departure rev, formation skip, once-only commentary. Editor gate verifies all ten camera modes and both nose anchor coordinates. Existing checks preserved; Android playtesting is still required.
