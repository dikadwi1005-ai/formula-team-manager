# v0.6.15 — Pitwall presentation and vehicle stability

- The twelve independently prepared chassis use team-specific closed annular front and rear wheel faces, material-separated reliefs and unchanged fitted rolling pivots. This is an original approximation based on observed 2026 wheel designs, not licensed manufacturer CAD.
- Race, FP and qualifying timing tower: separate position, team tag, driver code, gap/best time and compound columns. Twelve rows per page, focus action per driver; original Gridforge palette, no copied broadcast logos.
- Both setup cards render independent stationary car rigs in original pit box geometry with live compound selection.
- Unified original glass styling across preparation, settings, team, career and circuits; credits remain separate.
- Speed-adaptive central curvature, Ackermann steering, limited steering slew and grounded contact patches; rear-facing onboard and front tracking cameras; dynamic rear reflection for selected car, environment fallback on all mirrors.
- Synthesized supplier-family engine tones with gear, RPM and acceleration (not OEM recordings). 
- Online update bridge reads successful main-branch, versioned GitHub Actions release artifacts. The repo is private; a user-provided fine-grained token scoped to the repo, Actions: read only, is stored using Android Keystore; no token in code. The downloaded ZIP SHA-256, APK package ID, newer version code and signer equality are checked before invoking Android PackageInstaller; no uninstall. User must confirm Android installation. Do not use a broad personal token.
- A stable signing keystore must be configured once with GRIDFORGE_SIGNING_B64 and GRIDFORGE_SIGNING_PASS. See scripts/setup_android_signing.sh. Builds lacking secrets are marked test artifacts, and never selected for online updates. Keep the key securely backed up; Android cannot replace an APK signed by a different certificate.
- CI checks actual GLB source, 12 closed wheel faces, core simulation and Unity scene/garage/camera boot; physical Android frame pacing, reflections, install and touch safe-area are still device QA items.
