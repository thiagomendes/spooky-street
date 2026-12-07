# Progression art: the season's street art kit (P3)

Branch `feature/progression-art` (from `main`, 2026-12-07). Plan: `docs/progression-plan.md` (P3, §3.3, §3.4, §7);
finds: `docs/progression-finds.md`; decisions D38-D41, D43, D44. Standards: `docs/art-bible.md`,
`docs/graphics-agent-standards.md`. This package makes the art only; the world package (P4) spawns and drives it from
the contracts `Core/World/SeasonArt.cs` and `Core/World/LensSpotsArt.cs`.

## Resumo para o dono

**O que a criança vai ver:** depois do carimbo do caso 1, um pacotinho de papel pardo no capacho da Pip, com um adesivo
de estrela amarela de feltro e uma fita laranja com laço; aberto, a tampa fica no capacho, a lupa da June aparece
deitada num papel de seda roxo, e a fita fica amarrada no corrimão da varanda. Lá na janela redonda, a June acena (só o
braço balança). A lupa é de brinquedo: aro dourado, vidro claro, cabo roxo com duas listras laranja; a Pip segura na mão
esquerda (o baldinho continua na direita). "Olhar de perto": a Pip tira a lupa, se curva, espia pelo vidro, inclina a
cabeça para um lado e para o outro, e volta a ficar de pé. De perto, a lente emoldura oito achados pequeninos:
formiguinhas carregando uma bala listrada, um caracol dormindo enrolado numa pedra, uma gota numa folha curvada, uma
corujinha entalhada numa tábua velha, uma joaninha numa folha caída, uma abelhinha dormindo numa flor lilás, três
cogumelinhos no musgo e um sapinho embaixo do degrau do galpão (que pisca). Da distância normal de jogo os achados quase
não aparecem: ficam calmos até a criança chegar perto. O varal da temporada continua noite após noite ao longo da cerca
viva do sul, um trecho de quatro lanternas (uma grande) por noite, pendurado em ganchos de tinta com lacinhos laranja.

**Pontos fracos:** a pose de espiar é funda (ela dobra bem os joelhos) e, vista de trás pela câmera do jogo, a lupa fica
escondida pelo corpo; o close de cada achado é o que mostra a lupa. O pacote é pequeno visto do caminho. Num Replay do
caso 1, o pacote e a fita do corrimão aparecem nos enquadramentos do banco e da janela (decisão do pacote do mundo).

## 1. Pieces, sheets and scores

All renders re-import the exported FBX with the committed atlases (headless Blender 4.0.2, Eevee, `season_review.py`), in
the lane review's night light, among the committed street; gameplay tiles use the play camera (3.8 m behind Pip, FOV 50,
phone frame 1278 x 590). Sheets in `docs/evidence/progression-art/` (`season_sheet.py`):

| Sheet | What it shows |
|---|---|
| `finds_close.jpg` | the eight close shots, each framed by the close-shot magnifier with its small warm light |
| `finds_play.jpg` | the play camera a step from each find, with it and without it (calm at play distance) |
| `finds_context.jpg` | each find's place from high up (a magenta marker on the spot) |
| `props.jpg` | the parcel on the doormat from the path, closed and opened close up, the ribbon on the rail, June's wave, the magnifier in Pip's hand |
| `string_run.jpg` | the seven later segments from the heart's south (play camera), from the heart, a close look, and case 01's bench shot with none of them in it |
| `look_closer.jpg` | LookCloser frames 0, 18, 34, 48, 66, 84 from her left, the play camera and the hand at frame 48 |

| Piece | Model (atlas) | Tris | Score |
|---|---|---|---|
| Held magnifier (on `Hand_L`) | `PipMagnifier` (SeasonProps) | 966 | 4 close; at play distance a gold glint in her hand |
| Close-shot magnifier | `MagnifierLens` (SeasonProps) | 856 | 4 |
| June's parcel (closed, opened, lid off, magnifier in tissue) | `StarParcel` (SeasonProps) | 1,958 | 4 close, 3 from the path (small) |
| Ribbon on the porch rail | `ParcelRailRibbon` (SeasonProps) | 158 | 4 |
| String segment (4 lanterns, crook stakes) | `LanternSegment` (SeasonProps) | 3,919 | 4 |
| June waving at the round window | `JuneWindowWave` (SeasonProps) | 80 | 4 in the zoomed shot |
| Ants carrying a sweet | `LensFindAnts` (LensFinds) | 2,692 | 4 |
| Snail asleep | `LensFindSnail` | 1,378 | 4 |
| Raindrop in a leaf cup | `LensFindLeafCup` | 682 | 3: the drop reads, the cup is a little flat |
| Carved owl | `LensFindOwlCrest` | 213 | 4 |
| Ladybird on a leaf | `LensFindLadybird` | 674 | 4 |
| Bumblebee asleep in a flower | `LensFindBee` | 1,562 | 4 |
| Mushrooms in moss | `LensFindMushrooms` | 939 | 4 |
| Frog under the shed step | `LensFindFrog` | 1,206 | 4 |
| LookCloser (Pip) | take in `Pip.fbx` | 84 frames | 4 from the side; 3 from behind (the glass is hidden by her body) |

Two 1024 atlases (`SeasonProps_*`, `LensFinds_*`: BaseColor, Normal, Emission), `Resources/Models/Season/`. Props total
7,937 triangles; the eight finds 9,346 (each is seen alone, in its close shot). Glows: only the segment's four lantern
papers (`PaperLanternString1..4_Glow`, `PaperLantern` level 0.9); nothing on a find is lit.

Motifs (D26, D44, §3.4): no star, silver glitter, pointy boot, hat, bell, moon, fox, moth or kite on any find; the owl
crest is case 01's own owl and deliberately not `env_lib.crest` (which carries stars). The parcel's star sticker is
June's thank-you, asked for by the plan; the magnifier's rim is warm brass, never silver.

## 2. What the world package (P4) must know

Unity frame: models face -Z, Y up, metres, scale 1; placements are proposals the tests hold to the rules below.

- **Magnifier in hand.** `PipMagnifier` is authored in Pip's model space on her bind pose: attach it to
  `SeasonArt.MagnifierSocket` (`Hand_L`) exactly as `PipCostume.AttachPiece` attaches the pail and hat. Show it only
  between `LookCloserShow` and `LookCloserHide` (her fingers are closed round the handle in between); a small scale pop
  hides the cut.
- **LookCloser.** `PipClips.LookCloser` (index 20 of `PipClips.All`), 84 frames, once, Idle frame 0 to Idle frame 0.
  Stand Pip `LookCloserSpotAhead` (0.62 m) from the find, facing it (`LensSpotArt.Stand`); she peers between
  `LookCloserPeerFrom` and `LookCloserPeerTo`: cut to the close shot there. The glass is at `LookCloserLens*` (in her
  frame). It looks; it never nods, points or concludes (D26).
- **Close shot.** `LensSpotArt.CloseEye` / `CloseLookAt` / `CloseFov`; `MagnifierLens` in front of the camera at
  `SeasonArt.LensDistance(fov)` (or scaled by k at k times that distance, with the camera's near clip in front of it),
  and a small warm point light (`CloseLightColor`) `CloseLightRaise` above the camera and `CloseLightAhead` of the way to
  the target: the night alone leaves a 4 cm find too dark. Moving parts: `Ant1..6`, `Ladybird`, `FrogEyesOpen` /
  `FrogEyesShut` (a blink).
- **Finds' places.** `LensSpotsArt.All` (Unity x, y, z, yaw): 1.5 m from every case 01 Use target and walker route,
  1.5 m outside every hint area, out of case 01's held shots at 4:3 and 19.5:9 (Core test `SeasonArtTests`). The owl
  crest is flat on the west face of the owl booth's porch base, facing west: the base hides it from every case 01 shot
  (its eye is east of that face). Reachability by walk and tap jump is P4's to prove.
- **Parcel.** `StarParcel` at `Parcel*` on the doormat; closed: `ParcelLid` and `ParcelRibbon` on, `ParcelLidOff` off;
  opened: the reverse, then hide `ParcelMagnifier` once Pip holds the magnifier. `ParcelRailRibbon` at `RailRibbon*`.
  **D43 flag:** both are inside case 01's bench and window-view frames (`SeasonArt.ParcelInCaseOneShots`, checked by a
  Core test). A first play never shows them there (they come after the stamp); a Replay of case 01 would, unless its
  shots hide them.
- **String.** `SegmentPlacement(night)` for nights 2..8: from x -7.6 westward along the heart's south hedge, z -16.75,
  yaw 180. Show `SegmentNearStake` only on night 2's; hide a lantern no question owns, hide a glow for an unlit lantern.
  Pip's house has no front fence and her rails and path lie in the bench shot (D43), so the run takes the hedge; the eave
  fallback is too short (about 3.4 m clear). All seven segments, cord and lanterns, are out of every case 01 shot (Core
  test).
- **June's wave.** `JuneWindowWave` in `WindowLampCard`'s place (never both): rock `WaveArm` about the window's normal
  through its pivot, 0 to +`WaveSwingDegrees` toward the pane's middle, `WaveBeats` beats of `WaveBeatSeconds`. A card,
  not a clip: June's model has no window pose and a card reads at that distance.

## 3. Decisions

- The held magnifier rides `Hand_L` as a costume piece (bind-pose model space), so no Pip mesh or skin changes.
- LookCloser aims the glass at a fixed ground spot 0.62 m ahead: one clip for every find, raised ones included (the
  close shot carries the find; the clip carries the gesture).
- June's wave is a card in the lamp card's language with one moving part, not a new June clip.
- The close-shot magnifier is a separate model (4x, no glass, a glint) so it frames the find without hiding it.
- The string runs along the south hedge (see §2): the plan's front fence does not exist.

## 4. How it was made and proved

- Scripts (new only): `tools/blender/env/season.py`, `lens_finds.py`, `env_export_season.py`, `season_review.py`,
  `season_sheet.py`; `tools/blender/export/season_anims.py`, `season_takes.py`.
- Export: `blender -b -t 2 --python tools/blender/env/env_export_season.py --` (both atlases, `season_manifest.json`).
- LookCloser: `season_takes.py -- --fresh DIR --into DIR` rebuilt Pip's skeleton, keyed every shipped clip and
  LookCloser, and copied only the new take into the committed `Pip.fbx`. `pip_fbx_diff.py` of `main`'s `Pip.fbx`
  against the committed one: meshes, UVs and skin weights identical, 34 bones identical, every shipped clip's curves
  identical (max diff 0), LookCloser new. Joint ranges all inside `case01_anims.ARM_LIMITS`; the lens misses its target
  by at most 2 mm while she peers.
- No existing model changed: only `Pip.fbx` gained a take; everything else is new under `Models/Season/`.
- Tests: Core `SeasonArtTests` (spots' clearances and D43, segments' D43, the parcel flag, LookCloser markers),
  `PipAnimationTests` (LookCloser at index 20); EditMode `SeasonArtImportTests` (props, atlases, magnifier in the fist
  on the bind pose, lens, parcel states, rail ribbon, segment, wave inside the pane, finds) and `SeasonPoseImportTests`
  (the take, Idle at both ends, the glass where the contract says while she peers); Visual `SeasonArtCaptureTests`
  (frames 160..160n).
