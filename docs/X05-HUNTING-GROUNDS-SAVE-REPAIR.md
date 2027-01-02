# X05: Hunting Grounds save, door and combat lock (2026-12-22/23)

Branch `codex/x05-hunting-grounds-save-repair`, from main `fd80fb12466a205851e94cd142f22f6aa0d7eed2`. The product source,
tests and scripts at that base equal `v0.2.24` (`5cd93d2c`). Earlier record: [the 2026-11-22 handoff](SAVE-AND-DOOR-LOCK-HANDOFF.md).
Owner log `output_log(20261222-153219).txt`, sha256 `bfaf35ed3fe6f8f042934f6a8108df1ccb2c2fa6b9b9921a44d276a47c46fadd`,
as quoted in the mission. The log itself and the matching save were not available here.

## Superseding note, 2026-12-31 (Remediation II, KI03A)

It replaces "Nothing was run in the game" below, and the inference in section 2, where this says so.

**The repair has worked in the game.** One session of the owner on 0.2.27, read from its log ([every request](evidence/known-issues-2/owner-saves-0.2.27.txt)):

- **The dead attacker.** Outside combat, a quicksave met a Goblin Dogcutter's attack: started, acted, not finished, and the goblin `life=Dead; finallyDead=True; actionTick=False`. That is the state which was only
  inferred for the wyvern, and it needed no scripted scene. The attack was ended, nothing stayed stranded, the same request was completed, and the party's next fight went on normally.
- **The control.** Two more saves met the attack of a guard who was alive. They waited 0.21 and 1.59 seconds until it was over, and were completed.
- **All of them.** 50 requests began and 50 were completed: 37 autosaves, 11 quicksaves, 2 manual saves, through many scene doors. Seven autosaves were written after an area transfer had begun and before the old area was
  unloaded; at least eight came right after an arrival.

**Two requests overtaken by loading.** The plan names requests 27 and 28 of a player log, waiting for Amiri. That log is not on this machine: no log here holds a refused wait with those numbers. The case was built instead,
through the whole save route over the modelled engine, with files on the disk:

| Case | Released main | This branch |
|---|---|---|
| Two autosaves wait for a living attacker, and a scene puts up its own loading screen (or fades out) | Both refused by name; neither reaches the writer; both old archives and the list stay; every hit still lands; the retry is written once and the next fight starts at once | the same |
| The same with a dead attacker | Both written | the same |
| The game drops its whole queue (the way back to the main menu) while one save waits and one is queued | Both unwritten, everything free, but **the queued one ended without a word in the log** | Each ends by name |
| The same after the wait is over, before anything is written | **No word in the log.** An autosave stands there for a whole frame with its new entry already in the save list: the new entry stayed, the old one was missing, and the "saving" notice stayed up | It ends once, by name; the old entry is back, the notice is gone, and the next save is written once |
| The same after the archive was written | No word in the log | It ends once, as written. A save in a **new slot** counts as well: the game writes it in place and no replacement is recorded, so its end is read from its own worker, its save entry and its file |
| The same while the archive is still being written | The game cannot stop that. No word in the log about the request; afterwards a new slot was told as "did not complete" although it was complete | The request is named as still being written. Once the worker has ended, its outcome is told once: written, not written, or not to be confirmed |
| The same, and letting go of the controls fails once | The outcome was lost with the failure | The outcome is told once, the controls stay held, and only letting go is tried again |
| A loading fails while saves are queued behind it. The game empties the queue itself, before it returns to the main menu | **No word in the log for any of them** | Each ends by name; the game's own failure and its way to the main menu stay as they are, and another mod's queued loading is not touched |
| A travel save before the exit, after the arrival, or refused | Each holds the area it was made in; a refused one leaves the travel going | the same |

The suite has 117 cases and 66 deliberate faults, each noticed. On the head of the second review (`91a0b098`) exactly ten of them fail: six first writes that were told wrongly, and four outcomes lost with a failed cleanup. In the
model a first write now raises no replacement count, as in the game; before, the model did, and hid the first of these faults.

So the refusals were right. What is corrected is the end of a save that the game drops: it is named once in the log, and a new entry without an archive no longer replaces the old one in the list. No archive is changed. The
model shows the order of these steps, not that the game's own area unload ran. That the two hooks stand where the game drops its queue is checked on the game's own code (`Test-PersistenceContracts.ps1`).

**S01 (Ratnook Hill).** Still without an established cause, and not repeated: the only log from there is of 0.2.4. Every request recorded by a later build on this machine was completed (33 on 0.2.5, 1 on 0.2.19, 54 in two sessions on
0.2.27), except those of 0.2.14, which are X05. The older incident of 0.2.3 is a different one, repaired in 0.2.4.

**Both replays are incomplete, and both reports stay open.** The 50 saves above come from other places. They show that the repair works, not what happens at these two.

| Route | State | What is missing | Smallest next experiment |
|---|---|---|---|
| Hunting Grounds (X05), watched and skipped | **Incomplete, not run** | A save from just before the wyvern scene. The one named in the report (`Quick_433` of 22 December) is not on this machine, and the owner's saves were not opened | The owner names one such save. A copy in an isolated save folder is loaded, and the scene runs once watched and once skipped. After each: another door, a quicksave, a fight and an order after it, all without pressing Esc; then the exit, and a fresh start that loads the quicksave |
| The door at Ratnook Hill (S01) | **Incomplete, not run** | A save from in front of the door, of any build; the only log is of 0.2.4 and has no save lines | The same with a copy of such a save, in front of the door: a manual save in a **new slot** and a quicksave; the door; both again behind it; the exit; a fresh start that loads each of the last two |

Each run records the request numbers, the outcome of every save, what blocked it, the archive and the save list before and after, the door and the fight.

Without such a save, the owner can settle either by playing it once. The released 0.3.10 names each request, its wait and its refusal or completion; **the end of a save that the game itself drops is named only by this
branch**, so a build of it says more.

**Writing and loading in the game, with this repair.** On the old laptop, beside that machine's own mods (Call of the Wild among them), commit `31f6f6c1` started a campaign of its own, and the game wrote one autosave and one manual save. A second, fresh game loaded the manual one:
same file (SHA-256 `5732d674…`), same area, same rider and animal, both Mount controls once (run 53089973414, [record](evidence/known-issues-2/save-and-cold-load.json)). It shows that an ordinary save still works and can be loaded. Nothing had to wait and no save was refused or dropped in it.

**A deviation, recorded.** That run was started before an independent review had covered `31f6f6c1`. The first review had covered `85c4e29b`; the second, which covered the code of the run, came afterwards and found the two faults
about a first write and a failed cleanup that are corrected above. The plan asks for the review first. The run used a campaign and a save folder of its own, and everything was restored. It stays in the record as what it
is: an ordinary save on an earlier build, not a check of this correction. Nothing more is run in a game from this branch before its review.

**Travel saves in the game.** The order of a travel save was measured in the real game on an earlier build: preview.211, 11 October 2026, `final211-p07-area-cross-exit` and `-entry` with their fresh starts `-cold` and
`-auto`, six runs, all passed ([ledger](chunk5-ledger.json), with request and evidence identities). They cover leaving and arriving, the archive of each side, and loading each in a fresh process. They are older than the repair and
say nothing about it. They cannot be repeated today: they need the saves `KMC_AUTOMATION_BASELINE` and `KMC_AUTOMATION_WORKING` with their qualification record, and neither this machine nor the test laptop has them.
The smallest step that would allow it is a newly qualified pair of these saves, which is the owner's to allow.

**Still not shown in the game:** the two routes above; a save that is refused, dropped or overtaken by loading, with its retry and the next fight; a travel save, or an autosave loaded in a fresh start, with this repair; loading an
archive that was written after such a repair; a battle that overtakes a save; the ends by name.

## Superseding note, 2026-12-31 (Remediation II, KI03B)

**The life of one save request.** Every request ends once: in one of the rows from "Refused" on, or dropped by the game with its whole queue. In the log each request has a line when it is asked for, one when its turn has come and, if it was written, one that says so. With the mod switched on, a wait, a refusal and a drop by the game are named too; one that had nothing to wait for has no line about waiting, and one that a battle overtakes before its turn has the refusal but no numbered line of a wait. With the mod switched off, a save that the game drops before its turn leaves only the first line.

| Step | What holds | What ends it |
|---|---|---|
| Queued behind other loading | Nothing | Its turn; or the game drops the queue: "ended before its turn" |
| Waiting (asked again at every step of the game's loading queue; the first answer after 30 seconds from its turn that is still "no" refuses it) | The start of new orders of everybody, except as below; the game runs, also from a pause (only while a pair comes apart because of its size does a pause stay) | Everything has settled; or a refusal by name: a battle, a menu, dialog, cutscene or loading screen, another world, the 30 seconds, a fault |
| Admitted, for the rest of that tick | The same orders | The writer's first step, which asks again whether a battle has begun or a charge is being cleaned up |
| Begun, until the game has read the state of the world | As in the row below | The reading, before which everything is asked once more: an order, spell or projectile that came in between, or a battle, still refuses the save |
| Writing, from then on | Mounted Combat's own changes to pairs and controls; the game itself stands still | The game's archive worker has ended. Nothing overtakes or stops it any more, a battle neither |
| Refused | Nothing. The old archive and its place in the list stay, the "saving" notice goes, what was queued behind runs | Ask again: a refused request never comes back by itself |
| Written | Nothing | |
| Written, and a later step failed | Nothing | Said as such: the new archive is complete and has taken the place of the old one |
| Not written although begun | Nothing | Said as such. The old archive is looked for: the message says that it is unchanged, or that it is no longer in place, or that there was none |
| Not confirmed | Nothing | It cannot be proved that this request's archive is there. "Check this save slot before relying on it": the old one may be gone |

**Orders while a save waits outside combat.** The rules of the rows are played with the mod's own methods over a modelled engine. Help for a friend, an attack on an enemy, a ride and a Mounted Charge are also played with the real build through the game's own start of an order; there the save is followed until its writer begins, and no archive is made:

| Order | Starts | The save |
|---|---|---|
| Attack by the party, also on a neutral unit; attack on the party; a new ability aimed at an enemy (a Challenge too); a harmful area spell | At once | Refused: "combat began". Ask again |
| Guarded Hearth: a ward that the game marks like a harmful area spell | At once | Refused, although nobody is attacked. Ask again |
| An opening attack that a later guard then refuses | No | Refused all the same, with the message. Ask again |
| Healing, also at a place; a channel or burst around the caster, a harmful one too; anything aimed at a friend, a neutral unit or oneself; a scene's attack between others | Waits | Written |
| Walking or riding, also the way to a target | At once: the game walks before it starts an order, and only the start is held | Written, and waits for no walk |
| A reaction, or the touch of a spell already cast | At once | Waits for it and is written. In the very tick that admits a save: refused, the reaction stays and lands once, ask again |
| Mounted Charge | Refused, as before | Goes on waiting, and its writer begins. A finished archive was not tried for this row |

These priorities are unchanged. They need a new save only where the table says "ask again".

**Corrected here:**

- **An attack that fails after the game has taken it.** An error at that moment was answered with "failed closed", yet the order stayed with the game. What then happened on released main within the four seconds watched, in turns and in real time,
  stands on the "seen" lines of its verdicts. Now the refusal withdraws that one order and puts its end down to the fault, and a reaction beside it goes on. It does so before and without any report: when the log failed a second time, the first version of this correction kept the
  order to be given again ([main](evidence/known-issues-2/save-wait-scenarios.txt), [the first version](evidence/known-issues-2/save-wait-scenarios-round1.txt), [now](evidence/known-issues-2/save-wait-scenarios-now.txt)).
  In section 5 this was only read from source, as a way to hold saves for ever. The endless wait itself was not reproduced: the offline game has no attack animation to stop in.
- **Unloading Mounted Combat** while one of its saves waits, is written or is queued is refused with the reason. Before, a queued one would have failed inside the game's queue. Reached only through the mod manager's reload button.
- **An extra pause.** The game can pause when a spell is interrupted, if the player wants that. For the spell of a dead caster that a save ends, the game is no longer asked. Only that one question is left out: no pause is ever taken back,
  so the player's own, one that a battle brings and one that another spell asks for all stay.
- **A save from an open window** that cannot wait there now says so and asks to close it. It used to say that the window had opened.

**Mod switched off (X06).** Unchanged: such a save is refused during an unfinished attack, spell or projectile, the player stays in the game, the old slot and the list are kept, the next save is written. *For* refusing: the save
would leave that effect out, and pairs or restored fights of the mod can still be settling. *Against:* the game without the mod writes it. The decision stays with the owner; an enabled mod waits instead, and with nothing running both write at once.

**Still not shown in the game:** X06, a battle that overtakes a save, and the restored list on the screen (section 6, steps 3 and 4).

## 1. Verdicts

**X05 stays open. Both defects are corrected in code and proven offline. Nothing was run in the game.**

| Outcome | Verdict |
|---|---|
| Saving | Corrected offline. The attack that held every save no longer counts as unfinished once its attacker is finally dead. Not run in the game. |
| Combat continuity | Corrected offline. Combat that overtakes an exploration save ends its command hold at once and retires the save unwritten, for good, whatever it waited for. That includes a battle the party opens itself. Not run in the game. |
| World-map transfer | Not established. The autosave ahead of the area unload waited on the same attack, so the same correction applies to it. The tests show only that an operation queued behind a refused save stays queued and runs. No area was unloaded and no arrival was observed. |
| Cold reload | Not established. Commands are not part of a save (engine source). No archive was written or loaded. |

## 2. Root cause

**Saving.** One stranded command, not a succession.

1. The hunting scene gives the wyvern two scripted full attacks on the lead hunter, then kills the wyvern for good while an
   attack can still be in progress (scene data: attack track 4, then `SwitchToEnemy` and `Kill`).
2. Native death calls `UnitCommands.InterruptAll()`, which skips a command that has acted while its animation still plays.
   Between two hits of a full attack that is the normal state: started, running, acted, no result.
3. A scripted kill makes the unit finally dead at once. `UnitActionController` never ticks a dead unit, and
   `UnitLifeController`, which repeats the interruption every tick, stops once the unit is finally dead. The attack is never
   ticked, finished or removed again, so its time stays frozen (1.81 s in the log).
4. The scene does not clean up either: `CommandBase.Stop` runs `OnTurnOff` first, which drops the reference that
   `CommandUnitAttack.OnStop` would have interrupted.
5. Mounted Combat treated any running command as unfinished, so every save waited for it.

**Combat.** While a save waits, Mounted Combat refuses ordinary command starts for every unit. An exploration save still
waiting when a battle began kept that hold for up to 30 seconds.

**Confidence.** Steps 2 and 3 are confirmed against the installed engine's own types; steps 1 and 4 from scene data and
engine source. **That the wyvern was finally dead in the owner's session is an inference**: the log recorded neither life
state nor a lasting command identity. Engine source rules out two alternatives. The save scan goes through the game's unit
pool, which skips units that are not in the game, so the wyvern was not hidden or removed. An in-game unit with a command in
a slot is never put to sleep. The source shows no other realistic cause, but the log cannot exclude one: a living attacker is
passed over while it gets up, which lasts long only if that animation sticks, and a dead unit that is not finally dead keeps
its attack until the animation ends. The repair acts on neither, and such an attack would still hold saves. The save wait
lines now record life, presence, wakefulness, the controller's own decision and the state of the body. The case is not
specific to this scene: any unit killed for good between two hits can strand an attack.

**Cutscene Skip.** It runs whole native controller ticks in native order, so it can move the kill relative to the swing but
does not create the defect. No change to that mod is proposed. Watching and skipping were not compared in the game.

## 3. What changed

- `NativeSaveEffectBoundary.IsStrandedByFinalDeath`: a command in the native slots or queue of an executor that is dead and
  finally dead no longer holds a save, a charged reaction or held touch included. Native death leaves the queue behind an
  attack it skips, and nothing visits a finally dead unit's commands again. Living, unconscious and not yet finally dead
  units are unaffected. Launched projectiles, ability processes and mounted attack wrappers keep their protection. No name,
  ID, area, time or visibility is consulted. A live blocker behind a stranded one still holds the save and is the one named.
- `RetireStrandedCommands`: once everything else is ready, and while the save still only waits, those commands are ended
  through the native interruption that death skipped, so a later resurrection cannot resume hits the save has left out.
  Success is read from the commands themselves. An error while describing, logging or interrupting decides nothing. If one is
  still resumable, the save is refused before the native routine starts.
- Ending a command raises native events. The world, the battle and the complete readiness are therefore read again
  afterwards, once per step. A new projectile, or an attacker revived by a handler, is waited for within the same 30 seconds.
- `PinWorldSaveScope`: the snapshot barrier ends nothing. It verifies the same readiness, stranded commands included, and
  refuses the save if anything changed since the wait. Orders stay held until the writer's first step, so no
  ordinary order can start in the rest of the tick that admits a save.
- **What a refusal at the barrier does.** Kingmaker 2.1.7b rethrows from the header block of `SaveRoutine`; it does not
  swallow the error, as an old comment here and the review assumed. The loading queue answers an unknown error by dropping
  every queued operation, an area unload included, and returning to the main menu. Any failure while Mounted Combat prepares
  its part of a save now retires only that save, and `NativeRefusedSaveRecovery` puts the previous save back in the game's
  list and clears the "saving" notice, as the game's own worker does when a write fails. The previous archive is not touched.
- `DeferNativeSave`: each request remembers how many battles had begun. A battle that begins later overtakes it for good,
  queued or active, even if that battle is over before the request is looked at again. Party combat events, new requests and
  the command hold all report to the same count. This is checked until the snapshot is captured. A save requested in the
  current battle stays valid, and a writer that has started is never cancelled.
- `NativeDeferredSave.HoldsCommands`: the command hold ends on the same tick as combat starts; the queue retires the save on
  its next step. The player sees "Save was not written: combat began while it waited for …".
- **A battle the party opens.** Party combat begins only when an enemy notices, and a held attack is never noticed. The first
  attack by or at the party, or a hostile spell of theirs, now starts at once and overtakes every earlier save request. A spell
  is hostile if it is aimed at an enemy, or if it is aimed at a place and the game marks it as harmful to enemies and not as
  helpful to allies. Healing and other orders stay held and do not cancel the save. A save requested during combat keeps its hold in that battle.
- **Mod disabled.** Nothing is ended, held or waited for. A save requested during an unfinished attack, spell or projectile is
  still refused, as before, but it no longer returns to the main menu: the player sees why and can save again.
- Save wait lines add whether anything can still tick the attacker's command (section 2). Each retirement logs how many
  commands ended and how many are still stranded.

Unchanged: the 30-second bound, refusals for menus, dialogs, cutscenes and loading screens, combat saves in their own
battle, and the save format.

## 4. Evidence (offline, induced stalls)

| Check | Base `fd80fb12` | Reviewed `af4108c6` | This revision |
|---|---|---|---|
| Deferred wait, queue adapter and command hold (production code, fake world) | 23 of 36 pass | 30 of 36 | 36 of 36 |
| Whole save route: wrapper, wait, retirement, header hook, barrier, release (production code, modelled engine, real files) | 7 of 40 pass | 15 of 40 | 40 of 40 |
| Real native types: death interruption, controller gates, retirement, queue adapter, header rethrow, save list recovery | fails at the stranded attack | not selected | 264 of 264 |
| Production mutations | not selected | not selected | 52 of 52 caught |
| Order of the readiness terms, 1,024 states, with a stand-in for the changed command predicate | not selected | not selected | 0 differences |
| Chunk7 save-boundary adapter | 86 of 86 | 86 of 86 | 86 of 86 |

Repeat the before/after with `scripts\Test-DeferredSaveWait.ps1 -ProductionCommit <commit>`. For the three commits in
`tests/DeferredSaveWait/ExpectedBaselines.json` it passes only if exactly the recorded cases fail. Every run must print one
verdict for each recorded case name, and a summary and exit code that agree. `source-receipt.json` records the commit and,
for every input compiled, its Git blob and hash.

The reviewer's own patch, run here unchanged on `af4108c6`, gives their result: 45 cases, 9 failed. All nine are now in the two
suites above and pass; the six snapshot cases run through the whole route instead of the barrier alone. Manual, Quick and Auto
requests are each built as such. Enabled, disabled and re-enabled saves go through the real wrapper and header hook.

On `fd80fb12` some cases fail only because the original stall comes first, so that column shows the defect, not each title.
The engine, worker and event timing are modelled. No case dispatches an area load.

## 5. Not established

- No game run. This machine has no qualified save fixture (`fixture-qualification.json` is absent), no existing scenario stages
  this incident, and the only `Quick_433.zks` found is dated 2026-09-07, so it is not the reported save. It was not opened.
- Hunting Grounds replay, watched against skipped; a quicksave, a manual slot and the travel autosave in one session;
  world-map arrival; a cold load; damage, ammunition and resources across a reload.
- **Opening attack.** Some openers are still held until the enemy notices, the save ends, or 30 seconds pass: a spell aimed
  at a neutral or friendly unit, a harmful channel or burst around its caster, which the game marks exactly like a healing
  one, a mass inflict spell, a spell the game does not mark as harmful, and scripted actions. A Mounted Charge ordered during the wait is refused,
  as before, because a waiting save closes charge admission; an ordinary attack ends that wait. An opening attack gives up
  the waiting save even if nobody notices it, or if a later guard then refuses the order. The player is told, and can save
  again. The same happens with Guarded Hearth, a protective ward that the game marks like a hostile area spell.
- **Dropped travel autosave.** If combat begins while the autosave before an area exit waits, that autosave is dropped at
  once and the unload stays queued behind it. Before, it blocked for up to 30 seconds and was then dropped the same way. The
  tests show the queue only, with a stand-in for the unload.
- **Possible extra pause** (corrected in the superseding note above). Ending a dead caster's stranded spell raises the native end event, so a player with "pause when a
  spell is interrupted" enabled can see one pause at the save.
- **Reaction in the admitting tick.** An attack of opportunity is never held. If one starts in the rest of the tick that admits a
  save, that save is refused with a message, and saving again works.
- **Unloading the mod.** If Mounted Combat is unloaded while a save still waits behind another loading operation, that save would
  fail inside the native queue. Older for enabled saves, new for a disabled mod. Found by source reading only.
- **Isolated automation.** A save refused at the header now gives back its write lease, so the lease no longer stops a
  guarded run from saving again. Some scenarios also allow only one native write. No such run was made. Ordinary play takes
  no lease.
- **Log line.** The states `physics`, `gettingUp` and `free` of the attacker's body, and its wakefulness, need the running game
  and were not produced in a test.
- **List recovery.** The step that restores the save list runs in the tests on the game's own types, and the private fields are
  bound to the installed game. The surrounding lock, the ironman descriptor and the notice were only read. **This needs
  evidence from the game before a release** (section 6, step 3).
- **Mounted wrapper after an internal error.** A mounted attack stays protected because its pair's death cleanup ends it. If
  Mounted Combat itself threw just after issuing the attack, and that rider or mount was then killed for good mid-swing, the
  wrapper could still hold saves. Found by source reading, not reproduced, and older than this change. No test here runs
  that death cleanup.
- A manual save asked for from its full-screen window is written if the world is settled and refused if anything is
  unfinished, as before. The refusal says the window "opened" during the wait although it was already open. Not changed here.

### Review

Independent Claude reviewers, not Codex, read the engine source and ran their own probes.

- **Round 1, `a32664d2`: not ready.** A save queued in one battle could hold or enter the next one, and a finally dead unit's
  queued reaction or held touch still blocked saves. All corrected.
- **Round 2, `6fb75f4a`: ready.** Two low items, both covered by the mounted wrapper limit above.
- **Pro review R1, `af4108c6`: changes requested.** A failed interruption could still authorize a save; native events could
  invalidate the last readiness check; an overtaken save could resume after the battle; a disabled mod still ended commands;
  and the comparison receipt, exit path and request types were weak. All corrected, as described in sections 3 and 4.
- **Round 3, `2c03c2cd`: not ready.** Two reviewers, one for the product code and one for the tests. Both found that a disabled
  mod's save could still return to the main menu. They also found a gap of one tick after a save is admitted, other header
  failures that ended the session, and weak spots in the new tests. All corrected.
- **Round 4, `929bb7c3`: ready.** Neither reviewer found a blocking defect. The low items are in the limits above. The
  tests reviewer named three product lines without a test; those cases were added afterwards and pass, with no product change.
- **Review of `e924463f`: ready for the next round, not for merge.** It asked for a log that can settle the cause, live
  evidence for the save list, and records that call the cause inferred, and it noted that the party's own opening attack was
  still held. The mission requires that last one, so it is corrected. The disabled mod's refusal is now recorded as X06. An
  independent Claude review of that correction found held openers and errors in this document. The first answer to it,
  letting bursts around the caster through, would have let ordinary healing cancel a waiting save, because the game marks
  healing as harmful to the undead. The reviewer caught it; it is withdrawn, and healing at a place is excluded too.
- **Review of `13f0ed09`: ready for the game run, no blocking defect; not ready to merge without game evidence.** It asked for
  step 4 of section 6. The owner decided on 2026-12-23 to merge and release first.

## 6. Next step

Owner: supply a disposable copy of the reported save, approve a guarded run, or play the reproduction on a copy with a
private build. Compare the watched and the skipped scene separately. Then make a quicksave and a manual save in a new slot,
fight and open a door without pressing Esc, travel until the next area is reached, and load a save cold. Copy the whole save
folder first: quicksave slots rotate, and later play can overwrite the save from before the wyvern.

**1. The save.** No single log line proves recovery. Correlate, for one save request:

- `Mounted save wait: a finally dead unit's commands ended=1 of 1; stillStranded=0`, with the actor and target named in it;
- the end of that same request as completed, and the new archive on disk;
- for travel, the area unload and the arrival after it.

**2. If saves still fail,** the log now separates the causes:

| In the log | Meaning |
|---|---|
| `stillStranded=1`, "could not be ended" | The cause is right, but the game's interruption fails on a real corpse. Every save is refused, as in 0.2.24. |
| A wait naming the wyvern, `body=gettingUp`, that does not end | Its stand-up animation is stuck. The repair does not cover this. |
| A wait naming the wyvern, `life=Dead; finallyDead=False` | It died but not for good, and its animation has not ended. The repair does not cover this. |
| A wait naming the wyvern, `actionTick=True; awake=True; body=free` | The attack is running normally, or the cause is still unknown. |
| Anything else | Not foreseen here. Keep the whole line. |

**3. The save list.** On a disposable copy: switch Mounted Combat off in the mod manager and quicksave **outside combat**, in
the middle of casting a spell with a long casting time. Expect "Save was not written: an action was still unfinished when the save started", not
the main menu. The game's own message that saving is impossible in combat proves nothing here: that refusal comes earlier.
Check that the earlier quicksave is still listed. Then save again after the cast, and confirm that the slot is listed once
and loads.

**4. Combat during a wait.** Once the first defect is gone, no save waits during that fight, so steps 1 to 3 do not reach the
overtaking code. Make a wait on purpose, with the mod on and outside combat: start a spell with a long casting time and
quicksave in the middle of it. Then shoot an enemy that has not noticed the party, with another character. The shot should
start at once, with "combat began while it waited". Repeat, but heal an ally instead of shooting. The heal should wait and
the save should complete.
