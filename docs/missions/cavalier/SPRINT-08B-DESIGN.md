# Sprint 08B · Native scenarios for Q01 to Q12 (design)

Written 19 December 2026 (UTC) on `codex/kmc-cav-08-publish`. A design only: no code, no new verdict. Run IDs and results were read from
`runtime-evidence`, the sprint records and the ledgers. "PASS" below is the launcher's final result, not the game's own.

## In short

- Sprints 01 to 03 proved creation, the bond, Challenge, Tactician, Banner and saves natively, by passing runs on 19 different builds. All of them are older
  than the orders, the Gendarme and the public offer. They are history for the candidate, not proof.
- **No run has ever used the public offer, an order ability above level 1, or the removal check with a Cavalier in the party.** These come first.
- Five new cases close most of the gap: `PUB` (public creation), `PUB-COLD`, `REM` (retraining and removal), `OWN` (new ownership in a save) and
  `BASE` (no optional mod). Three existing scenarios should run again unchanged.
- Minutes are sufficient. The game lane and the review rounds are the limit.
- **No Cavalier-free save with a Mounted Combat pair, written by an older build, is on this machine.** That part of Q11 cannot be closed here.

## One candidate for every run

All Sprint 08 runs use one build: the private candidate **with** the switch commit. Guarded scenarios do not get the public offer, so the older
ones still start from the native class list on the same bytes. Otherwise the tested DLL and the delivered DLL would differ.

Order of assembly: 08A (`b71a20a4`), the plan engine and plans of Sprints 04 to 07, the 08B scenarios, then the switch commit last. The engine is not
in this branch yet. It added 13,312 bytes to Sprint 04. 08A is at 10,365,440 of 10,485,760 bytes, so about 100 KB stay for the rest.

## The public offer in a guarded run

Today `CompositionRoot.UpdateCore` calls `Offer` only without an automation request, or in a manual review. Two ways exist.

**A. A guarded scenario (proposed).** One more condition in that expression, `runtimeAutomation.AdmitsPublicOffer`. It is true only while all of this holds:

| Where | Condition |
| --- | --- |
| Request | The scenario is exactly `cavalier-public-create` or `cavalier-public-cold`, with a declared run ID |
| Save root | `IsolatedCampaignIsolation.Ready`, the runtime lease held, `NativePersistenceIsolation.IsExactAuthority`, and `SaveManager.SavePath` is the run's own root. Isolation is installed at the empty main menu, so the offer cannot come before it |
| Launcher | This run's transaction lock is held, and the launch phase when the offer begins, as the private publication asks |
| End | False from the first failure or finish on; the host then withdraws and checks the exact native list |

The switch stays in front of it. Without the switch commit the offer is impossible in any run, and the scenario ends in its first stage with
"not the private candidate", before a world exists. The launcher refuses earlier, before any ledger entry, unless:

1. the package is built from the clean HEAD, as today;
2. `HEAD~1..HEAD` changes exactly one line of one file: `OfferedInOrdinaryPlay` from `false` to `true`;
3. `origin/main` has no such line with `true` (today it has no such line at all), and does not contain HEAD;
4. the branch is the run alias of Sprint 08, and the DLL's own initializer stores `true` (read from its IL).

The scenario never calls `PublishPrivately`. Its record names the route, and the reader refuses a record with a private authorization in use. Every
other scenario gains one check on the switched build: the class list at its start is the native one. The pin in `Test-CavalierChassis.ps1` that
fixes today's expression has to change with it, with a deliberate break for each condition of the table.

**B. No request at all.** `chunk7-normal-player-control` starts the game without an automation request, beside an external observer that isolates the saves.
With the switch on, the class is then offered exactly as a player gets it. This is the strongest proof, but the route accepts one fixture only, the
six-Horse Manual of `20261022-c7b-world185-b185s1-sixthhorse-cold`, and that run's evidence is not on this machine. It would need a second admitted source (the
Manual of `BASE`) and an observer that reads the class list. Worth doing only if A, `REM` and `OWN` are finished.

## New cases

| Case | Setup and stages | Closes |
| --- | --- | --- |
| **PUB** `cavalier-public-create` | Fresh isolated campaign, full installed mod set. Offer observed: one entry, last, no private call. Through the native builder: a human Sword with Horse; a halfling **Gendarme Paw** with Riding Dog. In the halfling's preview: Paw, then Sword, then Paw again, each state recorded, then commit. A human is refused the Paw with its reason. The native level-up window opens once for the hire; its class rows are read and one is chosen. The Paw takes level 2. The offer is withdrawn, and the window opened again has no row. One Manual. | Q01, public route, redraw of the class rows |
| **PUB-COLD** `cavalier-public-cold` | New process, a copy of PUB's Manual, offer on. Same owners, pets, orders, ranks, pools, action bar. The Sword takes level 2 from the public list. No write. | Q11 cold restart, Q02 rank after a load |
| **REM** `cavalier-removal` | A copy of PUB's Manual. The Paw wards the main character, whose bar shows the toggle; the ward ends. Preparation is **refused** and must name both Cavaliers, their pets and that slot; no file is written and nobody is dismounted. An open level then holds the switch-off up; canceled, it does not. Both are retrained through the native respec game action. Preparation is **accepted**, writes one `KMC_CLEANUP`, and the archive scan is clean. The action bars' own memory is as before. | Q11 retraining and removal, the blocked removal of C08B-3 |
| **REM-ABSENT** | The existing no-DLL observer opens that cleanup save with the mod removed from the staged copy. Needs `REM` as a second accepted producer. | Q11 safe uninstall |
| **OWN** `cavalier-plan` with one new step `save` | Level 15 Lion and level 8 Paw on foot and mounted, out of combat: a ward on an ally, Lion's Call running, For the King and a Challenge spent, a Tactician share, a toggle off. `observe`, one Manual. Then two cold runs, real time and turn-based, with the same `observe`, until every timed effect has ended. | Q11 with the new ownership types |
| **BASE** | `PUB` again with `-BaseGameOnly`: the mod alone with the installed loader. The launcher refuses that switch for creation scenarios today; it is admitted for this one. | Q12 minimal install, no hard dependency |
| **PRE** | `Auto_1.zks` of `cavalier-create-ac9ecd65-live-1` (SHA-256 `983f1f1d...`, master copy kept), written by an earlier build before any Cavalier step. Cold load with the offer on: same character, no Cavalier identity before or after, no write. | Q11 first half, **without** a mounted pair |
| **ROSTER** | `PUB` with another declared choice list: the class and order pairs no plan plays, each hired to level 2, one Challenge each. | All 12 combinations played once |

`PUB`, `PUB-COLD`, `BASE` and `ROSTER` are one scenario pair with declared variants. `REM` reuses the stages of `persistence-p07-save` (`prepare-removal`) and the
respec of `cavalier-demanding-overlap`. `OWN` reuses the one-write plan of `cavalier-party-save`.

Each needs its run IDs and an exact leaf list declared before launch, repeats of older scenarios included. `REM` adds one entry for `KMC_CLEANUP`, whose number the
engine gives. Every run is checked on all surfaces the launcher already compares: the isolated root, Mods, protected saves, profile, UMM settings and PlayerPrefs. The
controls with the class absent are `PRE`, whose save knows no Cavalier, and the older scenarios, which start from the native class list.

## Q01 to Q12

"Invalidated" means that the product code under the observation has changed since. "Plans" are those of Sprints 04 and 05; at the time of writing
`gendarme-l20-01` has passed, `mighty-l11-01` and `supreme-l20-01` failed one command count of the lab (each is to be repeated), and the five Sprint 05 plans have not run.
**The plans of Sprints 06 and 07 are not written.** Q08 to Q10 rest on them completely.

| ID | Proved natively before | Still valid? | Plans | Missing | Smallest closure |
| --- | --- | --- | --- | --- | --- |
| Q01 | `cavalier-create-ac9ecd65-live-1` (human Sword, Horse), `cavalier-paw-328b0a64-live-1` (halfling base Paw to level 4), `cavalier-paladin-closeout-live-2` (illegal pet refused, preview canceled) | Invalidated: class graph, choices and route are new | `gendarme-l20` builds a Gendarme Lion | Public list, Gendarme Paw, order switched and back, race refusal, class rows | **PUB**. The main character's own creation screen: step M1 |
| Q02 | `paladin-closeout-live-2` (companion continued, rank 5 to 6), `cavalier-cold-ac9ecd65-live-1` | Mechanism unchanged, the bond's companion filter was rewritten | - | A companion class after Cavalier, a level 20 pair after a cold load, travel into an encounter | Run `cavalier-isolated-paladin` again; **PUB-COLD**; `OWN` at level 15. Travel: M2 |
| Q03 | `cav02-challenge-rules-02`, `-demanding-l11-02`, `-demanding-l12-01`, `-demanding-overlap-04`, `-types-07`, `-spent-01`, `-reload-01` | Invalidated: Challenge no longer leaks into nested attacks; a mounted Sword adds its own bonus to the mark | Marks appear in most, no plan has two on one foe | Two riders on one foe, loss of reach, a caster dropped, rest | A short plan `marks-l12`. The old readers expect the old totals, so `demanding-overlap` is repeated only after an offline replay |
| Q04 | `cav02-strike-` `base`, `low`, `high`, `rider-02`, `horse-01`, `stop-01`, `miss-01`, `pounce-01`, `foot-02`, `dual-01`, `company-01`, `ranger-07` | Invalidated: charge lease, geometry, cleanup and pair attack changed | `mighty-l11` (real time) | Both turn-based orders, an opportunity attack on the charge, Pounce with Mighty Charge | A plan `charge-tb` with both initiative orders; repeat `strike-pounce` |
| Q05 | none | - | `supreme-l20`, `gendarme-l20` (passed) | Turn-based | The two plans. Turn-based: one added charge in `charge-tb` |
| Q06 | `cav03-tactician-` `share-04`, `combat-01`, `life-02`, `swift-02`; `banner-aura-01`, `banner-charge-02` | Tactician code changed only for a lost patch; Banner unchanged | `lion-call`, `lion-shield` | The 60 ft edge, a failed fear save, a Gendarme Lion without the share | The two plans; one refused share in `gendarme-l20`'s successor |
| Q07 | none | - | `cockatrice-l8`, `cockatrice-l15` | Gendarme, another rider's mount, Outflank and Seize the Moment | The two plans, then a Gendarme as `second` in one of them |
| Q08 | none | - | **none written** | Everything | `shroud-l15`: base rider, Gendarme `second`, an undead with reduction, a living foe |
| Q09 | none | - | **none written** | Everything | `paw-l15`: base and Gendarme, wards on two allies in both modes, the dog's trip, a larger foe |
| Q10 | none | - | **none written** | Everything | `flame-l15`, turn-based first: shared and own kill, third foe, expiry, terrain |
| Q11 | `cav02-challenge-reload-01`, `cav02-strike-save-05` and `cold-05`, `cav03-party-save-02` with `cold-02` and `cold-04`; retraining in `demanding-overlap-04` and `tactician-life-02`; removal in Chunk 5 (`final105-p07-removal`, `-no-dll`) without a Cavalier | Save format unchanged; removal check and ownership types are new | none saves | New ownership in a save, removal with a Cavalier, an older save | **REM**, **REM-ABSENT**, **OWN**, **PRE**. Older save with a pair: M3 |
| Q12 | Every Cavalier run used the installed set, with Call of the Wild, Proper Flanking 2 and Gunslinger | Presence only; nothing was compared | all | The mod alone; each partner alone; load orders | **BASE**. Single partners: `-RetainedDependencySelectionPath`, if time allows |

## Batches, in order of value

At most five declared selections and two attempts each. Dependent cases are skipped when their producer fails.

| Batch | Selections | Why here |
| --- | --- | --- |
| **1 · offer and exit** | `PUB`, `PUB-COLD`, `REM`, `REM-ABSENT`, `BASE` | What a player meets first, and the two ways to lose a campaign. `PUB` feeds three of the others |
| **2 · saves** | `OWN` save, `OWN` cold in real time, `OWN` cold turn-based, `cavalier-isolated-paladin`, `PRE` | Wrong restoration harms lasting data |
| **3 · combat neighbors** | `marks-l12`, `charge-tb`, `strike-pounce`, `cavalier-tactician-life`, `cavalier-banner-charge` | Code proved earlier and changed since, the last two only a little. Those two use existing readers |
| **4 · breadth** | `ROSTER`, the mod with Call of the Wild alone, with Proper Flanking 2 alone, with Gunslinger alone | Completes the 12 combinations and Q12 |

The order plans of Sprints 06 and 07 belong to those sprints and come before batch 1. Without them Q08 to Q10 stay NOT RUN.

Offline first, as in the plan engine: each new stage is played against the compiled product, and each reader refuses altered records (wrong caster or pet, a
second command, a stale hash, a private publication, a missing refusal, an extra file, an early end, no cases, no restoration).

## Rerun map

A new commit needs a new package. A passed case is repeated only if its own code changed.

| Changed | Repeat |
| --- | --- |
| Class list, offer, level sessions, class graph | `PUB`, `PUB-COLD`, `BASE` |
| Removal preparation, action bar memory | `REM`, `REM-ABSENT` |
| Patch policy or any transpiler | `PUB` (registration), plus the plan of the touched method |
| Challenge, or the shared immediate action | `marks-l12`, `flame-l15`, `paw-l15`, `sword-l20` |
| Charge lease, capstones | `charge-tb`, `mighty-l11`, `supreme-l20`, `gendarme-l20` |
| One order's file | That order's plans; `OWN` if it has a timed effect or a pool there |
| Tactician, Banner | `lion-call`, `OWN`, `cavalier-tactician-life` or `banner-charge` |
| Bond, companion service | `PUB`, `cavalier-isolated-paladin`, `REM` |
| Reader or plan text only | Replay the kept record; both verdicts stay |

## Cost

Measured on 18 December: a WhatIf took 1.7 to 5.3 minutes, a live run 3.5 to 4.2, a gate 9.3 to 10.3. One selection costs about 8 minutes, a candidate about 10.

| Work | First pass | With one repeat each |
| --- | ---: | ---: |
| Rest of Sprints 04 to 07 (about 12 plans, 4 gates) | 135 | 230 |
| Batches 1 to 4 (19 selections) | 150 | 300 |
| Three Sprint 08 candidates | 30 | 30 |
| **Total of about 1,000** | **315** | **560** |

In the lane one 90 minute window holds about eight selections. Batches 1 to 4 need three windows without a failure, five or six with the failure rate so far: the
first attempt of a new scenario has usually failed (2 of the first 3 plans in Sprint 04, 3 of the first 3 creations in Sprint 01).

## What cannot be done before Sunday 20:00 UTC

- **An older save with a mounted pair.** None is on this machine, and the older lab evidence that the request-free route and the upgrade chain are pinned to is
  missing here. `PRE` proves a save without a pair only. Needs the owner's copy (M3) or the archived lab evidence.
- **The main character's creation screen, hiring by dialog, the look of icons, tabs and rows.** The lab hires through the native builder, not by hand (M1).
- **A world map journey into an encounter** (M2). No guarded scenario travels with a Cavalier, and a new one is a project of its own.
- **All load orders of the optional mods.** Batch 4 checks each partner alone, in the manager's own order.
- **Each order on both paths in both modes.** The plans give each order one path in depth. `ROSTER` shows the other path at level 2 only.
- **Saving during combat with a running mark or offer**, where the game refuses a save. The refusal is recorded; the serializer is tested offline.
- **Route B**, unless everything else is finished.
- **If time runs short**, batch 4 goes first, then batch 3. If batch 1 is incomplete, the recommendation is HOLD.

## Manual steps

Only with the owner's agreement: the installed game holds his playthrough. Each needs a backup of the saves folder and the private candidate, and records build, mods, mode
and the first difference.

1. **M1 · creation screen.** New game, class list: the Cavalier is last and has an icon. Halfling, Gendarme, Order of the Paw, then Sword, then Paw again: skills, mount and
   Challenge text follow each time, and no second pet is offered. Human: the Paw is greyed out with its reason. Hire a mercenary the same way.
2. **M2 · travel.** With a mounted Cavalier leave the capital, meet an encounter on the map, fight one round, return. One mount, still the pair, pools as before.
3. **M3 · older save.** A **copy** of a campaign from the released 0.2.22 with a mounted pair and no Cavalier. Load, compare pair, feats and action bar, save under a new name, load again.
   Never continue the original with the candidate.

## Decisions asked for

1. Route A with its launcher conditions, or route B at once.
2. `PUB` repeats the human Sword of Sprint 01 so that the matrix row is complete on one build. It costs no extra run.
3. `OWN` adds a `save` step to the plan engine, which today never writes. The alternative is a scenario of its own with more code and the same proof.
