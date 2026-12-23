# X05: Hunting Grounds save, door and combat lock (2026-12-22/23)

Branch `codex/x05-hunting-grounds-save-repair`, from main `fd80fb12466a205851e94cd142f22f6aa0d7eed2`. The product source,
tests and scripts at that base equal `v0.2.24` (`5cd93d2c`). Earlier record: [the 2026-11-22 handoff](SAVE-AND-DOOR-LOCK-HANDOFF.md).
Owner log `output_log(20261222-153219).txt`, sha256 `bfaf35ed3fe6f8f042934f6a8108df1ccb2c2fa6b9b9921a44d276a47c46fadd`,
as quoted in the mission. The log itself and the matching save were not available here.

## 1. Verdicts

**X05 stays open. Both defects are corrected in code and proven offline. Nothing was run in the game.**

| Outcome | Verdict |
|---|---|
| Saving | Corrected offline. The attack that held every save no longer counts as unfinished once its attacker is finally dead. Not run in the game. |
| Combat continuity | Corrected offline. Combat that overtakes an exploration save ends its command hold at once and retires the save unwritten, whatever it waited for. Limit: section 5, the opening attack. Not run in the game. |
| World-map transfer | Not established. The autosave ahead of the area unload waited on the same attack, so the same correction applies to it. No transfer was run. |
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
engine source. That the wyvern was finally dead in the owner's session is an inference: it is the only state found that
fits a unit still in the game, a frozen command and an unchanged raw slot, but the log did not record life state. The save
wait lines now record it. The case is not specific to this scene: any unit killed for good between two hits can strand an attack.

**Cutscene Skip.** It runs whole native controller ticks in native order, so it can move the kill relative to the swing but
does not create the defect. No change to that mod is proposed. Watching and skipping were not compared in the game.

## 3. What changed

- `NativeSaveEffectBoundary.IsStrandedByFinalDeath`: a command in the native slots or queue of an executor that is dead and
  finally dead no longer holds a save, a charged reaction or held touch included. Native death leaves the queue behind an
  attack it skips, and nothing visits a finally dead unit's commands again. Living, unconscious and not yet finally dead
  units are unaffected. Launched projectiles, ability processes and mounted attack wrappers keep their protection. No name,
  ID, area, time or visibility is consulted. A live blocker behind a stranded one still holds the save and is the one named.
- `PinWorldSaveScope`: once the world is accepted at the snapshot barrier, those commands are ended through the native
  interruption that death skipped. A later resurrection therefore cannot resume hits the save has left out.
- `DeferNativeSave`: records at request time whether the party is in combat, and in which battle. A save requested outside
  combat, or in an earlier battle, is retired when combat is running, even if it was still queued while its battle ended.
  The check precedes both ways into serialization.
- `NativeDeferredSave.HoldsCommands`: the command hold ends on the same tick as combat starts; the queue retires the save on
  its next step. The player sees "Save was not written: combat began while it waited for …".
- Save wait lines add the executor's life state. The barrier logs each command it ends.

Unchanged: the 30-second bound, refusals for menus, dialogs, cutscenes and loading screens, combat saves in their own
battle, and the save format.

## 4. Evidence (offline, induced stalls)

| Check | Base `fd80fb12` | Candidate |
|---|---|---|
| Deferred wait, queue adapter and command hold (production code, fake world) | 20 of 27 pass | 27 of 27 |
| Production predicate, scan and barrier retirement over a modelled engine | 2 of 9 pass | 9 of 9 |
| Real native types: death interruption, controller gates, predicate, retirement, real queue adapter | fails at "a finally dead unit's stranded attack no longer holds the save" | 254 of 254 |
| Production mutations | not selected | 20 of 20 caught |
| Readiness equivalence, 1,024 states | not selected | 0 differences |

Repeat the before/after with `scripts\Test-DeferredSaveWait.ps1 -ProductionCommit <commit>`.

Review round 1's two defects reproduce on the first repair commit `a32664d2` (4 of the 36 cases in the first two rows fail
there). The Chunk7 save-boundary adapter passes 86 of 86 on `6fb75f4a`, as on `v0.2.24`. The Fast tier with
`Test-SaveDoorLockFocused.ps1` passed 4 of 4 on `a32664d2`. Its result on the final head is in the pull request.

## 5. Not established

- No game run. This machine has no qualified save fixture (`fixture-qualification.json` is absent), no existing scenario stages
  this incident, and the only `Quick_433.zks` found is dated 2026-09-07, so it is not the reported save. It was not opened.
- Hunting Grounds replay, watched against skipped; a quicksave, a manual slot and the travel autosave in one session;
  world-map arrival; a cold load; damage, ammunition and resources across a reload.
- **Opening attack.** Until the enemy notices the party, the game does not count the party as in combat. An attack the player
  orders from stealth while a save waits is therefore still held, as before, until the save ends, the enemy notices, or 30
  seconds pass.
- **Dropped travel autosave.** If combat begins while the autosave before an area exit waits, that autosave is dropped at
  once and the area still unloads. Before, it blocked for up to 30 seconds and was then dropped the same way.
- **Possible extra pause.** Ending a dead caster's stranded spell raises the native end event, so a player with "pause when a
  spell is interrupted" enabled can see one pause at the save.
- **Mounted wrapper after an internal error.** A mounted attack stays protected because its pair's death cleanup ends it. If
  Mounted Combat itself threw just after issuing the attack, and that rider or mount was then killed for good mid-swing, the
  wrapper could still hold saves. Found by source reading, not reproduced, and older than this change. No test here runs
  that death cleanup.
- A manual save asked for from its full-screen window is written if the world is settled and refused if anything is
  unfinished, as before. The refusal says the window "opened" during the wait although it was already open. Not changed here.

### Review

An independent Claude reviewer, not Codex, read the engine source and ran its own probes.

- **Round 1, `a32664d2`: not ready.** A save queued in one battle could hold or enter the next one, and a finally dead unit's
  queued reaction or held touch still blocked saves. The tests had fixed the second behaviour in place. All corrected.
- **Round 2, `6fb75f4a`: ready, no blocking finding.** Two low items, both covered by the mounted wrapper limit above.

## 6. Next step

Owner: supply a disposable copy of the reported save, approve a guarded run, or play the reproduction on a copy with a
private build. In the log, look for `Mounted save barrier ended 1 command(s) a finally dead unit could no longer finish`. That line
confirms the cause in play. If a save still waits, its line now names the blocker's life state.
