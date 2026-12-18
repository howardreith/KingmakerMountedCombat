# Cavalier Sprint 03 · consolidated report for Pro's final review

Developer: Claude, taking over from Codex on 17 December 2026 under the owner's manual charter workflow (no controller profile; independent local review by separate reviewer agents). Report written 18 December 2026, 04:05 UTC. The class stays hidden. Nothing is merged, released, tagged, versioned or installed, and Sprint 04 has not started.

## 1 · Pull requests and exact identities

| Item | Identity |
| --- | --- |
| Phase 1: #96 merged into main | `3e97e24d608cc390d4b97338e7d8eaebfbf6bc57` (reconciliation `8fb5e8db`) |
| Phase 1: #98 merged into main | `7ae2de1ed2be9b9c4aaf2281677909ffc67f009e`, tree `41baff137dd30b7b6b46cf219f22026999033302` = the handoff's records-overlay tree; integrated Candidate 23/23 (Sprint 02 ledger row 337), DLL `fe2da726...` byte-identical to the rehearsal, package `2d5f8c6c...` |
| 03A draft | [#99](https://github.com/howardreith/KingmakerMountedCombat/pull/99) `codex/kmc-cav-03-tactician` -> main. **Frozen source H `c075b4435273894c14dca6ff09792e89add80ab9`**, records A `1663bf4fd0aaac13580818b83c93d0ed92bd3a47` |
| 03B draft | [#100](https://github.com/howardreith/KingmakerMountedCombat/pull/100) `codex/kmc-cav-03-banner` -> `codex/kmc-cav-03-tactician`. Merge base verified **== H**. Source `a2a8b2ae032158d3800b33595e52215661f03614` (records in the commit that adds this report) |
| Main | unchanged at `7ae2de1e`, so the 03B head is the combined rehearsal (main + 03A + 03B) |

## 2 · Validation and spend

- Ledger `cavalier-sprint03-20261217` (420 minutes): **178.62 spent, 241.38 remaining** at row 37. Two entries interrupted and reconciled (Candidates stopped because their worktree changed: `4221e51c`, `4700f71f`; both void).
- 03A freeze Candidate on H: **25/25**, 8.45 min, row 35, DLL `0be4e52a...`, 10,404,864 bytes.
- 03B / combined Candidate on `a2a8b2ae`: **28/28**, 10.58 min, row 37, log SHA-256 `03dde406a44ee426282be582ff3121ad23ee826141b80ac2f318eb605456d7d`, DLL `737fa62354d0ef3c7d778389332c3f3afdc19a6169071522d6c386f012789825`, **10,464,256 bytes, 21,504 below the 10 MiB limit**. Focused selections: every Sprint 03 reader and gate (Tactician, lifecycle, combat, Banner, party), record shapes, chassis, publication, isolated create, Challenge fixture, Challenge, Strike, charge ownership, persistence contracts, mounted ranged movement, six-pair archive, Display; Candidate built-ins.
- Elapsed: launched 17 December 17:25:25 UTC; deadline 19 December 05:25:25 UTC; about 10.7 of 36 hours used.
- No package, WhatIf or game run since the owner declined the Banner package step late on 17 December. Packages exist only for the 03A runs below.

## 3 · Native evidence (original verdicts kept)

| Row | Run | Candidate / package | Verdict and finding |
| --- | --- | --- | --- |
| 8 | `cav03-tactician-share-01` | `c0429bab`, ZIP `0f4bd7a4...` | FAIL stage 4: the lab hire authorization did not cover the Tactician scenarios (fixed). |
| 12 | `cav03-tactician-share-02` | `2627ad42`, ZIP `83d9ae80...` | FAIL stage 4: Volley Fire is not a teamwork feat in 2.1.7b (no groups, in no selection); the Tactician now offers the native eleven. |
| 20 | `cav03-tactician-share-03` | `7903b192`, ZIP `0bcd8ed7...` | FAIL at placement (no walkable point within 0.2 m); first native confirmation of private publication and real Tactician picks; placement now uses bands and a recorded layout. |
| 28 | `cav03-tactician-share-04` | `bb58d58e`, ZIP `ab8c008e...`, DLL `de9f5e32...` | **PASS**. Evidence SHA-256 `80617f91...` |
| 30 | `cav03-tactician-swift-01` | same package | **PASS**. Evidence SHA-256 `d005b7f8...` |

Every launch restored the Mods exactly and passed save protection; each used a fresh isolated copy of the read-only Sprint 02 foundation; no human or protected save was touched. Replays under the stronger R4 reader (reported separately, original verdicts unchanged): share-04 31/37 and swift-01 45/51, every failure "not recorded by this driver version". Run IDs share-01..04 and swift-01 are spent; a fresh run of the version-2 driver needs the declared remaining IDs (swift-02) or new declared IDs.

## 4 · Contract mapping

Status words: **Native** = observed in game; **Offline** = production code exercised by model/compiled-probe tests only; **Written** = guarded native scenario and reader written and reviewed, not run; **None** = no coverage.

| ID | Native | Offline | Written, not run | None / deferred |
| --- | --- | --- | --- | --- |
| C03A-1 | Picks at 1/9/17 through the real level-up; forms (standard through 8, swift from 9); visible and castable variants for earned picks | Uniqueness, preview rollback, level-up copy strip (native copies carry no buffs: found and fixed), respec isolation | Retraining (native direct respec into Fighter) during a share | Older checkpoint levelling to 9/17 |
| C03A-2 | Pool at L1/5/9/10/15/20; rest; refused cast with an empty pool; durations at L1 and L20; 30 ft by native footprint with LOS (inside, outside, out-of-range ally); delivery snapshot unaffected by movement; pause | Pool and duration tables at every level; see/hear refusals | Standard and swift debits on the acting command; swift contention with Challenge in both orders (turn-based) | Real-time contention |
| C03A-3 | Two sources of one feat; carried fact handed over at expiry; a trained recipient keeps its own feat; untrained recipient through both expiries | Transactional recast; clean native refusal skips that recipient; add-if-absent reconciliation; share persistence round trip with the native save settings and load order (and a load fix) | Real teamwork effect (Coordinated Defense CMD via native rule); recipient death; level-up during a share; save and cold reload with two sources (party pair) | Dispel |
| C03B-1 | - | Every level's fear, charge and charm/compulsion values; L4/L5 and L13/L14; one morale value per save; registration | Will saves through native rules for each descriptor context, L5 and L20 sources | - |
| C03B-2 | - | Membership conditions; non-stacking morale; blinded source gets nothing from its own Banner | Just inside / on / just outside 60 ft with native membership and LOS; two Banners; stronger leaving; blind member; sleeping source; re-entry; census of foreign effects | Dismount/remount with a live Banner; invisible source in game; the drawn ring (see risks) |
| C03B-3 | - | Charge scoping to the attack roll; AoO refusal | Real mounted Cavalier charge with Pounce follow-ups and an ordinary ally charge under one Banner, attributing stock, Cavalier and Banner terms; listener and modifier cleanup | Cancelled charge (native stock charge is uninterruptible while engaging); area exit, death, removal and respec with a live Banner |
| Combined | - | - | Party save (two Banner sources, permanent owner, untrained ally, pet, passive hostile, two Tactician shares, one guarded Manual) and cold reload in real time (cold-01/02) and turn-based (cold-03/04) | - |

Negatives recorded natively: an out-of-range ally refused; a recast with an empty pool refused natively; units outside the footprint refused; the older hidden checkpoint carries no Tactician tier and no migration chooses a feat for it.

## 5 · Corrections made after Pro's review

R1 (no minimum session age; stale preflight refreshed), R2 (Banner reader reads the writer's real field, proven on serialized production-writer output), R3 (transactional recast, native-refusal skip, reconciliation), R4 (readers prove each claim, record version 2, tick-clock bracket, pinned native feat GUIDs), R5 (edge observations, census, source blindness, real charge scenario), the lifecycle scenario reviewed (first REJECT) and corrected, the combat-action scenario, share persistence and a load fix, the native level-up copy strip, Sprint 02 strike rows attributing the Banner term (18 receipts replayed: 0 verdict differences), the party pair and its turn-based cold runs, two behaviour-neutral capacity reductions. Every change was independently reviewed; the review verdicts and their findings are in the sprint records.

## 6 · Package identities

Diagnostic packages exist only for the 03A runs (section 3, plus `c0429bab` ZIP `0f4bd7a4...`, `2627ad42` ZIP `83d9ae80...`, `ee6b72b9` ZIP `358797e0...`, `8b49836c` ZIP `332054fe...`). No package of H or of the 03B head has been built, by the owner's direction; the tested DLL identities above are the qualification inputs for the next package.

## 7 · Risks and gaps

- **Nothing corrected after share-04/swift-01 has run in game.** The lifecycle, combat, Banner (aura, charge) and party scenarios are written and reviewed but unrun; live runs may still find engine behaviour the readers fail closed on.
- **Capacity**: 21,504 bytes of headroom. Further live-run fixes or Sprint 04 will need another reviewed size reduction or an owner decision (asset recompression or moving lab code out of the shipping assembly).
- **No Banner ring** is drawn (no native 60-ft ring exists; the borrowed donor had none). Needs explicit owner/Pro acceptance against the charter's "visible" aura.
- Deferred: dismount with a live Banner, the cancelled charge under a Banner, dispel, real-time Challenge contention, older-checkpoint levelling.
- The Banner (in production since 03B) adds a morale term to Sprint 02 strike re-runs at L5+; the strike readers now attribute it, and old receipts read unchanged.
- Global Tactician patches (`FeatureCollection.AddFact`, `LevelUpController`, `LevelUpPlanUnitHolder.RequestPlan`, `RespecCompanion`) apply in every game even with the class hidden; they exit early without a graph or a share and are guarded, but no native run has exercised them outside the lab.

## 8 · Restoration and machine settlement

All five live launches restored the installed Mods, settings, caches and profile exactly and passed save protection; the WhatIf runs mutated nothing. No Kingmaker process of this sprint is running. Lane coordination: windows were given to the Tabletop Rules publisher (released) and the Black Tentacles session (loader-compat; its release had not been reported when this was written).

## 9 · Integration recommendation

**Do not integrate yet.** Both drafts are ready for Pro's review as engineering, but neither child has native qualification of its corrected source. Recommended next step, if the owner resumes guarded live runs: package H and the 03B head from their alias worktrees, then run in declared batches the lifecycle (`cav03-tactician-life-01`), combat (`cav03-tactician-combat-01`), a version-2 replay of swift (`cav03-tactician-swift-02`), Banner aura (`cav03-banner-aura-01`), Banner charge (`cav03-banner-charge-01`), and the party pair (`cav03-party-save-01` then `cav03-party-cold-01` and `-03`), each with its second declared attempt in reserve; then decide 03A integration, then 03B.
