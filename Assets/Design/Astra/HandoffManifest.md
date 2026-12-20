# Astra main scene handoff

## Integrated scene

- `Assets/Scenes/AstraMain.unity` is a new isolated seated tabletop shot.
- The existing `Assets/Scenes/Workshop.unity` and workshop save/input code were not modified by the builder.
- The scene uses the installed URP Lit shader and procedural project-authored geometry. No external marketplace files were downloaded.

## Included interaction slice

- Camera motion is bounded to a small horizontal drift and a smaller rise/dip.
- Clicking the physical die starts one roll, chooses a D6 value, waits for the roll to settle, and advances the pawn exactly once along the visible path.
- The scene contains no Canvas, HUD, crosshair, cursor hint, or debug graphics.

## Asset provenance

- `JourneyMap.png` is generated from the editable `ArtSource/Astra/JourneyMapMaster.svg` source and uses original route, terrain, tree and castle shapes.
- Table, board, shelf, corkboard, stationery, hands and exterior layers are authored from Unity primitives to keep the scene editable and deterministic.
- Existing project materials and workshop prefabs were left untouched because this is an isolated integration scene.

## Known limitations and unverified items

- Blender connectivity was unavailable in this run, so no Blender file was edited and no Blender export was claimed.
- Hands and origami figures are a readable blockout with authored contact anchors. They are not a production human hand rig.
- The map is a clean sRGB texture with a separate 3D seam and raised landmark blockout. UV transfer has been verified by the saved Unity scene only.
- Play Mode, physical keyboard behavior, frame-time captures, and a packaged build still need to be run in the installed Unity Editor.
