# Sprint 05: three finds

## Treasures: what the three named suits are

Stagrunner, Cartguard and The Last Outrider are the ordinary Studded Leather +1, Breastplate +1 and Full Plate +3 with one gift more ([CATALOG.md](CATALOG.md) has identities, numbers, prices
and pictures). Same slot, same wearer rule, same training, removable, no random loot, no shop.

### Why these gifts

- **Stagrunner, +5 Stealth.** The mission asks whether an animal's Stealth is worth anything in play. It is: the game lets each hidden member of the party roll for itself, and an enemy that
  sees it is asked against that one's own Stealth (`UnitStealthController`). An animal in studded leather is often the one that is noticed, and then the fight begins. So the first idea stands. The
  game has one Stealth enchantment for armor, Shadow, with +5; a bonus of the mod's own would have been a new identity in every save for no gain.
- **Cartguard, +4 against fear.** A mount that is frightened runs with its rider. The bonus is a morale bonus, as that of Remove Fear and of a paladin's aura, so it does not add to
  them: it is worth most before those are at hand, which is when it is found. Other saves have nothing of it.
- **The Last Outrider, cold resistance 10.** The game counts the best resistance alone, so it does not add to Resist Energy.

### Worth, beside what else there is

| Suit | Found | Then for sale | Who can wear it then |
|---|---|---|---|
| Stagrunner | Stag Lord's Fort, first chapter | Oleg's plain studded leather (+3); +1 only in the capital, for 1,250 | light training: a Cavalier's mount has it from the first level, others by one feat |
| Cartguard | Hodag Lair, second or third chapter | the smith's Breastplate +1, 1,950 | medium training: one feat for a Cavalier's mount, two for others |
| The Last Outrider | Armag's Tomb, fourth chapter | the smith's Full Plate +3, 15,150, which comes in the same chapter | heavy training: two or three feats. A quick animal is better off in studded leather +3 |

Each saves the price of its like and brings something that cannot be bought; Cartguard and The Last Outrider protect no better than what the smith sells in
their chapter; Stagrunner has its +1 before the capital offers one.
The list of suits and the question before an exchange name the gift that comes and the one that goes ("no AC gain, loses cold resistance 10"), because the numbers of a named suit and its like are the same. A mount without the training cannot put it on and the
list says why. Sold, they bring 562, 737 and 4,537 gold.

### How it is tested

- `barding-treasures` (native plan): each named suit and its like bought, worn and compared on the Horse; the Horse hidden in each of the two light suits while an enemy looks for it, with the
  game's own question to that enemy; a real Cause Fear and a real Flare; a real Snowball and Acid Splash, and the Snowball under a stronger resistance; the rider under the same spells;
  riding and on foot.
- `scripts/Test-BardingTreasures.ps1`: pictures, that plan's rules and reader, and with the game's own item classes: the gift is there once, on the wearer alone, over a load of the item, on
  another animal, and gone with the suit. The tests before it hold that none is on a merchant's table.

## Sites: where they lie

For players, without giving much away: a hunter's light suit is with something else worth stealing in the stronghold of your first great enemy; a carter's suit was left where a beast
took the cart; the last of the three waits outside a barbarian king's grave, behind a lock.

| | Stagrunner | Cartguard | The Last Outrider |
|---|---|---|---|
| Area | `StagLordFort` 083fa331576e43047b3159d32c3474e5 | `MonsterLairHodag` b73e04776eac5e7499b1dbfd1690f4cd | `ArmagsTomb` f0e41714d8f2bc14bb604bc0d4cfe40d (outside) |
| Container | the chest with the Cloak of Resistance +1, ef1ca02a-1fc3-4a2c-a3c6-b5197e038469 at (-23.45, -0.04, 18.63), locked (DC 22), behind a pile of boxes that somebody clears away first (one Athletics check, 18 give or take the game's own variation; whoever fails it clears them all the same, and it costs four hours) | the cart with four Cure Light Wounds and a Heroism, 9dc89475-b413-4bde-8811-651e7fe8e32c at (10.89, 0.74, 0.35) | the locked chest with the 589 gold, 904f4210-574a-44b1-8dbf-4e62b13c886f at (8.31, 0.68, 15.16) |
| Its list of loot | `Forest_BarrikadedChest2#2` 666567493e164a441abe48a38f06957b | `Forest_LootPoor` da9b19f85f722ea41bf67489b01c35ed | `Barbarians_PoorLootLockedRoot` 2d63e87d70f79884ab344b2487ff511a |
| Beside it | Tabletop Expansion's Paper Lantern, two metres off in a chest of its own | its Moonlit Fork, elsewhere in the lair | its Thunder at the Gate, in the next heap |

Each of the three lists is named by exactly one of the game's 1,421 scenes and by no other blueprint, so one row in the list is one suit in one container. `BardingSites` adds that row once
the suits are offered (`BardingOffer`), checks list, name and area first, leaves every other row and every other mod's row alone, and writes nothing twice. A list that is not the one that was
checked gets nothing, and the log says so. No suit is given by a script, no container is filled again, and nothing looks for things by name.

### Campaigns that are already under way

The game remembers for every container it has shown which rows its list had, and compares them when the area is loaded again (`LootComponent.LootPersistentData.UpdateLoot`):

| The container | What the player finds |
|---|---|
| never seen | the suit beside the rest |
| seen before, looted or not | the suit once, by the game's own rule for a new row, the next time the party is there |
| taken, then worn, sold or put into the stash | what the player did; no second one |
| seen, but without the game's memory of it (saves from before the game had one) | nothing: the game adds nothing to such a container, and neither does the mod |
| thrown away by the story and made again | the place's own treasure once more, as the game does it, and the suit only if the campaign never had it there |

The small window in which the game opens these three containers has no side for the bags. The window at the edge of an area, which gathers what was left behind, does have one, and by the game's code puts
a thing from the bags into a container (read, not played). Offline, a suit that is back in its container stays there once, and one laid into a container that was made anew, its own or any other, brings no
second one: what counts is only that this very container got this very suit out of its list.

The Fort, the lair and the outside of the tomb can be visited again as long as the game's own map shows them. A campaign that can no longer get there has no other way to these three suits.

### Before this mod is removed

A container keeps the name of the suit in that memory, also after the suit was taken and sold, for as long as the game keeps the place. A suit that still lies there cannot be loaded without this
mod. A name alone the game may well skip, but that was not tried, so the check before removing the mod counts both. It names each such place, by reading the areas the party left as well: only
those the game still keeps, not the files of a place the story has done with. A suit the party put into a chest somewhere else is found by the scan of the written save.

The story does throw places away: the Fort at the start of the troll chapter, all three later on. Nothing on the map leads back there, but Bag of Tricks can send the party, and the game then
makes the place anew. So the campaign notes that a place had its suit, in the game's own list of the places the party has visited (`Player.VisitedAreasData`): it is saved with the campaign, the game never
shortens it, and the note is a line of text that means nothing without the mod. From then on only the container that remembers the suit keeps its row. A place made anew gets none, whether the mod was
switched on, switched off or not there at all when the game made it. A campaign whose place was thrown away with the suit still in it gets no second chance either; one whose place was thrown away before
the mod came gets the suit once.

While the mod is switched off, only a container that already had its suit keeps the row: the game would otherwise take the suit out and, when the row came back, put a new one in. Every other
container gets nothing, also in a place the party has been to before, so playing on with the mod switched off does not make a campaign need it. The rows are set at the moment of the switch and
again before every place is made; the mod loader gives a mod that is switched off no other turn. Switched on again, the finds come by the rules above.

### How the sites are tested

- `barding-sites` (native plan): the Fort and the lair seen before the offer, the cart emptied before it; then the offer; then each suit taken out of the game's own loot window after a walk, the
  one in the cart from the saddle; the Fort's chest opened and shut again, then emptied; every place seen once more; the tomb thrown away as the story does it, entered again and found without a second suit. The areas are entered by the game's own test starts and their enemies are taken out of the
  game and the zones of their story on the ground are switched off first (at the Fort, whose gate only the story opens, the walk begins at one of the game's own entry points behind it; and the chest there stands behind a pile of boxes, which the member clears first by the game's own Athletics check, as a player does; the game's small scene that takes the boxes away also moves the party, so the ways to the chest before and after are counted from two places, and the run does not prove that nobody could have reached it without clearing them), and the click on the container is handed to the game without the pointer: it proves the containers, not the way there.
- `scripts/Test-BardingSites.ps1`: that plan's rules and reader with made-up faults; with the game's own classes the row added once, beside other mods' rows, nothing on a list that differs, a
  place made again, the mod switched off, and the removal check over the files of areas that were left.
