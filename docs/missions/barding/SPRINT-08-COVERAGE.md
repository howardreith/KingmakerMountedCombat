# Sprint 08: the armor on every animal, and the closing review

The renderer and the shapes are those of [Sprint 07](SPRINT-07-ARMOR.md). `BardingFits` gives each kind of animal its own measures, by the animal's own blueprint and never by its name, its fur or
its number of bones. A kind without a fit is drawn as it was, and its suit works.

Each animal is one game, `barding-on<animal>`: bare, in leather, in a breastplate and in full plate; alone, ridden, riding, striking and charging; too small for its rider first, where it starts small, and in the same leather through a growth for a moment and its lasting one; the dogs, the Wolf and the Leopard under a halfling, because a human never rides a Riding Dog or a Leopard;
grown for a moment once more in plate (the game alone counts one change of size at a time, so only the Riding Dog and the Horse grow then), dead and raised. The Leopard, the Elk and the Monitor Lizard are also drawn with a model that counts as unreadable, then refused as if their skeleton were another one, given a new figure by another shape, and drawn again after a journey to the capital and back. `scripts/runtime/Assert-BardingBodies.ps1`
reads each of them, and `scripts/Test-BardingPilot.ps1` tries it on sound and broken runs made up from each plan's own steps. How the armor looks is for eyes, on the four pictures (`-side`, `-front`,
`-rear`, `-play`) of the steps that ask for them: bare, small, on foot and ridden in each class, and dead. The looks after a fight and after a raising have numbers and no picture; the fights have the pictures the
seat steps take on the way.

## Dogs, Wolf and Leopard

| Contract | How |
|---|---|
| BD08A1 | plans `barding-onridingdog` and `barding-ondog`, each with its own fit: the two have one body, and the backs their armor is cut from lie 18 cm apart. In the first game another owner's Dog is dressed before the Riding Dog, in the second another owner's Riding Dog before the Dog; whoever was first keeps armor, material and back, and the other gets its own |
| BD08A2 | plan `barding-onwolf`; `bearboar-ekunwolf-saveworn` and its loading run for Ekundayo's wolf, by its own blueprint |
| BD08A3 | plan `barding-onleopard`: while it is too small for its rider, grown, striking and charging, with the seat with and without the armor |
| BD08A4 | the same plans: every class on every animal, taken off, and the Leopard unreadable and after a journey; a load in a fresh process, with the drawing before and after the suit comes off, is in the eight `saveworn` plans: Dog, Wolf, Ekundayo's wolf, Leopard, Boar, Elk, Smilodon and Monitor Lizard, all in leather. Horse, Riding Dog, Bear and Mammoth have no drawing after a load; their suits do |

**The Wolf's plate failed a game, and why.** `barding-onwolf` on OLD LAPTOP (52877266781, `299e7955`; the game passed, everything restored, the reader refused it) found 0.667 of one of the twelve parts of the plate under the coat. It was nine points at the rim under the turned throat, cut out as a
part by the slope the Wolf stood on: see "What a slope did to the question" in [SPRINT-07-ARMOR.md](SPRINT-07-ARMOR.md). The parts are the armor's own now, the limits are unchanged, and the piece before the chest is cut so that less of it lies under the throat. The failed run stays failed; the Wolf counts in plate
only when its new game has passed.

**Limit for Ekundayo's wolf.** The test gives Ekundayo's companion to a hired character of the test campaign. Ekundayo's own story, a rename and a change of owner were not played: there is no such save among
the test campaigns. Nothing of the mod looks at a name, a quest or an owner's identity to draw an armor.

## Boar and Elk

| Contract | How |
|---|---|
| BD08B1 | plan `barding-onboar`: the Boar strikes, charges, falls and is raised in armor; how the armor lies on chest and shoulders in those moments is for eyes |
| BD08B2 | plan `barding-onelk`: the armor against its rider and the seat with and without it are asked apart; its armor ends before the neck, so head and antlers stay free |
| BD08B3 | too small for its rider, grown, alone, ridden and riding in the same plans; `bearboar-boar-saveworn` and `bearboar-elk-saveworn` with their loading runs |
| BD08B4 | every class on both; the Elk refused for a skeleton that counts as another one is the control of a fit that fails: no armor, the same suit, numbers and saddle, no second try on that figure, and its armor on the next |

## Mammoth and Monitor Lizard

| Contract | How |
|---|---|
| BD08C1 | plan `barding-onmammoth`: the Mammoth never has a saddle: its armor is closed on the back, and open under a rider; alone, ridden, riding, striking, charging, grown, dead and raised. Slopes were not sought out |
| BD08C2 | plan `barding-onmonitorlizard`: the coat asked about at every look is the animal's own, never the armor; its small form first |
| BD08C3 | the Monitor Lizard with a model that counts as unreadable, and then refused for its skeleton: no armor, the same suit, numbers and saddle; its armor on the next figure. An armor that did not fit is not tried on that figure again, so it costs one look |
| BD08C4 | every class on both, with the Monitor Lizard a journey to the capital and back, and the count of meshes, materials, pictures and parts at the end |
