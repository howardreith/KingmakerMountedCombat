# The owner's review R2 of the barding drafts

What the review of 2026-12-31 asked for, what was found, what was changed, and what is still open. The criteria of Sprints 01 to 08 stay as they were; the points CAT1, CAT2, SHOP1, SHOP2, LOOT1, LOOT2 and LOOT3 are kept beside them
in [EVIDENCE.json](EVIDENCE.json) under `review`, each with the games it needs, and decisions on equipment, commerce, loot, visuals and the combined draft. `scripts/runtime/BardingLedger.ps1` refuses a claim that rests only on older games
without a word on why they still count.

Reviewed head: `3fcd4b44`, with main `14d10728` (0.3.10) merged in, history intact. Everything stays a draft.

## Findings, and what was done

"Before" is the build of the reviewed head, "after" this one; both by the same offline cases, which run the game's own assemblies without the game (`scripts/Test-MountedInteractionBehavior.ps1`). The logs are kept in the lab.

| Finding | What it was | What was done | Before | After |
|---|---|---|---|---|
| Custody: the very suit | A suit on its way between bags and animal could be lost, doubled or taken for another's | The transfer names the one item and its lock outlives a failure; nothing is ever made in its place, nothing of anybody else's is taken back | 9 of 14 fail | 14 of 14 pass |
| Armor of another mod | The look that reckons a trained animal's numbers again stopped before the guard was asked, so another author's armor and its second modifier could be counted wrongly | The question whether it is a suit of this mod comes first; a gain, loss or penalty of Call of the Wild counts once | 5 of 5 fail | 5 of 5 pass |
| The list said "no change" | Leather against a chain shirt under Mage Armor changes Mobility, Athletics and Stealth by two while armor class, speed and attack stay | The checks are named in the list and in the question before an exchange; where the effect cannot be reckoned safely the list says so | 8 of 10 fail | 10 of 10 pass |
| A drawing that failed once | One failure to read a model stayed in the shared store, so a second wearer and both wolves went without | A failure belongs to the one figure and is tried again a few times, at longer intervals, and logged once | 5 of 7 fail | 7 of 7 pass |
| The first frames of a ride | The closed back could lie across the rider's legs while the open one was being made | It is taken off in the frame the rider gets on, before it is seen, and nobody else's | 4 of 4 fail | 4 of 4 pass |
| A place passed by | A chest that had once shown a suit kept its identity in the save, so a mere visit tied the campaign to the mod | The chest's memory of a suit goes when the area is left; the campaign's own visit note stays ([Sprint 05](SPRINT-05-LOOT.md)) | no case of its own on the older build | passes |
| A second suit, found while testing this review's own work | The memory of a suit that was taken went at once, its row on the list only with the next place. Where the game takes a part of a place away and brings it back within one visit, the container would have been given a second one | The row goes in the same moment | 2 of 4 fail, on a build of this branch that was never pushed | 4 of 4 pass |
| Unloading the mod | After an unload the lists of loot still held the suits, so another campaign in the same process could be given one | The unload takes this mod's rows out again, and only those; a start that failed leaves none behind | 9 of 9 fail, 5 of them by this; the other 4 ask for places the older build did not have | 9 of 9 pass |
| The evidence | Twelve criteria were called carried by older games without a reason, one by no game at all | The reader refuses both; the ledger was written anew | accepted | refused |
| The test of the removal | `Test-CavalierPublic.ps1`, which the ordinary gate does not run, had been failing since Sprint 05: its made-up campaign had no map objects, no merchants' tables and no places left behind, and the check before the removal now reads them | The made-up campaign has them; the check itself was not loosened | fails | @PUBLIC@ |

## When the mod can be removed

`KMC_CLEANUP` is refused, with the reason in its box and in the log, while the campaign holds anything of this mod: a suit worn, in the bags, in the stash, or laid into a container by the player; the memory of a suit that an older draft build left in a container; the feat; or an area file that cannot be read.
It becomes possible when the suits are sold, the feat is gone with a respec, and a place with such an old memory was visited once more. Not in the way are: what the merchants still offer and what they remember of it, which the clean save leaves out; a named suit that nobody has taken, which
is this mod's own row and goes with it; and the visit notes, which stand in the game's own list of visited places, name nothing of this mod and mean nothing without it. What the game with and without the mod showed stands under *Played*.

## What was added

- **Catalog:** 25 designs for sale: leather plain; studded leather, chain shirt, breastplate and full plate each plain and +1 to +5 ([catalog](CATALOG.md)). If a donor of the game's own for the later part is missing or another than expected, none of
  the later part is offered, the log says so once, and the older suits go on.
- **Shops:** Oleg as before; the capital's smith in five stages, 9, 13, 17, 21 and 25 designs, each delivered once with a receipt of its own ([shops](SPRINT-04-COMMERCE.md)).
- **Saddler:** Mara Venn by the horses, in the test host alone. An ordinary campaign never meets her. What is missing for her stands in [Sprint 04](SPRINT-04-COMMERCE.md).
- **Finds:** The King's Courier, and new places for Stagrunner and The Last Outrider ([places](SPRINT-05-LOOT.md)). Who has one from a former place keeps it and gets no second.

## New games

| Plan | What it asks |
|---|---|
| `barding-tiers-light`, `barding-tiers-heavy` | every tier bought, compared, worn and sold |
| `barding-supply` | the five stages, with the quests' own states |
| `barding-courier` | Freedom of Movement on the animal alone, against the same suit without it |
| `barding-saddler` | the prototype, in both squares |
| `barding-pounce` | a Smilodon in plate pounces in real time and in turns, under a Halfling at their own size and enlarged |
| `barding-reducedboar` | a reduced human on a second animal; with `barding-reduced` and `barding-onmammoth` also every drawn frame from the mounting on |
| `barding-crowded` | the cost of drawing in a fight of twelve enemies |
| `cavalier-removal` and its second part | both merchants stocked, a suit bought, the removal refused, the suit sold, the save cleaned and opened without the mod |

## Played

@PLAYED@

## Two short stops

Twice on the laptop a look at the animals took about 0.18 s (52907636798, 52857005746). The kept results say where: both times as the first plate of a game was made, once within the work itself (181.9 of 182.5 ms) and once outside it (184.5 ms, the work
13.8). The same work took 8 to 17 ms at every other time. That speaks for a stop of the whole game that happened to fall there, such as the clearing of its memory, but it does not prove it. The mod now counts how often the memory was cleared in its
longest look, so the next such stop says so itself. @STOPS@
