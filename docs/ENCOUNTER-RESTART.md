# A fight that a scene ends and starts again

Status: **released in 0.3.5 (#163)**, proven offline and in a stand-in fight in the game. **The palace fight itself was not run.** The fault is in every release up to 0.3.4.

## What the player saw

In Pitax a scene interrupts the fight against Irovetti. When the fight went on, the rider still sat on the animal but could not attack until
they dismounted. The rule was general: any scene that ends a turn-based fight and hands the party straight back to its enemies did it.

## Cause

This is the mechanism reproduced offline, and it fits the player's log: the first fight had a shared turn, the second had none. The log does not
show the exact tick, a separate turn of the animal, or which enemy the refused click named. The player's last order before the scene was an
ordinary attack, one swing of a full attack; their charge had ended earlier.

A mounted pair shares one turn only if it was registered before the fight begins, while the party, the rider and the mount are all out of
combat. The mod did that in its own update.

1. The scene takes everybody out of combat. The pair's shared turn is retired, as it should be. The game's own "party in combat" mark
   stays on for the whole scene, because the controllers that keep it do not run in a scene. So the pair could not be registered yet.
2. When the scene ends, the game takes the mark off, closes the old fight and starts the new one inside one `Game.Tick`. No update of the
   mod runs in between.
3. The pair entered the new fight unregistered. The game gave the animal a turn of its own, and every attack from the saddle was refused as
   an action in the wrong turn. The log called that refusal "spent actor".

Two neighbours of the same gap concern the rule that a mount whose rider drops out of the fight waits for the next round:

- it could outlive its fight and cost the animal its first turn in the next one;
- a scene that only interrupts a fight lifted it too early, and the animal could get a turn in a round it had already shared. That
  held for a rider who fell out of the fight and for one who dismounted.

## Correction

The hook the mod already had on the end of a turn-based fight (`CombatController.HandleCombatEnd`) now also runs the ordinary
out-of-combat maintenance of each pair: forget the old fight, register the seated pair. The hook does
nothing while the party still fights (turns switched off in a fight), during a load, a save, an area change or a combat restoration, or
for another controller. The waiting rule now lasts as long as the game's turn-based fight does, scene or not. If an unsettled charge
holds back the end of the fight, the same maintenance runs when the end is held back. The rule for registering has one new condition: never while
the game still holds a turn of the old fight. It
prepares nobody, gives back no action, replays no order and mounts nobody. No new hook, setting or save data.

A held-back end also holds back the removal of rider and mount, so the game still holds the pair's old turn. That turn is now left alone until the
game's own `End` has run for both: by the removal once the charge is settled, or, if the next fight began first, when the replaced notice reaches
the game, before it decides whether to start a fight in turns or, with turns switched off meanwhile, none. If that switch was itself held back in front of the start, it has ended the turn, and the start only lets go of the old pair. No order of the old fight is left, and a
removal that comes late makes the animal wait for nobody in the next fight. Before, the maintenance threw the old turn away: nobody's turn was ended and nothing was paid.

One difference to an ordinary end remains. Ordinarily the first of the two to leave ends the turn for both, and the second then loses its costs, because
the game clears them as a unit leaves combat. In a held-back end both have left before the turn ends, so both keep the costs of an ended turn (standard,
move and swift). They run out in the game's own six seconds, or with that unit's next turn. Giving them back would be a refund, so they stay.

New log lines, one per event:

- `Paired encounter end settled: ...` when a fight ends for a seated pair, or when an old exclusion is dropped
- `Mounted pair enters a native encounter without paired turns: ...` (warning) if a pair is ever unregistered at the start again
- `Mounted stock attack refused with its action unspent: ...;codes=...` names the real reason beside the older "spent actor" line, whose
  text is unchanged

## Checks

`scripts/Test-EncounterRestart.ps1` runs the product's own hooks and turn service on real game types, without the game: 17 cases. On main
`860f9d484` 12 fail, on this branch none (three of the twelve only because main lacks the new log line or method). Its two cases of a held-back
end call the maintenance directly on an empty turn; they do not show that the queue drains. The scenarios below do. It is in `scripts/Test.ps1` and in the impact map (family `paired-encounter`).

`scripts/Invoke-EncounterRestartScenarios.ps1` judges any build (`-DllPath`) on the offline game table of [Mounted interactions](MOUNTED-INTERACTIONS.md): the
game's own controllers, commands and rules on stand-in Unity. The scenarios are in `tests/MountedInteractions/Restart.cs`, and
`scripts/Test-MountedInteractionBehavior.ps1` plays them with all the others. The builds below were judged before that, with the table of
revision `a0791eebe`. 30 scenarios; a later one, a scene that comes while the rider is on the way to a thing, is described there:

| Build | DLL SHA-256 | Fail |
|---|---|---|
| main `860f9d484` (before 0.3.4) | `1be22eb6...` | 23 |
| `6f2c193f6` | `91b5d942...` | 10 |
| `296be878a` | `6d936a6b...` | 10 |
| `abd93867a` | `81273dc8...` | 5 |
| `855709b9a` | `aa5d1808...` | 1 |
| this branch with 0.3.4 merged in, built before the commit | `583200c3...` | 0 |

They cover: the animal or the rider leaving combat first, either one first in initiative, peace
in between, an attack cut off by the scene, walking up and striking afterwards, two pairs, a dismounted rider, turns switched off and on, a
scene without an end of combat, and the rider alone leaving, with and without a return. A strike there is a real `RuleAttackWithWeapon` of the rider
in the rider's own turn, not an attack of opportunity, against the enemy that was clicked; a miss counts. It costs a standard action, the animal
has no turn of its own, and the next turn brings one new allocation.

Fifteen of them concern the held-back end: a truly prepared pair with the animal's own turn context, the mod's own charge owner still busy, both
removals and the end held back by the patched handlers, then the real queue. They compare the next fight at once, after an update, with no old
turn standing, and with the end delivered in peace, against an ordinary end, and either one leaving first. In each, exactly the two removals and the end
are held back, the queue empties without a fault, the old turn is ended for both, the costs of both are the ones named above, no order or blow is left
over, the game's `End` ran exactly once for each of the two, and two further rounds give everybody one full turn each (standard, move and
swift) and nobody else one, with everybody prepared once a round, an animal that shares its rider's turn too.
The rider can then dismount, and the next clean fight is shared again. The other six: turns switched off before the charge settles, with the next fight already begun and before it begins, a rider who stays
out, a log that fails while the turn is ended (with the next fight, and in peace), and two pairs that both charged, one of whose riders stays out. The busy charge is set by the test;
no charge was ridden.

## In the game

The native plan `restart-tb` (`scripts/runtime/cavalier-plans`, disposable campaign, Mounted Combat alone, on the old laptop): the game's own cutscene lock and Cutscene mode in the rider's turn, everybody out of combat, the lock given back in front of
the game's next tick, and then the rider's strike beside the enemy and after a short ride. Its reader takes the end and the start from the
game's own notices and refuses a run in which the mod had an update between them (`scripts/Test-RestartReader.ps1`, 39 checks).

| Run | Commit | Result |
|---|---|---|
| 52392963814 | `3d51c929e` | failed by the reader: it took an attack of opportunity for a second ordered blow. The plan moves the enemy out of reach, and the game rightly grants one for that. The corrected reader accepts the saved run |
| 52399276253 | `78e4c62cd` | **pass** |

Both used the same DLL (`b9d2528f...`), and the laptop was restored exactly. In both, the party stayed marked as fighting during the scene, and the game announced the end
of the first fight and the start of the second in one frame, with no update of the mod in between: the cause as described, now seen in the game. The
rider and the animal were each prepared once in the rider's first turn of the new fight; the rider struck from the saddle for one standard action, and
again after riding up in the next round. The animal had no turn of its own.

The Candidate tier passed on `6fdfbc83f` (11 of 11, no game). Only the plan's reader, its test and this record changed after it.

## Not shown

- The palace fight itself: that needs the player's save. The plan uses no real cutscene asset and no Charge.
- Mounted Charge: on the first turn after the restart it gets the same answer as in the first fight, where main refuses it for the animal's
  missing action. That answer is still a refusal, because the offline table lacks the game's Charge buff, which the mod checks last. No charge
  was offered or carried out.
- Save, load and area change right around such a scene: the hook stands back there by its conditions; one case checks the load.
- If unsettled work (a charge still being cleaned up) holds back the end of the fight past the start of the next one, the pair enters that
  fight unregistered if its old turn still stood, one or several updates later too. Since KI01B (draft, not released) it shares its turn from the first round all the same:
  the mod binds the two when the game's choice of the next actor reaches one of them, before either has acted. Others may have acted by then, and the two may still have costs: these delay their shared turn. If turns were switched off, the
  fight went on in real time and they were switched on again, the pair shares its turn from the second round on. Without an old turn, or once the end is delivered in peace, the pair shares its
  turn normally. Other pairs are not affected by this one's old turn being ended, but no pair is registered while the game holds a turn. On main the rider's
  turn broke, or the fight stopped for good with an error. The game keeps running charges during a scene and the mod keeps clearing them, so this needs a scene of a few
  frames or a failed cleanup. The new warning shows the case.
- A pair that stops being valid (the animal shrinks) after the mod's last update and before the new fight is still registered; it dismounts on the
  next update and the animal waits one round. The start of every ordinary fight has the same moment.
- If the rider or the animal alone leaves a fight that goes on, and returns: see the next section.

## The next fight begins while an old charge is still being finished

Status: **corrected on a draft branch (KI01B, 31 December 2026), not released and not run in the game.**

**What was wrong.** The end of the first fight stays held back while the mod finishes a charge. If the next fight begins meanwhile, over the old turn, the pair was not registered: in the
first round the rider and the animal had separate turns and every attack from the saddle was refused.

**Rule now.** The late end settles the old turn once for each of the two, as before. In the new fight neither of the two has been asked for a turn, so the pair is bound when the game's choice of
the next actor reaches one of them. An enemy may have acted before, and the costs of the old fight may still run: binding waits for nothing, prepares nobody and gives no cost back. The costs only delay
the shared turn, which comes when both have recovered. If turns were switched off, the fight went on in real time and they were switched on again, the fight is not new, and the pair shares its turn from the second round on. That holds too if both happened while the start still waited for the old charge to be settled; if no time passed between the two switches there, the fight is still new. Once the start has been delivered with turns switched off, switching them on is always the ordinary way from real time into turns.

- **A pair that owes nothing** has its first turn by its rider's initiative, as in any new fight. That matters for a second pair beside the one that charged: the charge of the first holds the start back for both.
- **The order of the first round** is that of the initiative. While the start was held back the game rolled for the new fight, and its turn controller wrote the rolls down for the old one; the first round then followed
  the game's list of units, and everybody waited for the costs of whoever stood first in it. The mod now tells the controller those same rolls after the start, before it asks anybody; if another scene runs then, when that scene is over. Nobody rolls again. If a save is asked for in that moment, the mod tells them before it lets the save begin, and does not let it begin while a scene runs. Should telling them fail, the mod writes the error to the log and goes on, and so does the save: whoever was told before that keeps the place of their roll, and the order of the others in the first round is not promised. In a fight that begins
  while the old one is held back the game reuses the initiative of the old fight for whoever was in it; that is unchanged.
- **The initiative tracker** hides the animal from the start of the new fight on, as in any fight of a pair, although the two are bound only when one of them is asked. In a round that the two cannot share, such as the first one after real time, the animal has a turn of its own and is shown. Before, it announced a turn of the animal that never came. The same holds for a pair whose
  two are together again in a fight that goes on, from the moment they can share the round (next section).
- **An outdated notice** that the party fights, or no longer fights, no longer pushes out the start or end that waits for the game's turn controller. Before, it did, was then dropped itself, and the turn controller never
  heard of the new fight. This is only about what waits there: the mod's other listeners hear such a notice as before, and once nothing is held back it reaches the turn controller too. Nothing in the game is known to send such a notice.
- **An attack ordered before the old charge is settled** is not carried out, neither then nor later, and no message says so. The player gives it again. That is unchanged.

**Checks**, in `tests/MountedInteractions/Restart.cs`:

- *RiddenCharge* (6): a Mounted Charge ordered with the ability, paid (a full round of the rider; the animal pays for its steps by their time, and the rest of a full round with its blow) and ridden, whose blows are still to come when the scene starts: both, or the rider's alone after the animal's. Left alone, it gives each of the two one blow.
  With the scene it strikes nobody any more; the old turn ends once for each, at the price of an ended turn. Then rider and animal strike a **different** enemy once in each of three rounds, each for one payment, although
  the old charge's late notices arrive right after the first new order. These notices leave that order alone, and neither they nor the cleanup before, from its first attempt on, touch an order that waits for the old target; nor does an attempt that settles nothing yet. In one scenario the rider then gets off with the Dismount ability, in their own turn, for one Move.
  In another the animal has the highest initiative of all and its rider the lowest. That the charge takes until the next fight to settle is set by the test.
- *HeldThenStrikes* (6): both fights without a pause (either one leaving first), one update between them, the old end reported twice, or once more after the next fight has begun, and an attack ordered too early. That order aims at
  another enemy than the later ones, so that each blow names its order. Each new fight has an identity of its own. Here the unfinished charge is made by the test and has no blow to give.
- *BesideTheCharge* (7): two pairs, and only the first charged, or nobody; with the rider or the animal of the second acting first; with the charge settled while another scene runs; and with the mod's own admission of a save asked right after the start is told (no save is written); everybody's waiting order is still there after that. "Animal first" means that it wins the initiative; it still has no turn of its own, and the pair acts when its rider's
  initiative says so, after the enemy. The unfinished charge of the first pair is made by the test here. The turn controller is told exactly the rolls of the new fight, and nobody rolls again.
- *Held* compares the same beginnings with an ordinary end, and *HeldPairs* keeps a second pair beside it.
- *HeldAnd* (9): something else happens while the old end is held back. Turns are switched off, in the fight or in the peace before it, and on again after the old charge is settled or before it, with a second, one frame or no time in between; the rider stays out; the log cannot be written.
- In the three rounds of *RiddenCharge* and *HeldThenStrikes* every blow is paid once and nothing else is, and a cost only runs out until its owner is prepared again. In *Held*, *HeldAnd*, *HeldPairs* and *BesideTheCharge* nobody strikes or pays unasked. In all six every turn that was prepared has ended once; *TheEndsAreNoticed* (5) shows that a wrong end would be noticed.

[Every verdict on this branch, on the one before it and on main](evidence/known-issues-2/restart-scenarios.txt), each with the DLL that was judged.

**Not shown.** The game itself. The palace fight against Irovetti was not attempted: it needs a save of that scene, and no disposable one exists. It stays unverified.

## One of the two leaves a fight that goes on, and returns

Status: **corrected on a draft branch (KI01A, 31 December 2026), not released and not run in the game.** The fault is in every release up to 0.3.9.

**What was wrong.** The rider alone, or the animal alone, leaves a turn-based fight that others keep going, and comes back. The game retires the
shared turn, as it should. Nothing ever brought it back: until the end of that fight the animal had turns of its own, and every attack from the
saddle was refused ("The action actor must own the current turn.") although the rider's action was unspent. On main `c24da019b` 28 of the 48 `Rejoin` scenarios
fail for this reason; [every verdict there](evidence/known-issues-2/rejoin-scenarios.txt).

**Rule now.** The pair shares its turn again as soon as neither has acted in the round and both are still to be asked. If one of the two has already been
prepared in the round of the return, that is the next round; if neither has (somebody else acts first, the partner leaves and returns meanwhile), it is this very round. The mod
binds the two at the moment when the game asks for its next actor. Binding prepares nobody, ends nobody's turn, changes no cost and no order. The
shared turn is the rider's next ordinary turn, which the game itself starts, and it waits until the costs of both have run out.

- In the round of the return, once one of the two has acted, nothing is shared. What each may still do in it is the game's own decision. The game gives a unit that leaves and returns in one
  round another turn in that round; it does the same on foot, for rider and animal alike (two controls). The one who stayed gets none. The mod neither adds to that nor takes it away.
- The same round is used only while the game cannot move either of them any more (its initiative is rolled) and neither slot has passed. If the game has already chosen its next actor when the
  partner returns, that choice stands.
- An animal whose rider leaves before their shared turn has begun keeps its own turn of that round. Before, it lost it.
- If the old charge, an order or a ride of the pair is still being finished when the round begins, that whole round stays unshared, and the next one is asked.
- A pair that began a fight unregistered (the held-back end above) also shares its turn: from the first round on if that fight has only just begun, otherwise from the second.
  Before, it did not until the rider dismounted.
- A partner who stays away, a dismounted rider, and turns switched off leave everything as it was.
- Nothing new is saved. After a load the past of an unregistered pair is unknown, so it waits for the next round.

New log line, one per event: `Paired turns resumed in a running fight: ...`.

**Checks.** `tests/MountedInteractions/Rejoin.cs`, 48 scenarios on the same offline table. Most write down every turn the game begins, every preparation, every end, who leaves and
returns, and the ordinary blows and payments of the pair, from the first moment of the fight, in the game's order, and print that record.

- *ComesBack* (10), *BeforeTheirTurn* (6 and a control that never left), *OrderPassesToTheMount* (2 and a control), *SecondPairUntouched* (2), *NeverComesBack* (4) and *OnFoot* (2) judge the whole record: nobody
  is prepared twice in one turn or with costs still owed, ends one turn twice, has two turns, blows or payments in a round, or is prepared while the last turn is still open. Only the one who left
  and came back in that same round may have a second turn in it, and it is named for each scenario.
- *AgainAndAgain* (3), *BusyAtTheRound* (2) and *TurnsSwitched* (2) judge only the shared turns and two whole rounds after the last return; *NoPairAnyMore* (2) counts turns.
- In each whole round after the return the pair has one turn, the rider's ordered blow falls once and costs one standard action, watched until the pair has been idle for 60 frames. Attacks of
  opportunity are not counted as that blow.
- *TheChecksNotice* (8) hands the same judgement wrong records: a second end, a second turn of the one who stayed, costs given back early, a second payment, a second blow, and so on. Each is noticed.
- *TurnsSwitched* makes sure that the partner is still away when turns are off.
- `scripts/Test-EncounterRestartScenarios.ps1` plays both groups as a selected check of a gate and refuses an empty selection.

**The extra turn reported in 0.2.16-alpha.8** came from rounds in which one order went from the rider to the mount. *OrderPassesToTheMount* plays exactly that, with and without a return: both strike and pay
once, the shared turn ends once for each, and the next turn is the enemy's. The report was not reproduced and stays unconfirmed. The
second turn after a return in the same round, named above, is the game's own and looks like it, but nothing links the two.

**Size lost on the last tick before a fight** (reassessed on 31 December 2026 against #164, merged as `77c483cf0`, on this branch with main `c24da019b`): the wait remains. #164 decides by the current sizes and dismounts the rider in the mod's next update, but
the fight registers its pair before that update. In three scenarios (*SizeLostOnTheLastTick*) the rider is off at once and acts, the animal has no turn in the first round, and from the second round on each has their own. The same
happens on that main without this repair. It is not repaired here.

**Not shown.** The game itself: no plan step makes one partner leave a fight. More than two pairs in one fight; six pairs were only ever tried out of combat, which says nothing about this.

## Review

Codex reviewed six commits read-only.

- `efdfad8c9`, six findings. Corrected: the waiting rule during a scene, a failing log line at a delayed end, the repeated-end case that also
  passed on main, the sentence about Charge. Kept as limits above: the delayed end after a charge, and the pair that becomes invalid at the last
  moment (Codex agreed with the latter in round two).
- `23048f5a6`, five findings. Corrected: the old shared turn and the old wait carried over a delayed end (reproduced on main with the offline
  table), the wait after a voluntary dismount, the retirement log line, the impact map. Not taken: registering the pair in the delayed start itself.
  It would add a second way to register, in the middle of the game's start, for a case not known to happen.
- `6f2c193f6`, two findings. Corrected: the ordinary update registered the pair while the old turn still stood, and the delayed start then stopped
  for good (reproduced on main with the offline table); the released wait is now in the log. Codex accepts the limit on the delayed start.

- `abd93867a`, six findings. Corrected: the old turn left behind when turns are switched off before the held notices are replayed; a failing log line while
  the turn is ended, which stopped the fight for good (both reproduced with the offline table); a wait made by a late removal (reproduced, without
  an effect in the scenarios: the game ends it at once); loose checks in the scenarios; the path check of the runner. Written down above: the costs of a held-back end.
- `855709b9a`, eight findings, seven of them about the tests. Corrected: the pair of the old fight that stayed when turns were switched off in the quiet
  moment before the next fight (reproduced); the native scene, which would have ended at once and could have been left behind; the shared
  validator, which refused every scene; the reader, which refused a whole party and could take the next round for another fight; loose counts in the scenarios.
- `3d51c929e`, six findings, none in the mod and nothing lost in the merge of 0.3.4. Corrected: the native reader now ties the notices to the end of the scene,
  the preparations to the blow that follows them and the price to a whole standard action; the scenarios check all three actions of both, the turn of a
  rider's blow and the end of a turn that no longer stood.

The owner forwarded a source review of `296be878a`. Its ordering concern was right and is corrected as described above: the early maintenance
dropped the pair's old turn before the held-back removal could end it. It also asked for the drain test, for the scenarios to be kept, and for
the more careful wording of the cause.

Older neighbours that Codex named and this branch leaves alone: the older "spent actor" log line is not guarded against a failing log. That a
repeated, outdated end notice could push out a waiting start in the charge queue is corrected with KI01B, above. The information line after the mod takes
the pair's AI back is not guarded either. If turns are switched off before the scene and on again in the next fight, the pair keeps its registration
from the first fight. That serves the player: one scenario shows the shared turn and the blow from the saddle after it.
