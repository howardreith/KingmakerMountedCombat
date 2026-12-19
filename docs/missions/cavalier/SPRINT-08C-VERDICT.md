# Sprint 08C · Verdict on the Cavalier

**State: HOLD. This is a skeleton.** It holds what is known on 19 December 2026 (UTC). Every "TO FILL IN" waits for the frozen candidate. No case of
the matrix has run on a candidate with all orders and the public offer, because that candidate does not exist yet. Nothing below is a pass.

The ledger [SPRINT-08C-LEDGER.json](SPRINT-08C-LEDGER.json) carries the claims and the hashes, and `scripts/Test-CavalierVerdict.ps1` decides what they are
worth. If this text and the ledger differ, the ledger counts. Human acceptance and publication are the owner's decisions, whatever the ledger says.

## 1 · The candidate

| Item | Value |
| --- | --- |
| Reviewed source (commit) | TO FILL IN |
| Candidate commit: the reviewed source plus the public switch, one line | TO FILL IN |
| Source tree | TO FILL IN |
| DLL SHA-256, MVID, size | TO FILL IN. The limit is 10,485,760 bytes |
| Package SHA-256, manifest SHA-256 | TO FILL IN |
| Version label | TO FILL IN. The last release is 0.2.22 |
| Candidate gate: steps, minutes, log SHA-256 | TO FILL IN |
| Combined-tree check in a clean checkout | TO FILL IN |
| Plan list and reader version | The ones in the candidate's own source; plan list SHA-256 TO FILL IN |
| Game, mod manager | Earlier runs used Kingmaker 2.1.7b and Unity Mod Manager 0.33.0; the candidate's TO FILL IN |

## 2 · How the verdict is made

- The contract in `scripts/cavalier/CavalierVerdict.ps1` splits Q01 to Q12 into 88 points and adds C12, the twelve pairs of path and order. Each point names
  its path, order and mode, and the plans, scenarios or play steps that can show it. 28 of the 100 points are negative controls.
- A case is PASS, FAIL, BLOCKED or NOT RUN. The last attempt on the candidate decides. Every earlier attempt stays listed with its cause.
- A pass counts only with the candidate's commit, DLL and package, the plan text of its own source, every file of the evidence folder by hash, and a
  complete restoration receipt. Runs of other builds stand under "earlier" and count for nothing.
- A row is PASS when all its points are. "CONSIDER FOR RELEASE" needs all rows, all reviews, the gate, no open blocking issue, no pending restoration and no
  unlisted run. Anything else is HOLD, and the validator prints each gap with its next step.

```powershell
.\scripts\Test-CavalierVerdict.ps1                                    # the gate
.\scripts\Test-CavalierVerdict.ps1 -DescribeRun cav08-public-create-01   # one run's entry for the ledger, with its hashes
.\scripts\Test-CavalierVerdict.ps1 -Ledger docs\missions\cavalier\SPRINT-08C-LEDGER.json
```

## 3 · Coverage

Status on the candidate: **nothing has run.** "Can be shown by" names what exists or is planned; a plan in brackets is not written.

| Row | Status | Can be shown by | Nothing written can show yet |
| --- | --- | --- | --- |
| Q01 creation | NOT RUN | `cavalier-public-create`, `cavalier-isolated-paladin`, step M1 | - |
| Q02 companion | NOT RUN | `cavalier-isolated-paladin`, `cavalier-public-cold`, step M2 | a companion class after Cavalier; a level 20 pair after a cold load |
| Q03 marks | NOT RUN | (`marks-l12`) | - |
| Q04 charge | NOT RUN | `mighty-l11`, (`charge-tb`), four charge scenarios of Sprint 02 | - |
| Q05 capstones | NOT RUN | `supreme-l20`, `sword-l20`, `gendarme-l20`, (`charge-tb`) | a Gendarme of the Sword |
| Q06 Lion, shares | NOT RUN | `lion-call`, `lion-shield`, `cavalier-tactician-life`, `gendarme-l20` | a Gendarme using the Lion's abilities; the 60 foot edge |
| Q07 Cockatrice | NOT RUN | `cockatrice-l8`, `cockatrice-l15` | a Gendarme; Outflank or Seize the Moment beside Steal Glory |
| Q08 Shroud | NOT RUN | `shroud-l15` | turn-based combat |
| Q09 Paw | NOT RUN | `paw-l15`, `paw-turns`, `paw-base` | - |
| Q10 Flame | NOT RUN | `flame-l5`, `flame-l15`, `flame-turns`, `flame-blaze` | a Gendarme; an obstructed charge |
| Q11 saves, removal | NOT RUN | `cavalier-public-pre`, `cavalier-removal`, `cavalier-removal-absent`, step M3 | a save with the orders' own state, and its two cold loads |
| Q12 other mods | NOT RUN | `cavalier-public-base` | each partner alone; load orders; controls without a Cavalier |

### By order, path and mode

| Order | Base, real time | Base, turn-based | Gendarme, real time | Gendarme, turn-based |
| --- | --- | --- | --- | --- |
| Sword | `mighty-l11`, `supreme-l20`, `sword-l20` | (`charge-tb`) | none | none |
| Lion | `lion-call`, `lion-shield` | `lion-call` | `gendarme-l20`, the charge only | none |
| Cockatrice | `cockatrice-l8`, `cockatrice-l15` | `cockatrice-l15` | none | none |
| Shroud | `shroud-l15` | none | `shroud-l15` | none |
| Paw | `paw-base` | `paw-turns` | `paw-l15` | none |
| Flame | `flame-l5`, `flame-l15`, `flame-blaze` | `flame-turns` | none | none |

The contract does not ask for a Gendarme in turn-based combat: the charter wants each order on both paths and the high-risk behavior in both modes, not every
combination. The planned `ROSTER` case would play the missing pairs at level 2 only. The level records (12 pairs, 20 levels, 240 records) are checked offline by
`Test-CavalierCatalog.ps1`, which the Candidate gate must have run on the candidate.

### Results on the candidate

| Case | Run | Result | Cause of a failure | Restored |
| --- | --- | --- | --- | --- |
| TO FILL IN | | | | |

## 4 · What ran before, on older builds

History only. None of it counts for the candidate; the matrix in [SPRINT-08B-DESIGN.md](SPRINT-08B-DESIGN.md) says for each row what has changed since.

- Sprints 01 to 03 have passing native runs for creation, the bond, Challenge, Cavalier's Charge, Tactician, Banner, and saves with cold loads, on 19 builds older
  than the orders, the Gendarme and the public offer.
- Sprint 04, build `b6febe99`, DLL `1ba40463...`: `mighty-l11`, `supreme-l20` and `gendarme-l20` passed with exact restoration. The first attempts of the first two, on
  `eaef83a5`, failed through a fault of the lab's trace. All five runs are in the ledger under "earlier".
- Sprints 05 to 07: TO FILL IN.

## 5 · Regression

| Check | Result |
| --- | --- |
| Candidate gate on the candidate, with every Cavalier gate and `Test-PersistenceContracts.ps1` | TO FILL IN |
| Ordinary mounted and unmounted controls on the candidate in the game | TO FILL IN (Q12) |
| Older checks that fail, and fail on main `607afd67` too | `chunk7/Test-Chunk7SaveBoundaryAdapter.ps1`, `Test-MountedAlpha2AttackPathHarness.ps1`, `Test-MarkerOwnershipContracts.ps1`. Two more (`chunk7/Test-Chunk7ReplaySubscriberContract.ps1`, `Test-MountedAttackStallRepair.ps1`) were repaired on the Sprint 05 branch. State on the candidate: TO FILL IN |

## 6 · Reviews

Each child was judged by an independent reviewer: Pro or Codex in Sprints 01 to 03, Codex since. "Accepted" means accepted for integration with the class hidden.

| Child | Reviewed commit | Rounds | State |
| --- | --- | --- | --- |
| 01A class and orders | `0db3c378` | 18, Codex | accepted, merged (#91) |
| 01B mount bond | `77cd7005` | 29, Codex; later owner and Pro reviews | accepted, merged (#92) |
| 02A Challenge | `92003b1a` | Pro, not numbered | accepted, merged (#96) |
| 02B Cavalier's Charge | `c38e9a1e` | Pro, not numbered | accepted, merged (#98) |
| 03A Tactician | `24d28dea` | 3, Pro | accepted, merged (#99) |
| 03B Banner | `d4e19e20` | 3, Pro | accepted, merged (#100) |
| 04A, 04B, 04C charges and Gendarme | `c804fe20` | 6, Codex; rounds 2 to 6 together | accepted; drafts #101 to #103 open |
| 05A Sword | `fbaefa26` | 3, Codex | accepted with one finding in a test, corrected in `e504d4a5` |
| 05B Lion | `2aa2c2c1` | 5, Codex | accepted |
| 05C Cockatrice | `ec5042c5` | 4, Codex | accepted |
| 06A Shroud | `61487c6d` | 2, Codex | accepted |
| 06B Paw | `2ceb2419` | 5, Codex | accepted |
| 07A, 07B Flame | `66c45d6b` | 5, Codex, together | accepted |
| 08A public offer | `38799969` | 4, Codex | accepted with two minor findings, corrected in `b71a20a4` |
| 08B scenarios | - | - | TO FILL IN |
| 08C this verdict | - | - | TO FILL IN, outside its own review |

Supporting work: plan engine and Sprint 04 plans, 8 rounds, accepted at `b6febe99`; Sprint 04 exit, 3 rounds, accepted at `9fa2532f` on the condition that its three
plans pass again on that exact build; smaller DLL (old lab code), 1 round, accepted with one minor finding; Sprint 05 plans, 2 rounds, changes required; Sprint 06 and 07
plans TO FILL IN.

## 7 · Known issues

| ID | Weight | Issue |
| --- | --- | --- |
| K01 | blocks the verdict | `sword-l20`, `lion-call` and `cockatrice-l8` had open review findings in round 2. A pass counts only after the corrected plans are accepted |
| K02 | blocks the verdict | The DLL with everything in it must stay below 10,485,760 bytes |
| K03 | known | `Test-MarkerOwnershipContracts.ps1` does not know two move commands of `MountedPairAttackCommand.NewApproachMove`; same on main |
| K04 | known | `Test-Harness.ps1` line 6534 pins a text that 04A changed. Corrected on `codex/kmc-cav-04-scenarios`; the candidate must contain that |
| K05 | known | Beside Call of the Wild an ally under Unbreakable Heart can still get the second die and the Charisma bonus of Lion's Call |
| K06 | known | A Paladin's Celestial Smite damage reaches attacks nested in the smiting attack. Older than the Cavalier, not corrected |
| K07 | known | A Remote Desktop connection during a lab run can stop its settlement; the lab then stays locked until a reviewed recovery |

## 8 · Limits a player can meet

Chosen adaptations are in [SPRINT-08A-PLAYER-NOTES.md](SPRINT-08A-PLAYER-NOTES.md). These are the limits the sprint records name besides them. All but those marked
"seen" rest on offline checks and native code.

- **Charges.** The attack bonus, the damage multipliers and Mighty Charge count for the first melee attack against the charge target only. Trip and bull rush are not tried
  on an immune target, and not if either side has left the strike's reach. A target immune to critical hits still takes the multiplied damage, but nothing critical (seen
  in Sprint 04).
- **Sword.** A weakened mount lowers the damage of Mounted Mastery. The +4 to confirm critical hits of Knight's Challenge adds to every other bonus to confirm.
- **Lion.** Lion's Call gives the second die only where failing that save could frighten the ally; where the game does not say so clearly it gives none. Shield of
  the Liege shows no icon on allies and does not appear on their character sheet, only in the attack log.
- **Cockatrice.** Anyone hostile to the mark who threatens it ends the bonus of the only threat, third parties included; only the mount he rides does not count.
  Steal Glory waits at most three seconds for a free moment and is then lost without cost. Automatic hits are not confirmed by Moment of Triumph.
- **Shroud.** In real time a queued order, hands changing weapons or a starting charge can hold an answer back for up to three seconds; then it is dropped without cost.
  A damage reduction pool is still used up by damage that ignores it, as in the native game.
- **Paw.** Canine Ferocity helps the dog's trip only; a ridden dog has no usable bull rush or overrun in turn-based combat. A ward answers only for characters whose
  reaction is turned on. In the floating text and the log's tooltip the reroll is shown less clearly than in the log line itself.
- **Flame.** Loading a save ends a running chain, and the spent daily use stays spent. An unused offer survives a load with the time it had left. Blaze of Glory keeps the
  range and pace of a mounted charge through difficult terrain; on foot the game still refuses to start a charge from such ground. With a Charisma modifier of 0 or 1 it
  is gone in turn-based combat before he can charge.
- **Tactician and Banner.** Targeted dispelling cannot remove either. A feat added by a cheat or another mod during a share can reach the companion later than usual.
- **Feats.** A character who takes the same Armor Focus choice at the same level of two classes sees the first pick in both class tabs. Both feats work.
- **Saves.** A running mark never survives a load. This has been so since Sprint 02 and was seen there.
- **The mod switched off or a patch lost.** If another mod or a game version changes what the class needs, the class is not offered and some abilities of existing
  Cavaliers may do nothing. The mod log names the cause.

Open for the owner, if he wants it otherwise: bull rush for the dog on the pair's turn (06B), starting a charge on foot from difficult terrain under Blaze of Glory (07B).

## 9 · What cannot be shown here

- **An older save with a mounted pair.** None is on this machine. It needs the owner's copy (step M3).
- **The screens as a person sees them** (step M1) and **a journey into an encounter** (step M2).
- **Saving in combat with a running mark**, where the game refuses a save. The refusal is kept; the written form is tested offline.
- **All load orders of all optional mods.**
- Further gaps found while running: TO FILL IN.

## 10 · Upgrade and going back

For the owner and for the release notes; details and messages are in [SPRINT-08A-PLAYER-NOTES.md](SPRINT-08A-PLAYER-NOTES.md). The steps are written from the product's
code and its offline checks. The refused and the accepted removal with a Cavalier have not run in the game.

1. **Before the upgrade** copy the whole `Saved Games` folder, keep the 0.2.22 package, and make a save named for "before Cavalier".
2. **Upgrade** by installing the new package over the old one. Saves without a Cavalier are meant to stay as they are; loading such a save on the candidate is TO FILL IN (Q11).
3. **Going back to 0.2.22**: load a save from before the first Cavalier level. No older version knows the class, and nobody promises that it loads a save with one.
4. **Removing the mod**: retrain every Cavalier and every owner of the mod's mounts and feats, let effects end, press Ctrl+Shift+F11 outside combat, and remove the mod only
   when the message says "Prepared" and names the save. Load that save and no other.
5. **If the class is missing after an upgrade**, do not save over anything. Read the reason in the mod log first.

## 11 · Sources and archives

| Item | Place |
| --- | --- |
| Source map: branch, reviewed commit, archive commit and pull request of each child of Sprints 04 to 08 | TO FILL IN |
| Packages and their manifests | `artifacts` of the lab; names TO FILL IN |
| Raw evidence and restoration receipts | `runtime-evidence` and `runtime-state/run-transactions` of the lab, bound by the ledger |
| Reviews | `analysis-cache/cavalier-weekend-20261218/reviews` of the lab |
| Draft release notes | [SPRINT-08A-PLAYER-NOTES.md](SPRINT-08A-PLAYER-NOTES.md) |
| Play sheet | [SPRINT-08C-PLAY-SHEET.md](SPRINT-08C-PLAY-SHEET.md) |
| Validation minutes | Sprint 04: 66.28 of 360 at its milestone. Later sprints TO FILL IN |
