# Saddles for the Bear, the Boar and the Riding Dog

Owner's order of 25 December 2026, after playing the alpha: the riders' split legs look too silly to release; once a companion is large enough
for its owner, it wears a saddle and the rider sits in it. The Riding Dog's older pad is to be improved as well.

State: reviewed three times by Codex and twice by Claude; on OLD LAPTOP the riders sit in it at rest, riding, fighting, charging, growing and after a reload (runs below). The mod's
own code is that of `72287062`; what follows it changes checks and records. The coat under the seat lay 0.5 to 3.2 cm below the place the saddle was made for, also at 35 degrees. The owner
played alpha 2 on 25 December: "The riders look good. I accept the saddle appearance." That accepts the look; it is not a test of the cases listed under Open. Released in
[0.2.30](RELEASE-NOTES-0.2.30.md) (#144). Saddlebags, bedroll and front pad stay as they are.

The same saddle on six more stock companions is in development: [COMPANION-MOUNTS.md](COMPANION-MOUNTS.md).

## What changes

- A Bear or Boar companion wears a saddle, mounted or not, while its **current** size is at least one category above its owner's **natural** size. **The saddle does not promise
  that the owner can mount now.** On the [unreleased branch](CURRENT-SUPPORT.md#riders-mounts-and-pairs), an enlarged owner can ride if the animal is still larger. A polymorphed owner cannot ride.
  It is drawn that way so that it does not vanish because its owner is a wolf for a minute. An animal that shrinks loses it; a polymorphed animal has none.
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
- The rider sits on the saddle as it is drawn in each frame, so the two stay together while an animal grows. When another saddle replaces it, the rider moves over
  at 0.5 of the Horse's saddle per second, not in one frame: over in half a second for a Small rider and three quarters for a Medium one, also while the game is paused.
- Since [0.3.9](RELEASE-NOTES-0.3.9.md) a reduced rider can stay mounted when a companion gains or loses its saddle. The rider moves between the saddled and bareback
  poses in a quarter of a second. Mounting directly into either pose still places the rider immediately.
- Twice a second a Bear or Boar is looked at. One that shows another model gets a saddle fitted to that model, or none if there is no stored model to fit it to; other animals keep
  theirs. The Riding Dog's saddle is fitted once, when its tack appears, and is not looked at again.
- Switching the mod off in the mod manager does not take saddles off animals already on the map, as before with the Riding Dog's pad. A restart does.

## Numbers

| | Medium rider | Small rider | Riding Dog |
|---|---|---|---|
| Saddle size, of the Horse's | 0.90 | 0.55 | 0.50 |
| Seat above the back | 0.30 of the size | 0.30 of the size | 0.05 of the size (2.5 cm) |
| Hips above the seat | 0.30 of a thigh | 0.30 of a thigh | declared seat, unchanged |
| Hips behind the seat's dip | 0.06 of the size | 0.06 of the size | |

Thighs 30 degrees out and 35 down, shins 12 degrees back; a shin swings outward only as far as the measured coat needs, counted at the ankle, the middle of the
shin and the sole. A rider whose bent leg ends near the top of the back (dwarf, Halfling, Gnome) has its knees higher, at most level with the hip, and its boots
stand on the coat, its shins 32 degrees back. How high is worked out from its lengths on a level back and stays the same while the animal sways.
Boots lie along the back when it tilts, their soles flat on it, except for any roll the animation itself gives a foot. Left and right are told by the two hip joints, not by the back.
Outward a boot points at most 35 degrees; one that points behind its leg fades to straight ahead, without a jump. For these short riders the climb of the Boar's back toward its crest is counted as well, and a quarter as much for the Bear's shoulders, which rise in a claw swing.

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

These are computed from the rigs and the coats. On a **Huge** Bear, which needs a mod whose growth adds up (Call of the Wild), the back is so broad that a human still spreads
98 degrees and an elf 96; bareback it was more than 10 degrees wider.

## Checks

- Unit tests `SaddleFitTests`: what the cut keeps, clearance, weights, refusals, legs of five bodies on two animals in three sizes, and the spread above.
- The committed fitting code was run on the installed Horse, Bear, Boar and Riding Dog models: no refusal, 750 vertices each, seat height and length exact, 0.0 degrees askew.
- Seat harness: a rider follows the saddle's height and returns to the bareback seat when the saddle goes.
- Every `observe seat` row of a Bear or Boar now measures the drawn saddle itself: length, height of its seat over the back and direction. `BarebackSeatChecks.ps1`
  requires it exactly when the size rule allows the owner, on every seated row and every row on foot that tests the rule, within 0.75 s of the moment it looks,
  and the hips at the drawn seat's height. (How soon after a change of size is not measured: the plans wait some seconds first. By the code it is half a second.)
  Since the Codex reviews it also reads the live coat straight under the seat along the back's own upright, within 6 cm in the animal's own metres (9 on a Large, 14 on a Huge
  one, as the older check of the seat's place), so saddle and rider cannot float or sink together on a slope; and the middle of the saddle's blanket, which tells front from rear.
  Both are measured in observed rows only. In the frames between them the older bounds hold: hips at most 0.35 over the coat and the depth of legs and boots.
  It does so,
  and it measures the Riding Dog's saddle as drawn, where only its older pad had been measured. The bounds on feet, knees, shins, skin depth and symmetry are the older ones, unchanged. Two seats of one pair are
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

Codex (Astra) reviewed `7ac10357..157f6848` on the same day and named ten points, all accepted:

1. *The Rend rule of the reader accepted other damage.* It now asks for the Bear itself, 1d6 Physical as the game's own RendFeature has it, and two hits on two rolls linked both
   ways. Falsified copies of a recorded fight are refused.
2. *The new saddle of a growing animal moved the legs in one frame*, a Gnome's by 18 cm; the worst is a human's, 34. The rider now moves over: at most 6.4 cm in a frame at 60
   frames a second, the legs' own part of it within a sixth of a second. The test sweeps every body.
3. *A boot could snap by 30 degrees, and its sole end 11 degrees askew.* Two turns instead of one, and the turn fades out; tested around the whole circle.
4. *On a back rolled by 40 degrees both legs of a Gnome went to one side.* Each leg has its own side now; tested to 50 degrees.
5. *A replaced view could keep or get a saddle of another model's bones.* Checked at every fitting now. By code only, not tried.
6. *The spread of the legs was not tested on Huge animals.* It is now, with its own limit, see the table's note.
7. *The Riding Dog's saddle was never measured, only the pad it replaced.* Measured as drawn now, in `small-saddles` and in the companion-name evidence.
8. *Saddle and rider could float together on a steep back.* See Checks.
9. *The 0.75 seconds were claimed from the change of size.* Corrected under Checks.
10. *A texture that failed to copy left its material behind.* It is destroyed now.

Its second look, at the corrections (`157f6848..ad83c2a3`), found no blocker and seven points, all accepted:

1. One odd model would have taken the saddles off every animal of its kind, and a model changed in place was not noticed. Refusals now count for the model, or for the one animal.
2. A boot whose toes passed straight down was rolled over. It keeps facing ahead; tested past that point.
3. The saddle changed by a clock that runs on in a pause, the rider by one that stands still. One clock now.
4. The dog's coat could have been measured on its rider. Only the animal's own meshes count now.
5. The two readers of the dog's saddle had different limits. One rule for both (`scripts/runtime/DogSaddle.ps1`), and the older pad is refused.
6. The coat was the highest vertex nearby, and a saddle back to front looked right. Now the skin's own height under the seat, and the blanket's middle.
7. Rend was accepted before its hits. The order counts now, and fifteen cases stand in `Test-SaddleChecks.ps1`. Its bonus stays unchecked: the reader takes the recorded one.

A last look at `ad83c2a3..78d4bfe3` found no blocker and eight points. Corrected: an animal whose skeleton is replaced gets its saddle fitted again, a dog's body mesh that is missing
for a moment no longer ends its chance of a saddle, saddles fitted to unloaded models are destroyed, the cold record of the dog is the first one again, and three ways in which
values that are no numbers or have a fault passed a reader. Not changed:

- A boot whose toes point within 30 degrees of straight down **and** to the side turns over as they pass from ahead of the leg to behind it. The direction of the toes alone cannot
  tell the two apart there. No recorded pose is near it.
- The coat would be measured on a hidden second body of an animal. No animal with a saddle has one, and the game hides animals in the same way, so that a filter could lose real ones.

It also noted in its second look that the seat harness replaces the leg routine by a stand-in, so what turns the boots and tells left from right is covered by the unit tests of the
calculation and by the game runs only. The companion-names scenario was changed with its reader and has not been run.

Of `6aeb6692`: unit tests 1,762/0, Candidate 9/9 (7.4 minutes), the native plan suite 1,175/0 (13.7 minutes beside Candidate, outside the ledger). It is packaged and published, by the
owner's order, as the pre-release `v0.2.29-mounts-alpha.2` (ZIP `1715e82c`, DLL `d0dab93d`, MVID `2127a5be`); 0.2.29 stays the latest release. That file itself has not been started in the game.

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
| 51867660732 `bearboar-bear-fight`, `157f6848` | The Bear fight, boots flat | **PASS**; no boot in the Bear in any of 45 frames |
| 51867945878 `bearboar-boar-charge`, `157f6848` | The dwarf's charge on the Boar | **PASS**; a boot 1.9 cm deep at most |
| 51869188295 `bearboar-bear-rigs`, `157f6848` | Halfling and Gnome, ten bodies, on the Bear | **PASS** |
| 51869632965 `bearboar-boar-small`, `157f6848` | Halflings and a Gnome on the Boar, Medium and Large | **PASS**; a boot 2.3 cm deep at most, while the Boar shrank |
| 51873585480 `small-saddles`, `78d4bfe3` | A Halfling on the Riding Dog and on the Horse | **PASS** |
| 51873604626 `bearboar-bear-fight`, `78d4bfe3` | The Bear fight | **PASS** |
| 51874949875 `small-saddles`, `72287062` | The Riding Dog and the Horse again | **FAIL (checks)**, game PASS: the dog twisted and barked while it was measured, see below |
| 51875695562 `bearboar-boar`, `72287062` | The dwarf on the Boar: rest, walk and run uphill at 35 degrees, turn, smaller and larger again | **PASS**; a boot 3.8 cm deep at most |
| 51876528058 `bearboar-bear-grown`, `72287062` | A Halfling carried through the Bear's growth, and mounted again | **PASS**; 0.5 cm |
| 51877342032 `bearboar-bear-fight`, `72287062` | The Bear fight | **PASS**; 1.8 cm |
| 51877993726 `bearboar-boar-charge`, `72287062` | The charge on the Boar | **PASS**; 3.6 cm |
| 51878990329 `bearboar-boar-small`, `67df9538` | Halflings and a Gnome on the Boar, Medium and Large | **PASS**; 2.5 cm |
| 51879007246 `bearboar-bear-rigs`, `67df9538` | Halfling and Gnome, ten bodies, on the Bear | **PASS**; nothing in the Bear |
| 51879715923 `small-saddles`, `67df9538` | A Halfling on the Riding Dog and on the Horse, with the corrected reader | **PASS**; a boot 6.9 cm deep on the dog, whose riders keep their older seat |
| 51881201543 `bearboar-bear-bodies`, `67df9538` | Five dwarf bodies and two humans on the Large Bear | **PASS**; nothing in the Bear |
| 51880387326 `bearboar-cold` with `cav08-bearboar-cold-bear-save-04b`, `67df9538` | A mounted pair saved, then loaded in a fresh game | **PASS**, both steps |
| 51870341780 `bearboar-cold` with `cav08-bearboar-cold-bear-save-04b`, `157f6848` | A mounted pair saved, then loaded in a fresh game | **PASS**, both steps |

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
- **The barking Riding Dog.** Two checks judged the dog's movement, not the seat. Its saddle was 46 instead of 40 cm long, because the lower flaps follow the coat; its size is now read
  from the parts that are rigid on the back, more narrowly than before, and the whole length has more room. And the rider's hips were 11 cm beside the dog's own root, limit 10,
  while its back had swung 10 cm that way: on the dog the hips are now held to the middle of its coat, within 6 cm (here 1.4). Read again, this run and 51873585480
  are accepted, and copies with the rider moved 7 cm aside or the saddle a tenth larger are refused; older runs did not measure the saddle. The recorded verdict stands.
- **The damage without an attack** was the Bear's own Rend, on foot, the first any run has met: both claws hit. The reader now admits exactly that, one delivery under
  the second hitting claw of one full attack (narrowed further after the Codex review).

## Open

- In the game, with saddles: area change, turn-based fights, other mods (Call of the Wild included), and the changed companion-names scenario.
- A saddle for the Mammoth: left by the owner for separate consideration.
- Between a change of size and the next check (half a second) the saddle is the old one, grown or shrunk with the animal.
- Low and Medium texture quality, and changing it while playing.
