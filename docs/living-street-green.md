# Living street: the Green (phase 2 "Scale A", map part 3)

Branch `feature/street-green` (from `main`, 2026-11-29). Design: `docs/living-street.md` §2.2 (the Green row and "East:
Hollow Park"), §2.3, §3.4 (reserved looks), §4.4 and §4.6 (what the apple tub and the photo board must support later), §6
(coherence), §8 (iPhone budget). Built on the slice's first corner (`docs/living-street-slice.md`: the lantern table and
its string lights) and beside the backyards' east garden (`docs/living-street-backyards.md`, whose note on the sky dome
this build answers). Standards: `docs/art-bible.md`, `docs/graphics-agent-standards.md`.

## Resumo para o dono

**O que a criança vê:** no fim da rua leste a cerca viva se abre e a Rua das Lanternas entra numa pracinha de grama, a
"Green". Um caminho de lajotas leva até uma rodinha de pedras no meio, com varais de luzinhas coloridas cruzando por
cima, e termina num portão de ferro fechado entre dois pilares de pedra, com uma lanterna acesa no pilar da esquerda.
Atrás do portão aparece o parque Hollow: a curva escura de um morro com moitas e, lá no alto, uma árvore velha de folhas
de papel vermelhas. Do lado norte fica o painel de fotos de madeira pintado (um desfile de lanternas: uma gatinha preta,
uma rainha de coroa de papel e uma abelhinha, cada uma com um buraco para o rosto) e, atrás dele, um murinho de pedra
para sentar, com um canteiro de flores de feltro e abóboras. Do lado sul fica a tina de maçãs: um barril de madeira
com água e seis maçãs boiando, num cavalete, com toalha listrada, tapetinho e um caixote de maçãs. Não há pipas nem
cata-vento (são do caso 3).

**O que a criança faz:** anda pela pracinha, sobe no murinho com um pulo e anda por cima dele, encosta o rosto atrás do
painel (a Pip cabe no buraco da gatinha e no da abelha) e chega até o portão, que não abre. As brincadeiras do painel de
fotos e da maçã na água vêm depois; o lugar delas já está pronto. O vovô de coroa e a netinha de milho doce agora passeiam
até a pracinha e param para olhar a tina e o painel.

**O céu:** a pracinha ficava fora do céu pintado. O céu ganhou uma "bolha" a leste, costurada ao céu de antes; olhando
para o norte, para a casa da coruja e na abertura do jogo, o céu é exatamente o mesmo.

## 1. The sky: how the Green got inside it

**The problem.** The sky is one opaque, depth-writing dome of radius 52 m centred at (0, -3, 8) (`SkyModel`). The Green
(x 46…64) and anything beyond its gate lie outside it, and a camera there would see the void.

**What was weighed.**

| Option | Why not (or why) |
|---|---|
| A bigger dome | Any radius that takes in the Green's east corners also takes in the owl house interior (z 58…65) to the north, which the dome hides today (D24.1), and moves every pixel of the sky. |
| An offset dome | Moving the centre east moves the paint, the moon's glow, the cloud rings' axis and the shooting stars for every view: the opening would change. |
| A matte card for the east | The Green itself is outside the dome; a card can close a view but cannot put the camera inside the sky. |
| **A second sphere merged with the dome (chosen)** | Only the part of the dome inside the new sphere changes. |

**What was built.** `SkyShell` (Core, engine-free) builds one closed surface from the shipped dome's grid and an *east
bulge*, a sphere of radius 30 m centred at (68, -3, 0) at the dome's own height (`SkyModel.Bulge*`). The dome keeps every
triangle the bulge does not reach, untouched and in its order (1,461 of 1,536); the 75 it reaches are clipped to what lies
outside the bulge, and the bulge keeps what lies outside the dome. Each side is clipped 0.35 m short of the other's sphere,
so the seam is a thin overlap and never a crack. The result is one mesh (2,927 triangles, one draw call); GreyboxBuilder
draws it in place of the dome, and the dome's own builder stays for its tests.

**The paint.** A first offline render (`tools/sky_preview`, extended for the merged sky) showed the catch: looking east
from the heart, the cut cap opened onto the far side of the bulge, much further away, and with paint mapped by position
the edge of the cut showed as a darker oval. So the bulge, the cut's rim and a 5° ramp of the dome round it take their
paint from the **view direction** (a sky at infinity); `SkyDome.shader` reads the blend from UV2 and is exactly the old
shader wherever it is 0. Every other dome vertex has blend 0. From the heart the cut is now a soft haze shift with no edge;
from the Green the sky has a proper horizon glow over the hill.

**What did not change.** The cap the bulge cuts is 24.3° wide about azimuth 97° (east), up to about 24° high. Core tests
cast rays from the arrival view, the opening's porch, the plaza, Bea's corner, Vale's bench and the moon shot across 42°
either side of north (the opening's widest shot reaches 37.5° east, the arrival frame 40.5°) and from 3° up: every ray
meets one of the dome's own triangles with blend 0. The CI frames of the opening, the owl house and the case were
compared with the last green run on `main`'s tree (§6). The owl house interior is 20 m and more beyond the bulge's reach,
the clouds, moon, bats and shooting stars are untouched, and the culling never sees the sky.

## 2. What was built

| §2.2 item | Where | State |
|---|---|---|
| The Green, x 46…64, z -10…14 | `GreenLayout` (Core); `GreenSet` (runtime); `LivingStreetLayout.InGreen`/`Walkable`; `CollisionRules` walls and ground | done: the east lane's east hedge keeps a module at each corner and opens between them; hedges along the Green's north (z 14.5) and south (z -10.5); walls behind them and behind the railings (x 64.4) |
| String lights, finished | `GreenLights` (one model: nine posts, thirteen festoons, 222 bulbs) | done: the slice's three posts kept where they were (now proper posts), six more round the plaza, festoons across it; every bulb at 2.95 m or higher |
| The lantern table | the slice's, unchanged | its corner's lights are now the Green's |
| The photo board | `PhotoBoard` (its own textures), `GreenLayout.FaceHoles`, `PhotoStand`, `PhotoCamera*`, `PhotoBoardInReach` | done: prop and hook only |
| The apple tub | `AppleTub` (children `Apple_0`..`Apple_5`), `GreenLayout.BobPoint`, `TubStand`, `TubInReach` | done: prop and hook only; the tub is kept out of the static batch so its apples can move later |
| A low wall to sit on | `GreenWall`; collider `GreenWallStone` (0.55 m, standable) | done |
| The closed park gate with a lantern | `ParkGate` (leaves `GateLeafNorth`/`South` on their hinges), `ParkRailing`, `ParkRailingPost` | done: solid from hedge to hedge to 1.8 m and more |
| Hollow Park beyond: the hill's dark curve and a tree | `HollowPark` (hill, tree, shrubs, a path of stones toward the crest, the treelines north and south) | done; no kites, no wind wheel, no bandstand |
| Crowd admire points | `CrowdRoutes` strollers' loop | done: the paper-crown grandpa and the candy-corn grandchild walk on from the lantern table into the Green, stop at the tub and at the board, and come back; the groups are unchanged |

### The plan as built (Unity x, z; north +z)

| Piece | Where |
|---|---|
| Path | x 45.6…63.6, z ±1.3 (flagstones), plaza r 3.2 at (55, 0) |
| Photo board | (53, 7.6), face south; 2.8 × 2.0 m (wavy top to 2.12); holes at x -0.78, 0, +0.78 and 1.04, 1.32, 1.04 m (r 0.13); legs 0.75 m behind; stands 0.33 m behind the board |
| Apple tub | (56.6, -6.3), face north; rim 0.84 m, water 0.76 m; stand (56.6, -5.3); crate of apples at (55.55, -6.2) |
| Low wall | x 47.4…62.6, z 12.9, 0.5 m deep, top 0.55 m; flower bed behind to the hedge |
| Gate | (64, 0) on the lane's axis: leaves 3.0 m, pillars at z ±1.8 (2.55 m), lantern at 2.95 m on the north pillar |
| Railings | x 64, from the hedges to the pillars (six and four panels) |
| Hill | from x 66, crest x 80 (7.5 m), footprint a circle of 27 m about (68, 0) inside the bulge, sinking to the ground at its edge |
| Tree | (78.5, 7.5) on the hill, crown to 18.5 m |
| Treelines | north z 19.8 (x 46.2…67), south z -15.0/-15.4 (x 46.2…67), up to 7.2 m |
| Lamps, lanterns | street lamps (50.6, 2.5) and (59.4, -2.5); garden lanterns (48.6, ±1.75) and (61.2, ±1.75) |

## 3. Rules and how they are proved

| Rule | Proof |
|---|---|
| The sky is unchanged where the case and the opening look; the Green and its views sit inside it, with no hole | Core `SkyShellTests` (7: dome kept exactly outside the cap; the opening's and the heart's views north meet only the dome's own triangles with blend 0; every triangle faces in; no hole and nothing nearer than 7 m from the Green's eyes in any direction; the paint coordinates follow position within 0.002; the interior is beyond the bulge); Project `SkyDomeTests.TheGamesSkyIsTheShippedDomeWhereTheGreensBulgeDoesNotReach`; PlayMode (the dome in the game reaches over Hollow Park); CI frames (§6) |
| The lane opens into the Green; walls and hedges hold it | Core `GreenTests.TheLaneRunsOnIntoTheGreenAndItsWallsHoldIt` (every walkable spot inside the walls and on ground, hedges with no hole); `LivingStreetTests.TheEastLaneHedgesCloseItAndTheWallsHoldItsEdges` (now: the east end open between its corner modules) |
| The gate is shut and solid | Core `TheGateIsShutAndTheRailingsCloseTheEastEdgeWithNoGap`; PlayMode `PipWalksFromTheEastLaneAlongThePathToTheGateWhichHoldsHer` (and three chain jumps at the railings) |
| Pip climbs the low wall | Core `TheLowWallIsASeatPipCanClimbWithAFlowerBedBehind`; PlayMode `PipClimbsOntoTheLowWallWithATapJumpAndWalksAlongIt`; frame 133 |
| Everything sits inside the sky | Core `EverythingOnTheGreenAndBeyondItSitsInsideTheSky` (the camera's boom from every walkable spot, the hill's whole footprint, the tree, the treelines, every placement) |
| Lights above the camera band | Core `TheStringLightsHangAboveTheCameraBandAndThePostsStandOffThePath`; import `TheWallIsASeatAndTheLightsHangAboveTheCameraBand` |
| Hooks for the later activities | Core `ThePhotoBoardHasThreeFaceHolesAndRoomBehindThem…`, `TheAppleTubHasItsApplesAndAStandOnThePathSide…`; import `ThePhotoBoardsPaintedFaceIsLitPaintWithThreeRealHoles`, `TheAppleTubsSixApplesFloatOnTheirOwnPivots`, `TheGateHasItsLeavesOnTheirHingesAndTheLanternOnItsPost`; PlayMode (six apples on the water, the tub outside the batch) |
| Path clear and dense | Core `ThePathRunsClearFromTheLaneToTheGateWithADetailEveryFewMetres` |
| Far from the case, culled with the east lane, no reserved look | Core `TheGreenIsFarFromTheCaseCullsWithTheEastLaneAndWearsNoReservedLook`; PlayMode (every Green renderer managed, all culled from the west lane's bend) |
| Crowd keeps case 01's limits | every crowd test runs unchanged with the strollers' longer loop (`NoWalkerPathEntersAHedgeFenceWallOrPost`, `CornersAreCurvesSoAFamilyTurnsTogether`, the heart cap and clue distance) |

Tests changed because the street grew (none loosened): the east lane's hedge-and-wall test (its east end now opens into
the Green), and `StreetObstacles` now lists the Green's pieces.

## 4. Art

Made by code (Blender 4.0.2, headless; one process at a time, `-t 2`): `tools/blender/env/green.py` (builders, reusing the
backyards', the bend's, the maple's and the props' pieces), `photo_board_paint.py` (the board's painting, drawn with
Pillow), `env_export_green.py` (export on the lane houses' pipeline: GameBuilder, hidden-face culling, UV packing, Cycles
bake), `green_review.py` and `green_sheet.py`. Atlases: `Green` (2048 colour, 1024 normal, 512 emission) and the board's
own `PhotoBoard` (2048 colour, 1024 normal, 1024 emission; 482 px/m: its lit paint keeps its detail).

| Model | Triangles | What a child sees |
|---|---|---|
| `GreenPath` | 2,704 | flagstones and a round plaza of three stone rings round a warm centre stone, fallen paper leaves |
| `PhotoBoard` | 932 | a jig-sawn board with a wavy top: a black cat, a paper-crown queen and a bumblebee in a lantern parade (leaf, round and cat lanterns), the street's lit houses on a far hill, a festoon of paper lanterns; its back plywood with battens, A-frame legs and sandbags |
| `AppleTub` | 3,668 | a hooped half-barrel of water with six floating apples on a trestle, a striped towel, a kneeling mat, a crate of apples |
| `GreenWall` | 6,038 | fieldstone with a slab cap and dressed piers; a felt flower bed behind with little pumpkins and two lanterns |
| `ParkGate` | 4,876 | stone pillars with caps, a lantern on the north one, iron leaves with rings and spear tips, a chain and a little padlock |
| `ParkRailing` / `Post` | 491 / 120 | iron bars with spear tips on a stone plinth |
| `HollowPark` | 12,247 | the hill (a pale moonlit crest), felt bushes, stepping stones, the old tree with red paper leaves, cut-paper treelines |
| `GreenLights` | 7,546 | timber posts with felt ribbons, cables, 222 coloured bulbs |

What the looks changed: the first leaf lantern on the board read as a star (reserved) and is now a rounded autumn leaf;
the treelines were nearly black and gained lighter layers and a pale cut edge; the tree was small for its hill (crown
now to 18.5 m); the hill gained bushes and a moonlit crest; the face holes moved to Pip's measured face height (her
exported mesh's face spans 0.94…1.16 m), the painted figures lifted with them; bulbs and the flower bed were thinned
(lights 12.2k → 7.5k, wall 8.1k → 6.0k).

Review sheets (from the exported FBX files and atlases in the lane review's night light, Pip from her exported rig):

| Sheet | What it shows |
|---|---|
| `docs/evidence/living-street/green/green_review.jpg` | from the east lane, back west, from above and in greyscale, the gate with Hollow Park, the hill and tree, Pip on the wall, the lights overhead |
| `docs/evidence/living-street/green/green_props.jpg` | the board with Pip's face in the cat's hole, its back, its painting close, the tub with Pip at its stand and close, the gate close |

## 5. Budget (§8)

The Green's models weigh 38,622 triangles each once; as placed (ten railing panels, two posts) about 43,200, plus the
street's 60 lawn tiles, eight hedge modules, two lamps, four garden lanterns, nine pumpkins and four leaf scatters. One
material per atlas; every static piece in one statically batched root (readable meshes); the apple tub outside it (seven
renderers). No real-time light and no shadow casting (glow parts only). The Green culls with the east lane (from the west
lane's bend). The sky: 2,927 triangles instead of 1,536, still one draw call; its fragment shader adds two texture samples
and an `atan2`/`asin` per sky pixel. No device frame time was measured for the Green.

## 6. Evidence

**CI run 46282480638, commit `728d667`: green**: static checks; EditMode 1117/1117 (new fixtures `GreenTests` 9,
`SkyShellTests` 7, `GreenArtImportTests` 6, and `SkyDomeTests.TheGamesSkyIsTheShippedDomeWhereTheGreensBulgeDoesNotReach`),
PlayMode 197/197 (new `GreenPlayTests` 3), Visual 37/37 (new `GreenCaptureTests`). Unity job 1 h 15 min. Frames 130, 131
and 131b below are from this run, the others from run 46274202660 (the same scene; only those three framings changed).

Earlier run **46274202660** (commit `5b3d59d`): everything compiled; PlayMode 197/197 and Visual 37/37 passed (new
`GreenPlayTests` 3, `GreenCaptureTests`), EditMode 1115/1117: two of the new import tests measured the wrong part (the whole
board with its legs' sandbags is 2.97 m wide, the painted face 2.8 m; the railing's post finial tops 2.10 m). The models were
right; the tests now measure the painted face and allow the finial. Measured in that run: Pip walked the path from the east
lane to the gate and stopped at x 63.61 (the gate's face 63.92) with no fall; three chain jumps at the railings kept her
inside; she climbed onto the low wall with one tap jump (feet at 0.58 m) and walked along it; the Green spawned 108 instances,
132 renderers, all culled from the west lane's bend; the nine models weigh 38,614 triangles each once.

**The sky, before and after.** Every capture frame of that run was compared with the last green run on `main`'s tree (run
46240866270, `b16a471`), pixel by pixel (a change is more than 12 of 255 in a channel):

| Frames | Changed | What it is |
|---|---|---|
| 06 keyframe view, 07 owl house, 08 Bea, 09 Vale, 16 sky and moon, 119-122 west lane, 128 | 0.00 % | identical |
| 52 opening town, 54 opening window, 17 shooting star, 55-57 reveal, 62-72 street and seed | 0.02-0.19 % | animation noise (lantern flicker, leaves); no sky pixel |
| 02 play start, 03, 14, 53 opening boxes | 0.5-0.9 % | the touch stick's ring and the walkers; the sky identical (`sky_cmp_02_play_start.jpg`) |
| 123b heart looks east, 94-116 east lane frames | 3-31 % | the view east now ends on the Green, its lights, the hill and the tree instead of the dome's flat wall 52 m out; above it the sky changes softly through the view-direction ramp, with no edge (`sky_cmp_123b_heart_looks_east.jpg`) |

Comparisons kept: `docs/evidence/living-street/green/sky_cmp_06_keyframe_view.jpg`, `sky_cmp_07_owl_house.jpg`,
`sky_cmp_52_opening_town.jpg`, `sky_cmp_02_play_start.jpg`, `sky_cmp_123b_heart_looks_east.jpg` (before, after, difference ×4).

Frames (looked at in the game's light; copies in `docs/evidence/living-street/green/`):

| Frame | What it shows |
|---|---|
| `ci_129_green_from_lane.jpg` | behind Pip on the east lane: the lantern table's corner, the Green's lights, the board, the gate at the lane's end, the hill and the tree over it |
| `ci_129b_green_from_heart.jpg` | from the heart's gap: the lane's vista ends on the Green and Hollow Park's tree between the lane's houses |
| `ci_130_photo_board.jpg` | close from the path's side: the painted lantern parade reading as lit paint at night; Pip's face in the cat's hole (dim: no light falls on it) |
| `ci_131_apple_tub.jpg`, `ci_131b_apple_tub_close.jpg` | Pip at the tub's stand on the kneeling mat; close, six apples on the water and the crate of spare apples |
| `ci_130b_photo_board_back.jpg` | the board's back, legs and sandbags, Pip standing behind the hole |
| `ci_132_park_gate.jpg` | behind Pip at the shut gate: the lantern on the north pillar, the railings, the hill's curve and the bushes |
| `ci_132b_hollow_park.jpg` | over the railings: the dark hill, the old tree with red paper leaves against the painted sky and its clouds; no kites, no wheel |
| `ci_133_low_wall.jpg` | Pip on the low wall's cap, the flower bed's lanterns, the hedge |
| `ci_133b_green_looks_west.jpg` | back west over the plaza: the lights, the board, the lane's houses, the moon and clouds (no seam in the sky) |

## 7. Decisions (reversible)

- **The sky:** a second sphere merged with the dome, view-direction paint on the bulge and the cut's rim (§1).
- **The lane opens into the Green across its width** (the east hedge keeps its two corner modules); the low wall is a
  seat along the north side, not a barrier.
- **The gate stands on the lane's axis**, so from the heart's gap the lane's vista ends at the lit gate and the tree.
- **The board's costumes** are crowd themes (black cat, paper-crown queen, bumblebee); its lanterns a leaf, a round one
  and a cat; no moon, star, pumpkin lantern or bat (§3.4 rule 6, D35). No words on it.
- **Holes:** two at Pip's face height (1.04 m), one for a taller child (1.32 m, June) - the side story's "we need
  everyone" photo (§4.9).
- **The gate's leaves are separate hinged children**, so a later case can open it; nothing opens it now.
- **The tub is not batched** (its apples can bob later); the board, the gate and everything else are.
- **No new strings and no new Use prompt:** both activities are later.

## 8. Weak points and what is left

- **Pip's face in a hole is dim**: no light falls behind the board at night (the board's paint is lit, she is not). The
  photo activity should light the moment (a flash, or a small light while it runs).
- **The paper clouds turn about the old dome's axis**: from the Green the far ring passes low over its west edge, and the
  east sky over the hill has stars and paint but no drifting clouds; shooting stars come in the west of a view from the Green.
- **The hill is a smooth dark shape** with bushes and a pale crest; it is only ever seen beyond the railings.
- **The sky's fallback** (the URP Unlit dome used only when the sky shader is missing) has no view-direction blend, so it
  would show the cut's edge looking east.
- **Not built here** (other items of the phase): the mask maker's shop front on the Green's south-west corner (its corner
  is kept free), both activities (photo, apple bobbing), the Lantern Walk; no new strings.
- No device frame time was measured for the Green.
