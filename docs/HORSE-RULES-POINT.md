# The rider's place for the rules on the Horse and the Riding Dog, 28 December 2026

**Released in 0.3.4 (#160).** The fault is in every release up to 0.3.3.

## What was wrong

The game measures a rider's sight, and which enemies the rider threatens, from the rider's own point. The mod fixes that point under the animal's root when the pair is
made. On the Horse and the Riding Dog it took the place from a back bone (`Chest`, `UpperTorso`) as it stood in that one frame. If the back was swinging just then, the
point stayed off for the whole ride. The drawn rider was right: that seat follows the bone. An ordered melee attack was right too: its reach is measured from the mount.

Seen on OLD LAPTOP, 24 mountings of one Medium rider on one Horse, on one spot, with a longsword, against a Medium body:

| | Before, job 52252457084 | After, job 52260230960 |
|---|---|---|
| The point, along the back | 0.133 to 0.475 m | 0.468 m, every time |
| to the side | up to 0.077 m | 0 |
| in height | 1.360 to 1.442 m | 1.425 m, every time |
| Enemies threatened ahead, up to | 1.742 to 2.085 m | 2.076 m, every time |
| behind, up to | 1.134 to 1.476 m | 1.141 m, every time |

Of 149 stored mountings of Medium riders on the Horse (one value each), 109 lie within 1 cm of their middle along the back; the others reach 34 cm behind it. On the Riding Dog 1 of 14 was 19 cm off.

**Sight** hangs on the same point, but no difference was seen: nothing stood in the way around that spot, before or after.

## What changed

The bones' resting places were already declared, because the Halfling and Gnome seats are built on them. `SupportedMountedProfile.RestingSeat` now gives them for the
Horse and the Riding Dog, as it does for the Mammoth since 0.3.3, and the point is put from there. The drawn seat still follows the bone; its reference is taken to the
declared place, so the rider is drawn where they were drawn before. The Mammoth, Bear and Boar are unchanged. Saves, pair identities and avoidance too. A rider loaded with a
shifted point stands right after the load.

**What a player can notice:** after some mountings the rider threatens up to 34 cm farther ahead than before, and as much less behind. After most, nothing changes.

## Checks

- **In the game:** the table above. The check refuses the old build's run.
- **Offline**, the real mounting code in a stand-in scene (`Test-MountedAlpha2SeatAttachment.ps1`, 31 of 31): Medium on the Horse, Small on the Horse and on the Riding Dog, each mounted with the back at
  rest and twice swung away. One point each, and the drawn hips in the same place on the back. The scene's Riding Dog is a stand-in with the Horse's bone name.
- **Codex** reviewed `c8d5843e`: cause right, repair complete, no new fault in the mod. Its remarks on the checks are answered in the next commit.
- **Not run in the game after the repair:** a rider on the Riding Dog, a Small rider or a dwarf on the Horse, a load while mounted.

## A mount that grows under its rider

**Repaired since, and released in 0.3.4 too: [GROWING-MOUNTS.md](GROWING-MOUNTS.md).** What follows is the measurement of the old behaviour.

Asked by the review of 27 December, and measured with the plans `horse-grows` and `mammoth-grows` (Large to Huge by a timed growth, and back):

**The flaw is real, on both animals, and is not repaired here.** When the animal grows during the ride, a Medium rider is drawn 1.5 times too large with it, and is back to
their own size when it shrinks. Somebody who mounts the animal when it is already Huge keeps their own size. OLD LAPTOP, on `b32da174`, a Medium human:

| | Drawn size of the rider | Hips above the coat |
|---|---|---|
| Horse, Large (52268354206) | 1.0 | 0.36 m |
| grown to Huge during the ride | **1.515** | 0.55 m |
| shrunk back | 1.0 | 0.37 m |
| mounted when already Huge | 1.0 | **0.09 m**, a knee 7 cm in the coat |
| Mammoth, Large (52268386704, with Call of the Wild, which adds the growth) | 1.0 | 0.57 m |
| grown to Huge during the ride | **1.515** | 0.85 m |
| shrunk back | 1.0 | 0.57 m |
| mounted when already Huge | 1.0 | 0.49 m |

**The game passed both runs; the check fails them, as it should while the flaw is there.** The pair lived on through each change of size, and the place for the rules stood where it is declared.
The rider threatens the same after growing as after mounting the Huge animal, so this is a matter of looks only.

**Why it is not simply switched off.** Small riders and the riders of Bear and Boar have a counter-scale. Given to a Medium rider on the Horse, it would leave the hips at the height the
animal's scale gives them, by calculation about 19 cm too high on a Huge Horse. The second fault in the table, the rider who mounts a Huge Horse and sits too low, has the same root: that seat is not
fitted to a larger animal. A repair should settle both, and belongs in its own draft.

An earlier try of each run (52260306560, 52263098353, on `c8d5843e`) showed the same sizes. The first stopped because a wait in the plan was too long for the engine; the wait is now in two parts.
