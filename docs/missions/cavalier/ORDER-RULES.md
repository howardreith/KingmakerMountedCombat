# The Cavalier's orders: what is a rule, what is a limit

Record of KI09C (2026-12-31, corrected 2027-01-02). It answers the open order notes one by one from the product's own checks. **No rule changed:** every note is either the documented rule or a choice for the owner.
Commit `7f7b02550` added this table and changed documents only; its correction adds offline cases, no product code. The branch also carries the product repairs of the Lion (KI09A) and of Steal Glory and the Shroud (KI09B), which have their own records.
"Checked by" names a script that runs offline on the built mod; "game" names a recorded native plan. Which build each result belongs to is listed under [Builds](#builds).

| Question | What happens | Why | Checked by |
| --- | --- | --- | --- |
| Blaze of Glory, Charisma modifier 0 or +1 | One round of +10 feet. In turns the cast spends his standard action and leaves his move and an unused swift action, and the round is over when his next turn starts, so it cannot help a charge. In real time too his standard action is back only about when the round ends: no more than the length of the cast remains | One round per point of Charisma modifier, at least one; using it costs the standard action of his turn | `Test-CavalierBlaze.ps1`: Charisma 6, 10, 12 and 18 give 1, 1, 1 and 4 rounds and nothing after them; in turns the round is over at his next turn with Charisma 6, 10 and 12, and lasts into it with 14 (feet, and the attack bonus of a charge). Real time is read from the game's code. Never played with a modifier below 4 |
| Blaze of Glory, longer | A charge in a later turn has the bonus once, mounted or on foot, and never beside Cavalier's Charge a second time | The two bonuses do not add up | the same script, +4 and never +6; game: `flame-blaze` (4 rounds) |
| Blaze and difficult terrain | Mounted: the charge may be ordered while Blaze lasts, with full range and pace; without Blaze it is refused. On foot: the game refuses to start the charge there | The refusal is the game's rule about starting, not a cost of moving | Mounted: the same script, ranges of 100, 50 and 120 feet, and the mod's own decision about the order in turns: with the mount, the rider or both on such ground it is refused again in the next turn with Charisma 10 and allowed with 14. The recorded `flame-blaze` shows range and pace; it is older (20 December) than the rule that refuses a mounted charge there (`353e8e79d`, 25 December), so it says nothing about the refusal. On foot: read from the game's Charge ability ([07B](SPRINT-07B-BLAZE.md)); no script and no game has tried it |
| Flame, a running chain after a load | It comes back with its own mark and its count, if the saved fight holds both fighters. Without that mark or that fight it ends: no count, no penalty, no bonus on another foe | The mark of a continuation is saved only while the cavalier and its foe both fight. A paid Challenge also survives while only one of them fights, if the saved fight holds that one, and while neither does | `Test-CavalierGlorious.ps1`, C07A-4, Q11.mark and KI09C1: both fighting, the cavalier alone, the foe alone, nobody; with and without the saved fight |
| Flame, an unused offer after a load | It comes back **without** a live mark, since the foe has fallen: same foes, same count, same end, with the cavalier in the saved fight. A live mark beside it, other foes, another count or a later end discards it | The offer exists only between two marks | the same script, C07A-4 and Q11.mark |
| Spent uses after a load | The daily Challenge stays spent once, whether the chain lives on, ends, has lost its saved fight, or waits as an unused offer; so do the three uses of a fight | A continuation costs a swift action and no additional daily use, and a load gives nothing back, neither a use nor the swift action of the opener or of a continuation | the same script, KI09C1; `Test-CavalierBlaze.ps1`, "a load gives none of the three once-per-combat uses back", and KI09C1 with the three features that own the uses read back too |
| Canine Ferocity | +4 on the free trip of the dog's bite. An animal without a trip attempts none, and no other maneuver or feat replaces it | Trip is the one maneuver a ridden dog has in turns | `Test-CavalierPaw.ps1`, C06B-4, each of the eleven animals; game: `paw-l15`, `paw-base` |
| Danger Ward | One reroll at +4 for one failed save. Never a third die, also not beside Lion's Call | "Rolled twice already" is the game's own second die | `Test-CavalierPaw.ps1`, C06B-2 and C06B-3; game: `paw-l15`, `paw-turns` |
| A ward whose cavalier lost the ability | It answers nothing, spends nothing and lends its switch to nobody. It leaves with its own minute. A consent given to it does not pass to a new ward | Its grant is gone; a second, valid ward on the same person is untouched | the same script: lost, relearned, retrained, dismissed, and a valid ward of another cavalier beside it |
| The switch of a ward on the action bar | The switch itself goes with the last ward. Its place on the bar is emptied when that character is next selected; until then it can stay, also in a save | The game clears a bar only when it shows it | The switch: `Test-CavalierPaw.ps1`, "after one minute the ward ends and takes its toggle with it". The place: the game's `UnitUISettings`, read. Before the mod is removed from a save, the preparation names such a place and asks to select the character once ([08C](SPRINT-08C-VERDICT.md)) |
| Tactician: end of a share | Only this mod's share ends. A feat of the recipient's own, or from another source, stays | One holder carries the shared feat and hands it on; an independent owner is never adopted | `Test-CavalierTactician.ps1`; game: the sharing runs of [Sprint 03](SPRINT-03-REPORT.md) |
| Tactician and Banner: dispelling | A targeted dispel takes neither: they are not from spells. A dispel cast at a point can end the Banner's area, as it ends the Aura of Courage | The game's own rules for buffs and for areas | `Test-CavalierBanner.ps1` for the targeted one. The area is read from the game's code and was never played |
| A feat given to the companion itself during its share | It is the companion's own at once and stays when the share ends | An independent grant takes the one fact over | `Test-CavalierTactician.ps1`, KI09C3, the product's own hook on the game's call, and a model of the rules; not played with another mod |
| A feat its master gets during the companion's share | Only a master with an ability that shares feats with the companion passes it on (in the game alone: Sacred Huntsmaster). Learned by level-up or class: the companion has it as soon as its share ends. Given by a cheat or another mod, without a source of the game: at the first load, area change or level-up after that share has ended, if the master still has the feat then. One that falls into the share does not count. Lent for a time: this mod passes nothing on, but the game's own sharing copies even such a feat when it is next turned on | The share's end repeats only what the game itself would have given for good | the same script: KI09C3 with the product's own end of a share, for a learned and for a given feat; the later time from a model of the rules, KI09C3, F1 and R3.1; the limit is recorded in [03A](SPRINT-03A-TACTICIAN.md); not played with another mod |
| Mounted Mastery on a weakened mount | The mount's negative Strength modifier lowers the charge's damage | The feature adds the modifier as it is, read when the blow lands | `Test-CavalierSword.ps1`, C05A-2: Strength 6 gives -2 |
| Knight's Challenge, +4 to confirm | On the confirmation roll only, on top of whatever is there. Its text calls it a circumstance bonus | The game keeps one plain number for this roll, without types. So a second circumstance bonus would add up too; no such case is known or tested | the same script, C05A-3; game: `sword-l20`, 4 over the same rider's own bonus on two other attacks |
| Another effect's multiplier on the capstone's blow | It depends on when it is written, and whether it differs from the blow's own (the weapon's critical multiplier on a confirmed critical, none on a hit). A different one that is there when the damage is worked out stands alone: the capstone's is left out, and the mod's log says so. Written earlier and cleared by the target's immunity to critical hits: the capstone applies. Written after the damage is worked out: the damage keeps the capstone's multiplier, and the other number only stands beside it. The same number as the blow's own is no conflict: the capstone applies | The capstone's and another effect's multiplier are never multiplied or added to each other | `Test-CavalierSupreme.ps1`; the case of the same number is read from the code; [04B](SPRINT-04B-SUPREME.md) |
| Mounted Mastery, Knight's Challenge and another multiplier on one blow | A weakened mount's -2 is part of the sum, the Knight's +4 confirms the critical, and then the capstone multiplies once, or the other effect's multiplier stands alone | The rows above, together | `Test-CavalierSword.ps1`, KI09C4, both capstones: 29 x 3 or x 4, and 29 x 7 beside another effect's x7. Not played |

## Level 20: built, not played

Every level 20 run so far (`supreme-l20`, `gendarme-l20`, `sword-l20`) has a cavalier that the test builds level by level with the game's own level-up, on a disposable copy, against chosen foes. None
comes from a campaign played to level 20. These runs prove the rules at level 20; they do not prove how a long campaign, its equipment and its other mods behave there.

## Choices for the owner

None of these is a defect. Each would change an ability, so none was made here.

1. **Blaze of Glory at Charisma modifier 0 or +1** cannot help a charge in turn-based combat. It could last until the end of his next turn instead.
2. **Blaze of Glory on foot** could lift the game's refusal to start a charge in difficult terrain.
3. **Canine Ferocity** could help a dog's bull rush too. That action would first have to be admitted in the shared turn.

## Not shown

- Blaze of Glory in a game: a Charisma modifier below 4, a mounted charge ordered on difficult ground since the rule that refuses it otherwise, any charge in turns after a short one, a charge on foot started in difficult terrain.
- A live Flame chain through a save and a fresh start in a game: the temporary foes of the test plans cannot be kept in a save. The checks above write and read it with the game's own save settings. What is left of a swift action is saved with the fight's fighters, outside these checks; they show that the order's own load changes nothing about it.
- A dispel at a point on the Banner, and a feat from another mod during a share, in a game.
- The emptying of a vanished switch's place on the bar: the mod names such a place; that the game then clears it was read, not checked by these scripts.

## Builds

Offline, on 1 and 2 January 2027, on the development machine, no game started: the seven scripts named above ran on this branch's build and, unchanged, on the product of released main `c24da019b`. Both results and both DLLs are in [order-checks.txt](../../evidence/known-issues-2/order-checks.txt).

**No recorded game was repeated for this table.** Each belongs to an older build, which is part of this branch's history:

| Recorded plan | Source | DLL SHA-256 |
| --- | --- | --- |
| `flame-blaze` (`cav07-plan-flame-blaze-02`) | `69670465` | `633ca4e0f51dcfdf902e7c70d8f2a1e4999906e92695a59e716baaf4b851b4c8` |
| `paw-l15` (`cav06-plan-paw-l15-02`) | `4b9fb911` | `5b3637bfe22506de0d180bc830b95cbc477996eb3b1fd36297389e5fe3767e80` |
| `paw-turns` (`cav06-plan-paw-turns-01`) | `0901af26` | the same |
| `paw-base` (`cav06-plan-paw-base-03`) | `9b8744d7` | `bf49a094c33a0bc17138976d4df4427011335acf173600eabd348b4db94009f5` |
| `sword-l20` (`cav05-plan-sword-l20-01`) | `e233e315` | `4a87f7e30c5045f210a8204883951f99de211f7d6d468aed883549ea9202e65c` |
| `supreme-l20`, `gendarme-l20` (`cav04-plan-supreme-l20-03`, `cav04-plan-gendarme-l20-02`) | `eec0e7ef` | `bdab1a58eea1fc585a35284a50aa207a58adb16e1af3ee383cc6c0d4678d5ea6` |
| The sharing run of Sprint 03 (`tactician-share-04`) | `bb58d58e` | begins `de9f5e32`; the whole value is not in the report |
| Tactician in combat (`tactician-combat-01`) | `afcfd8c6` | `f554fa30a0d6418edc70d45149563373feadccd03e425555c91d6c71934e31a3` |
| Tactician's life and swift action, the Banner's aura (`tactician-life-02`, `tactician-swift-02`, `banner-aura-01`) | `39f73a46` | `59e16dd9d0a796a6e5941346ea8cf0f06c5fe324506d457333cdd1fd2116a5ac` |

The sharing run passed in a form that its present reader no longer accepts ([08C ledger](SPRINT-08C-LEDGER.json)); it shows what that build did then.
