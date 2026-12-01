# 0.6.14 - continuity, aero packages and independent venue detail

## Core
- Conservative convex planform + SAT overlap tests; envelope covers the static vertex positions of all twelve prepared GLBs. Individual lane targets remain stable in dense groups. Same-team pit entry uses pre-tick arrival order and an upstream holding gap. The stop clock starts only when the car is aligned with its marked service point.
- Practice/qualifying integrate in 0.2-s steps (and preserve interpolated sample time). Anticipatory traffic braking and lateral clearance include pit/out-lap traffic.
- Four paired seeded 12-lap races at 22/24 cars, dry/wet, finish without getting stuck; independent envelope checker measures 2, 0, 0, 2 pair-ticks respectively (seed 42). Not a proof of zero contacts for arbitrary races. This is a route-based simulation, not RigidBody/CFD. All 387 managed C# checks pass locally on the final authored Bahrain route.

## Aero / chassis
- Existing five independently licensed neutral chassis remain the authors' work. Seven generated derivatives alter smooth body profile (nose/sidepod/engine-cover) and have separate original wheel spoke geometry. They are visual approximations including six missing-team forms plus a custom team, not exact manufacturer CAD; source wheel geometry and wing pivot calibration stay intact. Twelve distinct assets, five source tyre atlas families.
- Selection is driven by venue key and session. Ferrari Bahrain FP1 is a test-inspired sandbox option, not a claim it ran the 2026 Bahrain GP; Shanghai practice and Miami onwards inspired by documented rotating rear flap development. Red Bull Miami through Silverstone, conservative conventional setting from Spa. McLaren Hungary FP1 test, Monza and Baku inspired by H-wing development. Unverified venue selections are simulation assumptions, not comprehensive homologation history.
- Source reference: official Formula 1 tech coverage, 2026 updates on rotating/H-wing packages. No licensed F1 Manager visual assets are used.

## Bahrain
- Original cabinets, monitor/equipment desks and additional lights in 39 modelled pit bays, plus 33 independent stationary low-poly vehicles within 98 mapped parking bays. Parking uses terrain fitted once; main racing and pit route JSON unchanged byte-for-byte.
- Independent GLB checker verifies road, pit, kerbs, grid, height atlas, catch fence, mapped access and parking clearance, 39 cabinets and 33 vehicles (nearest active race route >209 m for parked cars).
- Derived venue is the previously credited Peter Collings Dilmun and OpenStreetMap-derived mapped detail, not a laser scan. Equipment, parking vehicles and rim profiles are original stylized approximations rather than exact real-world reproductions.
- No Unity/mobile test has been performed locally; frame pacing, clipping, tyre animation and on-device presentation need confirmation in the actual Android APK. Previews are offline renders of generated GLBs, not screenshots of mobile runtime.
