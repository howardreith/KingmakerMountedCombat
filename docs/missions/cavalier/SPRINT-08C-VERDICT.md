# Sprint 08C · Verdict on the Cavalier

**HOLD.** See the [22 December private qualification record](SPRINT-08C-QUALIFICATION.md) for the 78/150 result, four failures and remaining work. The candidate table and checked-in ledger below document the 20 December pre-freeze state. The private switch, artifacts and dated evidence remain on DATA.

All 32 earlier launches in Sprints 04 through 07 have verified restoration receipts. 22 passed on their original builds. No earlier pass earns a candidate point. A retraining defect prevented mounting in the first Paw base attempt. The second demonstrated mounting but failed a payment check. Both remain in the ledger.

Do not install a diagnostic build on a playthrough. The [play sheet](SPRINT-08C-PLAY-SHEET.md) identifies the owner observations that still need a supported private session.

| Document | What it holds |
| --- | --- |
| [SPRINT-08C-MATRIX.md](SPRINT-08C-MATRIX.md) | What must have been seen: 151 points of the charter's matrix, what shows each, and which records a run must leave |
| [SPRINT-08C-LEDGER.json](SPRINT-08C-LEDGER.json) | What has been seen: every case with its runs and hashes, the older runs, the reviews and the open issues |
| [SPRINT-08C-PLAY-SHEET.md](SPRINT-08C-PLAY-SHEET.md) | What only a person can see |
| This page | Where things stand, and what a player has to know |

For a given candidate use the dated ledger and its matching validator output. Never infer results on a new build from the pre-freeze ledger.

**Nothing here recommends a release.** The best state these documents can reach is that the evidence is whole and fits together. Whether the Cavalier is good enough is decided by the independent review
of the frozen evidence and by the owner.

## 1 · The candidate

| Item | Value |
| --- | --- |
| Reviewed source (commit) | Pending qualification |
| Candidate commit: the reviewed source plus the public switch, one line | Pending qualification |
| Source tree | Pending qualification |
| DLL SHA-256, MVID, size | Pending qualification. The limit is 16,777,216 bytes |
| Package SHA-256, manifest SHA-256 | Pending qualification |
| Version label | Pending qualification. The last release is 0.2.22 |
| Candidate gate: steps, minutes, log SHA-256 | Pending qualification |
| Combined-tree check in a clean checkout | Pending qualification |
| Plan list and reader version | The ones in the candidate's own source; plan list SHA-256 Pending qualification |
| Game, mod manager | Earlier runs used Kingmaker 2.1.7b and Unity Mod Manager 0.33.0; the candidate's Pending qualification |

## 2 · How the evidence is judged

These rules are for whoever judges it. The matrix, the ledger and the lab are all he needs.

- **A point is shown by named assertions, never by a run's PASS.** The matrix names for each point the plan or scenario and the assertions of that run's reader. The readers are the candidate's own,
  asked again about the recorded evidence. Where several routes can show a point, the validator gives a failure priority over a pass, then checks for blocked or unrun routes.
- **The last word about a run is its closed entry in the workflow budget**, not a result file written before it. The last attempt on the candidate decides, and every earlier one stays listed with its
  cause. Every launch since the package was built is listed once.
- **The lab is read from both sides.** Every launch is listed, and every file, receipt and folder in the lab belongs to one listed run, or shows that it is of another build or older than the package.
- **A record counts for what it says, not for being there.** It is of this very run (run ID, transaction, process, or its hash in another record), and it says of itself that it ended well. The
  matrix lists all records of a run with both. What a record leaves out is never read in the run's favor.
- **Every launch is settled**: Mods, saves and profile put back, or recovered from that run's own snapshot, whatever its result was. A launch that failed under its lock before its transactions has no
  receipt to show that nothing was touched; it stays open until a new package or a reviewed ruling. A run of an older package with the same DLL is history: settled like any other, and it earns
  nothing.
- **The candidate** is the reviewed source with one line changed, and every run must have staged the package built from it.
- **A child is accepted by a whole acceptance and nothing less.** The verdict lines at the end of its review hold exactly one for that child, and it reads `VERDICT <child>: ACCEPT` or
  `VERDICT <child>: ACCEPT WITH FINDINGS`, for example `VERDICT 06B: ACCEPT`.
  The one addition that still means the whole child is `08A (hidden)`, accepted with the class not offered. Any other addition is an acceptance of a part, such as `08B BATCH 1` or `08B (public scenarios only)`,
  and does not count for the child. A verdict that is only quoted does not count either. The combined source under the switch needs a verdict of its own, `VERDICT COMBINED: ACCEPT`,
  on exactly that commit.
- **A review's text belongs to its own round.** `review.md` is, word for word, the reviewer's last message in `events.jsonl` beside it, and `run.json` there names the commit he was given, a clean snapshot
  and an ordinary end. So an accepting text cannot stand beside the record of a rejecting round. A blocking issue closes only by the condition the ledger sets for it.
- **Batches.** Every launch on the candidate names its batch (`batchId` in the workflow budget; the batch is the part after the colon). One batch has at most five selections and at most two attempts of each. A launch without a batch, a sixth
  selection or a third attempt keeps the state at HOLD until a reviewed ruling. The batches planned for the candidate are `offer` (creation, minimal installation, cold load, removal, start without the mod)
  and `saves` (PRE, OWN and both cold loads). [The batch table](SPRINT-08B-RUNS.md#private-candidate-batches) lists the remaining plans. The earlier batches are in part 4.
- **Runs without a given name.** The launcher can be started without a run ID. The budget entry then ends in `/launch/auto`, and the evidence lies under a name made of the start time and the scenario, such as
  `20261220T101500...Z-cavalier-isolated-paladin`. Such an entry belongs to the one evidence folder of that scenario whose request, result and receipts begin within the entry's start and end. If none or more than
  one fits, the launch stays unexplained. None of the runs so far was started this way, and none should be: give every run on the candidate its declared ID.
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
- **Q07.** One reaction is asked for in turn-based combat, Moment of Triumph is not. "Critical loop" has two points: his own critical hit on such an attack, and another Steal Glory's answer to it. A native teamwork feat may still earn its own attack for that hit. Immunity has
  two as well: to opportunity attacks, and to critical hits under Moment of Triumph.
- **Q08.** Attack bonus, deflection and damage are asked of the Gendarme, the reaction of the base path in both modes.
- **Q10.** "Second activation" is a second turn for the pair; that no Rush and no Blaze comes twice is a point of its own. One turn a round can be shown for the Rush, Blaze of Glory and the charge; for a
  continuation and Daunting Success nothing counts the turns yet. A creature in the way and a wall are two points.
- **Q11.** One save from before any Cavalier is enough. The lab's holds nothing of the mod, so an older mounted pair has a point of its own, which only step M3 can show.

The case names in the matrix are the plans' own, at the commit it names. If a plan changes its names, the matrix has to follow.

## 3 · Coverage

This template starts with no run credit. The last column lists points without a mapped assertion. The ledger gives the reason and next step for each.

| Row | Status | Points shown | Can be shown by | Nothing written can show yet |
| --- | --- | --- | --- | --- |
| Q01 creation | BLOCKED | 0 of 10 | `cavalier-public-create`, step M1, `cavalier-public-cold` | - |
| Q02 companion | BLOCKED | 0 of 9 | `cavalier-isolated-paladin`, `bond-after`, `cavalier-public-cold`, `mark/reload`, step M2, `mark-save` | - |
| Q03 marks | NOT RUN | 0 of 8 | `marks-l12` | - |
| Q04 charge | NOT RUN | 0 of 12 | `cavalier-strike-low`, `cavalier-strike-base`, `charge-tb`, `mighty-l11`, `cavalier-strike-stop`, `cavalier-strike-pounce`, `cavalier-strike-rider`, `cavalier-strike-horse`, `cavalier-strike-ranger` | - |
| Q05 capstones | NOT RUN | 0 of 12 | `supreme-l20`, `capstone-defense`, `gendarme-l20`, `orders-gendarme`, `sword-l20`, `capstone-gpackets`, `charge-tb` | - |
| Q06 Lion, shares | NOT RUN | 0 of 13 | `lion-share`, `cavalier-tactician-share`, `lion-edge`, `lion-shield`, `lion-call`, `cavalier-tactician-life`, `cavalier-banner-aura`, `gendarme-l20` | - |
| Q07 Cockatrice | NOT RUN | 0 of 14 | `cockatrice-l8`, `orders-gendarme`, `glory-pair`, `cockatrice-immune`, `cockatrice-l15` | - |
| Q08 Shroud | NOT RUN | 0 of 8 | `shroud-l15`, `marks-l12` | - |
| Q09 Paw | NOT RUN | 0 of 11 | `paw-l15`, `paw-turns`, `paw-reaction`, `paw-base` | - |
| Q10 Flame | NOT RUN | 0 of 16 | `flame-l15`, `flame-kills`, `flame-l5`, `flame-pair`, `flame-turns`, `flame-blaze`, `flame-barrier` | - |
| Q11 saves, removal | BLOCKED | 0 of 17 | `cavalier-public-pre`, step M3, `cavalier-public-cold`, `cavalier-own-cold`, `mark/reload`, `peace/reload`, `cavalier-removal`, `bond-after`, `cavalier-removal-absent`, `mark-save`, `peace-mark`, `transfer/reload` | the pair after an interrupted session |
| Q12 other mods | NOT RUN | 0 of 9 | `cavalier-public-base`, `cavalier-public-create`, `cotw-charge`, `partner-cover`, `cavalier-strike-ranger`, `marks-l12` | - |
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
| Pending qualification | | | | |

### Where the run identities stand

The charge and Tactician scenarios know only the run IDs of Sprints 02 and 03. New ones have to be declared before any of them can run on the candidate, and the charge readers expect
totals without the Sword's bonus. They are replayed offline first.

## 4 · What ran before, on older builds

History only. None of it counts for the candidate; the matrix in [SPRINT-08B-DESIGN.md](SPRINT-08B-DESIGN.md) says for each row what has changed since.

- Sprints 01 to 03 have passing native runs for creation, the bond, Challenge, Cavalier's Charge, Tactician, Banner, and saves with cold loads, on 19 builds older
  than the orders, the Gendarme and the public offer.
- **Sprint 04 is on main** (`9171aed1`, pull requests #101 to #104) with the class hidden. On the build that went there, `eec0e7ef`, its three plans passed. They had passed on `b6febe99` before; the first attempts of two of them, on
  `eaef83a5`, failed through a fault of the lab's own recording.
- **Sprint 05.** `sword-l20`, `lion-call` and `lion-shield` passed at the first attempt (`e233e315`), `cockatrice-l8` and `cockatrice-l15` at the second (`605b533b`, the same DLL). After that the review before the merge found a fault in the
  Cockatrice itself: in a rare chain of critical hits between two Cockatrices one of them could pay for two opportunity attacks and strike once. It is corrected and accepted (`696b2848`), and both corrected cases passed in milestone05c. Sprint 05 reached main at 0aeed110.
- **Sprint 06** reached main at 05d97a6a. All four plans have passing observations. The shared plan observer now records the native attack clock after approach. The old bite trace cannot supply that clock.
- **Sprint 07** reached main at `63100870` after #112, #113 and #114. The three unaffected passes and both failures retain their original identities. The revised observer measures the walking surface and the charge speed frame by frame. The corrected level 15 and Blaze attempts both passed.

| Batch | Plans, attempts and results |
| --- | --- |
| milestone04 | mighty-l11 01 FAIL, supreme-l20 01 FAIL, gendarme-l20 01 PASS, mighty-l11 02 PASS, supreme-l20 02 PASS |
| milestone04b | mighty-l11 03 PASS, supreme-l20 03 PASS, gendarme-l20 02 PASS |
| milestone05 | sword-l20 01 PASS, lion-call 01 PASS, lion-shield 01 PASS, cockatrice-l8 01 FAIL, cockatrice-l15 01 FAIL |
| milestone05b | cockatrice-l8 02 PASS, cockatrice-l15 02 PASS |
| milestone05c | cockatrice-l8 03 PASS, cockatrice-l15 03 PASS |
| milestone06 | shroud-l15 01 FAIL, paw-turns 01 PASS |
| milestone06b | paw-l15 01 FAIL, shroud-l15 02 PASS |
| milestone06c | paw-l15 02 PASS, paw-base 01 FAIL |
| milestone06d | paw-base 02 FAIL |
| milestone06e | paw-base 03 PASS |
| milestone07 | flame-l15 01 FAIL, flame-kills 01 PASS, flame-turns 01 PASS, flame-blaze 01 FAIL, flame-l5 01 PASS, flame-l15 02 PASS, flame-blaze 02 PASS |

The failed attempts retain their original outcomes.

| Attempt | Cause |
| --- | --- |
| `mighty-l11` 01, `supreme-l20` 01 | The lab's recording took two orders for one |
| `cockatrice-l8` 01 | The test expected no mark of the game's own beside "shaken"; the game adds one |
| `cockatrice-l15` 01 | The plan put him too far from the foe. In turn-based combat the walk used up his turn, and the game ended the order without a blow |
| `shroud-l15` 01 | The plan's foe took a small step to reach its target and so left the rider's reach |
| `paw-l15` 01 | Proper Flanking 2 works out a trip inside a bite in its own way, and the test expected the game's |
| `flame-l15` 01 | The lab's test ground is a slope there, and the lab measured the way as if it were flat |
| cav06-plan-paw-base-01 | Native retraining left a parentless rider view. Mounting failed. The product now places it under the native dynamic root before attachment. |
| cav06-plan-paw-base-02 | The retrained rider mounted. Game PASS, reader and overall FAIL. Command 74 paid 5.2 seconds. The reader counted the approach, and the trace lacked the native attack clock. |
| cav07-plan-flame-blaze-01 | Game PASS, reader and overall FAIL. The horse braked throughout the short charge. The old fixed pace comparison could not establish the native per-frame limit. |

Every run in this part has a matching ledger entry and immutable game-result hash.

## 5 · Regression

| Check | Result |
| --- | --- |
| Candidate gate on the candidate, with every Cavalier gate and `Test-PersistenceContracts.ps1` | Pending qualification |
| Ordinary mounted and unmounted controls on the candidate in the game | Pending qualification (Q12) |
| Earlier source pins | Save boundary, mounted attack path, marker ownership and harness passed on the hidden 07 build 2d8fbbb4 |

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
| 04A Mighty Charge | `c4927e88` | `charges-codex-r03`; on main as #101 |
| 04B Supreme Charge, 04C Gendarme | `c804fe20` | `charges-codex-r06`; on main as #102 and #103 |
| 05A Sword | `fbaefa26` | `sword-codex-r03`, with one finding in a test, corrected in `e504d4a5` |
| 05B Lion | `2aa2c2c1` | `lion-codex-r05` |
| 05C Cockatrice | `696b2848` | `cockatrice-codex-r08`. It was accepted before at `ec5042c5`; the fault found later is corrected here |
| 06A Shroud | `61487c6d` | `shroud-codex-r02` |
| 06B Paw | `2ceb2419` | `paw-codex-r05` |
| 07A Glorious Challenge | `a96d0282` | `flame-codex-r03` |
| 07B Rush, Success, Blaze | `66c45d6b` | `flame-codex-r05` |
| 08A public offer | `38799969` | `publish-codex-r04`, with two minor findings, corrected in `b71a20a4` |
| 08B scenarios | 45d12667 | scenarios-codex-r10, guarded qualification only |
| OWN loan and Ward evidence | 57e150d4 | own-codex-r06, guarded qualification only |
| The combined source under the switch | - | Pending qualification. Without it the state stays HOLD |
| 08C evidence tool | 23276d77 | Independent review accepted C08C-1. The candidate verdict is still open. |

Supporting reviews accepted the hidden 04 and 05 exits. Sprint 06 round 5 and Sprint 07 round 7 accepted the plans. The later 06 and 07 reviews covered retraining, slope and charge corrections. The independent clock review accepted the new diagnostic timing check for qualification. The 08 breadth review accepted all seven plans in round 4. The shared cleanup and OWN reviews accepted the source for guarded qualification. OWN round 6 covered 57e150d4. Native proof requires the frozen build.

## 7 · Known issues

| ID | Weight | Issue |
| --- | --- | --- |
| K01 | closed | `sword-l20`, `lion-call` and `cockatrice-l8` had open review findings in round 2. The corrected plans were accepted in round 3, and again with the guard in round 5 at `605b533b`, which the candidate must contain |
| K02 | blocks the verdict | The DLL with everything in it must stay below 16,777,216 bytes |
| K03 | known | Historical move-command pin. Test-MarkerOwnershipContracts.ps1 passed on the integrated hidden 07 source 2d8fbbb4. Retain the earlier failure as history. |
| K04 | known | Historical Sprint 04 source pin. Test-Harness.ps1 passed in the 06 and 07 Windows Candidate checks. Require the candidate itself to pass. |
| K05 | known | Beside Call of the Wild an ally under Unbreakable Heart can still get the second die and the Charisma bonus of Lion's Call |
| K06 | known | A Paladin's Celestial Smite damage reaches attacks nested in the smiting attack. Older than the Cavalier. Corrected on a draft branch on 31 December 2026 (KI02A, [note](../../SPRINT8-PALADIN-MOUNT.md)), not released |
| K07 | known | A Remote Desktop connection during a lab run can stop its settlement; the lab then stays locked until a reviewed recovery |
| K08 | closed | The plans, seven breadth scenarios and corrected OWN readers have scoped acceptance. Native coverage on a frozen build remains separate. |

## 8 · Limits a player can meet

Chosen adaptations are in [SPRINT-08A-PLAYER-NOTES.md](SPRINT-08A-PLAYER-NOTES.md). These are the limits the sprint records name besides them. All but those marked
"seen" rest on offline checks and native code.

- **Charges.** The attack bonus, the damage multipliers and Mighty Charge count for the first melee attack against the charge target only. Trip and bull rush are not tried
  on an immune target, and not if either side has left the strike's reach. A target immune to critical hits still takes the multiplied damage, but nothing critical (seen
  in Sprint 04). If another mod or effect sets the multiplier of the same blow itself, that one stands, the capstone's is left out, and the mod log says so.
- **Mighty Charge's bull rush and the mount.** Since 25 December 2026 the mount strikes together with the rider, and the bull rush waits until the mount's blow has landed. Before that, a bull rush that succeeded took the mount's attack away. If the mount has no action left when the rider strikes, the bull rush still comes at once.
- **Right after a charge** the rider often does not threaten the foe he has just struck. The game measures his reach from his own seat, and a charge can end with him sitting a little too far back. Of three recorded
  charges it was so in two (he struck from 1.92 and 2.06 meters); after 20 of 20 ordinary mounted attacks he did threaten. Until the pair moves or attacks again, whatever needs his threat waits: his opportunity attacks, the
  penalty that Demanding Challenge puts on the mark, the Cockatrice's bonus as the only threat and Steal Glory, and the Shroud's answer. The mount still threatens. This is the game's own rule and is left as it is.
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
- **Flame.** A running chain and an unused offer survive a load together with the mark they belong to; without that mark both end. A continued mark needs its caster and its foe both in the fight when the game is saved, else it ends with its chain; it costs no use. The spent daily use stays spent. Blaze of Glory keeps the
  range and pace of a mounted charge through difficult terrain; on foot the game still refuses to start a charge from such ground. With a Charisma modifier of 0 or 1 it
  is gone in turn-based combat before he can charge.
- **Tactician and Banner.** Targeted dispelling cannot remove either. A feat added by a cheat or another mod during a share can reach the companion later than usual.
- **Feats.** A character who takes the same Armor Focus choice at the same level of two classes sees the first pick in both class tabs. Both feats work.
- **Saves on the earlier builds.** Sprint 02 invalidated a loaded mark in code. Its [native checkpoint](SPRINT-02A-ACCEPTANCE.md) already had zero marks before saving. That run did not observe a running mark through reload. Later positive permission queries also left the actual write and cold load open. The present build keeps a mark over a save and a load, in a fight and before one. If the target or the caster is no longer there after the load, the mark ends, the use stays spent and the mod log says so.
- **The mod switched off or a patch lost.** If another mod or a game version changes what the class needs, the class is not offered and some abilities of existing
  Cavaliers may do nothing. The mod log names the cause.

Open for the owner, if he wants it otherwise: bull rush for the dog on the pair's turn (06B), starting a charge on foot from difficult terrain under Blaze of Glory (07B).

## 9 · What cannot be shown here

- **Owner observations M1, M2 and M3 remain pending.** The [disposable rehearsal](SPRINT-08C-OWNER-REHEARSAL.md) checks synthetic rotation, a second process and cleanup.
  Native startup can still list saves before redirection. Keep the owner's real campaign out of every test.
- **Marks over a save.** Q11.mark (`mark-save`, a fight) and Q11.peace (`peace-mark`, before any fight) each save two paid ordinary Challenges on one living foe and load them in a fresh process.
  They show the uses, the effects, the refused replacement and one closure each. They do not show a restored Flame chain or offer, or the Shroud's minute carried over a load; those rest on the offline probe, which
  runs the game's own save hooks apart from a real load. Retain any actual native refusal and test the nearest legal save separately.
- **A change of area as the player has it.** Q11.transfer enters the next area with the game's own entry autosave suppressed. That autosave was not made or loaded with a mounted Cavalier.
- **The bench as the player has it.** Q11.bench removes and returns the rider with the game's `RemoveCompanion` and `AddCompanion` in one session, not through the party screen and not over a save.
- **The mount's die in eight charges.** In the eight charge steps marked "as its reach allows" the final distance decides whether the mount attacks. Its attack die is not forced there, so its hit or miss is chance.
- **All load orders of all optional mods.** Q12.order records only the one order the mod manager gives this installation; other orders were not run. The owner approved this narrower wording on 23 December 2026.
- Further gaps found while running: Pending qualification.

## 10 · Upgrade and going back

This is for a released version. The candidate of this record is not to be put into an installation with a real playthrough.

For the owner and for the release notes; details and messages are in [SPRINT-08A-PLAYER-NOTES.md](SPRINT-08A-PLAYER-NOTES.md). The steps are written from the product's
code and its offline checks. The refused and the accepted removal with a Cavalier have not run in the game.

1. **Before the upgrade** copy the whole `Saved Games` folder, keep the 0.2.22 package, and make a save named for "before Cavalier".
2. **Upgrade** by installing the new package over the old one. Saves without a Cavalier are meant to stay as they are; loading such a save on the candidate is Pending qualification (Q11).
3. **Going back to 0.2.22**: load a save from before the first Cavalier level. No older version knows the class, and nobody promises that it loads a save with one.
4. **Removing the mod** has a price: a retrained character keeps his experience and place, but the layout of his action bar is reset, many running effects end while some can stay,
   what he wears goes to the shared inventory, and his Horse or Riding Dog is gone for good. Take off what the animal wears first. (Read from the game's code, not seen yet.) Retrain every Cavalier and every owner of the mod's mounts and feats, let effects end, press Ctrl+Shift+F11 outside combat, and remove the mod only
   when the message says "Prepared" and names the save. Load that save and no other. It is refused while anyone in the party or the loaded area still has something of the mod. After a lent Danger
   Ward button is gone, its place on the bar can stay until that character is selected once; the refusal names the place. The mod cannot be switched off during an open level-up that needs it.
5. **If the class is missing after an upgrade**, do not save over anything. Read the reason in the mod log first.

## 11 · Sources and archives

| Item | Place |
| --- | --- |
| Source map: branch, reviewed commit, archive commit and pull request of each child of Sprints 04 to 08 | Pending qualification |
| Packages and their manifests | `artifacts` of the lab; names Pending qualification |
| Raw evidence and restoration receipts | `runtime-evidence` and `runtime-state/run-transactions` of the lab, bound by the ledger |
| Reviews | `analysis-cache/cavalier-weekend-20261218/reviews` of the lab |
| Draft release notes | [SPRINT-08A-PLAYER-NOTES.md](SPRINT-08A-PLAYER-NOTES.md) |
| Play sheet | [SPRINT-08C-PLAY-SHEET.md](SPRINT-08C-PLAY-SHEET.md) |
| Metered time before freeze | Sprint 04 123.03 min, Sprint 05 101.62 min, Sprint 06 154.62 min, Sprint 07 109.45 min. The lab checkpoint tracks outstanding reservations and additional timed checks. |
