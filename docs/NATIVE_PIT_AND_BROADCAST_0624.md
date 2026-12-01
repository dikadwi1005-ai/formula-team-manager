# GRIDFORGE v0.6.24 — original race presentation

## Scope
The supplied season archive was inventoried package by package. Identified 11
chassis, 11 team liveries, base skeleton/tyres/wheels, CarAnim, individual
helmet and steering wheel packages, team uniforms, garage branding, cockpit
materials and miscellaneous venue/UI packages. Cooked Unreal assets and
third-party code are not extracted, reused or reverse-engineered to recreate
the mod. This implementation is original and uses the project's independently
licensed source geometry. It is not official team art or a port of F1 Manager.

## Models / animation
- Procedurally authored real glTF meshes: driver's full-face helmet with
  curved visor, accent, vents; mechanic with individual hip, head, shoulder,
  elbow, thigh and shin pivots, suit panels, gloves and boots; garage tool
  cabinet, trolley with four round tyres, wheel gun, jack and spare tyre.
- Helmet anchor is chosen per source cockpit; roster number controls original
  accent colors. Driver head turns and pitches as the car steers/brakes.
- Twelve existing chassis gain an articulated cockpit steering-wheel node.
  Complete connected islands inside a measured cockpit envelope move from the
  original body index list to the wheel; neutral triangles are preserved and
  the new pivot remains fixed. The QA report records 6,003–11,221 real source
  triangles per wheel. No new steering geometry or copied mod file.
- A pooled four-mechanic service squad appears for the viewed pit stop, with
  wheel guns, spares and front/rear jacks. Actual race stop time drives
  approach, crouch, tool engagement, visual spare swap and clearance. This is
  visual presentation: actual tyre changes, duration and repair remain
  simulation-owned. It is not a full 20-person pit crew or motion-captured animation.
- Setup garage displays the new carts and articulated idle mechanics.
- Original assets are generated on the runner and resource-imported during
  Unity preparation. Counts: helmet 1,192 triangles; mechanic 5,380;
  equipment 6,416. One shared mesh set, fixed-size pool; no extra physics
  colliders. Android FPS and clipping remain to be verified.
  
## Four earlier mod functions
- Timing: tap header to select one of seven explicit live metrics, including
  grid-position delta, pit in/box/out indicators; full 22/24 field persists.
- Team identity: original mark plus actual short team code in each row, not
  copied trademark or texture.
- Formation: per-driver WAIT, ROLL, WARM, RETURN, GRID state; settled count,
  existing skip-to-lights remains. Does not change race/tyre/fuel state.
- Cameras: helmet-mounted view, existing team camera profiles, automatic
  selected pit-service broadcast shot. Race commentary captions now cover
  completed stops from all cars; no imported voice recordings.

## CI
Generate source pit art, independently check articulation, run C# core tests,
verify all twelve steering pivots and helmet attachments in Unity startup
smoke, then signed Android ARM64 build v0.6.24 (version code 84).
Existing signing and update channel configuration are untouched.
