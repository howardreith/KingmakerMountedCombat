# Sprint 04B · Supreme Charge

Branch `codex/kmc-cav-04-supreme`, from the reviewed Mighty Charge source. Developer Claude, reviewer Codex (direct, read only). The class stays hidden.

## What was added

`SupremeCharge.Feature` at Cavalier 20 on the base path. It acts only on the one qualifying mounted charge strike that 02B and 04A recognise.

## Contract map

| ID | Behaviour and native contract | Offline evidence (`Test-CavalierSupreme.ps1`) | Needs the game |
| --- | --- | --- | --- |
| C04B-1 | `RuleCalculateDamage` multiplies a damage chunk's dice and flat bonuses by its `CriticalModifier`, and the native attack rule sets that only on the weapon's own chunk. The capstone replaces it with M + K - 1 for that chunk. Everything else (precision, energy, extra dice) stays at one. Defenses follow as usual. | the real paired command delivers the strike and its damage runs through the genuine damage rule on the genuine event bus: x2 and x3 (longspear) hits, criticals, the charter's 57, an unconfirmed threat, an independent extra die, level 19, no feature, a non-qualifying attack, other damage from the same roll, critical and incorporeal immunity on a confirmed critical, another effect's own multiplier written before the target's immunities, after them and after the calculation, damage reduction once | real dice and a real target's defenses, the combat log |
| C04B-2 | On a confirmed critical the engine itself honoured (K above 1 when the damage was calculated), one `RuleSavingThrow` (Will, DC 10 + current base attack bonus) and one 1d4 roll. Failure applies the native Stunned buff, success the native Staggered buff. | the same strike resolved by the command, nothing injected: DC 30, both outcomes, 1 and 4 rounds, the log lines, no critical, immunities, a killed target, Ferocity that holds, has run out or is exceeded, a target immune to the buff or only to the condition | native immunity to stunning, real durations |
| C04B-3 | The maneuver of 04A first, then the save. Both run once, after the attack action has returned. | order and counts with both features on one strike, and nothing from a second confirmed critical of the same command, whose damage is an ordinary x2 | the same on a marked target |

## Decisions

- **The multiplier stands only while the native rule computes.** A transpiler of `RuleCalculateDamage.OnTrigger` wraps the one native call that computes the values: the multiplier is applied just before it and taken away just after it, also when it fails (the one Harmony patch of this child). No event comes after all of the rule's handlers, and any handler could run after one of ours: round 2 of the review showed two such orders. A prefix and a postfix were not enough either (round 4): another mod's patch of the same priority could still read the temporary value. Around that single call no other patch of the method can, whatever its kind, priority or order (round 5 added transpilers and faults), and a modifier that another patch wrote before or meanwhile is seen, left alone and reported.
- **An immune target still takes the charge multiplier** and nothing critical.
- **Not shown as a critical.** The game announces any weapon chunk that carries a critical modifier as a critical hit, so an ordinary hit gives the modifier back, and the combat log gets its own line with the multiplier.
- **Stun and stagger immunity stay separate.** The save carries the stun descriptor, so bonuses against stunning count. The applied condition uses its own native descriptor only. A target immune to stunning that fails its save is not staggered instead.
- **No critical effect on 0 hit points.** The hit is already applied when the save would be rolled.
- **Player-side targets.** The native difficulty option that turns off criticals against the party also ignores this multiplier against a party member. No ordinary enemy has the class.
- **Another effect's multiplier is never folded in.** K comes from the confirmed native roll, the weapon's native multiplier and the target's own native immunities. If something else has already written a different multiplier on the weapon damage, that result stands, the charge multiplier is left out for that strike and the conflict is reported. No installed mod is known to do this.
- **The condition is logged.** The game reports the save and an immunity to the buff, but not a condition that took hold, so one line says stunned, staggered or not affected.

## A patch that does not fit (exit review, F1)

Before this correction a mod that replaced the one native damage call with its own equivalent stopped the whole of Mounted Combat from loading, although the class is
hidden. `CavalierPatchPolicy` now stands between the Cavalier's patches and the start.

- **Every registration only the Cavalier needs goes through it:** the damage calculation (04B), the armor of the charge (02B), the interruption of a Challenge (02A) and the
  eight patches of Tactician (03A). The attack roll carries two registrations: the mandatory Mounted Combat defense first, then the charge bonus through the policy, so a
  strict observer of another mod that the charge bonus upsets costs only the charge bonus (exit review, round 2).
- **What happens:** the method stays as the game and the other mods have it. One log line names the method, the cause, and the patches on it at that moment with their owners and transpilers; a mod that comes later may not be among them yet. Mounted
  Combat starts and keeps every hook of its own. The eight Tactician patches stand or fall together. A later mod that patches the method gets its patch as well, and when it is
  gone the Cavalier's patch fits again.
- **The class then counts as unavailable:** the private publication and the lab's runs refuse with that reason. A Cavalier in a save still loads. He lends no teamwork feat
  without the Tactician group, and has neither the charge multiplier nor the Gendarme's extra dice without the damage patch.
- **A patch Mounted Combat itself needs** still stops the start, as before.

Evidence, all in `Test-CavalierSupreme.ps1`: the product's own constructor registers its 257 hooks on the installed game's methods, alone and beside a mod that forwards
`InsertRange`, changed the attack roll, or makes a Tactician patch impossible. Compared are the complete hook lists. 30 of the hooks are on methods the desktop runtime cannot
compile; their registration is noted, not installed. The damage of a hit and of a critical is computed once and is the ordinary one. On the build before the correction the same
start fails with the review's message.
