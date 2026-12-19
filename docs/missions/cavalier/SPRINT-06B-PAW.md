# Sprint 06B · Order of the Paw

Branch `codex/kmc-cav-06-paw`, on the Sprint 06 stack. Corrected after Codex review r01 of the draft `6c826a0a` (below). Offline work only: nothing here has run in the game. The class stays hidden.

## What was added

- **Order module** (`Integration/CavalierPaw.cs`, rules in `Domain/CavalierPawRules.cs`), one row in `CavalierOrderBlueprints.Modules`. Both class paths get it through the order.
  - Level 1: the ridden dog's dodge bonus.
  - Level 2: Danger Ward, one ability with three standard-action variants and three pools of one use, three ward buffs and one reaction toggle.
  - Level 8: Canine Ferocity and the shared bonus mounted feat.
  - Level 15: Giant Slayer.
- **Shared reaction budget.** `MountedCombatDefensePolicy.EvaluateImmediate` and `CommitImmediate`, and `MountedCombatDefenseService.TrySpendImmediate(unit)`, let a class reaction spend the Swift action the Mounted Combat check spends.
- **One native patch:** a transpiler of `RuleSavingThrow.OnTrigger` (`PatchMethods.CavalierSaveTranspiler`). It wraps the rule's one read of `Dice.D20`, to know that die's own event, and adds one call after the rule sets `StatValue`. If another mod changed that body so that the two places do not stand there once and in this order, it is left alone with one warning: the mod starts, and Danger Ward rerolls no save ("A patch that does not fit" below).
- **Copied unchanged from the Sword draft `7b876a4b`:** `CavalierOrderBonusFeat.cs`, `CavalierChallengeBlueprints.cs` (its `DailyResource` builder), `MountedPatchController.MountOf`, the `CavalierClassGraph.BonusMountedFeat` field, the `Order.BonusMountedFeatSelection` identity, the bonus feat's text row and the two `CanSelect` calls in `Sprint8PaladinScenario.cs`. The Sword order itself is not here.

## Contract map

| ID | Behaviour and native contract | Offline evidence (`Test-CavalierPaw.ps1`) | Needs the game |
| --- | --- | --- | --- |
| C06B-1 | A global `RuleCalculateAC` handler on the rider's own feature. When the target is the KMC Riding Dog that `MountOf` names now, and the dog threatens the rider's live mark as a foe (`CavalierCockatrice.Threatens`: hostile, able to attack, native `IsEngage`), it adds a temporary dodge modifier of 1 + L/4 to the dog's `AC` for that one calculation. Nothing is ever placed on the dog, so dismount, death, replacement, recovery and respec leave nothing to clean up. | Genuine Armor Class rule at 1, 3, 4, 7, 8, 16, 20: no mark, no threat, rider threat alone, dog threatening another foe, any attacker, touch, flat-footed, a mark that becomes friendly and hostile again, each pair state, replaced dog, horse, another rider, mark ended and moved, retrained, stacking. | Real threat geometry of a ridden dog; level-up of a halfling on both paths. |
| C06B-2 | The cast puts one timed buff per recipient, bound to the grant of Danger Ward it came from. When the native save has its die and its statistic, and before any handler, log line or asking effect sees the result, the first ward that may answer spends the immediate action, reads the statistic with +4 competence for that save alone, rolls one raw d20 and writes `D20` and `StatValue` of the same rule. No rule is triggered. | Genuine saves and native spell action: pass, fail, natural 1 and 20, worse die, one save event, outcome applied once, dice history, log line. The native Secret of Quelling Disasters component in both orders. Saves inside saves. Recipients by range, sight, side and life; snapshot; one minute. Toggle default, opt-in, memory, panic, uncontrolled ally. Fallen, dismissed and retrained cavalier. | The variants, buffs and toggle on screen. |
| C06B-3 | Budget: off-turn it records the same `Owed` debt buff and pays at the unit's next native preparation; on its own turn it charges the Swift cooldown; in real time it charges six seconds and runs the same window buff; outside combat the window alone is the budget. A save answers only with the one native die the engine rolled for it, neither rerolled nor imposed. | Two recipients, two sources, expiry, opt-out, existing competence +2, +4, +6, rerolled and imposed dice (before and after the roll, equal value too), spent Swift, own turn, off-turn, mode change with no attempt in between for a party member, a pet and an ally, debt paid once, contention with the check's debt, not yet acting, helpless, unconscious. Two traps 5.9 and 6.1 seconds apart, combat exit with a debt, entry inside and after the window, with the engine's own cooldown controller. The ridden dog through a real paired activation. Save and load of one unused ward with 40 seconds left, its source, the debt and the choice through the game's fact serialization; the restored debt blocks, is paid once, and the restored ward answers. | A real save file; both modes in play; a reaction by the ridden dog itself. |
| C06B-4 | Ferocity: a global `RuleCalculateCMB` handler adds +4 to that dog's Trip only. Giant Slayer: `RuleCalculateWeaponStats.AddBonusDamage` gives L/2 to the one attack's own statistics, so the weapon chunk carries it into every later multiplier and no other attack sees it. | The dog's native bite trip with the same die failing without and succeeding with it; the rider's real Mighty Charge trip and his ordinary maneuvers, other dog maneuvers, base CMB and size unchanged. Damage at 15, 16, 19, 20, size gaps 0 to 3, size changed, ranged, dog, an attack inside the attack, critical, and both real capstones: 76 and 114, 114 and 160. | A real bite and trip from the saddle; a real charge against a much larger mark. |

The native plans `paw-l15`, `paw-turns` and `paw-base` (NATIVE-PLAN-ENGINE.md) cover the last column except the presentation on screen, a real save file, a reaction by the ridden dog and a charge against a much larger mark (Giant Slayer is struck by ordinary attacks; the charge goes against an unmarked Medium foe). They have not run yet.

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
- **The toggle belongs to the ward.** A recipient the player controls gets it with the first ward, off, and loses it with the last. The choice is kept in the cavalier's own feature and returns with his next ward, so it is made once per companion. Valid wards of two cavaliers share it. Retraining forgets it: a ward that outlives its grant writes no choice back and lends none to a newer ward beside it.
- **An ally the player does not control reacts by itself**, since nobody could opt in for it. The faction decides, not the moment: a companion who is panicked, held by a cutscene or in the capital is still the player's, gets the toggle, and keeps its setting through such times.
- **The ward shares the Swift action, not the feat's once-per-round use.** An immediate action on one's own turn and the feat's check later in the round remain possible, as the rules allow. A real-time reaction carried into turn-based combat is paid by the first prepared turn, as the feat's is.
- **Outside combat a ward can answer** (a trap); in combat not before the unit's initiative. The engine counts no cooldown outside combat and clears them all when a fight is prepared. So a Swift action that falls due there stays owed: the `Owed` buff runs beside the six-second window and ends with it. The debt is charged once, and the window keeps its end, at the first moment its unit is in a prepared fight in real time: when that fight is prepared, or when a turn-based one is switched to real time before the unit's turn. In turn-based combat the first prepared turn settles it, as it always did.
- **A window is over at its native end**, not when the engine takes its buff off, which it does later (in turn-based combat only on the owner's turn). From that end on, read by the clock native buffs use, an owed action beside it is gone and a new reaction is free. The same holds at the owner's turn: a window that still runs when the turn is prepared costs that turn's Swift action, paid before or not, because the preparation has just cleared the cooldown; one that has ended costs nothing, as six seconds of real time would have given the action back. A Swift action borrowed off-turn has no end and waits for the turn.
- **The whole state machine is a table** in `MountedCombatDefensePolicyTests` (six states by: away, joining, fight, turn, expire), and every order of five such events after every use is tried: an owed action is charged at the first moment the engine can keep it, once, and only a window that ended first lets it go.
- **The mount's share of the pair's turn is its turn**, from its native preparation until the turn ends, though the native current unit is the rider. A turn that pays a debt therefore gives the dog no reaction.
- **A ward is bound to its grant.** It is void when its cavalier is gone from the world or lost Danger Ward, also after he learns it again. A fallen cavalier's wards last their minute. A void ward's buff stays visible until it expires.
- **The save log.** The save keeps both dice in its native roll history. The engine's combat log line therefore shows both, with the ward's name, and the ward adds one line of its own. The engine's floating text is simpler. It names the effect, and the saving throw only on a success; a failed save that follows damage in the same chain of events shows none, and an option turns all of it off. In turn-based combat another option adds the final die against the DC less a rescuing bonus, shown as a number from 2 to 20, so DC 25 reads as 20. The engine's log tooltip lists the bonuses that stand on the unit, so the +4 is in its total but not in its list.
- **An imposed die is not a roll.** A test that forces a save's die through `RuleRollD20.Override` will see the ward stay silent; force a high difficulty class instead.
- **Another mod's reroll after the save is its own.** An effect that replaces a finished save's die while the result is announced acts after the ward.
- **Lion's Call beside a ward:** its better-of-two die is already a reroll, so the ward leaves that save alone. A fear save that rolls one die (Doom) may be answered.
- **An engine fault.** At the save's own die nothing is spent. After the payment, action and ward are spent together, the save keeps its first result and the fault is reported.

## Review r01 (Codex, 10 findings, all accepted)

| Finding | Correction |
| --- | --- |
| F1 ward answered among the result handlers | It answers where the native rule has just settled, before any handler, so subscription order is gone. |
| F2 imposed and nested dice misread | The save's own die event is taken at its one roll; the native override field is read. |
| F3 no reaction ever again outside combat | No native cooldown is written outside combat. |
| F4 debt of a pet or ally converted late | Every unit that holds such state is observed, not the party list only. |
| F5 the dog borrowed on the turn that paid | The paired activation says whose turn it is. |
| F6 missing or new source accepted | Wards carry the identity of their grant. |
| F7 panicked companion without a toggle | The faction decides who gets one. |
| F8 dodge against a friendly mark | The threat must be hostile. |
| F9 bonuses visible to nested rules | Event-local damage; the +4 is on the unit only while its statistic is read. |
| F10 selection text | It names the dog's threat. |

## Review r02 (Codex: C06B-1 and C06B-4 accepted; 3 findings, all accepted)

| Finding | Correction |
| --- | --- |
| P2 a paid reaction charged again by the next fight | The window carries whether it is still owed (above). |
| P2 a void ward restored consent to a new grant | Only a ward of a valid grant writes or shares a choice. |
| P3 floating text overstated | The save log decision above. |

**These touch the accepted Mounted Combat feat too.** Before this sprint a rider who left a fight owing a Swift action was charged a native cooldown outside combat, which the engine never counted down and cleared when the next fight was prepared: the charge its record promises was never paid. Now that debt waits beside the window and is paid once if a fight begins inside it. A check already paid, in real time or on its own turn, is never charged again by a real-time fight. The feat's turn-based rule is unchanged: a window carried into turn-based combat spends the first prepared turn's Swift action, because that preparation has just cleared the cooldown it had paid with.

**Older saves.** A window without a debt counts as paid. Until this change every window opened in the same moment as its native charge, or after one (an own-turn check), so that is what such a save means. The three buff identities are unchanged.

## Review r03 (Codex: C06B-1, C06B-2 and C06B-4 accepted; 3 findings and one remark, all accepted)

| Finding | Correction |
| --- | --- |
| P2 an unpaid window escaped when a turn-based fight became real time | Charged at the switch; the transition table above. |
| P3 the fault test emptied the probe's error log | It removes only the faults it injected. |
| P3 floating text | The save log decision above. |
| Remark: the reaction service's new event subscription was outside the reviewed inventory of repeated-world evidence | The subscription is gone. The service hears of a prepared fight and of a mode change through the two `CombatController` hooks the mod already had, so `kmc-global-subscribers-r2` still holds. |

The Mounted Combat feat gains the same: a Swift action borrowed off-turn is now charged at the switch to real time itself, not up to half a second later.

## Review r04 (Codex: one finding on C06B-3, accepted)

An elapsed debt and window whose buffs the engine had not taken off yet were still charged when a fight was prepared or the mode changed on that frame. The service now reads both by their native end. The policy's table and its search of every order run twice, with the engine's cleanup and without it.

## Deliberate breaks

Round 1: thirteen, one or more for each of F1 to F9. Round 2: ten (a paid window charged again; a window's debt not kept, kept without an end, or observed again; a void ward that writes or lends a choice; a valid second source ignored; reversed native places accepted; a ward left after a paid fault; a doubled die answered). Round 3: six (an unpaid window never charged; the mode change or the prepared fight not observed; a fight counted before it is prepared; the fault test emptying the log; the service's own subscription back). Round 4: three (an attached buff counted without its end; the end itself counted as running; the test's model without the end). Each was rebuilt and restored, and each failed its named check.

## A patch that does not fit

The order's one patch goes through `CavalierPatchPolicy` (Sprint 04 exit review, F1; the rule is in `SPRINT-04B-SUPREME.md`). Another mod that changed the method no longer stops Mounted Combat.

| Patch | Rule |
| --- | --- |
| `RuleSavingThrow.OnTrigger` | One transpiler with two places, both or neither. Without it Danger Ward never answers a save: the save keeps its one native die and its own statistic, and no reaction is spent. The ward itself can still be placed and its use is then spent for nothing; only a Cavalier from a save can meet this, since the class is not offered. |

The transpiler no longer logs on its own: the policy returns the body unchanged, writes the one log line and makes the hidden class unavailable. `Test-CavalierSupreme.ps1` shows the saving throw beside a mod that rolls the die through its own method, and with the patch made impossible: only that hook is missing. `Test-CavalierPaw.ps1` keeps the six shapes of the method.
