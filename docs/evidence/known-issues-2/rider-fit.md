# Which riders fit which animals (KI11B)

This record gathers what earlier runs measured, names what nobody has seen, and says why no seat was moved. All depths are of a leg or boot under the animal's drawn coat. "OLD LAPTOP" is the machine of a run unless another is named. How a seat *looks* is left to the owner; nothing here is a judgement of looks.

## Result

- No repeatable fault of a seat was found that a change would repair without risk to seats that pass. **The mod's code is not changed by this child.**
- Eight plans were added for the riders nobody had seated: six `bearboar-*-halforc`, `bearboar-wolf-tall` and `bearboar-leopard-tall`. They have not run in the game yet.
- `scripts/Test-RiderFitPlans.ps1` holds each new plan to the animal, growth, profile and reader of the plan that already passed there, and shows that the readers refuse a wrong race, a wrong hand, a repeated body, another seat, a rider who stays up, an animal that never struck, and a stand that was too short.
- An independent review (1 January 2027) held the plans back before their first run. Since then each rider of a sweep settles for two seconds and is then watched for two more, in which nobody may move, no leg may cross over and shin and boot lie at most 8 cm deep (`"fresh": true` on a wait begins the watch anew; what it saw on the way into the seat stays in the record). `Assert-RiderFit.ps1` binds every seat to the exact race, sex, hand and first preset that the plan made, to one companion, to the pair of the last Mount order and to the release. The Wolf's turn is judged by what it did during the wait, not by a greater one under the pictures. One drawn frame counts once. None of the older plans is read differently. A second look (the same day) added: the skeleton on the animal is the one the new body had on foot, and in the two seconds that judge a rider a look that was due and found nobody, or that did not measure the drawn rider whole, refuses the run. A third look added the long wait of the two tall riders to those seconds, and every skin of rider or animal that could not be read. A fourth look asked the same of the looks themselves: each must say that it read every skin and every cover of a leg. The seventh look (1 January 2027) added: shins and boots are counted apart on each side, and a seat or a watched frame in which one of the four has no point of its own is refused, for a part without points is reported as zero deep; and an Elk's antlers must be followed in every frame on the way into the pose too. An eighth look asked that of the way into the pose itself: it must have been watched, without a fault, and the whole rider measured in every frame of it; only how deep a limb lay there stays without a bound. A ninth look found that a look which was due while the rider settled and found nobody left no trace, and that the last frame of the rider before could stand for the new one's: the first is now a fault, and the frames are counted by step, so that the settling must hold frames of its own. A tenth look found the same gap while the tall riders ride, turn and fight, and that legs which crossed over while a rider settled were recorded but not read. So a look is now due in every step between Mount and dismount, which a test reads from the plans themselves, and crossed legs are counted by step and refused from the settling on. The eleventh look went through the whole watch at once. Since then a watch ends at each Mount order, as the first look at a tall rider begins, before each dismount and at the release, so that no frame is lost or given to another rider; the hips are followed against their own place on the saddle (3 cm); a frame whose measure cannot be trusted by the rules of a single look is a fault; a foot across the back from its own knee counts as crossed legs; and the frames spent waiting for a saddle are looked at too. Not taken over: a demand for a clear picture of each side. In earlier runs that were sound seven sides had none, and the verdict does not rest on the pictures. The twelfth look moved the beginning of a watch from the settling to the Mount order and the end of a look's own watch to its last frame, asked the animal's head and the place of the hips of the settling too, and had that place reckoned from the saddle of a Medium rider, not from the size the pose went by. Every look is now also kept by itself (`looks`, its columns in `lookFields`): the places of hips, seat, knees and feet, the saddle size, the depths and the head, so that a recorded run can be judged again by a stricter reader. The thirteenth look found that legs crossing in the Mount order itself would have refused the armoured rider's fight, for that rider has no settling of its own: such a look is counted by its step only, and every later one still refuses the run. The reader also decodes each look and asks that the frames of a dismount were measured. The fourteenth look found the plans ready to play at commit `02078a76f`. It named three gaps of the reader alone, closed since: all sixty columns of a look are asked by name, its step must be one the watch counted and its frame stand once in the whole run, and a head that could not be read during a dismount is a fault.

## Handedness, dwarf, growing mounts (KI11B1)

| Question | Same place of the rider? | Measured | Disposition |
| --- | --- | --- | --- |
| Left-handed human, **standing** Horse | yes | left boot 3.2 cm and shin 1.4 to 1.5 cm deeper than the right-handed twin's, in two runs | Real and repeatable, for this body alone. The left-handed Elf is 0.9 cm *shallower* there. Kept: a shift for the hand would move the Elf the wrong way |
| The same pair, riding | yes | -0.5 and 0.0 cm | No difference |
| The same pair, fighting | yes | -0.1 cm at the deepest; the middle frame 1.3 and 1.4 cm deeper, 2 allowed | No difference beyond the limit |
| The same pair, Mammoth | yes, within 0.4 cm | -3.8 cm standing and riding, +0.4 fighting | Not deeper on the left hand |
| Elf pair, Mammoth, 52114697932 | **no, 15 cm apart** | -5.5, -2.8, -0.8 cm | Says nothing about hands: the seat's place was the fault repaired in 0.3.3 |
| Elf pair, Mammoth, 52169418827 | yes, exactly | 0.0, 0.0, +0.7 cm | Not deeper on the left hand. The run itself is a FAIL of the checks: 1.21 cm in the rocking idle where 1 is allowed, and 3 of 413 poses without a counterpart |
| Dwarf on the Mammoth: sword hand and shoulder hump | - | the hand passes into the hump at the end of a swing | Seen, never measured as a depth. The hand belongs to the game's own swing. Not a fault of the legs or the seat; kept |
| Medium rider on a Huge Horse | - | `horse-held` 52345637020, `horse-grows` 52365909284: drawn at their own size, hips 35 to 37 cm over the coat, no knee in it | Verified. The legs hang straighter than on the ordinary Horse: a matter of looks |
| Medium rider on a Huge Mammoth | - | `mammoth-held` 52360071314, `mammoth-grows` 52381988692: own size, one place, 37 cm behind the animal's point | Verified |
| The Huge Mammoth trumpets | - | its back sinks 19 cm; the rider keeps the place, 3.51 m over the ground, and stands with straight legs for that moment | Intended since the first release: on the Mammoth the drawn rider hangs on the place for the rules. Following the back would move that place |
| Legs while the animal grows | - | the new saddle is made for the final size at once, the animal takes about a second; the rider moves over by at most 6.4 cm a frame at 60 frames a second | Bounded and tested offline ("a rider moves over to another saddle without a jump while its animal grows"). In the game only sampled some seconds after the change |

Sources: [left-handed riders](../../LEFT-HANDED-RIDERS.md), [Mammoth seat](../../MAMMOTH-SEAT-PLACE.md), [dwarf seat](../../DWARF-SEAT.md), [growing mounts](../../GROWING-MOUNTS.md), [0.3.4 evidence](../release-0.3.4/INDEX.md), [saddles](../../MOUNT-SADDLES.md).

## Boots, bodies and gear (KI11B2)

| What | Measured | Repeatable? | Disposition |
| --- | --- | --- | --- |
| Boot tip on a **Huge Bear** | 8.7 cm in one reading 0.47 s after mounting, where 8 is allowed (`bear-huge-02`); at most 2.1 cm over the next 36 s; 4.4 cm in the run measured 2 s after each mounting (`bear-huge-03`, PASS) | Only while the mounting movement ends | Kept. The pose settles by itself; nothing is wrong at rest |
| Rider overlapping a **Large Boar's** hindquarters after an unseat | seen in pictures only | yes, by the code: the place is chosen from the animal's root, and the model stands behind it | Not a pose. Another place on dismounting is a change of the rules' geometry, which this child must leave alone |
| **Dog's neck** and a tall rider's mail skirt | one frame of 90 (52241948587) and one of 105 (52250236807), as the Dog throws up its head to bite; both runs FAIL for it | yes, one frame each | Kept: the stiff front of the skirt meets the neck, 30 cm from every bone of the rider. The body is clear, and a rider without mail has no such skirt. A repair would be a fitted suit |
| Scabbards, skirt flaps | pass through the flank on every animal, the accepted Horse included (0.22 m of flap there) | yes | Known limit of the game's gear; no new art here |

## Riders nobody had seated (KI11B3)

Before this child, by the plans that passed: Dog, Wolf, Elk, Smilodon, Leopard and Monitor Lizard carried Halflings, Gnomes, dwarfs and humans; a tall Elf rode the Dog, Elk, Smilodon and Monitor Lizard. Left-handed there: one dwarf each, and one Halfling woman.

| Rider | Dog | Wolf | Elk | Smilodon | Leopard | Monitor Lizard |
| --- | --- | --- | --- | --- | --- | --- |
| Half-Orc, man and woman | `halforc` | `halforc` | `halforc` | `halforc` | `halforc` | `halforc` |
| Half-Orc, Elf and human, left-handed | `halforc` | `halforc` | `halforc` | `halforc` | `halforc` | `halforc` |
| Elf woman | `halforc` | `halforc` | `halforc` | `halforc` | `halforc` | `halforc` |
| Elf in a ride, 90 s at rest and a fight in plate | passed but for the skirt | **`tall`** | passed | passed | **`tall`** | passed |

A name in the table is a plan that is ready and **not yet run**. The Leopard needs all mods of the laptop (`cav07`): only there it becomes Large enough. How far the Leopard's trunk turns at rest is recorded but not asked for, because no such idle is known of it.

Still without a plan: left-handed Aasimar, Tiefling and Half-Elf. Their legs were measured (`medium-legs`, 51772074716), and they use the same seat and code.

**Ekundayo's own wolf.** What ran is the *model*: the same creature (`ef4e6551044872b4cb99dff10f707971`) as an ordinary companion under a dwarf, on foot, ridden and through a save (52163429373, 51981240004). What has not run is the *companion*: Ekundayo with the wolf they bring, because no permitted save holds them. The story's new name can be judged by the code: the game's action `ChangeUnitName` writes one text on the same creature and nothing else, and the mod finds the seat, the saddle and the pair by the creature's identity, never by its name. A named animal was ridden, saved and loaded in `bearboar-dog-savenamed`. That says the name does no harm; it is not a test of the story.

## Saddles (KI11B4)

| Question | Observed | Disposition |
| --- | --- | --- |
| Owner no longer entitled | `bearboar-smilodon-owner` 52232999788 PASS: the saddle comes off when the link is withdrawn, a stranger's animal wears none, after an exchange the new animal wears it and the former one does not. Unit test for the owner who left for good, a charmed animal, another body and both sizes | Verified as intended. The size asked is the owner's own, so an owner enlarged for a while keeps the saddle on an animal they cannot mount just then |
| Delay after a change of size | the service looks every half second (`CheckSeconds`), and until then the old saddle grows or shrinks with the animal; the readers of the plans refuse a saddle that is not settled after 0.75 s | Intended limit. A look in every frame would cost time in every frame for half a second of leather |
| Mod switched off in the manager | saddles already on the map stay until the game is restarted; nothing looks at them meanwhile. After a restart with the mod off there are none, because they are never saved. Switched on again, the next look puts each right | Intended and documented in [saddles](../../MOUNT-SADDLES.md); by the code, not run in the game here |
| A saddle for the Mammoth | none | The owner's decision. Not made here |

Left out as other work: the rider who disappears after a saddle swap (#190), reins, and everything about barding.
