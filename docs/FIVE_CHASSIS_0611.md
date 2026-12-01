# Five licensed 2026 chassis — v0.6.11

The five source GLBs were downloaded from the official Sketchfab creator pages with CC BY 4.0 verified. All five model derivatives are installed, validated offline, and ready for the Unity build gate. The build gate is intentional: never reuse RB22 or F226 and claim five chassis. The already-triggered v0.6.10 build remains independent.

## Source register (obtain by official download)
- RB22: existing neutral model by Tyler_Dave, CC BY 4.0, original source [Sketchfab](https://sketchfab.com/3d-models/2026-redbull-rb22-0a3d24a58e0549d591a5a48c22eec383)
- MCL40: [Sketchfab](https://sketchfab.com/3d-models/2026-mclaren-mcl40-96214ad5624f42a0861f77008f8d29e7), Tyler_Dave, page CC BY 4.0 verified; original GLB obtained
- SF-26: [Sketchfab](https://sketchfab.com/3d-models/2026-ferrari-sf-26-e5ca6cecdc42449283f4bed27360f2a7), Tyler_Dave; CC BY 4.0 verified; original GLB obtained
- W17: [Sketchfab](https://sketchfab.com/3d-models/2026-mercedes-w17-b806f1e70aa343219e7158169549b97b), Tyler_Dave; CC BY 4.0 verified; original GLB obtained
- R26: [Sketchfab](https://sketchfab.com/3d-models/2026-audi-r26-32bf228264b047669b100b0f1b8769ac), Tyler_Dave; CC BY 4.0 verified; original GLB obtained

## Prepared visual mapping
| Team | Model | Type |
|---|---|---|
| Red Bull | RB22 | original |
| Ferrari | SF-26 | original |
| Mercedes | W17 | original |
| McLaren | MCL40 | original |
| Audi | R26 | original |
| Racing Bulls | RB22 | proxy |
| Haas | SF-26 | proxy |
| Cadillac | SF-26 | proxy |
| Williams | W17 | proxy |
| Alpine | W17 | proxy |
| Aston Martin | MCL40 | proxy |
| Custom | R26 | proxy |

No gameplay strengths, power-unit simulation or save formats change.

## Asset intake acceptance
Download authenticated official glTF/GLB archive. Inspect source geometry/materials and transforms. Preserve source mesh silhouettes; remove baked sponsor graphics and paint. Separate four wheel pivots and front/rear wing hinges, preserve bind poses and actual tire radius. Assign neutral paint_primary/secondary/accent zones and non-branded component materials. Normalize metric frame (nose +Z, track 1.90m; wheelbase 3.38m), no overlapping triangles/duplicate decals. Export self-contained GLB to assets/native/[rb22|sf26|w17|mcl40|r26]_active.glb. Record source credit and exact modifications in ASSETS.md; render before/after directly from meshes. Verify all five unique binaries, imported rig geometry and paint, and 22/24-car FP/Q/race scene startup before merging. Do not ship placeholder models or bypass login.

## Verification
Local grid roster/weekend and safe area: 273 checks passed; 31 C# files parsed without syntax errors. Five distinct packaged GLB body hashes, material hygiene, geometry bounds, wheel and hinge checks passed. Source geometries use 265k–281k triangles; final five retain ~130k–135k each. Preview renders show the exact source and packaged neutral derivatives. Unity Android editor integration and APK device tests remain the next verification steps.
