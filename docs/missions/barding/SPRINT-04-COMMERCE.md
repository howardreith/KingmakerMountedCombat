# Barding, Sprint 04: the catalog and the merchants

## Catalog

The suits are in [CATALOG.md](CATALOG.md). Two things decide how they reach a merchant.

**Rows on the merchant's own table.** A shared table of the game is a list of fixed rows, and a campaign remembers which rows it has already received. A row the mod adds
therefore enters a new campaign with the first visit and an old campaign with the next opening after a load, once, and is never filled up again. Both of Oleg's units (first visit
`67db4b8bacc69e643880f0a4ed6dff6f`, later `5db389e0409ef534d81358555e6ab99d`) use the one table, so there is one stock. The mod writes a new list with its rows at the end; it never moves, changes
or removes a row of the game or of another mod, and repeating it changes nothing (`BardingMerchants`). Without its table a merchant gets nothing, the log says so once, and suits a save already
holds still work.

**What a campaign remembers.** The game keeps the rows, sold out or not, in the save. A suit nobody bought belongs to nobody, so it is no reason to keep the mod: while the
save for removing the mod is written, the tables are without the mod's suits and without the memory of its rows, and afterwards everything is back in its place (`BardingMerchantMemory`).
A suit the player sold is in the merchant's stock and leaves with it. A suit the player owns still stops the removal, as before. A table that cannot be read stops it as well.

**Sold back.** The game throws away a plain thing that was sold to a merchant when he is visited again a week later, but only if the campaign was not loaded in between: the save keeps no word of when it was
sold. A suit stays in either case: the mod takes the time of the sale off it at the moment it comes onto a merchant's table, also while the mod is switched off.

**Switched off.** While the mod is switched off in the mod manager, a merchant this campaign has not yet met with the mod's rows gets none, so playing on without it does not make the campaign need it. Where
it has met them they stay, because the game would otherwise fill up what was bought out when the mod is switched on again.
The rows change in the moment of switching and before each area is made, because the mod manager asks a mod that is switched off for no update.

If the rows are away for a while and come back, the game takes the unsold ones out and puts the same number in again; a player who had bought them out then finds new ones. That
is the game's way with any mod's rows, and it needs the mod to be taken out and put back in between.

### How it is tested

- `barding-shop` (native plan): Oleg's own table in the game's trade window: the four suits beside all his own goods, bought out, one sold back; then one suit of every class and enhancement on a Horse.
- `bearboar-bear-saveshop` and its loading run: a table with a kind bought out and one of it sold back, and a magic suit sold to him, over a save and a new process, and the last suit bought there.
- `scripts/Test-BardingCatalog.ps1`: the written catalog, both readers against made-up faults, and the installed game's own table classes: a new campaign, one that knew Oleg before, bought out,
  sold back, sold back and visited again after weeks, rows withdrawn and offered again, the mod switched off and on, a suit enchanted by Craft Magic Items, foreign rows and lists, a missing or changed table, failed and repeated registration, and the save for removing the mod.

## Saddler: nobody new at Irlene's place

**Decision: the capital's own smith sells the suits. The saddler of the mod's own is not built.** The mission allows a new seller only if they are proven through a real upgrade of the
capital, and says that a changed flag proves an isolated layout and no more. No save of the main campaign with a kingdom exists for these tests, so that proof cannot be had. This says the
proof is missing, not that such a seller is impossible.

The smith is Verdel (`478862ab88b8ef24385cb386c1644dc2`), with the table `7de959347266092448d8a72089ef9778`. He stands in every scene the game has for the square before and after the
upgrade (`CapitalSquareVillage` `0eed7a8820af0c549a7eee0a6bd1feb9`, `CapitalSquare` `1544f37490679e4459c458199ed47240`), both with the first kingdom scenes and later. His table is
one shared table, so one stock follows him from the village to the town. Hassuf (`e0449cfcf8ad6084ebfc161fb73e9a27`) would be the next choice. The mod never changes over by itself.

Irlene's own scene has a place for her at (12.1, -0.2, 64.6) in both squares, with horses of the square standing close by: the nearest 6.5 m away in the village and 2.5 m in the town. She stands there only once her shop is built.

### How it is tested

- `barding-capital` (native plan): both squares by the game's own test starts, with a suited Horse. Who sells there, whether a player walks up to the smith, where near Irlene's place
  another could stand with her and without her, a walk to the first such spot, and home again. **It shows two separate layouts. It is no played campaign and no upgrade.**
- `scripts/Test-BardingSaddler.ps1`: the rules for a plan that travels, the survey's reader against made-up faults, and that no person, talk, spawner or vendor of the mod's own is in the product.
  A save therefore holds none either, and there is nothing of the kind for the removal to look for.

| Criterion | State |
|---|---|
| BD04B1 | the survey, both squares apart |
| BD04B2 | does not apply: nobody was built. Clicks on the existing seller belong to supply |
| BD04B3 | not proven; it is the reason for the decision |
| BD04B4 | the existing seller, with the absence check |

## Supply: what the capital's smith sells, and when

Verdel sells all fourteen suits from his own table. He has two of each of the five plain suits and one of each +1 suit from the first visit on: those are rows, as Oleg's.
The +2 suits come once Varnhold Vanished (`d17bf30b5c2e33544be4524d3b43c4ff`, third chapter) has begun and the +3 suits once The Twice-Born Warlord
(`d0b158c96db81964f91208edc540cd6b`, fourth chapter) has, one of each. A quest that is over counts as begun.

Those two are **deliveries** (`BardingStock.Deliveries`, `BardingMerchants.Deliver`): a list of goods of the mod's own that is added to his table by the game's own call, just as the game's capital
adds goods to another merchant in the third chapter. The save keeps which deliveries a table has had, sold or not, and that is the only record: no flag and no counter of the mod's own. So
each comes once, a campaign that is already in the fourth chapter gets both with the first visit, and nothing is ever filled up again. The mod looks once a second, only in the capital, and never
in a trade, a load or a save.

Limits, by the game's own way with rows:

- A table saved by a game version that did not yet remember its rows gets no plain and no +1 suits: the game takes such a table as it stands. The deliveries still come.
- The mod taken out and put back: a row that was sold out comes back once (see above), and a delivery comes again, because the save for removing the mod forgets it.
- Without the table or without a quest, that part stays away and the log says so once. The mod never looks for another merchant by itself.

Other shops: no suit is in any random loot of the game, and Oleg and Verdel are the only tables the mod writes to.
Better Vendors 2.0.8 (read, not run with this) adds goods to Verdel's table when a kingdom rank rises: every magic armor of the library that has *no* description. Every suit has one, so it takes
none; a test holds that. A player who names a suit in that mod's own search can still add one by hand.

### How it is tested

- `barding-supply` (native plan): a player clicks on Verdel, asks for his goods in his own talk and trades in his window: the first eight suits, a light, a medium and a heavy one bought, the last of
  a kind, a chapter that begins, a +2 suit, one sold back, the town's square with the same shelf, the fourth chapter, a +3 suit, and home, where it goes on the Horse. The squares are the
  game's own test starts and a chapter begins by the first task of its quest alone. **No played campaign, no real upgrade of the capital.**
- `scripts/Test-BardingSupply.ps1`: that plan's rules and reader, and with the game's own table classes: chapter by chapter, a campaign far on, one that knew Verdel before the mod, a chapter
  that is over, bought out and sold back over loads, a table without a memory, outside the capital, during a trade, the save for removing the mod, a missing table and a missing quest.
