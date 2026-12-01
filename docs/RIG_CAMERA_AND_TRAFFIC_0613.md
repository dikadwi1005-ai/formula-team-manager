# v0.6.13 — rig, camera and traffic
- Independently regenerate five existing chassis GLBs: round rolling tyres, separate
  two rear flap meshes and source amber/rear lens surfaces, preserve dark paint,
  opaque and double-sided body materials, and retain the original model attribution.
- Generate fitted tire compound bands and wet/intermediate groove overlays (not
  physically sculpted tread). All four wheels spin about measured rubber centers;
  suspension movement is damped, front wheels have independent steering.
- Smooth front and rear aero movement with team-specific packages: conventional
  flap, Ferrari rotating assembly, Red Bull opposite-direction assembly, McLaren
  H-wing interpretation. References: Formula1.com 2026 Bahrain pre-season and
  Miami technical reports, plus McLaren H-wing report. This is a generalized seasonal
  presentation, not a verified event-specific upgrade schedule. Source stock
  geometries and proxy components remain approximations.
- Safety lamp cues follow the published 2026 F1 descriptions: wet rear lamp, rear
  flashing for hazards/energy recovery, lateral amber for stopped/very slow cars
  and start failure. Exact FIA supplier firmware and flash timing not available.
- Six camera modes including orbit: drag, pinch, desktop drag/wheel, zoom and
  step buttons. Camera moves are bounded, safe-area aware, kept outside chassis and
  use architecture hull collision. Disable distance LOD/occlusion on cars; MSAA.
- Race AI collision reservation compares oriented body envelopes, adapts following
  gap to the actual inside/outside route and cancels unsafe lane changes. Keep the
  leading car moving out of unresolved tight-corner conflicts rather than creating
  an indefinitely stalled race. Finished cars move into cooldown instead of
  remaining parked at the finish line. FP/Q anticipates nearby closing traffic,
  within its separate timed-session scoring model.
- The independent GLB checker and headless C# tests validate model geometry,
  continuity and deterministic 22/24-car authored Bahrain races. Real touch input,
  Android rendering, transient body contacts, and actual device FPS are not
  established by these tests. Unity startup checks cover actual imported rigs.
- Existing Bahrain architecture, elevation, track, practice, qualifying and formation
  flow remain intact. Remaining work includes complete per-team shape/rim fidelity,
  event-specific aero choice, additional trackside details, and physical collision
  validation in the real player. No proprietary game UI or asset is reproduced.
