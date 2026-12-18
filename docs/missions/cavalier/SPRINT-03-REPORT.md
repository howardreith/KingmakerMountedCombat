# Cavalier Sprint 03 · consolidated report after Pro's second review

Developer: Claude, under the owner's manual charter workflow (no controller profile; independent local review by separate reviewer agents). Written 18 December 2026. This replaces the report of `bbf0303d`; its native verdicts are unchanged. The class stays hidden. Nothing is merged into main, released, tagged, versioned or installed, and Sprint 04 has not started.

**Recommendation: do not integrate yet.** Every finding of the second review is corrected offline and independently accepted, but no corrected source has run in the game. The next decision is the owner's: whether to resume guarded live runs.

## 1 · Exact identities

| Item | Identity |
| --- | --- |
| Phase 1 (done earlier) | #96 merged `3e97e24d608cc390d4b97338e7d8eaebfbf6bc57`; #98 merged `7ae2de1ed2be9b9c4aaf2281677909ffc67f009e`; main is unchanged there |
| 03A draft | [#99](https://github.com/howardreith/KingmakerMountedCombat/pull/99) -> main. **Frozen source H `c9a78484a26585ffabcc59a6a8d497208aae2fff`**, records `a3c0c9900bd1fdc2e38b2a0369b33f60d145d5fb` |
| 03B draft | [#100](https://github.com/howardreith/KingmakerMountedCombat/pull/100) -> `codex/kmc-cav-03-tactician`. **Tested source `68cd5e9b7815a0d521ed8110ff29e3cf525604fb`**. Merge base = the 03A records commit, which differs from H only in records |
| Combined rehearsal | main has not moved, so the 03B source is main + 03A + 03B |

## 2 · Findings: before and after

| Finding | Reproduced before the fix | After |
| --- | --- | --- |
| **F1** pet keeps a temporary feat | Pro's case and nine variants failed on the old logic (log `f1-regression-before-fix.log`). Two more routes were found: the native component's own `OnTurnOn` after a load or area change, and the level-up preview copy, whose pet is the real pet. In the compiled probe the genuine native method copied the feat from the master and from the preview copy (1, 1) | All pass; under the production patch (0, 0), and an independent master is unchanged (1, 1). Both expiry orders, one tick, recast, reload, trained master, trained pet, second share, deferred source. Review: REJECT (preview route, a false survey claim), then ACCEPT |
| **F2** combat rejects its own command | The compiled lease on genuine units: all five commands failed while pending (11 pass, 6 fail) | 34/0: each declared command survives pending frames; undeclared members, queued, second and over-count commands refused; existing callers' bound unchanged; AI flags restored; the main character outside both footprints at every command. The review also found the reader demanded "not acted" for a refused turn-based command, while the engine marks it acted: every genuine run would have failed. Corrected from the native path |
| **F3** level-20 hire repeats a feat | A kept pin is refused at level 9 through the builder's real selection code (retained negative) | The level-1 pick is consumed once; same first feat on both hires, three different feats at 1, 9 and 17; required in the saved evidence too |
| **F4** party reader | The `bbf0303d` reader, kept as a fixture, accepts an early expiry, two free casts, out-of-combat turns and a one-pick level-20 hire | All refused by the launcher's postprocessor and the standalone reader alike, on records from the compiled cast, unit, share and transition writers (Banner, turn and checkpoint records remain synthetic). Review: REJECT (the hostile would have started combat by itself and blocked the save; three more gaps), then ACCEPT; the last gap closed in `b4feb8eb` |
| **F5** Banner credited for an earlier attack | The `bbf0303d` reader, kept as a fixture, accepts a roll at frame 3031 for a click at 4000 with no act | Stock Charge, the intended foe, one act, positive travel, act and roll inside click to terminal, the same charge buff through expiry; no hit required. Review: REJECT (the source's death was not final under Death's Door), then ACCEPT |
| **F6** producer and clock | The identity check excluded the party runs; the first cold sample was assumed never later than the producer's callback | Package, MVID, source, DLL, Manual, transaction and settlement checked for all four cold runs before staging, under the lock and in the final reader; 19 mismatches refused, including one that appears after a valid first read. The clock is anchored to the save header's game time |

**Could a genuine run pass?** Reviewers kept finding checks that the engine could never satisfy, hidden because the synthetic data repeated the mistake. Each unrun scenario was therefore audited against the decompiled game, the installed mods and the real receipts. Corrections from those audits: the native final kill instead of a death that Death's Door undoes in the same tick (lifecycle horse, Banner source); a command-defence total that the installed ProperFlanking2 mod would have altered with cover; the hostile held by the game's own peaceful guard until turn-based mode is on. A replay on the hub's shipped navigation graphs reproduces the recorded positions to 5 micrometres and fits the lifecycle, combat and party layouts from 82 of 82 starts; the Banner layout fits from 40 of 40.

## 3 · Validation and spend

| Candidate | Result | Ledger | DLL |
| --- | --- | --- | --- |
| 03A H `c9a78484` | 26/26 in 8.5 minutes, log SHA-256 `d88f3870d8c5c698b17b7b20795fa89339b796161c48c51ba93e4fbac2fcf73d` | row 38 | `9a419fe9...1a4f`, 10,415,104 bytes (70,656 below 10 MiB) |
| 03B and combined `68cd5e9b` | 29/29 in 12.45 minutes, log SHA-256 `09420c4d54209efdb54b0dc7e57e9ef1edbfe3ff973a223f4c92f1ae208addc9` | row 39 | `0dc852ba...10df`, 10,463,232 bytes (**22,528 below 10 MiB**) |

Ledger `cavalier-sprint03-20261217`: **199.57 of 420 minutes**. Two earlier entries were interrupted and reconciled. Deadline 19 December 2026 05:25:25 UTC; report written at 07:10 UTC on 18 December.

**Size.** Merging both corrected children left only 5,632 bytes. A second behaviour-neutral pass over diagnostics-only code (and one unreferenced private getter) freed 16,896 bytes (`5c59f130`, `7b317c43`, `7b1c64d1`); an independent line-by-line review found no behavioural difference. The limit, artwork and packaging are unchanged. Sprint 04 will need more room.

## 4 · Native evidence (original verdicts, unchanged)

No package, WhatIf or game run has been made since the owner paused them on 17 December. Every live run below used a fresh isolated copy of the read-only foundation, restored the installation exactly and passed save protection.

| Row | Run | Source | Verdict |
| --- | --- | --- | --- |
| 8 | share-01 | `c0429bab` | FAIL: no hire authorization for the scenario |
| 12 | share-02 | `2627ad42` | FAIL: Volley Fire is not a teamwork feat in 2.1.7b |
| 20 | share-03 | `7903b192` | FAIL: placement |
| 28 | share-04 | `bb58d58e` | **PASS** (evidence SHA-256 `80617f91...`) |
| 30 | swift-01 | `bb58d58e` | **PASS** (evidence SHA-256 `d005b7f8...`) |

Under the stronger reader those two receipts score 31/37 and 45/51. The six misses in each are observations their older driver never recorded; they remain outstanding on corrected code.

## 5 · Contract coverage

**Native** = observed in game on an earlier source. **Offline** = production code in the model or compiled probe only. **Written** = guarded scenario and reader reviewed, never run. **Open** = no coverage.

| ID | Native | Offline | Written, not run | Open or constrained |
| --- | --- | --- | --- | --- |
| C03A-1 | Picks at 1, 9, 17; standard form through 8, swift from 9 | Uniqueness, backtracking, level-up copies, level loss; retraining a unit that holds only a temporary feat (offline only, by design) | Retraining a trained owner during a share | What an older checkpoint receives at 9 and 17 |
| C03A-2 | Pool **maximum** at 1, 5, 9, 10, 15, 20; one rest filling it at 20; spending at 1 and 20; refused cast on an empty pool; durations at 1 and 20; range and movement after delivery | Every level's table; see and hear refusals; durations at 9 and 17 | Standard and swift debits; swift contention with Challenge in both orders, turn-based | Contention in real time |
| C03A-3 | Two sources of one feat; hand-over and expiry; a trained recipient keeps its feat | Transactional recast; reconciliation; F1; persistence round trip and load order | Real teamwork effect; recipient's final death; level-up during a share; save and two fresh loads | Dispel: neither effect comes from a spell, so targeted Dispel Magic cannot select it |
| C03B-1 | - | Every level; morale rule; registration | Will saves by descriptor with level 5 and 20 sources | - |
| C03B-2 | - | Membership, blindness, invisibility, area exit | Inside, on and outside the edge; two sources; sleep; blindness; census; **dismount** on the charge run | Remount with a live Banner |
| C03B-3 | - | Charge scoping | Real mounted charge and an ordinary ally's charge; **source death, dismissal and rejoin, retraining** | A cancelled charge: the stock charge cannot be interrupted natively, and the mod's stopped paired charge runs at level 3, below the Banner |
| Combined | - | Hostile guard, producer checks | Party save; cold in real time (01, 02) and turn-based (03, 04) | - |

## 6 · Limits that need acceptance by Pro and the owner

1. **Another class's own sharing.** A Monster Tactician, Tactical Leader or Vanguard who has a feat only through Tactician can still pass it on with their own native ability (`AddFactsFromCaster`). The game removes that copy when their effect ends. One chain can last longer: a Vanguard passes it to a Sacred Huntsmaster, whose pet then keeps it until the Huntsmaster's next save or level-up. The same happens natively with a genuine feat. It is left native because withholding it would make a paid ability do nothing.
2. **Dispel Magic aimed at the ground** can end the Banner's area until the aura restarts, exactly as it can Aura of Courage (a native defect against the spell's text).
3. **After a dismissed source rejoins,** its Horse can keep the bonus beyond 60 ft, with a duplicate icon, until the next unpause or closed full-screen window. Values never add.
4. **No ground ring,** accepted in principle by Pro. The readers require the effect's exact name and an icon; the check in play is outstanding.

## 7 · Risks

- The first live runs will still settle: levelling 6 to 20 with a live Banner, the Banner death, dismissal and rejoin sequence with every installed mod, the direct retraining call, the first real reload of a Banner area and of a carried feat, seconds per turn in the turn-based reload, and any overlap of the combat foe or main character with the Horses.
- Tactician patches that run in every game with the class hidden: `FeatureCollection.AddFact`, the `LevelUpController` steps, `LevelUpPlanUnitHolder.RequestPlan`, `RespecCompanion` and now `ShareFeaturesWithCompanion.OnTurnOn`. Each exits early without the class graph or a share, and faults are contained and reported.
- Installed mods other than those named above were not surveyed for grants of the eleven feats.
- Two tests outside the Candidate fail on main `7ae2de1e` as well: `Test-WorkingLoadObservation.ps1` (its connection scope no longer compiles) and `Test-ParentHandoffIdleParty.ps1`. Not caused by this sprint and not repaired.
- Recorded limit: an unobserved conscious ally roughly 17 to 27 m from the caster would fail the Banner census of a correct lifecycle or party run. Both live receipts recorded none on this foundation.

## 8 · If the owner resumes live runs

Package the exact tested sources, then use the existing guarded isolated routes. Order: `cav03-tactician-life-01`, `cav03-tactician-combat-01`, `cav03-tactician-swift-02`, `cav03-banner-aura-01`, `cav03-banner-charge-01`, then `cav03-party-save-01` with `cav03-party-cold-01` and `-03`.

- share-01 to 04 and swift-01 are spent. Only swift-02 remains for the swift replay. A version-2 share run would need a newly declared ID.
- cold-01 and cold-03 read save-01; cold-02 and cold-04 read save-02 and are **not** retries on save-01. Every cold run needs its producer's exact package.
- Each other scenario has one second declared attempt.
- No waiting period for logins, inactivity or session age applies.

## 9 · Restoration and the shared machine

Nothing of this sprint is installed or running. Windows on the shared machine were granted to the Tabletop Rules and Black Tentacles sessions and returned. Records: [03A](SPRINT-03A-TACTICIAN.md), [03B](SPRINT-03B-BANNER.md).
