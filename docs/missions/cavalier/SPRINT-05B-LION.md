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

**Which saves are against a frightened or panicked effect**
- Kingmaker has one condition for both, `UnitCondition.Frightened`; flight is `UnitState.IsPanicked`, derived from it by `UnitFearController`.
- `SpellDescriptor.Frightened` is on buffs and not on the abilities that inflict them, and `SpellDescriptor.Fear` is also on effects that
  never frighten (Bane, Doom, Castigate, Weird). Neither descriptor alone answers the question.
- So a save counts when its context carries `SpellDescriptor.Frightened`, or when the effect's own blueprint
  (`RuleSavingThrow.Reason.Context.AssociatedBlueprint`) has a save of that type deciding a buff that imposes `UnitCondition.Frightened`
  (`AddCondition`, `BuffStatusCondition`, or a buff that applies such a buff). The blueprint is read once and remembered.
- In the 2.1.7b dump this rule was surveyed by script. Counted: Fear, Cause Fear, Scare, Banshee Blast (its Will save, not the Reflex half),
  Eyebite (Fortitude), Boggard Terrifying Croak, Trollhound Howl, Frightful Moan, Wild Gaze, Briar, the Silverstep sarcophagus, both dragon
  Frightful Presence areas, Nightmare weapons and the items and features that frighten on a Will save. Not counted: Bane, Doom, Castigate,
  Agonized Wail, Phantasmal Killer, Weird, Vordakai's aura and the ghaele gaze (shaken), the thanadaemon gaze (cowering).
- The +C bonus applies to the native Fear descriptor and to every save counted above. Several native frightening effects lack the descriptor.

**Native contracts**
- `RuleCalculateAC` with a temporary `ModifierDescriptor.Dodge` modifier on `Stats.AC`: dodge stacks and is lost when flat-footed.
- `AddStatBonus` on `AdditionalAttackBonus`, Competence, as Inspire Courage uses that stat.
- `RuleSavingThrow.OnTrigger` rolls `Dice.D20`, a nested `RuleRollD20`; `SetReroll(1, true, ...)` there is what native `ModifyD20` does.
  The save itself runs once. A roll some other effect already rerolls is left to that effect, in either order.
- The Charisma value travels in `AbilitySharedValue.StatBonus`; `MechanicsContext` copies shared values to the buff's context and saves them.

**Offline evidence**: the product's components on the native rulebook, event bus, buffs and stats: boundary, recipients, recast, two Lions,
expiry, zero and negative Charisma, both orders against another effect's reroll.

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

**Offline evidence**: inside and outside the boundary, a wall, weaker and stronger shields, two Lions, both pair sides, unconscious, dead,
absent, hostile, retrained, and the native turn off and on.

**Only the game can show**: real footprints and a real mounted pair, an actually equipped shield, the armor class in the combat log.

## Gates
`Test-CavalierLion` 49/0, with 87/0 in its probe; seven deliberate product faults each failed a named check. `Test-CavalierBond`, `-Challenge`,
`-Banner`, `-Tactician` and `Test-PairedActivationContracts` pass. On this branch's base (93ca4f01) `Test-CavalierChassis`,
`Test-CavalierStrike` and two component tests already fail on Mighty Charge expectations that the 04 branch corrects; with those test
changes applied on top of this work, Chassis is 247/0, Strike passes and the component runner is 1688/0. `Test-MountedShieldFocused` fails
on the base in `Test-Chunk7ReplaySubscriberContract`, and identically here.

## Left to the owner or lead
- The native teamwork feats that say "adjacent" use a radius of 5 metres, not 5 feet: their integer `Radius` of 5 binds to the metre
  overload of `GameHelper.GetTargetsAround`. This order does not copy that.
- The call is heard, so a blinded ally receives it, unlike the Banner and Tactician.
