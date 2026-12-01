# Bahrain authored 3D circuit — source and import gate

Owner request: replace the simplistic coordinate-generated Unity road view with a complete, authored real-circuit model. Do not use extracted proprietary game models or generic substitutes. Bahrain only; retain deterministic race core and the verified 68 checks.

## Source audit
**Selected free candidate:** *Dilmun (Grand Prix of Bahrain)*, Peter Collings (March 2023), directly distributed by the author on the Speed Dreams forum with an explicit Free Art License notice. [Author release and images](https://sourceforge.net/p/speed-dreams/discussion/tracks/thread/4365857cc3/). [Original ZIP](https://sourceforge.net/p/speed-dreams/discussion/tracks/thread/4365857cc3/bba2/attachment/Dilmun.zip), [Blender source](https://sourceforge.net/p/speed-dreams/discussion/tracks/thread/4365857cc3/f64f/06ef/attachment/Dilmun.blend). [Free Art License terms](https://artlibre.org/licence/lal/en/). Preserve author, source, license, and modified asset separately accessible; investigate any third-party textures before integration.
- A free Sketchfab candidate tagged `ripped-model` and `assetto-corsa` was rejected, because the uploader's license label does not establish authorization for game extracts.
- An original marketplace low-poly Bahrain asset exists on Fab, but it is paid/not confirmed free and explicitly stylized. No purchase authorized.
- Do not treat the Dilmun model as laser scan or official FIA geometry. It is independently authored representation; accuracy and completeness require inspection.

## Gate
1. Acquire author ZIP and Blender file using dedicated read-only CI, verify binary signatures, CRC, SHA256, inventory, texture/model ownership.
2. Inspect source preview and actual road mesh, axis/scale/start, elevations, pit lane, kerbs, paddock, grandstands, barriers and landmark coverage. Align actual model to original simulation coordinate system; verify both car and pit paths lie on road before enabling the model. No visible procedural duplicate road.
3. Export mobile-optimized separate asset (glTF/FBX) with attribution and access to original and modified art; keep existing race core intact. Asset target: measured triangle and material counts, LOD/sector batching, texture budgets and no incremental per-frame allocations. Do not claim 60 FPS until measured on POCO F3. Add regression coverage for model alignment and Unity import.
4. Rebuild APK only after asset audit and visual inspection; retain fallback previous APK for recovery. Not accepted until device and circuit quality requirements pass.

Status: **SOURCE IDENTIFIED / ACQUISITION PENDING**. The current APK still uses generated visual mesh. This checkpoint does not install or replace a model.
