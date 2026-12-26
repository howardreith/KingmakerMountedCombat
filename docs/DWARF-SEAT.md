# A dwarf's seat on the Horse and the Mammoth, 25 December 2026

**Released in [0.2.30](RELEASE-NOTES-0.2.30.md) (#137).** Owner's order of 25 December: "Fix the dwarf's seat now." Stacked on #130 (Bear and Boar), whose seat method it uses, and holding #135
(the Steam check), without which OLD LAPTOP refuses every Mounted Combat run.

## What was wrong

Released mod, measured in the game (`cav07-plan-saddle-legs-03`): the two older seats were made for a human. They leave the hips at the
rider's own standing height and ask for a foot 0.60 to 0.65 m below them. A dwarf's leg is 0.49 to 0.52 m long. On the Horse it sat
0.30 m lower than a human and 8 cm to the right of the middle, both legs straight, one boot up to 0.27 m inside the animal and one leg not visible. On the
Mammoth it stood in the back, boots up to 0.25 m inside.

## What changed

A Medium rider whose live leg is shorter than 0.70 m (divided by the rider's own scale) sits on the animal's measured back, by the same
solver that seats every rider on the Bear and the Boar: hips over the middle of the back, thighs across it, both feet outside the measured outline.

- **The Horse:** the dip of its own saddle, followed on the bone `UpperTorso`.
- **The Mammoth:** just behind the shoulder hump, on the bone `Spine`, where every rider sits already.
- **Decided every frame** from the live skeleton, because the game can finish it after a save is loaded.
- **Drawing only.** The rider's place for the rules, the pair's and the pose's identities, saves, the Horse's seat calibration and its
  log lines are what they were. No anchor moves.
- **Every rider with longer legs keeps the older seat unchanged.** Offline a human's seat is the same to the last digit with and
  without the new code's bone.
- A left-handed dwarf needs no special case: each leg takes the side its hip is really on.

Code: `MountedRiderPoseProfiles.HasShortLegs`, `HorseSaddle`, `MammothBack`; `SupportedMountedProfile.ShortLegSeat`;
`MountedRiderPoseAdapter.ConfigureShortLegSeat` and `SeatHipsOn`.

## Measured in the game

| | Hips above the seat | Thigh, shin in | Boot in, at rest | Boot in, deepest moment riding or striking |
| --- | --- | --- | --- | --- |
| Horse, five dwarf bodies | 0.125 to 0.136 | 0, 0 | 0 | 0.019 |
| Horse, human (unchanged) | 0.364 | 0, 0.069 | 0.091 | not sampled |
| Mammoth, five dwarf bodies | 0.086 to 0.096 | 0.006, 0 | 0.035 | 0.089 (limit 0.10) |
| Mammoth, human (unchanged) | 0.370 | 0, 0 | 0.013 | not sampled |

The five bodies: male, female, stout, thin, left-handed. The first one also rode eight metres and back and struck an enemy with a sword.
In every pose all dwarves sat on the middle of the back, one leg on each side, with the same 312 and 308 drawn points below the two knees.
I looked at the pictures of both sides.

The 0.70 m limit is safe. Live legs of every Medium race of the base game: dwarves 0.502 and 0.521 (all dwarf builds 0.485 to 0.521), human, aasimar and
tiefling 0.835 and 0.842, half-elf 0.907, half-orc 0.927, elf 0.948 to 0.958.

The numbers are metres in the world. "In" is how far a drawn part lies under the animal's drawn skin.

All runs were made on **OLD LAPTOP**, through the test fixture. The dwarf and leg plans ran with the laptop's whole mod folder active, eleven mods beside
this one, Call of the Wild and Races Unleashed among them; the Bear and Boar plans ran with Mounted Combat alone.

| Run | Commit | Result | What it showed |
| --- | --- | --- | --- |
| 51770430567 `dwarf-mammoth` | `f7c8a3d9` | **PASS** | The final Mammoth seat |
| 51766449828 `dwarf-horse` | `6f2cd572` | **PASS** | The final Horse seat; its numbers did not change afterwards |
| 51772074716 `medium-legs` | `253ca901` | **PASS** | Legs of all seven Medium races |
| 51761788305 `saddle-legs` | `c464c06a` | **PASS** | The older leg plan with its human controls |
| 51763891858 `bearboar-bear-bodies`, 51764665997 `bearboar-boar` | `c464c06a` | **PASS**, both | The Bear and the Boar, whose seat code was moved into a shared method |
| 51765908780 `dwarf-mammoth` | `6f2cd572` | **PASS** | Boot 0.0987 in the strike, too near the limit of 0.10: 2 cm more room given |
| 51758744157 `dwarf-horse`, 51758767354 `dwarf-mammoth` | `c33ab477` | **FAIL (checks)**, game PASS | First look. My check forgot the one trial pose per mounting; the skin test miscounted once on the mesh's middle seam; the left-handed human's fault found |
| 51761765411 `dwarf-horse` | `c464c06a` | **FAIL (checks)**, game PASS | My checks ran in another order than the plan |
| 51761740607 `dwarf-mammoth` | `c464c06a` | **unknown** | The test ran; GitHub did not take its evidence. The laptop's own file shows the same order mistake. Not sent again; the corrected commit had its own run |
| 51767386511, 51770448574 `medium-legs` | `6f2cd572`, `f7c8a3d9` | **FAIL (plan)** | Elf found twice under one race id; then a run in which nothing happens, which the reader refuses |
| 51757514199 `dwarf-horse` | `cd26b65a` | **infrastructure-failed** | My picture names were one word too long; refused before a game started. 51757535490 was cancelled while waiting |

The corrected checks were tried on the real evidence of 51761740607: seven altered copies (old seat, boot too deep, hips beside the middle, clamped
foot, human on the new seat, wrong hand, boot too deep in the strike) each failed in their own case.

**These runs sit on three builds:** the Horse on `6f2cd572`; the human, Bear and Boar controls on `c464c06a`; the Mammoth and `medium-legs`
on the final source. All of them are repeated on one final build at the top of the stack; those runs are listed in `docs/LEFT-HANDED-RIDERS.md` on the
left-handed riders' branch.

### On DATA, with Mounted Combat alone and with the owner's mods

| Run | Commit | Mods | Result | Deepest boot of any sampled frame, seated / riding or striking |
| --- | --- | --- | --- | --- |
| `cav08-plan-dwarf-horse-04` | `b0da3c37` (before 0.2.28) | Mounted Combat alone | **PASS** | 0.014 / 0.042 |
| `cav08-plan-dwarf-mammoth-03` | `fa89b8ef` | Mounted Combat alone | **PASS** | 0.035 / 0.081 |
| `cav07-plan-dwarf-horse-04` | `fa89b8ef` | the owner's 17, this one included | **PASS** | 0.013 / 0.046 |
| `cav07-plan-dwarf-mammoth-04` | `fa89b8ef` | the owner's | **FAIL, no game started** | A remote desktop session closed in the seconds before the launch and the launcher found no screen. Nothing was changed |
| `cav07-plan-dwarf-mammoth-03` | `fa89b8ef` | the owner's 17, this one included | **PASS** | 0.037 / 0.081 |

Mods, saves, preferences and display were read back equal after each run. The mod lists come from the game's own loader record. I looked at the pictures of
the two runs with the owner's mods: hips on the back, boots outside, either hand, also at the end of the strike.

Pictures: `C:\Dev\KingmakerMountedCombatLab\analysis-cache\dwarf-seat-20261225\pictures\before-after.jpg`, and the left-handed human beside it.

## Review

- **No independent review came before the live runs of #137 or of #135**, although `docs/VALIDATION-POLICY.md` asks for one. Both were only
  reviewed by their author until then.
- **Pro reviewed both on 25 December** (`a918c32e` and `599dc27f`). #137: no behaviour defect found; 1,744 unit tests, with the same 26
  Windows-only failures on Linux as main. #135: the reading of the log is sound; it was asked to read the previous log file too, which it now does.

## Offline checks

- Candidate 8 of 8 on `f7c8a3d9`, the last change to the mod's own code; Fast 4 of 4 after that.
- The real attach code in a stand-in scene, 26 of 26: two new cases seat a dwarf and a human on each animal, compare the human's seat with
  and without the new bone, keep the rule position equal, and let the skeleton grow longer during a ride.
- Unit tests: the limit at three scales; hips above, feet outside and within reach for four dwarf bodies on both animals at three sizes.
- Plan reader suite 1151 of 1151 on `253ca901`, 1159 of 1159 on `09b8b289` (plans, readers and the run profile changed, not the mod's behaviour),
  and on `4d980bc9`, with 0.2.28 merged in.

## Open

- **A mounted dwarf on the Horse through a save, a fresh load and an area change was not seen.** The cold-reload plans are authorised by their
  Bear and Boar names only. Carrying a dwarf on the Horse through them would widen what a test may save, so it was left open.
- A left-handed human sits wrongly on both animals in the released mod (0.36 m beside the Horse; legs crossed on the Mammoth). By owner
  decision of 25 December that is corrected in its own draft, stacked on this one, so this one can merge without it.
- On the Mammoth a dwarf's hips are lower than before, about 9 cm above the fur instead of 26: it sits now, where it stood in
  the back before. At the end of a sword swing the hand passes into the shoulder hump in front of it.
- Skirt flaps, the scabbard and carried gear still pass through the animals, as they do for a human.
- Not played by anybody. Races added by mods are judged by their
  leg length alone.
