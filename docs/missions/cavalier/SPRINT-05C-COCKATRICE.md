# Sprint 05C · Order of the Cockatrice

Draft branch `codex/kmc-cav-draft-cockatrice`, offline only: built and gated, never run in the game, not yet reviewed. The class stays hidden.

## What was added

- **Level 1, Cockatrice's Challenge** (`CavalierSoleThreatDamage`): +B morale on melee weapon damage against the live mark while the Cavalier alone threatens it.
- **Level 2, Braggart**: the native Dazzling Display feat without its prerequisites (`CavalierSuppliedFeat`), the Cavalier's own standard-action display without a weapon, and +2 morale on melee attack rolls against demoralized creatures (`CavalierBraggartBonus`).
- **Level 8, Steal Glory** (`CavalierStealGlory`): another creature's confirmed critical hit gives one attack of opportunity through the native forced queue.
- **Level 15, Moment of Triumph** (`CavalierTriumphBonus`): a free daily ability and a one-round buff.
- Two Harmony hooks on native methods, both in `MountedPatchController`: a postfix on `Demoralize.RunAction` (0x060023DF) and a prefix on `UnitCombatEngagementController.ForceAttackOfOpportunity` (0x06009354). No event lets a component do either job; the reasons are at the two static methods.

## Contract map

| ID | Behaviour and native contract | Offline evidence (`Test-CavalierCockatrice.ps1`) | Needs the game |
| --- | --- | --- | --- |
| C05C-1 Challenge | On `RuleAttackWithWeapon` a Morale modifier joins `Stats.AdditionalDamage` for that strike. `RuleCalculateWeaponStats` puts that stat in the weapon packet, which the critical multiplier covers; the stat applies the highest morale value. Threat is `UnitEngagementExtension.IsEngage` at the strike. | all B steps, ordinary and x2 critical damage through the native damage rule, ranged, other foe, own mount ridden and not ridden, another rider's mount, an ally and a companion of the mark in and out of threat, unconscious, unable to attack, out of combat, the Cavalier not threatening, existing morale +2/+3/+5, Challenge over | real reach, bodies and line of sight; the mounted pair; the damage line in the log; turn-based and real time |
| C05C-1 Braggart | The feat sits in the unit's feature collection, so it meets later prerequisites. The supplied copy carries Braggart as its native saved `Feature.Source`. The display reuses the native ability's demoralization, 30-foot area and effect. Each successful native `Demoralize` leaves a hidden buff for its own rounds, stored on the native Shaken buff. | the feat supplied, known before, taken over later, shared with another `AddFacts`, removed in each order, reload; a control showing native `AddFacts` takes the owner's copy; native Demoralize success and failure, unrelated Shaken before and around it, two Braggarts, expiry, cure, immunity, ranged, ally, morale stacking | the button, its animation and its targets; the native check; a real respec and a level-up preview; save and load of the hidden buff; Shatter Defenses becoming selectable |
| C05C-2 | On `RuleAttackRoll` completion: `IsCriticalConfirmed` and a hit, another initiator, a living foe, native `CanAttackOfOpportunity`, live threat. Then `ForceAttackOfOpportunity`, whose tick calls `UnitCombatState.AttackOfOpportunity` (eligibility, allowance, command). The prefix finds the source strike on the native rulebook event stack and lets a unit with Steal Glory queue one response per strike. | ally and mount, own critical, unconfirmed, ordinary hit, out of reach, no allowance, killed by the hit, already dead, friendly victim, immune victim, feature removed, two strikes, native Seize the Moment and Outflank before and after it, Opportunist, a later trigger, a following maneuver, two Cavaliers and the recursion guard | the attack itself, animation and log, mounted and on foot, in both modes; Combat Reflexes; the installed flanking mod's own patches of the same queue |
| C05C-3 | One buff holds Competence modifiers on every skill, the saves, AC, attack and damage stats. An ability check (`RuleSkillCheck` on an attribute) has no such stat, so the check's own bonus carries it. C is read once on activation and saved with the buff. `RuleAttackRoll.AutoCriticalConfirmation` is read after the native immunity test. | Charisma 6, 10, 11, 14, 24; exact expiry; competence overlap; later Charisma change; confirmed threat, plain hit, miss, immunity, automatic hit; the mount; spent use, saved pool, rest restore | the free action in both modes, the refused second use, the sheet, rest, save and load during the round |

## Who threatens the mark

The bonus needs the Cavalier to threaten the mark and nobody else to. "Nobody else" means every other unit that is in the combat, conscious, able to attack and natively engaging the mark from where it stands, **whatever side it is on**: the mark's own companions count. Only the mount he is riding at that moment is ignored. His companion while he is on foot, and another rider's mount, count.

## Decisions

- **Demoralized by anyone.** The charter says "actually demoralized foes", so the demoralizer may be any creature. Only the native Demoralize action counts (Persuasion, Dazzling Display, Cornugon Smash, the swordlord's Shatter Confidence, and other mods' uses of that action). Fear spells, auras and Dirge of Doom apply the same Shaken buff and do not.
- **Why a separate record.** Native Shaken adds durations (`StackingType.Summ`) and keeps the first source's context, so the buff alone cannot say who shook the target. The record lasts the demoralization's own rounds, not the rest of an unrelated Shaken.
- **The record needs a Braggart in the world** at the moment of the demoralization. A foe demoralized before anyone had the feature is not marked.
- **The display's parts are copied by exact type.** An installed rebalance adds a Weapon Focus check to the native ability; taking every component would have put it on the unarmed form.
- **Opportunist counts as a response to the same strike** when it reacts to that strike's damage, so a Cavalier with both gets one response. A combat maneuver after the strike is independent.
- **Recursion guard.** A critical hit scored by an attack that Steal Glory gave does not trigger another Cavalier's Steal Glory. Any other attack of opportunity does. The link from the queued response to its attack is kept for one round.
- **Automatic hits are not confirmed.** The native automatic-hit path ignores critical immunity.
- C is zero, never negative; the confirmation applies even when C is zero.
- Native maneuver checks read the attack stat, so they receive C as well.

## Known limits

- A forced attack of opportunity runs at the next native engagement tick, which does not test reach again. A target that leaves reach within that one frame is treated as Outflank and Seize the Moment treat it.
- Threat is the rider's own native reach. A mounted strike may be admitted at the pair's slightly larger body radius, so at the very edge of that band the rider can strike without threatening, as for Demanding Challenge and Mighty Charge.
- In the offline probe the engine's random numbers, object instantiation, names and particles are replaced, each by name in `CockatriceStubs`. The native skill check's body cannot be compiled offline; a subclass reads the same stat and a scripted die.
