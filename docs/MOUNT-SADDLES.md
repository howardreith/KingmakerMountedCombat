# Saddles for the Bear, the Boar and the Riding Dog

Owner's order of 25 December 2026, after playing the alpha: the riders' split legs look too silly to release; once a companion is large enough
for its owner to ride, it wears a saddle and the rider sits in it. The Riding Dog's older pad is to be improved as well.

State: reviewed, and seen in the game on OLD LAPTOP for the first time on 25 December: the riders sit in it, at rest, walking and running (runs below). Branch `codex/mounted-combat-saddles`, on top of the left-handed riders (#138).

## What changes

- A Bear or Boar companion wears a saddle exactly while the size rule lets its owner ride it, mounted or not. The owner's own size counts, not a
  spell's: the saddle does not vanish because its owner is a wolf for a minute. An animal that shrinks loses it; a polymorphed animal has none.
  An owner with one of the few Small bodies for which no seat was ever measured cannot ride, but its animal wears the saddle too.
- A rider on a saddled Bear or Boar sits higher, thighs forward and shins down beside the coat.
- The Riding Dog wears the same saddle in place of the pad. Its riders keep their seat.
- The Horse and the Mammoth are unchanged.
- Drawing only. The rider's place for the rules, reach, profile identities and saves are untouched; nothing of the saddle is saved.

## How

- `Domain/SaddleFit.cs` cuts the saddle, its flaps, bags and bedroll out of the Horse's tack mesh (`horse_riding_equip`) and leaves reins, girth,
  bridle and stirrups. It lays that shape on another animal, pushes it outward where the coat is wider, fills the gap under the raised seat with a
  pad, and binds it to the seat's bone; only the lower ends of the flaps follow the nearest coat.
- `Integration/MountSaddleService.cs` reads the Horse's model from the player's own installation, once, and looks at its animals twice a second. Mesh,
  material and textures are copies of our own, because the game unloads a model's bundle with everything in it. **No game asset is in this repository
  or in the package.** The texture is drawn once and read back rather than copied inside the graphics card, so a reduced texture quality or a change of
  that setting should not spoil it; not tried in the game.
- The fit uses the animal's stored pose, so every view of one animal gets the same saddle. It lies along the back as the animal stands idle: the Boar's
  spine is turned 7 degrees between the two, the Riding Dog's 4.5. One fit per animal, rider size (Small or Medium) and
  animal size.
- If the Horse's tack or the animal cannot be read (another mod replaced the model, for example), one warning is logged, there is no saddle, and the
  rider keeps the older bareback seat, until the game is restarted. The Riding Dog then keeps its pad.
- The rider sits on the saddle as it is drawn in each frame, so the two stay together while an animal grows.
- Switching the mod off in the mod manager does not take saddles off animals already on the map, as before with the Riding Dog's pad. A restart does.

## Numbers

| | Medium rider | Small rider | Riding Dog |
|---|---|---|---|
| Saddle size, of the Horse's | 0.90 | 0.55 | 0.50 |
| Seat above the back | 0.30 of the size | 0.30 of the size | 0.05 |
| Hips above the seat | 0.30 of a thigh | 0.30 of a thigh | declared seat, unchanged |
| Hips behind the seat's dip | 0.06 of the size | 0.06 of the size | |

Thighs 30 degrees out and 35 down, shins 12 degrees back; a shin swings outward only as far as the measured coat needs, counted at the ankle, the middle of the
shin and the sole. A rider whose bent leg ends near the top of the back (dwarf, Halfling, Gnome) has its knees higher, at most level with the hip, and its boots
stand on the coat, its shins 32 degrees back. How high is worked out from its lengths on a level back and stays the same while the animal sways.
Boots lie along the back when it tilts. For these short riders the climb of the Boar's back toward its crest is counted as well, and a quarter as much for the Bear's shoulders, which rise in a claw swing.

Spread of the legs (angle between the lines from hip to foot, seen from ahead), from the measured rigs and coats:

| Pair | Bareback | In the saddle |
|---|---|---|
| Human on a Large Bear / Boar | 106 / 93 | 81 / 71 |
| Elf on a Large Bear / Boar | 99 / 86 | 79 / 74 |
| Half-orc on a Large Bear / Boar | 99 / 85 | 76 / 71 |
| Dwarf on a Large Bear / Boar | 143 / 119 | 66 / 49 |
| Halfling on a Medium Bear / Boar | 137 / 119 | 62 / 50 |
| Gnome on a Medium Bear / Boar | 119 / 107 | 69 / 62 |
| Gnome on a Large Bear / Boar | 146 / 124 | 73 / 59 |
| Gnome woman on a Medium / Large Bear | 120 / 148 | 75 / 81 |

These are computed from the rigs and the coats.

## Checks

- Unit tests `SaddleFitTests`: what the cut keeps, clearance, weights, refusals, legs of five bodies on two animals in three sizes, and the spread above.
- The committed fitting code was run on the installed Horse, Bear, Boar and Riding Dog models: no refusal, 750 vertices each, seat height and length exact, 0.0 degrees askew.
- Seat harness: a rider follows the saddle's height and returns to the bareback seat when the saddle goes.
- Every `observe seat` row of a Bear or Boar now measures the drawn saddle itself: length, height of its seat over the back and direction. `BarebackSeatChecks.ps1`
  requires it exactly when the size rule allows the owner, on every seated row and every row on foot that tests the rule, within 0.75 s of a change of size,
  and the hips at the drawn seat's height. The bounds on feet, knees, shins, skin depth and symmetry are the older ones, unchanged. Two seats of one pair are
  still compared within 1 cm, after taking off the saddle's rise along the tilted back.
- These readers no longer accept evidence from before the saddle; that belongs to the readers of its own commit.
- Measurements of an animal's coat leave the saddle out, also on the Riding Dog, whose older figures included its pad. **Leg against leather is measured
  nowhere**; only the pictures show it.

## Review

An independent Claude review of `e2b33c14` (25 December) found it safe for a first run and named ten points. Corrected: the repeat-seat check that would have
refused a rightly seated Boar rider, the 7 degree turn, checks that read the service's own numbers instead of the drawn mesh, a saddle left at the wrong size after a
failure, rider and saddle apart during growth, and the texture copy. Recorded above: the mod switched off, the unmeasured Small bodies.

A second independent Claude review, of `e2b33c14..7cf22115`, found no crash, no jump of a leg and no change for riders of other animals, and named four points:

- The unit test's bodies were rounded guesses, not the measured ones; the real Gnome sat 6 to 13 degrees wider than this file said. The measured ones are used now, and
  the table above is theirs.
- The height of a Gnome's knees followed the sway of the back, one up and the other down. It is now fixed for each rider, with a test.
- The test of the toes took its number from the code it checks. It has its own now, and so has the place of the hips.
- When a mounted animal grows, the saddle is remade for the final size at once while the drawn animal grows for about a second: a Halfling's seat drops by up to 7 cm
  and rises again. Left as it is; saddle and rider stay together.

Offline checks of `7cf22115`: build 161/0, unit tests 1,760/0, Fast 4/4, the native plan suite 1,175/0 (7.8 minutes, run by itself and so not in the work ledger).
Of `803ffcba`: unit tests 1,760/0, Candidate 9/9 (5.3 minutes), the native plan suite 1,175/0 (8.1 minutes, likewise outside the ledger).

## In the game

OLD LAPTOP, Mounted Combat's test fixture, Mounted Combat alone:

| Run | What | Result |
|---|---|---|
| 51857187260 `bearboar-bear-bodies`, `98089b44` | Five dwarf bodies and two humans on the Large Bear | **FAIL (checks)**, game PASS |
| 51857206067 `bearboar-boar-small`, `98089b44` | Halflings and a Gnome on the Boar, Medium and Large | **FAIL (checks)**, game PASS |
| 51858851264 `bearboar-bear-bodies`, `904315ff` | The same seven bodies, legs corrected | **PASS**; no point of any leg or boot in the Bear |
| 51858871956 `bearboar-boar-small`, `904315ff` | The same Halflings and Gnome | **FAIL (checks)**, game PASS: a Halfling's toes 8 cm deep standing, 12 cm at most while the Boar grew |
| 51859570851 `small-saddles`, `904315ff` | A Halfling on the Riding Dog in the Horse's saddle, at rest and riding; on the Horse, Large and Huge | **PASS** |
| 51860848509 `bearboar-boar-small`, `7cf22115` | The same Halflings and Gnome | **PASS**; toes at most 1.1 cm deep standing, 1.5 walking, 7.2 while the Boar grew |
| 51860866003 `bearboar-bear`, `7cf22115` | A dwarf on the Bear: rest, walk, run, turn, the Bear small again and large again | **PASS**; nothing in the Bear in any frame |
| 51861901465 `bearboar-boar`, `7cf22115` | A dwarf on the Boar: the same | **FAIL (checks)**, game PASS: the hips "too high" over the coat while the Boar ran uphill, its back at 35 degrees |
| 51863321385 `bearboar-bear-rigs`, `803ffcba` | Halfling and Gnome, ten bodies, on the Bear | **PASS**; nothing in the Bear |
| 51863339212 `bearboar-boar-rigs`, `803ffcba` | The same on the Boar | **PASS** |
| 51864344573 `bearboar-bear-grown`, `803ffcba` | A Halfling carried through the Bear's growth, and mounted again | **PASS** |
| 51864808964 `bearboar-bear-fight`, `803ffcba` | The Bear's attack on foot, then a dwarf's ordinary mounted attack | **FAIL (checks)**, game PASS: a boot 12.2 cm deep in one claw swing (limit 10, bareback 9.5), and a damage "without an attack" |
| 51865293922 `bearboar-boar-charge`, `803ffcba` | A dwarf's mounted charge on the Boar | **PASS**; a boot 9.6 cm deep at the impact |
| 51866201288 `bearboar-bear-fight`, `bddf762a` | The Bear fight again | **FAIL (checks)**, game PASS: a boot 11.7 cm deep in one moment of the attack |

- The saddle is right: length, height of the seat and direction as calculated to a millimetre and 0.0 degrees, drawn with the animal, its leather not black; it changed
  with the Boar's size and was there on foot. The humans and the Gnome sit well: no point of leg or boot in the coat.
- **The fault:** a dwarf's boots lay 8 to 13 cm in the Bear's back and a Halfling's 6 to 12 cm in the Boar's; it looked like standing on the animal. The legs were placed
  by the ankle, and the boot reaches further down. Corrected as described under Numbers, with the hips also moved back from the pommel. The readers' limits were not touched.
- What was left after that were a Halfling's toes in the Boar's rising back; corrected in `7cf22115` and seen to be right.
- **The check of the seat's height was wrong, not the seat.** It measured straight down from the hips, and on a back at 35 degrees that meets the lower coat behind the
  saddle. The reader now asks for the hips' exact place on the drawn saddle, in all three directions and within 1 cm (every recorded seat is within 0.2 cm); the old
  upper bound, about 6 cm above the calculated height, is dropped only on backs steeper than 20 degrees. Read again, 51861901465 is accepted and the five passed
  runs above it from `904315ff` on stay accepted; copies with the hips raised by 2 cm are refused, all of them. The recorded verdicts stand as they are.
- **The boot in the attack** was the toes. The first explanation, toes too far forward in the Bear's rising shoulders, was only a small part: with the feet drawn back
  (`bddf762a`) they still lay 11.7 cm deep. The feet kept the turn the game's animations give them, and those are made for a standing body: in a sword stroke the heel
  lifts and the toes point down. In the saddle a boot now keeps its sole along the back and points ahead or up to 35 degrees outward. (The commit `013a00cf` holds a
  first try that failed a unit test, a Gnome's spread of 90 degrees.)
- **The damage without an attack** was the Bear's own Rend, on foot, the first any run has met: both claws hit. The reader now admits exactly that, one delivery under
  the second hitting claw of one full attack, and refuses six falsified copies of it.

## Open

- In the game: fights, a charge, save and load, area change, other mods.
- A saddle for the Mammoth, after a look at its human rider in the game.
- Whether the owner wants the saddlebags and the bedroll. They come with the Horse's tack and are kept for now.
- Between a change of size and the next check (half a second) the saddle is the old one, grown or shrunk with the animal.
- Low and Medium texture quality, and changing it while playing.
