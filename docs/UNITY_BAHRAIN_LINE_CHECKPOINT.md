# Bahrain — R1/R3 line and driving-motion checkpoint

Scope approved: first Bahrain circuit, Unity Android. Keep all other track behavior and legacy engines intact. This checkpoint is **PARTIAL**, not an accepted circuit. No proprietary game assets or copied interfaces.

## Data and algorithm
Existing Bahrain data: 5,412 m nominal, 902 centerline vertices (horizontal segment lengths 5.84–6.01 m), 57 laps, one 15 m corridor width. These are repo inputs, not independent survey verification. Width is uniform and limits are provisional, no claims about exact local geometry or pit lane. The existing terrain and geographic data remain intact.

- Densify the periodic source spline, measure horizontal arc length, and resample at 2 m, retaining nominal lap distance (timing/pit semantics).
- Calculate a bounded lateral line by projected gradient descent on the sum of squared periodic second differences plus offset regularization; 180 iterations, 18 m stencil, followed by smoothing. `maxOffset=3.6 m`; conservative car half-width plus edge margin = 1.3 m. Check measured curvature energy against the centerline and reduce offset if needed. No guarantee of an optimal real-world line.
- Curvature-based reference cap = min(94, sqrt(24/max(.0025, |k|))) m/s, using the larger of center/line curvature. Cyclic constraints v[i]^2 <= v[i+1]^2 + 2*15*ds and v[i+1]^2 <= v[i]^2 + 2*7.8*ds anticipate braking and acceleration. Existing pace/condition/tyre/wet-grip multipliers still apply; this is a reference profile, not collision physics.
- Line seeking has bounded lateral rate (2.6 m/s), acceleration (4.5 m/s²), 0.45 s response. Passing candidates are 2.7 m to either side of the target car, filtered by corridor occupancy and predicted relative position at +0.8 s; min nominal corner speed 55 m/s. Defending uses the same occupancy filter; all forward nearby lane conflicts contribute to following-speed limits. No physical collision solver, cross-car reservation, or separately optimized wet/defensive/pit route yet.
- Render interpolates position, trajectory heading, steering, wheel spin by traveled distance and active aero flap state. Existing four cameras, tyre/pit/weather/energy and career systems retained.
- Tuning in assets/data/grid-tuning.json; only Bahrain receives active configuration. No new save fields or migration. Source track data unchanged.

## Verification
`dotnet run --project unity/CoreTests/Gridforge.CoreTests.csproj -- assets`
Existing 45 checks unchanged plus 23 focused checks: arc sampling, curvature energy, edge bounds, seam, speed envelope, Bahrain-only rollout; 22/24 cars dry/wet 12-lap finish, continuity, determinism, pit/boost/weather. **Verified: 68/68 PASS**, GitHub Actions [core job 142306425189](https://github.com/dikadwi1005-ai/formula-team-manager/actions/runs/46548790830/job/142306425189), commit `c26eb5074414d49c448ac004c75183042b281793`; Android artifact still building.
On POCO F3: select Bahrain, 22 and 24 cars, replay start, T1 traffic, long straights, tight corners and pit transitions at 1x/2x/4x, all cameras; enable profiler and record 20 min/preset. Check overlap, visual line, brake/accel, wheel and active aero.
Remaining: independently verified widths, actual geometry/pit routes, separate wet line, physical collision/incident model, advanced pit & weather, 100 seeds per grid full distance, authored landmarks, device metrics and owner sign-off. Do not advance venue.

## Performance budget (estimates, not measurements)
At ~2,706 samples persistent geometry/line storage ~106 KiB (temporary build arrays ~170 KiB during loading). No newly allocated objects in the active race-loop paths; existing event strings still allocate. Added traffic queries O(N²), 24 cars; target additional simulation <=0.5 ms per 0.1-s tick, extra orientation <=0.3 ms/frame, zero extra draw calls. Verify in existing profiler and sustained device test; no 60 FPS certification yet.

Independent numerical replay of the algorithm on the repository track (JavaScript double precision, not the C# runtime): measured source horizontal arc length 5410.17 m; candidate line 5347.09 m; sampled curvature-energy ratio 0.96650; maximum offset slope 0.2061; speed cap range 20.58–94 m/s; braking/acceleration bounds met. This verifies the calculation only, not real-world lap times, geometry or 60 FPS.
