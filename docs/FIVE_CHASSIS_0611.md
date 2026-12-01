# Five licensed 2026 chassis — preparation / source files pending

The active v0.6.10 build on main is unchanged. This preparation branch is not a release and does not yet contain the four new assets. The build gate is intentional: it must not silently reuse RB22 or F226 and claim five chassis.

## Source register (obtain by official download)
- RB22: existing neutral model by Tyler_Dave, CC BY 4.0, original source [Sketchfab](https://sketchfab.com/3d-models/2026-redbull-rb22-0a3d24a58e0549d591a5a48c22eec383)
- MCL40: [Sketchfab](https://sketchfab.com/3d-models/2026-mclaren-mcl40-96214ad5624f42a0861f77008f8d29e7), Tyler_Dave, page CC BY 4.0 verified; ZIP pending
- SF-26: [Sketchfab](https://sketchfab.com/models/e5ca6cecdc42449283f4bed27360f2a7/embed), Tyler_Dave; verify download and attribution details; ZIP pending
- W17: [Sketchfab](https://sketchfab.com/models/b806f1e70aa343219e7158169549b97b/embed), Tyler_Dave; verify download and attribution details; ZIP pending
- R26: [Sketchfab](https://sketchfab.com/3d-models/2026-audi-r26-32bf228264b047669b100b0f1b8769ac), Tyler_Dave; verify download and attribution details; ZIP pending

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
