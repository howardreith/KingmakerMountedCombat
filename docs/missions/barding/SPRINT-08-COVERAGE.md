# Sprint 08: the armor on every animal, and the closing review

The renderer and the shapes are those of [Sprint 07](SPRINT-07-ARMOR.md). `BardingFits` gives each kind of animal its own measures, by the animal's own blueprint and never by its name, its fur or
its number of bones. A kind without a fit is drawn as it was, and its suit works.

Each animal is one game, `barding-on-<animal>`: bare, in leather, in a breastplate and in full plate; alone, ridden, riding, striking and charging; too small for its rider first, where it starts small; the dogs, the Wolf and the Leopard under a halfling, because a human never rides a Riding Dog or a Leopard;
grown, dead and raised. The Leopard, the Elk and the Monitor Lizard are also drawn with a model that counts as unreadable, and again after a journey to the capital and back. `scripts/runtime/Assert-BardingBodies.ps1`
reads each of them, and `scripts/Test-BardingPilot.ps1` tries it on sound and broken runs made up from each plan's own steps. How the armor looks is for eyes, on the four pictures of every
`draw` step (`barding-draw-*-side`, `-front`, `-rear`, `-play`).

## Dogs, Wolf and Leopard

| Contract | How |
|---|---|
| BD08A1 | plans `barding-on-ridingdog` and `barding-on-dog`, each with its own fit; another owner's Dog wears leather through both games and must keep its own armor and material, also while the rider's Dog wears something else |
| BD08A2 | plan `barding-on-wolf`; `bearboar-ekunwolf-saveworn` and its loading run for Ekundayo's wolf, by its own blueprint |
| BD08A3 | plan `barding-on-leopard`: while it is too small for its rider, grown, striking and charging, with the seat with and without the armor |
| BD08A4 | the same plans: every class on every animal, taken off, and the Leopard unreadable and after a journey; a load in a fresh process is in the `saveworn` plans of each animal |

**Limit for Ekundayo's wolf.** The test gives Ekundayo's companion to a hired character of the test campaign. Ekundayo's own story, a rename and a change of owner were not played: there is no such save among
the test campaigns. Nothing of the mod looks at a name, a quest or an owner's identity to draw an armor.

## Boar and Elk

| Contract | How |
|---|---|
| BD08B1 | plan `barding-on-boar`: the Boar strikes, charges, falls and is raised in armor; how the armor lies on chest and shoulders in those moments is for eyes |
| BD08B2 | plan `barding-on-elk`: the armor against its rider and the seat with and without it are asked apart; its armor ends before the neck, so head and antlers stay free |
| BD08B3 | too small for its rider, grown, alone, ridden and riding in the same plans; `bearboar-boar-saveworn` and `bearboar-elk-saveworn` with their loading runs |
| BD08B4 | every class on both; the unreadable Elk is the control of a fit that fails: no armor, the same suit, numbers and saddle |

## Mammoth and Monitor Lizard

| Contract | How |
|---|---|
| BD08C1 | plan `barding-on-mammoth`: the Mammoth without a saddle, so its armor has a closed back wherever none is drawn; alone, ridden, riding, striking, charging, grown, dead and raised. Slopes were not sought out |
| BD08C2 | plan `barding-on-monitorlizard`: the coat asked about at every look is the animal's own, never the armor; its small form first |
| BD08C3 | the unreadable Monitor Lizard: no armor, the same suit, numbers and saddle; back again on the next good view |
| BD08C4 | every class on both, with the Monitor Lizard a journey to the capital and back, and the count of meshes, materials, pictures and parts at the end |
