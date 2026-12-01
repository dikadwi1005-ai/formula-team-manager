# 0.6.12 — smoother driving, real kerb projection and rear-wing view

This remains an independent management simulator with original fictional team liveries. Reference geometry is not licensed official F1 game art, laser scanning or homologation CAD.

## Driving and rendering
- The Bahrain trajectory minimizes curvature inside the source pavement envelope. The actual kerb triangle coverage allows a bounded extension where safe; surface samples are 0.5 m apart laterally. Suspension-free visual contact samples the ground at each wheel rather than at the car origin only.
- The speed profile follows the optimized path and uses a speed-dependent downforce approximation and braking envelope. The dry ideal free-running profile is about 90 seconds, not an observed real-driver telemetry trace. Traffic and weather change speed.
- Race and formation tick at 20 Hz, with interpolated rendering. For practice and qualifying, movement between scoring snapshots follows the reference trajectory plus interpolated deviation, not a straight chord. Overtaking/defending are offset relative to the trajectory and constrained by available pavement.
- Body heading, Ackermann front steer, individual wheel roll and source surface contact are separate. Car shadow receive is disabled to avoid unstable self-shadowing, shadow projection uses StableFit, camera depth range tightened. This addresses candidate causes of flashing, but only on-device rendering can confirm removal.
- New rear-wing view aims from directly behind and above the car; existing chase, trackside, nose and aerial modes are retained.

## Venue and wheels
- Licensed Peter Collings Dilmun source and source kerbs retained. Added a 1.15 m original concrete wall and 2.2 m catch-fence, 3.35 m total; these dimensions are visual approximations, not a field measurement.
- Existing ODbL map data and source terrain used to position 6 parking rows / 98 bays; protected asphalt/pit/runoff/kerbs outrank decoration. Existing pit complex, tower, stands, access roads and lighting retained. Surrounding buildings are approximated, not an exhaustive or exact current venue model.
- Five independent licensed chassis/rim meshes, team-specific rim finish for shared/proxy vehicles, no proprietary liveries or logos. 20 sidewall profiles are fitted from actual neutral rubber mesh using 96 segments. Color bands: red soft, yellow medium, white hard, green intermediate, blue wet. Wet tread geometry is not yet compound-specific.
- Free Art License and ODbL attribution: see ASSETS.md. Model previews are offline renders, not Unity Android screenshots.

## Acceptance
C# race, formation, pit, practice/qualifying, geometry and smoothness checks; independent GLB projection and parking/fence check; CI regenerates tyre band profiles and checks deterministic version. Android CI additionally imports the assets and exercises the race startup/rig/camera gates. Real device performance and visual flicker remain to be verified.

Reference: Formula 1 official Bahrain onboard pole lap; Honda Bahrain circuit guide; FIA Bahrain circuit map; Pirelli 2026 tyre compound guide; Bahrain International Circuit venue information. These are factual references and not a source of copied game assets.
