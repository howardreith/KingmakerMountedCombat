# The tests that #172 left for later (KI12B)

Release 0.3.8 (#172) made the mod do less while nothing changes. Four situations were left without a test. They now have one each, in `tests/MountedInteractions/Deferred.cs`. The scenarios run the mod's built DLL inside the game's own code, offline: the real action bar slots, the real order queue, the game's own markers. **No game was started for this, and the mod's code is not changed.**

**Result: no fault was found.** Main `c24da019b` (0.3.9 and mounted Pounce, before 0.3.10; DLL SHA-256 `30690a92…1a1c16`) passes all 64 cases, planted faults included ([record](deferred-regressions-main.txt)), and so does this branch ([record](deferred-regressions-now.txt)). These were missing tests, not hidden defects.

| ID | What is played | What must hold |
| --- | --- | --- |
| KI12B1 | Rider and pet are both replaced by new objects **with the same ids**: on foot, riding, and each also as a load (a new player object and the saved places of the button) | The button stands once, in the player's place, bound to the new rider. One click puts the new two on, one takes them off, each by exactly one successful transition. While they ride, the mod's register holds one owner and one pair, found by both units and both lists of orders; afterwards it is empty and every pair's place is free. Of everything written to the old two since they ended, only one write remains: the button is taken off, once, in the next update. Every later frame is watched: bar, abilities, buffs, features, orders |
| KI12B2 | The pet's link breaks **in the middle** of the repair of the bar, right after the first ability is given back: no pet, another master, a link to a stray horse, and no pet while the player fills the button's place | Looked at twice: right after the broken repair, and after the next update. Whatever is left is tried on the pet and on the stray: nothing is accepted, ordered, paid or ridden. The player's bar is compared place by place in every frame, also the moved, emptied and filled places. When the link returns, the control is there once and leads to the rider's own animal |
| KI12B3 | A walk in a fight, in turns, in real time and stopped halfway, beside a friend with an order of their own. A move in a fight that asks for a marker though nobody ordered it. And one written fight, frame by frame, with the observer on and off | No marker exists at first; the game makes them. Each is seen at its own order's destination in every frame while that order lasts, and in no other; the rider and the enemy have none. The observer tells of the wrong marker once, names the right order, does not repeat it in two seconds, and keeps nothing when the order is over. Every frame of the written fight is the same with the observer and without: places, orders and their targets, costs, turn, blows. The walk is paid by its length, the rider strikes once and pays for it, nobody else strikes |
| KI12B4 | A move that asks for a marker is given to the game's queue behind one that does not: it gets its turn, or the game takes back exactly this order, while it waits or on its way | No marker before its turn. Then one at its own destination until it arrives or is taken back. Taken back while it waits, it never begins and never shows one, and the first move arrives. The next order works |

## What this made visible

- **Right after the broken repair one ability is still there.** The first one given back (mounting, which is not on the bar) stays until the next update. It can be used on no animal, and nor can the button. The next update removes it. To try it reserves an empty place for a pair; the next update frees that, too.
- **A button may keep its place without its animal.** If the pet names another master, the button stays where it was, without its ability: pressing it does nothing. When the pet is the rider's again, it works again, in the same place.
- **A rider without any pet, or whose link names a stray, gives the button up.** The ability returns with the animal, and the player puts the button back on the bar. That is the rule for an animal lost for good, unchanged here.
- **A fight in turns ends a friend's walk.** There the friend has the same order once more, which waits for the friend's turn. The observer's move waits in turns as well, so its marker is the one of the pair's last walk.

## Planted faults

Forty-three of the 64 cases plant one fault in the running mod, or in the game's answer, and require that the check which names it notices it. Any other reported error still fails the case.

- **KI12B1:** the roster compared by ids; a departure missed; an end nobody hears of (riding, and as a load); the saved places lost (both loads); a late write to the old rider's bar and a late ability, each without a trace on the unit; the two registered twice.
- **KI12B2:** the repair goes on with the old link (all four ways it breaks); the pet's master is not asked (another master, stray); the wrong place cleared; the button's place forgotten; a filled place not seen.
- **KI12B3:** another one's marker gone for one frame, and the marker staying after the order (all three fights); a marker for the rider; the observer resting in a fight, and repeating itself (real time and turns); a mount that pays 0.002 seconds a frame too much and a second blow, each in one of two compared fights and in a single one.
- **KI12B4:** the marker placed when the move is queued (all three); the waiting move taken for the one under way; a placement not written down; the marker staying (arrival and taking back); the taking back not heard.

## What the earlier tests would have let through

Four faults were built into the mod, each in a build of its own, and both groups of tests were run on each ([record](deferred-regressions-mutations.txt): change, DLL, commands, failing checks). "Earlier" is the component tests (1842), `Test-MarkerOwnershipContracts.ps1` (18) and the 19 scenarios of the mod's updates. "New" is the 19 cases without a planted fault.

| Fault | Earlier tests | New tests |
| --- | --- | --- |
| The list of characters is compared by id instead of by object | all pass | 1 fails: the new rider's button is not bound |
| The pet's master is not asked | all pass | 2 fail: the button is given back for another's animal and for a stray |
| A waiting marked move counts as the one under way | 1 fails, for another reason: the queue is read in a case where it cannot be read. None names a wrong marker | 3 fail: a marker is owed too early |
| The observer does not look during a fight | all pass | 4 fail: the wrong marker is not told, the walk not seen |

## Limits

- Offline: the bar, the queue and the markers are the game's own code, but nobody saw them on a screen. Ways are straight lines, and time runs in even steps.
- A load is played as what it leaves (a new player object, new units, the mod's saved rows), not by reading a save file.
- Other mods' changes of the bar, more than one pair, and markers in other game modes are not played here.
- The game's own removal of an order is used for taking it back; the Stop button is played in the fight only.
