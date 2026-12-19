# Sprint 08C · Verdict on the Cavalier

**State: HOLD. This is a skeleton.** It holds what is known on 19 December 2026 (UTC). Every "TO FILL IN" waits for the frozen candidate. No case of
the matrix has run on a candidate with all orders and the public offer, because that candidate does not exist yet. Nothing below is a pass.

| Document | What it holds |
| --- | --- |
| [SPRINT-08C-MATRIX.md](SPRINT-08C-MATRIX.md) | What must have been seen: 149 points of the charter's matrix, what shows each, and which records a run must leave |
| [SPRINT-08C-LEDGER.json](SPRINT-08C-LEDGER.json) | What has been seen: every case with its runs and hashes, the older runs, the reviews and the open issues |
| [SPRINT-08C-PLAY-SHEET.md](SPRINT-08C-PLAY-SHEET.md) | What only a person can see |
| This page | Where things stand, and what a player has to know |

If the texts differ, the ledger counts.

**Nothing here recommends a release.** The best state these documents can reach is that the evidence is whole and fits together. Whether the Cavalier is good enough is decided by the independent review
of the frozen evidence and by the owner.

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

## 2 · How the evidence is judged

These rules hold for whoever judges it. A reviewer can follow them with the matrix, the ledger and the lab alone. Where the source tree also has `scripts/Test-CavalierVerdict.ps1`, that program
asks the same questions; its own page says how.

- **A point is shown by named assertions, never by a run's PASS.** The matrix names for each point the plan or scenario and the assertions of that run's reader. The readers are the candidate's own,
  asked again about the recorded evidence. Where several runs can show a point, any one will do.
- **The last word about a run is its closed entry in the workflow budget**, not a result file written before it. The last attempt on the candidate decides, and every earlier one stays listed with its
  cause. Every launch since the package was built is listed once.
- **The lab is read from both sides.** Every launch is listed, and every file, receipt and folder in the lab belongs to one listed run, or shows that it is of another build or older than the package.
- **A record counts for what it says, not for being there.** It is of this very run (run ID, transaction, process, or its hash in another record), and it says of itself that it ended well. The
  matrix lists all records of a run with both. What a record leaves out is never read in the run's favor.
- **Every launch is settled**: Mods, saves and profile put back, or recovered from that run's own snapshot, whatever its result was. A launch that failed under its lock before its transactions has no
  receipt to show that nothing was touched; it stays open until a new package or a reviewed ruling. A run of an older package with the same DLL is history: settled like any other, and it earns
  nothing.
- **The candidate** is the reviewed source with one line changed, and every run must have staged the package built from it. Each child of the program needs a preserved acceptance, and so does the combined
  source under the switch. A blocking issue closes only by the condition the ledger or the matrix sets for it.
- **States.** A case is PASS, FAIL, BLOCKED or NOT RUN. A row is PASS when all its points are. Anything open is HOLD.
- **What a person plays** counts only inside a guarded session that keeps his own saves out of reach. There is none, so steps M1 to M3 are blocked
  ([SPRINT-08C-PLAY-SHEET.md](SPRINT-08C-PLAY-SHEET.md), "What is missing").
- **What this protects against:** stale, foreign, incomplete, lost or contradictory evidence, and mistakes in the ledger. It does not claim to find out somebody who deliberately forges several
  records of this lab and their hashes so that they agree; the records are not signed.

### Disputed readings, as the second review settled them

- **Q01, the combat pick** is looked at in the play sheet; no point waits for it.
- **Q04.** The charter names no mode for the opportunity attack on the charge. It is asked for in real time, where the plan can play it. This reading is newer than the second review.
- **Q05.** A Gendarme of the Sword must show an unconfirmed threat and a strike with precision and energy damage himself. The rest of the Gendarme's packets may come from any order, because the capstone is the same in each.
  One capstone charge is asked for in turn-based combat.
- **Q07.** One reaction is asked for in turn-based combat, Moment of Triumph is not. "Critical loop" has two points: his own critical hit on such an attack, and another Cockatrice's answer to it. Immunity has
  two as well: to opportunity attacks, and to critical hits under Moment of Triumph.
- **Q08.** Attack bonus, deflection and damage are asked of the Gendarme, the reaction of the base path in both modes.
- **Q10.** "Second activation" is a second turn for the pair; that no Rush and no Blaze comes twice is a point of its own. One turn a round can be shown for the Rush, Blaze of Glory and the charge; for a
  continuation and Daunting Success nothing counts the turns yet. A creature in the way and a wall are two points.
- **Q11.** One save from before any Cavalier is enough. The lab's holds nothing of the mod, so an older mounted pair has a point of its own, which only step M3 can show.

The case names in the matrix are the plans' own, at the commits it names. If a plan changes its names, the matrix has to follow.

## 3 · Coverage

Status on the candidate: **nothing has run.** The last column lists the 23 points nothing written so far can show; the ledger gives the reason and the next step for each.

| Row | Status | Points shown | Can be shown by | Nothing written can show yet |
| --- | --- | --- | --- | --- |
| Q01 creation | BLOCKED | 0 of 10 | `cavalier-public-create`, step M1 | no second animal, of either order, is left in the world or the party after the change and the commit |
| Q02 companion | BLOCKED | 0 of 9 | `cavalier-isolated-paladin`, `cavalier-public-cold`, step M2 | a companion class taken after Cavalier raises the same animal; a level 20 pair after a cold load |
| Q03 marks | NOT RUN | 0 of 8 | `marks-l12` | - |
| Q04 charge | NOT RUN | 0 of 12 | `cavalier-strike-low`, `cavalier-strike-base`, `charge-tb`, `mighty-l11`, `cavalier-strike-stop`, `cavalier-strike-pounce`, `cavalier-strike-rider`, `cavalier-strike-horse`, `cavalier-strike-ranger` | - |
| Q05 capstones | BLOCKED | 0 of 12 | `supreme-l20`, `gendarme-l20`, `orders-gendarme`, `sword-l20`, `charge-tb` | the packets of a base capstone strike before and after damage reduction; a Gendarme of the Sword: an unconfirmed threat, and a strike with precision and energy damage beside the order's own part |
| Q06 Lion, shares | BLOCKED | 0 of 13 | `lion-share`, `cavalier-tactician-share`, `lion-shield`, `lion-call`, `cavalier-tactician-life`, `cavalier-banner-aura`, `gendarme-l20` | Lion's Call reaches just inside 60 feet and not just outside |
| Q07 Cockatrice | BLOCKED | 0 of 14 | `cockatrice-l8`, `orders-gendarme`, `glory-pair`, `cockatrice-l15` | Moment of Triumph confirms nothing against a foe immune to critical hits |
| Q08 Shroud | NOT RUN | 0 of 8 | `shroud-l15`, `marks-l12` | - |
| Q09 Paw | NOT RUN | 0 of 11 | `paw-l15`, `paw-turns`, `paw-reaction`, `paw-base` | - |
| Q10 Flame | BLOCKED | 0 of 16 | `flame-l15`, `flame-kills`, `flame-l5`, `flame-pair`, `flame-blaze`, `flame-turns` | neither a continuation nor Daunting Success gives the pair a second turn in the round; a wall in the way still refuses the charge under Blaze of Glory |
| Q11 saves, removal | BLOCKED | 0 of 15 | `cavalier-public-pre`, step M3, `cavalier-public-cold`, `cavalier-removal`, `cavalier-removal-absent` | every chosen feat of a new save, the game's own and the mod's, with its parameter and rank, before and after a cold start; spent uses stay spent; the mounted pair and its preferences come back; a running effect comes back with the time it had left; a pending mark restored; or the game's refusal to save kept, with the nearest legal save and the serializer tested apart; a Cavalier and his animal left behind and taken back; the pair through a change of area; the pair after an interrupted session |
| Q12 other mods | BLOCKED | 0 of 9 | `cavalier-public-base`, `cavalier-public-create`, `cavalier-strike-ranger` | the exact version of every active mod, recorded by the run; a pet and a charge on Call of the Wild's own paths beside the Cavalier's; the pair's own cover and opportunity attacks under Proper Flanking 2; cover from a unit that is no partner is the same as without a Cavalier; the applicable load orders of the installed partners; an ordinary fighter on foot on the candidate |
| C12 every pair played once | NOT RUN | 0 of 12 | `mighty-l11`, `supreme-l20`, `sword-l20`, `lion-call`, `lion-shield`, `lion-share`, `charge-tb`, `cockatrice-l8`, `cockatrice-l15`, `shroud-l15`, `marks-l12`, `paw-turns`, `paw-base`, `paw-reaction`, `flame-l5`, `flame-kills`, `flame-l15`, `flame-turns`, `flame-blaze`, `orders-gendarme`, `gendarme-l20`, `glory-pair`, `paw-l15`, `flame-pair` | - |

### By order, path and mode

| Order | Base, real time | Base, turn-based | Gendarme, real time | Gendarme, turn-based |
| --- | --- | --- | --- | --- |
| Sword | `mighty-l11`, `supreme-l20`, `sword-l20`, the charge scenarios | `cavalier-strike-rider`, `cavalier-strike-horse` | `marks-l12`, `orders-gendarme` | `marks-l12` |
| Lion | `lion-call`, `lion-shield`, `lion-share`, `charge-tb` | `lion-call`, `charge-tb` | `gendarme-l20`, the charge only | none |
| Cockatrice | `cockatrice-l8`, `cockatrice-l15` | `cockatrice-l15` | `orders-gendarme`, `glory-pair` | none |
| Shroud | `shroud-l15`, `marks-l12` | `marks-l12` | `shroud-l15` | none |
| Paw | `paw-base` | `paw-turns`, `paw-reaction` | `paw-l15`, `paw-base` | none |
| Flame | `flame-l5`, `flame-kills`, `flame-l15`, `flame-blaze` | `flame-turns` | none | `flame-pair` |

The matrix does not ask for a Gendarme in turn-based combat: the charter wants each order on both paths and the high-risk behavior in both modes, not every
combination. The planned `ROSTER` case would play the missing pairs at level 2 only. The level records (12 pairs, 20 levels, 240 records) are checked offline by
`Test-CavalierCatalog.ps1`, which the Candidate gate must have run on the candidate.

### Results on the candidate

| Case | Run | Result | Cause of a failure | Restored |
| --- | --- | --- | --- | --- |
| TO FILL IN | | | | |

### Run identities

The charge and Tactician scenarios know only the run IDs of Sprints 02 and 03. New ones have to be declared before any of them can run on the candidate, and the charge readers expect
totals without the Sword's bonus. They are replayed offline first.

## 4 · What ran before, on older builds

History only. None of it counts for the candidate; the matrix in [SPRINT-08B-DESIGN.md](SPRINT-08B-DESIGN.md) says for each row what has changed since.

- Sprints 01 to 03 have passing native runs for creation, the bond, Challenge, Cavalier's Charge, Tactician, Banner, and saves with cold loads, on 19 builds older
  than the orders, the Gendarme and the public offer.
- Sprint 04, build `b6febe99`, DLL `1ba40463...`: `mighty-l11`, `supreme-l20` and `gendarme-l20` passed with exact restoration. The first attempts of the first two, on
  `eaef83a5`, failed through a fault of the lab's trace. On the build that goes to main, `eec0e7ef`, all three have passed again. All eight runs are in the ledger
  under "earlier".
- Sprint 05, DLL `4a87f7e3...`: `sword-l20`, `lion-call` and `lion-shield` passed on `e233e315`. `cockatrice-l8` failed there because the plan's reader did not expect the game's own
  marker `ShakenSystemCondition`, and `cockatrice-l15` because the plan placed him too far from the foe: the walk took more than one move action, and the game ended the order without a blow. Both passed
  on `605b533b`, which changes scripts only.
- Sprint 06, build `0901af26`: `paw-turns` passed. `shroud-l15` failed because the foe had stepped out of the rider's reach, the plan's placement again. Its next attempt, `paw-l15` and `paw-base` are TO FILL IN.
- Sprint 07: TO FILL IN. All runs named here for Sprints 05 and 06 were restored exactly and are in the ledger under "earlier".

## 5 · Regression

| Check | Result |
| --- | --- |
| Candidate gate on the candidate, with every Cavalier gate and `Test-PersistenceContracts.ps1` | TO FILL IN |
| Ordinary mounted and unmounted controls on the candidate in the game | TO FILL IN (Q12) |
| Older checks that fail, and fail on main `607afd67` too | `chunk7/Test-Chunk7SaveBoundaryAdapter.ps1`, `Test-MountedAlpha2AttackPathHarness.ps1`, `Test-MarkerOwnershipContracts.ps1`. Two more (`chunk7/Test-Chunk7ReplaySubscriberContract.ps1`, `Test-MountedAttackStallRepair.ps1`) were repaired on the Sprint 05 branch. State on the candidate: TO FILL IN |

## 6 · Reviews

Each child was judged by an independent reviewer: Pro or Codex in Sprints 01 to 03, Codex since. "Accepted" means accepted for integration with the class hidden. The ledger binds every
acceptance to a preserved record: for Sprints 01 to 03 the owner's merge into main, for the others the reviewer's text and the commit he was given.

| Child | Accepted commit | Record |
| --- | --- | --- |
| 01A class and orders | `0db3c378` | merge of #91 |
| 01B mount bond | `77cd7005` | merge of #92 |
| 02A Challenge | `92003b1a` | merge of #96 |
| 02B Cavalier's Charge | `c38e9a1e` | merge of #98 |
| 03A Tactician | `24d28dea` | merge of #99 |
| 03B Banner | `d4e19e20` | merge of #100 |
| 04A Mighty Charge | `c4927e88` | `charges-codex-r03` |
| 04B Supreme Charge, 04C Gendarme | `c804fe20` | `charges-codex-r06` |
| 05A Sword | `fbaefa26` | `sword-codex-r03`, with one finding in a test, corrected in `e504d4a5` |
| 05B Lion | `2aa2c2c1` | `lion-codex-r05` |
| 05C Cockatrice | `ec5042c5` | `cockatrice-codex-r04` |
| 06A Shroud | `61487c6d` | `shroud-codex-r02` |
| 06B Paw | `2ceb2419` | `paw-codex-r05` |
| 07A Glorious Challenge | `a96d0282` | `flame-codex-r03` |
| 07B Rush, Success, Blaze | `66c45d6b` | `flame-codex-r05` |
| 08A public offer | `38799969` | `publish-codex-r04`, with two minor findings, corrected in `b71a20a4` |
| 08B scenarios | - | TO FILL IN |
| The combined source under the switch | - | TO FILL IN. Without it the state stays HOLD |
| 08C this verdict | - | TO FILL IN, outside its own review |

Supporting work: plan engine and Sprint 04 plans, 8 rounds, accepted at `b6febe99`; Sprint 04 exit, 5 rounds, accepted at `eec0e7ef` on the condition that its three
plans pass again on that exact build, which they did; smaller DLL, 1 round, accepted with one minor finding; patch policy of the orders, 1 round, accepted; Sprint 05 plans, 5 rounds, accepted with findings at
`605b533b`; Sprint 06 plans, 3 rounds, accepted at `0901af26`; Sprint 07 plans, 4 rounds, accepted with minor findings at `dd3f72b3`; merged Sprint 07 candidate, 2 rounds, accepted at `d9362309`; breadth plans, 2 rounds, changes required, corrected at
`7e474245`, with a seventh plan, `glory-pair`.

## 7 · Known issues

| ID | Weight | Issue |
| --- | --- | --- |
| K01 | closed | `sword-l20`, `lion-call` and `cockatrice-l8` had open review findings in round 2. The corrected plans were accepted in round 3, and again with the guard in round 5 at `605b533b`, which the candidate must contain |
| K02 | blocks the verdict | The DLL with everything in it must stay below 10,485,760 bytes |
| K03 | known | `Test-MarkerOwnershipContracts.ps1` does not know two move commands of `MountedPairAttackCommand.NewApproachMove`; same on main |
| K04 | known | `Test-Harness.ps1` line 6534 pins a text that 04A changed. Corrected on `codex/kmc-cav-04-scenarios`; the candidate must contain that |
| K05 | known | Beside Call of the Wild an ally under Unbreakable Heart can still get the second die and the Charisma bonus of Lion's Call |
| K06 | known | A Paladin's Celestial Smite damage reaches attacks nested in the smiting attack. Older than the Cavalier, not corrected |
| K07 | known | A Remote Desktop connection during a lab run can stop its settlement; the lab then stays locked until a reviewed recovery |
| K08 | blocks the verdict | The plans of Sprints 06 and 07 are accepted. Those of `codex/kmc-cav-08-breadth` are corrected and not accepted after round 2. Their passes count only after the plans are accepted |

## 8 · Limits a player can meet

Chosen adaptations are in [SPRINT-08A-PLAYER-NOTES.md](SPRINT-08A-PLAYER-NOTES.md). These are the limits the sprint records name besides them. All but those marked
"seen" rest on offline checks and native code.

- **Charges.** The attack bonus, the damage multipliers and Mighty Charge count for the first melee attack against the charge target only. Trip and bull rush are not tried
  on an immune target, and not if either side has left the strike's reach. A target immune to critical hits still takes the multiplied damage, but nothing critical (seen
  in Sprint 04). If another mod or effect sets the multiplier of the same blow itself, that one stands, the capstone's is left out, and the mod log says so.
- **Sword.** A weakened mount lowers the damage of Mounted Mastery. The +4 to confirm critical hits of Knight's Challenge adds to every other bonus to confirm.
- **Lion.** Lion's Call gives the second die only where failing that save could frighten the ally; where the game does not say so clearly it gives none. Shield of
  the Liege shows no icon on allies and does not appear on their character sheet, only in the attack log.
- **Cockatrice.** Anyone hostile to the mark who threatens it ends the bonus of the only threat, third parties included; only the mount he rides does not count.
  Steal Glory waits at most three seconds for a free moment and is then lost without cost.
  A foe counts as demoralized only if somebody with Braggart was in the world when it happened. Automatic hits are not confirmed by Moment of Triumph.
- **Shroud.** In real time a queued order, hands changing weapons or a starting charge can hold an answer back for up to three seconds; then it is dropped without cost.
  A damage reduction pool is still used up by damage that ignores it, as in the native game.
- **Paw.** Canine Ferocity helps the dog's trip only; a ridden dog has no usable bull rush or overrun in turn-based combat. A ward answers only for characters whose
  reaction is turned on; companions
  nobody controls, such as guests, react by themselves. A save that was already rolled twice, for example under Lion's Call, is not rolled a third time. In the floating text and the log's tooltip the reroll is shown less clearly than in the log line itself.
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

- **The screens as a person sees them** (step M1), **a journey into an encounter** (step M2) and **the owner's older campaign with a mounted pair** (step M3). No guarded session exists in
  which a person could play them without risk to his own saves. Whether one is built is the owner's decision.
- **Saving in combat with a running mark.** The game itself refuses to save in the middle of some fights. No such refusal has been recorded on a build with the orders: the run that asks for
  it, keeps the answer and then uses the nearest legal save is still to be written (Q11.mark). The written form is tested offline.
- **All load orders of all optional mods.**
- Further gaps found while running: TO FILL IN.

## 10 · Upgrade and going back

This is for a released version. The candidate of this record is not to be put into an installation with a real playthrough.

For the owner and for the release notes; details and messages are in [SPRINT-08A-PLAYER-NOTES.md](SPRINT-08A-PLAYER-NOTES.md). The steps are written from the product's
code and its offline checks. The refused and the accepted removal with a Cavalier have not run in the game.

1. **Before the upgrade** copy the whole `Saved Games` folder, keep the 0.2.22 package, and make a save named for "before Cavalier".
2. **Upgrade** by installing the new package over the old one. Saves without a Cavalier are meant to stay as they are; loading such a save on the candidate is TO FILL IN (Q11).
3. **Going back to 0.2.22**: load a save from before the first Cavalier level. No older version knows the class, and nobody promises that it loads a save with one.
4. **Removing the mod** has a price: a retrained character keeps his experience and place, but the layout of his action bar is reset, many running effects end while some can stay,
   what he wears goes to the shared inventory, and his Horse or Riding Dog is gone for good. Take off what the animal wears first. (Read from the game's code, not seen yet.) Retrain every Cavalier and every owner of the mod's mounts and feats, let effects end, press Ctrl+Shift+F11 outside combat, and remove the mod only
   when the message says "Prepared" and names the save. Load that save and no other. It is refused while anyone in the party or the loaded area still has something of the mod. After a lent Danger
   Ward button is gone, its place on the bar can stay until that character is selected once; the refusal names the place. The mod cannot be switched off during an open level-up that needs it.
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
