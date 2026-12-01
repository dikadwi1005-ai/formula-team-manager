# GRIDFORGE v0.6.23 — 2026 season visual intake

## Archive audit

The user supplied an approximately 981 MiB 2026 season update RAR archive. Its inventory has
1,029 entries. It contains separate cooked Unreal packages for 11 chassis and 11 teams' paint
assets, miscellaneous helmets, wheels, UI and database variants. The archive supplies no
standalone FBX, OBJ, GLB or common engine recording files. An introductory audio package was
identified; it is not evidence of a usable engine recording library. The archive was inventoried
without loading executables or modifying its contents.

The creator's mod terms require permission for reuse. No mod meshes, textures, recordings,
code, branding graphics or database content are redistributed or integrated in this release.

## Independent Unity implementation

- Retain the existing independently sourced and licensed geometry: five base models, seven
  previously authored derivatives (including the custom team). These remain approximations,
  not scans or official 2026 chassis.
- Add twelve original paint layouts that follow the existing static body mesh, varying
  continuous edge contours, accent widths, spine patterns and tail finish independently.
- Paint driver-number panels on the nose and flanks in the same surface shader. No separate
  decal meshes, duplicated polys, additional textures, or moving wheel/wing paint transforms.
- Apply real roster driver numbers in both garage and race. Keep the independently articulated
  wheel, steering, wing, mirror and lighting rigs intact.
- Reuse a shared Unity material and assign per-renderer property blocks; no extra model
  download, texture memory budget, or extra geometry. Shader cost and device frame rate still
  require actual Android profiling.
- Verify actual sampled top and flank coverage for all twelve rigged GLB meshes; the authored
  job emits livery-geometry-report.json. Verify all twelve distinct layout definitions in core
  tests and check paint application on every imported chassis in the Unity build setup.

The offline Blender preview uses the same geometry and approximates the top paint pattern and
numerals. It is **not** a screenshot of a running Android game, nor proof of the actual Unity
shader's appearance. No audio changes were made from this archive. Existing APK signing and
online update settings are unchanged. RRacing V5 is outside this release.
