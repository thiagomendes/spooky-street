# Living street: the crowd costume kit (art for the Phase 1 slice)

Branch `feature/living-street-crowd-art`. Design: `docs/living-street.md` §7 (crowd kit), §3.4 and §6 (coherence
rules), §8 (iPhone budget), Phase 1 in §9; approved as D34. Standards: `docs/art-bible.md`,
`docs/graphics-agent-standards.md`.

This is the art of the costumed trick-or-treat children and their grown-ups who walk Lantern Lane on Halloween
night. It is made for the dev-jogo agent who wires the walkers next: everything it needs to load, merge, animate
and budget them is named below. Nothing in the game spawns them yet.

## What is ready

Two base bodies on Pip's skeleton (same bone names and axes, `char_export.human_bones`), each with its own bind
proportions, and 59 swappable parts on one shared atlas. Nine walkers are authored from them: six costume themes
on two bodies.

| Walker id | Body | What a child sees | Parts |
|---|---|---|---|
| `GhostKid` | child | a bone-white sheet ghost down to the wrists, painted eye holes, a plum running stitch on the scalloped hem, hands and a plum pail peeking out under it | `Body_Indigo`, `Hands_T2`, `Shoes_Orange`, `Ghost_Sheet`, `Pail_Plum` |
| `SkeletonKid` | child | ink suit with painted bones all round (front: ribs, sternum, pelvis; back: spine, shoulder blades, ribs, hip bones; ribs on the flanks; limb bones front, back and outer side), white skull face paint with dark sockets, an ink hood printed as a bone skull dome with an ink rim round the face, bone gloves | `Body_Skeleton`, `Hands_Bone`, `Shoes_Ink`, `Head_Skull`, `Skeleton_Hood`, `Pail_Indigo` |
| `CatKid` | child | black cat onesie (soft charcoal felt) with a bone belly patch and bone wrist cuffs, hood with felt ears, a candy-yellow ribbon collar tied in a big bow at the nape, whiskers and nose painted on, a swinging tail with a big bone tip, paper bag | `Body_Cat`, `Hands_Ink`, `Shoes_Plum`, `Head_Cat`, `Cat_Hood`, `Cat_Tail`, `Bag_Paper` |
| `RobotKid` | child | cardboard box robot: box body with a paper panel, three paint buttons, a grille, tape and two knobs; box helmet with a face window and an antenna | `Body_Purple`, `Hands_T5`, `Shoes_Candy`, `Head_Robot`, `Robot_Helmet`, `Robot_Box`, `Pail_Plum` |
| `CandyCornKid` | child | a felt candy-corn cone (bone, orange, candy yellow, stitched bands), two hair puffs, striped tights | `Body_Night`, `Hands_T3`, `Shoes_Green`, `Head_Corn`, `Hair_Puffs`, `CandyCorn_Tunic`, `Bag_Paper` |
| `QueenKid` | child | little paper-crown queen: purple felt dress with a candy trim, long auburn hair, freckles, a paper lantern | `Body_Plum`, `Hands_T1`, `Shoes_Plum`, `Head_Queen`, `Hair_Long`, `Crown_Paper`, `Queen_Dress`, `Lantern_Paper` |
| `KingGrownUp` | grown-up | paper-crown king: plum tunic with an orange belt and a bone "ermine" trim, bone sleeves, a short beard, a bone paper lantern | `Body_King`, `Hands_T4`, `Shoes_Ink`, `Head_King`, `Hair_Short`, `Crown_Paper`, `King_Tunic`, `Lantern_Paper` |
| `CatGrownUp` | grown-up | a mum in a purple knit jumper with a cat-ear headband, whiskers, a tail and a paper bag | `Body_CatMum`, `Hands_T2`, `Shoes_Orange`, `Head_CatMum`, `Hair_Bun`, `Cat_Ears`, `Cat_Tail`, `Bag_Paper` |
| `SkeletonGrownUp` | grown-up | a dad in the painted skeleton suit (bones front, back and sides, as the child's) with skull face paint, carrying the family's pail | `Body_Skeleton`, `Hands_T6`, `Shoes_Bone`, `Head_Skull`, `Hair_Crop`, `Pail_Indigo` |

Skin tones vary across six (`t1`…`t6`); every face has the cast's big friendly eyes (two glints), brows, a small
open smile and blush, painted on the atlas.

## Files (for the wiring)

`Assets/SpookyStreet/Content/Resources/Models/Characters/Crowd/`

| File | What |
|---|---|
| `CrowdChild.fbx` | child body (1.05 m, 4.5 heads): skeleton `CrowdChild_Rig`, clips, 37 parts and their `_Lo` copies |
| `CrowdAdult.fbx` | grown-up body (1.70 m, 6 heads): skeleton `CrowdAdult_Rig`, clips, 22 parts and their `_Lo` copies |
| `Crowd_BaseColor.png` | the shared atlas, 2048 |
| `Crowd_Normal.png` | felt and paper relief, 1024 (LOD0 detail only, per the budget) |
| `Crowd_Emission.png` | the paper lanterns' glow, 512 |

The contract in code is `Assets/SpookyStreet/Core/Crowd/CrowdKit.cs` (engine-free): `CrowdKit.Walkers` (the nine
recipes), `ChildParts` / `AdultParts` (every part with its slot), `MeshNames(recipe, lod)`, `CostumeBones`, `Clips`,
`WalkSpeed(model)`, the budget constants and `ReservedWords`. The same table is
`tools/blender/crowd/crowd_kit.py`; the import tests check that the two agree with the FBX files.

- **Import.** `ModelImportRules` treats the folder as characters (Generic rig, clips cleaned and looped) and, new,
  imports these two models **readable** (`IsCrowdPath`), because the parts are merged on the CPU at spawn.
- **Slots.** Body, Hands, Shoes, Head, Hair, HeadPiece, Costume, Tail, Prop: one part per slot at most. The ghost has
  no Head (its sheet is the head).
- **Merging into one draw call.** Instantiate the body's prefab once per walker, keep the recipe's meshes
  (`CrowdKit.MeshNames(recipe, 0)` for LOD0, `…, 1` for LOD1), and combine them into one `SkinnedMeshRenderer`.
  Every part of a body is skinned to the same skeleton with the same bind pose for every bone (an import test checks
  this), so the merge is a concatenation remapped onto one bone array; each part has one sub-mesh and one material.
  Disable or destroy the unused part renderers.
- **Material.** `new ModelKit(materials, CrowdKit.Folder) { FallbackAtlas = CrowdKit.Atlas }`: the bodies have no
  texture set of their own, so `MaterialFor` gives the Crowd atlas. Walkers carrying `Lantern_Paper` need the glow
  variant, `GlowMaterialFor(model, intensity)`: the emission map is black everywhere but the lantern paper, so the
  whole walker can use it. Keep the intensity at or under about 0.9 so the lanterns stay under the attic window's
  level (art bible §3; the CI frames used 0.9).
- **Facing.** As every character export, the models face -Z: turn the model by `NpcAvatar.ModelYawOffset`.
- **Clips** (names from `CharacterClips`): `Idle` (90 frames, loops), `Walk` (loops; child 24 frames, grown-up 41),
  `Wave` (45, one-shot, starts and ends on Idle frame 0), `Talk` (72, loops). All in place. Idle is Pip's idle and
  Walk is Pip's walk, made by the same pose maths (`pip_anims.idle`, `pip_anims.walk`) fitted to each skeleton.
  Pip's own clips cannot drive these bodies directly: the cast's Generic clips key every bone's position, so a
  different body would take Pip's bone lengths.
- **Walk speed.** Move a walker at `CrowdKit.WalkSpeed(model)` (child 1.167 m/s, grown-up 1.173 m/s), or scale the
  Walk clip's speed by actual / that, so the feet do not slide. The grown-up's slower cadence keeps a parent and a
  child side by side without hand-holding (§7).
- **Costume bones.** `Pail` (child of `Hand_R`): every prop hangs from it and stays plumb, as Pip's pail.
  `Blink` (child of `Head`): the lids wait inside the skull and the clips bring them out for two frames (Idle frame
  52, Talk frame 30); Walk and Wave have no blink. `Tail_1` / `Tail_2` (children of `Hips`) swing the tail in every
  clip; they move nothing on walkers without a tail.
- **Height for spacing and standees:** `CrowdKit.ChildHeight` 1.05 m, `AdultHeight` 1.70 m (top of the skull).

## Budget (living-street §8)

| Walker | LOD0 triangles (budget ≈ 7k) | LOD1 triangles (budget ≈ 2.5k) |
|---|---|---|
| GhostKid | 5,146 | 1,677 |
| SkeletonKid | 5,150 | 1,639 |
| CatKid | 5,620 | 1,807 |
| RobotKid | 5,375 | 1,721 |
| CandyCornKid | 5,960 | 1,932 |
| QueenKid | 6,474 | 2,114 |
| KingGrownUp | 6,791 | 2,225 |
| CatGrownUp | 5,767 | 1,856 |
| SkeletonGrownUp | 5,226 | 1,662 |

Where the triangles go (child): body 1,700, both hands about 700 (five fingers each, finished anatomy at LOD0),
both sneakers about 600 (sole, toe cap, heel counter, tongue, collar), head about 640 (with ears, nose and lids),
costume 300–1,500, prop 150–520. LOD1 keeps the same atlas and bones at 22–36 % of each part. Every vertex has at
most four bone influences.

| Texture | Size | Note |
|---|---|---|
| `Crowd_BaseColor.png` | 2048 | the whole kit: 59 parts of both bodies; faces at 2.4x the texel density of the rest |
| `Crowd_Normal.png` | 1024 | baked at 2048 and halved; LOD0 detail only |
| `Crowd_Emission.png` | 512 | black except the lantern paper |

Atlas memory on the phone (ASTC 6x6 colour, 5x5 normal, with mips): about 1.6 MB for the 2048 colour, 0.6 MB for
the 1024 normal and 0.03 MB for the 512 emission, shared by every walker. One draw call per merged walker. The
paper standees (§8, beyond 18 m) are not part of this kit: the review lineup at 12 m shows the LOD1 meshes.

## Rules held

- **Reserved looks (§3.4 rule 6, D26).** No silver or foil, no capes at all (the king wears a tunic), no bat,
  pumpkin, star witch, mummy or fortune teller, no future resident's theme, no owl, fox, moth, moon or bell motif.
  `CrowdKitTests.NoPartUsesAReservedLook` checks the part names. The brief's candidate "pumpkin" and "pirate" are
  reserved by §3.4 (Bea's costume and a future resident's theme), so they are not in the kit. Witches are left out
  of the slice too, though §7 allows a green or plum one: a pointed hat is June's silhouette at phone size. The
  first king lantern was a round orange ball and read as a pumpkin on the first review; lanterns are now tall,
  ribbed and bone or candy yellow.
- **Never a clue language (§3.4 rules 1–2).** Talk is a chat with the free hand turning in front of the chest; it
  points at nothing and looks only along the walker's own forward. The first Wave (Bea's, on these narrower
  shoulders) stood level and read as a point; it is now raised high over the shoulder.
- **Background, a step simpler than the cast.** The art bible's calmer families (haunted purple, plum, night
  violet, indigo, bone, ink) with orange, candy yellow and witch green as accents; painted faces instead of
  modelled eyes; no stitch geometry (stitches are painted). Pip keeps the saturated violet and the red-lined cape,
  and stays the only cape on the street, so a child finds her first in the gameplay frames.
- **Felt and paper.** Every surface is baked from the shared craft materials (`style/craft.py`: felt, knit,
  cardboard, paper), with the cast's tinted ambient occlusion; prints are painted where they belong in 3D from a
  baked rest-position map (`crowd_paint.py`).
- **Original and made by code.** `tools/blender/crowd/` (data `crowd_kit.py`, parts `crowd_build.py`, clips
  `crowd_anims.py`, painting `crowd_paint.py`, pipeline `crowd_export.py`, sheets `crowd_review.py`).

## Review (rendered from the re-imported FBX files and the committed textures)

`blender -b -t 2 --python tools/blender/crowd/crowd_review.py -- <out_dir>`

| Sheet | What it shows |
|---|---|
| `docs/evidence/living-street/crowd_lineup.jpg` | the nine walkers beside Pip at the gameplay camera (3.8 m, 50°, phone frame) from the front and from behind, its greyscale, the LOD1 meshes at 12 m; the close lineup front and back |
| `docs/evidence/living-street/walk_<Walker>.jpg` (nine) | eight Walk frames from the front three-quarter and eight in profile, four from behind, two at the gameplay camera crossing in front of Pip, Wave and Talk key frames, the face open and mid-blink, each clip's last frame beside Idle 0 |
| `docs/evidence/living-street/ci_93_crowd_street.jpg`, `ci_93b_crowd_lineup.jpg`, `ci_93c_crowd_lineup_back.jpg` | the CI capture frames in the game's light (below) |

What the iterations fixed, by looking:

1. All walkers were stacked on one spot in the first lineup: the imported takes key the rig object, so the review
   moves each walker through an empty above it.
2. Hands and shoes stood still while the legs walked: the part names contain `_Hands` / `_Shoes`, so the weight
   rule found the wrong prefix and weighted them to bones that do not exist. Now they follow the hands and feet.
3. The ghost's arms poked through the sheet as dark patches. The sheet is now a wide bell down to the wrists; the
   hands and the pail peek out under the hem, the classic sheet-ghost read.
4. The king's round orange lantern read as a pumpkin (reserved); see Rules held.
5. Wave read as a point; see Rules held.
6. The cat ears were too small to read at the gameplay camera; they are larger and more upright. The grown-up's
   tail was scaled with her height and looked huge; it is now only a little longer than the child's.
7. The blink lids came out darker than the face (the occlusion pass found them inside the skull); they skip it.

## In the game's light (CI run 46067820415, green, commit `3713e22`)

`CrowdArtCaptureTests` (Visual) poses every walker in the game scene, as the slice will show it (its recipe's
parts only, the shared atlas through `ModelKit`, the glow material for lantern carriers at 0.9, Walk or Idle
sampled), and captures three frames: `ci_93_crowd_street.jpg` (the gameplay camera behind Pip on the path, the
walkers crossing on the sidewalk), `ci_93b_crowd_lineup.jpg` (the nine with Pip in the middle, close) and
`ci_93c_crowd_lineup_back.jpg` (everyone turned to the house). In the same run `CrowdArtImportTests` (7) and
`CrowdKitTests` (6) passed.

What the frames show: the costumes read by silhouette at the gameplay camera (sheet ghost, painted skeleton, box
robot, candy-corn cone, crowns, the cats' tails); the crowd sits in the night's calm purples and inks under the
porch light, so the lit attic window stays the brightest thing and Pip, in the middle, is still the one the eye
finds; the paper lanterns glow warm and well under the window; nothing is magenta and no part is missing. In the
game's light the crowd is darker than in the Blender sheets (moonlight and porch light only), which is right for
background; the faces are small at the gameplay camera and read as skin and two eyes.

## Known limits

- Texel density is about half the cast's: felt fibre and the painted stitches are soft in the close views. At the
  gameplay camera the costumes read by silhouette and colour, which is the bar for background.
- Painted features cross a UV seam in a few places (the ghost's right eye hole, the skull paint's lower edge on the
  grown-up); at phone size the seam does not show, close up a faint line does.
- The ghost's free arm passes through the sheet in Talk and Wave (as an arm through a slit); in Walk and Idle the
  arms stay under it (measured: `crowd_clip_check.py`, below). In Wave the side of the sheet now lifts a little with
  the raised arm, as a real sheet does.
- The cat hood's ears are modest from straight in front at the gameplay camera; the tail carries the cat read from
  the side and from behind.
- Walk and Wave have no blink (Idle and Talk do). A blink while walking would need the game to move the `Blink`
  bone after the animator; it is not needed for background walkers.
- The cat child is still a dark cat from behind (it is a black cat): at night her back reads by the candy bow, the
  bone tail tip, the cuffs and the ears' silhouette, not by the cloth. Against the dark hedge in 93c it is the
  darkest walker after Pip's cape.
- No hand-holding pair clip, by the design's choice (§7).

## Weak points fixed (branch `feature/crowd-weak-points`)

The review of the shipped kit found three weak points, seen by a child from the gameplay camera, often from behind:
the skeleton costume and the cat costume read too dark from behind and melted into the night street, and the
ghost's arm clipped through the sheet during the walk. The same pipeline re-exported both bodies and the shared
atlas (`crowd_export.py --bodies CrowdChild,CrowdAdult`); the door neighbours' file and atlas are untouched. Part
names, slots, skeleton, bind poses and clips are unchanged (the four clips and every bone head compare equal to
the shipped FBX); every walker stays inside the budget.

| Weak point | What the child sees now | How |
|---|---|---|
| Skeleton too dark from behind (child and, the same defect, the grown-up) | the skeleton reads from every side: bones on the back (spine, shoulder blades, three ribs a side, hip bones, sacrum), ribs round the flanks, limb bones front, back and outer side; the child's hood is a bone skull dome with two soft suture lines and an ink rim round the face paint | `crowd_paint.paint_skeleton` and `paint_skull_hood` (the hood's `skull` option); paint only, no new geometry |
| Cat too dark from behind | a candy-yellow ribbon collar tied in a big bow at the nape, bone wrist cuffs, a bigger bone tail tip, and the felt a step lighter than ink (soft charcoal `soot`, 0x3D3644), still a black cat | `Cat_Hood` `collar` (painted band and stitch, modelled bow: +136 vertices), `Body_Cat` `cuff`, `Cat_Tail` `tip_scale` 1.4; CatKid LOD0 5,368 → 5,620 triangles |
| Ghost's arm through the sheet in the walk | the arms swing under the sheet and the sheet's sides sway with them; the hands and pail still peek out under the hem | weight rule `sheet` (`crowd_export.sheet_weights`): the lower sides of the bell take up to half of that side's arm (`SHEET_ARM`), nothing at the chest or the middle of the front and back |

Glow: nothing new glows. The collar and bow are felt (no emission); the emission map is still black but for the
lantern paper. No reserved look: no silver (the bone is the kit's warm bone), no bell on the collar, no moon, star,
bat, owl, fox or moth.

The ghost's clipping is measured on the exported FBX, every frame of every clip
(`blender -b -t 2 --python tools/blender/crowd/crowd_clip_check.py -- [--crowd DIR] [--report FILE]`): arm and hand
vertices above the hem that lie outside the sheet's outer surface. Walk: before 20 of 25 frames (up to 60 mm, the
free hand swinging forward through the front of the sheet, the forearm through its side), after 0 of 25 (the
check also passed at a pull of 0.42, so 0.5 keeps a margin; 0.28 failed). Talk and Wave keep the known limit
above. Reports: `docs/evidence/living-street/crowd-fixes/clip_check_before.json`, `clip_check_after.json`.

Before/after sheets, rendered from the shipped files and the new files side by side, in the review light and in a
night light matched to the capture frames (a dim violet sky light that puts white felt at about sRGB 51, 44, 87 as
in 93b and 93c, a weak moon and a warm porch light beyond the walkers)
(`blender -b -t 2 --python tools/blender/crowd/crowd_fix_review.py -- <out> --before <shipped dir>`):

| Sheet | What it shows |
|---|---|
| `docs/evidence/living-street/crowd-fixes/fix_lineup.jpg` | the nine walkers with Pip from behind at the gameplay camera, review light and night light, close from behind and from the front in the night light; before left, after right |
| `docs/evidence/living-street/crowd-fixes/fix_SkeletonKid.jpg`, `fix_SkeletonGrownUp.jpg`, `fix_CatKid.jpg` | front, back, profile (review light), back and front (night light), the gameplay camera crossing (night light); before above, after below |
| `docs/evidence/living-street/crowd-fixes/fix_GhostKid.jpg` | the same, plus eight Walk frames from the front three-quarter, in profile and from behind, and Wave and Talk, before and after |

The regular sheets (`crowd_lineup.jpg`, `walk_<Walker>.jpg`) are re-rendered from the new files; the walkers that
did not change look as before.

**In the game's light (CI run 46125791867, green, commit `8353bc8`).** `CrowdArtImportTests` 7/7, `CrowdKitTests`
6/6 and `CrowdArtCaptureTests` 1/1 passed; frames 93, 93b and 93c are re-shot (`ci_93*.jpg` above; the shipped
93 and 93c are kept as `crowd-fixes/ci_93_before.jpg` and `ci_93c_before.jpg`). From behind in 93c the skeleton
child now shows her skull dome, spine, ribs, shoulder blades and limb bones, and the skeleton dad his whole back,
where both were black shapes before; the cat child, black against the hedge before, is a dark cat with a yellow
bow at the nape and a pale tail tip (in the game's light the charcoal felt reads as a dark plum). In 93, crossing
in profile, the skeleton dad's flank ribs and side limb bones read. Nothing glows that did not: the lanterns and
the attic window are as before, and the window is still the brightest thing.

What the iterations changed, by looking: the first ghost weights (pull near the arm only) left the free hand
through the front of the sheet, because the sheet is a wide bell and the hand meets its front panel only when it
swings; the pull now follows the sides of the bell. A first night light was far too dark against the capture
frames and was matched to them. The first collar was orange and thin and did not read at night (orange is dark in
the game's violet light); it is candy yellow, wider, with a bow 1.7 times larger. The skeleton's profile was still
dark, so the ribs carry on round the flanks and the limb bones down the outer side.

## Not done in this branch, and why

- **The three trick-or-treat porch houses and the door pieces** (§9: "East lane: three porch houses from the kit…",
  artista-3d 2 days + dev-jogo 1) and **the paper lantern table pieces** (§9: artista-3d 1 day) are not in this
  branch. The crowd kit was the brief's goal and took this session; the porch houses need the east lane's layout,
  which does not exist yet; the door gags are not designed yet; and §4.2 lists lantern shapes "moon, bat, star,
  pumpkin", where the moon is one of the Players' motifs that §3.4 rule 6 reserves before its case and the star is
  June's star-witch language. That conflict needs the main session's call before the lantern pieces are modelled.
- **Paper standees** (§8, the impostors beyond 18 m) are listed under the slice's performance work, not the kit.
- **The older-child body** and the rest of the 11 themes are the scale phase (§7 Targets).

## Trick-or-treat clips (branch `feature/street-treat-clips`)

The owner's TestFlight notes: a door flew open the instant the bell rang with the neighbour already there, the
treat was thrown through the air, and in a crowd only one child got anything. "O movimento de colocar os docinhos tem
que ser um movimento mesmo." The game code sequences the visit (rings, the neighbour coming to the door, one treat
per child, queueing); these are the motions it plays, by these exact names.

**The contract** is `Assets/SpookyStreet/Core/Crowd/CrowdClipTimings.cs` (engine-free): names, lengths, the marker
times, where the hand and the pail are at those markers, and the walk transitions' root travel. `CrowdClipTimingsTests`
(Core) and `TreatClipImportTests` (EditMode, on the imported FBX files) hold the clips and the numbers together.

| Clip | Body (file) | Frames (30 fps) | Marker | What the child sees |
|---|---|---|---|---|
| `GiveTreat` | grown-up (`CrowdAdult.fbx`, `CrowdNeighbours.fbx`) | 48 (1.6 s) | hand in the bowl 0.25; **release 0.55** | the tin or basket comes up to the waist in the right hand, the free hand dips in front of the bail for a sweet, the grown-up bends forward and down over bent knees, the hand puts the sweet into the pail and opens, a friendly nod, and they straighten |
| `OpenDoorPeek` | grown-up (both files) | 36 (1.2 s) | **hand on the door edge 0.25**; lets go 0.42 | a small lean into the doorway, the left hand reaches out to the leaf's edge and pushes it a little, then a warm look down at the children with a tilt of the head; never a knock |
| `HoldPail` | child (`CrowdChild.fbx`) | 48 (1.6 s) | **the sweet lands 0.6** | both hands lift the pail forward by its bail and hold it out, the child looks up, rises a little on the toes, bobs and peeks in when the sweet drops, then brings it back |
| `Cheer` | child | 27 (0.9 s) | top of the hop 0.45 | a crouch, a hop with the free fist high and the pail (bag, lantern) out to the side, a soft landing |
| `WalkStart` | both bodies (all three files) | 12 (0.4 s) | ends on Walk at frame 20/24 (child), 35/41 (grown-up) | the weight goes over the right foot, its heel peels up while the ball stays put, the left foot lifts and swings into the stride |
| `WalkStop` | both bodies | 12 (0.4 s) | starts on Walk frame 0 | the struck left foot rolls flat and stays, the right swings in beside it, the body settles into Idle |
| `HandTreat` | Pip (`Pip.fbx`, `PipClips.HandTreat`) | 48 (1.6 s) | hand in the pail 0.25; **release 0.55** | Pip lifts her jack-o'-lantern pail in front of her, peeks in and dips her free hand beside the handle, comes up with the sweet and a tilt of her head, reaches forward (a reach, not a bend: the children are her size), puts it in the child's pail, opens her hand, a happy little bounce |

All are one-shots, in place, and start and end on Idle frame 0 (the walk transitions on the Walk frame named above).
The shipped clips (Idle, Walk, Wave, Talk; Pip's seventeen) are untouched.

**Where things are** (character frame: metres ahead of the root, to its left, above the ground):

| Point | Ahead | Left | Height |
|---|---|---|---|
| grown-up's left knuckles at the release (`GiveTreatRelease*`) | 0.45 | 0.04 | 0.62 |
| Pip's left knuckles at the release (`HandTreatRelease*`) | 0.38 | 0.03 | 0.62 |
| middle of the child's pail mouth while held out (`HoldPailMouth*`) | 0.26 | 0 | 0.56 |
| grown-up's left knuckles on the door edge (`OpenDoorPeekDoor*`) | 0.32 | 0.30 | 1.00 |

So a child receiving stands 0.71 m in front of a grown-up (0.64 m in front of Pip), facing it. Started together,
`GiveTreat` lets the sweet go at 0.88 s and `HoldPail` bobs at 0.96 s, 6 cm lower: the sweet drops into the pail.
The sweet rides the giver's `Fingers_L` (`CrowdClipTimings.TreatHandBone`) from the pick to the release. The door's
latch edge is on the neighbour's left, the hinge on the right (`LivingStreetSet`: the leaf swings out to the street).

**Walk transitions** keep the planted foot still when the root moves by `CrowdClipTimings.RootTravel(clip, model, u)`:
WalkStart travels d·u^k, WalkStop d·(1 − (1 − u)^k), with k = Walk speed × 0.4 s / d, so the root leaves standing
and reaches `CrowdKit.WalkSpeed` exactly when Walk takes over (and the reverse). d: child 0.171 m in, 0.159 m out;
grown-up 0.339 m in, 0.272 m out. Start WalkStop when the Walk cycle wraps (the left heel has just struck).

**Made how.** `tools/blender/crowd/crowd_anims.py` (the crowd's clips, in Pip's pose vocabulary: hands placed by the
arm solver, legs by a three-axis leg solver for the planted and swinging feet) and `tools/blender/export/pip_anims.py`
(`hand_treat`, `keyed_still`, `reach_point`). The new takes were keyed on a rebuilt skeleton and copied into the
shipped files without touching anything else (graphics standards §1): `crowd_takes.py` and `pip_takes.py`
(`--fresh DIR --into DIR [--base DIR]`), both through `export/fbx_add_takes.py`. `pip_fbx_diff.py`, the shipped files
against the new ones (`docs/evidence/living-street/treat-clips/fbx_diff_*.txt`): every mesh, UV and skin weight
identical, the skeleton identical, every old clip's curves identical (difference 0), the new takes added. The rebuilt
skeletons alone match the shipped ones too (old clips within 1e-5). Textures and `.meta` files unchanged.

**Measured on the exported files** (`tools/blender/crowd/crowd_treat_check.py`,
`docs/evidence/living-street/treat-clips/treat_check.json`): first and last frames equal their rest poses to 0.0 mm;
the release, pail and door points land within 3 mm of the table; the planted ball of the foot slides at most 1.3 mm
forward or back. It pivots sideways by up to 3.6 cm on the grown-up's WalkStart (1.6 cm on the child's), because
Walk sets the feet that much narrower than Idle and the ball has to get there; that is a pivot of the foot under the
weight shift, not a skate.

**Review** (`blender -b -t 2 --python tools/blender/crowd/crowd_treat_review.py -- <out> [--only …]`, from the
committed FBX files and atlases), sheets in `docs/evidence/living-street/treat-clips/`:

| Sheet | What it shows |
|---|---|
| `treat_<Clip>_<Walker>.jpg` | ten frames from the front three-quarter and in profile, five from behind, the gameplay camera (3.8 m behind Pip, about 5 m from the subject, 50°, phone frame) at three moments, the last frame beside Idle 0; the walk transitions in profile under a fixed camera with the root really travelling and a post at the planted foot, with the Walk frames before or after |
| `treat_lineup_<Clip>.jpg` | every walker or neighbour of the body at the key frames (props and costumes against the motion) |
| `treat_give_<Neighbour>_<Child>.jpg` | the hand-over: both clips started together, the child where the contract puts it, a sweet on the giver's knuckles that drops into the pail, then the child's Cheer; side, three-quarter and gameplay camera |
| `treat_pip_give_RobotKid.jpg`, `treat_HandTreat_Pip.jpg` | Pip's HandTreat on its own (with close views of the dip and the reach) and handing a robot child a sweet |
| `treat_door_Neighbour_Fogg.jpg` | OpenDoorPeek against a door leaf that starts to swing when the hand meets its edge |

What the iterations changed, by looking at the sheets:

1. The first GiveTreat and OpenDoorPeek flung the free arm out to the side on the way to the bowl or the door (the
   spline passed through a reach solved with another arm twist). The in-between key now carries the target arm
   halfway, so the hand travels straight to the bowl and the door edge.
2. Every one-shot left Idle at speed (Catmull-Rom with clamped ends). Clips now ease out of Idle frame 0 and back
   into it (`pip_anims.keyed_still`, zero tangents at the ends).
3. The first Cheer put both hands overhead: the bag or pail hanging from the raised right hand passed through the
   child's head, the body arched back, and the landing arms went level to the sides (which reads as pointing). Now
   the free fist goes high, the prop hand goes out to the side at shoulder height, the arch is gone, and the arms
   come down in front with bent elbows.
4. The grown-up's bow hid the face under the hair or beanie and dropped the tin to the knee: the head now lifts
   toward the child's face and the tin stays at the waist, pulled back from the child.
5. The child looked so far up that the robot's box helmet tipped back: the look up is gentler (it also suits Pip,
   who is the child's height).
6. WalkStart first ended on a Walk phase with the left foot behind, so the foot drifted backward before stepping;
   the walk transitions now meet Walk where the swinging foot goes forward, on whole Walk frames.
7. The first leg solver held the planted foot forward-back and up-down only, and it drifted 4 cm sideways; it now
   holds all three axes (the remaining sideways pivot is the stance-width difference, above).
8. The door sheet's first camera stood on the street side, behind the leaf; it now looks from inside the house.

**Known limits.**

- The ghost's arms go through her sheet in HoldPail (from frame 9 to 40, up to 10 cm) and Cheer (frames 6 to 21,
  up to 27 cm), as they already did in the shipped Wave and Talk (`clip_check_ghost.json`). The sheet follows the
  arms only near the hem. WalkStart and WalkStop keep them under it (0 frames).
- Nana Pearl and Abbott A carry a basket and a tin, Mr. Fogg a tin; Abbott B has no prop (his apron has a pocket),
  so his GiveTreat dips into an empty hand. The game can give him a prop or let his partner give.
- A child with a lantern (the queen) holds the lantern out like a pail; the lantern has no opening.
- One GiveTreat serves tin and basket: the free hand dips in front of the bail at a height between the two props'
  sweets, so it reads as "in the bowl" for both but touches neither exactly.
- Child-to-giver spacing is exact only when the child stands where the contract says. The game's queue decides
  that.
- Sheets are rendered in the review light. The game's light is in the CI capture frames below.

**In the game's light (CI run 46158963248, green, commit `df3b93c`).** EditMode 993/993, PlayMode 176/176, Visual
31/31. The new and touched tests:

- `TreatClipImportTests` 19/19: every clip is in its FBX, plays once, has the contract's length and starts and ends
  on its rest pose; the hand and the pail are where the table says; the planted foot does not slide.
- `CrowdClipTimingsTests` 6/6, `CrowdArtImportTests` 7/7, `ModelImportRulesTests` 21/21, `GestureClipTests` 5/5.
- `CrowdArtCaptureTests` 2/2, with the new `CaptureTheTrickOrTreatClips`.

The capture poses the clips where the contract places them (the visit's sequencing is the game code's):

| Frame | What it shows |
|---|---|
| `treat-clips/ci_94_treats_street.jpg` | the gameplay camera behind Pip: Mr. Fogg bent over a skeleton child's held-out pail, two children hopping, Pip handing a robot child a sweet, Nana Pearl reaching for her door's edge; the attic window is still the brightest thing |
| `treat-clips/ci_94b_treats_give.jpg` | close: Mr. Fogg bends over bent knees, the tin at his side, his hand over the pail the child holds out with both hands |
| `treat-clips/ci_94c_treats_pip.jpg` | close: Pip reaches forward into the robot child's pail, her own pail at her side |

The first run (46153182938, also green) had the hopping children standing in front of Mr. Fogg in 94b
(`ci_94b_treats_give_blocked.jpg`). The capture now puts them behind the two hand-overs.

## Kit v2 (branch `feature/crowd-kit-v2`, phase 2 "Scale A")

Design: `docs/living-street.md` §7 Targets ("3 bodies … at least 24 authored combinations"), §3.1–3.4 (the cast and
the reserved looks), §8 (budget) and §9 phase 2 ("crowd kit v2 with the older-child body and 24 combinations").

**What a child sees.** The families on the street change from lap to lap, so the crowd no longer looks like the same
eight people going round. Big brothers and sisters walk with little ones; families sometimes dress alike, as real
ones do (a bee mum with two little bees, a frog dad with a frog child, a paper-crown queen with a little prince, a
spider mum with a spider child). The new costumes: a friendly spider with four stuffed legs on the back and six felt
eyes on the hood, a round bumblebee with antennae, a frog prince with big eyes and a little paper crown, a teddy bear,
a panda, a paper-crown prince and princess, an older cat, robot and candy corn, and for the grown-ups a patchwork
giant, a dad in a sheet, a box-robot dad, bear ears, bee antennae and stripes. Seen from behind at night every one
still reads: stripes and bands all round, a web on the spider's back, the stuffed legs and the tails in silhouette,
bows, ears and scarf ends at the nape.

The named future-case residents walk in the design's looks, each apart from the generic crowd:

| Who | Look | Kept apart by |
|---|---|---|
| Coach Amara (`CoachAmara`) | a scarecrow: wide straw hat with a berry band and an orange patch, straw under the brim, two braids down her back, a berry-and-candy plaid shirt, a patched green felt vest with a rope belt, straw out of the cuffs, the hem and the collar, patched denim, painted rosy cheeks and freckles, a coach's whistle on a cord | the scarecrow is hers alone (§3.4 rule 6 reserves it from the crowd); no walker shares her body, head, hat or vest |
| Theo (`Theo`) | a little dragon: a leafy green onesie with a candy ribbed belly, a hood with a crest of orange spikes and two small candy horns, a long thick tail with orange spikes; no wings (capes with wings are Pip's) | the dragon is his alone; the frog children are a lighter, yellower green with big eyes on top and no spikes |
| Theo's dad (`TheoDad`) | a teal jumper, glasses and a beard, a paper lantern, and a green beanie with three orange felt spikes, like Theo's | the spiked beanie is his alone |
| The Penn twins (`PennTwinSkeleton`, `PennTwinGhost`) | older children: a painted skeleton suit with auburn bunches and skull face paint, and a sheet ghost with a friendly face drawn on in marker (not eye holes), candy-and-plum striped tights and a plum hem stitch; matching candy-and-plum striped scarves with the ends down their backs, matching candy shoes and indigo pails | only the Penns are older skeletons or ghosts; the scarf is the Penn family's alone |
| Their mum (`PennMum`) | a plum jumper, long auburn hair, freckles and the same striped scarf | the scarf |

### Files (for the wiring)

Three new files, one per base body, each on its own atlas named after it (`ModelKit` finds `<Model>_BaseColor` by
the model's name, so the body factory needs no change); every shipped file and atlas is untouched.

| File | What |
|---|---|
| `CrowdChildV2.fbx` + `CrowdChildV2_BaseColor/_Normal/_Emission.png` | the small child (the same proportions, skeleton and clips as `CrowdChild`, bone for bone; only the tail bones follow Theo's long tail), 44 parts |
| `CrowdOlder.fbx` + `CrowdOlder_*` | the older child, 46 parts, every child clip |
| `CrowdAdultV2.fbx` + `CrowdAdultV2_*` | the grown-up (the same skeleton and clips as `CrowdAdult`), 53 parts |

The contract is `Assets/SpookyStreet/Core/Crowd/CrowdKit.cs`: `ChildV2Model`, `OlderModel`, `AdultV2Model`,
`ChildV2Parts` / `OlderParts` / `AdultV2Parts`, `WalkersV2` (the 25 combinations), `Residents` (the six named looks),
`ResidentTheme(id)`, `IsResident(id)`, `BaseBody(model)`, `Height(model)`, `IsOlderChildModel`, `IsSmallChildModel`;
the same tables are `crowd_kit.V2_WALKERS` and `RESIDENTS`.

**The older child.** About 10–12: 1.357 m, 5 heads, between Bea's (1.34 m, 4.75) and June's (1.5 m, 5.3)
proportions, on Pip's skeleton conventions (same bone names and axes, the four costume bones). The face layout sits
between the small child's and the grown-up's. The clips are made by the same pose maths fitted to its skeleton
(`crowd_anims.clips`), which is the retargeting: Idle, Walk (31 frames a cycle), Wave, Talk, HoldPail, Cheer,
WalkStart, WalkStop. Its height is chosen so its Walk keeps the small child's ground speed exactly
(`CrowdKit.WalkSpeed` 1.167 m/s), so a big and a small sibling walk at the group's pace with no foot slide. It holds
its pail out at the contract's point (`HoldPailMouth*`), so a grown-up's sweet drops into it as into a small child's.
`CrowdClipTimings`: `OlderWalkStartEndPhase` 26/31, `OlderWalkStartDistance` 0.2290 m, `OlderWalkStopDistance`
0.2052 m; `For(model)` gives every child body the child's clips. In behaviour code the older child is a child
(`CrowdBodyKind.SmallChild`: it holds out a pail and cheers); `WalkerLook.Model` tells the two apart.

### The crowd draws its families (`Core/LivingStreet/CrowdCasting.cs`)

The gameplay code's routes, clock, places and timing are unchanged. Each route now has a list of families
(`CrowdCasting.Families`), and each lap the group walks the next one; lap 0 is the route's own members:

| Route | Its places | Families, in lap order |
|---|---|---|
| `group_a` (east door round) | two older children, a grown-up | the Penns · bee + robot with the patchwork giant · cat + princess with bear ears · spider + candy corn with the spider mum |
| `group_b` (east door round) | two small children, a grown-up | robot + queen with the skeleton dad (the slice's) · two bees with the bee mum · ghost + cat with the cat mum (the slice's) · panda + bear with the grandma |
| `strollers` | a grown-up, a small child | the king with the candy corn (the slice's) · Theo with his dad · stripes with a spider child · the sheet-ghost dad with a frog child |
| `group_west` (west door round) | a small child, a grown-up | the skeleton child with the uncle (the slice's) · frog child with the frog dad · spider child with the box-robot dad · prince with the queen |

- **No two families alike in view.** Every route draws only from its own list and no recipe is in two lists, so no
  family and no walker can be on the street twice at once (`CrowdCastingTests`, `CrowdFamiliesPlayTests`).
- **Bodies stay.** A small child's place takes a small child, an older child's an older child, a grown-up's a
  grown-up, so `WalkSpeed`, the walk transitions and the Walk phase the clock was built with hold for every family.
- **Out of view.** `CrowdView` makes the next family's bodies one a frame ahead of time (inactive), and swaps them in
  only when every walker of the group is out of the camera's view and walking along its loop (never at a door, the
  porch or a stop). `CrowdView.ShowFamily` shows a family at once, for captures and tests.
- **Case 01's limits hold.** Walker count per group and route are unchanged (8 in the slice, 10 on the street), so the
  heart's cap of three, the exclusion zones and the tier budgets are as before; the Core simulations of case 01 pass
  unchanged.
- **The first lap changed for one route:** `group_a` starts with the Penns (it was the cat family, which now walks
  `group_b`'s third lap). Everything else starts as before.
- **Coach Amara leads the Lantern Walk as the scarecrow:** `LanternWalkLayout.AmaraRecipe = CrowdKit.Find("CoachAmara")`
  (merged with `main` once the Lantern Walk landed; her interim placeholder, the Abbotts' striped jumper, auburn hair,
  glasses and orange bobble beanie, is gone). `LanternWalkTests` now proves she is the scarecrow and that no walker,
  lantern child, crowd family, other resident or door neighbour wears her body, head, hat or vest, or any scarecrow or
  Amara part; `CrowdCastingTests` proves no family wears her clothes or a door neighbour's (the Abbotts' included).
  `CrowdLooks.IsAllowed("CoachAmara")` is true: a resident may wear her own reserved theme and nothing else reserved.
  She leads with her hands free, as the placeholder did: a paper lantern on the grown-up body costs about 500
  triangles and would take her past the 7k budget (6,928 now), so it would need her braids or vest simplified and a
  re-export; left for a later pass. `CrowdOlder` also carries a `Lantern_Paper` for older lantern children.

### Budget (living-street §8)

| Walker | Body | LOD0 (≈ 7k) | LOD1 (≈ 2.5k) |
|---|---|---|---|
| SpiderKid | CrowdChildV2 | 6,373 | 2,079 |
| BeeKid | CrowdChildV2 | 6,419 | 2,096 |
| FrogKid | CrowdChildV2 | 5,561 | 1,788 |
| BearKid | CrowdChildV2 | 5,429 | 1,741 |
| PandaKid | CrowdChildV2 | 5,059 | 1,608 |
| PrinceKid | CrowdChildV2 | 6,293 | 2,051 |
| BeeKidB | CrowdChildV2 | 6,669 | 2,185 |
| SpiderKidB | CrowdChildV2 | 6,003 | 1,946 |
| FrogKidB | CrowdChildV2 | 5,191 | 1,654 |
| Theo | CrowdChildV2 | 5,743 | 1,852 |
| BeeOlder | CrowdOlder | 6,300 | 2,053 |
| RobotOlder | CrowdOlder | 5,378 | 1,721 |
| CatOlder | CrowdOlder | 5,989 | 1,941 |
| SpiderOlder | CrowdOlder | 6,004 | 1,947 |
| PrincessOlder | CrowdOlder | 6,469 | 2,113 |
| CandyCornOlder | CrowdOlder | 6,030 | 1,957 |
| PennTwinSkeleton | CrowdOlder | 5,750 | 1,855 |
| PennTwinGhost | CrowdOlder | 5,666 | 1,863 |
| GiantGrownUp | CrowdAdultV2 | 6,666 | 2,180 |
| BeeGrownUp | CrowdAdultV2 | 5,438 | 1,738 |
| BearGrownUp | CrowdAdultV2 | 5,852 | 1,887 |
| RobotGrownUp | CrowdAdultV2 | 5,306 | 1,690 |
| GhostGrownUp | CrowdAdultV2 | 5,442 | 1,778 |
| FrogGrownUp | CrowdAdultV2 | 5,330 | 1,700 |
| QueenGrownUp | CrowdAdultV2 | 5,672 | 1,821 |
| SpiderGrownUp | CrowdAdultV2 | 6,670 | 2,180 |
| GrandmaGrownUp | CrowdAdultV2 | 5,458 | 1,746 |
| StripesGrownUp | CrowdAdultV2 | 5,650 | 1,814 |
| CoachAmara | CrowdAdultV2 | 6,928 | 2,274 |
| TheoDad | CrowdAdultV2 | 5,982 | 1,934 |
| PennMum | CrowdAdultV2 | 5,558 | 1,780 |

Every walker is one merged skinned mesh: one draw call. Textures: each v2 file has its own 2048 colour, 1024 normal
and 512 emission atlas, about 2.2 MB each on the phone (ASTC 6x6 / 5x5 with mips), 6.7 MB for the three; the crowd's
textures are now six atlases (the slice's, the two neighbours' and v2's), not the one §8 lists. One shared v2 atlas
would have put about 140 parts on 2048 pixels, at about two thirds of the slice's texel density, which is already
half the cast's; the owner may prefer the memory to the detail, and the export can do it (`crowd_kit.ATLAS`) with one
line in the body factory (`FallbackAtlas` per model). Swapping a family instantiates one body a frame on the frames
after a group's lap ends (the body's FBX prefab, then its parts are merged and the unused ones destroyed); the merged
meshes are cached per recipe.

### Review (rendered from the exported FBX files and their atlases)

`blender -b -t 2 --python tools/blender/crowd/crowd_v2_review.py -- <out> [--bodies …] [--clips A,B] [--residents]`;
shape previews before the bake: `crowd_v2_preview.py`.

| Sheet | What it shows |
|---|---|
| `docs/evidence/living-street/crowd-v2/v2_lineup_CrowdChildV2.jpg`, `v2_lineup_CrowdOlder.jpg`, `v2_lineup_CrowdAdultV2.jpg` | every v2 walker and resident of the body with Pip: the gameplay camera from the front and behind in the review light, from behind and the front in the night light matched to the capture frames, the greyscale of the night back view, LOD1 at 12 m, the close lineup front and back at night |
| `…/v2_clips_BeeOlder.jpg`, `v2_clips_PennTwinGhost.jpg`, `v2_clips_SpiderOlder.jpg` | every clip on the older body: Walk (front three-quarter, profile, behind), Wave, HoldPail, Cheer, Talk, WalkStart, WalkStop, the face and the blink, each one-shot's last frame beside Idle 0 |
| `…/v2_residents.jpg` | the six residents at night: front, behind, profile |

What the iterations changed, by looking:

1. Shape previews before the bake (`crowd_v2_preview.py`) showed the scarf ring dropping down the chest at the
   front (the ray that seats it on the shoulders found the chest under the chin); it is held to the neck's height.
2. The bear's and panda's round ears and the bear-ears band were too small to read at the gameplay camera; they are
   about 40 % larger and higher. The dragon's hood spikes and Theo's dad's beanie spikes were too small; both grew
   (the dad's twice, after the first residents sheet).
3. Coach Amara came out at 8,159 triangles; the braids, hat and vest were simplified to 6,928.
4. Theo's dark green onesie went black from behind at night in the first sheets; it is a leafy mid green
   (`dragon` 0x4E9A3C), with an orange tail tip and larger tail spikes.
5. Amara's close face view showed straw tufts from under the front of the brim hanging over her eyes, and her waving
   hand went through the wide brim: the straw now pokes out at the sides and the back only, and the brim is a
   little narrower (1.82 instead of 2.05 crown radii).

### Known limits

- The sheet ghosts' free arm comes out through the sheet's side in Wave, Talk and Cheer (the Penn twin and the
  sheet-ghost dad, as kit v1's ghost). Walk and the walk transitions keep the arms under it, except one frame of the
  sheet-ghost dad's walk where the elbow touches the sheet's side from inside (profile, frame 20 of 41). At the top of
  the Penn twin's Cheer hop the sheet lifts with the arms for a frame or two.
- Amara's waving hand passes at the edge of her brim at the top of the wave.
- The older bumblebee's pail touches the front of its round tunic while it is held out (about 2 cm): the contract's
  pail point is the small child's, and the older bee is rounder.
- The scarf over the Penn ghost's sheet reads as a thick knitted ring from the front; the striped ends down the back
  are what reads from behind.
- Texel density on the v2 atlases is about the slice's (half the cast's); stitches and felt are soft close up.
- The adult lineup at the gameplay camera is wider than the phone frame in the review sheet (13 grown-ups); the close
  rows show all of them.

### In the game's light (CI run 46270330371, green, commit `2ad3b9d`: EditMode 1155/1155, PlayMode 199/199, Visual 39/39)

`CrowdKitV2CaptureTests` poses every v2 walker and resident on the north sidewalk with Pip among them (its recipe's
parts only, its own atlas through `ModelKit`, the glow material for lantern carriers), front and back, then posed
families walking the sidewalk from the gameplay camera, then the live crowd with v2 families shown on its groups:

| Frame | What it shows |
|---|---|
| `crowd-v2/ci_130_v2_small_front.jpg`, `ci_130b_v2_small_back.jpg` | the small children and Theo: from behind the bees' bands, the spiders' legs and webs, the panda, the frogs' eyes and Theo's spiked tail read against the hedge |
| `crowd-v2/ci_131_v2_older_front.jpg`, `ci_131b_v2_older_back.jpg` | the older children, a head taller than Pip: the Penn twins' scarf ends and the skeleton's back bones, the cat's bow and tail, the robot box |
| `crowd-v2/ci_132_v2_grownups_front.jpg`, `ci_132b_v2_grownups_back.jpg` | the grown-ups with Amara's hat and braids, the sheet-ghost dad, the patchwork coat, the spider legs, bear ears and antennae |
| `crowd-v2/ci_133_v2_families_street.jpg` | the gameplay camera behind Pip: the Penns, a bee family, Theo with his dad and two older children with the patchwork giant walking the sidewalk |
| `crowd-v2/ci_133b_v2_live_crowd.jpg` | the live crowd on the east lane: the Penns' mum and the ghost twin from behind in their scarves, Theo with his dad, the bee family further on |
| `crowd-v2/ci_114_group_waits_turn.jpg` | (`LivingStreetPlayTests`' frame) later families already walking on their own after the crowd ran forward: Theo with his dad, the older robot and bee with the patchwork giant |

In every frame the attic window is still the brightest thing; the lanterns glow under it; Pip in her bat cape is the
one the eye finds in the lineups; nothing is magenta and no part is missing. The first run (258) failed one of the new
import tests on its own guard (it expected 30 shared bones; the skeletons share exactly 28 besides the tail, and all
28 matched); every other test passed, and the frames above are from that run.

**Coach Amara in the Lantern Walk** (same run, after merging `main`): `crowd-v2/ci_125_lantern_walk_amara_leads.jpg`
shows her straw hat and plaid at the head of the line on the north sidewalk while the Penn family passes in front;
`ci_125b_lantern_walk_pip_in_line.jpg` the play camera behind Pip at the end of the line with the hat at its head;
`ci_125c_lantern_walk_cheer.jpg` the end cheer, Amara (hat, braids, plaid shirt, green vest with straw at the hem)
facing Pip and the lantern children. She reads as the coach and as nobody else on the street.
