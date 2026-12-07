# Asset provenance

| Asset | Source | License / attribution |
|---|---|---|
| All C# under `Assets/SpookyStreet` | Written for this project | Project-owned |
| Greybox geometry, lights, post-processing profile, Pip's primitive body | Generated at runtime from Unity primitives and code | Project-owned |
| UI sprites (rounded paper card, disc, ring, pause, jump chevron, stick arrows, globe, reading fade) | Drawn procedurally by `Runtime/UI/IconFactory.cs`; no binary committed | Project-owned |
| Placeholder app icon (twilight sky, owl house, round attic window, moon) | Painted procedurally by `Core/Art/AppIconPainter.cs` at build time; not committed as a binary | Project-owned |
| Handcrafted sky: sky paint, star mask, paper moon, paper grain, cut-paper clouds and bats, halo, shooting star, `SkyDome`/`SkyPaper` shaders | Painted and cut procedurally at load by `Core/Art/SkyPainter.cs`, `Core/World/SkyShapes.cs` and `Runtime/World/SkyMeshes.cs`; shaders written for this project in `Art/Shaders/`; no binary committed. Review renders: `tools/sky_preview/`, `docs/evidence/s000.7/` | Project-owned (original, spec v1.3) |
| `Content/Resources/Fonts/Andika-Regular.ttf`, `Andika-Bold.ttf` (UI reading text) | `github.com/google/fonts`, `ofl/andika` | SIL Open Font License 1.1, © SIL International; licence in `Content/Resources/Licenses/Andika-OFL.txt`. Reserved Font Names "Andika", "SIL": not modified or renamed |
| `Content/Resources/Fonts/Sniglet-ExtraBold.ttf` (title and headings) | `github.com/google/fonts`, `ofl/sniglet` | SIL Open Font License 1.1, © Haley Fiege, Brenda Gallo, Pablo Impallari; licence in `Content/Resources/Licenses/Sniglet-OFL.txt` |
| Built-in UI font (`LegacyRuntime.ttf`) | Unity built-in resource | Fallback only, if a bundled font fails to load |
| `ProjectSettings/*.asset` (Audio, Dynamics, Editor, Input, Memory, NavMesh, Physics2D, Preset, Time, URPProject, VersionControl, Graphics, Quality templates) | Derived from `Unity-Technologies/Graphics` @ `6000.3/staging`, `Tests/SRPTests/Projects/BatchRendererGroup_URP`, then edited | Unity Companion License (settings templates); edited values project-owned |
| `ci/unity/container.sh` activation sequence | Modelled on GameCI `unity-builder` v4.8.2 ubuntu steps | MIT (GameCI); re-implemented, not copied verbatim |
| `Content/Resources/Models/Characters/Pip/` (Pip.fbx rig, 17 clips, baked BaseColor/Normal/Face textures) | Built from scratch by `tools/blender/chars/*` and `tools/blender/export/pip_*.py` (headless Blender 4.0.2); review sheet `docs/evidence/s000.2/pip_game_review.png` | Project-owned (original, spec v1.3) |
| `Content/Resources/Models/Environment/` `OwlHouseInterior`, `WorkshopMechanism`, `ShedRamp`, `SillBridge`, `TreehouseCabin`, `ClothSnag` (FBX) and the `OwlHouseInterior_*`, `WorkshopMechanism_*`, `Routes_*` textures | Built from scratch by `tools/blender/env/interior.py`, `routes.py` and `env_export_interior.py` (headless Blender 4.0.2); review sheet `docs/evidence/s002/interior_review.jpg` | Project-owned (original, spec v1.3) |
| `Content/Resources/Models/Environment/PipHouse.fbx` and `PipHouse_BaseColor/_Normal/_Emission.png` (Pip's family house behind the arrival porch) | Built from scratch by `tools/blender/env/pip_house.py` and `env_export_pip_house.py` on the lane houses' and porch kit's builders (headless Blender 4.0.2); review sheets `docs/evidence/living-street/pip-house/` | Project-owned (original, spec v1.3) |
| `Content/Resources/Models/Environment/` `SideAlley`, `GardenArch`, `YardFence`, `YardFencePost`, `BackFence`, `BackFencePost`, `YardGate`, `WashingLineA`, `WashingLineB`, `WashingLinePip`, `GardenShed`, `WaterButt`, `PumpkinPatch`, `CompostBins`, `BoxFort`, `SwingTree`, `PipBackStoop`, `GardenLantern`, `GardenStones` (FBX) and `Backyards_BaseColor/_Normal/_Emission.png` (the side alley and the backyards) | Built from scratch by `tools/blender/env/backyards.py` and `env_export_backyards.py` on the lane houses', props' and maple's builders (headless Blender 4.0.2); review sheets `docs/evidence/living-street/backyards/` | Project-owned (original, spec v1.3) |
| `Content/Resources/Models/Characters/Crowd/` crowd kit v2: `CrowdChildV2.fbx`, `CrowdOlder.fbx`, `CrowdAdultV2.fbx` and their `_BaseColor/_Normal/_Emission.png` atlases (the older child, 25 costume combinations, Coach Amara, Theo and his dad, the Penn twins and their mum) | Built from scratch by `tools/blender/crowd/*` (`crowd_kit.py`, `crowd_build.py`, `crowd_paint.py`, `crowd_anims.py`, `crowd_export.py`; headless Blender 4.0.2); review sheets `docs/evidence/living-street/crowd-v2/` | Project-owned (original, spec v1.3) |
| `Content/Resources/Models/Environment/DoorShadows_Mask.png` the neighbours' soft walk-cycle shadows behind the frosted hall windows (8 neighbours x 8 Walk frames) | Baked from the project's own crowd neighbour FBX by `tools/blender/env/door_shadows.py` (headless Blender 4.0.2); reviewed with `door_shadows_review.py`, sheets `docs/evidence/living-street/door-shadow/` | Project-owned (original, spec v1.3) |
| `Content/Resources/Models/Environment/` `GreenPath`, `PhotoBoard`, `AppleTub`, `GreenWall`, `ParkGate`, `ParkRailing`, `ParkRailingPost`, `HollowPark`, `GreenLights` (FBX), `Green_BaseColor/_Normal/_Emission.png` and `PhotoBoard_BaseColor/_Normal/_Emission.png` (the Green, its photo board, apple tub, low wall, park gate and Hollow Park beyond) | Built from scratch by `tools/blender/env/green.py` and `env_export_green.py` on the lane houses', props', maple's, backyards' and bend's builders (headless Blender 4.0.2); the photo board's painting is drawn by code with Pillow (`tools/blender/env/photo_board_paint.py`); review sheets `docs/evidence/living-street/green/` | Project-owned (original, spec v1.3) |
| Sound set S003 (`docs/evidence/s003/listening/audio/*.mp3`, spectrograms, WAV masters regenerated into `tools/audio/out/`) | Synthesised from code by `tools/audio/` (numpy/scipy: modal, plucked-string, mallet, shaped-noise and formant models); no recordings, samples or sound packs (D20) | Project-owned (original, spec v1.3) |
| Babble voices v2 and music v2 (`docs/evidence/s003/listening_v2/`, sources in `tools/audio/generated/`); **for review only, not in the game** | Source speech from Google Gemini TTS (`gemini-3.8-flash-tts`; prebuilt voices Laomedeia, Zephyr, Sadaltager, Achernar, Sulafat) reading made-up syllables. Music from Google Lyria (`lyria-3-pro-preview`, served as `lyria-3.5`, and `lyria-3-clip-preview`). Cut, pitched, sped up, looped and mastered by `tools/audio/` (D20.1). Prompts, seeds and response ids are in `tools/audio/generated/manifest.json` | Generated output under the Gemini API terms (see below); the post-processing is project-owned. Owner approval and a terms check are needed before release |
| `Content/Resources/UI/Portraits/portraits.png` (25 dialogue portraits: 5 speakers × 5 babble emotions) | Rendered from the project's own character FBX and baked maps by `tools/blender/export/portraits.py` (headless Blender 4.0.2, Eevee; badges cut with Pillow); the expressions are built by the script on the models' own faces. Review sheets `docs/evidence/s004/portraits/` | Project-owned (original, spec v1.3) |
| `Content/Resources/Models/Environment/` `StarLantern`, `OrangeScrap`, `LanternTableStarScraps`, `LanternString`, `DetectiveBadge`, `JuneStarPaper`, `JuneOldDrawing`, `WindowLampCard`, `SideGate`, `SidePassageHedge`, `PumpkinBed`, `PointyPrints`, `PipBootPrint` (FBX) and `Case01Props_*`, `Case01Yard_*` atlases (case 01's new objects) | Built from scratch by `tools/blender/env/case01.py` and `env_export_case01.py` on the lantern, porch, props and hedge builders (headless Blender 4.0.2); the old drawing's crayon picture is drawn by code with Pillow (`tools/blender/env/case01_paint.py`); review sheets `docs/evidence/case01-lantern-art/` | Project-owned (original, spec v1.3) |
| Imported third-party art, audio | None | — |

## Generated audio and the Gemini API terms (D20.1, checked 2026-11-23)

**What could be read.** The live terms could not be fetched from the build session, because the network blocks
`ai.google.dev` and `policies.google.com`. This summary comes from web-search snippets of archived versions of
the Gemini API Additional Terms of Service. The owner should read the current page,
<https://ai.google.dev/gemini-api/terms>, before any generated audio ships.

**What the archived terms said.**

- **Ownership.** The 17 October 2025 version says Google does not claim ownership of original content the Services
  generate, and that Google may generate the same or similar content for others. So the outputs are usable, but
  they are not exclusive.
- **Responsibility.** The 7 October 2025 version makes the user responsible for how generated content is used. It
  also extends the user's content licence to prompts and responses as far as applicable law requires.
- **Free tier.** On unpaid (free-tier) use, Google may use prompts and responses to improve its products. Our prompts
  hold no personal data: only character directions, made-up syllables and music descriptions.
- **Age.** The archived 2 May 2024 version required API users to be 18 or older. It also barred using the Services
  "as part of a website, application, or other service … directed towards or likely to be accessed by individuals
  under the age of 18". It could not be confirmed whether this clause is still in force.

**How we use the service.** We call it only at development time, from build tools. The game never calls the API,
and the audio is baked in. Even so, this clause matters for a children's app. **Before release, the owner should
confirm that the current terms allow shipping offline generated audio in a Kids-category app.** If they do not, the
code-synthesised S003 set remains the fallback.

**Watermark.** Google describes Lyria and Gemini audio as watermarked with SynthID. This was not verified here, and it
does not change how the audio is used.

**Cost.** No money was spent: all calls went through the owner's key. Call counts are in
`tools/audio/generated/manifest.json`.
