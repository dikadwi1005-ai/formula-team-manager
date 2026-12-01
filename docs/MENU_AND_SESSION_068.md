# 0.6.8 — title cinematic and 3D timed sessions

## Main menu
The independent title menu implements the approved Gridforge glass concept with real interactive controls: Continue, Load Career, New Career, Create a Team, Quick Race, settings and credits. The full-screen background is a live, low-resolution 3D render of the packaged licensed single-seater mesh, team-color paint, a studio garage, and four animated camera tracks. Its thumbnails are rendered from the actual mesh. The panel shader samples and softens the live render; the HUD is not a baked screenshot. The scene is removed when leaving the menu.

This first pass uses the shared race car model and original garage geometry. It is not pre-recorded video, and it does not yet include an individually animated driver standing in the garage, all team-specific car silhouettes, or a copied commercial game interface.

## Practice and qualifying
All six managed timed sessions now use the same RaceWorld and authored circuit environment as the race. SessionPresentation sends continuous unwrapped distance, lane, velocity, steering, wheel rotation, tyre and visibility to a display-only RaceSim. It never advances the scored race. Timed session simulation remains authoritative for pit release, out/flying/in laps, timing, knockouts, and setup. Cars in the garage are hidden; pit-out/pit-in use existing pit route and team stalls. Each session has TV/trackside, chase, onboard and aerial camera choices, driver selection, timing, run controls, clock and a reduced live map alongside the main 3D view. Bahrain FP1/FP3 use daylight, FP2 and qualifying use night lighting. The loaded world is reused across the weekend and bound to the actual RaceSim for formation and race.

The new session traffic, pit motion and speed model remain approximations rather than a clone of actual FIA racecraft/telemetry. Pit crew, full race AI in timed sessions, individually modeled team liveries/aero and official audio are not part of this increment.

## Validation
- Local managed regression: 237 assertions passed on the geographic and authored Bahrain routes, including 22/24-car weekends, pit release and presentation continuity, timing/knockout integrity and formation preserving the race clock.
- Unity startup smoke checks now cover scene binding, visibility, session cameras, title shader and camera track, transition to actual formation/race. The Android CI runs these checks and builds ARM64.
- No local Unity editor/device; no verified rendered screenshot, device frame-rate or visual equivalence claim yet.
- Mobile cost: title RenderTexture up to 1280 px wide by quality tier; thumbnails rendered once; shared softening material; world load occurs once per event, no duplicated full simulation tick or second race renderer. POCO F3 measured performance still pending.
