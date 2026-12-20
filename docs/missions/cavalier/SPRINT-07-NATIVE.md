# Sprint 07 · Native milestone

20 December 2026. Codex took over development from Claude. Separate Codex reviewers examined the changes. The class stays hidden.

**The five plans of the Order of the Flame have passed in the real game on two builds, with exact restoration of every attempt.** Source `696704654ef592750da03648ff9ee766d7890b93` (this records commit follows it): 07A Glorious Challenge, 07B Foolhardy Rush, Daunting Success and Blaze of Glory, on the stack of Sprints 04 to 06.

| | |
| --- | --- |
| Candidate `78b60d39` | 31 of 31 in 20.8 minutes |
| its DLL | `210b4587e13f206066d8bcb05e413ca713ad83890a7e52f4be695d2920003165`, 10,454,016 bytes (31,744 below 10 MiB) |
| its diagnostic package | `1bae2023cc417d1d2533268f90e262c4a5667de19e56287ef3e78c0d64f87e62` |
| Candidate `69670465` | 17 of 17 in 17.45 minutes |
| its DLL | `633ca4e0f51dcfdf902e7c70d8f2a1e4999906e92695a59e716baaf4b851b4c8`, 10,461,184 bytes (24,576 below 10 MiB) |
| its diagnostic package | `8183a5c131c5b0f40375e95a234f9521af4a93ef483e183344d3acdb52948df3` |
| Ledger | `cavalier-sprint07-20261219`, 109.45 of 180 minutes |

`69670465` is `78b60d39` joined with the final Sprint 05 and 06 heads and with three corrections of the plan engine. These concern the goal of a ground order, the measured speed of a mounted charge and the native clock of a paired full attack. On the first build passed `cav07-plan-flame-kills-01`, `cav07-plan-flame-turns-01`, `cav07-plan-flame-l5-01`; on the joined one `cav07-plan-flame-l15-02`, `cav07-plan-flame-blaze-02`. Codex ruled in `plans07-codex-r07` that passes of the first build stand, as long as the merges do not change what those plans run; these three runs did not use either of those movement observations or the multi-swing payment check. The independent clock review verified the earlier records.

The merge of hidden main `05d97a6a` into the tested Flame source at `d58a6970` changed only CURRENT.md and the Sprint 06 record. The parent placement, attachment and control repairs in `aefc019e` and the attack clock in `9b8744d7` are present. The independent decision on the clock integration is in the lab under `codex-lead/reports/review07_clockjoin` with SHA256 `3168568c9673de2622981089785a760349977ee79773c07edb9f2bad0791f12d`.

## Native runs

Both corrected attempts used MVID `3a364823-59e4-4e72-abc7-1c11a4c42a8a` and the package shown for `69670465`. L15 passed its preview in 152 seconds and used 197 metered seconds in the game. Blaze passed its preview in 154 seconds and used 201 metered seconds. The protected saves, Mods, baseline and profile matched after both runs.

Batch `milestone07`, isolated copy of the read-only foundation `cav02-foundation-horse-01`, the installed mod set. 5 of 7 attempts passed. Dice that decide a case are declared in the plan and marked in the record; the other dice are the game's.

| Run | Final | Build | Steps / events | Game result |
| --- | --- | --- | --- | --- |
| `cav07-plan-flame-l15-01` | **FAIL** | `78b60d39` | 19 of 49 / 76 | `a17b87a93ffb658d...` |
| `cav07-plan-flame-l15-02` | **PASS** | `69670465` | 49 of 49 / 272 | `7093d5543b247778...` |
| `cav07-plan-flame-kills-01` | **PASS** | `78b60d39` | 47 of 47 / 158 | `123ca31ef887341b...` |
| `cav07-plan-flame-turns-01` | **PASS** | `78b60d39` | 62 of 62 / 274 | `f20b08aecb52b5f8...` |
| `cav07-plan-flame-blaze-01` | **FAIL** | `78b60d39` | 43 of 43 / 251 | `7bdca5e8258a02de...` |
| `cav07-plan-flame-blaze-02` | **PASS** | `69670465` | 43 of 43 / 250 | `f67d8fd50d2e6e38...` |
| `cav07-plan-flame-l5-01` | **PASS** | `78b60d39` | 44 of 44 / 201 | `2aff4aca2fa3a299...` |

The failed attempts stay failures:

- `cav07-plan-flame-l15-01` (lab): the plan engine ordered the walks to a point with the height of the lane's start. The ground rises there, the game walks to the walking surface's nearest point in space, and that lay 1.89 m short on foot (0.70 m when mounted, which the engine accepts). The hub's own navigation graph gives the same stopping points within 4 cm. The engine now asks for the point on the walking surface
- `cav07-plan-flame-blaze-01` (lab): all 43 steps ran, and the reader expected the pace of a short charge to be a fixed share of its speed. The game holds a mover to the speed from which it can still stop at the end of its path; with Blaze of Glory the horse would need 9.3 m to stop and began 8.9 m from the target, so it braked all the way. The measured ways agree with that rule. The engine now watches the mount's native agent in every frame, and the reader asks for the exact speed in each of them and for the way that the rule gives

## What each plan shows

These are the plans' own case names; a reader checks each against the recorded events.

**`flame-l15`**

- C07B-1 a natural 11 gives the Rush and a natural 10 with a higher total does not
- C07B-1 mounted, the mount has 10 feet more speed for all of its first move and not for the next one
- C07B-1 on foot, he has 10 feet more speed for all of his first move and not for the next one
- C07B-1 struck while he waits to act he is not flat-footed with the Rush, and he is without it
- C07B-2 with the preference off a critical demoralizes nobody and costs nothing
- C07B-2 with it on a critical demoralizes both foes once for one swift action and the fight's one use
- C07B-2 a second critical in the fight does nothing although his swift action is free, the preference on and both foes there
- C07B-2 in the next fight the use is back, and a critical that fells his mark demoralizes the other foe and leaves the offer, whose six seconds the spent swift action covers

**`flame-kills`**

- C07A-3 on a mark two cavaliers of the order share only the one who brought it down is offered the next foe, which both could have been
- C07A-1 an offer he does not use runs out after six seconds of game time, a pause costs it nothing, and the ability is refused then
- C07A-3 a kill of his mark by an ally or by his own mount offers nothing, though another foe could have been offered
- C07A-3 his kill of another foe offers nothing and leaves the mark, the only foe that could have been offered
- C07A-1 when the only other foe is fit in everything but the 15 feet, nothing is offered

**`flame-turns`**

- C07B-2 his critical that fells the mark demoralizes the standing foe once for that turn's swift action, and the offer stands beside it
- C07A-1 he uses that offer in his very next turn for that turn's swift action, nothing of it is left, and the chain counts one
- C07B-2 a critical off his turn demoralizes both foes, and his next turn starts without its swift action
- C07B-2 with the preference off a critical demoralizes nobody and costs nothing, with the swift action, the use and a foe all there
- C07A-1 mounted, an unused offer stands through the others' turns and all of his next turn, and is gone when the very next turn begins

**`flame-blaze`**

- C07B-3 Blaze of Glory costs a standard action and the fight's one use, gives the mount he rides 10 feet of speed and not himself, and is gone after 4 rounds
- C07B-3 a second use in the same fight is refused, and the next fight returns it
- C07B-3 a mounted charge has 4 over an ordinary attack beside his Banner's 3, with Blaze of Glory and without it
- C07B-3 on foot a charge has 2 over an ordinary attack beside his Banner's 3 without it and 4 with it, and he himself has the 10 feet
- C07B-3 in difficult terrain a mounted charge without it has half its range and runs half as fast, and with it has all of both

**`flame-l5`**

- C07A-2 the opener's blow and those of three continuations do 5, 7, 9 and 11 more damage to the mark than a blow at a foe without one
- C07A-2 at the third continuation his armor class is 6 lower against the mark and 8 lower against another foe, whom his blow hurts no more than before
- C07A-1 each kill of his offers the foe beside it for six seconds, at the blow that ends the mark, and the continuation uses up that offer
- C07A-2 the opener costs one daily use, a continuation none, and each one swift action and nothing else
- C07A-3 while the next offer stands his armor class and his damage are as before the first Challenge
- C07A-3 a paid Challenge ends that offer and starts again at 5 damage and without a penalty

## The numbers behind the tolerances

Where a reader allows a range, this is what the game gave. Speeds are measured while the unit moves, distances from body to body.

**`cav07-plan-flame-l15-02`**

| What | Measured | The reader allows |
| --- | --- | --- |
| first move over second move, mounted | 1.121 (4.67 and 4.17 m/s at 60 and 50 feet) | 1.100 to 1.320, speeds say 1.200 |
| parts and orders of the two moves, mounted | 1 and 1 parts, 1 and 1 orders; last part of the first 6.97 m in 46 frames, 45 of them still on the path | 1 order each; 1 part, or a last step of 1 frame in the first move |
| first move ends before the Rush, mounted | 3.42 s left | more than 0 s |
| first move over second move, on foot | 1.478 (2.93 and 1.98 m/s at 30 and 20 feet) | 1.250 to 1.650, speeds say 1.500 |
| parts and orders of the two moves, on foot | 1 and 1 parts, 1 and 1 orders; last part of the first 9.19 m in 94 frames, 93 of them still on the path | 1 order each; 1 part, or a last step of 1 frame in the first move |
| first move ends before the Rush, on foot | 1.80 s left | more than 0 s |
| strike-flat after the initiative roll | 1.96 s, he still waits | under 5 s and still waiting |
| strike-caught after the initiative roll | 1.96 s, he still waits | under 5 s and still waiting |
| after the critical on the mark | swift action busy 5.21 s, offer 5.21 s | swift action not free before the offer ends |

**`cav07-plan-flame-kills-01`**

| What | Measured | The reader allows |
| --- | --- | --- |
| kill-f: t-g from rider | 3.07 m beyond both bodies | within 4.57 m |
| kill-f: t-g from second | 1.35 m beyond both bodies | within 4.57 m |
| ally-g: t-h from rider | 2.39 m beyond both bodies | within 4.57 m |
| kill-j: t-i from rider | -0.15 m beyond both bodies | within 4.57 m |
| mount-i: t-k from rider | 2.63 m beyond both bodies | within 4.57 m |
| kill-k: t-far from rider | 11.23 m beyond both bodies | more than 4.57 m |
| the pause | game time 43208.548 and 43208.548, 90 frames | no game time, 90 frames or more |

**`cav07-plan-flame-turns-01`**

| What | Measured | The reader allows |
| --- | --- | --- |
| crit-two: walk in the turn before the blow | 1.07 s of movement | at most 3 s |
| strike-three: walk in the turn before the blow | 1.38 s of movement | at most 3 s |
| strike-four: walk in the turn before the blow | 1.08 s of movement | at most 3 s |
| crit-seven: walk in the turn before the blow | 0.43 s of movement | at most 3 s |
| crit-ally: t-foe from rider | 0.579 m beyond both bodies | within 0.610 m |
| end of the unused offer | frame 3649, turn of t-stand; next turn (t-stand) starts at frame 3649 | between the turns or in that frame |

**`cav07-plan-flame-blaze-02`**

| What | Measured | The reader allows |
| --- | --- | --- |
| charge-slow: its way | 6.812 m in 1.342 s, 43 frames, 0 of them wrong; charged in 75 frames; native's movement gives 6.817 m; points run to [[-18.39743, 8.226229, 1], [-17.9100533, 8.226229, 1]] | within 0.16 m, one frame; no wrong frame |
| charge-terrain: its way | 6.902 m in 0.733 s, 22 frames, 0 of them wrong; charged in 54 frames; native's movement gives 6.898 m; points run to [[-17.9100533, 8.226229, 1]] | within 0.41 m, one frame; no wrong frame |
| charge-clear: its way | 6.885 m in 0.730 s, 22 frames, 0 of them wrong; charged in 54 frames; native's movement gives 6.873 m; points run to [[-17.9100533, 8.226229, 1]] | within 0.40 m, one frame; no wrong frame |
| charge-plain: its way | 6.702 m in 0.732 s, 22 frames, 0 of them wrong; charged in 54 frames; native's movement gives 6.691 m; points run to [[-17.9100533, 8.226229, 1]] | within 0.34 m, one frame; no wrong frame |
| charge-slow: range | 15.240 m, run 6.81 m | run within 1.2 m of the plain one |
| charge-terrain: range | 36.576 m, run 6.90 m | run within 1.2 m of the plain one |
| charge-clear: range | 36.576 m, run 6.88 m | run within 1.2 m of the plain one |
| charge-plain: range | 30.480 m, run 6.70 m | run within 1.2 m of the plain one |
| charge-slow: attack over an ordinary one | +7 | +7 |
| charge-terrain: attack over an ordinary one | +7 | +7 |
| charge-clear: attack over an ordinary one | +7 | +7 |
| charge-plain: attack over an ordinary one | +7 | +7 |
| charge-foot: attack over an ordinary one | +5 | +5 |
| charge-blazing: attack over an ordinary one | +7 | +7 |

**`cav07-plan-flame-l5-01`**

| What | Measured | The reader allows |
| --- | --- | --- |
| kill-a: damage over the neutral blow | +5 | +5 |
| kill-b: damage over the neutral blow | +7 | +7 |
| kill-c: damage over the neutral blow | +9 | +9 |
| strike-d: damage over the neutral blow | +11 | +11 |
| strike-e: damage over the neutral blow | +0 | +0 |
| strike-again: damage over the neutral blow | +5 | +5 |
| mark-strikes: armor class lost | 6 | 6 |
| other-strikes: armor class lost | 8 | 8 |
| pending-strikes: armor class lost | 0 | 0 |
| restart-strikes: armor class lost | 0 | 0 |
| the offer of kill-a | 5.92 s of 6 left when it went in step glorious-b | more than 0 s, used by glorious-b |
| the offer of kill-b | 5.92 s of 6 left when it went in step glorious-c | more than 0 s, used by glorious-c |
| the offer of kill-c | 5.93 s of 6 left when it went in step glorious-d | more than 0 s, used by glorious-d |
| the offer of kill-d | 3.06 s of 6 left when it went in step challenge-e | more than 0 s, used by challenge-e |
| pending-strikes after the kill | 1.01 s | inside the 6 s |
| pending-blow after the kill | 2.91 s | inside the 6 s |

Opportunity attacks that no step ordered also fell, as the game gives them when somebody leaves a threatened place: in `cav07-plan-flame-blaze-02` at `away-one` rider against t-one (9 damage); in `cav07-plan-flame-blaze-02` at `away-one` riderMount against t-one (a miss); in `cav07-plan-flame-blaze-02` at `away-two` rider against t-one (a miss); in `cav07-plan-flame-blaze-02` at `away-two` riderMount against t-one (a miss); in `cav07-plan-flame-blaze-02` at `away-three` rider against t-one (a miss); in `cav07-plan-flame-blaze-02` at `away-three` riderMount against t-one (a miss); in `cav07-plan-flame-blaze-02` at `away-foot` rider against t-foot (a miss). No case depends on them.

Arranged by the lab and marked so in the record: places, weapons, Charisma 18 in `flame-blaze`, the hit points of the foes that fall, the bonus of 10 to initiative that reverses the totals in `flame-l15`, and the condition of difficult terrain on the mount. The two opportunity attacks that cases need are asked of the native combat state. The kill by his mount is made by the mount beside its dismounted rider, because no native order makes only the ridden mount strike.

## What remains open

Not observed in the game:

- **Glorious Challenge:** a fourth continuation and more; a foe that is hidden, untargetable or fights on below 0 hit points; a foe that stops being eligible between the kill and the cast; damage over time and splash; a qualifying kill off his turn; a delayed turn or a change of the combat mode with an offer open; saving and loading with an offer open or a chain running.
- **Foolhardy Rush:** level 2; a Rush that is never used; fear or confusion in its window; turn-based combat.
- **Daunting Success:** a failed demoralization, an immune foe, a touch spell.
- **Blaze of Glory:** a Charisma bonus of 1 or less; a natural terrain area and ordinary movement in it; a blocked charge; dismounting or saving under it; turn-based combat.
- **Their listeners:** offline, the five are on the game's event bus only while their facts are on. A complete native respec, loading a saved feature and the preview of a level-up are read from the native code, not shown by a test.
- **All of them:** a Gendarme of the order, a Riding Dog, the ability descriptions on the screen.

The combat menu may permit a save. The temporary hostile group in these plans cannot be kept in one (Sprint 02A). C07A-4 requires a separately reviewed persistent encounter to show a live cold reload.

## Reviews

Codex, read only, fresh snapshot each round: the source in `flame-codex-r01` to `r05` (07A accepted in round 3, 07B in round 5); the plans, their engine and the candidate in `plans07-codex-r01` to `r07` (the candidate accepted in round 6; round 7 accepted the last changes of `flame-l5` and `flame-kills` with one note on a distance in the engine document, corrected in the joined engine). Round 9 accepted the engine corrections with an offline distance note. The independent review of fd55f0f7 through 2d8fbbb4 accepted the completed join and the new nonzero saddle-offset regression cases before qualification. Its final message is kept in codex-lead/reports, SHA256 77a2c82c3fbb4384fadc6602981ba407af50db519bf30acabab3ad28eb90f427. Briefs, reviews and event streams are kept outside the repository in `analysis-cache/cavalier-weekend-20261218/reviews/`.
