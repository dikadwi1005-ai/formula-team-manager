# v0.6.27 — linked chassis motion and physically mounted active-aero panels

Reference inventory: `!!BaseCarSkeleton_P`, `CarAnim_P`, `2026 Tyres`,
`2026 Wheels`, vehicle-specific steering wheel and chassis groups, and
`Track Straight Mode Zones/OvertakeZones_P` from the user-supplied season
pack. This is a cooked Unreal package filename inventory; no extracted
animation, spline, skeleton, mesh, proprietary code or other game asset is
used. All fitting uses Gridforge's independently authored neutral GLBs.

* One applied planar yaw determines separate Ackermann steering angles and
  cockpit steering. Incremental rigid hub motion gives roll travel projected
  onto each tyre plane. Distance-based yaw lock and a standstill hold prevent
  turning in place. Two local inverse road-coordinate solves sample the kerb
  under the actual hubs. No separate independent wobble on asphalt.
* Front, rear upper and rear middle aero panels rotate around fixed,
  measured axes. Separate fixed shafts for inverted configurations; phase
  offsets come from cross-section clearance, not arbitrary time delays.
  The cockpit shaft follows the source steering grip plane, including its
  pronounced tilt on McLaren-derived cars. Neutral vertices are preserved.
* The continuous, geometry-derived straight envelope closes before the
  braking window; dry, pit, minimum speed and race-control checks gate it.
  These are game-derived zones and not FIA timing-loop coordinates.
* Offline fitting: 12 models, four sampled span sections each, measured
  sweep against fixed body and adjacent section convex envelopes. Maximum
  added envelope penetration: front 3.007 mm (McLaren-derived geometry),
  conventional rear 0.390 mm, inverted rear 0.390 mm. This is a conservative
  sectional proxy, not a claim of watertight swept-volume clearance. The
  front range is limited to measured motion where the original model's
  close-spaced geometry permits it.
* Core C# regression includes left/right 180-degree 12 m-radius hairpins,
  exact inner/outer wheel arc lengths, stop/hold, full Bahrain projection
  and active-aero safety. Unity startup QA exercises actual panel mesh
  transforms and fixed shaft radii through the entire reversible stroke.
  Device frame pacing and visual confirmation remain separate from these
  numerical tests.
