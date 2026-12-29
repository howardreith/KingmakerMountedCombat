# What Mounted Combat costs while nothing changes

29 December 2026, branch `codex/mounted-combat-lower-overhead`. **Checked offline only; not run in the game, not released.**
No rule, control, message or save changes. A stutter was reported; no log shows that Mounted Combat or a garbage collection caused it.

Up to 0.3.6 every update rebuilt lists for the action bar, also when nothing had changed and nobody was mounted. The game's memory
collector has to clear such garbage, and that can cause short stops. The mod now compares what is there and builds lists only for a difference.

## What changed

| Part | Before | Now |
| --- | --- | --- |
| Action bar (`NativeMountedControlService.Toolbar.cs`, `MountedToolbarLifecycle.cs`) | For every rider and update: a fact list per control, the bar's lists and sets, new weak references, the reserve collected three times | The abilities, the slots and, at each request, the rosters are read in place. Every reference is compared, not only counts. A difference runs the earlier full path, in its earlier order |
| Pair of a unit (`MountedPairRegistry.cs`, `MountedWorldService.cs`) | A normalised id and a search object for every unit, townspeople included, at each animation step | The exact unit is looked for among the owners first (at most twelve). For those found the id still decides, compared without writing a new text |
| Mounted Shield (`MountedShieldPolicy.cs`, `MountedShieldService.cs`) | Copies of the pairs, four lists and an object of terms, twice per update | The same pass in the same order. Its working list is reused and its records are copied again only after a change |
| Exploration observer | Log text built four times a second for a line that is rarely written | The values are read as before; text only when the line is written |

What is kept between updates: the two roster lists and the list of everything they were read from (party, reserve, detached and former
companions, pets, pairs), released with that player, when an area unloads and when the mod is switched off; the shield's own records a second
time as a fixed list; and working lists that are empty between uses. No timer, "changed" flag, new hook, new dependency or collector
setting was added.

## Measured offline

`tests/MountedInteractions/Overhead.cs`: installed game code with a stand-in for Unity, on the desktop runtime. Six party members with 24
ordinary abilities and 18 filled slots each, six in reserve, 20 townspeople. The party, the reserve, the mounts and the measured
townsman have Guid ids as in the game. Bytes are the thread's allocation
counter as an average for one call: five trials of 500 calls after 100 warm-up calls. All five gave the same number, except the saddle check with two pairs
(518 to 540); an empty call counts 0. Baseline: 0.3.6 (main `17e0634d`). **The game's own runtime allocates different sizes; only the comparison counts.**

| Bytes for one call | State | Before | After |
| --- | --- | ---: | ---: |
| Whole update of the mod | dismounted (also after a ride) | 38,934 | 832 |
| | mounted, peace | 41,167 | 1,535 |
| | mounted, fight without turns | 41,284 | 1,727 |
| | mounted, the rider's turn | 40,916 | 1,359 |
| | two pairs, peace | 50,983 | 3,120 |
| Action bar alone | dismounted | 37,400 | **0** |
| | one pair | 37,800 | **0** |
| | two pairs | 44,912 | **0** |
| Mounted Shield, both passes, nobody has the feat | dismounted | 480 | **0** |
| | one pair | 1,056 | **0** |
| | two pairs | 1,648 | **0** |
| Pair of an unrelated unit | all | 232 | **0** |
| Pair of the rider / of the mount | mounted | 256 / 424 | **0** |
| Pair of an unrelated command list | one pair | 152 | **0** |
| Observer, one sample (four a second) | dismounted | 768 | 0 |
| | one pair, peace / fight | 3,560 / 3,184 | 64 |

The test fails if one trial of a bold number is not 0; the others are only reported. Time for the whole update, one state
after the other: 59 to 81 µs before, 18 to 32 µs after. One run each, on a computer in use: a direction, not a frame time.

Not measured: a mounted rider who carries a shield, with or without the feat (the game's own list of modifiers still allocates there, as
before), and anything in the game: frame times, long frames, collections, the cost of the hooks. **No statement about stutter follows from this table.**

## What still runs every frame

- The comparison itself: the abilities and slots of the party, the rosters and the pairs. A change is therefore seen in the next update, as
  before. After the main reading of the abilities the bar looks up its own control again where it did before; that allocates nothing.
- Pair updates (264 bytes without a pair, 779 to 1,147 with one, 1,555 with two), turns (72 to 432) and saves (240 to 256). Not part of this work.
- The defense service and the saddle check were measured and left alone: 0 bytes each with one pair or none. With two pairs the saddle
  check averages up to 540.

## Checks

- `Overhead.cs` also checks that every ability and slot object stays the same, that the lookups find the right pair, and that a control
  taken away comes back in the next update. Main fails it, this branch passes.
- Lifecycle, adapter, ownership and ledger tests: replacements of the same number (slot, ability, character, pet, pair), duplicate or
  inactive abilities, a roster that changes inside a callback, the order of the shield's reads and writes, release of the kept lists, also
  after a save while the mod is off and after a failed teardown. Thirteen new faults put into the code on purpose are each found.
- `Overhead.Failing`: a queue that cannot be read, a log line that starts another sample, and a teardown that fails. Main and this branch
  pass alike.
- Done by hand and not repeatable from this repository: old and new action bar rules (`MountedToolbarLifecycle.cs` with its records) gave the
  same result, step by step, for 40,000 random sequences of 60 steps.

Repeat the measurement for any build, one state at a time (`peace`, `fight`, `turns`, `two pairs`):

```powershell
.\scripts\Test-MountedInteractionBehavior.ps1 -Scenario "=Overhead.Unchanged:peace" -DllPath <DLL>
```
