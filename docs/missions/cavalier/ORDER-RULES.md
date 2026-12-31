# The Cavalier's orders: what is a rule, what is a limit

Record of KI09C (2026-12-31). It answers the open order notes one by one from the product's own checks. **No code changed:** every note is either the documented rule or a choice for the owner.
The checks named here run offline on the built mod; "game" names a recorded native plan. The text of each ability says the same as this table.

| Question | What happens | Why | Checked by |
| --- | --- | --- | --- |
| Blaze of Glory, Charisma modifier 0 or +1 | One round of +10 feet. In turn-based combat it is over before his next turn, so it cannot help a charge there; in real time a charge within six seconds has it | One round per point of Charisma modifier, at least one; using it costs the standard action of his turn | `Test-CavalierBlaze.ps1`: Charisma 6, 10, 12 and 18 give 1, 1, 1 and 4 rounds and nothing after them |
| Blaze of Glory, longer | A charge in a later turn has the bonus once, mounted or on foot, and never beside Cavalier's Charge a second time | The two bonuses do not add up | the same script, +4 and never +6; game: `flame-blaze` (4 rounds) |
| Blaze and difficult terrain | Mounted: full range and pace. On foot: the game refuses to start the charge there | The refusal is the game's rule about starting, not a cost of moving | the same script, 100, 50 and 120 feet; game: `flame-blaze` |
| Flame chain after a load | Chain and unused offer come back with the mark they belong to. Without the mark both end. No spent use comes back, and no other foe takes a bonus | The mark is saved only while its caster and its foe are both in the fight | `Test-CavalierGlorious.ps1`, C07A-4; `Test-CavalierBlaze.ps1`, "a load gives none of the three once-per-combat uses back" |
| Canine Ferocity | +4 on the free trip of the dog's bite. An animal without a trip attempts none, and no other maneuver or feat replaces it | Trip is the one maneuver a ridden dog has in turns | `Test-CavalierPaw.ps1`, C06B-4, each of the eleven animals; game: `paw-l15`, `paw-base` |
| Danger Ward | One reroll at +4 for one failed save. Never a third die, also not beside Lion's Call | "Rolled twice already" is the game's own second die | `Test-CavalierPaw.ps1`, C06B-2 and C06B-3; game: `paw-l15`, `paw-turns` |
| A ward whose cavalier lost the ability | It answers nothing, spends nothing and lends its switch to nobody. It leaves with its own minute. A consent given to it does not pass to a new ward | Its grant is gone; a second, valid ward on the same person is untouched | the same script: lost, relearned, retrained, dismissed, and a valid ward of another cavalier beside it |
| The switch of a ward on the action bar | It leaves the bar when the last ward ends | The game's own bar empties a slot whose ability is gone | native `UnitUISettings`, read; "after one minute the ward ends and takes its toggle with it" |
| Tactician: end of a share | Only this mod's share ends. A feat of the recipient's own, or from another source, stays | One holder carries the shared feat and hands it on; an independent owner is never adopted | `Test-CavalierTactician.ps1`; game: the sharing runs of [Sprint 03](SPRINT-03-REPORT.md) |
| Tactician and Banner: dispelling | A targeted dispel takes neither: they are not from spells. A dispel cast at a point can end the Banner's area, as it ends the Aura of Courage | The game's own rules for buffs and for areas | `Test-CavalierBanner.ps1` for the targeted one. The area is read from the game's code and was never played |
| A lasting feat given to the cavalier during a share by a cheat or another mod | His companion gets it at the next load, area change or level-up, not at once | The game hands feats to a companion only at those moments | the recorded limit of [03A](SPRINT-03A-TACTICIAN.md); not played with another mod |
| Mounted Mastery on a weakened mount | The mount's negative Strength modifier lowers the charge's damage | The feature adds the modifier as it is, read when the blow lands | `Test-CavalierSword.ps1`, C05A-2: Strength 6 gives -2 |
| Knight's Challenge, +4 to confirm | On the confirmation roll only, beside every other bonus there | It has no type, so it adds to typed ones | the same script, C05A-3 |
| Another mod's multiplier on the capstone's blow | The other one stands, the capstone's is left out, and the mod's log says so | Two multipliers are never combined by guess | `Test-CavalierSupreme.ps1`; the order is documented in [04B](SPRINT-04B-SUPREME.md) |

## Level 20: built, not played

Every level 20 run so far (`supreme-l20`, `gendarme-l20`, `sword-l20`) has a cavalier that the test builds level by level with the game's own level-up, on a disposable copy, against chosen foes. None
comes from a campaign played to level 20. These runs prove the rules at level 20; they do not prove how a long campaign, its equipment and its other mods behave there.

## Choices for the owner

None of these is a defect. Each would change an ability, so none was made here.

1. **Blaze of Glory at Charisma modifier 0 or +1** cannot help a charge in turn-based combat. It could last until the end of his next turn instead.
2. **Blaze of Glory on foot** could lift the game's refusal to start a charge in difficult terrain.
3. **Canine Ferocity** could help a dog's bull rush too. That action would first have to be admitted in the shared turn.

## Not shown

- A live Flame chain through a save and a fresh start in a game: the temporary foes of the test plans cannot be kept in a save. The checks above write and read it with the game's own save settings.
- A dispel at a point on the Banner, and a feat from another mod during a share, in a game.
