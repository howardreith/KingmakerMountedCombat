# Sprint 08: the armor on every animal, and the closing review

The renderer and the shapes are those of [Sprint 07](SPRINT-07-ARMOR.md). `BardingFits` gives each kind of animal its own measures, by the animal's own blueprint and never by its name, its fur or
its number of bones. A kind without a fit is drawn as it was, and its suit works.

Each animal is one game, `barding-on<animal>`: bare, in leather, in a breastplate and in full plate; alone, ridden, riding, striking and charging; in its small form first, where it starts small (too small for the rider, but for the halflings' Dog and Wolf), and in the same leather through a growth for a moment and its lasting one; the dogs, the Wolf and the Leopard under a halfling, because a human of ordinary size rides neither a Riding Dog nor a Leopard of its ordinary grown size;
in plate alone also the charge, the seat with the drawing hidden, death (dealt by the test after the rider has got off; nobody was knocked down) and raising; one size of rider for each animal;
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
part by the slope the Wolf stood on: see "What a slope did to the question" in [SPRINT-07-ARMOR.md](SPRINT-07-ARMOR.md). The parts are the armor's own now, the limits are unchanged, and the piece before the chest is cut so that less of it lies under the throat. The failed run stays failed. With the new cut the Wolf passed
(OLD LAPTOP, 52903393026, `ef2715df`).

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
| BD08D2 | `bearboar-bear-saveplay` and its loading run on the builds `337248d3` and, for `barding-plain`, `3ee0efae`, both before 0.3.9 was merged in; plan `barding-plain`: the same life of a suit as `barding-life` with the drawing switched off, on the Bear and on the Horse, and two charges on the Bear that must be alike to the rules, one with nothing drawn and one with the armor drawn: orders and after how long the two are free again, weapons, attack rolls with their bonus and its sources, damage from the dice to the wound, buffs; both attacks of a charge have the plan's own attack dice. A save made by the build before the drawing and loaded by this one was not played: the save plans load with the build that saved |
| BD08D3 | plan `barding-seen`: two suited animals standing, and the page of one of them, three times each with the armor drawn and not, in turn in one game. Plan `barding-swaps`: ten changes of suit on one of them. Plan `barding-fought`: the same two in a fight, three times each; before the first enemy comes and after the last is gone both are asked in the saddle whether they wear their armor, and none may have come off in between |
| BD08D4 | the decisions below |

The three together refuse a middle or a high frame time that is a quarter and a millisecond above the one without drawn armor, all frames of a window together taking a tenth and half a millisecond more
each, more than eight kilobytes a frame beyond a tenth more, any armor and any look at the animals that took more than a tenth of a second, one of the ten changed armors that comes more than a second after the game's slot holds the suit (the first suit of each animal is not held to that: on the laptop the first one came after 1.1 s), and anything that is left over: with two suits on there is one material for each armor made and one for each worn, after the second change as after the tenth, and with none on only the first.
It compares drawn with not drawn in one build, on two Horses; it does not compare with a build that has no drawing at all, nor measure a crowd, a long ride or a Monitor Lizard whose armor was refused. Like `barding-cost` it also counts frames over a tenth of a second, compares the
wait for the page by itself, and `barding-fought` wants two blows inside the measured frames of each fight. `barding-seen` and `barding-swaps` strike one blow at their end, because the record of a run without any is not believed. `scripts/Test-BardingCloseout.ps1` tries the three readers on sound and broken runs.
The fight has two enemies, because the older guard of the test plans allows no more; it is not a crowd.

The three were one plan until 2026-12-31. It never came to its end inside the 480 seconds a plan may take: twice on DATA all eighteen windows were measured and the time ran out in the changes of suit (`barding-seen-02`) or just after them (`-01`), and on OLD LAPTOP (52936583191), where a frame takes twice as long, in the last round. The limit was not raised and no window was made shorter; the
plan was cut in two, and the first half was played once more with the changes of suit in it (OLD LAPTOP, 52960470719, `337248d3`): the game passed, everything restored, and the reader refused it, because without the fights nobody struck and the run's record of events was empty. It had also taken 457 of the 480 seconds. So the changes of suit became the third plan. Those four games stay failed. What they had measured is no proof, but it shows what to expect: the middle frame took at most 1.0 ms longer with the armor drawn (13.3 and 14.3 ms standing; on the laptop 31.2 and 32.2 in a fight; in the last of them, on the laptop, 27.8 and 28.0 standing, 28.2 and 28.3 on the page), the first armor of a kind 7 to 24 ms, once.

**What it costs** (OLD LAPTOP, all three on `f80b8396`; `kmtest` unknown, recovered from the laptop **pass**, everything restored; the middle one of three windows each):

| | Without the armor drawn | With it | 95 of 100 frames under |
|---|---|---|---|
| Standing, two suited Horses (`barding-seen`, 52966145115) | 27.7 ms | 27.7 ms | 30.9 and 30.7 |
| The inventory page, opened again and again (the same game) | 28.2 ms | 28.3 ms | 45.0 and 44.6 |
| In a fight with two enemies (`barding-fought`, 52969494965) | 31.1 ms | 31.4 ms | 35.4 and 35.7 |

Memory asked for in a frame differs by less than one in a hundred. No look at the animals took longer than 32 ms. In ten changes of suit (`barding-swaps`, 52972411522) one armor was already there and one was made, at the first change; neither was made again, each came within 0.9 s of its suit, and nothing was left at the end.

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
4. If another of your mods opens the equipment page for animals, look at the figure there. *It wears what the animal wears.* The game alone shows no such page for an animal.
5. Put on one of the four named suits, if you have one. *Its trim is its own.*
6. Take the suit off, and put it on another of your animals. *Nothing stays behind, and the other one wears it in its own size.*

Please note for each animal: accept it, change it (what?), or rather no drawn armor at all. An animal without drawn armor keeps its suits and their numbers.

## Every animal in every class

*Accepted* means that a game of that animal passed on numbers: on foot, ridden, moving and striking the armor lies on the coat and keeps out of the rider within the limits of the test, and it goes when it should. Charge, death, raising and the seat with and without armor were played in plate alone, the small form in leather alone, and each animal with one size of rider. (One later game went further, on the Bear: `barding-reduced`, below.) It is no word on how it looks; that judgment is the owner's, and it is still open for every line.

| Animal | Light | Medium | Heavy | Game (OLD LAPTOP unless said) | Drawn again after a load |
|---|---|---|---|---|---|
| Horse (the three named suits too, on foot) | accepted | accepted | accepted | 52851523280 | not looked at |
| Bear | accepted | accepted | accepted | `barding-onbear-01` (DATA) | not looked at |
| Smilodon | accepted | accepted | accepted | 52862279560 | leather |
| Riding Dog | accepted | accepted | accepted | 52910450687 | not loaded |
| Dog | accepted | accepted | accepted | 52907636798 | leather |
| Wolf | accepted | accepted | accepted | 52903393026 | leather |
| Leopard (also small, before the rider of this game can ride it) | accepted | accepted | accepted | 52884990464 | leather |
| Boar | accepted | accepted | accepted | 52923190077 | leather |
| Elk | accepted | accepted | accepted | 52897409391 | leather |
| Mammoth (never a saddle) | accepted | accepted | accepted | 52890800520 | not loaded |
| Monitor Lizard | accepted | accepted | accepted | 52930756429 | leather |
| Ekundayo's wolf | **saved and loaded only:** known by his own blueprint, drawn, saved, loaded and taken off, in the Wolf's measures of today; how it lies in motion was measured on the Wolf | **no evidence** on him | **no evidence** on him | 52977254475 (`f80b8396`), saved and loaded | leather |

Failed at the end: none. Left out on purpose: none; every animal that may wear a suit has a drawing for each class. An animal that may not wear one has none, and a model that cannot be read or a skeleton of another build has none either, with the suit working as before.

What is known to be imperfect, for the owner's eye:

- **Wolf:** the leather is close to the color of the fur, and a band of fur shows; in a few frames of one fidget the mail lies a millimetre deeper than the test allows, so a game that looks just then is refused.
- **Dog and Riding Dog:** in one fidget the mail before the chest goes a little farther under the fur than the test allows. The Riding Dog lifts a hind leg in front of its armor in another.
- **Boar:** the band before the chest stands apart from the rest of the leather.
- **Horse:** the reins show through the plate beside the rider's knee.
- **Mammoth, Monitor Lizard:** the armor touches the rider's leg for a moment, up to 6.2 cm deep during an attack on the Mammoth and 5.3 cm on the moving Monitor Lizard; 8 are allowed. "Keeps out of the rider" means within that.
- **The first suit of a kind:** it shows after about half a second, on the laptop once after 1.2, because it is made beside the game. Making it took the game's own time 6 ms in the middle of 81 armors on DATA (at most 13) and 15 ms of 75 on OLD LAPTOP. Twice there a look took about 0.18 s, on the Dog (52907636798) and on the Horse (52857005746): a short stop one can see. Neither came back in the other games of the same animals, and its cause is not known.
- **Bear, Smilodon, Mammoth, Wolf, Boar, Monitor Lizard:** corners of the piece before the chest, behind the tail and at the forelegs lie under the fur in every pose.

The three named suits (Stagrunner, Cartguard, The Last Outrider) are drawn as their own classes with a trim of their own, on the Horse alone; on the other animals each is the shape of its class, which the table covers, and the
trim is a color. A mixed party is the two dogs side by side in different suits, and the Horse beside the Riding Dog. Magic changes nothing in the drawing, by design.

## Every item

*As it was played up to the review of 2026-12-31.* The chain shirts +1 to +5, every suit +4 and +5 and The King's Courier came with that review ([catalog](CATALOG.md), [shops](SPRINT-04-COMMERCE.md)); what was played of them stands in [REVIEW-R2.md](REVIEW-R2.md).

| Item | Who sells it, from when | Bought from that seller in a game | Worn in a game | Sold back in a game | Drawn |
|---|---|---|---|---|---|
| Leather | Oleg and the capital's smith, from the start | from both | yes | yes, to both | light |
| Studded leather | the same | from Oleg | yes | yes, and bought back | light |
| Chain shirt | the smith, from the start | seen on his shelf | yes, from a test shop | no | light, as rings |
| Breastplate, full plate | the smith, from the start | yes | yes | no | medium, heavy |
| The three suits +1 | the smith, from the start | seen on his shelf | studded leather and breastplate | no | as their class |
| The three suits +2 | the smith, once the third chapter's quest has begun | breastplate | breastplate | no | as their class |
| The three suits +3 | the smith, once the fourth chapter's quest has begun | studded leather | studded leather and full plate | no | as their class |
| Stagrunner, Cartguard, The Last Outrider | nobody; one place each | found once, in its place | yes | no | as their class, with a trim |

Oleg has nothing magic. Five of the nine magic suits were worn in a game; the numbers, prices and names of all nine are asked in tests. Selling goes by the game's own trade for every suit.

## The five decisions

*Of the time before the review of 2026-12-31.* Today's are in [REVIEW-R2.md](REVIEW-R2.md) and, point by point, in [EVIDENCE.json](EVIDENCE.json).

| Part | Decision | Why, and what would change it |
|---|---|---|
| Equipment: suits, wearers, training, numbers, saves | HOLD | Everything written is in and no fault that would stop it is known. Two things are missing. Play: an owner's campaign with the owner's own mods, one evening by the sheet of Sprint 06. And evidence that no evening gives: [EVIDENCE.json](EVIDENCE.json) names what is open for each criterion, first a campaign's save opened with the mod taken out, one made before the mod, a capital that is upgraded, and a crowded fight. The owner decides whether those are to be made up or accepted as risks |
| Shops | HOLD | Oleg and the capital's own smith sell and buy back in games. A player has not reached the smith by playing. The same evening settles it |
| The three named suits | HOLD | Each was found, once, in its real place, after a test start. A place entered with this mod needs the mod from then on. The owner decides whether that is acceptable for a release |
| Drawn armor | HOLD | All eleven animals passed in all three classes by numbers, and none is left out. Only the owner can say whether it looks good enough, and nobody has been asked yet: one word per animal in the sheet above; an animal that is refused loses its drawing and keeps its suits. Besides that the cost against a build without any drawing, a crowd, and a save carried over from such a build were not measured |
| All of it | HOLD | Seventeen draft pull requests wait for the owner's review. Nothing is merged, released, tagged, installed or numbered |

The games named above were played on builds that rest on 0.3.8. Since then the release 0.3.9 (riders and animals whose size changes) and Mounted Pounce came in from main, and the two meet barding in one place: a human made small can ride a Bear, a Leopard or another companion of medium size,
which then has no saddle. The armor's back was closed there, under the rider. It is open now for whoever sits, with a saddle or without. Plan `barding-reduced` plays that on the Bear, on a build with 0.3.9: mounted in plate, changed to mail and leather while riding, in a blow, through a growth with its saddle and back, and dismounted. It passed (OLD LAPTOP, 52989175923, `317f023e`; `kmtest` unknown, recovered from the laptop **pass**, everything restored): all three classes were open under the rider, the plate closed again on foot, and it was the same armor through both changes of size. How the rider sits in the moments of the growth itself was not measured, only before and after.
Not played then: an animal in armor that strikes all its blows in a Mounted Pounce, a rider made larger, and a human made small on any other animal in armor than the Bear. The plans `barding-pounce` and `barding-reducedboar` ask for these. (Halflings, who are small by nature, rode the Riding Dog, the Dog, the Wolf and the Leopard in armor.)

What is still a risk: the owner's full set of mods was never run together; the time a fight costs was measured with two suited animals and two enemies, not a crowd; a save of a build without the drawing was not loaded by one with it
(nothing of the drawing is saved, which a test asserts); no journey longer than to the capital and back. Next, if something is refused: one line in the play sheet names the animal and the class, `BardingFits` holds that animal's
measures alone, and leaving an animal out of it takes its drawing away and nothing else.

### How the native runs were counted

Until 2026-12-30 18:10 the helper that starts a plan on DATA gave each run a native batch of its own, so the workflow guard's limit of two failed attempts and five plans in a batch could not take effect by itself. Two plans, `barding-horse` and `barding-fitting`, were played a third time on DATA after two failures, each time from a corrected commit; both third runs passed. Since then there is one batch per pull request, and the helper refuses a plan with two failed runs on DATA, earlier ones included. Such plans are played on OLD LAPTOP. The first Mammoth game belongs to this sprint and was charged to the time allowance of the seventh, and the second Smilodon game the other way round.
