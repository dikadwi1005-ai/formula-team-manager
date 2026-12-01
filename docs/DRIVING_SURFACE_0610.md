# v0.6.10 — Bahrain driving surface, formation and safe display

Regression reported by player on 0.6.9: car flicker/judder on curves, cutout clipping, apparent scale/pit distances, formation parking outside grid, unstable broadcast camera, inaccurate driving, kerbs and architecture.

## Changes
- Offline height atlas projected from the licensed source asphalt mesh, sampled bilinearly at runtime. 2 m longitudinal stations, 1 m lateral spacing, 64,397 valid samples. Removes per-frame physics queries and collider-dependent chassis placement from driving; wheel contact, pitch and roll on consistent geometry.
- Source-model main-track and pit surface sampled independently; centerline and line frame shared with the visual mesh. Ackermann steering is smoothed; model families share wheelbase and width. AI cars use relative gap braking and smooth pit lane taper, marked service positions and queued stops.
- 24 staggered boxes at 8 m spacing on the source main straight; formation ends when every car has reached its own box at rest. Limited warm-up weave on suitable straight portions; 12 marked service stations.
- Source pit wall top brought to 1.08 m, 2.1 m catch fence, detailed kerb texture and source lamp locations. Reuses licensed track model; source placement and architecture are approximate, not a measured survey.
- Fixed broadcast camera stations with damped target and shot dwell; independent opening flyover; practice and qualifying use the driving scene.
- Full display backdrop with touch-safe child bounds, live cutout/orientation changes, fullscreen landscape both directions, Unity frame pacing. Saves remain compatible.

## Verification
- Local managed weekend, formation and display: 260 checks passed.
- Local authored wet/dry 12-lap deterministic simulations with 22/24 cars: 33 checks passed, including pit station stop and continuous motion.
- Independent GLB projection: 0 main-track and 0 pit sample misses; 24 grid marks, 12 service marks, actual lamp positions, access clearance verified. Source elevation range 16.5292 m (not certified Bahrain survey).
- The comparison images are offline renders with project meshes, not Unity Android screenshots.
- CI Unity compilation, runtime editor checks, APK and player device test are required before calling the visible flicker resolved. No exact F1 broadcast footage/asset reproduction. Camera stations, source kerbs/pit buildings and car models remain approximations; exact tire/energy/traffic/aero behavior requires further validation.
