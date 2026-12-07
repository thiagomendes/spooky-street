# The neighbour's shadow behind the door window (2026-12-07, `feature/neighbour-door-shadow`)

Owner, after playing on the phone: "A sombra do vizinho dentro da casa vindo abrir a porta esta muito primitiva, muito
mal acabada." The shadow that crosses the lit window beside each door after the second ring was 14 flat ink bands in the
shape of a round head on stepped shoulders, drawn straight onto the over-bright room card.

This is an art and readability pass. The timing and the three-ring beat are unchanged (`NeighbourDoors.SilhouetteDelay`,
`SilhouetteSeconds`, `RingBeat`).

## What the child sees now

- After the first ring the window beside the door lights up behind **warm frosted glass**: the room's curtains and
  lamp glow softly through a cream pane. The pane fades in with the hall light and goes out with it.
- After the second ring **the neighbour of that house walks across the glass** toward the door as a soft violet
  shadow. Each neighbour is recognisable by outline:
  - Mr. Fogg: bobble beanie and beard, his tin of sweets.
  - Nana Pearl: her bun, walking the other way toward her door.
  - The two Abbotts: one behind the other in their narrow window.
  - The Hallorans: long hair, then the crop.
  - The Saltbox neighbour: her puffs.
  - The Cedar grandpa: white hair.
- While the neighbour walks, the arms swing and the head bobs with their own Walk clip. The edges are soft, as through
  frosted glass. The colour is the art bible's night violet, never black, so the shadow reads as friendly.
- Reduced motion: one still pose glides across, so the sign stays and nothing swings.
- Low quality tier: one shadow in a two-neighbour window.

## How it is made

| Part | Where |
|---|---|
| Atlas `Models/Environment/DoorShadows_Mask.png`, 1024 x 2048, 8 neighbours x 8 Walk frames, 128 x 256 per tile (0.9 x 1.6 m) | `tools/blender/env/door_shadows.py`. Each tile is rendered from the exported `CrowdNeighbours` / `CrowdNeighboursWest` FBX: the neighbour's own parts and props on the Walk clip, in profile with an orthographic camera, as a coverage mask. It is box-filtered, blurred by 1.6 cm (the frost), faded out below the hips (always under the sill) and given 2 px empty gutters. White RGB with the shadow in alpha (a linear `_Mask`, ASTC 6x6 on iOS by `ModelImportRules`). |
| Placement, frames, frost | Core `DoorShadows`. The tile stands on the hall floor; its root walks from `Reach` (0.3 m) outside the far edge to outside the near edge. The quad is clipped to the window with matching UVs, and U is mirrored for a walk toward -x. The frame comes from the crossing's progress at the clip's cadence (41 frames at 30 fps). A second neighbour follows 0.38 of the way behind and half a cycle out of step. `Frost(hall)` = 0.6 x the hall light. |
| Drawing | `LivingStreetSet.BuildShadowArt` / `ApplyShadowArt` / `ApplyFrost`. Two blended materials are made on the committed `Sky_Paper` material: the SkyPaper shader is unlit with no keywords, so nothing can be stripped, and its output is capped under bloom. The frost (queue 3010, `#F4DDB0`) is drawn first, then the shadow (queue 3011, `#3A2850` at 0.95). Neither writes depth or casts shadows. The per-frame cost is 4 vertex positions and UVs per figure, and 4 vertex colours while the light fades. When the atlas or the shader is missing, the old bands remain the fallback (`BuildShadowBands`). |
| Depth in the window | Measured on the exported LOD0 houses. The room card reaches 2.1 cm out (`RoomCardNearest`) and the paper cut-outs on the glass reach 2.28 cm (`CutoutNearest`). The frost is at 2.45 cm, the shadow at 2.7 cm (`SilhouetteDepth`, was 2.45), and the sash bars' front is at 2.95 cm. |

Why the frost sits under the shadow: the room card glows above 1 (HDR). A shadow drawn straight on it, even at 86 %
opacity, let the curtains and the lamp shine through it, and a frost drawn over the shadow washed it out. In the review
sheet the panel "0.50 without the frost" shows this. With the frost evening out the room first, the shadow reads on a
calm cream pane.

## Review (Blender, before the game)

`tools/blender/env/door_shadows_review.py` draws the committed atlas on the exported houses in `lane_review`'s night
light. Sheets are in `docs/evidence/living-street/door-shadow/`:

| Sheet | What it shows |
|---|---|
| `door_shadow_atlas.jpg` | the whole atlas on warm paper: eight neighbours, eight frames each |
| `door_shadow_Fogg.jpg` | the gameplay camera of frame 111 at 0.55 and its greyscale; close on the window at eight moments; lit and frosted before anyone comes; 0.50 without and with the frost; reduced motion |
| `door_shadow_Pearl.jpg` | the same at Nana Pearl's right-hand window (she walks toward -x, the tile mirrored) |
| `door_shadow_Abbotts.jpg` | the same at the Abbotts' narrow window, the two dads one behind the other |

What changed after each look:

1. The first bake had a camera fit error (sensor fit), which put the whole body in the tile. Fixed to a vertical fit.
2. The tin and the swinging hand touched the tile's right edge. The tile was widened to 0.9 m and its centre put 6 cm
   ahead of the root.
3. The shadow drawn under a 0.42 frost was invisible, and drawn straight on the card it was washed out by the card's
   glow. The frost was moved under the shadow at 0.6.
4. The black slits under Mr. Fogg's frost were the paper ghost's curled tips standing in front of the pane. The pane
   was moved in front of them (2.45 cm) and the shadow to 2.7 cm.

## Tests

- Core `DoorShadowTests`:
  - every neighbour who answers a door has a row;
  - each quad stays in its window and on its own tile, mirrored toward -x, at the tile's texel density;
  - the shadow walks toward the door and is gone at 0 and at 1, with the head inside the glass mid-way;
  - two neighbours come one behind the other, and the Low tier shows one;
  - every frame of a cycle shows at the clip's cadence and none is skipped at 60 fps; reduced motion holds one pose;
  - the frost follows the hall light;
  - the depth order holds: card, cut-outs, frost, shadow, sash.
- Existing tests kept unchanged: the bands (`SilhouetteBandsStayInsideTheWindow`, the West lane check) and the depth
  test `TheShadowStandsInFrontOfEveryRoomCardLayerAndBehindTheSash`, now at the new depth.
- EditMode `DoorShadowArtImportTests`: the atlas imports as a linear, mipmapped, clamped 2D mask at 1024 x 2048 with
  ASTC 6x6 on iOS. In the source PNG every tile has a solid head and body where Core puts them, a soft edge, and empty
  gutters.
- PlayMode `ADoorOpensOnTheThirdRingWithSignsBetweenAndHandsPipHerTreat` (unchanged) checks that the shadow stands at
  `SilhouetteDepth`.
- Visual `CapturesTheNeighboursShadowsAtTheirWindows`: frames 111b to 111g, Mr. Fogg, Nana Pearl and the Abbotts, each
  at the gameplay camera and close. At Mr. Fogg's and Nana Pearl's the head must read darker than the frosted glass
  beside it. Frame 111 is kept.

## CI

- The first run (commit `d18c587`) failed only on the new luminance check at Nana Pearl's window. Its frames showed the
  shadow clearly, at about a third of the glass's luminance. The cause was in the test: the capture renders at 1278 x 590
  and gives the camera back to the batchmode screen, so the projection used the screen's aspect and the samples landed on
  the shutters and the frame. The check now projects at the captured frame's aspect and samples the middle of the head.
  The check was not loosened: same threshold, same box.
- Green run: 47737690658 on `dce219b` (Unity compile, EditMode, PlayMode and Visual). Log: Mr. Fogg's head 0.263 on frosted
  glass 0.722; Nana Pearl's head 0.258 on glass 0.714. CI runs on the Low tier (`one figure True`), so the Abbotts' frames
  show one dad.
- Frames, looked at in the game's light: `docs/evidence/living-street/door-shadow/ci_111b_shadow_fogg_game.jpg`,
  `ci_111c_shadow_fogg_close.jpg`, `ci_111d_shadow_pearl_game.jpg`, `ci_111e_shadow_pearl_close.jpg`,
  `ci_111f_shadow_abbotts_game.jpg`, `ci_111g_shadow_abbotts_close.jpg`, and frame 111
  (`ci_111_doorbell_hall_light_shadow.jpg`).
  - At the gameplay camera: Mr. Fogg's beanie and his swinging arm, and Nana Pearl's bun behind her porch's rocking chair,
    read at a glance.
  - Close: the soft violet figure stands on the cream frosted pane, with the lamp and curtain glowing faintly through it.

## Known limits

- The shadow is a profile. A neighbour who faces the window would show more of their face and hair. The Saltbox
  neighbour's puffs and the Cedar grandpa's glasses read less than Mr. Fogg's bobble or Nana Pearl's bun.
- The Abbotts' two dads one behind the other were looked at in Blender only; CI's Low tier shows one.
- The props held low (Nana Pearl's basket) are mostly under the sill, so they rarely show.
- The frost hides most of each window's paper cut-out decoration while the hall light is on. It comes back when the
  light goes off.
- The dark glass shown before the first ring still sits behind the curtain layers (unchanged from §6.2 of
  `docs/living-street-slice.md`).
