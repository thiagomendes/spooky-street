# Living street: Pip's family house behind her arrival porch

Branch `feature/pip-house` (from `main`). Request: the owner, playing on the iPhone (2026-11-28): "a Pip inicia um
jogo numa varanda sem casa... tá estranho isso" (`docs/living-street.md`, "Pip's house", formerly "Known gap").
Rules: `docs/art-bible.md`, `docs/graphics-agent-standards.md`, `docs/living-street.md` §3.4 rule 6 (reserved looks)
and §8 (iPhone budget), the lane houses' budget (`docs/living-street-houses-art.md`).

## Resumo para o dono

**O que a criança vê:** a varanda da Pip agora é a varanda da casa dela. Atrás dela está a casa nova da família: um
chalé de tábuas vermelho-barro, com um telhadão de duas águas, acabamento creme, porta e venezianas verdes, luz quente
em todas as janelas da frente e, dentro delas, as caixas da mudança empilhadas (ainda sem cortina): numa janela tem
uma caixa aberta com o abajur saindo, na outra um tapete enrolado e um vasinho em cima das caixas. A varanda continua
até a porta, com o mesmo corrimão, e a parte de trás ganhou um telhadinho com uma barra listrada laranja e roxa. Ao
lado da porta tem uma lanterna acesa, uma abóbora iluminada e uma pilha de caixas desmontadas amarradas com barbante.
Dos dois lados da varanda há um canteiro com abóboras e flores de feltro, fechando o espaço até a cerca viva.

**O que não muda:** a varanda, os degraus, a tigela de doces, o gancho da lanterna, as caixas, o baú e o lugar onde a
Pip entrega doces às crianças ficam exatamente onde estavam. A primeira imagem do jogo (a câmera atrás da Pip olhando a
rua e a casa da coruja) é a mesma: a casa fica atrás da câmera. Não há janela redonda nem luz no sótão (a casa nem
tem janela de sótão); a janela redonda da casa da coruja continua a luz mais forte da rua.

## What is ready

| Piece | Where |
|---|---|
| The house: `PipHouse.fbx` (an empty root, `PipHouse_LOD0`, `PipHouse_LOD1`, `RoomCard_Glow`, `Face_Glow`) and its own atlas `PipHouse_BaseColor.png` (2048), `_Normal.png` (1024), `_Emission.png` (512) | `Assets/SpookyStreet/Content/Resources/Models/Environment/` |
| Builder, export, review, sheet | `tools/blender/env/pip_house.py`, `env_export_pip_house.py` (manifest `pip_house_manifest.json`), `pip_house_review.py`, `pip_house_sheet.py` |
| The contract | `Assets/SpookyStreet/Core/World/PipHouseArt.cs` (names, placement, measures, `Contains` for camera checks) |
| In the game | `EnvironmentLayout.PipHome` (one placement at (0, 0, -21.8), yaw 180), spawned by `EnvironmentDressing` with its `CollisionRules` recipe; `GreyboxBuilder.UsePipHouse` adds the deck's safe footing `ArrivalPorchBack` and opens the greybox south hedge line where the house is; `ModelImportRules` builds its LOD group as for the lane's houses |

What a child sees (looking from the street): the shipped porch in front, its deck and rails continued 3.3 m back to a
witch-green front door with four lit panes and a paper jack-o'-lantern taped on, a shallow porch roof on two posts with
an orange-and-plum striped scalloped valance, two big lit front windows full of moving boxes, flower boxes under them,
the clay-red cottage under a big slate-violet roof with a brick chimney, a planted bed with pumpkins and felt flowers
either side of the porch meeting the boundary hedges.

## Decisions

- **Where the house stands.** The play camera behind Pip at the start sits at z -17.2 (`C01Cutscenes.PorchPlayView`),
  2.2 m behind the porch's back edge, and the opening's crane shot starts at z -21.5, 7.4 m up. A house wall at the
  porch's back edge would have put the play camera inside the house (the boom would have shrunk to 1.6 m and changed
  the opening's picture). So the front wall stands at z -18.3, just outside the block's south boundary wall (z -18),
  and the house brings the porch's back half: the kit's boards and rails continued to the door. Pip walks to her door
  and stops at it (the boundary wall is 0.3 m in front of the door).
- **One storey under a 40 degree roof** (ridge 6.5 m), so the opening's crane shot passes at least 1.1 m over the
  shingles and never shows the roof, and the chimney stands at x -3, away from its path.
- **The porch roof** covers only the porch's back 1.8 m, its front edge 0.7 m ahead of the play camera: its valance is
  33 degrees above the camera, above the picture's top (25 + 4 degrees), and its posts are 70 degrees to the side. The
  opening's and the street-remembers' last beats ("porch") started at (0.9, 3.1, -18.8), now inside the house; they
  start at `C01Cutscenes.PorchSettleFrom` (0.9, 2.4, -15.8) and drift back under the valance into the same play camera.
  The seed's "back" beat starts at (0.6, 2.35, -16.2) instead of (0.6, 2.5, -17.8). Nothing else in the cutscenes moved.
- **The south hedge's middle module** (x -3..3) is left out; the deck, the rails and the planted beds close that span,
  the boundary wall stays behind them. Paper bat 18 keeps its hedge at x -6.
- **Reserved looks:** side gables with only a louvred vent (a triangle of slats): no attic window of any kind, no round
  window, no owl, moon, star, bell or bat motif, no silver or lavender. Lit parts: windows, door panes and the door
  lantern on `RoomCard_Glow` (1.2; the lantern shares the windows' draw call), the jack-o'-lantern on `Face_Glow` (1.8),
  all under the attic window's 4.
- **Budget (§8, the lane houses):** LOD0 18,027 triangles (Nana Pearl's 17,944, the Abbotts' 18,342; budget 20,000),
  LOD1 3,461, lit parts 414. Texels: walls and porch 70 px/m, roof 39, LOD1 11 (lane houses 72-81 / 40-45 / 12-13).
  One 2048 colour, 1024 normal, 512 emission (about 2.5 MB on the phone, as one lane house). Three draw calls (the
  mesh, the lit rooms, the jack's face). No new light. The back roof slope uses the far mesh's broad shingle tabs (seen
  only from above and far). The house's meshes are not readable, so it is not statically batched (as the lane houses).
- **The door is part of the house** (closed). Phase 2's "Pip's own door" can split it into a hinged leaf later.

## Review (Blender, from the exported FBX and the committed atlas)

Night light as `lane_review.py` (the trilight ambient and the moon of `Atmosphere.cs`, glow at `GlowLevels`) plus the
arrival street lamp's warm light; the shipped porch kit, crate, candy bowl, hook, trunk, path props and hedges at their
`EnvironmentLayout` placements; Pip on her spawn.

| Sheet | What it shows |
|---|---|
| `docs/evidence/living-street/pip-house/pip_house_review.jpg` | the porch from the street, the play camera turned round on the porch, from the east lawn, the greyscale, from the owl house's gate, the door, a moving-boxes window, the porch roof under the eave |
| `docs/evidence/living-street/pip-house/pip_house_opening.jpg` | the play camera at the start and the opening's crane and "new kid" shots (the house stays out of them), the back, LOD0 beside LOD1 at 22 m |

What the looks changed:

1. First pass (a hood over the door only): the porch read as a long jetty running to a small house from the side. A
   shallow porch roof on two posts over the porch's back half now ties the porch to the house; the hood went, and the
   transom with it (the porch roof sits where it was), the front eave overhang shrank to 0.2 m so the porch roof tucks
   under it, and the front windows moved out to x ±2.75, clear of the porch roof's ends.
2. A dark line showed across the deck where the kit's boards end and the house's begin; a darker threshold board now
   marks the seam (a first bone-coloured one read as a bright stripe in the "new kid" shot).
3. The ties of the flattened boxes poked out like sticks; they are one turn of string with a bow now.
4. Triangles: 20,058 in the first export; the back slope's broad tabs and fewer felt flowers brought LOD0 to 18,027.

## Tests

- Core (`PipHouseArtTests`, 6): the house continues the kit deck and rails to the door and faces the plaza; the south
  hedge opens only where the house closes it; no camera of the opening, the seed or the street-remembers passes
  through the house or its valance; the crane shot passes over the roof; the play camera behind Pip sees none of it and
  its boom never meets it; its lit parts stay under the attic window. `StreetLayoutTests` counts the house as closing
  the south edge's middle; `CollisionRulesTests` lists it as solid.
- Import (`PipHouseArtImportTests`, 4): import settings, the LOD group and triangle budget, the bounds (on the ground,
  deck front at the kit deck's back edge, no lit window above the eave), its own atlas.
- PlayMode (`PipHouseTests`, 3): placement, facing, LOD group, colliders, the safe deck footing, the hedge line opened;
  Pip walks from her porch to her door and no further, the rails keep her on the deck, the bed and wall keep her in the
  block, no safe-ground return; the play camera keeps its full boom at the start.
- Visual (`PipHouseCaptureTests`): frames 117 to 117e (below).

## In the game's light

**CI run 46188935430, commit `045bc8e`: green** (static checks; EditMode 1030/1030 with `PipHouseArtTests` 6/6 and
`PipHouseArtImportTests` 4/4, PlayMode 183/183 with `PipHouseTests` 3/3, Visual 33/33 with `PipHouseCaptureTests`
1/1). Its frames 117 to 117e match the earlier run's frame for frame (same art and cameras); the same measures were
logged (Pip at her door at (-0.20, 0.63, -17.69), the play camera's boom 3.80 m in every frame).

Before it, **CI run 46182335891, commit `ca8552d`:** PlayMode 183/183 (`PipHouseTests` 3/3, and `CollisionTests`,
`EnvironmentDressingTests`, `CutscenePlayTests`, `KeepsakePlayTests`, `LivingStreetPlayTests` unchanged and green),
Visual 33/33, EditMode 1029/1030: `PipHouseArtImportTests.FitsBehindThePorchOnTheGround` expected the back eave within
3.97 m of the model's centre and measured 3.99 m (the back slope's shingle skirt past the fascia; nothing stands
behind the house). The expectation was wrong, not the model: it now allows the skirt (0.2 m past the overhang).
Measured in that run: Pip walked from her porch to (-0.20, 0.63, -17.69), at her door on the deck; the play camera at
the start stood at (0.00, 2.19, -17.19) with its full 3.80 m boom.

Frames (copies in `docs/evidence/living-street/pip-house/`, all from that run):

| Frame | What it shows |
|---|---|
| `ci_117_pip_house_opening.jpg` | play starts behind Pip on her porch: the same picture as before (moon, maple, the owl house's round window the brightest point), nothing of the house in it |
| `ci_117b_pip_house_porch.jpg` | Pip on her porch facing her door: the kit porch with the crate, candy bowl, trunk and boxes, the deck and rails running on to the green door under the striped porch roof, both front windows lit with the moving boxes, the lantern, the jack-o'-lantern, the flattened boxes |
| `ci_117c_pip_house_street.jpg` | the porch from the street: the clay-red cottage behind the porch, its warm windows and door, the hedges either side |
| `ci_117d_pip_house_lawn.jpg` | from the lawn east of the path: the porch running to the door, the east side's lit window, the bed meeting the hedge |
| `ci_117e_pip_house_door.jpg` | at her front door under the porch roof |
| `ci_52_opening_town.jpg`, `ci_53_opening_boxes.jpg`, `ci_r_opening_porch.jpg` | the opening's crane shot, "new kid" shot and the settle into play: unchanged pictures, the house out of all three |
| `ci_97_living_street_porch.jpg` | a trick-or-treat group at Pip's steps: the porch now has its house behind it |

What the game's light shows: the house front is lit by the moon and reads a step darker than in Blender, its windows,
door panes, lantern and valance carry it; nothing on it is brighter than the street lamps, and the round attic window
stays the brightest point of the opening.

## Still weak

- The house's back and its far side are plain (seen only from above or far).
- No device frame time was measured for the house (three draw calls and 18k triangles near, like one lane house).
