# v0.6.26 — Season update visual and timing implementation

## Reviewed evidence
The supplied 1,029-entry cooked Season Update inventory includes 2026 tyres, wheels, car animation, liveries, helmets, uniforms, HQ/pit equipment and database packages. See SEASON_MODEL_INVENTORY.md and MOD_GAP_AUDIT_0625.md. These filenames cannot reveal the proprietary asset geometry, animation curves or simulation parameters. This release does not extract or copy the mod, and does not claim to reproduce its internal behavior.

Official visual and number references:
- https://www.formula1.com/en/video/first-look-at-all-11-cars-in-2026.1857041684673768714
- https://www.formula1.com/en/latest/article/all-the-2026-f1-driver-numbers-confirmed-in-full.5rh7o9mPntG7NerzVk9onc.5rh7o9mPntG7NerzVk9onc
- https://www.formula1.com/en/latest/article/first-look-ferrari-reveal-new-sf-26-car-for-2026-f1-season.19b0ad82cdsyXgvA675Ey4

## Actual changes
- Rebuild the original licensed project's rubber primitive on all 48 wheels as a closed, 128-segment axial profile. Keep measured axle positions, tyre radius/width, and independent rims, wheel steering, wet tread fit and roll. Generated mesh ring variation must be <0.001 mm.
- Use the opaque rubber's own material for compound pigment and polar-coordinate text. No separate printed ring/letter mesh, no z-fighting between the rubber and marking. The print rotates exactly with the rubber; high-speed print exposure remains enabled. Wet/intermediate groove overlays remain surface-fitted.
- Generate an atlas for numbers 1–99 using the project's existing OFL-licensed Barlow Bold Italic font. Place each number at a car-specific exposed nose patch by ray-testing 1,353 points per model, with continuity and height checks; render paint in one opaque pass. Contrasting outline and ink chosen against center paint. No copied livery textures; old fragmented side projection removed until a similarly reliable side patch is available. Driver numbers already match the official 2026 starting roster.
- Add a ring-buffer network of virtual timing checkpoints (~35 m spacing) recording actual simulated crossing times, then use matching checkpoints for gaps and intervals. No fake gap before the first common crossing. Interpolate start, sector, lap and finish crossings within each simulation step. Sector cells use overall best/personal best/other colors.
- Independent geometry gate validates all 48 delivered rubber meshes and all 99 glyphs. Existing Unity import and race startup tests retained and adjusted to enforce a real rubber material rather than an overlay.

## Known remaining work
Physical safety car, wet-start and red-flag restart, pit-lane starter, detailed crew/garage animation, exact 2026 venue aero zones, a legitimate distinct sound bank and recorded commentary remain separate larger work. No claim of on-device verification before the signed Android build and a real mobile run. 
