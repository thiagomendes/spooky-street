# Case 01 poses: Pip, June and Aunt Kit in "The Lantern on Pip's Porch" (WP6)

Branch `feature/case01-lantern-poses` (from `main`, 2026-12-06). Plan: `docs/case01-lantern-build-plan.md` (WP6), case:
`docs/case01-lantern.md`, art: `docs/case01-lantern-art.md`. Standards: `docs/art-bible.md`,
`docs/graphics-agent-standards.md`. This package makes the clips only; the cutscenes (WP5) swap them in by name from
the contract `Core/World/Case01PoseArt.cs`.

## Resumo para o dono

**O que a criança vai ver:** a Pip encosta a bota ao lado da pegadinha pontuda, se inclina e olha de uma para a outra
(compara, não conclui); na mesa das lanternas ela apoia o baldinho, dobra um papel em sanfona, mostra o morceguinho de
papel ao lado do rosto e o deita na mesa; a June diz um "oi" tímido (mãos juntas, um tchauzinho baixo perto do ombro,
a ponta do pé riscando o chão); sentada perto da janela redonda ela segura o papel da estrela no colo com as duas
mãos, olha e o levanta até o rosto, e numa variação levanta os olhos para quem chegou; em pé, ela pendura o morcego de
papel num gancho alto (na ponta dos pés), junta as mãos e dá um pulinho de alegria; a tia Kit se ajoelha atrás da Pip,
mostra o distintivo bem alto, prende nas costas da capa, dá dois tapinhas, abre os braços e se levanta.

**Pontos fracos:** sentada, a ponta da capa da June se espalha pelo chão e afunda um pouco nele (como já acontece no
clipe sentado que ela já tinha); quando a June levanta a mão para pendurar a lanterna, a mão roça a capa por dois
quadros, como no descanso dela; na mesa, os braços da Pip mudam de posição depressa em alguns momentos (ao pegar o
papel e ao mostrar o morcego), rápido mas sem saltos; a lanterna de morcego fica grande perto das crianças.

## 1. Clips, sheets and checks

Every clip is in place at 30 fps, starts and ends on its rest frame (0 mm / 0 degrees on every bone against the rest
clip's frame 0, from the re-imported FBX) and keeps every joint inside the arm limits below. Sheets are renders of the
RE-IMPORTED merged FBX files with the committed textures and props, eight frames from the front, eight from the other
side (from behind for Pip, from the side for the badge), four at the gameplay camera, three hand close-ups, and the
last frame beside the rest frame: `docs/evidence/case01-lantern-poses/<Character>_<Clip>.jpg`.

| Clip (model) | Frames | Loops | Rest frame | What happens | Hand contacts | Lowest point |
|---|---|---|---|---|---|---|
| `Measure` (Pip) | 96 | no | Idle 0 | left boot set beside the print (still 26..68), lean, look boot/print/boot, back home | none | -4 mm (sole, flattening) |
| `FoldLantern` (Pip) | 132 | no | Idle 0 | pail stood on the table 18..112, accordion fold, bat lantern shown 88..104, laid down, pail back | none | -1 mm |
| `ShyHello` (June) | 72 | no | Idle 0 | hands folded, small low wave 28..48, toe scuff | only her resting hands on her cape, as at Idle (at most 50 L / 27 R pairs, the Idle frame's own count) | -5 mm (toe) |
| `StarPaper` (June) | 120 | yes | its own 0 | seated, paper in both hands on her knees, looked over, lifted to her face 62..108 | none | cape tip -11 cm (see §3) |
| `StarPaperLookUp` (June) | 75 | no | StarPaper 0 | seated, looks up from the paper and back | none | cape tip -11 cm |
| `HangLantern` (June) | 108 | no | Idle 0 | lantern shown 14, ring on the hook 54 (0.0 mm off), clasp, bounce | right hand at most the Idle count (27); left hand 64 and 55 pairs at frames 2..3 as it lifts off the cape (Idle: 50), then none until it settles back 105..108 | -5 mm |
| `PinBadge` (Kit) | 150 | no | Idle 0 | kneels behind Pip 42..102, badge shown high 50, pressed 76, pats 84 and 92, arms open, rises | none; never into Pip | -9 mm (skirt hem, toes) |

The check (`tools/blender/export/case01_pose_review.py`, every frame, `case01_pose_check.json` beside the sheets):
triangles of each hand that cross any other part of the body, costume, hair or hat; the lowest point of each
character; the pail against the table; Kit's fingertips against the badge spot (0.030 m: the badge is between them
and the cape); the lantern ring against the hook; start and end against the rest frame. Baseline, the same check on
the clips June already had: Idle frame 0 itself has 50 left-hand and 27 right-hand contact pairs (her hands rest on
her cape), Idle peaks at about 275 and Wave at about 446; the seated `KneeTap` puts her cape 8.4 cm under the floor.
Kit's shipped clips, Pip's Idle and HandTreat measure 0. The new clips are at or under the rest-frame count, except
two frames of `HangLantern` (64 and 55 left-hand pairs against 50) while her hand lifts off the cape; well under
Idle's own 275 and Wave's 446.

Regress sheets (`<Character>_existing_case01.jpg`): key frames of the clips each character already had, rendered from
the merged file: unchanged. `pip_fbx_diff.py` of the committed file against the merged one shows every shipped take's
curves and every mesh identical (§4).

### In the game

`Tests/Visual/Case01PoseCaptureTests.cs` holds each clip on a key frame in the game's light (frames 139..139i, a
stage of open lawn east of the path, clear of the street lamp). Looked at from CI: the boot beside the prints, the
fold and the bat held up at the lantern table (pail on the table), June's low wave, seated with the star paper and
lifting it, the ring at the hook, Aunt Kit kneeling with the badge up, then the badge on the back of Pip's cape as
Kit opens her arms (seen from Pip's left, a little behind: from the side the badge is edge-on, and from further behind
Kit's open left hand covers it at frames 100..108), all read as in the sheets, with nothing in front of them. CI: run
47701880376 on a74be0d green (EditMode 1270/1270, PlayMode 205/205, Visual 43/43, frames looked at); run 47690560143 on
41a12fa passed every suite but was cut by the job's 90-minute limit (the suite takes 80..90 minutes). The prints lie 22 mm up in that capture: the lawn mesh has no collider and its swells
rise up to 18 mm over the ground rays meet (in the game they are pressed into the bed's soil).

## 2. What the cutscenes (WP5) must know

Unity: Pip's clips are in `PipClips.All` (the mixer builds an input for each); June's and Kit's are loaded by
`NpcAvatar` with the rest. All five NPC clips return false from `CharacterClips.TurnsToAim` (each is staged in place).
`StarPaper` is a loop (`CharacterClips.IsLooping`); the rest play once. Points and markers are in
`Core/World/Case01PoseArt.cs`, in the character's frame (metres ahead, to its left, up; markers as clip fractions).

- **Measure.** Place Pip so the print spot is `MeasurePrintsForward/Left` from her root (the prints turned
  `MeasurePrintsYaw`); her left ankle is still at `MeasureAnkleForward/Left` from `MeasurePlanted` to `MeasureLifted`.
- **FoldLantern.** The lantern table's front edge `FoldTableEdgeForward` ahead (origin `FoldTableForward`, turned to face
  her). The pail is part of Pip's rig: its grip bone `Pail` stands at `FoldPailGrip*` from `FoldPailOn` to `FoldPailOff`
  (the clip keys it). Show the folded paper flat at `FoldPaper*`, then the `PaperLanternBat` on her `Fingers_L` from
  `FoldShow`, laid on the table at `FoldLaid*` from `FoldSetDown`.
- **June seated.** Her seat top `JuneSeatHeight` high, its centre `JuneSeatBehind` behind her root. Parent
  `JuneStarPaper` to `Hand_L` with the placement given at StarPaper frame 0 (`StarPaper*`, face tilted up toward her);
  it rides her hand through both seated clips. `StarPaper` shows the answer to "who": reveal only (D26).
- **HangLantern.** The ring hangs `HangRingDrop` under her `Fingers_R` from `HangShow`; at `HangRelease` it is on the
  hook at `HangHook*` and stays there.
- **PinBadge.** Kit `KitBehindPip` behind Pip and `KitRightOfPip` to Pip's right, facing the way Pip faces; Pip plays
  Idle. The badge rides Kit's `Hand_L` up to `PinAt`, then Pip's `Case01Art.BadgeMountBone`.

## 3. Decisions

- **Rest frame of the seated clips.** June has no seated rest loop that holds the paper, so `StarPaper` is itself the
  seated loop and its frame 0 is the rest of `StarPaperLookUp` (which starts and ends on it). `KneeTap` stays as it was.
- **Clip lists.** `PipClips` gains `Measure` and `FoldLantern` at the end of `All` (the shipped order stays, so the
  mixer inputs of the shipped clips keep their index); `CharacterClips` gains the five NPC names, the `Case01` list,
  `StarPaper` in `WitnessLooping`, and the five in `TurnsToAim`'s false list.
- **The star paper is held, not traced.** A finger tracing the star read as pointing at it and pushed the hand into her
  lap; both hands now hold the paper and lift it to her face. The star shows to the front at the lift.
- **Joint limits and seeds** (`case01_anims.ARM_LIMITS`, `seed_arm`) on every hand solve: shoulder forward -55..175,
  out -35..110, twist ±80, elbow 0..150, wrist pitch ±80, side ±50, twist ±110. Without them the solver found elbows
  past 200 degrees. `case01_takes.py` logs each clip's joint ranges after export (all in range).
- **June's cape** follows her upper arms (`cape_arm`); it is reduced while her hands are up (wave, hang) so the side
  panels do not open as wings, and the wave is made with the elbow low at her side (shy, not a greeting at a distance).
- **Hands come home without a pop.** Every key the pose sets on top of the rest (finger curl, thumb) fades back to
  the rest value before the last frame, so the clip ends on its rest frame without a jump and the resting hands are
  never pressed deeper into the cape than at rest.
- **No arm flips between frames.** Each hand fit in `ShyHello`, `HangLantern`, `PinBadge` and Pip's pail is
  warm-started from the frame before (the clip is keyed in frame order), and hand orientations turn through blended
  directions (`blend_dir`) instead of switching. Pip fetching her pail back (100..112) starts every frame from the
  arm that set it down at frame 18 (a fit warm-started from the hanging arm walked out to the joint limits, sideways,
  and missed the grip by 15 cm), and the cape hangs plumb at the lay key so her hand rises clear of it. Largest
  per-frame bone turn left: Pip's arms 30..56 degrees in short bursts of `FoldLantern` (taking the paper, showing
  the bat) and her right fingers 64 at frame 103 (the quick lift to the pail), continuous, no flips; Kit's left thumb
  57 at frame 28; June's left forearm 33 at 92 of `HangLantern`.
- **Kit's skirt and toes** follow the kneel (hips drop drives the skirt's scale; toes bend up on the floor).

## 4. How it was made and proved

- `tools/blender/export/case01_anims.py`: the clips as pose functions on the shipped rigs (Pip: `pip_anims`; June and
  Kit: `junekit_anims`), with the hand solver of `gesture_fit` under joint limits.
- `tools/blender/export/case01_takes.py <Pip|June|Kit> --fresh DIR --into DIR`: rebuilds each skeleton as its shipped
  exporter does, keys every shipped clip plus the new ones, then copies only the new takes into the committed FBX
  (`fbx_add_takes.py`). The committed meshes, skin, skeleton and shipped takes are byte-for-byte the same curves
  (`pip_fbx_diff.py`, committed vs merged: shipped takes identical, meshes identical).
- `tools/blender/export/case01_pose_review.py OUT --chars DIR [--regress]`: the sheets and the check.
- Unity: `Tests/EditMode/Core/Case01PoseArtTests.cs` (the contract agrees with the clip lists),
  `Tests/EditMode/Project/Case01PoseImportTests.cs` (each take is in its FBX with the contract's length and loop flag,
  the shipped takes are kept, first and last frames equal the rest frame, the planted boot, the pail on the table, the
  ring at the hook and Kit's hand at the badge where the contract says, and her hands never reach into Pip),
  `Tests/Visual/Case01PoseCaptureTests.cs` (frames 139..139i in the game's light).
