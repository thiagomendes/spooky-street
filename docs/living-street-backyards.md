# Living street: the side alley and the backyards (phase 2 "Scale A", map part 2)

Branch `feature/street-backyards` (from `main`, 2026-11-29). Design: `docs/living-street.md` §2.2 (the rows "Side alley"
and "Backyards" and the rooftop-and-fence route), §2.3 (plan sketch), §3.4 (reserved looks), §6 (coherence), §8 (iPhone
budget) and §9 phase 2. Built beside the west lane (`docs/living-street-west-lane.md`: the alley's mouth was kept free for
it) and behind Pip's house (`docs/living-street-pip-house.md`). Standards: `docs/art-bible.md`,
`docs/graphics-agent-standards.md`; spec §4 (vertical playground, density) and §5 (moveset, falls).

## Resumo para o dono

**O que a criança vê:** entre as duas casas do lado sul da rua oeste (o sobradinho verde e a casa marrom) agora há uma
viela estreita de lajotas, com floreiras de abóboras e flores de feltro dos dois lados e varais de lanternas de papel
acesas cruzando lá no alto. No fim dela, um arco de jardim com hera e uma lanterna. Do outro lado ficam os quintais: uma
faixa de quintais cercados atrás das casas do lado sul, com cercas de tábuas de tampo claro, varais de roupa colorida, uma
horta de abóboras (três delas acesas), um galpãozinho verde com lanterna na porta, composteiras, lanternas de jardim ao
longo de um caminho de pedras, e um portão de jardim que sai na rua leste, perto da mesa das lanternas.

**O quintal da Pip:** atrás da casa nova dela há uma porta dos fundos verde com vidros acesos, uma lamparina, um
degrauzinho com capacho novo, caixas desmontadas amarradas e um par de galochas roxas pequenas. No quintal: uma árvore
velha com um balanço de pneu (pintado de listras laranja e amarelas), um forte feito de caixas da mudança com cobertor
listrado e bandeirinha, e o varal do dia da mudança: as cortinas que ainda não foram penduradas (as janelas da frente
continuam sem cortina), um tapete enrolado e uma colcha de retalhos.

**O que a criança faz:** passa pela viela, anda pelo caminho de pedras de quintal em quintal pelos portões, e quem quiser
sobe: do caixote para a cerca, da cerca para o poste do varal, plana até o outro poste, anda por cima da cerca dos fundos
da praça até o telhado do galpão, plana para o varal seguinte, cai no forte de caixas, sobe no varal da mudança, nas
composteiras, no último varal e volta para as cercas até o portão leste. Só pulo simples, pulo segurado e planar com a
capa. Quem cai, cai na grama do quintal, sem perder nada. Correndo contra o pneu, ele balança e volta devagar.

**O que não muda:** o quarteirão do mistério. A cerca viva e o muro do sul da praça continuam fechados, a do norte também;
os quintais ficam atrás deles, longe e fora das linhas de visão das pistas. Não há gente nem gato nos quintais.

**Uma mudança pedida:** a rua leste agora só some quando a câmera chega na curva da rua oeste; logo depois da abertura da
cerca, olhando para trás, as casas da rua leste continuam aparecendo.

## 1. What was built

| §2.2 item | Where | State |
|---|---|---|
| Side alley, 2.4 m, lantern-lit, camera-safe, D24 band clear | `BackyardsLayout` (Core: `AlleyX` -31.2, walk -32.4…-30.0 from z -4.4 to -17.9); `SideAlley`, `GardenArch` | done: flagstones, raised planters along both house walls, six festoons of paper lanterns at 3.35 m (lowest lantern 2.83 m), a garden arch in the south hedge row (beam 3.0 m), two garden fences to the backyards |
| Backyards behind the south row, fenced | `BackyardsLayout.Backs`, `Fences`, `Runs`, `Panels`; `YardFence`, `BackFence`, `YardGate` | done: a stepped strip x -34…+39.5 behind the west lane, the heart and the east lane, four yards with gates, a tall boundary fence |
| Washing lines, a pumpkin patch, a garden shed | `WashingLineA/B`, `PumpkinPatch`, `GardenShed`, `WaterButt`, `CompostBins` | done |
| Fence tops, shed roof and washing-line posts as a route toward the Green | `BackyardsLayout.Stands`, `Hops` (19 stands, 21 hops) | done: the route runs from the alley's mouth to the north fence by the east garden gate |
| A safe ground path | `BackyardsLayout.GroundPath` (stepping stones `GardenStones`, `GardenLantern`s) | done: from the west lane through the alley and every yard gate to the east lane |
| Pip's backyard: tyre swing and moving-in touches | `SwingTree` (child `Swing`), `BoxFort`, `WashingLinePip`, `PipBackStoop`; Core `TyreSwing` | done: a simple swing (sways, swings away when Pip runs into it, settles) |
| Connections | the alley (west lane, through a gap in its south hedge and wall) and a garden gate in the east lane's south hedge by the Green's corner | done |
| Culling | `StreetSectors`, `StreetSectorCulling`, `BackyardsSet` | done (§2 below) |

### The plan as built (Unity x, z; north +z)

| Piece | Where |
|---|---|
| The alley | centre x -31.2; walk 2.4 m between planters (cedar house's east face x -33.0, saltbox's west face -29.6); the arch at the hedge line z -13.5 in a 3 m gap (x -32.7…-29.7) of the hedge row and the lane's south wall; garden fences x -32.6 and -29.8 from z -13.9 to the mouth at -17.9 |
| North edge | the lanes' south walls (z -15) and the heart's (z -19): a 1.2 m yard fence just inside them, round the heart's corners at x ±23.15 |
| Back edge (the sky dome) | z -24.5 (x -34…-30), -28 (…-22.5), -33.5 (…-12), -37 (…12, behind Pip's house), -33.5 (…22.5), -28 (…30), -24.5 (…34), -18 (…39.5); a 2.0 m boundary fence and invisible walls |
| Yards | the cedar and saltbox gardens and the washing yard (x -34…-22.35), the patch and shed (…-5.2), Pip's yard (x ±5.2, behind her house), the east yard (…22.35), behind the Abbotts and the east garden (…39.5) |
| Gates | yard gates at z -26.2 (x -22.35), -33.0 (x -5.2), -34.2 (x 5.2), -25.8 (x 22.35); the garden gate to the east lane x 36.6…39.4 at z -13.5 |
| Shed | (-9.65, -20.65), 2.7 x 2.5 m, pent roof 2.55 → 2.25 m |
| Pumpkin patch | (-16.25, -26.5), 7.5 x 7.2 m, three hop-over rows, a wheelbarrow at its east end |
| Washing lines (posts 4.4 m apart, standable tops at 2.2 m) | (-26.2, -19.95) along x; (-7.4, -26.7) along z; Pip's (1.3, -27.9) along x; (11.5, -24.8) along z |
| Pip's yard | the stoop at her back door x -2.4; the box fort (-3.1, -29.6), top 1.15 m; the swing tree (3.4, -33.2), the tyre at (1.1, -33.2) |
| Compost bins | (8.9, -27.7), lids at 1.0 m |

**Why the strip is smaller than §2.2's x -44…+46, z -22…-36:** the sky is an opaque dome of radius 52 m centred at
(0, -3, 8) (`SkyModel`). Anything beyond it is hidden, and a camera behind Pip outside it would lose the sky. The design's
corners (x ±44 at z -36) lie 62 m from the dome's centre. So the back edge steps back from the dome: every walkable spot
keeps the camera's 3.8 m boom inside the sky in any direction up to 4.5 m high (a Core test sweeps it). It is deepest behind
Pip's house (z -37) and shallowest by the east gate (z -18). The later Green (x 46…64) will meet the same limit; growing
the dome changes the sky's composition and what the street sees of the owl house interior at z 58, so it is a decision
for that build.

## 2. Rules and how they are proved

| Rule | Proof |
|---|---|
| The alley is 2.4 m, camera-safe, D24 band clear | `BackyardsTests.TheAlleyRunsBetweenTheTwoSouthHousesTwoPointFourMetresWideWithTheCameraBandClear` (nothing solid on the walk, the lowest overhead lantern above 2.6 m + 0.15, no wall across it); `BackyardsArtImportTests.TheAlleysAndTheArchsLanternsHangAboveTheCameraBand` (on the imported mesh); PlayMode: the camera's boom stays over 3 m walking it; frame 124b logs the boom |
| Inside the walls and the sky, ground everywhere | `TheBackyardsStayBehindTheSouthRowInsideTheirWallsAndTheSky` (every walkable spot at 0.5 m: inside the walls, ground under it, a camera 4 m away in 16 directions inside the dome; walls beyond every back step and end) |
| Heart unchanged; north hedge closed; case views untouched | the same test (the heart's `Wall_South` whole, the south hedge's six modules, the north row's seven) and `TheCaseKeepsItsBlockItsCluesAndItsViews` (every outdoor case point north of the yards, nothing within 5 m of a clue, no backyard piece inside the 50° frame of the bench's, the treehouse's or Bea's sightline, no paper bat in the yards); every case test runs unchanged |
| Fences, caps and posts | `TheFencesRunInsideTheWallsWithFlatCapsAndOnePostAtEveryJoint` (panels board each run end to end, one post per joint, a gate on the path in each divider) |
| A safe ground path, lit and dressed | `TheGroundPathRunsFromTheWestLaneThroughTheAlleyAndEveryGateToTheEastLane` (0.6 m clear of every collider, a garden lantern within 4.5 m, a detail within 3 m every ≤ 2.5 m); PlayMode `PipWalksFromTheWestLaneThroughTheAlleyAndEveryYardGateToTheEastLane` |
| The route is made of Pip's real moves | `TheFenceTopRouteRunsFromTheAlleyTowardTheGateOnPipsRealMoveset` (each hop simulated with the engine-free motor at 30 and 60 fps with its declared move: tap, held jump or glide, never a chain jump or wall kick; the lawn under every gap); PlayMode `EveryHopOfTheFenceTopRouteLandsWithTheJumpsAndTheGlideAChildHas` (each hop in the running game with the keyboard and the stick) |
| Falling is never punished | the lawn under every hop (Core), the backyards' ground on the SafeGround layer (`CollisionRules.GroundRing`), no safe-ground return in the PlayMode runs |
| The tyre swing | `TheTyreSwingsAwayWhenPipRunsIntoItAndSettles` (Core: one bump one push, ≤ 20°, settles, frozen when paused, the same at 30 and 60 fps, the breeze off with reduced motion); PlayMode `TheTyreSwingsAwayWhenPipRunsIntoItAndSettles`; frame 127 |
| Culling | `TheBackyardsCullWithTheLanesAndTheEastLaneOnlyGoesAtTheBend` (Core); PlayMode `TheEastLaneGoesOnlyFromTheBendAndTheWestYardsFromTheEastLane`; frames 123, 128, 128b |
| Art contract | `BackyardsArtImportTests` (props, readable for static batching, one atlas, caps and post tops where the colliders are, the swing's pivot, glow under the attic window, triangle budget) |

Tests changed because the street grew (none loosened): the west lane's and the east lane's south hedge rows now prove no
hole except the alley's and the gate's gap (with the nudged module beside each gap); `EachViewDrawsTheHeartAndAtMostOneEnd`
proves the new culling line (the bend) and its hysteresis; the west lane's PlayMode culling check and its frame 123 stand in
the bend.

## 3. Culling (§8)

Renderers keep their sectors by x: the alley and the yards west of the heart cull with the west lane, the yards behind the
heart never cull, the yards behind the east lane and the east garden cull with the east lane. The viewer's sector:

- **In the west lane's bend** (camera x < -35, on the lane): the east lane and the east yards go. Before this build the
  east lane went as soon as the camera was a metre into the west lane, and looking back east from there its houses were
  missing (west lane frame 123). Now the near half of the west lane draws both ends; the frustum leaves out the one behind.
- **In the east lane** (unchanged): the west lane, the alley and the west yards go.
- **In the alley and the backyards**: nothing goes. The yards run the street's whole length, so either end can be in view.
- A metre of hysteresis on each line, the gate's threshold included.

## 4. Art

Made by code (Blender 4.0.2, headless; one process at a time, `-t 2`): `tools/blender/env/backyards.py` (builders),
`env_export_backyards.py` (export, on the lane houses' pipeline: GameBuilder, hidden-face culling, UV packing, Cycles bake),
`backyards_layout.py` (the review's mirror of Core's layout), `backyards_review.py` and `backyards_sheet.py`. One atlas,
`Backyards` (2048 colour, 1024 normal, 512 emission; 69 % filled, 59–118 px/m). The street's own props are reused for
pumpkins, jack-o'-lanterns, a crate, fallen leaves and the lawn.

| Model | Triangles | What a child sees |
|---|---|---|
| `SideAlley` | 10,930 | flagstones, raised planters with small pumpkins, felt flowers and a lit jack, wall hooks and lantern poles, 18 paper lanterns |
| `GardenArch` (×2) | 2,161 | timber arch with felt ivy, an arched cap board and a lantern under its crown |
| `YardFence` / `YardFencePost` | 126 / 66 | board panel with a warm wheat-painted flat cap (the walkable top reads gold, never silver) |
| `BackFence` / `BackFencePost` | 114 / 10 | tall dark stained boundary boards |
| `YardGate` (×4) | 508 | an open picket gate leaf with a painted pumpkin |
| `WashingLineA` / `B` / `Pip` | 1,304 / 1,326 / 2,406 | stout posts with a crossarm and a standable top board; felt laundry; Pip's: curtains, a rolled rug, a patchwork quilt |
| `GardenShed` | 1,740 | sage clapboard shed, felt pent roof, lit lantern, pots on a shelf, a rake |
| `WaterButt` (×2) | 620 | hooped barrel with a lid (a step) |
| `PumpkinPatch` | 10,835 | soil bed, three rows of pumpkins of every size on vines with felt leaves, three lit jack-o'-lanterns, a fork, a wheelbarrow of pumpkins |
| `CompostBins` | 2,696 | two slatted bins with lids, fallen leaves, a burlap sack |
| `BoxFort` | 868 | moving boxes with tape and drawn arrows, a doorway, a striped blanket, a felt pennant, a box step |
| `SwingTree` | 5,489 (swing 500) | an old leaning tree with a long low limb and a crown of cut-paper maple leaves; a rope and a tyre with candy stripes |
| `PipBackStoop` | 1,678 | green back door with lit panes, a lamp, a two-step stoop with rails, a doormat, flattened boxes, a pot, small purple boots |
| `GardenLantern` (×13) | 244 | a paper lantern on a short iron post |
| `GardenStones` (×69) | 96 | three flat stones |

**Budget (§8).** All the backyards' instances together: about 95k triangles (panels 13.9k, stones 6.6k, lawn 11.8k, the
rest above), spread over a 75 m strip, so a view holds a part of it. One material (the atlas) for every new piece, readable
meshes so the street's static batching merges them (`ModelImportRules.IsStaticBatchedPath`), no real-time light and no
shadow casting (glow parts only), no crowd. One moving part (the swing) outside the batch.

Review sheets (rendered from the exported FBX files and atlas in the lane review's night light, Pip from her exported rig):

| Sheet | What it shows |
|---|---|
| `docs/evidence/living-street/backyards/backyards_review.jpg` | the alley from the lane, inside it and at its mouth, the west yard, the yards from above and in greyscale, the patch and the shed, Pip on the north fence, the east yard, the strip from the south |
| `docs/evidence/living-street/backyards/backyards_pip_yard.jpg` | Pip's backyard, the tyre swing, the box fort, her back door, a washing-line post and the caps close, the east garden at the gate |

What the looks changed: the fence caps were bone white and read silver-grey under the moon (cloth silver is June's
alone): now a warm wheat; the first fences cost 700 and 622 triangles a panel (bevelled boards, 122 panels): plain boards
with hidden faces dropped now cost 126 and 114; the lanterns and the tyre were lightened (2.5k → 1.4k, 1.8k → 0.5k); the back
stoop's rail was rebuilt as two side rails; the east yards got more pumpkins and jack-o'-lanterns along the back fence.

## 5. Decisions (reversible)

- **The strip follows the sky dome** (§1): x -34…+39.5, stepping from z -37 behind Pip's house to -18 by the east gate.
- **The alley is the house-to-house passage plus a short fenced run to the yards** (z -4.4…-17.9 rather than to -22: the
  yards start right behind the lane's south wall).
- **The yards are entered only by the alley and the east garden gate.** The heart's south hedge and wall stay closed (case 01
  unchanged) and the lanes' south hedges keep their walls, so nobody drops into the yards from the street.
- **The east garden gate** opens the east lane's south hedge by the Green's corner (x 36.6…39.4): "toward the Green" until
  the Green is built.
- **Caps are wide and light** (0.3 m, warm wheat): Pip stands on them anywhere within about 0.35 m of the line, and the light
  tops show where a child can walk.
- **The swing is simple:** it sways and swings away when Pip runs into it; it carries no collider (a moving collider could
  carry or block her).
- **No crowd and no cat** in the yards (a cat on a fence is too close to case 02's "cat on a roof").
- **Moving-in touches:** the box fort, the moving day's washing (the curtains that are not yet up), the back stoop's boxes
  and boots.
- **Culling softened** as the brief allowed: the east lane goes only from the bend.

## 6. Evidence

**CI run 46240866270 (run 254), commit `b16a471`: green**: static checks; EditMode 1094/1094 (new fixtures
`BackyardsTests` 11, `BackyardsArtImportTests` 6), PlayMode 194/194 (new `BackyardsPlayTests` 5), Visual 36/36 (new
`BackyardsCaptureTests`). Unity job about 1 h 23 min. Earlier run 252 (`510ee14`) failed two checks, both in the new
tests, both fixed: the import test read the swing's pivot in the builder's axes (the FBX root carries the Z-up turn, as
`KeepsakeArtImportTests` notes; the pivot is right: x -2.3, y 3.0), and the route test compared Pip on the shed's sloping
roof (2.48 m) with its lowest edge (2.25 m); it now reads the roof's height where she lands.

Measured in run 254: every one of the 21 hops lands where Core says (crate 0.64 m, fence caps 1.19–1.23 m, post tops
2.23 m, the shed roof 2.48 m, the box fort 1.18 m, the bins 1.03 m) with no safe-ground return; Pip walks the ground path
from the west lane through the alley and all four yard gates to the east lane at (37.99, -10.69) with no fall, the camera's
boom 3.80 m all through the alley (its full length); the tyre takes one push and swings 20 degrees (the cap), then settles;
from the east lane 272 of 272 west renderers (lane, alley and west yards) are culled, from the east garden none, from the
west lane's bend 283 of 283 east renderers; the backyards spawn 351 instances (378 renderers, statically batched), 32 of
them the backyards' own models; the 19 models weigh 43,217 triangles each once.

Frames (looked at in the game's light; copies in `docs/evidence/living-street/backyards/`):

| Frame | What it shows |
|---|---|
| `ci_124_alley_from_lane.jpg` | from the west lane behind Pip: the alley between the saltbox (yellow door, paper cat) and the cedar house, its planters, the festoons of paper lanterns, the garden arch at its end; the skeleton child and her uncle walking by |
| `ci_124b_alley_inside.jpg` | half way down: flagstones, planters with pumpkins and felt flowers, the festoons and the arch's lantern overhead, the yards beyond (boom 3.80 m) |
| `ci_125_backyards_overview.jpg` | over Pip's house: the yards behind it, the swing tree, the washing lines, the patch, the shed, the boundary fence and the garden lanterns |
| `ci_125b_backyards_west.jpg` | over the west yards: the north fence's caps, the patch with its lit jacks, the shed, the first washing line, Pip's house beyond |
| `ci_126_pip_on_fence.jpg` | Pip on the north fence's cap behind the heart's hedge, the shed ahead, the heart and the owl house's street to the left |
| `ci_126b_pip_on_post.jpg` | Pip on a washing-line post's top board, the fort, the patch and the boundary fence |
| `ci_127_tyre_swing.jpg` | the tyre swung away beside Pip after she ran into it; her back door, the moving day's washing, a yard gate |
| `ci_127b_pip_backyard.jpg` | Pip's backyard from its south end: her lit back door and lamp, the box fort, the curtains, rug and quilt on the line, the tyre swing; the moon and the street's roofs beyond |
| `ci_128_culling_east_looks_west.jpg` | the culling check from the east lane at the garden gate: the yards behind the heart drawn, the west lane, the alley and the west yards culled (60 m away, behind Pip's house) |
| `ci_128b_culling_yards_look_west.jpg` | from the east garden: nothing culled, the yards along the strip to Pip's house |
| `ci_123_culling_west_looks_east.jpg` | the west lane's frame 123, now from the bend: the east lane culled, the heart drawn |

What the game's light shows: the yards are darker than in Blender away from the lanterns, but the caps, the stepping stones,
the lanterns, the lit jacks and Pip's back door carry them; nothing is brighter than the street's lamps.

## 7. Weak points and what is left

- The strip is smaller than the design's numbers (the sky dome); the Green (x 46…64) needs the dome question answered.
- The yards are dark at night away from the lanterns; there is no real-time light (lanterns glow only).
- The house backs are plain (seen close now from the yards): the saltbox's, the cedar's and the Abbotts' backs have few or
  no windows.
- The tyre has no collider: Pip runs through its ring as it swings away.
- No device frame time was measured for the yards.
