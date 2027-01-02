# What a mounted rider does to the world: one service, 28 December 2026

**Released in 0.3.6 (#161). Checked offline; in the game only a loot bag was used (see below).** Doors, skill checks, traps, chests, corpses, people, buttons and abilities
used to be repaired one at a time, each with its own command, gate and clean-up. They now go through one service. The game's own
order stays installed and decides everything that is a rule: selection, range, sight, cost, checks, outcome. The mod only lets the
mount do the walking.

## The parts (`src/KingmakerMountedCombat/Integration`)

| File | What it answers for |
| --- | --- |
| `MountedInteractionDirector.cs` | The service. Admits an order, binds it when the mount can walk for it, ticks it, ends it. |
| `MountedCarriedApproach.cs` | One order's walk: the mount's move, progress, stalls, retries, arrival. |
| `MountedRiderOrders.cs` | A newer order ends an older one although the two run on different units; the stick; the travel an order replaces. |
| `MountedDoorWatch.cs` | A pair does not shut a door on itself, and settles for one that moved as soon as the order is over and the mount is free. One report for each use. |
| `MountedDoorOccupancySettlement.cs` | The settling itself: waits for the navmesh, then steps aside if need be, at most 2.5 m. |
| `MountedInteractionJournal.cs` | Turn rule, messages to the player, log records. |
| `InteractionOrderOrigin.cs` | Who gave the order: the player, a scene, or the party AI. |
| `IMountedInteractionHost.cs` | The few facts the service needs from the combat controller. |

Rules without engine types are in `Domain/MountedCarriedApproachPolicy.cs`, `MountedApproachPolicy.cs`, `MountedApproachLifecycle.cs`,
`MountedDoorOccupancyPolicy.cs` and `MountedDoorSettlementLifecycle.cs`. The special door command that replaced the game's own is gone.

A new kind of object needs a line in the classifier (`MountedCarriedInteractionFactReader`) and a place in the scenario lists, no new
command and no new gate.

## What changes for the player

- A door is opened by the game's own order, like everything else.
- An armed trap, a door in a turn and an ability out of reach end when the player walks, attacks, presses Stop or Hold, or takes the
  stick (which the game ignores in a fight). Before, a trap order went on against the walk, and an ability was used after it.
- In a turn a walk ordered with only the mount selected (right click on the local map) ends what the mount was carrying the rider to, as
  the rider's own walk does. Before, the mount came back for it after the walk; in 0.3.x only a door was spared that. Whatever the rider
  can do from the saddle stays, and so does everything when only the selection changes. A mouse click in the world is ignored by the
  game while somebody walks.
- A gamepad order given during a walk turns the pair at once, as a mouse click does. Before, it waited for the walk's end.
- Stop and Hold work with the mount selected. Hold leaves alone what has not set out, even if its target has just gone out of reach, as on
  foot. So does the stop that a trap order gives everybody who is selected.
- In the rider's turn a walk that the game can only queue, because the mount is busy with something that cannot be interrupted, is refused and
  taken out of the mount's queue, also when the click itself ends in a fault. What the mount is doing goes on: the game's mark to end it early
  is taken back. In 0.3.3 the walk stayed there, took the mount's slot without ever starting, and the pair stood until the turn ended.
- An order given in another unit's turn is refused in words for every kind of object, not only for doors.
- The stick replaces every standard action that still waits, in reach or not, and anything else that is out of reach, as on foot. An order
  given while the stick is already held is used if it is in reach.
- A door that moves while the mount is busy is settled afterwards. So is one whose use another mod's fault cut short; before, such a
  use left the pair standing in the door's way.

## How it is tested

`scripts/Test-MountedInteractionBehavior.ps1` plays scenarios in the real `Assembly-CSharp` with the compiled mod and the real Harmony.
Replaced are Unity's native side and a few methods of the game that depend on it: reading the pointer, the path search, the obstacle
queries, the navigation grid of a fight in turns, and showing weapons in the hands. The scenarios are written as a player would tell them ("Hold ends the walk to the target") and
know nothing of the classes above. Most are also played on foot, where only the game decides: that is the reference for the pair.
The same scenarios run against any build of the mod: `-DllPath`, `-Scenario <part of a name>`, `-EveryOnFoot`.

A scene that ends a fight and hands the pair straight back to its enemies ([that repair](ENCOUNTER-RESTART.md)) has its scenarios here, too
(`Restart.cs`; alone: `scripts/Invoke-EncounterRestartScenarios.ps1`). One of them joins the two subjects: the scene comes while the rider is on the way to a
chest, door, trap or skill check. The next fight brings no old order back, the pair shares its turn, and a new click is used and paid once, as on foot.

It is no substitute for the game. It has no rendering, animation timing, real navmesh, real scenes or saves.

Contract scripts guard the seams the scenarios cannot show: `Test-SkillCheckApproachContracts.ps1`, `Test-MarkerOwnershipContracts.ps1`,
`Test-MountedInteractionOrders.ps1`, `Test-ChargeInteractionNativeBindings.ps1`.

Door evidence of the native probes has a new contract, `two-pair-native-door-click-selection-change-v6`. Records of v1 to v5 keep their
reader and their verdict. In v6 every click carries the mount's place (`interactionStart`), and the reader works out distances and the
starts of the searches from the places, to a centimetre, or a quarter of a metre where the pair only stood between two polls. No run
has written v6 evidence yet.

## In the game: the plans `world-use` and `charge-use`

`cavalier-plan world-use` drops a real bag on the plan arena and uses it with the game's own click: on foot as the measure, then
mounted from out of reach, in reach and during a ride, and called off by a ride, Hold and Stop. After each of
those three it rides over the bag and clicks again. It needs the pinned minimal Horse save, like the other Horse plans, not the KMC
Working fixture, and no other mod. It passed on the test laptop on 28 December 2026 for sources `8c38f2b06`, `ddd0f7673`, `5f70aa6bf`, `82a0acf55`, `7081be940` and `0152a4fce`: seven
cases, each with the game's own order and one use. Since the review of #161 the reader accounts for every order that is no walk, also
one that was broken off; the kept trace of `7081be940` (run 52290872897) passes that reader, too. "Shown" in its records is the game's
loot event, not a window that was seen.

`cavalier-plan charge-use` clicks such a bag 2 m along the way of a mounted charge, after the first metre of the ride. It passed on the test
laptop on 28 December 2026 for source `e7317b8a0` (run 52363071076): the charge ended in both strikes, paid once; only then did the horse
go back to the bag, and the rider used it once, with the enemy still there. The reader holds the payment to the time: the ability pays one
standard action and no move action, the strike shows what is left of it, and the use begins after both strikes have ended in the trace's own
sequence. The kept trace passes this stricter reader unchanged. Beside these two plans and the trap plan below, everything in this document has been played offline only.

`cavalier-plan trap-use` (31 December 2026, for WORLD-02) lays an armed trap of the game's own random-encounter kind with the game's own method
(`EntityCreationController.SpawnTrap`), the easiest one the game keeps for that, and marks it as found. The pair and a friend on foot walk away from it
together, the friend's animal goes elsewhere alone. The mouse is brought onto the trap with the call that the game's own pointer makes when the object under it changes, the friend without Trickery is sent to it and refused, then it is
clicked with both selected: on foot as the measure, mounted, and mounted with the attempt called off by a ride, Hold and Stop. The rider's Trickery is
set so high that a bare failure is possible and setting the trap off is not; the die is the game's. The reader follows each walk by its own number:
those of the selected under way before the click, unchanged by mouse and refused order, and ended by the click; the animal's the same one before and after the click, to its end.
The game reports the start of a walk only on arrival, and nothing but the end of one that is cut short; Mounted Combat lets the mount's way to the trap go without any end event. So the step
watches the live moves themselves (`PlanWayWatch`): that each of the three really moves when a stage begins, when the mount's way first appears and when it is found over, and that nobody
is on any way at the attempt. The scenario `Traps.Observed` shows the same order of events offline, with that observer.
The step looks for the whole layout at once: where the two are sent (straight back from the trap or up to 60 degrees aside, 6.5 to 9 m), where the friend starts, and a way for the animal that
crosses neither. The two goals are those of the game's own formation, asked without an order, and the reader compares them with the orders then given. All three must be on the same walks for three
looks, really moving, with at least 2.5 m left; each later stage lasts until all three have gone on for a tenth of a metre, so neither a slow nor a fast picture rate decides. The game ends the walk orders of those selected within the click itself, and may let somebody on foot come to rest a few centimetres on: the reader wants both orders gone when the click returns, one stop that reached the mount
(`TrapGroupStopForwardCount`) and no travel that the order had to end afterwards. Where the mover stood at the attempt is measured apart from the order, whose goal Mounted Combat may move:
nearer than before, outside the trap's ground, and the mount's or the rider's body within a quarter of a metre of it by the game's own question. An order that disarmed the trap may end interrupted, because the game cuts the
rest of the hand's movement short once the trap is gone (`Traps.OwnEnd`); any other may not. The ride, which calls the attempt off, has to arrive at its own goal by the game's word.
An attempt is called off only after the pair came a metre nearer on the live move that carries the order, and that move is named at that moment. After the click nobody may get another walk than
the ride that was asked for. The die, the check, the act and the order's end have to follow each other in the trace.
It wants the game's own word that the mouse came onto the trap and left it, one way of the mount to the trap for each mounted order, and one roll of the rider's Trickery with
the only die that the game threw for it, no other check of Trickery and no other order for a thing in the whole run; the sum decides what the trap then does. A bare failure is as good as a success.

**Shown in the game on 2 January 2027, on a trap that the test lays.** Run 53252696244, `cav08-plan-trap-use-05`, commit `0ca7f8a6`, OLD LAPTOP, Mounted Combat as the only mod: `pass` by the runner, and all 16 general checks and all eight cases by the plan's own reader,
which was not changed for it. On foot and in the four mounted stories the click ended the walk orders of the mover and the friend in the same frame; the mount stood at once, the friend came to rest within 0.10 m, and the friend's animal, not selected for the click, went on to its own goal (within 0.04 m). Resting the mouse on the trap and the order of the friend without Trickery
stopped nobody and rolled nothing. Each of the seven mounted orders had one way of the mount, and on foot the order itself walked; the mover stopped 2.2 to 2.6 m from the middle of the trap, outside its ground of 1.5 m, and the rider tried it once with one die of the game's own: 20, 15, 2, 12 and 2, each with 5 for the rank against 10. So the trap was disarmed three times and
failed twice without going off, still armed. The ride, Hold and Stop ended the waiting order at once, nothing was tried until the second click, and no other check of Trickery fell in the whole run. Installed mods and settings were as before, and so was the list of all saves with their lengths and times; the contents of saves are not read for that. Places, orders, times and dice: `docs/evidence/known-issues-2/trap-run-05.txt`.
It is the fifth run. The four before it failed through the plan, not the mod, and stay recorded here with their causes.

The plan was first started on OLD LAPTOP on 31 December 2026: run 53058632290, `cav08-plan-trap-use-04`, commit `054f7c97`, verdict of the
runner `test-failed`. It ended in the plan's own preparation ("No free way beside the lane"), before a trap was laid, so nothing was clicked and nothing rolled. The runner recorded its
restoration as verified: installed mods equal before and after (902 files), the list of all saves with lengths and times equal, turn-based setting and loader settings put back. No recovery was needed and no hold is left.
The digests and the identities are in `docs/evidence/known-issues-2/trap-run-04.txt`, made by a script from the run's own records.
That run came before the independent review of the plan's code; the assignment asks for the review first. The step now looks for free ground along the whole lane and names whatever is in the way.
A second independent review (1 January 2027, of `340c4a5d`) stopped the next run with nine findings on the plan, its reader and its cleanup; they are corrected. A third (the same day, of `c5b1adea`) asked for a layout that does not
depend on one fixed goal, a cleanup that finds a half-made trap and every walk of the step, and a stricter reader; those ten points are corrected, too. The fourth look (`195af770`) had nine more: a disarmed trap leaves the game's plain list, the formation gives way to whoever already stands there, and the animal
kept no distance from the place to which the pair is called off. Those are corrected as well. The fifth look (`310aa5f8`) had eight: choosing who is selected could take the credit for the click, a stop that leaves the order as it is went unseen, and Hold could come too near to the trap for a
second way. Now every single thing the player does from the mouse's coming onto the trap onward is recorded with who moved right before and right after it. Two more looks found nothing that stops it, and the plan was played.

The second run, 53166718832, `cav08-plan-trap-use-03`, commit `600a139a`, OLD LAPTOP on 1 January 2027, is no pass either (`test-failed`). On foot and in all four mounted cases the click gave the order, mounted the mount carried the rider,
the rider tried the trap once with one die of the game's own, and the ride, Hold and Stop each called an attempt off. But the mover ended 0.5 to 0.9 m from the middle of a trap with a radius of 1.5 m, and nobody was ever on it: the trap that the plan lays
had no ground. A zone that is made while the game runs lacks an empty reference; switched on without it, it failed before it took its shape. So the game had no edge to stop at, which is part of what is to be shown, and the reader refused the five cases, rightly.
That is a fault of the plan, not of the mod. The plan now gives the reference, asks the zone for its middle and both sides of its edge before the three walks of the test begin, and the reader requires one recorded ground shape. Restoration was verified as before. Record: `docs/evidence/known-issues-2/trap-run-03.txt`.
The cause was read from the game's code and the record, and the next run confirmed it.

The third run, 53189049293, `cav08-plan-trap-use-01`, commit `4b6a8855`, OLD LAPTOP on 1 January 2027, is `test-failed`, too, though the game itself reported PASS. The trap now had its ground, the mover stopped at its edge, and every case passed but two: on foot and where
Hold calls the attempt off, the animal that was not selected for the click did not finish its own walk. Nobody had stopped it. Where Hold is used its goal lay on another level of the slope, without a way to it, and the walk ended six metres off; the plan had looked only along a straight line over the ground. On foot the goal lay on the very
edge of the ground: whoever walks keeps off an edge, so the animal was pushed half a metre past it. A third walk of that run ended the same way, 4.8 m off its goal: the animal's in the mounted story, which the reader had not named, because it stops a case at its first fault; the next review found it in the trace. That again is a fault of the plan. It now asks the game's own search for the way of each of the three, from where each sets off, takes only ways that come to their goal and are at most a tenth longer than the straight line, and wants a metre of ground on all sides of the animal's goal. Restoration was verified as before. Record:
`docs/evidence/known-issues-2/trap-run-01.txt`.

The fourth run, 53213115351, `cav08-plan-trap-use-02`, commit `4829423c`, OLD LAPTOP on 1 January 2027, is `test-failed`, and shows nothing of the mod: it ended in the plan's own preparation of the first story, on foot ("No free ways for the three"), before a trap was laid or the three
walks of the test began. No case was shown or refuted. Restoration was verified as before. Record: `docs/evidence/known-issues-2/trap-run-02.txt`. The cause was found offline, on the walking ground of that area as the installed game holds it, with the search repeated there from the recorded places. The repeated search finds no layout in that step either, and refuses for
the same reasons, most of them equally often; for the third run it finds the recorded goals of the pair and the friend in all five stories, and the animal's in the two where its walk was sound (in the other three the rules that came after that run now refuse the recorded goal). On foot the rider's own horse was left standing where the lane begins, and that is where the two are sent: with the lane of this run, 3.4 m from the one before, it blocked every layout. Where the lane lies depends on where
the party stands when the game is loaded, and that differs from run to run: on 168 lanes that earlier runs of other plans and of this one had on this ground, the search of this run fails on foot 51 times. So another run without a change would have been a guess.
The horse now waits aside, as far as 8 m from the lane. All distances are measured along the way that the game's own search gives, with every corner left out that a walker leaves out, and no longer along the straight line, and that way may be a fifth longer; the animal may also walk 8 m where there are not 9, and 7 m in the stories where the pair needs only 4 m from the trap; its goal needs 0.8 m of ground in each of twelve directions, to within a tenth of a metre
and no direction between them is tried: the half metre of the game's movement and a margin; the pair has the room that the click needs within its first two metres; and where the pair rides back, the friend does not stand on its way. What the reader demands is unchanged. Every preparation now records where everybody stood, and how often each rule refused. Offline the repaired search finds
at least twelve layouts in every story on the lanes of all four runs, also where the pair stands half a metre aside in any of eight directions, and it finds one in every story on 167 of the 168 lanes, and none on the last. Asked about the animal's five recorded ways of the third run, it accepts the two that arrived and refuses the three that did not.
That is a calculation on the ground alone: it knows nothing of how the walkers avoid each other, or of a hub's own people who stand elsewhere. In the next run the game chose in all five stories the layout that the offline search gives for the recorded places, level to within a millimetre, with nearly all refusals equally often. That run also recorded where the one person of the hub who is in the way stands; the proof had guessed the place. Repeated with the recorded place, the proof gives the same numbers, and the fourth run's refusals come out equal but for one more for one name and one less for another.

What the passed run does not show: a trap of a saved area, for which a save from in front of one would be needed. No usable one was at hand: only saves made by hand are admitted, and the one known save of an area with active traps is an automatic one, with the traps 87 to 92 m from the party; the ray from a real mouse to the trap, as the plan makes the pointer's own call; turn-based combat, a second mod and another mount than the Horse. Whether a trap that a test lays
may close WORLD-02 is the owner's decision. Until then WORLD-02 stays open.

## Review decisions that are not visible in the code

- Declined: "the stick keeps orders in reach". On foot the game drops a waiting standard action for the stick, in reach or not.
- Left alone: while the driven unit cannot follow the stick at once, the game's own stick code throws on every frame, on foot as well.
- Declined: an ability in reach ends for a walk. From the saddle it is used while the mount walks, as in 0.3.x.
- Left alone: after a use that throws, the game keeps the order in its slot for nine seconds, on foot as well. The mount is free at once,
  but the pair's automatic attacks wait for the rider's order. Measured on the test table, without turns: the rider's own next blow
  comes after 10.2 s mounted and 9.3 s on foot; after a use without a fault 6.9 s and 5.95 s. An attack the player orders comes at once.
- Left alone: a thing that is destroyed while the rider is on the way. The game's own action tick then reports an error and keeps the order until
  Stop or the next order, either of which ends it, on foot as well. So long the mount stays bound to that order, without an order to walk; what it
  walked in a turn stays paid. Mounted, outside turns, a chest, a door or a skill check is instead refused with a message. Nothing is used, no
  action is paid, and the next order works (`Endings.TakenAway`, offline).
- As in the game: in a turn only the acting rider is selected, whoever else the player adds, on foot as well; so the rider makes a skill check
  then, even beside a better friend. Outside turns the better one of a selected group makes it.

## Known limits

- A scene that moves only the rider, outside a cutscene, does not part the pair: the rider is put back on the mount. As in 0.3.x.
- An ability out of reach that is ordered during a walk waits until the walk is over, as before; on foot it takes the walk's place. An ability
  in reach is used while riding. Each is used once (`Endings.AbilityOnALongWalk`, offline).
- Stop given to the mount in the rider's turn leaves a scene's or the party AI's order to the rider alone. Outside turns the game
  passes the Stop to the rider itself, and it ends everything, as on foot.
- An object clicked during a mounted charge waits, like a walk, until the charge and the mount's strike are over. Without turns the mount then
  goes back and the rider uses it once; the plan `charge-use` plays this in the game. In a turn the game takes no click while the pair charges;
  an order that reaches the rider all the same is refused after the charge, which has spent the mount's movement, and does not come back.
- In a turn a charge is refused once the mount has walked towards a thing, and the use goes on. Without turns the charge takes the place
  of the use. A Stop, Hold or walk during the charge forgets the thing that waits and leaves the charge alone.
- Not played: a navmesh cut that settles late. A way that is shut and opens again inside a turn, the check of a skill with a better friend
  beside the rider, a charge around a use, the native dismount ability and death by the life controller are played on the offline test
  table (`tests/MountedInteractions/Endings.cs`), not in a game.
- The native door and exploration probes need the KMC Working fixture, which neither test machine has.
