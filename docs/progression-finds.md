# Magnifier finds: the final list (progression plan P2)

Status: **settled for P3 and P4, 2026-12-07.** Settles the first list of `docs/progression-plan.md` §3.4 under its
rules: at least 1.5 m from every case 01 clue and hint area, not in a paused street extra's zone, none in case 01's
reserved looks (star shapes, silver glitter, pointy boots), crowd exclusion as for clues, no finale spoiler. Added here
from `docs/living-street.md` §3.4 rule 6: no Players' puppet motif before its case (owl, fox, moth, moon, bell), and
from the season outline (proposal §3.3): nothing of a later case's answer or showpiece (roof lamps and lane posts in
02, kites and the moth in 03, the bell in 04, flour prints and the fox in 05–07) and nothing on Mr. Vale's bench,
path, sweets or watch, nor a hat, a song or a bell (the finale's memories). Strings: `LocalizationKeys.Season.LensFinds`;
the key's last part is the spot ID (`lens.find.<id>`). `SeasonStringsTests.FindsStayClearOfCluesAndTheFinale` checks
the words. Positions are P3's and P4's to settle against their placement tests.

## Resumo para o dono

Com a lupa, a criança acha oito coisinhas, todas vivas ou da natureza, quase todas na rua oeste, no beco e nos
quintais de trás, onde o caso 1 não acontece: formiguinhas carregando um docinho, um caracol dormindo, uma gota de
chuva numa folha, uma corujinha entalhada no teatrinho da Tia Kit, uma joaninha, uma abelhinha dormindo numa flor,
cogumelinhos e um sapinho embaixo do degrau do galpão. Nenhuma parece pista, nenhuma fica perto do Sr. Vale ou das
portas onde as crianças pedem doce, e nada é contado para a criança.

## The list

Every spot also keeps the crowd rule of clues (`living-street.md` §3.4 rule 3): at least 1.5 m from every walker
route, door trip and stand point (`CrowdRoutes.Street`; the west round walks the lane's lines at z ±1.6, crosses at
x −41.4 and queues at the saltbox's, the cedar house's and the Hallorans' stoops). That is why no find sits at a
front door, on a porch step or on a door wreath: every front door on the street is a treat door. The translator
contexts describe the thing, not the place, so P3 and P4 can move a spot without a string change.

| Spot ID | What the child sees (en / pt-BR) | Where (P3 and P4 settle the exact point) | Why it is clear |
|---|---|---|---|
| `ants` | Tiny ants! They're carrying a sweet. / Formiguinhas! Carregando um docinho. | the south kerb at the west lane's far end, about (−44.5, −2.6), past the round's turn | the west lane takes no part in case 01 (case01-lantern.md §3); about 3 m from the turn line, away from the bend's lamp and pumpkins on the north side; ants and a sweet are no reserved look |
| `snail` | A snail, all curled up. Fast asleep! / Um caracol, todo enroladinho. Dormindo! | the side alley's planter wall, halfway down (z about −9), on a stone, not on its small pumpkins | the alley takes no part in case 01 and no walker route enters it; moved off Mr. Fogg's gate (gates are case 01's clues: side gate, garden gate); the first list's lantern simile is dropped (the lantern is the case's object) |
| `leaf_cup` | A raindrop in a curly leaf. A tiny cup! / Uma gota de chuva numa folha. Um copinho! | on the lawn of the cedar house's back garden, by its water butt or fence | replaces "a mouse's tiny door": Nana Pearl says the giver was "quick as a mouse", and the magnifier survives a Replay, so a mouse door could read as the answer; a raindrop is water, not silver glitter; the west gardens are far from June's route (garden gate to side gate, x 5.6 to 39) |
| `owl_crest` | A tiny owl, carved in the old wood. / Uma corujinha entalhada na madeira velha. | the old wooden base of Aunt Kit's owl booth, on the side turned away from Mr. Vale's bench | the owl is case 01's own Players' motif, already shown in its ending and seed, so it spoils nothing; the booth is Kit's, not Vale's. **Placement requirement, not yet measured:** at least 1.5 m from the bench, Vale's seat, the bench-to-door sightline and the case block's walker routes, and out of the bench view and window view shots (D43) |
| `ladybird` | A ladybird on a leaf. Red with black spots! / Uma joaninha numa folha. Vermelha de bolinhas pretas! | a fallen leaf in the saltbox's back garden | moved off "a pumpkin stalk by the lane": pumpkin is Bea's costume theme (reserved look), the case's prints lie in a pumpkin bed and pumpkin carving is a paused extra; no walker route; spots are never counted |
| `bee` | A bumblebee, asleep in a flower. Shh! / Uma abelhinha dormindo numa flor. Psiu! | a flower in the side alley's raised planter, on the other wall from the snail | replaces "a moth asleep on a lamp post": the moth is a Players' motif before its case (Theo's moth kite, case 03) and lamp posts are case 02's (Mrs. Ortega lights them); bumblebee is an allowed crowd costume, not reserved |
| `mushrooms` | Tiny mushrooms! Like little umbrellas. / Cogumelinhos! Parecem guarda-chuvinhas. | the west lane side of the heart's west hedge, south of the gap, about (−22, −6) | replaces "a child's chalk drawing on the Green's path": the Green holds the star scraps clue and its hint area, and a drawing is the case's seed (June's drawing); about 5 m from the round's first node (−24.2, −1.6); the hedge stands between it and Bea's corner |
| `frog` | A little frog under the step. It blinked! / Um sapinho embaixo do degrau. Ele piscou! | under the garden shed's door step, (−9.65, −20.65), in the yard behind the patch | replaces "an old Night of Lanterns ticket in a fence crack": a lost ticket is a question with no answer, it points at the finale's festival, and Pip's front fence is where the bench shot pans and the string segments hang; the shed is about 15 m from the prints in Pip's pumpkin bed, west of June's route, and no walker enters the yards |

Not used anywhere: front doors, stoops and porch steps (treat doors); the Hallorans' house (the party house, a paused
extra) and the cider table and steps at the bend (case 02's opening); the backyards on June's route (from the east
garden gate to Pip's side gate); Pip's yard, porch and front fence; the Green (clues, the lantern table, the mask
maker's corner); the east lane by Nana Pearl's door and the garden gate; the plaza round Vale's bench.

**Hide and seek** (a paused extra, `living-street.md` §4.7) will hide June in the backyards, the alley and the Green;
its spots are not chosen yet. When it is designed, its spots keep 1.5 m from these finds, so a child looking for June
never takes a find for her.
