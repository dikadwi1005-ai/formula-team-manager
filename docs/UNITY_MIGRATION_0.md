# Migration to Unity — decision and limitations
Owner explicitly requested replacement of LibGDX with Unity on 30 November 2026. Keep fallback native 0.5.3 as already verified; migration is non-destructive. Unity uses C# domain with runtime UI, imported models, geometry and CI, not just an empty Unity folder. First target is a working 22/24 race slice. Build status: see workflow, do not infer APK success if licensing gate skipped. Actual POCO F3 60 fps not measured.

## Asset research (not integrated)
- Dave Love / Tyler_Dave 2026 McLaren MCL40: https://sketchfab.com/3d-models/2026-mclaren-mcl40-96214ad5624f42a0861f77008f8d29e7 ; Williams FW48: https://sketchfab.com/3d-models/2026-williams-fw48-4efa51e6d64a4192a83418f1b715c671 . Search indexes identify downloadable assets; full pages returned 403, so verify license, ownership and mesh before acquisition.
- Bahrain International Circuit, Dave Love: https://sketchfab.com/3d-models/bahrain-international-circuit-e93b0a1892c44efebbe0a92bf1ff479d ; indexed CC Attribution, download and full license unavailable from current access. Not integrated; existing data used.
- 2026 F1 Car EVO-1, Abu Saif: https://sketchfab.com/3d-models/2026-f1-car-evo-1-2208ef7bd3de4e25be25efa100f27501 ; indexed CC Attribution, independent concept; not downloaded.
- Rigged driver candidate: https://sketchfab.com/3d-models/f1-driver-rigged-374a4fcc67bd4248b2d9d7c748d4cdb1 ; no confirmed license. Do not import until verified.
- Existing licensed GLBs and trace data already in repository. Do not copy proprietary commercial game models, animation, UI, livery, or unlicensed assets. Need distinct identity; no fake 100% claim.

## Performance target
60 fps = 16.67 ms. Core fixed 0.1s timestep, preallocated car arrays, stable insertion sorting. Retained UI refresh 4Hz; event strings and UI text allocate and Unity frame allocation not yet measured. Estimate budgeting: sim 2 ms/frame, render submission 5 ms CPU, UI 1 ms, GPU target <= 13ms, no measured data. Need frustum/LOD, batching, memory and Android thermal profiling before Ultra claims. No hidden downscaling. The renderer is a partial port and has less surrounding scene detail than native; retained fallback is the last verified gameplay option. 
