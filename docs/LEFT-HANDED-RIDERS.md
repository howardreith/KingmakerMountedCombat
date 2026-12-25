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

## How the two hands are compared

Every named bone (pelvis, hips, knees, feet) of the left-handed rider against the mirrored place of the same bone of the same body
right-handed, measured from what the seat hangs from: on the Horse the live Chest bone, on the Mammoth the rider's own root. Limit
1 cm sideways, up and along the animal.

One allowance, on the Horse only and only along the animal. That seat settles once per mounting on the standing pose of the moment, and
the same right-handed human settled anywhere between 1.4 and 2.5 cm behind the Chest in the stored runs. The difference both riders report
is taken out before the 1 cm limit; with it the two may lie at most 2 cm apart there. Sideways the stored runs differ by 0.3 mm.

Boots and shins are compared over eight seconds of standing (1 cm) and over a ride and an attack (2 cm), because one frame says little: the
same right-handed human's boot read 0 to 4.9 cm deep in the breathing Mammoth.

## Review

An independent Claude reviewer read `4d31ba3b` on 25 December, before any game run. **The seat code: no defect.** No double
mirroring, no other offset that would need a mirror, no change for right-handed, Small, bareback or dwarf riders, nothing in saves.
**The readers: not fit to run.** Corrected since: the default Halfling's own profile name; a skin proof asked where none was recorded (it
now is); single-frame boot depths; the Horse's settling; the hips measured from the seat, not from the swaying root. The corrected checks accept
all 16 right-handed male humans of the stored runs and refuse both left-handed ones.
