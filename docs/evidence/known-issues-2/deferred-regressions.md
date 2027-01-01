# The tests that #172 left for later (KI12B)

Release 0.3.8 (#172) made the mod do less while nothing changes. Four situations were left without a test. They now have one each, in `tests/MountedInteractions/Deferred.cs`. The scenarios run the mod's built DLL inside the game's own code, offline: the real action bar slots, the real order queue, the game's own marker table. **No game was started for this, and the mod's code is not changed.**

**Result: no fault was found.** Released main (`c24da019`, DLL SHA-256 `30690a92…1a1c16`) passes all 25 cases, planted faults included ([record](deferred-regressions-main.txt)), and so does this branch ([record](deferred-regressions-now.txt)). These were missing tests, not hidden defects.

| ID | What is played | What must hold |
| --- | --- | --- |
| KI12B1 | Rider and pet are both replaced by new objects **with the same ids**: on foot, riding, and each also as a load (a new list of characters) | The live pair, the button and the abilities belong to the new two. The button stands once, in the place the player gave it; pressing it mounts and dismounts the new pair. The old two lose the mod's own button and abilities in the next update, keep everything else, and nothing is written to them afterwards |
| KI12B2 | The pet's link breaks **in the middle** of the repair of the bar, right after the first ability is given back: no pet, another master, a link to a stranger, and no pet while the player fills the button's place | No live control for an animal that is not the rider's; nobody is paired; the player's own places stay as they are, also those changed meanwhile; an occupied place is not taken. When the right link returns, the control is there once and leads to the rider's own animal |
| KI12B3 | A walk in a fight, in turns, in real time and stopped halfway, beside a friend with an order of their own. And one written fight, frame by frame, with the observer on and off | The pair has one marker, on the mount; it comes once and goes once; the rider's never shows. The friend's marker stays. Turn order, places, costs and orders are the same in every frame, with the observer and without |
| KI12B4 | A move that asks for a marker waits behind one that does not: it gets its turn, is taken back while waiting, or is taken back on its way | No marker while the unmarked move is under way. Then it belongs to the waiting move alone and goes once. A move taken back while it waits never shows one |

## Two rules this made visible

- **A button may keep its place without its animal.** If the pet names another master, the button stays where it was, without its ability: pressing it does nothing. When the pet is the rider's again, it works again.
- **A rider without any pet, or whose link names a stranger, gives the button up.** The ability returns with the animal, and the player puts the button back on the bar. That is the rule for an animal lost for good, unchanged here.

## What the earlier tests would have let through

Three faults were put into released main, each in a build of its own. "Earlier" is main's component tests (1842), `Test-MarkerOwnershipContracts.ps1` (18) and the 19 scenarios of the mod's updates.

| Fault | Earlier tests | New tests |
| --- | --- | --- |
| The list of characters is compared by id instead of by object | all pass | 2 fail: the new rider's button is dead |
| The pet's master is not asked | all pass | 1 fails: two abilities stay for another's animal |
| A waiting marked move counts as the one under way | 1 fails, for another reason: the queue is read in a case where it cannot be read. None names a wrong marker | 4 fail: a marker is owed too early |

Beside these, ten cases plant a fault in the running mod and require that one named check notices it: the three above and a missed departure, an unheard end, a neighbour's place cleared, another one's marker hidden, a second marker for the rider, a placement not written down, and an observer that costs the mount 0.002 seconds a frame.

Limit: the bar, the queue and the markers are the game's own, but nobody saw them on a screen.
