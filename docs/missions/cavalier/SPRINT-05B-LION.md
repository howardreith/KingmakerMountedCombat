# Sprint 05B: Order of the Lion (C05B-1 to C05B-3)

Status: offline draft. Nothing here has run in the game. Gate: `scripts/Test-CavalierLion.ps1`.

Code: `Domain/CavalierLionRules.cs` (rules), `Integration/CavalierLion.cs` (blueprints and components), one module row in
`CavalierOrderBlueprints.Modules`. Which mount a rider is on comes from `MountedPatchController.MountOf` (05A). No Harmony patch was added.

## C05B-1: dodge against the mark, Lion's Call

**Behaviour**
- Level 1: +B dodge to Armor Class (B = 1 + L/4, rounded down) in an armor class calculation whose attacker is the cavalier's live mark.
- Level 2, Lion's Call: standard action, personal, no pool. The cavalier and every conscious ally within 60 feet (footprint, inclusive,
  line of sight) at the cast get one buff for L rounds: +1 competence on attack rolls, +C competence on saves against fear, and two d20s,
  keeping the better, on a save against a frightened or panicked effect. C is read once, at the cast.
- A recast replaces that cavalier's own buff on each unit it reaches. An ally out of the new call's range keeps the earlier one to its end.
- Two Lions leave two buffs. The higher competence value counts once; a save gets one extra die at most.

**Which saves get the second die: failing this save could frighten this recipient now** (review r01, findings 1 and 3)
- Kingmaker has one condition for both, `UnitCondition.Frightened`; flight is `UnitState.IsPanicked`, derived from it by `UnitFearController`.
- The descriptors cannot answer. `SpellDescriptor.Fear` is also on effects that never frighten (Bane, Doom, Castigate, Weird), and what a
  failure does can depend on the recipient.
- So the effect's own blueprint (`RuleSavingThrow.Reason.Context.AssociatedBlueprint`) is read at each save, for this recipient and save type:
  which save it is, then what its failure applies. A buff counts when it imposes `UnitCondition.Frightened` (`AddCondition`,
  `BuffStatusCondition`) or applies such a buff at once. A save the frightened buff itself asks for counts too.
- Native conditions are asked in the effect's own data scope with the recipient as target, as the effect will ask them. No action runs, no
  save or other rule is triggered.
- From the 2.1.7b dump, what depends on the recipient: Eyebite (9 Hit Dice), Terrifying Croak and Striking Fear (already shaken), both
  dragon Frightful Presence areas (4 Hit Dice, else shaken), Cause Fear and Scare (5 Hit Dice, Remove Fear), Wild Gaze (creature type).
  Always, for any recipient that saves: Fear, Banshee Blast (Will, not its Reflex half), Trollhound Howl, Frightful Moan, Frightening Tune,
  Nightmare weapons. Briar and the devil apostate frighten by chance and count. Never: Bane, Doom, Castigate, Phantasmal Killer, Weird.
- Immune recipients get one die: to the condition, or to the buff by `BuffDescriptorImmunity` or `SpecificBuffImmunity`.
- **The safe answer is no second die.** It is given for a condition that cannot be evaluated (another mod's condition class, one that
  throws, `ContextConditionIsFlatFooted` because it runs a rule, `ContextConditionFavoredEnemy` because it adds a unit part) unless the
  remaining conditions decide or both branches frighten; for action types other than the native conditional, saved, saving throw, apply
  buff and the two random actions; and beyond 64 nested levels or 1024 actions.
- Each action is read once per save, so a graph that contains itself or shares parts ends. An effect with two live saves of one type cannot
  be told apart and counts if either frightens. Conditions are asked before the roll, so a change an earlier action of the same effect
  makes is not seen; no native effect in the dump depends on one.
- The +C bonus is separate: the native Fear descriptor, or a save that gets the second die (several frightening effects lack the descriptor).

**Native contracts**
- `RuleCalculateAC` with a temporary `ModifierDescriptor.Dodge` modifier on `Stats.AC`: dodge stacks and is lost when flat-footed.
- `AddStatBonus` on `AdditionalAttackBonus`, Competence, as Inspire Courage uses that stat.
- `RuleSavingThrow.OnTrigger` rolls `Dice.D20`, a nested `RuleRollD20`; `SetReroll(1, true, ...)` there is what native `ModifyD20` does.
  The save itself runs once. A roll some other effect already rerolls is left to that effect, in either order.
- The Charisma value travels in `AbilitySharedValue.StatBonus`; `MechanicsContext` copies shared values to the buff's context and saves them.

- Attack log (finding 4): the dodge bonus ends with the armor class rule, before the log reads the stat. When it counted, the component adds
  its `BonusSource` after the calculation. `RuleCalculateAC.BonusSources` is only the log's list; `AddBonus`, which changes the sum, is not used.

**Offline evidence**: the product's components on the native rulebook, event bus, buffs and stats: boundary, recipients, recast, two Lions,
expiry, zero and negative Charisma, both orders against another effect's reroll; the recipient-dependent effects above on both sides of
their limits in alternating order, each with its bonus, its dice, exactly one save event and unchanged buffs; immunities, unknown
conditions, cyclic, shared (2^40 paths), very deep and very wide graphs.

**Only the game can show**: the cast, its action and its area display; companions and summons as recipients; real Fear, Cause Fear and
Frightful Presence saves in the combat log; a save and reload with the buff on.

## C05B-2: For the King

**Behaviour**: level 8, swift action, only in combat, once per combat. The cavalier and conscious allies within 30 feet get +C competence on
attack and damage rolls for one round.

**Once per combat**: a native `BlueprintAbilityResource` with a maximum of 1, spent by `AbilityResourceLogic` when the engine commits the
cast; a cancelled cast never reaches the spend. `AbilityCasterInCombat` requires the encounter. The use returns:
- when the party's combat ends (`IPartyCombatHandler`, false);
- when the cavalier joins a combat the party is not yet in (`IUnitCombatHandler` join while `Player.IsInCombat` is false).

A native party "combat started" event is not used, because it is also raised after loading into a saved fight. That load is Mounted
Combat's own: `NativeCombatActorPersistence.RestoreActor` calls `UnitCombatState.JoinCombat`, which raises no unit join, so it renews nothing.
The amount is in the native save. A rest also refills the resource, outside combat.

**Duration**: the native buff clock. Real time: six seconds. Turn-based: the start of the cavalier's next turn (or of the recipient's, if
that comes first after six seconds of game time).

**Offline evidence**: C = -2, 0 and 4, overlap with the Call and a second Lion, a morale bonus beside it, both clocks, the use through
rejoin, restored fight, combat end and retraining.

**Only the game can show**: the real combat start and end events in both modes, a mid-fight save and reload, the swift action spent.

## C05B-3: Shield of the Liege

**Behaviour**: level 15. While the cavalier is conscious and awake, an adjacent ally has +3 shield bonus to Armor Class. Not the cavalier.
His mount is an ally and is adjacent.

**How**: the level 15 feature itself handles each `RuleCalculateAC` (a global rulebook handler) and adds a temporary
`ModifierDescriptor.Shield` modifier to that ally for that calculation. There is no area and no buff, so nothing can be left behind by
movement, collapse, death, an area change or retraining. The cost: allies show no icon, and their character sheet does not include the bonus.

**Adjacent**: `CombatMountDismountPolicy.IsAdjacent`, the pair's existing rule: centre distance within both footprints plus 1.5 metres, in
line of sight. A rider is measured as its mount, on either side.

**Native stacking**: `ModifierDescriptor.Shield` is not in `ModifiableValue.DefaultStackingDescriptors`, so the highest applies. An equipped
shield adds one Shield modifier that already includes its enhancement (`ItemEntityArmor.RecalculateStats`). Shield bonuses do not count
against touch attacks and do count when flat-footed.

**Brilliant Energy** (finding 2): native `RuleCalculateAC.OnTrigger` subtracts the raw sum of all shield modifiers although only the highest
was added. `MountedShieldService.CorrectBrilliantEnergy` gives the excess back after the calculation. It now takes every KMC shield modifier
together, Mounted Shield's and each Lion's, in one correction, so the attack sees the armor class it would see without any of them.

**Attack log** (finding 4): the list gets one entry for what the Lions added beyond the target's other shields, from the first Lion in the
stat's own modifier list. Its type text is the native "Other" followed by the feature's name: `AddBonusSources` fixes that word for every
bonus source.

**Offline evidence**: inside and outside the boundary, a wall, two Lions, both pair sides, unconscious, dead, absent, hostile, retrained, and
the native turn off and on. 432 calculations with the Mounted Shield service listening before or after the Lions: zero, one or two Lions; no,
a weaker or a stronger shield; no, a weaker or a stronger Mounted Shield; melee or touch; flat-footed or not; with and without Brilliant
Energy. Each has the expected armor class, and the base, rule terms, bonus sources and displayed modifiers add up to it.

**Only the game can show**: real footprints and a real mounted pair, an actually equipped shield, the armor class in the combat log.

## Gates
Review r01 (Codex): four findings, each confirmed in the native code before the change. `Test-CavalierLion` 49/0, with 105/0 in its probe.
Ten deliberate product faults, at least one per finding, each fail the gate (removing the read-once rule makes it run without end).
`Test-CavalierChassis`, `-Bond`, `-Banner`, `-Sword`, `-Challenge`, `Test-MountedShieldNativeContract` and the component runner pass.
`Test-MountedShieldFocused` fails only in `Test-Chunk7ReplaySubscriberContract`, as it does without this order.

## Left to the owner or lead
- The native teamwork feats that say "adjacent" use a radius of 5 metres, not 5 feet: their integer `Radius` of 5 binds to the metre
  overload of `GameHelper.GetTargetsAround`. This order does not copy that.
- The call is heard, so a blinded ally receives it, unlike the Banner and Tactician.
