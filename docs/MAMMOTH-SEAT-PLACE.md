# The Mammoth's seat no longer depends on the moment of mounting, 27 December 2026

**Repaired in 0.3.3 (#156).** The fault is in every release up to 0.3.2.

## What was wrong

A rider on the Mammoth is fixed at one place under the animal's root. The mod took that place from the back bone (`Spine`) as it stood in the one frame of
mounting. If the back was swinging in that frame, the rider kept the shifted place until dismounting. The Horse, the Riding Dog and the Small seats follow their bone
and correct for the frame of mounting; the bareback seats (Bear, Boar) declare their own place. Only the Mammoth did neither.

Of 90 recorded mountings on the Mammoth in the stored runs on OLD LAPTOP (builds from before 0.2.30 up to `a6842861`), 82 lie together. Three more were 3 cm low and
under 1 cm to one side. Five were clearly off:

| Run | Build | Rider | Place, mount's own measure (x, y, z) |
|---|---|---|---|
| usual | | | 0.000, 1.054, -0.150 |
| 51770430567 | `f7c8a3d9` | dwarf | 0.016, 1.058, 0.021 |
| 51815642087 | `4214aa7b` | left-handed dwarf | 0.017, 1.057, 0.020 |
| 51815642087 | `4214aa7b` | human | -0.053, 1.055, -0.069 |
| 52114697932 | `e34f57bb` | left-handed elf | 0.008, 1.058, -0.049 |
| 52160319971 | `a6842861` | human | 0.017, 1.058, 0.023 |

On a Large Mammoth the largest shift, 0.17, is 26 cm in the world. There the human's boot lay 16.4 cm in the coat at rest, against 0 to 2 cm at the usual place.
**The place for the rules moved with it:** the point from which the game measures the rider's sight, and which enemies the rider threatens, was as far off as the seat. The reach of an ordered melee attack is measured from the mount and was right; whether something stood in its way was asked from the shifted place. That holds for every Medium rider on the Mammoth, a dwarf too,
whose picture is not affected because a dwarf sits on the measured back in every frame.

## What changed

The Mammoth's place is declared: `MountedRiderPoseProfiles.MammothRestingSeat`, the middle of the usual mountings. `SupportedMountedProfile.RestingSeat` gives it for
the Mammoth alone, and `KingmakerMountedPairRuntime.AttachPresentation` uses it instead of the bone. The diagnostic offset of the settings (zero for players) still counts.
Pose, legs, identities, saves and every other animal are as they were. At rest a rider sits within 1 cm of where they sat before.

## Checks

- Offline, the real mounting code in a stand-in scene: mounted with the back at rest and twice with it swung away, the rider gets one and the same place. On the released
  code this test fails (0.467, 0.640 and 0.549 along the back instead of one number). 30 of 30 with the repair.
- The game reader now refuses a rider on the Mammoth who is more than 0.005 in the mount's own measure from the declared place (about 0.8 cm in the world on a Large Mammoth), in every seat of the dwarf and left-handed plans. On the released code it
  would have refused both runs above that it read as passed.
- Codex reviewed the change on `c2aabe08`: cause and repair confirmed, nothing found in the mod's code. Its remarks on the checks are answered in the next commit:
  the second harness that compiles the mounting code knows the new member, and the game reader takes a real distance, the rider's place for the rules too, and refuses an empty number.
- In the game: see below.

## Known and left as it is

- **The Horse and the Riding Dog have the same shift in the rider's place for the rules**, not in the picture: the drawn seat corrects itself, the point used for sight and for the enemies the rider threatens keeps the
  frame of mounting. On the Horse it was more than 10 cm off in 17 of 152 recorded mountings, 34 cm at most. Older than this change; a repair would move the point the rules use, so
  it needs its own decision.
- **By reading, not seen in the game:** when a Horse or Mammoth grows once more *while* a Medium rider sits on it (Large to Huge), the drawn rider probably grows with it, about one and a
  half times, until the next mounting. Bear, Boar and the Small seats undo the mount's growth for the rider; these two seats do not. Older than this change.
- The older movement evidence of the Mammoth still names its strategy "projection from Spine"; its reader demands that text. It was not run.
- A save made with a shifted seat puts the rider at the right place when it is loaded. A check that compares both places closely would report that as a difference.

## In the game

OLD LAPTOP, 27 December, Mounted Combat alone, on `c2aabe08` (the same mod source as the commits after it):

- `dwarf-mammoth` 52167095166, **PASS**: six riders mounted one after another, one ride, one fight. Every one sat at exactly 0.000, 1.054, -0.150. The human's boot
  lay 1.8 cm in the coat, where the same plan had shown 16.4 before the repair; the dwarfs' at most 2.5.
- `saddle-legs` 52167112169, **PASS**: two humans and a dwarf, all at the same place; the humans' boots 0 and 1.0 cm. The Horse's seats are as before.

Whether the back was swinging in the frame of one of these nine mountings is not recorded. That it no longer matters is shown by the offline test.
