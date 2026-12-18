# Sprint 05A · Order of the Sword

Draft branch `codex/kmc-cav-draft-sword`, from `93ca4f01`. Offline work only: nothing here has run in the game. The class stays hidden.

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
  - `MountedPatchController.MountOf(rider)` names the mount a unit rides now, from the pair that owns it.

## Contract map

| ID | Behaviour and native contract | Offline evidence (`Test-CavalierSword.ps1`) | Needs the game |
| --- | --- | --- | --- |
| C05A-1, Challenge | In the about-to-trigger step of `RuleAttackRoll` by the cavalier against its live mark, a temporary morale modifier of 1 + L/4 on `AdditionalAttackBonus`, while `MountOf` names a mount. It ends with the roll. Attacks of opportunity and ranged attacks are attack rolls too. | Rules at levels 1 to 20. Genuine attack rolls at 1, 3, 4, 8, 19 and 20: no mark, the mark, another foe, the mount's own attack, each other pair state, mounting again, another rider's mount, a stronger morale bonus, mark ended. | The bonus on real rolls in both combat modes, gone after a real dismount. |
| C05A-1, By My Honor | An ordinary morale modifier of +2 on the chosen `Save*` statistic while `UnitAlignment.Value` is the chosen alignment. Refreshed by `IAlignmentChangeHandler`, `IUnitGainFactHandler` and `IUnitLostFactHandler`, because the choices arrive after the feature in the same level-up. Morale does not stack in `ModifiableValue`. | Genuine statistics, alignment, event bus and `RuleSavingThrow`: all three saves, all nine alignments, return, a choice taken back, a choice changed, feature lost, another unit's change, a higher morale bonus before and after, another bonus type. | The two choices on the level-up screens, Back, retraining, the character sheet, save and load. |
| C05A-2, feat | `CavalierMountedFeatSelection` is the native selection with its own `IFeatureSelection.CanSelect`: the mounted feats under native prerequisites; the native fighter list only when no mounted feat can be taken. Not obligatory, as the native combat pick, so a slot with nothing to take never blocks. | Genuine `LevelUpState` and `SelectFeature`: no rank, each stage of known feats, all known, one withdrawn, no dead end, a saved pick dropped on a rebuilt preview, the nested native list. Missing feats are reported and registration continues. | The real screens, including the text of the closed combat pick, and retraining. |
| C05A-2, damage | In the about-to-trigger step of `RulePrepareDamage`, `WeaponDamage.AddBonus` with the current mount's Strength modifier, for the one attack `CavalierChargeEffects.IsQualifying` knows and only for that attack's own `MeleeDamage`. `RuleCalculateDamage` multiplies `Bonus` by the critical modifier afterwards. | The product's strike scope and transpiled call site, genuine damage rules, maximized dice: hit 12, critical 24, miss, ordinary attack, a second damage rule, changed Strength, dismounted, feature lost. A stand-in for a capstone gives 24 and 36 at ×2, 36 and 48 at ×3. At level 20 with every term: (8 + 20 + 3 + 4) × 2 = 70. | A real charge, a real Pounce, the log, and the two real capstones once 04B and 04C are merged. |
| C05A-3 | The mark is the ordinary Challenge mark, so its effects, limits and cleanup are unchanged. The bonuses apply while the mark buff's own `MechanicsContext.SourceAbility` is the Knight's ability. +C is a temporary untyped modifier on the attack roll and on that attack's weapon statistics; +4 goes into `RuleAttackRoll.CriticalConfirmationBonus`. | Both pools through the native cost and restore; neither challenge can start beside the other's mark; interruption of an illegal queued cast; attack, damage, confirmation with and without the +4; another foe, another cavalier, low and changed Charisma, mark ended, a later ordinary Challenge, feature lost. | The swift action, one use spent by a real cast, combat end, death, rest, save and load with the pool at 0 and at 1. |

## Decisions

- **Negative mount Strength counts.** The tabletop rule adds the mount's Strength *modifier*, so a weakened mount lowers the damage. The engine still deals at least 1. Knight's Challenge says "Charisma bonus, if any", so it is never negative.
- **Knight's damage covers weapon attacks**, melee and ranged. The ordinary level bonus stays melee only, as before. Both attack bonuses cover every attack roll.
- **Any alignment may be sworn**, also one the character does not have yet; the choice screen says so.
- **The +4 to confirm cannot carry its type.** The native field is a plain number, so a second circumstance bonus to confirmation rolls from another source would add to it.
- **A mounted feat is offered here only while the fighter's list offers it.** Mounted Combat's service withdraws a feat whose rule is not in effect from that list.
- **The bonus feat is not limited to the class path's other picks.** It is a separate slot, as the charter asks.

## Effect on existing fixtures

Almost every native Cavalier scenario builds its riders in this order. From level 2 they now receive two more choices (the fixture builder takes the first legal one by identity: lawful evil and Reflex, so a lawful good fixture rider gets no save bonus), one bonus feat at 8, and a mounted rider's attack rolls against its mark rise by B. Recorded attack totals from Sprints 02 to 04 do not include that.
