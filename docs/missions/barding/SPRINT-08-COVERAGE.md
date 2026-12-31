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
| BD08A4 | the same plans: every class on every animal, taken off, and the Leopard unreadable and after a journey; a load in a fresh process, with the drawing before and after the suit comes off, is in the eight `saveworn` plans: Dog, Wolf, Ekundayo's wolf, Leopard, Boar, Elk, Smilodon and Monitor Lizard, all in leather. Horse, Riding Dog, Bear and Mammoth have no drawing after a load. The Horse's and the Bear's suits were loaded without looking at a drawing; no suit was loaded on a Riding Dog or a Mammoth |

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
| BD08B4 | every class on both; the Elk refused for a skeleton that counts as another one is the control of a fit that fails (that a neighbour keeps its armor meanwhile is seen on the Horse, in `barding-drawn`): no armor, the same suit, numbers and saddle, no second try on that figure, and its armor on the next |

## Mammoth and Monitor Lizard

| Contract | How |
|---|---|
| BD08C1 | plan `barding-onmammoth`: the Mammoth never has a saddle: its armor is closed on the back, and open under a rider; alone, ridden, riding, striking, charging, grown, dead and raised. Slopes were not sought out |
| BD08C2 | plan `barding-onmonitorlizard`: the coat asked about at every look is the animal's own, never the armor; its small form first |
| BD08C3 | the Monitor Lizard with a model that counts as unreadable, and then refused for its skeleton: no armor, the same suit, numbers and saddle; its armor on the next figure. An armor that did not fit is not tried on that figure again, so it costs one look |
| BD08C4 | every class on both, with the Monitor Lizard a journey to the capital and back, and the count of meshes, materials, pictures and parts at the end |

## The end

| Contract | How |
|---|---|
| BD08D1 | the table of animals and classes below, from the eleven plans of drawn armor and the save plan of Ekundayo's wolf |
| BD08D2 | `bearboar-bear-saveplay` and its loading run on the combined build, on the closing build; plan `barding-plain`: the same life of a suit as `barding-life` with the drawing switched off, on the Bear and on the Horse, and two charges on the Bear that must be alike to the rules, one with nothing drawn and one with the armor drawn: orders and after how long the two are free again, weapons, attack rolls with their bonus and its sources, damage from the dice to the wound, buffs; both attacks of a charge have the plan's own attack dice. A save made by the build before the drawing and loaded by this one was not played: the save plans load with the build that saved |
| BD08D3 | plan `barding-seen`: two suited animals standing and on the page, three times each with the armor drawn and not, in turn in one game; then ten changes of suit. Plan `barding-fought`: the same two in a fight, three times each |
| BD08D4 | the decisions below |

`barding-seen` and `barding-fought` refuse a middle or a high frame time that is a quarter and a millisecond above the one without drawn armor, all frames of a window together taking a tenth and half a millisecond more
each, more than eight kilobytes a frame beyond a tenth more, any armor and any look at the animals that took more than a tenth of a second, an armor that comes more than a second after the game's slot holds the suit, and anything that is left over: with two suits on there is one material for each armor made and one for each worn, after the first change as after the tenth, and with none on only the first.
It compares drawn with not drawn in one build, on two Horses; it does not compare with a build that has no drawing at all, nor measure a crowd, a long ride or a Monitor Lizard whose armor was refused. Like `barding-cost` it also counts frames over a tenth of a second, compares the
wait for the page by itself, and `barding-fought` wants two blows inside the measured frames of each fight. `scripts/Test-BardingCloseout.ps1` tries both readers on sound and broken runs.
The fight has two enemies, because the older guard of the test plans allows no more; it is not a crowd.

The two were one plan until 2026-12-31. It never came to its end inside the 480 seconds a plan may take: twice on DATA (`barding-seen-01`, `-02`) all eighteen windows were measured and the time ran out in the changes of suit, and on OLD LAPTOP (52936583191), where a frame takes twice as long, in the last round. The limit was not raised and no window was made shorter; the
plan was cut in two. Those three games stay failed. What they had measured is no proof, but it shows what to expect: the middle frame took at most 1.0 ms longer with the armor drawn (13.3 and 14.3 ms standing; on the laptop 31.2 and 32.2 in a fight), the first armor of a kind 7 to 18 ms, once.

[EVIDENCE.json](EVIDENCE.json) now has all 68 criteria: the 44 of Sprints 01 to 06 with the decision on the equipment, and apart from them (`drawn`) the 24 of Sprints 07 and 08 with a
decision of their own. The drawn armor on HOLD never holds up the equipment. Each of the 24
rests on the games of its own animals, by a list in the reader (`BardingLedger.ps1`) and not in the ledger, and for READY each on one run that is whole: passed, restored, of today's product, test host and
readers, with its hashes; a run that failed or left something behind stays in it and says what became of it before
anything is READY.

## Play sheet for the drawn armor

About fifteen minutes, after the [sheet of Sprint 06](SPRINT-06-PLAYABLE.md) and with the same copy of a campaign. The questions are about taste, which no test answers.

1. Put a light, a medium and a heavy suit on your animal, one after the other, and look at it from the side, the front and behind. *Leather, mail and plate differ at a glance, and the animal is still the
   same animal.* Does it look like armor to you?
2. Mount, walk, run, charge, and look again. *Saddle and rider are where they were without the suit.* Look at the shoulders and the hind legs while it runs: does skin come through, and does it bother you?
3. On a Horse in plate, look beside the rider's knee from close by. *The reins show through the front piece in two small places.* This is known.
4. Open the inventory. *The figure wears what the animal wears.*
5. Put on one of the three named suits, if you have one. *Its trim is its own.*
6. Take the suit off, and put it on another of your animals. *Nothing stays behind, and the other one wears it in its own size.*

Please note for each animal: accept it, change it (what?), or rather no drawn armor at all. An animal without drawn armor keeps its suits and their numbers.
