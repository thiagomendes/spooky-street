# Case 01 art: the new objects of "The Lantern on Pip's Porch" (WP2)

Branch `feature/case01-lantern-art` (from `main`, 2026-12-06). Plan: `docs/case01-lantern-build-plan.md` (WP2), case:
`docs/case01-lantern.md`. Standards: `docs/art-bible.md`, `docs/graphics-agent-standards.md`. This package makes the art
only; the world wiring (WP4) spawns and drives it from the contract `Core/World/Case01Art.cs`.

## Resumo para o dono

**O que a criança vai ver:** a lanterna-estrela da June (papel azul-noite com purpurina prateada, uma estrela laranja no
meio, um brilho quente e calmo, que gira devagar no gancho da varanda); o papelzinho laranja caído (a pista falsa); na
mesa das lanternas, retalhos de papel azul com estrelas recortadas, um saleiro de purpurina e um rastro de brilho; o
portão de madeira verde do corredor ao lado da casa da Pip, com a tranca abaixada ou levantada e a folha fechada ou
aberta, entre duas moitas; o canteiro de abóboras com terra fofa, três pegadinhas pequenas e pontudas e a pegada da
bota da Pip ao lado para comparar; o varal de cinco lanternas de papel na frente do telhado da varanda (apagadas e
acesas, a do meio maior, com um morceguinho); o distintivo de feltro de detetive nas costas da capa da Pip (uma estrela
agora, as outras depois); o papel azul da June com o buraco da estrela recortada; o desenho antigo de criança com o
brasão da coruja; e, na janela redonda da casa da coruja, um abajur que pisca e o chapéu pontudo da June que se abaixa.

**Pontos fracos:** o corredor e as pegadas ficam escuros só com a luz da lua (o jogo precisa de uma luzinha ali); o
distintivo é pequeno visto de trás no jogo, lê bem de perto; o varal visto da rua são pontinhos de luz sobre a varanda.

## 1. Pieces, sheets and scores

All renders are re-imports of the exported FBX with the committed atlases (headless Blender 4.0.2, Eevee), in the
heart's night light. The gameplay tiles use the play camera (3.8 m behind Pip, FOV 50, phone 844x390). Overview:
`docs/evidence/case01-lantern-art/case01_review.png` (half size); full-size tiles beside it.

| Piece | Model (atlas) | Tris | Review tiles (`docs/evidence/case01-lantern-art/`) | Score |
|---|---|---|---|---|
| Star lantern | `StarLantern` (Props) | 564 | `case01_review_porch_play.png`, `_house_street.png`, `_star_trio.png` | 4 |
| Orange scrap (decoy) | `OrangeScrap` (Props) | 326 | `_props.png` | 4 |
| Star offcuts, glitter, shaker | `LanternTableStarScraps` (Props) | 579 | `_table_phone.png`, `_table_close.png` | 4 |
| Lantern string (5, unlit / lit) | `LanternString` (Props) | 4,348 | `_string_pair.png`, `_house_street.png` | 4 close, 3 from the street |
| Detective badge | `DetectiveBadge` (Props) | 972 | `_badge_play.png`, `_badge_close.png`, `_props.png` | 4 close, 3 at play distance |
| June's star paper | `JuneStarPaper` (Props) | 181 | `_props.png` | 4 |
| Old drawing with the owl crest | `JuneOldDrawing` (Props) | 240 | `_props.png` | 4 |
| Window lamp card | `WindowLampCard` (Props) | 63 | `_window_tele.png`, `_window_close.png` | 4 in a close shot, tiny at 1x |
| Side gate (shut / open, latch down / up) | `SideGate` (Yard) | 1,265 | `_gate_phone.png`, `_gate_states.png`, `_passage.png` | 4 |
| Hedge module | `SidePassageHedge` (Yard) | 2,251 | `_gate_phone.png`, `_passage.png` | 4 |
| Pumpkin bed | `PumpkinBed` (Yard) | 1,899 | `_passage.png`, `_measure.png`; CI frame `134d` | 4 in the game's light, dark in the Blender moon |
| Pointy prints | `PointyPrints` (Yard) | 414 | `_measure.png`; CI frame `134d` | 4 close; at play distance noticed as three pale specks, not readable: the shape needs the Measure close-up |
| Pip's boot print | `PipBootPrint` (Yard) | 218 | `_measure.png`, `_props.png` | 4 |

Greyscale tiles in the overview (porch, gate and passage) check that the star, the gate and the bed read by value,
not only by hue.
Two 1024 atlases (`Case01Props_*`, `Case01Yard_*`: BaseColor, Normal, Emission). Total 13,320 triangles; the side
passage with its two hedge modules is 8,298, the porch with the star and the string 4,912.

**Glows.** Every lit part is a `_Glow` child read by `GlowLevels.IntensityFor`: the star and the string lanterns at
`PaperLantern` (0.9), the drawing at `CrestSign` (0.6), the window lamp at `PaperLantern`; all under the bloom
threshold (Core test `EveryLitPartGlowsUnderTheBloomThreshold`).

## 2. What the world wiring (WP4) must know

Unity frame: models face -Z, Y up, metres, scale 1. Positions marked "proposed" are where the review placed them and
tested them; WP4 owns the final placement.

- **Star lantern.** Origin at the top of its hang ring: hang it at `LanternArt.HookHang`. Its light centre is
  `StarDropToCentre` (0.245 m) below. Idle: a slow pendulum turn about Y of at most ±`StarSwayDegrees` (40), not a spin.
  Glow child `PaperLanternStar_Glow`.
- **Orange scrap.** Origin on the ground under its middle; lies flat.
- **Table scraps.** Same position and yaw as the shipped `LanternTable`, raised by `LanternArt.TableTopHeight`.
- **String.** Origin midway between the hooks at hook height; hooks at x ±2.1. Proposed (0, 2.86, -16.34), yaw 180:
  along the front of the porch roof, over the valance stripes. A Core test proves its lowest point stays above the top
  of `PorchPlayView`. Children `StringLantern1..5` (pivot at each hang point, may sway), lantern 3 the big one; each has
  a nested `PaperLanternString{n}_Glow`: active = lit, inactive = unlit. The FBX is exported all lit.
- **Badge.** Children `BadgeStar1`, `BadgeStar2`, `BadgeRibbon`, `BadgeStar3`, `BadgeRim` (one per step); case 01 shows
  `BadgeStar1` only. Disc, stitched lantern and pin are always on. Pin in Pip's Idle pose at height 0.80, 0.128 m
  behind her root, with Pip's yaw (front of the badge along her back), then parent to bone `Cape_M1` keeping the world
  placement. It sits on the cape's back: a ceremony shot must come from behind or the side.
- **June's papers.** Star paper 0.21x0.15, drawing 0.30x0.22; both lie flat (origin on the paper's centre). The drawing's
  face is `CrestSignDrawing_Glow` so it reads in a night close-up.
- **Window card.** Place at the owl house's round window: (HouseX, 4.3, HouseZ - 2), the house's yaw; it sits between
  the lit pane and the muntins. Flicker `PaperLanternWindowLamp_Glow` (at most the paper-lantern level). Child
  `WindowHat`: duck it by moving it down 0.36 along its up; it is then fully under the sill.
- **Gate.** Child `SideGateLeaf`, pivot on the hinge (x 0.488 in the model). Open = `rest * AngleAxis(-72, forward)` on
  the leaf: it swings into the yard (+Z), away from the street. Children of the leaf: `SideGateLatch` (down, shut) and
  `SideGateLatchUp` (lifted); show one. Proposed at (6, 0, -17.5) (the heart's south hedge line, `-HedgeLineZ`), yaw 180, replacing the
  heart's 6 m hedge module at x 3..9; one `SidePassageHedge` either side at `HedgeXs` (4.185 and 7.815).
- **The hedge line's collider.** The heart's south hedge line has its own collider box (`Hedge_SouthEast`, about
  1.2 m tall), separate from the `BoundaryHedgeLong` mesh being replaced. WP4 must open it at the gate (x 5.37..6.63)
  as well as remove the module's mesh, and give the new hedge modules and the gate posts their own colliders. The
  capture test grounds the gate and hedges on the lowest ray hit for this reason (the first two runs stood them on the
  box's top).
- **The east yard's north fence.** The shipped `North_EastYard` fence (BackyardsLayout, z -19.15, from x 5.3 east)
  closes the passage 1.65 m inside the gate, leaving a 0.3 m slot at the house wall. WP4 must open it at x 5.0..6.4
  (a gap, or a second gate) for Pip and June's route. The first CI run's prints shot proved it: the play camera
  collided with it and closed in on Pip's head.
- **Bed and prints.** Bed proposed past that fence at (5.6, 0, -20.35), yaw 90 (its level patch toward the house, the
  pumpkins on the yard side). Prints at (5.32, 0.045, -20.3), yaw 180, three steps along the model's +Z (toward the back
  yard); the boot print goes beside them on the same soil level (y 0.045 over the bed's origin). Prints are pressed
  geometry, no alpha. Frame `134d` is the play camera with Pip at (6.3, -21.3) facing north up the passage: the prints
  are on her left, clear of her figure.

## 3. Weak points

- **The prints at play distance.** In the game's light (frame `134d`) the trail is three pale specks of a few pixels
  beside the bed's pumpkins: a child can notice something there, but not read it as small pointy prints. The print
  floor was lifted once (pressed soil 0x8A7A86 to 0xA09298); more would shout. WP4's small warm light on the bed (the
  house's side window or a garden lantern) and the Measure close-up are needed, not optional. In the Blender moon
  (`_passage.png`) the bed is darker still.
- **The bed sits against the house wall** in the open east yard; Pip walks round it on the yard side. Nothing shipped
  stands there (the east divider starts at the house's back, z -25.3).
- **The badge at play distance** is a small dot on the cape (`_badge_play.png`); it reads in the close shot. Pip's
  cape already carries printed stars, so the badge's ring and lantern are what set it apart.
- **The orange scrap on the lawn** is half hidden by the grass shell (frame 134g): WP4 should lay it on the path or a
  bare patch, or lift it about 1 cm.
- **The window card at 1x** is a few pixels from the heart; it is meant for the case's telephoto shot.
- **The string from the street** reads as small lights over the valance; the bat on the big lantern needs the close shot.
- **June's modelled sole** (0.215 m) is longer than the pointy prints: the prints read as "small and pointy", not as
  her shoe. The case logic does not rely on matching her shoe.
- **The gate's open sign** (-72 about forward) follows the shipped keepsake wings' axis evidence; the import test
  `GateLeafSwingsIntoTheYardByTheDocumentedTurnWithBothLatchesOnIt` checks it in Unity.

## 4. Tests and pipeline

- Contract `Assets/SpookyStreet/Core/World/Case01Art.cs`; Core tests `Tests/EditMode/Core/Case01ArtTests.cs` (9).
- Import tests `Tests/EditMode/Project/Case01ArtImportTests.cs`: import settings, atlases, sizes measured on the FBX,
  nesting, the gate's swing, budgets.
- Capture tests `Tests/Visual/Case01ArtCaptureTests.cs`: frames `134_case01_porch`, `134b_case01_house`,
  `134c_case01_side_gate`, `134d_case01_prints`, `134e_case01_table`, `134f_case01_window`, `134g_case01_props`.
- Rebuild: `blender -b -t 2 --python tools/blender/env/env_export_case01.py` (writes the FBX, atlases and
  `tools/blender/env/case01_manifest.json`), then `blender -b -t 2 --python tools/blender/env/case01_review.py`. The
  drawing is painted with Pillow by `tools/blender/env/case01_paint.py` (system `python3`).

## 5. CI

- **Run 1** (commit `6c81757`, run 47634444598): green; Case01Art Core 9/9, import 9/9, capture 1/1. The star reads on
  Pip's hook from the porch and the path; the string stays out of the porch view and shows as small lights over the
  valance from the path; the round window shows the lamp and the hat; June's drawing, the star paper and the badge read
  on the path. Two faults in the capture test, not in the art: frame 134d's camera collided with the east yard's north
  fence and closed in on Pip's head, and the gate and both hedge modules stood about 1.2 m up, on the hedge line's
  collider box. The gate's open sign (-72 about forward) is confirmed by the import test.
- **Run 2** (commit `46fb223`, run 47644432811): green. Frame 134d shows Pip in the east yard with the bed against the
  house wall on her left; the trail is three pale specks. The gate and hedges still floated (same grounding).
- **Run 3** (commit `24f07f1`, run 47653145163): green; Core 9/9, import 9/9, capture 1/1. All seven frames looked at.
  134c: the gate stands open in the hedge line between the two new modules, on the ground, in line with the shipped
  hedges. 134b: the gate and modules sit in the hedge line east of the house. 134d: unchanged (the trail is three pale
  specks beside the bed). 134, 134e, 134f, 134g as in run 1. In 134g the orange scrap, lying on the lawn, shows only
  its edge: the lawn's grass shell covers its middle (it reads solid in the Blender sheet).

## 6. In the street (WP4 wiring, branch `feature/case01-lantern-artkit`)

`LanternSet.UseArtKit` is on: the case's own set builds all twelve pieces from the kit, one `ModelKit` per atlas
(`Case01Art.AtlasOf`). The yard pieces had been loaded with the props atlas, whose transparent texels hid the gate's leaf.
Placement: gate (6, 0, -17.5) yaw 180 and hedges on the ground under the hedge line; the star hangs by its ring from
Pip's hook (light at its centre, slow ±40° sway); the scrap 2 cm over the lawn; the bed at z -20.35 with a soil collider
Pip stands on and a warm light; the prints in its soil (yaw 180); the string over the porch valance with its lights at
the glow parts; the badge (first step only) on the cape bone `Cape_M1`, pinned on Pip's first Idle frame (pinned on her
bind pose it sank into the cape once Idle played).

WP6 poses wired (`Case01PoseArt`, staging in `Core/Case/Lantern/LanternPoseStaging.cs`): Measure (Pip stands from the
prints, her left boot planted 3.5 cm ahead of the print's heel, the boot print left after), June's ShyHello with her shy
line, and the ending: Pip's FoldLantern at the table, June's HangLantern at her own dormer window in the loft (the gable
round window is 6.75 m up, out of her reach), Aunt Kit's PinBadge kneeling behind Pip (a copy rides her hand to the
press, then the cape's badge shows). Settle, end and skip put every figure and prop back.

## 7. Polish pass (WP5, branch `feature/case01-lantern-polish`)

- Measure: the prints sit in the bed's pumpkin-free west half (`Case01Art.PrintsX/Z`), their toes toward the side gate
  (`PrintsYaw` 15, tested within 20° of the gate); Pip measures from the bed's north edge, both hands and her root west
  of the pumpkins and clear of the wall (tested).
- Captions: sound captions are dropped when Measure starts, and while a moment is held (a case shot, a cutscene, Measure)
  street sound captions wait (`CaptionStrip.MutesSounds`, `CaseDirector.MomentHeld`); held shots and cutscenes start
  clean.
- The ending has its own id `cs.c01.ending` (a lantern save's seen seed reads as the ending, `CutsceneProgressData`) and
  its own disc on the case page ("Watch: the badge"); "the street remembers" plays once on the first Continue after the
  stamp (the lane, children ringing Pip's bell, the bat lantern in June's own west window, Mr. Vale on the hour, Bea with a
  new paper lantern) and is offered on the case page once it has played.
- The reveal's loft beat: June on a plain stool at her lookout with the star paper on her knees (StarPaper), looking up
  from it (StarPaperLookUp). The paper exists only in that beat (D26) and is gone after it.
- The badge: held off the cape from the stamp until Aunt Kit's press (or until the night's cutscenes end without it);
  the ceremony opens on a close shot from Kit's right with the badge in her hand, then cuts behind Pip for the press. It
  is shown 1.4 times the art's size (`Case01Art.BadgeShownScale`, about 12.6 cm) so it reads from the play camera; the
  model is unchanged.
- June's window caption reads "A bat lantern for June's window." (her own small arched window, not the gable's round one).

Captures: `LanternCaseCaptureTests` 126..126g (star on the hook, gate open and shut, Measure, bed with prints, string
lit, badge on the cape) and `CutsceneCaptureTests` 72..74 (fold, June hanging, Kit pinning).

CI: run 47756017583 on `e52a77e`, green (EditMode 1307/1307, PlayMode 212/212, Visual 42/42; Case01ArtImportTests 9/9,
LanternArtKitPlayTests 5/5, Case01ArtCaptureTests 1/1). The log shows all 12 pieces as art, Pip's left boot 3.5 cm from
the boot print in Measure and the badge at (0, 0.80, -0.134) from Pip in Idle. Frames looked at: 126 (star on the hook),
126b/126c (gate open and shut), 126d (Measure), 126e (bed with prints and boot print), 126f (string lit), 126g (badge on
the cape), 72/72b (fold), 73/73b (June hangs the bat lantern in her window), 74/74b/71 (Aunt Kit pins the badge).

Captures: `LanternCaseCaptureTests` 126d (Measure, close), 126h (prints toward the gate), 126i (Measure from the play
camera, no leftover caption), 126j (badge at play distance), 126k/126l (bat lantern in June's window);
`CutsceneCaptureTests` 137/137b (loft, star paper, look up), 74/74c/74b/71 (badge held up, lowered, pressed, on the
cape), 135..135e ("the street remembers"), 136 (case page with the reveal, ending and street discs).

CI: run 47787119507 on `95f10a2`, green (Unity compile, EditMode, PlayMode, Visual). Frames looked at: all of the above.
Weak: Bea's cat lantern reads as held beside her shoulder rather than hanging below her hand; the loft is dim, so the
star on June's paper is small; no gestures were added to the lantern case's dialogue lines (the gesture table is keyed
to the old case's script and its tests).

## 8. Opening and June's lines (branch `feature/case01-lantern-opening`)

The opening now plays §9 as designed (about 30 s): dusk; the moving boxes; over Pip's shoulder a group walks along the
lane, stops to look at her dark porch and walks on (`opening.walk_past`); the round window; Bea waves; Pip carries a box
in under the empty hook (`opening.carry_in`); a page-turn, the same frame, and the star lantern is lit on the hook as she
comes back out (`opening.lantern`); a group at her steps rings the bell (`caption.doorbell`); the question
"Who hung the lantern?" (`notebook.q_who`) as the camera settles behind her. The star and its light are off from the
first frame (a rewatch too: the porch is shown as on her first evening) and appear only in the lantern beat; the staged
lantern holds until the intro hangs it by the facts, so it never blinks off at the hand-over, skip included. Continue on
the new-mystery card now plays the opening (the retired save's seen set goes with the reset).

The ending adds June's two lines: after she hangs the bat lantern she turns round in the loft and says `june.thanks`
(ShyHello); before the crest, on her stool she lifts her old drawing (`JuneOldDrawing`, the StarPaper hold) and looks up
on `june.seed`. The drawing exists only in its beat.

| Frame | What it shows |
|---|---|
| `150`, `150b`, `150c` | the group passing, turned to the dark porch, walking on |
| `151`, `151b`, `151c` | Pip carrying in, at the door, the empty hook after she has gone in |
| `152`, `152b` | the star lantern lit on the hook; Pip back out under it |
| `153` | the group at her steps, the doorbell caption |
| `154` | the question over the play view |
| `155` | June turned from her window, waving, the bat lantern behind her |
| `156`, `156b` | June showing her old drawing; looking up as she asks |

CI: run 47844899784 on `15dadbd`, green. Frames looked at: all of the above (run 47826272694 before it failed two new
PlayMode asserts and showed the walk-past and thanks shots needed reframing).
Weak: the box Pip carries does not read from behind (it sits inside her cape at that angle); the star lantern is small in
the lantern shot (it reads, top right); the thanks shot crops the top of June's hat; the bell's group vanishes as play
starts.
