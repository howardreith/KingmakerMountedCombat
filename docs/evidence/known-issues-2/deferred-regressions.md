# The tests that #172 left for later (KI12B)

Release 0.3.8 (#172) made the mod do less while nothing changes. Four situations were left without a test. They now have one each, in `tests/MountedInteractions/Deferred.cs`. The scenarios run the mod's built DLL inside the game's own code, offline: the real action bar slots, the real order queue, the game's own markers. **No game was started for this, and the mod's code is not changed.**

**Result: no fault was found.** Main `c24da019b` (0.3.9 and mounted Pounce, before 0.3.10; DLL SHA-256 `30690a92…1a1c16`) passes all 83 cases, planted faults included ([record](deferred-regressions-main.txt)), and so does this branch ([record](deferred-regressions-now.txt)). These were missing tests, not hidden defects.

| ID | What is played | What must hold |
| --- | --- | --- |
| KI12B1 | Rider and pet are both replaced by new objects **with the same ids**: on foot, riding, and each also as a load (a new player object and the saved places of the button) | The button stands once, in the player's place, bound to the new rider. One press of the button puts the new two on (the button asks for the animal, it is the same button and still waits in each of three frames, nobody rides before the next click is on the new pet, and that click is accepted), one takes them off without a target, and both again for a second ride, each by exactly one successful transition, and nobody gets on or off otherwise. While they ride, the mod's register holds one owner and one pair, found by both units and both lists of orders; afterwards it is empty, would take the two again, nothing leads from them to a pair, and every pair's place is free and fit for the next pair: the second ride needs no other one. Of everything written to the old two since they ended, only one write remains: the button is taken off, once, in the next update. Every later frame is watched: every field of the old two, of the entries on their bar and of their abilities, buffs, features and orders, and the new rider's bar and button. The player finds the button in the list of abilities, before each ride, during it and after it, and no other control for getting on or off. After each ride the rider stands on the ground. Nobody else has one |
| KI12B2 | The pet's link breaks **in the middle** of the repair of the bar, right after the first ability is given back: no pet, another master, a link to a stray horse, and no pet while the player fills the button's place | Looked at twice: right after the broken repair, and after the next update. A click on the button chooses nothing. Then the ability that is left is chosen on purpose and tried on the pet and on the stray: nothing is accepted, ordered, paid or ridden. The click leaves the mod's abilities there. The player's bar, as it was filled before the mod touched it or the game first read it, is compared in every frame, every place with what its entry holds, also the moved, emptied and filled places. When the link returns, the control is there once, as the only one for getting on and off in the list where the player finds it, and leads to the rider's own animal |
| KI12B3 | A walk in a fight, in turns, in real time and stopped halfway, beside a friend with an order of their own. A move in a fight that asks for a marker though nobody ordered it. And one written fight, frame by frame, with the observer on and off | In the cases about the markers none of these units has one at first; the game makes them. Each is placed in the very frame in which its unit sets out, at its own order's destination, and seen there in every frame while that order lasts, and in no other, neither its mark nor its object, even if the game has lost sight of it; seen means that nothing above it hides it and that it has its own size; the rider and the enemy have none. The observer tells of the wrong marker once, names the right order, the place where the marker really is and the frame it was put there, does not repeat it in two seconds, tells of the next order when that takes its place at once and leads to the same point, and keeps nothing when the order is over. Whatever is compared of the units and the turn between the written fights is also the same right before and right after each of its looks, and where it takes a sample, so is everything that can be reached from the game, the markers and the mod's pairs, field by field (not blueprints, the log and what is Unity's own). Every frame of the written fight is the same with the observer and without: every blow so far; of every unit its place, damage, conditions, buffs, abilities, resources, values, bar, orders, the way left to go, speed, view, marker with its strength, all five waits and the number of reactions, and the whole turn. (This fight begins with the markers that the test world gives its units.) The walk is paid by its length, the rider strikes once and pays for it, nobody else strikes, nobody owes a reaction or a swift action, and the waits for the initiative stay as the fight began with them |
| KI12B4 | A move that asks for a marker is given to the game's queue behind one that does not: it gets its turn, or the game takes back exactly this order, while it waits or on its way | No marker before its turn. Then one at its own destination until it arrives or is taken back. Taken back while it waits, it never begins and never shows one, and the first move arrives. The next order works. The first move has really arrived when the second one begins |

## What this made visible

- **Right after the broken repair one ability is still there.** In all four ways of breaking, exactly the first one given back (mounting, which is not on the bar) stays until the next update, and the button is in its place without its ability. The button chooses nothing, and the ability can be used on no animal. Where the link still names an animal (another master, a stray), to try the ability reserves an empty place for a pair; without a pet it reserves none. The next update removes the ability and frees the place. Each of these is checked in each case.
- **A button may keep its place without its animal.** If the pet names another master, the button stays where it was, without its ability: pressing it does nothing. When the pet is the rider's again, it works again, in the same place.
- **A rider without any pet, or whose link names a stray, gives the button up.** The ability returns with the animal, and the player puts the button back on the bar. That is the rule for an animal lost for good, unchanged here.
- **To stop the rider's own agent changes nothing that is compared.** It was tried in the observer, as it tells of a marker on the way, and nothing differed. A change of this agent's speed limit at the same moment is noticed.
- **A fight in turns ends a friend's walk.** There the friend has the same order once more, which waits for the friend's turn. The observer's move waits in turns as well, so its marker is the one of the pair's last walk: the observer names that place and the frame of that walk, and both are checked against the placement the game made.

## Planted faults

Sixty-one of the 83 cases plant one fault in the running mod, or in the game's answer, and require that the check which names it notices it. Where a fault makes the mod report an error, exactly this error is expected, word for word and once; any other reported error fails the case.

- **KI12B1:** the roster compared by ids; a departure missed; an end nobody hears of (riding, and as a load); the saved places lost (both loads); a late write to the old rider's bar and a late ability, each without a trace on the unit; a late change inside an entry of that bar; the two admitted to a second pair for one frame.
- **KI12B2:** the repair goes on with the old link (all four ways it breaks); the pet's master is not asked (another master, stray); the wrong place cleared; the button not bound again when the pet is back; a filled place not seen; a click on the button that chooses the ability left over (no pet, another master); an entry of the player's bar that gets another one's ability (no pet, stray); the button missing from the list of abilities (no pet, another master).
- **KI12B3:** another one's marker gone for one frame, and the marker staying after the order (all three fights); a marker for the rider, and the pair's marker five frames late (real time and turns); the observer resting in a fight, repeating itself, and taking the rider's swift action when it tells (real time and turns); the observer changing the speed limit of the mount or of the rider's own agent, or the end of the mount's way, when it tells (real time); the observer naming the destination instead of the marker's place (turns); a mount that pays 0.002 seconds a frame too much, a second blow, and the wait after a reaction, each in one of two compared fights and in a single one.
- **KI12B4:** the marker placed when the move is queued (all three), and placed late; the waiting move taken for the one under way; a placement not written down; the marker staying (arrival and taking back); the taking back not heard.

## What the earlier tests would have let through

Sixty-three faults were built into the mod, each in a build of its own. Faults 5 to 41 and 43 to 63 are counterexamples of the second review (eight), the third and the fourth (four each), the fifth (five), the sixth, the seventh, the eighth and the ninth (four each), the tenth and the eleventh (five each), the twelfth (six) and the thirteenth (five); fault 42 tests the comparison of everything in reach. Eight faults were played with both groups of tests, and 55, marked "not run", only with the one new case that matters ([record](deferred-regressions-mutations.txt): change, DLL, commands, failing checks). "Earlier" is the component tests (1842), `Test-MarkerOwnershipContracts.ps1` (18) and the 19 scenarios of the mod's updates. "New" is the 19 cases without a planted fault; only the second failure while a pair is taken apart was played with a case that plants one.

| Fault | Earlier tests | New tests |
| --- | --- | --- |
| The list of characters is compared by id instead of by object | all pass | 1 fails: the new rider's button is not bound |
| The pet's master is not asked | all pass | 2 fail: the button is given back for another's animal and for a stray |
| A waiting marked move counts as the one under way | 1 fails, for another reason: the queue is read in a case where it cannot be read. None names a wrong marker | 3 fail: a marker is owed too early |
| The observer does not look during a fight | all pass | 4 fail: the wrong marker is not told, the walk not seen |
| A click on the button that fails chooses the Mount ability that is left | not run | fails: the click chooses it |
| The observer takes the rider's swift action when it tells of a marker | all pass | 2 fail: the observer does more than look |
| The observer leaves the rider the wait after a reaction | all pass | 7 fail: the observer does more than look |
| To clear a place changes what another entry of the bar holds | all pass | 7 fail: three on the rider's own bar, four on the old rider's |
| The Mount / Dismount ability is hidden from the list | all pass | 8 fail: the player cannot find the control |
| The interrupted repair reports an error | not run | fails: the error is reported |
| The observer names the destination instead of the marker's place | not run | fails: the marker was put elsewhere |
| The mount's first marker comes six frames late | not run | fails: its order had set out before |
| To give back the saved places copies one entry of the bar into another place | not run | fails: the new rider's bar is not as it was filled |
| The mount's first order asks for its marker only after the first steps | not run | fails: the mount had walked before |
| A click on the button that fails takes the Mount ability that is left | not run | fails: the ability is gone after the click |
| The observer dims the marker that it looks at | not run | fails: the observer does more than look |
| When the order is over, the marker loses its mark but its object stays | not run | fails: the object is still there |
| The observer changes the mount's speed limit when it tells of a marker | not run | fails: the observer does more than look |
| A pair that is over leaves its rider in the mod's register | not run | fails: the two could not ride again |
| The Mount ability that the button stands for is in the list, too | not run | fails: the list shows two for the same thing |
| When the order is over, the game forgets the marker, but it is still there | not run | fails: it is still seen |
| The observer changes the speed limit of the rider's own agent when it finds a marker that nobody ordered | not run | fails: the observer does more than look |
| After a ride the rider does not get the game's own way of moving back | not run | fails: no second ride |
| The Dismount ability that the button stands for is in the list, too | not run | fails: the list shows two during the ride |
| The two are admitted to a second pair for one frame | not run | fails: two pairs know them |
| The button keeps the Mount ability after the click that chooses it | not run | fails: the button is not the same any more |
| The list of orders of a rider still leads to the pair after the ride | not run | fails: it leads there |
| The observer changes the end of the mount's way when it tells of a marker | not run | fails: the observer does more than look |
| When the order is over, the marker is taken apart, but its object stays | not run | fails: the object is still there |
| After a ride the pair's place cannot be used again | not run | fails: the place is not free |
| The button shows the animal by itself, without the player's click on it | not run | fails: the button does not wait for the animal |
| The mount's marker hangs below an object that is switched off | not run | fails: the marker is not seen |
| The mod drops the chosen Mount ability in its next update | not run | fails: the button does not wait any more |
| A marker has no size from the beginning | not run | fails: it is not placed in its own size |
| The observer moves the rider's view when it tells of a marker | not run | fails: the observer does more than look |
| The unmarked move ends halfway, as if it had arrived, when another one waits | not run | fails: it has not arrived |
| The observer puts the order it tells of back into the queue | not run | fails: the observer does more than look |
| The observer throws the rider down when it tells of a marker | not run | fails: the observer does more than look |
| The first reading of a bar copies one place over another | not run | fails: the player's arrangement is not left as it is |
| The observer gives the rider experience when it tells of a marker | not run | fails: the observer does more than look |
| The old pet is led to the new rider, late | not run | fails: the old two do not stay as they are |
| The first reading of a bar copies an entry into the places it adds | not run | fails: the player's arrangement is not left as it is |
| What the player has chosen is dropped for one update | not run | fails: the button does not wait in every frame |
| The observer takes another order to the same point for the one it has told of | not run | fails: the next order is not told |
| The script of the marker that all others are copied from is switched off | not run | fails: the marker is not seen |
| The mod takes the master from a pet that is not its rider's | not run | fails: the pet has another master than it had |
| The saved places are given back without the update that binds the button | not run | fails: the button is not there at once |
| The observer writes the marker down for the order it finds going there | not run | fails: the marker stands for another order |
| The line of the observer names no generation of the pair | not run | fails: the line lacks what belongs to it |
| Another hidden control is given back first | not run | fails: it is not the ability to mount |
| While the saved places are given back the rider gets no ability to mount | not run | fails: a click on the button asks for nothing |
| The mod says that it gives an ability back before it does | not run | fails: the ability is not there when the mod says so |
| While the player chooses, another one is led to the pet | not run | fails: somebody has another pet than they had |
| The observer writes the frame of a marker anew at each look | not run | fails: the observer does more than look |
| The first reading of a bar takes away an ability that is not on it | not run | fails: the player's arrangement is not left as it is |
| The observer begins its line twice | not run | fails: the line has more than belongs to it |
| A marker is written down when its move only joins the queue | not run | fails: the mod has a marker written down that the game never placed |
| The button keeps the Mount ability after the first click that follows a load | not run | fails: the click does not leave the button as it is |
| To give the ability to mount back leads another one to the pet | not run | fails: somebody has another pet than they had |
| A move that waited is not the player's any more when it gets its turn | not run | fails: the move is not the player's |
| An entry of the bar is gone for one update before the button is in its place | not run | fails: the player's arrangement does not stay |
| The observer takes another order of the same kind for the one it has told of | not run | fails: the next order is not told |
| A second failure while a pair is taken apart, beside the one that the case plants (an end nobody hears of) | not run | fails: another error than the expected one is reported |

## Limits

- The case that compares the two written fights plays both in processes of their own, so it has 180 s; every other case keeps its 60 s. A case that is stopped takes the processes that it started along, and none begins before that is certain. This was tried once with a shortened limit in the middle of the first fight.
- Offline: the bar, the queue and the markers are the game's own code, but nobody saw them on a screen. Ways are straight lines, and time runs in even steps.
- A load is played as what it leaves (a new player object, new units, the mod's saved rows), not by reading a save file.
- Other mods' changes of the bar, more than one pair, and markers in other game modes are not played here.
- The game's own removal of an order is used for taking it back; the Stop button is played in the fight only.
