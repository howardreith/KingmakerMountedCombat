# Sprint 04 · Native milestone and exit

19 December 2026. Owner's weekend assignment of 18 December: Claude develops, Codex reviews directly. The class stays hidden.

**The three Sprint 04 milestone plans have passed in the real game on one build, with exact restoration.** Source `b6febe99821c49188c86e33c4e39487bd2088577` (this records commit follows it): 04A `cc483789`, 04B `18099114`, 04C `c804fe20`, the native plan engine, and smaller embedded images.

| | |
| --- | --- |
| Candidate | 27 of 27 in 9.3 minutes, log SHA-256 `f5aee2ad49892e84...` |
| DLL | `1ba404638f3510d496cf1c992c98cdf8997af2f3d997d360b69b61ae34d821eb`, 10,300,416 bytes (185,344 below 10 MiB) |
| Diagnostic package | `c4b7c381e4294ff56503f9dc8f85ab41898cb431f017859048e0228dc21b661c` |
| Ledger | `cavalier-sprint04-20261218`, 66.28 of 360 minutes |

## Native runs

Batch `milestone04`, real time, isolated copy of the read-only foundation `cav02-foundation-horse-01`, the installed mod set. Dice of the strikes, confirmations, maneuvers, saves and durations are declared in the plans and marked in the record; the weapon's own damage dice are the game's.

| Run | Build | Final | Steps / events | Game result |
| --- | --- | --- | --- | --- |
| `cav04-plan-mighty-l11-01` | `eaef83a5` | **FAIL** | 56 / 445 | reader only, see below |
| `cav04-plan-supreme-l20-01` | `eaef83a5` | **FAIL** | 61 / 468 | reader only, see below |
| `cav04-plan-gendarme-l20-01` | `b6febe99` | **PASS** | 56 / 410 | `cbb21b3933025f93...` |
| `cav04-plan-mighty-l11-02` | `b6febe99` | **PASS** | 56 / 445 | `23eb8535840f1aeb...` |
| `cav04-plan-supreme-l20-02` | `b6febe99` | **PASS** | 61 / 468 | `cda2756998e04d1e...` |

Both failures had one cause in the lab's trace, not in the product: its object identities were the runtime's hash, which the game reused for two short-lived commands ("acted 2 times"). The engine now gives running numbers (`bb134a73`, `b6febe99`). Codex read both failed records independently and found all 23 of their cases supported. Their verdicts stay FAIL.

## What the game showed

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

Five older checks outside this sprint's selection fail, and fail the same way on main `607afd67` without any Sprint 04 code (run on 19 December): `chunk7/Test-Chunk7ReplaySubscriberContract.ps1`, `Test-MountedAttackStallRepair.ps1` (both repaired on the Sprint 05 branch), `chunk7/Test-Chunk7SaveBoundaryAdapter.ps1`, `Test-MountedAlpha2AttackPathHarness.ps1` and `Test-MarkerOwnershipContracts.ps1`.
