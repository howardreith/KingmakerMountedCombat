# What Mounted Combat costs while nothing changes

29 December 2026, branch `codex/mounted-combat-lower-overhead`. **Checked offline only; not run in the game, not released.**
No rule, control, message or save changes. A stutter was reported; no log shows that Mounted Combat or a garbage collection caused it.

Up to 0.3.5 every update rebuilt lists for the action bar, also when nothing had changed and nobody was mounted. The game's memory
collector has to clear such garbage, and that can cause short stops. The mod now compares what is there and builds lists only for a difference.

## What changed

| Part | Before | Now |
| --- | --- | --- |
| Action bar (`NativeMountedControlService.Toolbar.cs`, `MountedToolbarLifecycle.cs`) | For every rider and update: a fact list per control, the bar's lists and sets, new weak references, the reserve collected three times | One read of the abilities, the rosters and the slots in place. Every reference is compared, not only counts. A difference runs the earlier full path, in its earlier order |
| Pair of a unit (`MountedPairRegistry.cs`, `MountedWorldService.cs`) | A normalised id and a search object for every unit, townspeople included, at each animation step | The exact unit is looked for among the owners first (at most twelve). The id still decides for those found |
| Mounted Shield (`MountedShieldPolicy.cs`, `MountedShieldService.cs`) | Copies of the pairs and four lists, twice per update | Nothing for records that are wanted as they stand; every difference runs the earlier pass |
| Exploration observer | Log text built four times a second for a line that is rarely written | Text only when the line is written |

What is kept between updates: the two roster lists, which hold units of the current player only and are released with that player, when an
area unloads, and when the mod is switched off; and working lists that are empty between uses. No timer, "changed" flag, new hook, new
dependency or collector setting was added.

## Measured offline

Installed game code with a stand-in for Unity, on the desktop runtime. Six party members with 24 abilities and 18 filled slots each, six in
reserve, 20 townspeople. Each number is the middle of five trials of 500 calls after 100 warm-up calls; the five trials differed by less than
0.1 % and an empty call counted 0 bytes. Baseline: main `47b9c7ff`. **The game's own runtime allocates different sizes; only the comparison counts.**

| Bytes for one call | State | Before | After |
| --- | --- | ---: | ---: |
| Whole update of the mod | dismounted | 33,734 | 832 |
| | mounted, peace | 35,213 | 1,477 |
| | mounted, fight without turns | 35,505 | 1,727 |
| | mounted, the rider's turn | 35,137 | 1,359 |
| | two pairs, peace | 43,829 | 3,008 |
| Action bar alone | dismounted | 32,264 | 0 |
| | mounted, peace | 32,664 | 0 |
| | two pairs, peace | 39,104 | 0 |
| Mounted Shield, both passes, nobody with the feat | all | 416 | 0 |
| Exploration observer, one sample (four a second) | dismounted | 768 | 0 |
| | mounted, peace | 3,560 | 64 |
| Pair of an unrelated unit | all | 136 | 0 |
| Pair of the rider | mounted | 160 | 0 |
| Pair of an unrelated command list | one pair | 152 | 0 |

The whole update took 110 to 156 µs before and 40 to 55 µs after on this computer; four runs shared it, so take the times as rough.

Not measured: anything in the game. That includes frame times, long frames, collections and the cost of the hooks. **No statement about
stutter follows from this table.**

## What still runs every frame

- The comparison itself: every ability and slot of the party, the rosters and the pairs. A change is therefore seen in the next update, as before.
- The updates of the pairs (264 bytes idle, 777 to 1,145 for one mounted pair), of the turn (72 to 192) and of saves (240). They were not part of this work.
- The defense service and the saddle check were measured and left alone: 0 bytes each with one pair or none. With two pairs the saddle
  check averages 540 bytes per frame.

## Checks

- `tests/MountedInteractions/Overhead.cs` holds the zeros above in the game's own code, checks that every ability and slot object stays the
  same, and that a control taken away comes back in the next update. The baseline fails it, this branch passes.
- Lifecycle and adapter tests: replacements of the same number (slot, ability, character, pet, pair), duplicate or inactive abilities, a
  roster that changes inside a callback, release of the kept lists. Eight new faults put into the code on purpose are each found.
- The old and the new action bar code gave the same result, step by step, for 40,000 random sequences of 60 steps (moves, removals,
  reserve, saves, loads, broken loads). This comparison is not in the repository.

Repeat the measurement for any build, one state at a time (`peace`, `fight`, `turns`, `two pairs`):

```powershell
.\scripts\Test-MountedInteractionBehavior.ps1 -Scenario "=Overhead.Unchanged:peace" -DllPath <DLL>
```
