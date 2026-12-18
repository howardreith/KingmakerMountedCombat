# Sprint 04C · Gendarme and Transfixing Charge

Branch `codex/kmc-cav-04-gendarme`, from the Supreme Charge source. Developer Claude, reviewer Codex (direct, read only). The class stays hidden.

## What was added

- `Archetype.Gendarme`, the one native archetype of the one Cavalier class. Its removals and additions are computed from the charter's level table, so nothing is written twice.
- `TransfixingCharge.Feature` at Gendarme 20: the same component as Supreme Charge with one higher multiplier and one extra roll of the weapon's dice on a confirmed critical. No save, stun or stagger.

## Contract map

| ID | Behaviour and native contract | Offline evidence (`Test-CavalierGendarme.ps1`) | Needs the game |
| --- | --- | --- | --- |
| C04C-1 | The archetype removes the three Tactician tiers with their picks and Supreme Charge. The Tactician resource, commands and choices exist only as grants of those features, so nothing of them remains. Combat picks at 1, 3, 6, 9, 12, 15, 18 and 20, one each. | the genuine native `ProgressionData` applies the archetype: accepted, every level counted, base entries untouched | the level-up screen, a legal and an ineligible mounted feat, a teamwork feat taken as an ordinary pick |
| C04C-2 | Proficiencies, order, mount, Challenge, Banner, charge features and Demanding Challenge are the class's own entries and stay. Order and mount progressions follow the class, not the path. | each kept feature at its level, once; all six orders and the mount bound to the class with no archetype condition | both paths created and retrained in both directions, Paw with its dog |
| C04C-3 | x3, or x4 with a longspear; on a confirmed critical one extra chunk with the weapon's own dice and no bonus. A global handler of `RuleCalculateDamage` adds it: that is after everything that prepared the weapon's damage, in either phase and any order, and before the target's own handlers, so the copy has the weapon's alignment, material, magic and reality and every defense meets it. Equipment can still enhance the weapon damage during the rule's own handlers, so the copy is matched once more at the calculation itself. If the target's immunity cancels the critical, the chunk is removed. | one real strike end to end: hits, criticals, the charter's 72, an unconfirmed threat, critical immunity, native incorporeal defenses with and without a ghost touch weapon, and DR 5/good against an alignment a buff gives the weapon late in its preparation, both added before and after the capstone, damage reduction once across both chunks, magic-bypassed reduction, another critical, no save with the product's own Supreme Charge lookup | a real critical with real dice |

## Decisions

- **The base picks at 6, 12 and 18 are kept, not removed and added again.** Both paths pick from the same native selection, so the gendarme still has exactly one pick at each of those levels and eight in all. `Gendarme.CombatSelection` stays reserved and unused.
- **The native fighter selection is the pool.** The Mounted Combat feats are already offered there, and any other installed mod's feats follow the same native rules.
- **The archetype names its class itself.** The native lookup searches only the classes the game currently offers. While the Cavalier is hidden or withdrawn, a saved gendarme must still resolve.

## Known limit, to be settled in 08A

The game stores combat picks by selection and class level. A character who takes the same native fighter selection at the same level of two classes (Fighter 1 and Gendarme 1, or Fighter 6 and Cavalier 6) gets both feats, but both class tabs show the first one (04C review r01, P3). It affects the base path since Sprint 01 as well. The reserved `Gendarme.CombatSelection` identity is the planned correction, with the multiclass checks of C08A-2, before the class is offered.
