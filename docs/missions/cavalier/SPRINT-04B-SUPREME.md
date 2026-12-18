# Sprint 04B · Supreme Charge

Branch `codex/kmc-cav-04-supreme`, from the reviewed Mighty Charge source. Developer Claude, reviewer Codex (direct, read only). The class stays hidden.

## What was added

`SupremeCharge.Feature` at Cavalier 20 on the base path. It acts only on the one qualifying mounted charge strike that 02B and 04A recognise.

## Contract map

| ID | Behaviour and native contract | Offline evidence (`Test-CavalierSupreme.ps1`) | Needs the game |
| --- | --- | --- | --- |
| C04B-1 | `RuleCalculateDamage` multiplies a damage chunk's dice and flat bonuses by its `CriticalModifier`, and the native attack rule sets that only on the weapon's own chunk. The capstone replaces it with M + K - 1 for that chunk. Everything else (precision, energy, extra dice) stays at one. Defenses follow as usual. | the product component subscribed on the genuine event bus of the genuine damage rule: x2 and x3 (longspear) hits, criticals, the charter's 57, level 19, a non-qualifying attack, other damage from the same roll, critical immunity, damage reduction once | real dice and a real target's defenses, the combat log |
| C04B-2 | On a confirmed critical the engine itself honoured (K above 1 when the damage was calculated), one `RuleSavingThrow` (Will, DC 10 + current base attack bonus) and one 1d4 roll. Failure applies the native Stunned buff, success the native Staggered buff. | DC 30, both outcomes, 1 and 4 rounds, no critical, incorporeal immunity, killed target, no feature | native immunity to stunning, real durations |
| C04B-3 | The maneuver of 04A first, then the save. Both run once, after the attack action has returned. | order and counts with both features on one strike | the same on a marked target |

## Decisions

- **Native handler order is target, then initiator.** Critical immunity has cleared the weapon's critical modifier when the capstone reads it, so an immune target still takes the charge multiplier and nothing critical.
- **Not shown as a critical.** The game announces any weapon chunk that carries a critical modifier as a critical hit. After the calculation an ordinary hit's modifier is cleared again, and the combat log gets its own line with the multiplier.
- **Stun and stagger immunity stay separate.** The save carries the stun descriptor, so bonuses against stunning count. The applied condition uses its own native descriptor only. A target immune to stunning that fails its save is not staggered instead.
- **No critical effect on 0 hit points.** The hit is already applied when the save would be rolled.
- **Player-side targets.** The native difficulty option that turns off criticals against the party also ignores this multiplier against a party member. No ordinary enemy has the class.
- Other mods' multipliers are not folded in: the capstone reads the weapon's final native critical multiplier and adds its own step.
