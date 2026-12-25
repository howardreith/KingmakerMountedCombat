# Left-handed riders on the Horse and the Mammoth, 25 December 2026

Owner's decision of 25 December: fix left-handed Medium riders on both animals. Its own draft, stacked on #137 (the dwarf's seat), so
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

- The real attach code in a stand-in scene, 28 of 28: a left-handed rider is the exact mirror of the right-handed one on both animals, and
  that one's numbers and notices are those of the released code. On the released code the two new cases fail with the game's own error: the
  hips at 0.36 m instead of 0.02 m.
- The reader's own test, 48 of 48 (`scripts/Test-LeftHandSeatReader.ps1`): it refuses both stored measurements of the released seat, accepts
  the right-handed twin and a true mirror image, and refuses each bone moved by 1.2 cm on each axis.

## Measured in the game, after the correction

OLD LAPTOP, runs 51810963076 (Horse) and 51810998025 (Mammoth). Metres; "in" is how far the drawn boot lay under the animal's drawn skin.

| | Hips beside the middle, right / left | Boot in, 8 s standing, right / left | Boot in, ride and sword strike, right / left |
| --- | --- | --- | --- |
| Horse, human | 0.020 / -0.020 | 0.130 / 0.132 | 0.140 / 0.147 |
| Horse, elf | -0.003 / 0.003 | 0.079 / 0.069 | 0.112 / 0.122 |
| Mammoth, human | 0.026 / -0.026 | 0.017 / 0.017 | 0.177 / 0.180 |
| Mammoth, elf | 0.030 / -0.030 | 0 / 0 | 0.143 / 0.139 |

Every bone lay within 1 cm of the mirrored place, both legs were drawn, and in none of the sampled frames were both legs on one side. The
right-handed human sits where the released mod puts it, within 1 cm; the elf has no stored released seat, and is covered by the unchanged numbers offline. A left-handed dwarf on both animals and a left-handed Halfling on the Horse sit as before.

**The deep boots are the released seat's, on both hands.** It leaves a human's boot 13 cm in the Horse at rest and up to 18 cm in the Mammoth at
the end of a sword strike. That had not been sampled before. It is not part of this correction and is not changed.

## How the two hands are compared

Every named bone (pelvis, hips, knees, feet) of the left-handed rider against the mirrored place of the same bone of the same body
right-handed, measured from what the seat hangs from: on the Horse the live Chest bone, on the Mammoth the rider's own root. Limit
1 cm sideways, up and along the animal.

One allowance, on the Horse only and only along the animal. That seat settles once per mounting on the standing pose of the moment, and
the same right-handed human settled anywhere between 1.4 and 2.5 cm behind the Chest in the stored runs. The difference both riders report
is taken out before the 1 cm limit; with it the two may lie at most 2 cm apart there. Sideways the stored runs differ by 0.3 mm.

Boots and shins are compared as the deepest moment of a watch: twenty seconds of standing (1 cm), and a ride, a strike and eight seconds after it
(2 cm). The animals' idle has rare deep moments. At first the watch was eight seconds and ended with the strike. That passed once and
failed once on the same seats (51810963076, 51822069482): the same right-handed human's boot read 13.0 cm in one and 10.6 cm in the other, and the
right-handed elf's strike was watched for 2.6 s, the left-handed one's for 7.6. The watch was made longer and equal; both limits stayed.

## Review

An independent Claude reviewer read `4d31ba3b` on 25 December, before any game run. **The seat code: no defect.** No double
mirroring, no other offset that would need a mirror, no change for right-handed, Small, bareback or dwarf riders, nothing in saves.
**The readers: not fit to run.** Corrected since: the default Halfling's own profile name; a skin proof asked where none was recorded (it
now is); single-frame boot depths; the Horse's settling; the hips measured from the seat, not from the swaying root. The corrected checks accept
all 16 right-handed male humans of the stored runs and refuse both left-handed ones.
A second look at the corrected readers and samplers (`b0da3c37`) ended with "may run in the game". The first run of this build came after it.

## Runs on the final build

"Alone" is the base game with Mounted Combat as the only mod. "All mods" is that machine's whole mod folder. The mod's source is the same in
`b0da3c37` and `4214aa7b`; the second changed one plan, its reader and records. Each machine compiles its own DLL.

| Run | Machine | Commit | Mods | Result |
| --- | --- | --- | --- | --- |
| 51810963076 `left-horse` | OLD LAPTOP | `b0da3c37` | all mods | **PASS**, 11 cases |
| 51810998025 `left-mammoth` | OLD LAPTOP | `b0da3c37` | all mods | **PASS**, 9 cases |
| 51812530731 `small-saddles` | OLD LAPTOP | `4214aa7b` | all mods | **PASS**, 3 cases: a Halfling on the Riding Dog, on the Horse, and mounting an already enlarged Horse |
| 51814416115 `dwarf-horse` | OLD LAPTOP | `4214aa7b` | alone | **PASS** |
| 51815642087 `dwarf-mammoth` | OLD LAPTOP | `4214aa7b` | alone | **PASS** |
| 51818231031 `medium-legs` | OLD LAPTOP | `4214aa7b` | all mods | **PASS** |
| 51818248864 `saddle-legs` | OLD LAPTOP | `4214aa7b` | all mods | **PASS**: humans and dwarves on both animals |
| 51819406399 `bearboar-bear-bodies` | OLD LAPTOP | `4214aa7b` | alone | **PASS**: seven Medium bodies on the Bear |
| 51820370249 `bearboar-boar` | OLD LAPTOP | `4214aa7b` | alone | **PASS**: the ride on the Boar |
| `cav08-plan-dwarf-horse-04` | DATA | `b0da3c37` | alone | **PASS**, 11 cases |

Every run's mod list was read from the game's own loader record. "All mods" on OLD LAPTOP is Mounted Combat and eleven more, Call of the Wild and
Races Unleashed among them.

## Pictures

In `C:\Dev\KingmakerMountedCombatLab\analysis-cache\dwarf-seat-20261225\pictures\`, beside the dwarf's `before-after.jpg`:

- `left-handed-horse.jpg`: the left-handed human before and after, and the right-handed one, from both sides.
- `left-handed-mammoth.jpg`: the left-handed human and elf after, and the right-handed human. **There is no "before" picture for the Mammoth:** the laptop
  returned a part of that run's pictures, without this rider, and later runs replaced the rest. Its measurements are kept (run 51758767354).
- `left-horse\`, `left-mammoth\`, `small-saddles\`: all close views.

I looked at both sheets: one leg on each side, nothing crossed, the same picture as the right-handed twin's.

## Open

- Aasimar, tiefling, half-elf and half-orc were not seated left-handed in the game. They use the same seat and the same code as the human and the elf.
- Nobody has played it. All runs use the test fixture.
