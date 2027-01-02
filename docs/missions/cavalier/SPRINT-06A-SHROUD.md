# Sprint 06A - Order of the Shroud

Status: drafted offline on `codex/kmc-cav-draft-shroud`. Not reviewed, not run in the game. Gate: `scripts/Test-CavalierShroud.ps1`.

Four passive class features in the order's own progression (1, 2, 8, 15), both class paths. They read the rider's own live Challenge mark
(`CavalierChallengeService.LiveMarkOf`) when a native rule runs. Nothing is added to the mark, the target, an ally or a buff, so
every effect ends with the mark. "Undead" is native `UnitDescriptor.IsUndead` (the `SystemMechanics.UndeadType` fact,
`734a29b693e9ec346ba2951b27987e33`), read at use. The ordinary Challenge (damage, Armor Class penalty, Demanding Challenge) is unchanged
against every foe.

Files: `Domain/CavalierShroudRules.cs`, `Integration/CavalierShroud.cs`, the mount from `MountedPatchController.MountOf` (05A).

## C06A-1 - Challenge modifier and Spiritual Shield

| Behavior | Native contract |
|---|---|
| +B morale (1 + level / 4) on the rider's own attack rolls, melee, ranged or touch, against the marked undead | `RuleAttackRoll` about to trigger, temporary `Morale` modifier on `AdditionalAttackBonus`; it leaves with the roll |
| For less than 60 seconds of game time after that Challenge | `RuleApplyBuff` did trigger for the exact mark buff and caster; `TimeController.GameTime` |
| +C deflection (Charisma modifier, at least 0) against every attack of the marked undead while the mark lives | `RuleCalculateAC` about to trigger, temporary `Deflection` modifier on `Stats.AC` |
| A stronger ring of protection wins, a weaker one gives way | `ModifiableValue` counts the highest `Deflection` value once |

Save and load: `CavalierChallengeMark.PostLoad` ends a restored mark (Sprint 02A contract, kept). The bonus and the shield end with it.
The start time is not saved, so a load cannot renew the minute. The use stays spent.

Offline: levels 1 to 20; 59.999 / 60 / 61 seconds; unmarked undead, living mark, a mark that becomes and stops being undead; early end
and a new Challenge; a second cavalier on the same target; a stronger morale bonus; rings +2 and +5; Charisma 7, 16 and 20; load.

## C06A-2 - Destroyer of the Undead

| Behavior | Native contract |
|---|---|
| The physical packets of the rider's own weapon attack count as his alignment against any undead | `RuleCalculateDamage` about to trigger (after native preparation added sneak and precision packets); `BaseDamage.AddAlignment`, read by `AddDamageResistancePhysical.Bypassed` |
| Against his marked undead they ignore all damage reduction | `BaseDamage.IgnoreReduction` on those packets only, as native `IgnoreTargetDR` does |
| Energy resistance, incorporeal halving and immunity stay | Energy packets are untouched; `AddIncorporealDamageDivisor` uses `Half` and `Immune`, which are separate |

Neutral riders: each non-neutral part of the alignment counts. Lawful neutral is lawful only, neutral good is good only, true neutral
adds nothing (the engine has no neutral damage alignment). All of them still ignore the marked undead's reduction.

"His own weapon damage" is damage the engine built from the weapon: its bundle has a native `DamageBundle.WeaponDamage` packet, which only
the weapon constructor fills (`RuleAttackWithWeapon.CreateDamage`, `ContextActionDealWeaponDamage`), and the rider is the rule's initiator.
So a weapon thrown without an attack rule (Hand of the Apprentice) counts. An effect that only copies the attack's weapon and roll into its
own damage (`ContextActionDealDamage`: Hodag Hide's armor damage, a spell delivered by a weapon attack) does not. Every physical packet in
the bundle is covered: precision damage and the extra dice Transfixing Charge adds before this handler. The mount and allies are excluded.

Offline: the native damage rule with the genuine reduction part, alignment, material and plain reduction, fire resistance and the
incorporeal divisor; five alignments; ally of the same order, dog, spell, other undead, ended mark, living mark. The bundles of the native
melee and ranged attack, `ContextActionDealWeaponDamage` and `ContextActionDealDamage` with a copied weapon, with good and neutral riders.

## C06A-3 - Stand Against Darkness

| Behavior | Native contract |
|---|---|
| A melee hit by the marked undead on the rider, or on an ally adjacent to him, asks for one attack of opportunity | `RuleAttackRoll` did trigger (a weapon's roll, or the touch attack of a spell), then the shared `CavalierOpportunity` (SPRINT-05C): delivered after the hit's damage, saves and effects, and only then spent through native `UnitCombatState.AttackOfOpportunity` |
| +2 morale on that attack roll only | `CavalierOpportunity.SourceOf`: the roll of the exact native command the request received |
| +C deflection on confirmation rolls against the rider | `RuleCalculateAC.IsCritical`, `Deflection` modifier |

- At the hit: the live undead mark, the rider's native allowance and his native threat. At the delivery, read again: the feature, the same live
  undead mark and, by the service, threat, consciousness and native eligibility. Otherwise nothing is spent.
- One request per qualifying hit. Two hits before one command tick give two attacks, one after the other, as far as the allowance goes.
- Not the native forced queue: it holds attacker and target only, so the +2 could go to another source's attack, and two pairs in one tick
  spend two and deliver one.
- "Once": both deflection sources use the same descriptor, so the engine counts C once on a confirmation roll, never 2C. With
  Spiritual Shield active the level 15 part changes nothing; it matters only if Spiritual Shield is absent.
- The +2 is morale, as the charter says. During the first minute the rider's own +4 or more morale counts instead.
- Adjacent: the Order of the Lion's own rule (`CavalierLionLiege.Adjacent`): distance within both bodies plus 1.5 m, inclusive, in line of
  sight, each rider measured as his mount on either side. The cavalier's own mount is always adjacent while he rides it.
- One reaction per hit, so a rider with several attacks of opportunity may answer several hits.

### A mounted cavalier attacking automatically in real time

What the code says about whether the reaction finds its moment within the service's three seconds:

- His own automatic attacks never fill his queue. The native brain proposes nothing while a started command runs
  (`AiBrainController.CanInterrupt`), and the pair's next dispatch waits until its command has ended (`HasActiveCommand`).
- Native spreads a full attack over six seconds (`UnitAttack.m_AnimationsDuration`) and speeds the swings up to fill them when there are
  many. From the first blow on, the command cannot be interrupted while a swing's animation runs, so a full attack with many swings can leave
  no free moment for about five seconds. The service asked for such a moment, so a hit early in the routine lost its reaction. Native does not
  ask for it: it queues the attack of opportunity and starts it at the end of the same action tick. The service now does the same (below).
- What can still hold it back: an order the player queued during a running command, until it starts (native would erase that order); hands
  drawing or changing weapons; a mounted charge, until its attack has started and can be interrupted. After three seconds it is dropped unspent.

Service change made here (`CavalierOpportunity.Ready` and `Ask`, `MountedCombatController.AdmitsReaction`): a command that cannot be interrupted
no longer delays a request. The request's command is then found in the native queue, and a live charge, which holds queued commands back, is
asked about that route.

Offline: hit, critical, miss, parried, mirror image, concealment, ranged, ranged touch, spell touch; other attacker, unmarked, living and
ended mark; adjacency at and just beyond the boundary on foot, with either or both mounted, own mount, blocked sight, non-ally; out of reach,
not engaged, spent allowance; confirmation with the shield, without it, with a ring, against another undead and for an ally. Delivery on the
native engagement and action ticks: one and two hits with one to three opportunities, ordinary opportunities before and after, a queued order,
a running full attack (and the native control), a hit that drops him, reach, mark, type or feature lost before it, the native Paralyzing Touch
order with a passed and a failed save, a starting and a started charge, expiry.

## Review round 1

| Finding | State |
|---|---|
| 1 (P1): two spent, one delivered; queued order erased | Corrected through the shared service. The erased order is a property of every native attack of opportunity (`UnitCommands.Run`); the service waits for an empty queue |
| 2 (P2): a starting charge refuses the command after payment | Corrected: the charge's own gate is asked first, with the real charge owner in the gate's cases |
| 3 (P2): bought before a touch's effect | Corrected: delivered in a later tick, after the save and its effect |
| 4 (P2): weapon damage identity | Corrected, above |
| 5 (P2): adjacency | Corrected, above |

## What only the game can show

The native plan `shroud-l15` (NATIVE-PLAN-ENGINE.md) covers, in real time and on ordered single attacks: the reaction of point 1 of a mounted rider who holds no order of his own, the type fact and the damage reduction of point 2, and near and far of point 5. Open stay the reaction during his own automatic full attack and in turn-based combat, incorporeal defense, the combat log, the exact boundary of point 5, and points 3 and 4. It has not run yet.

1. The reaction actually runs (animation, damage) on foot and mounted, in turn-based and real time, and during the rider's own automatic
   full attack with three or more swings; a mounted rider is engaged with the foe he threatens.
2. Real undead: their type fact, damage reduction, incorporeal defense, and the numbers and labels in the combat log.
3. The end of the minute in turn-based play (the cavalier's eleventh turn should be without the bonus).
4. Level-up, respec and character sheet presentation of the four features and their borrowed icons.
5. Distances and bodies of real allies and of the mount at the adjacency boundary.

## Known native effects

- A damage reduction pool is still spent by a packet that ignores it, exactly as with native `IgnoreTargetDR` (KI09B4, 1 January 2027: the same pool behind 5/- is hit three times under
  the Shroud's mark, under the game's own `IgnoreTargetDR` component on a native buff, and under neither. It has the same points left each time; hits that the
  reduction's own exception lets through spend none). The component itself is run there, offline; the game's effects that carry it were not.
- The damage alignment is a native packet property. Native regeneration also reads it. No native unit
  blueprint that lists the good or chaotic regeneration buff also lists the undead class or type (blueprint dump).

## A patch that does not fit

This order has no Harmony patch of its own, so nothing here can stop Mounted Combat or be left out. The rule for the patches of the class and the other orders is in `SPRINT-04B-SUPREME.md`.
