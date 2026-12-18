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
| A melee hit by the marked undead on the rider, or on an ally adjacent to him, starts one attack of opportunity | `RuleAttackWithWeapon` did trigger (a spell's touch attack: `RuleAttackRoll`), then `UnitCombatState.AttackOfOpportunity`, which checks legality and spends the allowance |
| +2 morale on that attack roll only | The started `UnitAttackOfOpportunity` command is remembered and used up by its first attack roll |
| +C deflection on confirmation rolls against the rider | `RuleCalculateAC.IsCritical`, `Deflection` modifier |

- Not through `ForceAttackOfOpportunity`: its queue holds only attacker and target, so a pair from Seize the Moment, Outflank or a
  disengagement could not be told from this one, and the +2 might go to the wrong attack. The direct call is the same native method that
  queue calls, with the queue's own engagement condition and a fresh reach check. It only starts a command, so nothing recurses.
- "Once": both deflection sources use the same descriptor, so the engine counts C once on a confirmation roll, never 2C. With
  Spiritual Shield active the level 15 part changes nothing; it matters only if Spiritual Shield is absent.
- The +2 is morale, as the charter says. During the first minute the rider's own +4 or more morale counts instead.
- Adjacent: the Order of the Lion's own rule (`CavalierLionLiege.Adjacent`): distance within both bodies plus 1.5 m, inclusive, in line of
  sight, each rider measured as his mount on either side. The cavalier's own mount is always adjacent while he rides it.
- One reaction per hit, so a rider with several attacks of opportunity may answer several hits.

Offline: hit, critical, miss, parried, mirror image, concealment, ranged, ranged touch, spell touch; other attacker, unmarked, living and
ended mark; adjacency at and just beyond the boundary on foot, with either or both mounted, own mount, blocked sight, non-ally; out of reach, not engaged, spent allowance, rider unable to act; the queued command;
confirmation with the shield, without it, with a ring, against another undead and for an ally.

## Review round 1

| Finding | State |
|---|---|
| 1, 2, 3 (P1, P2, P2): reactions spent but not delivered, refused by a waiting charge, or bought before a touch's effect | Open. Reproduced offline for 1 and 3: `Test-CavalierShroud.ps1 -Delivery` runs two hits before one command tick, the native touch order with a failed and a passed save, and a hit that drops the cavalier. Four of its eight cases fail. To be corrected by calling the shared opportunity service of 05C; until then C06A-3 is not ready |
| 4 (P2): weapon damage identity | Corrected, above |
| 5 (P2): adjacency | Corrected, above |

## What only the game can show

1. The reaction actually runs (animation, command slot, damage) on foot and mounted, in turn-based and real time, and during the
   rider's own full attack; a mounted rider is engaged with the foe he threatens.
2. Real undead: their type fact, damage reduction, incorporeal defense, and the numbers and labels in the combat log.
3. The end of the minute in turn-based play (the cavalier's eleventh turn should be without the bonus).
4. Level-up, respec and character sheet presentation of the four features and their borrowed icons.
5. Distances and bodies of real allies and of the mount at the adjacency boundary.

## Known native effects

- A damage reduction pool is still spent by a packet that ignores it, exactly as with native `IgnoreTargetDR`.
- The damage alignment is a native packet property. Native regeneration also reads it. No native unit
  blueprint that lists the good or chaotic regeneration buff also lists the undead class or type (blueprint dump).
