# Sprint 04A · Mighty Charge

Branch `codex/kmc-cav-04-mighty` from integrated main `607afd67`. Developer Claude, reviewer Codex (direct, read only), manual charter workflow under the owner's weekend assignment of 18 December 2026. The class stays hidden.

## What was added

- **Level 11 feature** (`MightyCharge.Feature`, Cavalier level 11 on both paths) with two free preference toggles, Trip and Bull Rush. Both start off; turning one on turns the other off. The feature grants them, so retraining removes them. They are ordinary saved native activatable abilities.
- **One qualifying strike.** `CavalierChargeEffects` already recognised the single mounted rider attack roll that earns the charge bonus (Sprint 02B). That same attack rule is now the only one Mighty Charge touches. Follow-ups, attacks of opportunity, the mount and other commands never qualify. The identity is a weak in-memory key; nothing is saved.
- **Embedded images** re-encoded losslessly (separate commit): the DLL is 206 KB smaller with identical pixels ([audit](../../../planning/HORSE-PORTRAIT-ASSET-AUDIT.md)).

## Contract map

| ID | Behaviour and native contract | Offline evidence (`Test-CavalierMighty.ps1`) | Needs the game |
| --- | --- | --- | --- |
| C04A-1 | `RuleAttackRoll.OnTrigger` triggers its attack bonus rule, then reads `WeaponStats.CriticalEdge`. The strike sets the native `DoubleCriticalEdge` flag of that attack's own weapon statistics between the two. The flag is a single switch, so Keen, Improved Critical and Mighty Charge together double once: 19-20 becomes 17-20. | compiled product call site on genuine rule objects: 18, 19 and 20 edges, Keen already on, no feature, ordinary attack, attack of opportunity, follow-up, mount, blueprint unchanged | a real threat on 17 or 18, and none on the follow-up |
| C04A-2 | After the native attack action returned (attack, damage and reactions complete), one `RuleCombatManeuver` by the rider, as the native `ManeuverOnAttack` rolls it. No command or action exists for it, the rule provokes nothing, and native code owns concealment, immunity, CMB, CMD, prone and the push along the navmesh. | one maneuver on a hit or critical, none on miss, parry, mirror image, concealment, kill (0 hit points before the life tick), unconsciousness, departure, lost reach, fallen rider or mount, lost hostility; Trip skipped on a target that cannot fall; no recursion; a fault is reported and contained | the real check, prone, push, blocked push, failed check, unchanged action economy, and the rest of a Pounce after a push |
| C04A-3 | Preference read from the rider's own toggles when the strike lands. | rules table, native toggle exclusion, registration, changed pair or command refused | save and load of the toggle, weapon and mode changes, retraining, an ordinary paid Trip |

## Decisions

- The maneuver is resolved before any level 20 critical effect (04B), so a stun from the same hit never improves its check.
- If the rider no longer threatens the target when the strike has resolved, nothing is attempted.
- Both toggles on cannot normally happen; if it does, neither maneuver is attempted.
- Native Kingmaker applies no size limit to trip or bull rush beyond CMD; none was invented.
- The toggles use no native exclusive group: the native size table has no room for a new group and a borrowed one would switch off foreign stances.
- `RuleAttackRoll` skips its attack bonus rule on an automatic hit, and on a concealment miss. Neither qualifies, as for the Sprint 02B charge bonus.
