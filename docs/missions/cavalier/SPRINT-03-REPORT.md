# Cavalier Sprint 03 · consolidated review packet after Pro's third review

Developer: Claude, under the owner's manual charter workflow (no controller profile; independent local review by separate reviewer agents). Written 18 December 2026. This replaces the report of `1d70ded2`; every earlier verdict is kept. The owner resumed guarded validation by sending Pro's continuation on 18 December. The class stays hidden. Nothing is merged into main, released, versioned or installed, and Sprint 04 has not started. Both drafts stay open.

**Recommendation: integrate #99, then #100, once Pro has reviewed this packet.** R3.1 to R3.4 are corrected and reviewers accepted the product changes. Each scenario has a passing native run with exact restoration, but not on one build: share passed only on the earlier `bb58d58e`, combat on `afcfd8c6`, life, swift and aura on `39f73a46`, party and charge on `d4e19e20`. #99's source `24d28dea` has never run in the game by itself, only inside the combined packages. What stays open is listed in section 5; the class is hidden.

## 1 · Exact identities

| Item | Identity |
| --- | --- |
| Main | `7ae2de1ed2be9b9c4aaf2281677909ffc67f009e`, unchanged |
| 03A draft [#99](https://github.com/howardreith/KingmakerMountedCombat/pull/99) | Tested source `24d28deaa0380904838dc02a5b04577bf7350fe4`; records commit `fbea54e378e8ad2359d7b4e1859e96f11c91b5c6` |
| 03B draft [#100](https://github.com/howardreith/KingmakerMountedCombat/pull/100), also the combined source | Tested source `d4e19e205b0da6b64221b7a5ea9dd4b18ad4cfc9` (contains 03A `24d28dea`); records commits follow it |

| Package (diagnostic, combined) | ZIP SHA-256 | DLL SHA-256 | Candidate |
| --- | --- | --- | --- |
| `afcfd8c6` | `82e7af39c3977af9c2a3c75bd700c2ae9f4b5a00b55559d902cb93763fd72cd5` | `f554fa30a0d6418edc70d45149563373feadccd03e425555c91d6c71934e31a3` | row 40, 29/29 |
| `39f73a46` | `b3600e80df3a066decb0164642a1190f4e1583ad288f2465a1d29535783ef6b6` | `59e16dd9d0a796a6e5941346ea8cf0f06c5fe324506d457333cdd1fd2116a5ac` | row 46, 29/29 |
| `d4e19e20` | `e701f620cb900ed66c41fd19b801f3b4b93c0f1295850571e2f39bab3e80962d` | `257f66bf2dfe060e67f1cf5010e27eca40ec758450103178048fcdff2e0b680f` | row 57, 29/29 |

Why three packages: live failures required fixes. Product code changed once between them, `afcfd8c6` to `39f73a46`, and only in the Banner's icon and the visibility of its aura buff (`CavalierBanner.cs`). `39f73a46` to `d4e19e20` changes only the Banner charge scenario, its reader and that reader's test. No passed route is affected by a later change, so no pass was repeated or relabelled; the `d4e19e20` readers also accept the earlier passing records of combat-01, life-02, swift-02 and aura-01.

## 2 · The third review's findings

| Finding | Reproduced | Corrected |
| --- | --- | --- |
| **R3.1** a temporary master grant becomes a lasting pet feat | 8 model checks fail on `a3c0c990` (`r31-before-fix.log`): Pro's cases in both grant orders, plus a second route through item and buff grants (`AddFacts`) | This mod's own grant now needs a feat the master holds lastingly, read from the native saved `Feature.Source`. Native activations, paid relays, pet-owned feats and overlapping shares are unchanged. Proved in the model and through the compiled adapter. Review: ACCEPT WITH FINDINGS, closed. **Offline evidence only** |
| **R3.2** a dismissed source's ended Banner still gives bonuses | 6 compiled checks fail on `1d70ded2` (`r32-before-fix.log`) | The effect counts only while its own source area is live. Review: product accepted, reader REJECT (no genuine run could pass: the native unit list skips dismissed units), corrected; re-review of the corrected readers: ACCEPT WITH FINDINGS, 93 of 93 altered copies of real records refused, 5 of 5 originals accepted. **Shown natively** in `aura-01`: the returned Horse carried the leftover effect at 23.8 m and gained 0; back inside it gained fear +5, charm and compulsion +2 and charge +4, once; after one pause and unpause one effect per source remained; the second source's Banner was untouched |
| **R3.3** a share returns without a cast | Accepted by the old reader (`r33-r34-before-fix.log`) | Each new set must be a subset of the previous one, through the final state. The real-time route already refused it and gained a regression test. Review: ACCEPT WITH FINDINGS, closed |
| **R3.4** a skipped probe counted as proof | Same log | Each category is reported as measured or skipped with the blocking handler; persisted values are credited only when measured on both sides. In the live runs nothing was skipped: saves and charge are **credited** across both loads |

## 3 · Live runs

Each used a fresh isolated copy of the read-only foundation, or its producer's Manual, and followed a package-matched WhatIf.

| Run | Package | Row | Verdict | Evidence SHA-256 |
| --- | --- | --- | --- | --- |
| `tactician-life-01` | `afcfd8c6` | 42 | **FAIL**, 1 of 46 checks: the Banner effect had no icon | `2efe6e13d6ac12c6137d6d3b624b493a86cde70e79c0aa996a625af8f1fc0910` |
| `tactician-combat-01` | `afcfd8c6` | 44 | **PASS** | `de2b05e3e0bcff196b8154ea14ef8383218ed3d079235588e3f035e130560a76` |
| `tactician-life-02` | `39f73a46` | 48 | **PASS** | `e3ca8a442113bc9ac3a135b14f973a38a5e296554f9ce53a21792d940178e8f3` |
| `tactician-swift-02` | `39f73a46` | 50 | **PASS** | `c9f195b88ae9376a61c98886f13d5ad1dd0b7a10cfc190876a5c5caeb677e176` |
| `banner-aura-01` | `39f73a46` | 52 | **PASS** | `8d71e25c619c8aa7e7bac6a91a98b3bc198ed7152c7d220d5456964c50d5547d` |
| `banner-charge-01` | `39f73a46` | 54 | **FAIL**, scenario: the lab's command guard found a command queued on the ally after its charge and stopped the run (charge-02 showed that the foe stays its attack target) | `1bb40ddd09e15c853f3fd30bc40aa44e785be309b074fd15b0d8b17119ded080` |
| `party-save-01` | `39f73a46` | 56 | **FAIL**, settlement refused (below); its Manual is not used | `e3fa4f2ed04c928b6adebfeed2b8dc36f0162ce2b0e1fdcc58f2fb0940deab24` |
| `party-save-02` | `d4e19e20` | 59 | **PASS** | `8c804eeaad5f992d9c1d221b2033e7023a7317df7624ae9fa364df13a028e06a` |
| `party-cold-02` (real time, from save-02) | `d4e19e20` | 61 | **PASS** | `5d9a0da43470340f2cfce6b092360d33aed7c55b6792a4a6907a342fe5cf8127` |
| `party-cold-04` (turn-based, from save-02) | `d4e19e20` | 63 | **PASS** | `c4a1e35332b6e2a3fecfc52ff0ec4756643cedc15570e073ee06b2036e0cf0d9` |
| `banner-charge-02` | `d4e19e20` | 65 | **PASS** | `cc466e23b4d1ac8d61ae79783054240257ddaed265186dcea90ed6693b283174` |

- **Earlier source, not repeated:** `tactician-share-04` PASS (`bb58d58e`, row 28) and `tactician-swift-01` PASS (row 30); share-01 to 03 FAIL. Their verdicts are unchanged.
- **Departure from the plan.** The continuation named cold-01 and cold-03. They may read only save-01, which failed, so the pairs of save-02 were used instead. Cold-01 and cold-03 were not run.
- **The icon was a product defect.** The Cavalier borrowed the Fighter class's icon, and no class of 2.1.7b has one. The Banner now shows the native Aura of Courage icon, read from the game. Its aura's own buff is hidden as the native one is, so a source shows one icon. The records confirm the member effect's icon, name and visibility on every beneficiary. That the aura's own buff is hidden is shown offline only, and nobody has yet judged the picture by eye.
- **Attempts.** None remain for share, life, swift, charge and party save. Cold-01 and cold-03 are unused but unusable, because save-01 failed. Combat and aura have one each.

## 4 · Restoration

Ten of the eleven runs restored Mods, saves, profile and settings exactly by themselves. `party-save-01` restored Mods and saves, then stopped: a Remote Desktop connection at 17:31:41 UTC, during the run, coincided with Unity also storing "Use Native" 1 to 0, which the launcher does not admit. The lock was kept and launches stopped. The owner authorised one recovery in this session; it followed the Sprint 02 Save-03 precedent, was bound to this run (local-only `d8b683ff03c9957e7b73d76275d4e02b14e8b0cd`, 104 isolated cases) and was independently accepted before it ran, 17:54:04 to 17:55:24 UTC (authorisation, review and test count per the session notes; stage logs and originals in `analysis-cache/cavalier-sprint03-20261217/save01-restoration`). A separate read found 0 of 66 settings different, the original `Params.xml`, 1,057 Mods files, 95 saves and 316 profile entries unchanged, and no lock. Receipt `46703c3a9323d41e93f3e2509d61f05b31823a1319cb7fd5796f8e23e4153d16`.

## 5 · Coverage by contract

| ID | Native | Offline only | Open |
| --- | --- | --- | --- |
| C03A-1 | Picks at 1, 9 and 17; standard form through 8, swift from 9; retraining a trained owner during a share (life-02) | Uniqueness, backtracking, level loss; the product's retraining isolation (a unit that holds only a temporary feat) | What an older hidden checkpoint gains at 9 and 17 |
| C03A-2 | Pool, spending, durations at 1 and 20, range; refused cast on an empty pool (share-04 only, not repeated); standard and swift costs; both orders with Challenge in turn-based combat and the refused second swift action (combat-01, swift-02) | Every level's table; see and hear refusals; durations at 9 and 17 | Contention with Challenge in real time |
| C03A-3 | Two sources, hand-over and expiry; a real teamwork effect; recipient's final death; a level-up during a share (life-02); save and fresh loads in real time and turn-based (save-02, cold-02, cold-04) | Transactional recast; F1 and R3.1 companion rules | Dispel: neither effect is from a spell, so targeted Dispel Magic cannot select it |
| C03B-1 | Will saves by descriptor for level 5 and 20 sources, triggered by lab probes through the native rules, not by real spells (aura-01, party runs) | Every level | - |
| C03B-2 | Inside, on and outside the edge; two sources; sleep and blindness (conditions injected by the lab); whole-area census; dismount (aura-01, charge-02) | Invisibility; area exit; a source unconscious but not dead | Remount with a live Banner |
| C03B-3 | Mounted charge and an ordinary ally's charge in real time, +1 each (charge-02); source death, dismissal, rejoin and native cleanup (aura-01); retraining (life-02); reload (cold-02, cold-04) | - | Either charge under a Banner in turn-based combat. A cancelled charge: the stock charge has no legal interruption, and the mod's stopped paired charge runs at level 3, below the Banner |

## 6 · Limits and decisions

1. **R3.1, bounded.** If a companion source turns on while the master holds only a temporary grant and the pet is shared, the pet gets nothing when its share ends and waits for the next native activation. The same wait applies to a lasting feat added outside level-up by a cheat or another mod.
2. **Accepted by Pro and unchanged:** other classes' paid sharing, ground-targeted dispel, no ground ring.
3. **Empty icons elsewhere (new, needs a decision before any class offer).** The Challenge ability, its mark and the Tactician's two parent abilities take the same empty Fighter icon. Not changed: outside this assignment.
4. **Remote Desktop during a live run** can still fail its settlement, as it did once in Sprint 02 and once here. The launcher's rule was not widened; whether to admit this exact change is the owner's decision.
5. Two tests outside the Candidate fail on main as well: `Test-WorkingLoadObservation.ps1` and `Test-ParentHandoffIdleParty.ps1`. Not caused by this sprint and not repaired.
6. **Four low reader findings, recorded and not changed,** so the tested source stays frozen; the driver cannot write any of these records. After the pause a replaced Banner effect on a unit that had left is judged by area, not by instance; a save probe skipped for an unknown handler name passes uncredited; the stopped order's `after.last` is enforced by the driver only; the end-state census compares effect instances, not caster and area.

## 7 · Validation and spend

| Candidate | Result | Ledger | DLL |
| --- | --- | --- | --- |
| 03A `24d28dea` | 26/26 in 7.09 minutes, log SHA-256 `137917072e1d1cf074fae71a668856dabf5aa9927e73b371109d66349288f5e0` | row 66 | `c036bcaf...88c3`, 10,415,104 bytes (70,656 below) |
| 03B and combined `d4e19e20` | 29/29 in 13.71 minutes, log SHA-256 `e8616037f66144b47cbbcedf75d476ff74f93400e4926c8721af145607529108` | row 57 | `257f66bf...680f`, 10,468,352 bytes (**17,408 below 10 MiB**) |

Ledger `cavalier-sprint03-20261217`: **313.6 of 420 minutes**; two old entries interrupted and reconciled. Deadline 19 December 2026 05:25:25 UTC; packet completed 19:10 UTC on 18 December.

Records: [03A](SPRINT-03A-TACTICIAN.md), [03B](SPRINT-03B-BANNER.md).
