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
