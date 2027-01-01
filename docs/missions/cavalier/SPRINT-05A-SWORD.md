# Sprint 05A · Order of the Sword

Branch `codex/kmc-cav-05-sword` on the Sprint 04 stack. Offline work only: nothing here has run in the game. The class stays hidden.

## What was added

- **Order module** (`Integration/CavalierSword.cs`, rules in `Domain/CavalierSwordRules.cs`), the first row of `CavalierOrderBlueprints.Modules`. Both class paths get it through the order.
  - Level 1: the mounted Challenge bonus.
  - Level 2: By My Honor, with one alignment choice (nine) and one save choice (three).
  - Level 8: Mounted Mastery and the bonus mounted feat.
  - Level 15: Knight's Challenge, a second swift ability with its own pool of one use.
- **Shared level 8 selection** (`Integration/CavalierOrderBonusFeat.cs`), built once by `Ensure` and kept on the graph for Order of the Paw.
- **Shared code touched:**
  - `CavalierChallengeBlueprints`: the daily pool and the mark ability are now two small builders that both challenges use.
  - `CavalierChallengeService.ShouldInterrupt` covers every ability that makes a mark, not only the first one.
  - Two more exact patches for the second step of a bonus feat: postfixes of the native `SelectFeature.Check` (`CavalierBonusFeatCheck`) and `FeatureSelectionState.CanSelectAnything` (`CavalierBonusFeatUnfinished`).
  - `CavalierBondInputs` also carries the companion service's own three mounted feats.
  - `MountedPatchController.MountOf(rider)` names the mount a unit rides now, from the pair that owns it.

## Contract map

| ID | Behaviour and native contract | Offline evidence (`Test-CavalierSword.ps1`) | Needs the game |
| --- | --- | --- | --- |
| C05A-1, Challenge | In the about-to-trigger step of `RuleAttackRoll` by the cavalier against its live mark, a temporary morale modifier of 1 + L/4 on `AdditionalAttackBonus`, while `MountOf` names a mount. It ends with the roll. Attacks of opportunity and ranged attacks are attack rolls too. | Rules at levels 1 to 20. Genuine attack rolls at 1, 3, 4, 8, 19 and 20: no mark, the mark, another foe, the mount's own attack, each other pair state, mounting again, another rider's mount, a stronger morale bonus, mark ended. | The bonus on real rolls in both combat modes, gone after a real dismount. |
| C05A-1, By My Honor | An ordinary morale modifier of +2 on the chosen `Save*` statistic while `UnitAlignment.Value` is the chosen alignment. Refreshed by `IAlignmentChangeHandler`, `IUnitGainFactHandler` and `IUnitLostFactHandler`, because the choices arrive after the feature in the same level-up. Morale does not stack in `ModifiableValue`. | Genuine statistics, alignment, event bus and `RuleSavingThrow`: all three saves, all nine alignments, return, a choice taken back, a choice changed, feature lost, another unit's change, a higher morale bonus before and after, another bonus type. | The two choices on the level-up screens, Back, retraining, the character sheet, save and load. |
| C05A-2, feat | `CavalierMountedFeatSelection` shows the fighter's own live list in the slot itself. `IFeatureSelection.CanSelect`, which the engine asks when a choice is made, replayed and committed, allows only a mounted feat while one can be taken. A feat with its own second list (Weapon Focus) is learned only with that second choice; the postfix of `SelectFeature.Check` holds it to the same rule. Such a feat is offered only if the engine's own check of that second list leaves something to take, and a second step once opened counts as unfinished until it is filled (postfix of `FeatureSelectionState.CanSelectAnything`). Not obligatory, as the native combat pick, so a slot with nothing to take never blocks. | Genuine `LevelUpController` actions, order, replay and commit over a substituted preview copy: every stage of known feats; Shield Focus learned before, after and between the two steps; Back on either choice; commit; an uncommitted level-up; a Mobility rank added later; a withdrawn feat; an empty list; another mod's object under a mounted feat's identity; Fencing Grace with its native prerequisites (Dexterity, Weapon Finesse, proficiency, a one-handed piercing Weapon Focus), with a weapon left, with none left, and with its last weapon taken by the same level's ordinary feat; the character unchanged before the commit and after the native cancel. | The real screens (the long list, its closed entries), automatic level plans and retraining. |
| C05A-2, damage | In the about-to-trigger step of `RulePrepareDamage`, `WeaponDamage.AddBonus` with the current mount's Strength modifier, for the one attack `CavalierChargeEffects.IsQualifying` knows and only for that attack's own `MeleeDamage`. The capstone multiplier stands only inside the native calculation that follows, so it always includes the bonus. | The product's strike scope and call site, genuine damage rules, maximized dice: hit 12, critical 24, miss, ordinary attack, a second damage rule, changed Strength, dismounted, feature lost. With each registered capstone and its installed seam at level 20: Supreme 24 and 36; Transfixing 36 and 48 with a separate unmultiplied 8; a negative modifier; a second confirmed swing of the same charge at 16. With every term: 35 × 2 and × 3; 35 × 3, and × 4 with the extra 8. | A real charge, a real Pounce and the log. |
| C05A-3 | The mark is the ordinary Challenge mark, so its effects, limits and cleanup are unchanged. The bonuses apply while the mark buff's own `MechanicsContext.SourceAbility` is the Knight's ability. +C is a temporary untyped modifier on the attack roll, and is added to the weapon damage in `RulePrepareDamage`, which every damage roll passes once whether or not an attack with a weapon delivered it. +4 goes into `RuleAttackRoll.CriticalConfirmationBonus`. | Both pools through the native cost and restore; neither challenge can start beside the other's mark; interruption of an illegal queued cast; attack, damage, confirmation with and without the +4; a bow; the two native steps of Hand of the Apprentice and Hand of the Acolyte (their blueprints are the same `AbilityDeliverProjectile` roll and `ContextActionDealWeaponDamage`); spell damage; another foe, another cavalier, low and changed Charisma, mark ended, a later ordinary Challenge, feature lost. | The swift action, one use spent by a real cast, a real thrown weapon, combat end, death, rest, save and load with the pool at 0 and at 1. |

## Decisions

- **Negative mount Strength counts.** The tabletop rule adds the mount's Strength *modifier*, so a weakened mount lowers the damage. The engine still deals at least 1. Knight's Challenge says "Charisma bonus, if any", so it is never negative.
- **Knight's damage covers every weapon damage roll** against the mark: melee, ranged, or thrown by Hand of the Apprentice. Spell damage is not weapon damage. The ordinary level bonus stays melee only, as before. Both attack bonuses cover every attack roll.
- **Any alignment may be sworn**, also one the character does not have yet; the choice screen says so.
- **The +4 to confirm cannot carry its type.** The native field is a plain number, so a second circumstance bonus to confirmation rolls from another source would add to it.
- **A mounted feat is offered here only while the fighter's list offers it.** Mounted Combat's service withdraws a feat whose rule is not in effect from that list.
- **The combat feats are listed in the slot itself.** The earlier draft nested the native combat pick in it. A nested pick could be opened first and filled after another feat had opened a mounted one, and the level-up window draws only two nested lists (`CharBFeatureSelector.FillData`), so a Weapon Focus inside it would have had no list for its weapon.
- **A combat feat chosen before another choice opens a mounted feat stays.** That order is legal: the character could not take a mounted feat when he chose.
- **A refused second step stays open.** None of the weapons can be taken and the level-up stays incomplete until the player goes back on one of the two choices. Only a feat learned between the two steps can cause this. Since the repair of KI10A2 the window shows every weapon of that list as blocked (`CavalierBonusFeatRow`, after the game's own question for each row), and the description of the bonus feat says what to do; after Back they are free again.
- **The bonus feat is not limited to the class path's other picks.** It is a separate slot, as the charter asks.

## Effect on existing fixtures

Almost every native Cavalier scenario builds its riders in this order. From level 2 they now receive two more choices (the fixture builder takes the first legal one by identity: lawful evil and Reflex, so a lawful good fixture rider gets no save bonus), one bonus feat at 8, and a mounted rider's attack rolls against its mark rise by B. Recorded attack totals from Sprints 02 to 04 do not include that.

## Review r01

Codex accepted C05A-1 and asked for four corrections. All four were confirmed against the native code and made.

| Finding | Cause | Correction | A check that fails without it |
| --- | --- | --- | --- |
| P2 combat fallback | `SelectFeature.Check` judges only the selection it fills, and `LevelUpController` replays in the order of choosing | the slot lists the feats itself; the second step of a two-step feat is held to the same rule | Shield Focus learned first, then Greater Shield Focus; Weapon Focus opened, then Shield Focus |
| P2 thrown weapon damage | `ContextActionDealWeaponDamage` builds its weapon statistics without an attack | the bonus joins the prepared weapon damage | the thrown weapon's 5 + 3 |
| P2 substituted capstones | the probe used its own multiplier | both registered capstones with their installed seam, and a second swing of the same command | Transfixing's 48 and separate 8 |
| P3 foreign identity | the feats were looked up by identity | the companion service hands over the objects it registered | feats it did not register, present in the library |

The other Order of the Sword rules were checked for the thrown-weapon assumption: the level 1 bonus and both Knight's attack bonuses act on the attack roll itself, and Mounted Mastery belongs to a mounted charge strike, which is always an attack with a weapon.

## Review r02

Codex accepted C05A-1 and C05A-3 and found one more way to lose the bonus feat. Confirmed against the native code and corrected.

| Finding | Cause | Correction | A check that fails without it |
| --- | --- | --- | --- |
| P2 a feat with an exhausted list | `BlueprintFeatureSelection.CanSelect` exempts a feat with its own list from the rank limit and never looks into that list; an unfilled second step with nothing to take does not hold up the level-up | the second list is asked before the feat is offered; an opened second step counts as unfinished until filled | Fencing Grace with Rapier already learned; the last weapon taken by the ordinary feat while the slot's Fencing Grace is open |
| P3 empty assertion | the check read a newly made character | the same level-up's own character is read before the commit and after the native `Cancel` | a test correction only |

When the fighter's list has nothing at all to take, the slot is still skipped, as the native one is. If the last weapon is taken by another feat of the same level, the player goes back on the slot and chooses another feat; the native replay then numbers the remaining second steps again, so the other feat's weapon may have to be confirmed once more. The stock fighter list has no feat with more than these two steps.

## Review r03

Codex accepted the order with one finding, in the tests only.

| Finding | Correction |
| --- | --- |
| P3 the Fencing Grace fixture lacked Weapon Finesse and proficiency, and used Shortsword, which is one-handed slashing here | the fixture has the native prerequisites and proficiencies, with Dagger as the piercing weapon without a focus; the feat is refused without Weapon Finesse and without the proficiency |
| Test remark: no unrelated exhausted list | an ordinary feat's Fencing Grace, left without a weapon by the bonus feat, does not hold up the level-up; widening the postfix's rule to every list fails this check |

## A patch that does not fit

Both patches of this order go through `CavalierPatchPolicy` (Sprint 04 exit review, F1; the rule is in `SPRINT-04B-SUPREME.md`). Another mod that changed one of the methods no longer stops Mounted Combat.

| Patch | Rule |
| --- | --- |
| `SelectFeature.Check` and `FeatureSelectionState.CanSelectAnything` | One group. The first refuses a second choice, the second keeps the level open until it is filled; the refusal alone could end a level without the feat. If one is lost, the other is taken back, and the slot's own list still follows its rule. |

`Test-CavalierSupreme.ps1` makes each of the two impossible in turn: exactly this group is left out, every other hook stays, the other mod's patch stays, and there is one log line. The same gate refuses a Cavalier patch that is registered outside the policy.
