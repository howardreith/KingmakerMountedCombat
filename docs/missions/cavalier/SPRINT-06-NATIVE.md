# Sprint 06 · Native milestone

20 December 2026. Codex took over development from Claude. Separate Codex reviewers examined the changes. The class stays hidden.

**The four Sprint 06 plans have passed in the real game, with exact restoration of every attempt.** They passed on two builds of the product; the section after the runs says which passes stand for the one to integrate. They cover the Order of the Shroud (06A) and the Order of the Paw (06B).

| | |
| --- | --- |
| Source | `0901af26`, `0d242bac` and `4b9fb911` (one DLL; only lab scripts and documents differ); `aefc019e`; `9b8744d7` |
| Candidate gates | 29 steps in 19.4 minutes (completed), 29 steps in 18.6 minutes (completed), 29 steps in 19.2 minutes (completed), 38 steps in 23.6 minutes (completed), 15 steps in 14.4 minutes (completed) |
| DLL | `5b3637bfe22506de0d180bc830b95cbc477996eb3b1fd36297389e5fe3767e80` (`0901af26`, `0d242bac` and `4b9fb911`), 10,418,688 bytes (67,072 below 10 MiB); `2d74afc46047d9d2679cae5b2cbb10c17091fb7a975b98fe2c112ca8bb39be38` (`aefc019e`), 10,423,808 bytes (61,952 below 10 MiB); `bf49a094c33a0bc17138976d4df4427011335acf173600eabd348b4db94009f5` (`9b8744d7`), 10,423,808 bytes (61,952 below 10 MiB) |
| Diagnostic packages | `abf7c66a9eff7a5f47a328f2f8fd84d300dfa2daf4c4237d301e32a0a8ae5d8b` (`0901af26`), `60f01143a7340fc7a0087d738d7b0668176681b6db7b8da5cb9b64e0262418fd` (`0d242bac`), `cadebf00aeff59f66ad303096268d3e67b0d694f14df9010c803264e52b434de` (`4b9fb911`), `875110c269207b7644bde4fd44cf87a7c3354d5c72f63aa3303546f7effdec0d` (`aefc019e`), `bbe33511cb054864d00d5838c6e89e3ccb2193bcd042b8425921b30bc2ab6068` (`9b8744d7`) |
| Ledger | `cavalier-sprint06-20261219`, 154.62 of 180 minutes |

## Native runs

Batches `milestone06`, `milestone06b`, `milestone06c`, `milestone06d` and `milestone06e`, isolated copy of the read-only foundation `cav02-foundation-horse-01`, the installed mod set. 4 of 8 attempts passed. Dice that decide a case are declared in the plan and marked in the record; weapon dice are the game's.

| Run | Build | Final | Steps / events | Game result |
| --- | --- | --- | --- | --- |
| `cav06-plan-shroud-l15-01` | `0901af26` | **FAIL** | 48 / 260 | `abe1823f16e61680...` |
| `cav06-plan-shroud-l15-02` | `0d242bac` | **PASS** | 59 / 324 | `9bdd6f25ba5e6e39...` |
| `cav06-plan-paw-l15-01` | `0d242bac` | **FAIL** | 58 / 302 | `a3ae8d3b1491d977...` |
| `cav06-plan-paw-l15-02` | `4b9fb911` | **PASS** | 58 / 317 | `e4561f0eec46acef...` |
| `cav06-plan-paw-turns-01` | `0901af26` | **PASS** | 38 / 121 | `a9bfe7e83c0d8574...` |
| `cav06-plan-paw-base-01` | `4b9fb911` | **FAIL** | 13 / 43 | `2719183598166533...` |
| `cav06-plan-paw-base-02` | `aefc019e` | **FAIL** | 33 / 186 | `368778705ecea4f6...` |
| `cav06-plan-paw-base-03` | `9b8744d7` | **PASS** | 33 / 194 | `4c957574b80f1069...` |

The failed attempts stay failures:

- `cav06-plan-shroud-l15-01`: The lab's arrangement, not the product: the marked skeleton had to step 0.28 m to reach the distant ally. That step left the rider's reach, provoked him and so spent his opportunity before the blow, and afterwards the skeleton stood too far away for the next step of the plan. The ally now stands inside the skeleton's reach, and the reader asks for the rider's threat at that blow.
- `cav06-plan-paw-l15-01`: The reader's assumption, not the product: the game played all 58 steps, but the reader expected the native parts of a maneuver bonus. For a trip inside a weapon attack the installed Proper Flanking 2 replaces that rule and takes the attack bonus of the bite. The bonus of 4 from Canine Ferocity was there, once. The reader now accepts either base and nothing else.
- `cav06-plan-paw-base-01`: A fault of the product, older than the Cavalier: the native retraining rebuilds the rider's view without a parent, and the mod refused to mount such a rider, because it holds his view's place among its siblings and a view without a parent has none. Corrected in `e4b8cc84` and `aefc019e`: before the pair is joined, such a view gets the parent native leaves out. The plan was repeated on the corrected product.
- `cav06-plan-paw-base-02`: Game PASS (33 steps, 186 events), reader and overall FAIL on command 74. The rider mounted the new dog. The pair approached about 1.50 m. The first swing came 1.277 seconds after the order, with 5.2 seconds on the standard clock. The reader expected 4.723 because it counted the approach. The native paired command restarts TimeSinceStart at the attack. The old trace did not record that value, so this failure stands.

### The product to integrate

The tested source is `9b8744d702af984f84d8c2f1e82db48643b2a331`, with the DLL `bf49a094c33a0bc17138976d4df4427011335acf173600eabd348b4db94009f5`. The clean Windows Candidate gate passed 15/15 in 14.41 min.

`cav06-plan-shroud-l15-02`, `cav06-plan-paw-l15-02` and `cav06-plan-paw-turns-01` passed on earlier product bytes, before the final Cockatrice and mounting corrections and the observer for the native attack clock. The original observations stand under plans06-codex-r07 and review06_clock. Only the stationary Paw L15 attack had more than one swing. The residual on that swing was 0.040 seconds.

`cav06-plan-paw-base-03` passed on the product to integrate. Its game record has SHA256 `4c957574b80f1069315354dadd65a97c2e559ee7f7ded26bb25fc62ae4ff1f88`. The display and package preview passed in 254 seconds. The guarded run took 140 metered seconds on the same build, MVID `c2e03eb9-8d59-457a-ad97-9fb77654812a`.

Native retraining replaced dog `27af6e14-84d7-413f-9c13-ea88fdc2f195` with `12298e49-0e8f-45a5-9eb3-db5d53f3ef97`. The mounted pair named the replacement and the retrained rider. The dog dealt 11 damage in the trip step and 11 when the target stood. The finish recorded zero mounted pairs, marks and pending orders. The mode and automatic turn-end setting were restored.

The first swing of mounted command 74 came 1.294 seconds after the order. Its native attack clock read 0.797 seconds. The three swings left 5.203, 3.191 and 1.192 seconds of standard cooldown at attack ages 0.797, 2.809 and 4.808. The first payment and both later observations agree with one six-second cost.

The final experiment uses a new declared batch, milestone06e, with the same plan text. The observer added in 9b8744d7 measures the native attack clock, preserves the 0.3 second tolerance and checks that later swings never pay again. The independent source decision is archived under codex-lead/reports as review06_clock, SHA256 8cee615d5a8c3cacf20b4d8dae489da841034dce1a32d598957fcd77a2ba03c4.

## What each plan shows

These are the plans' own case names; a reader checks each against the recorded events.

**`shroud-l15`** (`cav06-plan-shroud-l15-02`)

- C06A-1 he has 4 on attacks against the marked undead inside the minute, and none against an unmarked undead, a marked living foe or after the minute
- C06A-1 Spiritual Shield adds 4 deflection against the marked undead, still after the minute, and none against an unmarked undead or a marked living foe
- C06A-2 damage reduction holds before the challenge and for another fighter, and is ignored against the marked undead
- C06A-2 against an unmarked undead his own alignment overcomes the reduction that good overcomes and no other, and a marked living foe keeps all of it
- C06A-3 a melee hit of the marked undead on him gives one opportunity attack with 2 on its roll and spends his opportunity
- C06A-3 a hit on an adjacent ally gives one too, and a hit on an ally who stands away gives none
- C06A-3 with his opportunity spent there is none, and that ordinary opportunity attack has no bonus
- C06A-3 his deflection counts once on a roll to confirm against him, and an ally has none
- C06A-3 neither he nor another of the party makes another opportunity attack in the whole run
- Q08 a Gendarme of the order has the same attack bonus, deflection and damage against his own marked undead

**`paw-l15`** (`cav06-plan-paw-l15-02`)

- C06B-1 the ridden dog has 4 dodge against every attacker while it threatens the mark, and none while the mark is out of its reach
- C06B-4 the dog's tripping bite has 4 more from Canine Ferocity and succeeds with a die that fails without it
- C06B-4 the rider's own Mighty Charge trip has no part of it
- C06B-4 he has the bonus mounted feat
- C06B-4 Giant Slayer adds 7 against his mark once it is two sizes larger than he, multiplied by a critical hit, and nothing against a Medium mark or another large foe
- C06B-2 each ward is a standard action and one daily use, and reaches him and every ally within 30 feet for a minute
- C06B-2 an ally who has not turned his reaction on fails with one die and keeps ward and action
- C06B-2 each of the three wards rerolls the first failed save of its kind once at 4 more, for him and for an ally
- C06B-2 the second die counts even if it is worse, and the spell takes effect once
- C06B-3 the reroll costs the recipient an immediate action, and a second failed save within six seconds is not answered and costs nothing
- C06B-3 six seconds later the next ward answers again
- C06B-2 a spent ward cannot be given again

**`paw-turns`** (`cav06-plan-paw-turns-01`)

- C06B-2 in turn-based combat each ward costs the standard action of his turn and reaches him and the ally for ten rounds
- C06B-2 in a hostile's turn each ward rerolls the first failed save of its kind once at 4 more, for him and for an ally
- C06B-3 the immediate action is owed at once, and while it is owed a second failed save is not answered
- C06B-3 the debt is paid with the swift action of the next turn, once, and the next ward can answer after it
- C06B-3 on a turn after a round without a reroll the swift action is free

**`paw-base`** (`cav06-plan-paw-base-03`)

- Q09 the retraining keeps the order and its abilities, takes the Gendarme away and brings another Riding Dog
- C06B-2 a ward of the Gendarme's grant no longer answers after the retraining, and costs nothing
- C06B-2 the base Cavalier's own ward answers once the ally agrees again, at 4 more and for his immediate action
- C06B-1 the new dog has 4 dodge while it threatens the mark
- C06B-4 the new dog's tripping bite has Canine Ferocity, and the base Cavalier has Giant Slayer

Two of these names need a word more:

- **The distant ally (`shroud-l15`, C06A-3).** That the Cavalier threatened the mark when it hit the distant ally is concluded from the places, his remaining opportunity and his later ordinary opportunity attack on the same ground. The record holds no direct reading of his threat in that frame.
- **The spells against Danger Ward (`paw-*`, C06B-2).** They are spells the hostile really casts, with its Charisma raised by 40 so that the first die fails by the difficulty class and not as a natural 1.

## What remains open

Not shown in the game, by the plans' own account:

- `shroud-l15`: a ring of protection, a type that changes, a mark that ends early, energy, incorporeal foes and immunity, the mount's own attacks, a neutral rider, a ranged or touch hit, turn-based combat, a confirmed critical
- `paw-l15`: the dodge bonus after a dismount, a second cavalier's ward, a ward that expires, a save rerolled by something else, a recipient outside 30 ft, the dog as recipient of a spell, both capstones
- `paw-turns`: a reaction in the recipient's own turn, a change of mode with a debt, the Mounted Combat check in contention for the same action
- `paw-base`: a retraining out of the order or of the mount

Besides these: saving and loading with a ward, a debt or a mark running; the Shroud's reaction during the rider's own automatic full attack; a charge of the Paw against a much larger mark; the combat log and the choice screens as a player sees them. Sprint 08 plans some of these.

Of the correction of mounting (`aefc019e`), two things rest on offline tests and the native code only: a change of lighting while a retrained rider is mounted, and mounting after a change of area by a hired or story companion. Neither has been shown in the game. The native plan starts retraining dismounted. The previous attachment lease and ordinary parented path have separate source and offline checks. This run cannot demonstrate a live mounted replacement. The temporary hostile group in these plans cannot be kept in a save. The combat menu may allow saving (Sprint 02A). C06B-3 still needs a reviewed persistent encounter for a live cold reload.

## Reviews

Codex, read only: 06A accepted in round 2 (`shroud-codex-r02`), 06B in round 5 (`paw-codex-r05`); the orders' patch policy in `orderpolicy-codex-r01`. The plans, their readers and the joined product in `plans06-codex`: `r01` changes required; `r02` changes required; `r03` accepted; `r04` accepted with small findings; `r05` accepted with small findings; `r06` changes required; `r07` accepted. Briefs, reviews and event streams are kept outside the repository in `analysis-cache/cavalier-weekend-20261218/reviews/`.
