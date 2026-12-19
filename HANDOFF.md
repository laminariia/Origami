# Origami · Main · INCOMPLETE

Branch `integration/astra-seat` in https://github.com/laminariia/Origami, based on `327cf1106ea02152990866ca0198853274bc57b5` (main). Unity 6000.3.30f1, URP, Input System. Clone with Git LFS and run `git lfs pull`. No package or save migration.

## Route

Open `Assets/Scenes/FirstPlayable/FrogWorkshop.unity`, press Play and click **Выйти из мастерской** at top right before starting a fold. The button dispatches through HandlePointerFrame → HandleHud → LeaveWorkshop in FrogWorkshop.Notebook.cs. It requests **`Assets/Scenes/Main.unity`** in Single mode. This is the only scene to dress. The separate post-fold **К столу** action opens `Assets/Scenes/AstraMain.unity`, an older prototype. Leave it and the workshop intact. The original build settings list Workshop and AstraMain only. Include FrogWorkshop first and Main in a standalone build. Keep the existing scenes available.

## Status and next steps

A route regression test is in preparation. The original Main has one camera and a solid background. No art, runtime behavior, scenes or settings have been changed. No Windows build yet.

1. Run `unity test . --mode PlayMode --filter LeaveWorkshopTests --output Logs/route.xml` with the editor closed for this clone. Verify the destination before any scene edits. The probe presses the real top-right button using the workshop's screen-coordinate input dispatcher. The initial fresh-clone attempt failed during package resolution with “The path argument must be of type string. Received undefined”. A retry with a local copy of matching cached packages is in progress.
2. After confirmation, open the existing Main in the Editor API, preserve its GUID and camera. Fix standalone scene inclusion. Use a fixed seated anchor, bounded mouse look and camera raycasts. Reuse Atelier Desk (Coated Pine), Crane, Plant and craft props.
3. Build the original layered forest board and a physical D6 tray, rigged hands, window, corkboard with «ПРИБЕРИСЬ!!!», two-level display and family details. Preserve the separate legacy prototype.
4. Repeat entry through the real button. Test all faces, motion, saves, viewports, visual limits and performance. Run EditMode and PlayMode, capture a clip, make a fresh Windows build and record all results here.
