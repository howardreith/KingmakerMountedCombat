# Left-handed riders on the Horse and the Mammoth, 25 December 2026

**Released in [0.2.30](RELEASE-NOTES-0.2.30.md) (#138), with the depth misses below still open.** Owner's decision of 25 December: fix left-handed Medium riders on both animals. Its own pull request, stacked on #137 (the dwarf's seat), so
that one can merge without it.

## What was wrong

The game draws a left-handed character as a mirror image of the same body, so the bones it calls left stand on the right. The two older
seats hold fixed numbers measured on a right-handed human, and those did not follow. In the released mod, measured in the game:

| Left-handed human | Hips beside the middle | Legs | Boot inside the animal |
| --- | --- | --- | --- |
| Horse (run 51758744157) | 0.36 m to the right; right-handed 0.02 | both on the right side | 0.03 m |
| Mammoth (run 51758767354) | 0.03 m, as right-handed | crossed | 0.20 m; right-handed 0.01 |

Every other race with longer legs (aasimar, tiefling, half-elf, half-orc, elf) uses the same seat and had the same fault.

## What changed

- **The Horse's sideways correction** (0.19 m) goes to the other side under a left-handed rider. It undoes how a standing body leans off
  its own middle, and a mirrored body leans the other way.
- **The leg targets** of the fixed poses go to the other side with the legs. Small riders had this already; it is now one rule for
  everybody, and the switch that kept it from Medium riders is gone.
- **The Horse's calibration notice** names the correction really used. For right-handed riders its text is the same.

Drawing only: the place for the rules, the profile names and saves are what they were. The game rebuilds a character's view when its
hand changes, so the hand is read where the seat is made and where the legs are placed.

Not touched: Bear, Boar and a dwarf's seat take each leg's side from the live hip; Small riders' seats have no sideways number.

Code: `MountedRiderLegPoseProfile.On` and `Mirror`; `MountedRiderPoseAdapter.IsMirrored`, `OwnSide` and `AppliedSeatCorrection`.

## Offline

- Candidate 13 of 13 on `fa89b8ef`. After it only the two left-handed plans, one comment of their reader and records changed: Fast 4 of 4 and the plan
  suite 1175 of 1175 on `7c6ada31`; the checks after the last change of the watch are in the pull request's text.
- The real attach code in a stand-in scene, 28 of 28: a left-handed rider is the exact mirror of the right-handed one on both animals, and
  that one's numbers and notices are those of the released code. On the released code the two new cases fail with the game's own error: the
  hips at 0.36 m instead of 0.02 m.
- The reader's own test, 48 of 48 (`scripts/Test-LeftHandSeatReader.ps1`): it refuses both stored measurements of the released seat, accepts
  the right-handed twin and a true mirror image, and refuses each bone moved by 1.2 cm on each axis.

## Measured in the game, after the correction

OLD LAPTOP, five runs per animal of one seat code (the mod's seat files are the same in `b0da3c37`, `ca1d0736`, `0fd582bf`, `7c6ada31` and `7ac10357`).
Centimetres; "in" is how far the drawn boot lay under the animal's drawn skin, one number per run.

| | Hips beside the middle, right / left | Boot in, standing: right | left | Boot in, ride and sword strike: right | left |
| --- | --- | --- | --- | --- | --- |
| Horse, human | 2.0 / -2.0 | 13.0, 10.6, 10.6, 13.1, 9.9 | 13.2, 13.3, 13.4, 13.0, 13.4 | 14.0, 13.9, 13.9, 13.9, 13.8 | 14.7, 13.8, 15.5, 14.8, 13.8 |
| Horse, elf | -0.3 / 0.3 | 7.9, 7.7, 7.7, 7.8, 8.4 | 6.9, 6.9, 6.8, 6.8, 7.0 | 11.2, 11.1, 12.5, 11.1, 13.3 | 12.2, 13.7, 12.3, 11.8, 11.7 |
| Mammoth, human | 2.6 / -2.6 | 1.7, 1.4, 6.8, 7.1, 1.9 | 1.7, 1.9, 0.8, 1.7, 1.1 | 17.7, 17.6, 19.9, 16.1, 16.7 | 18.0, 17.5, 21.2, 17.9, 21.1 |
| Mammoth, elf | 3.0 / -3.0 | 0, 0, 0, 0, 0 | 0, 0, 0, 0, 0 | 14.3, 13.6, 12.1, 18.0, 17.4 | 13.9, 14.7, 13.6, 12.8, 11.0 |

- **Mirror image: met in every case that was judged.** Every named bone lay within 1 cm of the mirrored place, both legs were drawn, and in no sampled frame were both
  legs on one side. Not judged: the Horse run that ended early, the rides and strikes of the last Horse run (too few frames), and one elf looked at before
  its seat had settled. The hips read the same in all of them.
- **Boots no deeper than right-handed: met over all runs together, not in every single run.** The deepest moment of all runs differs by at most
  0.3 cm standing (limit 1) and 1.5 cm in a ride or strike (limit 2). The shins are within the same limits. A single watch of one unchanged seat
  varies by up to 6 cm, because the animal's rare idle moments and the kind of strike differ, so one run can pass or fail by chance.
- **One difference is real, though small.** On the Mammoth, in the ride and strike, the left-handed human's shin lies 9.0, 6.7, 9.6, 8.8 and 12.2 cm deep, the
  right-handed one's 2.9, 5.4, 11.0, 4.0 and 4.9: 9.3 against 5.6 on average, and deeper in four of five runs. The deepest moments of all runs (12.2 and 11.0) stay within the limit, so
  the sentence above is true of them, but it hid this. The cause is not known; at rest there is no such difference.
- The right-handed human sits where the released mod puts it, within 1 cm; the elf has no stored released seat, and is covered by the
  unchanged numbers offline. A left-handed dwarf on both animals and a left-handed Halfling on the Horse sit as before.

**The deep boots are the released seat's, on both hands.** It leaves a human's boot 13 cm in the Horse at rest and about 20 cm in the Mammoth at
the end of a sword strike. That had not been sampled before. It is not part of this correction and is not changed.

## How the two hands are compared

Every named bone (pelvis, hips, knees, feet) of the left-handed rider against the mirrored place of the same bone of the same body
right-handed, measured from what the seat hangs from: on the Horse the live Chest bone, on the Mammoth the rider's own root. Limit
1 cm sideways, up and along the animal.

One allowance, on the Horse only and only along the animal. That seat settles once per mounting on the standing pose of the moment, and
the same right-handed human settled anywhere between 1.4 and 2.5 cm behind the Chest in the stored runs. The difference both riders report
is taken out before the 1 cm limit; with it the two may lie at most 2 cm apart there. Sideways the stored runs differ by 0.3 mm.

Boots and shins are compared as the deepest moment of a watch, equally long for both hands: sixteen seconds of standing (1 cm), and a ride, a strike
and six seconds after it (2 cm). The two limits never changed. The watch did: eight seconds and none after the strike at first, then twenty and
eight (too long for the game's 480 s with this many riders), then sixteen and four (too few frames after a short strike). The present six
seconds have not run in the game. **A single run of these two plans is not a verdict on the boots; compare several, as in the table above.**
Whether the check itself should do that is the reviewer's to say; it was not changed to get a pass.

## Review

An independent Claude reviewer read `4d31ba3b` on 25 December, before any game run. **The seat code: no defect.** No double
mirroring, no other offset that would need a mirror, no change for right-handed, Small, bareback or dwarf riders, nothing in saves.
**The readers: not fit to run.** Corrected since: the default Halfling's own profile name; a skin proof asked where none was recorded (it
now is); single-frame boot depths; the Horse's settling; the hips measured from the seat, not from the swaying root. The corrected checks accept
all 16 right-handed male humans of the stored runs and refuse both left-handed ones.
A second look at the corrected readers and samplers (`b0da3c37`) ended with "may run in the game". The first run of this build came after it.

## Runs on the final build

"Alone" is the base game with Mounted Combat as the only mod. "All mods" is that machine's whole mod folder: on OLD LAPTOP Mounted Combat and eleven
more, Call of the Wild and Races Unleashed among them; on DATA the owner's 17. The lists come from the game's own loader record; those of the two
runs on `0fd582bf` were overwritten by the next run on the laptop before I read them, and are what that plan always uses. Each machine compiles its own DLL.

**With main's release 0.2.28 merged in.** The mod's source is the same in all four commits.

| Run | Machine | Commit | Mods | Result |
| --- | --- | --- | --- | --- |
| 51822069482 `left-horse` | OLD LAPTOP | `ca1d0736` | all mods | **FAIL (checks)**, game PASS: shin at rest 9.4 against 7.9 cm, the elf's boot in the strike 13.7 against 11.1, and the elf's seat had not settled when looked at. The dwarf and Halfling controls passed |
| 51831408517 `left-horse` | OLD LAPTOP | `0fd582bf` | all mods | **FAIL**: my longer watch passed the game's 480 s; the last three controls were not reached |
| 51834640894 `left-horse` | OLD LAPTOP | `7c6ada31` | all mods | **FAIL (checks)**, game PASS: all standing cases and controls pass; after the strikes 35 and 36 frames instead of 40, my shorter watch |
| 51822086650 `left-mammoth` | OLD LAPTOP | `ca1d0736` | all mods | **PASS**, 9 cases |
| 51831433881 `left-mammoth` | OLD LAPTOP | `0fd582bf` | all mods | **PASS**, 9 cases |
| 51834660882 `left-mammoth` | OLD LAPTOP | `7c6ada31` | all mods | **FAIL (checks)**, game PASS: shin in the strike 8.8 against 4.0 cm; in the other runs the right-handed one read 8.6 to 11.0 |
| 51823563224 `small-saddles` | OLD LAPTOP | `ca1d0736` | all mods | **PASS**, 3 cases |
| 51824832156 `dwarf-horse`, 51825555850 `dwarf-mammoth` | OLD LAPTOP | `ca1d0736` | alone | **PASS**, both |
| 51827171506 `medium-legs`, 51827189520 `saddle-legs` | OLD LAPTOP | `ca1d0736` | all mods | **PASS**, both |
| 51827819488 `bearboar-bear-bodies`, 51828541697 `bearboar-boar` | OLD LAPTOP | `ca1d0736` | alone | **PASS**, both |
| 51829578226 Bear saved, loaded fresh, carried to another area | OLD LAPTOP | `ca1d0736` | alone | **PASS**, 2 of 2 steps |
| `cav08-plan-dwarf-mammoth-03` | DATA | `fa89b8ef` | alone | **PASS** |
| `cav07-plan-dwarf-horse-04` | DATA | `fa89b8ef` | all mods | **PASS** |
| `cav07-plan-dwarf-mammoth-04` | DATA | `fa89b8ef` | all mods | **FAIL, no game started**: a remote desktop session closed in that moment |
| `cav07-plan-dwarf-mammoth-03` | DATA | `fa89b8ef` | all mods | **PASS** |

**With main's release 0.2.29 merged in**, `7ac10357`, the top of this stack. Candidate 14 of 14, plan suite 1175 of 1175.

| Run | Machine | Commit | Mods | Result |
| --- | --- | --- | --- | --- |
| 51850487832 `left-horse` | OLD LAPTOP | `7ac10357` | all mods | **FAIL (checks)**, game PASS: the human's shin at rest 9.5 against 7.9 cm, and the right-handed elf's seat had not settled when looked at |
| 51850507070 `left-mammoth` | OLD LAPTOP | `7ac10357` | all mods | **FAIL (checks)**, game PASS: the human's shin in the strike 12.2 against 4.9 cm |
| 51852198407 `dwarf-horse`, 51853677589 `dwarf-mammoth` | OLD LAPTOP | `7ac10357` | alone | **PASS**, both |
| 51854559708 `bearboar-boar`, 51855580511 `bearboar-bear-bodies` | OLD LAPTOP | `7ac10357` | alone | **PASS**, both |

`small-saddles`, `saddle-legs`, `medium-legs` and the Bear's save and reload were not repeated here: the owner's saddles for the Bear and the Boar go on top of this stack, and they run there.
The Bear's reload was sent once and never started (GitHub Actions was off at that moment).

**Before that release was merged in** (`b0da3c37` and `4214aa7b`, one mod source):

| Run | Machine | Commit | Mods | Result |
| --- | --- | --- | --- | --- |
| 51810963076 `left-horse`, 51810998025 `left-mammoth` | OLD LAPTOP | `b0da3c37` | all mods | **PASS**, 11 and 9 cases |
| 51812530731 `small-saddles` | OLD LAPTOP | `4214aa7b` | all mods | **PASS**, 3 cases |
| 51814416115 `dwarf-horse`, 51815642087 `dwarf-mammoth` | OLD LAPTOP | `4214aa7b` | alone | **PASS**, both |
| 51818231031 `medium-legs`, 51818248864 `saddle-legs` | OLD LAPTOP | `4214aa7b` | all mods | **PASS**, both |
| 51819406399 `bearboar-bear-bodies`, 51820370249 `bearboar-boar` | OLD LAPTOP | `4214aa7b` | alone | **PASS**, both |
| `cav08-plan-dwarf-horse-04` | DATA | `b0da3c37` | alone | **PASS**, 11 cases |

## The comparison since 26 December

The mixed results above compared the deepest moment of one watch with the deepest moment of another. The animal's idle and one strike are never the
same twice, so either hand could "fail". Released 0.2.30 has the seat unchanged; only the measurement is new:

- **Depth**: in every measured frame the rider's own legs and the same legs mirrored are held against the same drawn skin. Both riders' frames count
  for both hands, standing, riding and fighting each on its own. The left hand's deepest moment may be 1 cm deeper than the right hand's at rest and 2 cm in motion, and neither may be deeper than
  the released seat ever was, rounded up to a centimetre, and that margin. Its middle frame, three in four and nine in ten may be 2 cm deeper. A shallower left hand is never refused. Single frames are not held
  against each other: the animal leans, and in a stored run (51920562211) the right-handed rider's boot was up to 3.7 cm deeper than its mirror image in one
  frame and 3.6 cm shallower in another.
- **Bones**, in metres of the world also on a grown Mammoth: the hips (from the place the seat hangs from), knees, feet and toes. Standing and riding, on
  every second frame, each pose of one rider must be the mirror image of a pose its twin had in the same animation: 1 cm, toes 2 cm, hips 2 cm up and
  along the animal. A pose that falls between two samples of the twin is held against the twin at the same moment of the animation. **A blow is compared as a whole**, on every frame, at the same moments of its animation, with a whole blow of the twin,
  over the time both were seen; what one of them alone was seen doing at either end is not compared.
- An animation only one of the two played proves nothing: it is named, and a watch with more than 5 of 100 such poses is unproven.
- Every mounted attack must have been watched from well before its roll to after it, in the blow's own animation.
- A frame counts only when every skin of the animal and of the rider's legs could be read.

What this cannot show: a leg whose bones are right and whose drawn skin alone differs from hand to hand. Each body is held against its own mirror image, so that
difference would go unseen however long it lasts. The bones are compared between the two riders, the skins are not.

- Shorter plans, far from the game's 480 seconds: `left-horse` and `left-mammoth` (the human pair, the dwarf, the Halflings),
  `left-horse-elf` and `left-mammoth-elf`, and `left-horse-order` and `left-mammoth-order` with the **left-handed human first**.

`scripts/Test-LeftHandSeatReader.ps1` holds 160 made-up cases. Five independent reviews found the holes this closes. 

### First run of the comparison: the Horse, left-handed human first

OLD LAPTOP, 51927239705 `left-horse-order` on `6d6804cf`, all mods: **FAIL (checks)**, game PASS.

| Horse, human, the same frames for both hands | Left-handed | Right-handed |
| --- | --- | --- |
| Boot, standing (85 frames of the left-handed rider) | **13.4 cm** | 10.2 |
| Boot, standing (84 frames of the right-handed rider) | **13.4 cm** | 10.2 |
| Shin, standing | **9.4 and 9.5 cm** | 8.0 and 8.0 |

- **At rest the difference is real.** Both riders' frames say the same, and so did two of the older runs (shin 9.4 and 9.5 against 7.9). The Horse stood in one idle
  animation (`Idle02`) all the time. The two seats are exact mirror images; the Horse is not the same on both sides. The right-handed hips sit 2.0 cm to
  one side of its middle, and the mirror image sits 2.0 cm to the other, where that animation is fuller. Nothing is deeper than the released seat's deepest boot.
- **In the ride and the fight the deepest moments agree**: boots within 1.0 cm, shins within 1.1.
- The other refusal was the check's own: a toe that moves 14 cm between two samples was compared with samples only. The poses it stored
  all have their counterpart under the present rules, and its six blows match over the time both riders were seen. The run itself lacks fields the present check
  requires (the place question, the animation of each look), so it cannot be read as a whole again.

### Second run, with the question about the place: no change of the Horse's seat

OLD LAPTOP, 51945301534 `left-horse-order` on `f365e4fe`, all mods: **FAIL (checks)**, game PASS. The difference at rest is there again, in the same size. Every
frame of both riders now also says how deep a left-handed body would lie at the right-handed one's own place, not the mirrored one. Centimetres; the two
numbers of a cell are the middle and the deepest of all frames of the left-handed rider.

| Horse, human | Left-handed now | Right-handed | Left-handed at the right-handed place |
| --- | --- | --- | --- |
| Boot, standing | 10.8, 13.4 | 9.2, 10.0 | 9.7, 10.1 |
| Shin, standing | 7.7, 9.5 | 6.8, 7.9 | 6.8, 7.7 |
| Boot, riding | 10.5, 12.1 | 10.6, 13.9 | 11.6, **14.6** |
| Shin, riding | 7.1, 9.7 | 7.3, 9.6 | 6.9, 10.8 |
| Boot, fighting | 10.7, 14.0 | 9.9, 14.0 | **14.5, 15.8** |
| Shin, fighting | 7.7, 9.7 | 7.6, 9.6 | **11.2, 12.8** |

Counted over the frames of both riders, moving the left-handed seat to that place would change:

| Horse, human, both riders' frames | Now | At the right-handed place | Change |
| --- | --- | --- | --- |
| Boot, standing, deepest | 13.4 | 11.8 | -1.6 |
| Shin, standing, deepest | 9.5 | 7.7 | -1.8 |
| Boot, fighting, middle frame | 10.8 | 13.7 | **+2.8** |
| Shin, fighting, middle frame | 7.7 | 11.1 | **+3.4** |

The cost falls on the combat stance between the blows (208 of the 246 fighting frames); over the 24 frames of the sword's own swing the middle change is +0.6 cm for the boot and -0.4 for the shin
(single frames up to +2.1 and +4.1).
**A small gain while standing against a larger loss in every fight is not better, so the seat stays as released.** The animal differs from side to side by its pose,
not by one constant offset.

What is left is a known, small difference: standing still, a left-handed human's boot lies up to 13.4 cm in the Horse and a right-handed one's up to 10.2. Other remedies were not
tried: a sideways shift only while the Horse stands in that idle animation (it would still lie 1.6 cm deeper, and slide 4 cm sideways whenever the Horse starts or
stops), or new leg targets for both hands, which changes the released right-handed picture. Either is the owner's to decide and needs new pictures.

**The bones are not a full match in this run:** 6 of 301 left-handed and 4 of 366 right-handed poses of the fight have no counterpart within the limits. Nine are of the rider's slow
walk with the sword drawn, before the first blow (toe 2.6 cm off where 2 are allowed; the twin's slow walk was drawn in only 13 poses), one of the combat stance (frame 5204). All six blows match. The first run had none like it.

### The Mammoth, left-handed human first: the deepest moments of the left hand exceed the right hand's by 0.4 cm at most

OLD LAPTOP, 51947860519 `left-mammoth-order` on `f365e4fe`, all mods: **FAIL (checks)**, game PASS. Deepest moment in centimetres, the same frames for both hands:

| Mammoth, human | Frames of | Left-handed | Right-handed | Left-handed at the right-handed place |
| --- | --- | --- | --- | --- |
| Boot, standing | left, right | 1.8, 0.9 | 1.7, 5.6 | 3.1, 6.1 |
| Boot, riding | left, right | 0, 0 | 3.8, 2.2 | 4.1, 2.6 |
| Boot, fighting | left, right | 21.5, 20.9 | 21.1, 20.5 | 19.0, 18.4 |
| Shin, fighting | left, right | 11.8, 10.2 | 11.9, 10.2 | 14.1, 12.3 |

The shins are clear of the skin while standing and riding. **The earlier "left-handed shin deeper in the strike" did not come back** in frames measured for both hands; it was one
strike held against another. Standing and riding it is the right-handed boot that lies deeper, by 3.8 cm at most. No change of the Mammoth's seat. The 21 cm at the end of a strike are the
released seat's on both hands, as before. Single frames differ more, in both directions (frame 5202: left-handed boot 3.1 cm deeper), as on the Horse.

What the check refused, and what remains after its corrections:

- *Not watched*: it knew only the one-handed sword's animation. This rider swings a two-handed one, `Human_2H_slashing_sword_attack`. Corrected; every roll has its blow. The game's own recorder
  had the same gap and kept these blows on every second frame only; corrected for later runs.
- *Hips 2.9 cm apart in the first look*: that look caught one rider in a rare leaning idle and the other in the normal one. The second look of the same mounting agrees within 4 mm. Only when the two
  animations are named and differ may a difference of place be judged by the second look.
- **Still failed, the bones in the fight:** 7 of 377 left-handed and 9 of 330 right-handed poses have no counterpart, and three of the six blows have none: one is a second kind of swing the
  twin never made (`..._attack_02`), two lie 2.9 cm off along the hips where 2 are allowed.
- **Unproven, standing:** 34 of 264 poses are of the rare idle, which the twin never played.

None of this shows a leg that lies deeper, and none of it is a pass: that the two hands move alike in a fight on the Mammoth is not proved. The check is not loosened for it.

### The elf pair on both animals: no deeper left-handed

OLD LAPTOP, 27 December, both on `e34f57bb`, all mods: `left-horse-elf` 52112916910 and `left-mammoth-elf` 52114697932, each **FAIL (checks)**, game PASS.
Right-handed elf first. Deepest moment in centimetres over all frames of both riders:

| Elf | Boot, left / right | Shin, left / right |
| --- | --- | --- |
| Horse, standing | 7.4 / 8.3 | 0 / 0 |
| Horse, riding | 9.2 / 9.1 | 0 / 0 |
| Horse, fighting | 10.9 / 10.6 | 0 / 0 |
| Mammoth, standing | 3.5 / 9.0 | 0 / 0 |
| Mammoth, riding | 0 / 2.8 | 0 / 0 |
| Mammoth, fighting | 13.8 / 14.6 | 0 / 1.7 |

The human's 3.2 cm on the standing Horse is not there on the elf. In the Horse's fight the middle frame of both riders is 1.5 cm
deeper on the left hand (9.1 against 7.6), inside the 2 cm allowed.

The check compares the poses first and stops where they differ, so it never came to the depths of the refused phases. Its depth rules, run alone on the stored frames,
accept five of the six. The sixth is the Mammoth, standing: there the **right-handed** boot is 9.05 cm deep, where the released seat's deepest plus the margin allows 9.0. That number is
the mirrored leg in a frame of the left-handed rider; the right-handed elf's own boots stayed clear in all 87 of its frames.

What the check refused:

- *Horse:* 3 of 154 left-handed and 1 of 183 right-handed poses of the fight have no counterpart. The one it names for each hand is of the slow walk with the sword drawn, as in the human's second run.
- *Mammoth, fight:* 7 of 146 and 7 of 147 poses have no counterpart. The one it names for each hand is of a short animation (`Human_1HSlashing_MainHand_WaistIC`) of which each rider was
  measured in a single frame, so there is nothing else to compare it with.
- *Mammoth, standing:* the first look finds the pelvis 1.26 cm off along the animal, where 1 is allowed. Both were in `Human_Idle`, but 4.5 and 11.1 seconds into it, and that
  idle rocks the rider: the left-handed elf alone moved by the same 1.3 cm between three looks. The check compares the two looks without regard to the
  moment of the animation. It was not changed, and the run stays a failure.

### Verdict

Left-handed less right-handed at the deepest moment, all frames of both riders, in centimetres (boot / shin; more than 0 is deeper on the left hand):

| | Standing | Riding | Fighting |
| --- | --- | --- | --- |
| Horse, first run | **+3.2 / +1.4** | -0.5 / -0.1 | -0.1 / +0.7 |
| Horse, second run | **+3.2 / +1.5** | 0.0 / -0.1 | -0.1 / +0.1 |
| Mammoth | -3.8 / 0.0 | -3.8 / 0.0 | +0.4 / -0.1 |
| Horse, elf | -0.9 / 0.0 | 0.0 / 0.0 | +0.3 / 0.0 |
| Mammoth, elf, 52114697932 (**not comparable**) | -5.5 / 0.0 | -2.8 / 0.0 | -0.8 / -1.7 |
| Mammoth, elf, 52169418827 (seat repaired) | 0.0 / 0.0 | 0.0 / 0.0 | +0.7 / 0.0 |

**The elf's first Mammoth row says nothing about the hands.** The two elves did not sit at one place: the right-handed one stood 0.151 behind the animal's root, the left-handed one
0.049, about 15 cm farther forward in the world. That is another fault of the released mod, found on 27 December: the Mammoth's seat was taken from its back in the frame of
mounting, swinging or not (`docs/MAMMOTH-SEAT-PLACE.md`, draft #156). The check measures each leg from the rider's own root and does not see it. In the human's run both
sat within 0.4 cm of each other, so that row stands.

**Run again with that seat repaired** (`left-mammoth-elf` 52169418827, OLD LAPTOP, all mods, candidate `68474265`): both elves at exactly the same place. Standing and riding no boot
or shin lies in the coat on either hand; in the fight the boot goes 15.2 cm in left-handed and 14.5 right-handed at worst. Game PASS, **checks FAIL** for the two known reasons: at the first look the
pelvis is 1.21 cm off along the animal (limit 1), in the idle that rocks the rider, and 3 of 413 fighting poses have no counterpart.

In the Horse's fights the left-handed boot's middle frame is 1.4 and 1.3 cm deeper, inside the 2 cm allowed.

**Both released seats stay.** At their deepest measured moments, the left-handed human's standing boot and shin lie about 3.2 cm and 1.5 cm deeper in the Horse. The measured
phase statistics showed no excess left-handed depth beyond the chosen limits in motion or on the Mammoth. Some pose comparisons failed and others remain unproven. None of the six
runs passed. No clearly better adjustment was demonstrated.

Five independent reviews; the last recomputed every number of the human's rows from the stored frames. The elf's rows came later and were not
reviewed; the same script gives the human's rows again. The recorder's and the reader's last corrections ran in the game with the elf.

## Pictures

In `C:\Dev\KingmakerMountedCombatLab\analysis-cache\dwarf-seat-20261225\pictures\`, beside the dwarf's `before-after.jpg`:

- `left-handed-horse.jpg`: the left-handed human before and after, and the right-handed one, from both sides.
- `left-handed-mammoth.jpg`: the left-handed human and elf after, and the right-handed human. **There is no "before" picture for the Mammoth:** the laptop
  returned a part of that run's pictures, without this rider, and later runs replaced the rest. Its measurements are kept (run 51758767354).
- `left-horse\`, `left-mammoth\`, `small-saddles\`: all close views.

I looked at both sheets: one leg on each side, nothing crossed, the same picture as the right-handed twin's.

## Open

- No run of `left-horse` passed in one piece on the 0.2.28 build; its parts did, as listed above. The Horse's plan has not run with its present watch.
- Aasimar, tiefling, half-elf and half-orc were not seated left-handed in the game. They use the same seat and the same code as the human and the elf.
- Nobody has played it. All runs use the test fixture.
