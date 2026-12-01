# 0.6.9 — title and vehicle motion corrections

Owner feedback from 0.6.8: title does not resemble approved original concept; cars blink; wheel steering/rolling and vehicle animation look broken. Address these together before publishing another APK. Fidelity and stable visual behaviour take priority over FPS/RAM limits.

## Changes
- Reworked original title art and typography: photo-based garage/driver background, original wordmark, glass cards, real vectors, actual selected circuit diagram, team/driver and race art, navigable Unity UI. Cameras retain live 3D car cinematics after the photo section; the photographic section uses a slow pan/zoom and blending, not full-motion driver footage. Artwork is not a copied commercial game screen.
- Kept managed 3D FP/Q, formation and race using one world.
- Drive wheel steering from signed trajectory heading change; calculate separate inner and outer angles using measured wheelbase and track width. Preserve imported transforms in steering, rolling and suspension hierarchies; use measured radius and 3D travel for continuous visual rolling. 
- Present fixed race or timed-session simulation snapshots with monotone cubic motion and lane interpolation rather than jerky step changes; freeze snapshot phase during pause.
- Use pavement contact raycasts against authored geometry where available, constrained by expected route height; derive chassis banking/pitch and limited suspension travel from the four wheel-contact points. Continuous tangents and stable trackside follow camera replace old discrete heading/camera snaps.
- Paint individual palettes rather than an identical blue secondary colour across teams; distinct fully modeled 11-team bodies remain outside this change.

## Verification
250 local managed regression assertions passed on geographic and authored Bahrain, including signed steering, independent Ackermann inner/outer geometry, continuous interpolation, wheel travel and managed weekend/formation. Full C# regression and new Unity startup wheel/menu checks run on CI for 22 and 24 cars. 
Before/after images prepared from old/new title composition and actual imported authored road + car source geometry in Blender. These are independent previews, not Unity or Android screenshots. A still image cannot prove the animation is fixed.
Local Unity Editor and Android device unavailable; final visual acceptance requires actual APK testing: watch wheels rotate without axis inversion on straight and corner, steer in both directions, verify no blinking/clipping through track across formation/FP/Q/race, switch cameras and pause/resume. Validate the photo-to-3D transition, 20:9 title screen, touch targets and graphic styles. Current car bodies, actual sponsor placement, telemetry-calibrated racecraft, complete ambient environment, supplier-authentic audio and globe open remain incomplete; do not claim real-world parity.
