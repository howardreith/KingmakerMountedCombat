# Sprint 06B · Order of the Paw

Draft branch `codex/kmc-cav-draft-paw`, from the Sprint 04 charge stack and the order framework. Offline work only: nothing here has run in the game. The class stays hidden.

## What was added

- **Order module** (`Integration/CavalierPaw.cs`, rules in `Domain/CavalierPawRules.cs`), one row in `CavalierOrderBlueprints.Modules`. Both class paths get it through the order.
  - Level 1: the ridden dog's dodge bonus.
  - Level 2: Danger Ward, one ability with three standard-action variants and three pools of one use, three ward buffs and one reaction toggle.
  - Level 8: Canine Ferocity and the shared bonus mounted feat.
  - Level 15: Giant Slayer.
- **Shared reaction budget.** `MountedCombatDefensePolicy.EvaluateImmediate` and `CommitImmediate`, and `MountedCombatDefenseService.TrySpendImmediate(unit)`, let a class reaction spend the Swift action the Mounted Combat check spends. The check itself is unchanged.
- **Copied unchanged from the Sword draft `7b876a4b`:** `CavalierOrderBonusFeat.cs`, `CavalierChallengeBlueprints.cs` (its `DailyResource` builder), `MountedPatchController.MountOf`, the `CavalierClassGraph.BonusMountedFeat` field, the `Order.BonusMountedFeatSelection` identity, the bonus feat's text row and the two `CanSelect` calls in `Sprint8PaladinScenario.cs`. The Sword order itself is not here.

## Contract map

| ID | Behaviour and native contract | Offline evidence (`Test-CavalierPaw.ps1`) | Needs the game |
| --- | --- | --- | --- |
| C06B-1 | A global `RuleCalculateAC` handler on the rider's own feature. When the target is the KMC Riding Dog that `MountOf` names now, and `dog.IsEngage(mark)` is true for the rider's live mark, it adds a temporary dodge modifier of 1 + L/4 to the dog's `AC` for that one calculation. Nothing is ever placed on the dog, so dismount, death, replacement, recovery and respec leave nothing to clean up. | Genuine Armor Class rule at 1, 3, 4, 7, 8, 16, 20: no mark, no threat, rider threat alone, dog threatening another foe, any attacker, touch, flat-footed, each pair state, replaced dog, horse, another rider, mark ended and moved, retrained, stacking. | Real threat geometry of a ridden dog; level-up of a halfling on both paths. |
| C06B-2 | The cast puts one timed buff per recipient. On the recipient's own `RuleSavingThrow`, after the engine rolled it and before the asking effect reads it, the ward spends the immediate action, adds a temporary +4 competence modifier, rolls one raw d20 and writes `D20` and `StatValue` of the same rule. No rule is triggered. | Genuine saves and native spell action: pass, fail, natural 1 and 20, worse die, one save event, outcome applied once, dice history, log line. Recipients by range, sight, side and life; snapshot; one minute. Toggle default, opt-in, memory, uncontrolled ally. | The variants, buffs and toggle on screen, and the engine's own log order (below). |
| C06B-3 | Budget: off-turn it records the same `Owed` debt buff and pays at the unit's next native preparation; on its own turn it charges the Swift cooldown; in real time it charges six seconds and runs the same window buff. A save whose die is not the one native die the engine rolled for it is left alone. | Two recipients, two sources, expiry, opt-out, existing competence +2, +4, +6, rerolled, imposed and replaced dice, spent Swift, own turn, off-turn, mode change, debt paid once, contention with the check's debt, not yet acting, helpless, unconscious, outside combat. Save and load of one unused ward with 40 seconds left, its source, the debt and the remembered choice, through the game's own fact serialization. | A real save file; both modes in play; a reaction by the ridden dog itself. |
| C06B-4 | Ferocity: a global `RuleCalculateCMB` handler adds +4 to that dog's Trip only. Giant Slayer: `RuleCalculateWeaponStats` of the one attack gets a temporary `AdditionalDamage` modifier of L/2, so the weapon chunk carries it into every later multiplier. | The dog's native bite trip with the same die failing without and succeeding with it; rider trip and bull rush, other dog maneuvers, base CMB and size unchanged. Damage at 15, 16, 19, 20, size gaps 0 to 3, size changed, ranged, dog, critical, and both real capstones: 76 and 114, 114 and 160. | A real bite and trip from the saddle; a real charge against a much larger mark. |

## Which maneuver a ridden dog really has

| Route | Source | Playable while ridden |
| --- | --- | --- |
| Trip | `TrippingBite` (`f957b444…`), a fact of the native dog that the KMC Riding Dog copies, seen on the real Riding Dog in Sprint 5. `ManeuverOnAttack` attempts a free trip when a bite hits. | Yes, from level 1, with every bite that hits, also from the saddle and in both modes by code. The trip from the saddle is still to be seen in the game. |
| Bull Rush | `BullRushAction` (`7ab6f70c…`) comes only from the Improved Bull Rush feat (and Aspect of the Bear). The dog's own level-up picks feats from the native Basic Feat list and its Strength of 15 meets Power Attack and Improved Bull Rush. | Not in turn-based combat: the paired turn admits only Celestial Smite of a mount's own abilities (`IsMountOwnSwiftAbility`). In real time nothing found refuses it when the target is already in reach; it has never been observed. |
| Overrun | `OverrunAbility` comes only from the Mammoth's upgrade. | No. |

So the charter's fallback applies: the +4 is for trip, and the text says trip. **Owner decision, if wanted:** give the +4 to a dog's Bull Rush as well, which would first need that action admitted on the paired turn.

## Decisions

- **The dodge works against every attacker.** The order table says "+B dodge AC for ridden dog threatening mark", and C06B-1 names only conditions on the dog. Lion's row, by contrast, says "against mark".
- **Recipients include the cavalier**, as the shared rules say for party buffs, and pets and the ridden dog. They need not be conscious at the cast; an unconscious unit cannot react.
- **The toggle belongs to the ward.** A recipient the player controls gets it with the first ward, off, and loses it with the last. The choice is kept in the cavalier's own feature and returns with his next ward, so it is made once per companion. Retraining forgets it.
- **An ally the player does not control reacts by itself**, since nobody could opt in for it. A character with a toggle keeps its setting while confused or dominated. In the capital the game gives the player only the main character and his pet, so other companions count as uncontrolled there.
- **The ward shares the Swift action, not the feat's once-per-round use.** An immediate action on one's own turn and the feat's check later in the round remain possible, as the rules allow. A real-time reaction carried into turn-based combat is paid by the first prepared turn, as the feat's is.
- **Outside combat a ward can answer** (a trap); in combat not before the unit's initiative.
- **A pair's turn is one unit's turn** in the native turn controller. While that unit is the rider, a reaction by the dog borrows from the dog's next preparation.
- **A ward without its source is void**: the cavalier no longer has Danger Ward. A fallen cavalier's wards last their minute.
- **The save log.** The engine's own log and floating text read the first result before any unit's effect can answer, so the player sees "failed", then the ward's line with the new result.
- **An imposed die is not a roll.** A test that forces a save's die through `RuleRollD20.Override` will see the ward stay silent; force a high difficulty class instead.

## Deliberate breaks

Six, each rebuilt and restored; each failed the named checks: the rider's threat counting as the dog's; a rerolled, imposed or replaced die accepted; no off-turn debt; Ferocity on every maneuver of the dog; Giant Slayer without the size test; an untyped instead of a competence bonus.
