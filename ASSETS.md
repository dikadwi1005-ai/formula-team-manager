# Asset and data register — 0.3.1

The game is an independent formula racing team management simulation. The cars are licensed fan/engineering models, **not** official manufacturer CAD or assets extracted from any commercial game.

## Vehicles

| In-game file | Creator and source | License | Changes |
| --- | --- | --- | --- |
| `assets/formula_2026_rb22.glb` | **Tyler_Dave**, "2026 Redbull RB22", Sketchfab; [distributed GLB and credits](https://github.com/AgentiLoop/F1/blob/main/models/CREDITS.md) | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Kept the independently authored geometry, decoded Meshopt, removed trademark decals, numbers and branded paint; retained non-branded carbon, component and normal maps, normalized width to 1.90 m, reduced mesh density to approximately 58k triangles, split wheels into four pivot meshes, new independent paint and material values. |
| `assets/formula_2026_f226.glb` | **CarlosCG31**, [Formula F226](https://sketchfab.com/3d-models/formula-f226-a4dd03155ab64a6a9b7c677af189c1a1); [BadCodesGG adaptation & credits](https://github.com/BadCodesGG/interactive-f1#credits) | [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) | Upstream grouped and neutral-painted model; decoded Meshopt, normalized orientation and width, reduced mesh density to approximately 17k triangles, four wheel pivots, replaced paint finishes with independent fictional team colours. |

Car material and shape are adaptations; no official liveries, logos, game models, or licensed game UI are included. The real-world 2026 concept styling is not a claim of exact technical homologation.

## Five chassis atlas (Unity v0.6.11)

Five separately authored fan models, all by **Dave Love SketchFab (@Tyler_Dave)**, downloaded directly from their original-format files under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). These are independent licensed fan meshes, not manufacturer CAD or commercial-game assets. All original textures, trademark decals and driver numbers were removed; original body panels and source geometry retained, duplicate/degenerate triangles removed, source wheel axes and two movable blade panels separated, metric width and wheelbase normalized and geometry reduced while protecting the characteristic shape. The independent team paint system replaces all source liveries. 
   
| Packaged file | Original model | Final triangles |
|---|---|---:|
| `assets/native/rb22_active.glb` | [2026 Redbull RB22](https://sketchfab.com/3d-models/2026-redbull-rb22-0a3d24a58e0549d591a5a48c22eec383) | 134,841 |
| `assets/native/sf26_active.glb` | [2026 Ferrari SF-26](https://sketchfab.com/3d-models/2026-ferrari-sf-26-e5ca6cecdc42449283f4bed27360f2a7) | 134,123 |
| `assets/native/w17_active.glb` | [2026 Mercedes W17](https://sketchfab.com/3d-models/2026-mercedes-w17-b806f1e70aa343219e7158169549b97b) | 129,640 |
| `assets/native/mcl40_active.glb` | [2026 McLaren MCL40](https://sketchfab.com/3d-models/2026-mclaren-mcl40-96214ad5624f42a0861f77008f8d29e7) | 134,062 |
| `assets/native/r26_active.glb` | [2026 Audi R26](https://sketchfab.com/3d-models/2026-audi-r26-32bf228264b047669b100b0f1b8769ac) | 130,894 |

Other teams use repainted geometry proxies as specified in the chassis catalog. No claims are made that their proxies are exact manufacturer bodywork. 

## Venue databases

`assets/tracks/calendar.track` contains the real 24 shared 2024/2025 circuits and a heritage Sepang event. Individual gzip JSON `*.venue.track` files are ready to load in-game. They contain:
- Real traced layout from [bacinger/f1-circuits](https://github.com/bacinger/f1-circuits), copyright (c) 2019–2025 Tomislav Bacinger, [MIT](https://github.com/bacinger/f1-circuits/blob/master/LICENSE).
- 18 centerlines, timing lines and vertical profiles derived from actual 2024 racing telemetry (2023 at Silverstone and Interlagos), [OpenF1](https://openf1.org), via published factual coordinate arrays [AgentiLoop/F1 src/circuits.mjs](https://github.com/AgentiLoop/F1/blob/main/src/circuits.mjs). Banking profiles at Zandvoort and Jeddah also derived from published angles. Resampled at ~6 m.
- Mapped buildings and grandstand footprints, water/coast polygons, wooded areas, isolated tree locations and pit entry/exit/side data: © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), [Open Database License 1.0](https://opendatacommons.org/licenses/odbl/1-0/); coordinates from public [AgentiLoop/F1 per-venue data](https://github.com/AgentiLoop/F1/tree/main/src/tracks) and [pit data](https://github.com/AgentiLoop/F1/blob/main/src/pits.mjs). These derived OSM database portions are available here under ODbL 1.0; compressed JSON is machine-readable and can be decompressed using standard gzip. Changed by filtering around the course, simplifying footprints and converting to game-space metres, sampling vegetation from wooded areas.
- Ground elevation from Mapzen/AWS Terrain Tiles (SRTM, NED, EU-DEM, ETOPO1 and others), [source attribution](https://github.com/tilezen/joerd/blob/master/docs/attribution.md). Terrain resampled at 12 m and blended near roads.
- 6 calendar locations without telemetry terrain (Melbourne, Suzuka, Baku, Singapore, Las Vegas, Lusail) plus Sepang have GPS layouts and approximated terrain and scenery; Suzuka grade-separated crossover is estimated. Track widths, pit geometry between known entrance and exit, facades, race-specific temporary structures, kerbs, runoffs and barriers are independent estimates. These are not laser-scanned venue meshes.

The additional `assets/tracks/mapdetail.track` contains mapped OSM landcover classes and surrounding roads, filtered and resampled under the same ODbL 1.0 license.

The earlier TUMFTM files `assets/tracks/Sepang.track` and `Monza.track` remain historical resources (LGPL-3.0, OSM attribution); they are not used by the new race world. No source code from the other simulators is reused.

The older unused `assets/formula.glb`, `assets/formula_high.glb` and related materials are historical assets from [tevy.dev Formula Car v1](https://tevy.dev/models/formula-car), CC0 1.0. The race world no longer uses them.

## Other assets

- Barlow Regular, Medium, SemiBold, BoldItalic and Barlow Condensed SemiBold: The Barlow Project Authors; [Google Fonts](https://github.com/google/fonts/tree/main/ofl/barlow), SIL OFL 1.1, full notice in `assets/fonts/OFL.txt`.
- Kenney [Starter Kit Racing](https://github.com/KenneyNL/Starter-Kit-Racing) engine audio and older CC0 scene props.
- Dimitrios Savva / Poly Haven [Clean Asphalt](https://polyhaven.com/a/clean_asphalt); Charlotte Baglioni / Poly Haven [Leafy Grass](https://polyhaven.com/a/leafy_grass); Greg Zaal and Jarod Guest [Kloppenheim 03 Pure Sky](https://polyhaven.com/a/kloppenheim_03_puresky); Rico Cilliers [Tree Small 02](https://polyhaven.com/a/tree_small_02), CC0. Photographic textures compressed for mobile.

All UI, fictional team identities, track reconstruction meshes, race model, gameplay and tactical AI are independently implemented. Attribution also appears in game.

## LibGDX migration (0.4.0)

The new engine uses the existing independently licensed 2026 models. `assets/native/f226_active.glb` and `assets/native/rb22_active.glb` are derivatives of the respective CC BY 4.0 sources credited above. Changes: physically separate original movable wing blade geometry into front_flap and rear_flap nodes, with hinge origins; medium-distance F226 decimation; original fictional liveries. Track meshes are rebuilt from the same existing geographic data, not extracted from commercial games. Aero straight/corner state and electrical boost are independent simplified simulation features, not an exact reproduction of FIA control software.


## Bahrain authored circuit (Unity, integration candidate)
- *Dilmun (Grand Prix of Bahrain)*, Peter Collings, March 2023, [original art and source files](https://sourceforge.net/p/speed-dreams/discussion/tracks/thread/4365857cc3/), [Free Art License](https://artlibre.org/licence/lal/en/). Converted from author-provided AC3D mesh; X-axis correction, sub-metre seam snap, mobile texture and spatial batching, source asphalt-based route and pit-box coordinates. [Separate converted asset archive](https://github.com/dikadwi1005-ai/formula-team-manager/actions/runs/46555440262/artifacts/15443630819) and author source remain available independently. Source/common assets retained under their applicable licenses; common `concrete.png` and `tr-barrier.png` from the open Speed Dreams common artwork ([repository mirror](https://github.com/argos-research/speed-dreams/tree/master/data/data/textures)), exact blob IDs in converter. The artwork is a modeled approximation of Bahrain, not a laser scan. No extracted commercial-game model was added.

### Bahrain 0.6.6 mapped service access
The independently authored circuit remains the same Peter Collings / Free Art License source. Additional road strips use the existing `mapdetail.track` ODbL 1.0 database (© OpenStreetMap contributors), aligned, filtered, projected onto the model's terrain and rendered with the author's existing unmarked sandy asphalt texture. See `docs/BAHRAIN_ACCESS_066.md` for exact source/geometry checks and approximation limits.

- v0.6.9 original title composition: AI-generated garage/driver still and independently generated car/race crops, original Gridforge wordmark; not copied F1 Manager assets. Original vector controls and geographic track schematic rendered in Unity.

### v0.6.12 motion and venue detail
Original sidewall compound bands fitted to the five credited neutral chassis tyre meshes, using the source wheel-local coordinates (no source logos). Additional original catch-fence/parking mesh is based on the same Free Art License Dilmun circuit and ODbL mapped terrain/venue data; no extracted official game art. Modified circuit conversion and regeneratable source are in unity/Tools; see docs/MOTION_AND_BAHRAIN_0612.md for limits.

### v0.6.13 chassis rig derivatives

The five already-attributed neutral chassis resources are transformed at build time by
`unity/Tools/rig_formula_chassis.py`. No third-party geometry or marks are added:
the tool normalizes tyre profiles, separates connected rear aero panels and source
safety-light lenses, and preserves the original creators' attribution and licenses
above. Compound bands and stylized wet/intermediate groove overlays are original
generated geometry. Active-aero team configurations and safety-light behavior are
reference-inspired approximations; neither claims a licensed FIA electronic control
system nor exact homologated race-specific geometry.

### v0.6.14 original derivative chassis and scene details
Seven independently generated derivatives of the existing five credited chassis retain the underlying source creators' respective CC BY 4.0 licenses and attribution. Changes: body-profile warp, corrected normals, separate modeled rim spokes and machining profiles; unchanged tyre shape and aero pivots. The independent garage furniture, lights and stationary parking vehicles are regeneratable original additions to the Free Art License Dilmun venue and mapped ODbL parking layout. No proprietary manufacturer CAD, real team logos, sponsor assets or commercial game artwork were introduced. See `docs/REALISM_0614.md`.

### v0.6.15 original geometry and presentation
Team-specific closed wheel faces and relief profiles, pit bay geometry, timing tower, glass theme, contact shadow shader, reflective mirror shader and procedural engine audio are original Gridforge implementation. Wheel shapes are approximations informed by 2026 race photographs and technical regulations; neutral body geometry remains subject to the attribution above. No proprietary game interface, broadcast logo, audio recording or manufacturer CAD was copied.

## v0.6.18 — recorded race audio and original rim detailing
The offline sound bank is sourced from real recorded sounds, not from F1 Manager or another racing game's assets. Details, modifications and attribution are in assets/audio/ATTRIBUTION.txt. Supplier identity is unverified: the F1 sources are generic 2024 track recordings and should not be described as exact 2026 team engine sounds. The new original tyre sidewall text graphic uses the bundled open font; no photograph or game texture is reproduced.

## v0.6.19 — five-family recorded power-unit playback
15 mono 44.1 kHz PCM loops derived from distinct parts of the existing CC BY 4.0 field recordings, not proprietary game sounds and not verified manufacturer samples. See assets/audio/ATTRIBUTION.txt and manifest.json. The three original short loops are retained as archived source assets only; the APK uses the new bank.

## v0.6.52–v0.6.54 — realistic rigged & animated 3D showroom F1 driver model
- `assets/native/driver_rpm.glb`: Rigged 67-bone realistic humanoid avatar from [mrdoob/three.js `examples/models/gltf/readyplayer.me.glb`](https://github.com/mrdoob/three.js/blob/dev/examples/models/gltf/readyplayer.me.glb) (MIT License). Driven in Unity with real-time skeletal idle/hero animations, dynamic team racing-suit tinting, and matching 3D headshot portrait rendering.
- `assets/native/driver_figure.glb`: Fallback static driver derived from **Quaternius** Universal Base Character (CC0 1.0 Public Domain, via [Amnibro/amni-companion](https://github.com/Amnibro/amni-companion/tree/main/art/ubc)).

## v0.6.55 — real 3D Safety Car & closed-cockpit WEC Hypercar / LMGT3 models
- `assets/native/safety_car_amg.glb`: *2019 Mercedes-Benz AMG GTR Safety Car* by **OUTPISTON** ([CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/), uncompressed glTF 2.0 via [misha-met/Delta](https://github.com/misha-met/Delta/blob/main/assets/models/safety_car.glb)). Used as the live on-track FIA-style Safety Car (with flashing amber roof beacons) and repainted in team liveries for the WEC LMGT3 showroom.
- `assets/native/wec_hypercar.glb`: Original Gridforge sculpted closed-cockpit WEC LMH/LMDh prototype geometry (5.00 m × 2.00 m × 1.16 m) with teardrop glass canopy, shark-fin engine cover, rear prototype wing, LED light bars, forged 10-spoke wheels, and dynamic team paint materials (`paint_primary`, `paint_secondary`, `paint_accent`).




## User-Provided Google Drive 3D Models (v0.6.61)
- `assets/native/f1_w17_drive.glb` — 2026 Mercedes-AMG F1 W17 (optimized mobile GLB from user Google Drive `2026-mercedes-w17.zip`).
- `assets/native/f1_cadillac_drive.glb` — 2026 Cadillac MAC-26 F1 (optimized mobile GLB from user Google Drive `2026-cadillac-mac-26.zip`).
- `assets/native/f2_2024.glb` — 2024 Formula 2 spec car (optimized mobile GLB from user Google Drive `f2_2024.glb`).
- `assets/native/driver_f1_bell.glb` — Bell HP77 F1 Driver with HANS collar (optimized mobile GLB from user Google Drive `rhp_bell_hp77_driver_f1.glb`).
- `assets/native/wec_sc63_lmdh.glb` — 2024 Lamborghini SC63 LMDh Hypercar (optimized mobile GLB from user Google Drive `2024-lamborghini-sc63-lmdh.glb`).
- `assets/native/wec_bmw_lmdh.glb` — BMW M Hybrid V8 LMDh Hypercar (optimized mobile GLB from user Google Drive `bmw-m-hybrid-v8.zip`).
- `assets/native/wec_m4_gt3.glb` — 2021 BMW M4 GT3 (optimized mobile GLB from user Google Drive `2021-bmw-m4-gt3.zip`).
- `assets/native/wec_296_gt3.glb` — Ferrari 296 GT3 (optimized mobile GLB from user Google Drive `ferrari_296_gt3.glb`).
- `assets/native/wec_720s_gt3.glb` — McLaren 720S GT3 Inception Racing (optimized mobile GLB from user Google Drive `mclaren-720s-gt3-inception-racing.zip`).
- `assets/native/wec_911_gt3.glb` — Porsche 911 GT3 RS (converted OBJ+PBR to mobile GLB from user Google Drive `porsche-911-gt3-rs-free.zip`).

## User-Provided Google Drive 3D Models (v0.6.62)
- `assets/native/f1_amr26_drive.glb` — 2026 Aston Martin AMR26 F1 (mobile GLB from `2026-aston-martin-amr26.zip`).
- `assets/native/f1_r26_drive.glb` — 2026 Audi R26 F1 (mobile GLB from `2026-audi-r26.zip`).
- `assets/native/f1_mcl40_drive.glb` — 2026 McLaren MCL40 F1 (mobile GLB from `2026-mclaren-mcl40.zip`).
- `assets/native/f1_rb22_drive.glb` — 2026 Red Bull RB22 F1 (mobile GLB from `2026-redbull-rb22.zip`).
- `assets/native/red_bull_ring_2025.glb` — Red Bull Ring 2025 3D circuit layout & architecture (mobile GLB from `redbull-ring-2025-layout.zip`).
