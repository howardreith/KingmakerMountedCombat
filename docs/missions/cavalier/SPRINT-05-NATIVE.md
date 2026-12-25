# Sprint 05 · Native milestone and exit

19 December 2026. Owner's weekend assignment of 18 December: Claude develops, Codex reviews directly. The class stays hidden.

**The five Sprint 05 plans have passed in the real game, with exact restoration of every attempt. Sword and Lion passed on the first product build; the two Cockatrice plans passed on it and again on the second, which is the one to integrate.** Source `edacec7256637dc8f1f5d13410d2011d4d284917` (this records commit follows it): 05A `1831aa04`, 05B `b007a764`, 05C `696b2848` (first build: `bcd5dc1b`), and Sprint 04.

| | |
| --- | --- |
| Candidate | 30 of 30 in 15.83 minutes on `edacec72`; earlier 30 of 30 in 16.0 minutes on `605b533b`, and 30 of 30 on `e233e315` |
| DLL | second build (`edacec72`): `ae8b6faa4741dd101b4dc277f487657525f7b47144cd83787485c63864443073`, 10,386,944 bytes (98,816 below 10 MiB); first build (`e233e315`, `605b533b`): `4a87f7e30c5045f210a8204883951f99de211f7d6d468aed883549ea9202e65c`, 10,383,360 bytes |
| Diagnostic packages | second build: `735942ab3bfc3443131c232d6531aaed75c88776886fd65e3a3e417cf6ef2ae6` (`edacec72`); first build: `b68965ce34e17b0c5d5f464fa86d09d899dc8a44980bf62ece8bff4da17056f4` (`e233e315`) and `ff8489c0cdda2922b15d634f15d8b8932e4518b845b17146324e50b595e41867` (`605b533b`), which hold the same DLL file |
| Ledger | `cavalier-sprint05-20261219`, 101.62 of 360 minutes |

The five long reader tests (Banner, Party, Tactician, its combat and its life) were run on `e233e315` outside the Candidate gate; all passed. `605b533b` changes only lab scripts and one document: one plan with its manifest entry, one plan's reader, a message in the shared plan reader, the offline world and the plan gate. Those five tests read none of them. They were run again on `edacec72` during development and passed; those runs left no separate log.

## Native runs

Batches `milestone05`, `milestone05b` and `milestone05c`, isolated copy of the read-only foundation `cav02-foundation-horse-01`, the installed mod set. 7 of 9 attempts passed. Dice that decide a case are declared in the plan and marked in the record; weapon dice are the game's.

| Run | Build | Final | Steps / events | Game result |
| --- | --- | --- | --- | --- |
| `cav05-plan-sword-l20-01` | `e233e315` | **PASS** | 48 / 338 | `5b8048a7cf08c402...` |
| `cav05-plan-lion-call-01` | `e233e315` | **PASS** | 44 / 221 | `780756fbb7ce30f1...` |
| `cav05-plan-lion-shield-01` | `e233e315` | **PASS** | 34 / 171 | `6a7da3432d565544...` |
| `cav05-plan-cockatrice-l8-01` | `e233e315` | **FAIL** | 44 / 278 | `4165dca49413b3a5...` |
| `cav05-plan-cockatrice-l8-02` | `605b533b` | **PASS** | 44 / 274 | `60813e4e8718305a...` |
| `cav05-plan-cockatrice-l8-03` | `edacec72` | **PASS** | 44 / 274 | `67771015cad6de73...` |
| `cav05-plan-cockatrice-l15-01` | `e233e315` | **FAIL** | 21 / 65 | `c4539e083a86ef33...` |
| `cav05-plan-cockatrice-l15-02` | `605b533b` | **PASS** | 29 / 99 | `512a8aa16b401ee8...` |
| `cav05-plan-cockatrice-l15-03` | `edacec72` | **PASS** | 29 / 99 | `492c2f63a9b131c6...` |

### Two product builds

The exit review (`exit05-codex-r01`) found that Steal Glory could spend two opportunities, or start again, when an attack it had given was itself a critical hit and teamwork feats answered it. The correction changes the product, so the second build has other bytes. Codex ruled in `cockatrice-codex-r05` which passes carry over: only `cockatrice-l8` and `cockatrice-l15` had to be repeated. Sword and Lion, and the passed plans of Sprints 04 and 06, stand. Every pass stays recorded with the DLL on which it was made; none of the earlier ones is a run of the second build.

In the first build's passes none of Steal Glory's own attacks was a critical hit. In `cockatrice-l8-03` one was (event 143, natural dice 20 and 18): the two answers belong to two different rolls, and the rider's allowance falls from three to one, as it should. That rider has none of the teamwork feats, so the chain of Steal Glory with Outflank or Seize the Moment still rests on offline tests; a Sprint 08 plan covers it.

Both failures were the lab's, not the product's, and both stay failures:

- `cockatrice-l8-01` finished in the game and was refused by its reader. Whoever becomes shaken by anything gets a marker buff from the game itself (`ShakenSystemCondition`), and the reader did not expect a third effect. The corrected check of that case accepts the marker in the same record. The complete current reader still refuses the old request, because it names an older list of plans, and the attempt stays a FAIL.
- `cockatrice-l15-01` ended in the turn-based part. After dismounting, the rider in heavy armour stood 7.2 m from the foe. His walk took 3.07 seconds; above 3 seconds the game counts two move actions and ends the attack order without a blow. The foe now stands nearer.

## What each plan shows

These are the plans' own case names; a reader checks each against the recorded events.

**`sword-l20`**

- C05A-1 By My Honor gives +2 on the chosen save while the alignment is the chosen one and nothing for another
- C05A-1 while he has a mark the mounted bonus is against the mark and not another foe, and it ends on foot
- C05A-2 the bonus slot offers the one mounted feat that can be taken and nothing else
- C05A-2 with every mounted feat known the bonus feat is a combat feat with its second step
- C05A-2 on a charge the mount's Strength modifier joins the weapon damage once, before the critical
- C05A-3 Knight's Challenge adds Charisma 5 and then 2 to attack and damage and always 4 to whatever confirmation bonus he has
- C05A-3 it has its own daily use, and no second foe can be marked beside it
- C05A-3 a rest returns its use
- Q05 at 20 Supreme Charge multiplies the same terms once

**`lion-call`**

- C05B-1 each Lion's Call reaches every ally in its range and sight once, and no enemy, for a round per level
- C05B-1 each Lion's call alone gives his own Charisma and the better of two dice to a save that could frighten
- C05B-1 a fear save that cannot frighten gets the bonus and one die
- C05B-1 an ally who cannot be frightened rolls one die
- C05B-1 under both calls such a save has the greater Charisma once and still two dice, and the shorter call ends alone
- C05B-1 the dodge bonus counts against the mark only, as a dodge bonus, and stands in the attack's numbers
- C05B-1 the call costs a standard action and lasts in turn-based combat
- C05B-2 For the King ends at the start of the Lion's next turn

**`lion-shield`**

- C05B-3 an adjacent ally has 2 more armor class and a distant one has not
- C05B-3 a stronger real shield keeps its own value
- C05B-3 the Lion's mount has it, and the Lion has not, on foot or riding
- C05B-2 For the King adds Charisma to attack and damage for one round
- C05B-2 a second use in the same combat is refused
- C05B-2 the use returns with the next combat and is spent again

**`cockatrice-l8`**

- C05C-1 alone with the mount he rides, or on foot with his mount away, he has the damage bonus, and beside the unridden mount he has not
- C05C-1 a threatening ally ends it and a near one that does not threaten does not
- C05C-1 he has the Dazzling Display feat and the free display, which gives 2 on melee attacks against the demoralized foe and not against one shaken otherwise
- C05C-2 an ally's confirmed critical gives one opportunity attack and spends it
- C05C-2 without an opportunity left there is none
- C05C-2 two criticals close together are each answered once and spend two
- C05C-2 the answer to an ally's critical comes between two swings of one held full attack
- C05C-2 the rider has no other opportunity attack in the whole run and nobody else of the party has one

**`cockatrice-l15`**

- C05C-3 in real time the moment costs no movement or other action
- C05C-3 it adds Charisma to his attack and damage rolls and on the sheet to saves, armor class and Persuasion
- C05C-3 it confirms his threat without a roll
- C05C-3 a second use is refused and a rest returns it
- C05C-3 in turn-based combat it costs nothing and is gone at his next turn
- C05C-2 Steal Glory answers in an ally's turn

Two of these names say more than the record alone:

- **The mount's Strength (`sword-l20`, C05A-2 and Q05).** Rider and mount had the same Strength in every charge that counted: 23 at level 15 and 25 at level 20. The record proves the amount and that it is added once, before the critical. That it comes from the mount and not from the rider rests on the code and on an offline test that changes the mount's Strength alone.
- **The free display (`cockatrice-l8`, C05C-1).** It costs a standard action, which the record shows as paid, and it was shown with a longsword in hand. That it also works without a weapon is an offline result.

One check was made by hand: the reader of `lion-call` would have overlooked a dodge bonus listed twice. In the raw record it is listed once (+4 against the mark) and not at all for the other foe.

## What remains open

Not observed in the game: saving and loading with these orders' effects running, retraining into or out of them, the choice screens, Lion's Call at the edge of its range, Seize the Moment beside Steal Glory, two Cockatrices answering each other, Triumph against a creature immune to critical hits, and a Gendarme of these orders. Sprint 08 plans some of these. Also not observed: a critical hit by an attack that Steal Glory gave, with teamwork feats answering it, which is the case the second build corrects.

## Reviews

Codex, read only: 05A accepted in round 3 (its one P3, a test example, is corrected in `c0af0653`), 05B in round 5, 05C in round 4 (`sword-`, `lion-`, `cockatrice-codex-*`); the orders' patch policy in `orderpolicy-codex-r01`; the plans in rounds 3 to 5 (`plans05-codex-r03` to `r05`; two small notes on readers are corrected with Sprint 06). The exit review is `exit05-codex-r01`; its corrections were reviewed up to `cockatrice-codex-r08`. Briefs, reviews and event streams are kept outside the repository in `analysis-cache/cavalier-weekend-20261218/reviews/`. The second exit review, `exit05-codex-r02`, accepts the sprint for hidden integration; its one P3, a wrong revision on this page, is corrected here.
