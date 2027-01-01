# What Mounted Combat costs while nothing changes

29 December 2026, #172, released in 0.3.8. Every number and game run below was made on 0.3.6 or on the change on top of 0.3.6, before 0.3.7 (the eleven Cavalier companions) was merged in. They are kept as history of those builds.
No rule, control, message or save changes. A stutter was reported; no log shows that Mounted Combat or a garbage collection caused it.

| Question | Answer |
| --- | --- |
| Memory while nothing changes | **Less, measured offline**: 2,760 to 5,048 bytes for one update instead of 40,838 to 52,911, with the mod's animals and feats registered. A reduced offline total: the Cavalier class is not in it, and nothing was measured in the game |
| Play | **Six automated scenarios passed their checks** in the game on OLD LAPTOP with the build of `fa7d5c1b`: one start of the game beside eleven other mods, without a world; and with Mounted Combat alone, using a bag, charges on the Bear, turns on the Elk, a save on the Dog and its load in a fresh game. `kmtest` itself says `unknown` for all of them, because the evidence could not be uploaded; it was recovered from the laptop and checked again. The game logged [errors of its own](evidence/lower-overhead/INDEX.md#errors-in-the-games-own-log) in all six. In the mod's own code the final build differs by one property that only tests read; the laptop's compiler also wrote [three descriptive marks more](evidence/lower-overhead/INDEX.md#builds) |
| How often the picture stops | **Unknown.** The owner noticed a hitch roughly every 6 to 10 seconds while walking. How long one lasts, and whether they become rarer, was never measured; nothing here says so |

Up to 0.3.6 every update rebuilt lists for the action bar, also when nothing had changed and nobody was mounted. The game's memory
collector has to clear such garbage, and that can cause short stops. The mod now compares what is there and builds lists only for a difference.

## What changed

| Part | Before | Now |
| --- | --- | --- |
| Action bar (`NativeMountedControlService.Toolbar.cs`, `MountedToolbarLifecycle.cs`) | In every update: for each party member, pet and member of a pair (not for the reserve) a list of facts per control; for each with a shortcut on record or on the bar also the lists and sets of a full reading of the bar, with new weak references for what stands there; and the party and reserve lists, collected several times for all together | The abilities, the slots and, at each request, the rosters are read in place. Compared are: that each control the unit should have is there exactly once and active, and none of the others is there; that the mod's own shortcuts are the same objects in the same slots; that a slot in which a shortcut is still to appear is empty; and every unit of the rosters, as an object. What else stands in a slot or among the abilities is read, but is no difference in this comparison. It still counts where it did before: when a shortcut is still to appear or is placed for the first time, and for an old Mounted Charge shortcut: it becomes the rider's own Charge if the rider has that active and not on the bar yet, and is emptied otherwise. A difference runs the earlier full path, in its earlier order |
| Pair of a unit (`MountedPairRegistry.cs`, `MountedWorldService.cs`) | A normalised id and a search object for every unit, townspeople included, at each animation step | The exact unit is looked for among the owners first (at most twelve). For those found the id still decides, compared without writing a new text |
| Mounted Shield (`MountedShieldPolicy.cs`, `MountedShieldService.cs`) | In each of the two passes of an update: three lists, a copy of the pairs, a copy of the records if there are any, and an object of terms for each mounted pair | The same pass in the same order. Its working list is reused and its records are copied again only after a change |
| Exploration observer | Four times a second: new sets, and the detailed description of both markers, though the line is rarely written | The values are read as before and the sets reused; the detailed description is written only when a line is due. While a marker is wrong, the short key that suppresses repeats is still formed in every sample |

What is kept between updates: the two roster lists and the list of everything they were read from (party, reserve, detached and former
companions, pets, pairs), released with that player, when an area unloads and when the mod is switched off; the shield's own records a second
time as a fixed list; and working lists that are empty between uses. No timer, "changed" flag, new hook, new dependency or collector
setting was added.

## Measured offline

`tests/MountedInteractions/Overhead.cs`, `OverheadRegistered.cs` and `Stock.cs`: installed game code with a stand-in for Unity, on the desktop
runtime. The mod registers its Horse, Riding Dog, Divine Mount and three feats by itself, from empty
stand-ins for the game's blueprints: with the game's ids where the mod looks by id, with made-up ones where it looks by name (the seven feat lists, the animal class, two feats, a bite, and what fills the lists).
It publishes the feats to those seven lists, which are about as long as the game's. As soon as the mod has registered them, the test checks that the animals are there, that every list offers each of the three feats once, and that the Cavalier class is missing; `Phases` measures the registering
update itself first and checks then. Before and after each group of settled measurements (not between the single ones) the test also checks who is in the fight, whether it goes by turns, whose turn it is, that nobody has a command, all of them for every unit there, and which units belong to which pair.

| Measurement | Setting |
| --- | --- |
| All of them (the base roster) | 33 units: six party members, the first with the mod's Horse and its companion feature; six in reserve; 20 townspeople. The party has no abilities but the mod's own |
| Settled updates (`Unchanged`) | The base roster, and **24 ordinary abilities and 18 slots filled with ordinary ones for each party member**, and the mod's own shortcut beside them for each rider who has a mount of their own (one, with two pairs two). In a fight one enemy more, who does nothing; with two pairs a Bear more |
| Shield worn and taken off (`Shield`) | The base roster; the rider has the feat, Shield Focus and a shield |
| Defense scan (`Scan`) | The base roster; in turns one enemy more (34 units). The 660 buffs, twenty for each of the 33 units, are in this measurement only |
| While something happens (`Phases`) | The base roster from the 14th update on; for the attack one enemy more and a fight in turns. The registering update is the first and runs before any unit is there; the party arrives during the 12 updates after it: rider and mount first, then all others; the Horse feature is given after them |

So the numbers of different measurements are not to be compared with each other, only before with after.

Bytes come from the thread's allocation counter: five trials of 500 calls after 100 warm-up calls, each trial an average for one call, and the table shows the middle one of the five. They
were equal except for the whole update in peace (mounted, 42,976 to 42,983 before; after dismounting, 40,838 to 40,840 before; less than one byte now). An empty call counts 0. Before: 0.3.6 (`17e0634d`, DLL `bbf72e70`). After: `8fe0dc83` (DLL `b38cc9a6`). The numbers were taken with the tests of that commit; the checks around them were made stricter later, and the same DLL passes those too. **The game's own runtime allocates different sizes; only the
comparison counts.** The parts overlap and must not be added up.

| Bytes for one call | State | Before | After |
| --- | --- | ---: | ---: |
| Whole update of the mod, **without the Cavalier class** | dismounted, before a ride | 40,862 | 2,760 |
| | dismounted again | 40,838 | 2,760 |
| | mounted, peace | 42,976 | 3,461 |
| | mounted, fight without turns, nobody acts | 43,212 | 3,655 |
| | mounted, the rider's turn, nobody acts | 42,844 | 3,287 |
| | two pairs, peace | 52,911 | 5,048 |
| Action bar alone | dismounted / one pair / two pairs | 37,400 / 37,800 / 44,912 | **0** |
| Mounted Shield, both passes, nobody has the feat | dismounted / one pair / two pairs | 480 / 1,056 / 1,648 | **0** |
| Mounted Shield, both passes, feat and shield worn (`Shield`) | one pair | 7,216 | 4,896 |
| | the same rider, shield taken off | 1,056 | 0 |
| Pair of an unrelated unit | all | 232 | **0** |
| Pair of the rider / of the mount | mounted | 256 / 424 | **0** |
| Pair of an unrelated command list | one pair | 152 | **0** |
| Observer, one sample (four a second) | dismounted / peace / fight | 768 / 3,560 / 3,184 | 0 / 64 / 64 |
| Feat lists compared (M2 below) | all | 1,896 | 1,896 |
| Companion progression | all | 32 | 32 |
| Defense service, one scan (`Scan`) | no buffs / 660 buffs | 0 / 0 | 0 / 0 |

The test fails if one trial of a bold number is not 0; the others are only reported. Time for the whole update: 225 to 262 µs before, 156 to 178 µs
after, one run each on a computer in use: a direction, not a frame time.

**The largest part left is the comparison of the feat lists**: about 1.9 KB and 0.1 ms of the 0.16 to 0.18 ms on this computer, in every update, and twice more for a rider with
Mounted Shield and a worn shield. It was so before and is unchanged.

**The defense service's scan** runs once in thirty updates in real time. 2,600 scans each: 0.6 µs over 33 units without a buff, 3.3 µs over the same units with twenty
buffs each, the same in both builds; 0.1 µs for an update between two scans. It is proven to run: a townsman gets the marker of a spent or an owed use, and only the scan starts its
window. The same question fails while the service is off or its feat missing, and in a fight in turns; there the units are gone through 0 times in 90 updates, in real time 3 times.

**While something happens**, average and (most) bytes for one update, with the game running around it; this is not meant to be free:

| | Before | After |
| --- | ---: | ---: |
| The one update that registers the animals and feats | 7,880,024 | 7,878,640 |
| 12 updates while the party arrives | 28,842 (32,920) | 3,136 (5,024) |
| First 30 updates of the full party | 41,022 (81,608) | 4,317 (49,480) |
| 5 updates after mounting | 44,388 (50,760) | 6,489 (16,744) |
| The Horse pair and five others walk | 42,304 (48,296) | 3,605 (5,840) |
| 5 updates after dismounting | 40,393 (43,304) | 4,200 (9,656) |
| 5 updates after mounting again | 43,942 (49,720) | 6,596 (12,032) |
| The rider's attack in a turn, until the blow falls | 43,333 (48,224) | 5,032 (7,720) |

Mounting and dismounting themselves happen in one call between two updates, with the game's own work in it: 112,848 and 113,480 bytes the first time, 60,352 and 60,560 the second,
52,880 and 52,616 for dismounting. Nothing is saved there. The registering update reads the mod's pictures; here a stand-in decodes them, so its size says little about the game.

### Corrected on 29 December

The first table of this page (commit `fa7d5c1b`: 38,934 to 50,983 bytes before, 832 to 3,120 after, 18 to 32 µs) came from a **reduced, settled setting**: the registration of the animals and feats was
switched off, so the comparison of the feat lists and the progression did not run, and the mount was a Mammoth. Its numbers for the
action bar, the shield without the feat and the pair lookups were right and are the same now. Its statement that the defense service allocates 0 bytes is **withdrawn**: without
the feat that service returned before its scan. The numbers above replace it.

Not measured: the Cavalier class, so a complete total is **unknown**; and anything in the game: frame times, long frames, collections, the cost of the hooks. **No statement about stutter follows from these tables.**

## M2: the feat lists, 31 December 2026

A change of its own, not in 0.3.8 and not in the numbers above. In every update, and at every question whether a feat is offered, the mod compares the seven feat lists with what it published. It did so by building new lists.
Now `KmcCombatFeatPublicationSet.Refresh(true)` first walks over each list once, without a new list and without a write. If each required list holds each watched feat, no list holds a withdrawn or suspended one, and none holds an entry of the mod twice, that is the answer.
Anything else goes the old way, which reads the lists again and is unchanged. Every entry of every list is still read in every call, so an edit inside a list is still seen in the same frame.

Offline, the setting of the tables above, five trials of 500 calls after 100 warm-ups; before is main `c24da019` (DLL `30690a92`), after is this change; its bytes were first measured on its first version (DLL `4793d761`). Two reviews led to corrections of which arrays are remembered while a feat is withdrawn or suspended; with them (DLL `63525f2a`) the comparison is 0 bytes again, also with Mounted Shield withdrawn and with Mounted Archery suspended beside it. The bytes of all five trials were equal. The empty call counts 0 bytes and 0.01 µs.

| One call | Before | After |
| --- | ---: | ---: |
| Feat lists compared | 1,896 bytes, 57 to 64 µs | **0 bytes**, 0.6 µs |
| Whole update, peace, dismounted, without the Cavalier class | 2,760 bytes, 78 to 111 µs | 864 bytes, 19 to 20 µs |
| Whole update, peace, mounted, without the Cavalier class | 3,461 bytes, 83 to 106 µs | 1,565 bytes, 25 µs |
| Mounted Shield, both passes, feat and shield worn | 4,896 bytes, 118 to 128 µs | 1,104 bytes, 2.8 µs |

The times are from DLL `63525f2a` against `30690a92`, four starts each in turn, on a PC without a game, build or other test (31 December, 17:36 to 17:39); each is the median of five trials, and the table gives the lowest and highest of the four. The desktop runtime, not the game's. `Overhead.FeatBudget:Horse` fails the build before on the 1,896 bytes and on nothing else, and passes the one after. In 3.6 million calls over 60,000 random sequences of edits, failed writes,
suspensions and questions, the old and the new code left the same entries, replaced the same arrays, wrote as often, remembered the same arrays, and gave the same withdrawals, reasons and exceptions; a version with a fault put in on purpose did not (done by hand, not in this repository).

**Third review, 1 January 2027:** the walk remembered the lists it had last looked at in a field of its own, and disabling the mod did not clear it. The replaced lists that it had last looked at, up to one for each feat selection that the mod adds to (21 with Call of the Wild), could stay in memory until the mod was enabled again or the game ended. Before this change a disable let go of them.
Now a disable clears that field; nothing is added to the comparison itself. A new unit test fails on the version before (DLL `11785944`) and passes on this one (DLL `97f884ec`), on which the focused checks were run again: 0 bytes in all three settled states, selection rollback 68 of 68, archery contract 54 of 54, native shield contract 114 of 114.
The Fast gate passed on commit `29d67200` (DLL `ab7d9e8f`, built from that commit: 1,845 unit tests and 630 interaction checks, all 20 of this document among them). The times and results before this paragraph belong to older DLLs and are not carried over.
Known and older than this change: if another mod has replaced a required list and writing it back then fails, the disable leaves its other memory of that list (`lastSeen`) uncleared, here as on main.
The times in the table stay those of DLL `63525f2a`.

Not run in the game. **No statement about stutter follows**: that needs the frame comparison described below, and this change belongs to neither side of it.

## What still runs every update

- The comparison itself: the abilities and slots of the party, the rosters and the pairs. A change is therefore seen in the next update, as
  before. After the main reading of the abilities the bar looks up its own control again where it did before; that allocates nothing.
- The feat lists (1,896 bytes; 0 since M2, see above), turns (72 to 432) and saves (240 to 256). Not part of this work.
- Pair updates: 264 bytes without a pair, 779 to 1,147 with one, 1,555 with two. That is 24 bytes less than before each time: the list of pairs that could not be cleaned up is no longer copied while it is empty. The rest was not touched.
- The defense service (0) and the saddle check (0 with one pair or none, up to 540 with two).

## Checks

- `Overhead.Unchanged`: also that every ability and slot object of every unit stays the same, that the lookups find the right pair, and, for each of the mod's six controls by itself, that one the unit holds comes back in the next
  update after it was taken away, and that one it should not have goes. The two retired attack controls are never held in this test, so for them only the second is shown. 0.3.6 fails it, this branch passes.
- `Overhead.Registration`, `Scan`, `Shield`, `Phases`: both builds pass. A second copy of a feat is gone in the next update; an entry replaced inside the
  same array withdraws the feat in the same frame. The shield raises the mount's AC by 3 with Shield Focus and by 4 with both focus feats, once, and no longer when it is taken off, the rider dismounts or another mod removes the feat.
  A build with four faults put in on purpose (no guard before the scan, no progression, only replaced lists noticed, a focus feat read twice) fails exactly the checks meant for them.
- Lifecycle, adapter, ownership and ledger tests: replacements of the same number (slot, ability, character, pet, pair), duplicate or
  inactive abilities, a roster that changes inside a callback, the order of the shield's reads and writes. Eighteen new faults put into the code on purpose are each found, one of them a reserve list that is not released, one a save that sweeps nothing while the mod is off.
- After eight reviews of the whole change, tests were made stricter where they could pass without what they name. The main ones: both pairs are looked for from all four units and their command lists, before and after the measurement; a shield pass inside another one uses the same
  kind of list; the removing shield pass is judged alone; a sample inside another one has to report something of its own; a save while the mod is off, or its area gone, has to take away what was put there after the teardown. An attack on a mount counts its rider's shield as it is
  at that moment, before the next update; a sample that looks at a rider still mounted forgets when it first saw a command of theirs that has ended (after a dismount, outside a fight, that waits until the rider is looked at again, and a command already reported stays on the list of the reported. Both lists are emptied in a fight, outside ordinary play, after a failed sample and when the mod is switched off, that of the reported also above 256. All as in 0.3.6); two pairs are observed and described each by itself; what a failed shield pass had noted as wanted is not used by the next (what it had already taken off stays off); the lists that are used again hold nobody after a pass, a failed one or a switch-off. All unit tests also pass with two files of 0.3.6 in place of the new ones, `MountedShieldPolicy.cs` and `MountedToolbarLifecycle.cs`. That says nothing about the third,
  `MountedControlPlacementIntent.cs`: that it keeps the same weak reference for the same slot is new.
- `Overhead.Failing`: a queue that cannot be read, a log line that starts another sample, and a teardown that fails. After a failed teardown the **new roster cache is
  released**. The lifecycle's own records of units it still has to clean up stay until that is done, as in 0.3.6. No new leak was found, and none is claimed to be excluded.
- Two older ownership checks (`Test-WorldOwnershipContracts.ps1`, `chunk7/Test-Chunk7SixPairNativeOwnership.ps1`) had failed on this branch **and on 0.3.6** because the tests were out of date, not the
  mod. They are repaired without a changed expectation: 29 and 42 checks pass on both builds. With a lookup that ignores mounts, the second one fails.
- Also by hand: 126 faults put one at a time into the changed code, all run once more against the tests as they are now. 119 are found by the unit tests, the action bar's fixture, the `Overhead` cases or the ownership check. Seven are not found. Two of them change no result: in one the next step asks the
  same question again, in the other a retirement has already been dealt with when the changed line is reached. The other five would do harm only if a pass, or the release of a pair, started inside another one; nothing in the mod starts one there ([the seven edits](evidence/lower-overhead/INDEX.md#the-seven-faults-that-were-not-found)). The reviews corrected this list twice: one fault first called harmless was not (it lost the pair of which an old save had kept only one member), and a test
  changed after one review no longer found a fault it had found before.
- Three test scripts that the usual checks do not run, and three more that call them, had stopped working on this branch, because they copy or rebuild parts of the mod that changed. They are repaired; the mod was not at fault.
  339 scripts were run to find them. [Which, why, and what still fails on 0.3.6 as well](evidence/lower-overhead/INDEX.md#offline-on-data).
- Done by hand and not repeatable from this repository: old and new action bar rules (`MountedToolbarLifecycle.cs` with its records) gave the
  same result, step by step, for 40,000 random sequences of 60 steps.

Repeat the measurement for any build, one case at a time (`Unchanged:peace`, `fight`, `turns`, `two pairs`; `Scan:no buffs`, `twenty buffs each`, `turns`; `Shield:with Shield Focus`; `Phases:Horse`):

```powershell
.\scripts\Test-MountedInteractionBehavior.ps1 -Scenario "=Overhead.Unchanged:peace" -DllPath <DLL>
```

## In the game

On OLD LAPTOP, commit `fa7d5c1b`. The start (`mod-load-smoke`) ran beside eleven other mods and loaded no world; the other five ran with Mounted Combat alone in isolated test worlds. `kmtest` says `unknown` for every one of these runs, because GitHub had no room for the evidence; the results were
recovered from the laptop and checked again. [Runs, hashes and what is not shown](evidence/lower-overhead/INDEX.md).

| Test | What it showed |
| --- | --- |
| `mod-load-smoke` | The mod loads, beside eleven other mods; no play |
| `world-use` | A bag on foot, from the saddle, in reach, during a ride; called off by a ride, Hold and Stop |
| `bearboar-bear-charges` | Eight charges in real time, each with one strike of the rider and one of the Bear |
| `bearboar-elk-walks` | Rides in the pair's own turns, and a step after both have attacked |
| `bearboar-dog-save`, then `bearboar-cold` | Saved while mounted, loaded in a fresh game: the same pair, restored once. In every frame watched after the restoration neither had a cooldown and each had at least one reaction left. Not shown: what happens before that or between two frames, and that nothing was gained (nothing had been spent when it was saved) |

In the mod's own code the final build differs from the one tested by one property that only tests read (`ToolbarRoster.Holds`). The file tested was built on the laptop, whose compiler also wrote three descriptive marks more than the one on DATA ([builds](evidence/lower-overhead/INDEX.md#builds)). No run measured memory or frame times.

## The stutter: what a run in the game would need

Not possible with what the repository has. `MountedRuntimeMeasurement` covers 120 frames and counts collections for the whole window. The older measuring run
(`chunk7-owned-two-pair-campaign` with the allocation probe) needs the saves `KMC_AUTOMATION_BASELINE` and `KMC_AUTOMATION_WORKING`, which neither computer has. Even with them it could not say
whether a long frame and a collection fall together.

The isolated Cavalier plan can carry such a run: it makes its own world and needs no save of the owner. Missing, as a change of its own with its own review:

1. A sampler that is off unless asked for: arrays made before the start (frame number, clock, collection counts, time in the mod's update and hooks, all on one clock), written to a file only afterwards.
   The same sampler has to go into the build without this change, which has none.
2. A plan step that starts and ends it, with frame limit, camera, route, party and buffs fixed, and one empty run that measures the plan's own work in every frame (`PlanTick`) and its trace.
3. An entry in the plan reader for its file, and the review and commit pin that every plan has.

**The base must be the same on both sides:** 0.3.7 with and without this change, or the two frozen builds on 0.3.6, with the same recorder in both. An unchanged 0.3.6 against a build that also holds 0.3.7 would measure the Cavalier work too. M2 stays apart until the comparison is done.

**Exact next runs**, then, on one computer: the **group walk on foot**, without and with this change in turn, three fresh launches each, 30 s warm-up and 120 s recorded in each launch. Six launches answer this **one** question. The
mounted walk and the fight in real time follow in the same way: 18 launches for all three. One launch records one window; three windows would take 450 of the 480 seconds a run may last, before anything is set up. A batch may name five different selections;
six launches of one plan count as one of them. After two failures of the same selection no third launch is allowed without a change. A party with many buffs is a comparison of its own.

Reported for each launch: median, 95th and 99th percentile, longest frame, frames over 33.3, 50 and 100 ms a minute, every single long frame with its time, their spacing, and which of them contain a collection. No collection is forced and no
setting of the collector, save guard or evidence storage changes.

## The wider performance audit

It stays open. This branch answers M1, M5, the shield part of M3 and the observer part of M15. Nothing else in the list was changed.

| Item | State |
| --- | --- |
| M1 action bar, M5 pair lookup | here |
| M2 feat lists compared in every update | done as a change of its own (31 December, above); apart from the timing comparison, which has it on neither side |
| M3 shield passes | here, except for the two feat comparisons of a worn shield, which belong to M2 and went with it |
| M3 companion progression | measured: 32 bytes, about 4 µs. No change proposed |
| M4 defense scan | measured: 0 bytes, 3.3 µs at 660 buffs, once in thirty updates. No change proposed |
| M6 portraits, M7 zones, M8 seat and pose, M10 mount availability | open, not measured |
| M9 saddles | the recurring check: 0 bytes, 540 with two pairs. First fitting open |
| M11 paths of a refused click, M12 reactions, M13 charge | open, not measured; they cost when used, not in every update |
| M14 saves | measured: 240 to 256 bytes in every update. Save time itself open |
| M15 | the observer's marker line is done here; the record of a finished charge is open |
