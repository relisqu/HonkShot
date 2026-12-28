# Item selection

Open GameplayScene in Play Mode and press **F7** after the entry animation. This unlocks the room, enters its portal and guarantees an offer. Hover or use the arrow keys to read the item, click or press Enter to choose, and press R to reroll when available.

## Edit the menu

Open `Prefabs/ItemSelectionUI.prefab` in Prefab Mode. The Panel children define draw order from the sky through the portal, bottles, particles, text and reroll controls. The prefab shows a layout preview with the glass artwork. Offers, liquid and item icons appear in Play Mode.

The GameplayScene instance keeps Panel hidden until an offer opens. Its Item Manager and Player Inventory fields point to scene objects. The Level Transition Manager references the prefab instance. Keep these three links when moving the menu to another scene.

The sky color lives on the Sky image. Edit the reroll sprite on RerollButton. Change layer order in the hierarchy. The UI particle package creates its renderer children when the panel opens, so the menu attaches pixel snapping there.

## Edit the portal

Open `Prefabs/PortalSpiral.prefab`. Its three Raw Image children use transparent, top-down spiral textures in `Art`. Replace a layer's Texture or change its tint. Keep each replacement centered on a square transparent canvas with clear outer edges. Use Point filtering, Clamp wrapping, no mipmaps and no compression.

On the prefab root, each Layers entry controls one child. Degrees Per Second sets rotation and accepts negative values. Extra Height changes the layer's perspective. Inner Radius should match the clear center of the art.

`Styles/Portal.asset` controls overall rotation, dive spin, spacing, shadows and transition timing. The horizontal axis of each dive curve goes from 0 to 1 over Dive Duration. The next room loads under full cover. Covered Duration holds it there before the reveal.

## Edit a bottle

Duplicate Ember, Aether or Tide in `Styles` and assign the copy to a PotionBottleView in GameplayScene.

- Assign Glass with a closed outline and a transparent interior. The largest enclosed transparent region holds the liquid. The renderer detects it before adding the label. A gap in the outline can leave the bottle empty.
- Set Fill Fraction for automatic fill relative to the interior. A positive Fill Height overrides it in pixels from the bottom of the sprite. Zero wall and base insets let the liquid touch the inside edge.
- Tune Front Wave and Back Wave independently. Signed speed controls direction. Depth controls the curvature of the visible surface. Set both depths to zero for a flat surface.
- Adjust Bubble Travel, size and count. Liquid Frames Per Second limits texture updates separately from hover and portal motion.
- Adjust Paper, Label Bottom and Icon Bounds for each design. The label placement is manual.
- Adjust Hover Lift, Hover Duration, Hover Ease, Tilt Pixels and Settle Duration for the DOTween animation. Move the arrow and stars on the Selection highlight child of `Prefabs/PotionBottleView.prefab`.

To add an offer, duplicate a bottle under Panel/BottleGroup and append it to the ItemSelectionUI component’s Slots array in left-to-right order. Smaller offers center automatically. A crowded row scales down to fit.

## Edit the particles

| Prefab | Effect |
| --- | --- |
| PortalSky | Distant dust, stars and rising mist behind the spiral |
| PotionAtmosphere | Violet and lilac motes in front of the glass |
| PortalSparks | Inward burst on the final pick |

Use the Unity Particle System modules for emission, lifetime, size, color and velocity. Change the sprite in Texture Sheet Animation. Keep Use Unscaled Time enabled. The UI particle package renders the sprites while gameplay is paused. The bubble renderer stays inside the glass to respect the moving surface and paper.

## Runtime

The spiral shader samples the three static textures on a shared 960 × 540 design grid. Each bottle updates its own texture while the offer is idle. The dive reuses those textures. The menu owns a separate pause and input lock through the reveal.

Run `Scripts.Editor.PotionSelectionTests` in the Unity Edit Mode Test Runner. For a manual check, aim during the F7 delay, open and close Escape over the menu, reroll, then choose once and check that the player resumes at rest.
