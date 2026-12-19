# Sprint 04 · Native milestone and exit

19 December 2026. Owner's weekend assignment of 18 December: Claude develops, Codex reviews directly. The class stays hidden.

**The three Sprint 04 milestone plans have passed in the real game on the exact candidate, with exact restoration.** Source `eec0e7ef9de7e407744134701c72d6948e785ba8` (this records commit follows it): 04A `cc483789`, 04B `18099114`, 04C `c804fe20`, the native plan engine, smaller embedded images, the rule that a patch only the Cavalier needs never stops the mod, and a stricter safety guard of the lab fixture.

| | |
| --- | --- |
| Candidate | 32 of 32 in 28.2 minutes (five long reader tests included), log SHA-256 `8a11e936a577498f...` |
| DLL | `bdab1a58eea1fc585a35284a50aa207a58adb16e1af3ee383cc6c0d4678d5ea6`, 10,306,560 bytes (179,200 below 10 MiB) |
| Diagnostic package | `1a5563eff8df2c8a8443eb01399faf293ca5895e38c1acc3fae900c6c0fe6ae2` |
| Ledger | `cavalier-sprint04-20261218`, 123.03 of 360 minutes |

## Native runs

Batches `milestone04` and, on the candidate, `milestone04b`; real time, isolated copy of the read-only foundation `cav02-foundation-horse-01`, the installed mod set. Dice of the strikes, confirmations, maneuvers, saves and durations are declared in the plans and marked in the record; the weapon's own damage dice are the game's.

| Run | Build | Final | Steps / events | Game result |
| --- | --- | --- | --- | --- |
| `cav04-plan-mighty-l11-01` | `eaef83a5` | **FAIL** | 56 / 445 | reader only, see below |
| `cav04-plan-supreme-l20-01` | `eaef83a5` | **FAIL** | 61 / 468 | reader only, see below |
| `cav04-plan-gendarme-l20-01` | `b6febe99` | **PASS** | 56 / 410 | `cbb21b3933025f93...` |
| `cav04-plan-mighty-l11-02` | `b6febe99` | **PASS** | 56 / 445 | `23eb8535840f1aeb...` |
| `cav04-plan-supreme-l20-02` | `b6febe99` | **PASS** | 61 / 468 | `cda2756998e04d1e...` |
| `cav04-plan-mighty-l11-03` | `eec0e7ef` | **PASS** | 56 / 445 | `c0da4c1b8fa742f4...` |
| `cav04-plan-supreme-l20-03` | `eec0e7ef` | **PASS** | 61 / 468 | `2787d87ae258645d...` |
| `cav04-plan-gendarme-l20-02` | `eec0e7ef` | **PASS** | 56 / 410 | `d591d60570604049...` |

Both failures had one cause in the lab's trace, not in the product: its object identities were the runtime's hash, which the game reused for two short-lived commands ("acted 2 times"). The engine now gives running numbers (`bb134a73`, `b6febe99`). Codex read both failed records independently and found all 23 of their cases supported. Their verdicts stay FAIL.

## What the game showed

The numbers in brackets are those of the runs on `b6febe99`; the candidate's runs passed the same checks with their own weapon dice.

Mounted on the Horse, with a flaming longsword, then a longspear. "Weapon" is the weapon's own dice and flat bonus; the fire die (3) and the sneak attack die (4) follow it unmultiplied on every strike.

| Strike at level 20 | Supreme Charge (base) | Transfixing Charge (Gendarme) |
| --- | --- | --- |
| Level 19, same charge | weapon x1 | weapon x1 |
| Hit | x2 (26) | x3 (36) |
| Confirmed critical | x3 (35), Will DC 30 | x4 (49) and one more 1d8 (5) |
| Unconfirmed threat | x2 | x3, no extra die |
| Critical-immune target, natural 20 | x2, no save | x3, no extra die |
| Longspear hit / critical | x3 (42) / x5 (75) | x4 (57) / x6 (85) and one more 1d8 (3) |
| Miss | nothing | nothing |
| Ordinary critical of the same rider | x2, native | x2, native |

- **Supreme Charge's critical:** a failed save stunned with a scheduled duration of the rolled 4 and 2 rounds (24 and 12 seconds), a passed one staggered for 1 round (6 seconds). At the end of the strike's step the condition was still active, alone, with the time left that its schedule gives (23.5, 11.4 and 5.5 seconds). Its natural end was not observed. Only a confirmed critical asked for a save.
- **Gendarme:** no Supreme Charge, no Tactician feature, ability or resource at 19 and 20. The native level-ups offered the eight fighter feat selections; the lab's builder filled the later ones with Armor Focus after its three options were used up, so the run does not show eight resolved feats.
- **Mighty Charge:** the longsword threatens on 19 at level 10, on 17 for the charge strike at 11, and on 19 for the ordinary strike of the same rider. Off, a miss and an immune target roll no maneuver. Trip knocked the target down once (natural 20) and left the strike intact when it failed (natural 1). Bull Rush pushed the target; rider and horse stayed where the charge left them and got no action back. The two preferences exclude each other, and each was on and running at its strike.

## What remains open

Unobserved in the game, as the child records say: saving and loading the maneuver preference, weapon and mode changes, retraining between the two paths, the Gendarme's eight picks on the real screens, an ordinary paid Trip or Bull Rush beside the feature, the stun's natural end, a strike that also ends a Challenge, and turn-based charges. They belong to the Sprint 08 matrix (Q01, Q04, Q05, Q11).

## Reviews

Codex, read only, fresh snapshot each round: source (04A to 04C) accepted in round 6 (`charges-codex-r06`); engine and plans accepted in round 8 (`engine-codex-r08`). Briefs, reviews and event streams are kept outside the repository in `analysis-cache/cavalier-weekend-20261218/reviews/`.

The exit was reviewed in five rounds (`exit04-codex-r01` to `r05`). Round 1 found that a patch only the Cavalier needs could stop the whole mod; round 4 that an interrupted lab run could let the game go on behind an unexpected dialog. Both are corrected, and round 5 accepted `eec0e7ef` for the merge after these runs. Between `9fa2532f` (accepted in round 3) and `eec0e7ef` only lab, test and document files differ.

One WhatIf of 19 December (05:47 UTC) failed on purity because another gate wrote its own ledger at the same time; it is kept as a failed entry, and the WhatIf was repeated alone.

Five older checks outside this sprint's selection fail the same way on main `607afd67` without any Sprint 04 code: `chunk7/Test-Chunk7ReplaySubscriberContract.ps1` and `Test-MountedAttackStallRepair.ps1` (repaired with Sprint 05), `chunk7/Test-Chunk7SaveBoundaryAdapter.ps1`, `Test-MountedAlpha2AttackPathHarness.ps1` and `Test-MarkerOwnershipContracts.ps1` (the tests were out of date, the product is right; repaired on `codex/kmc-cav-07-gates`).
