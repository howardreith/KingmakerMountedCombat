# Sprint 05: the finds

Review R2 added a fourth suit and moved two of the first three. Where this document says "before R2", it means the draft builds up to `3fcd4b44`; no release had any of them.

## Treasures: what the four named suits are

Stagrunner, Cartguard, The Last Outrider and The King's Courier are the ordinary Studded Leather +1, Breastplate +1, Full Plate +3 and Chain Shirt +5 with one gift more ([CATALOG.md](CATALOG.md) has identities, numbers, prices
and pictures). Same slot, same wearer rule, same training, removable, no random loot, no shop.

### Why these gifts

- **Stagrunner, +5 Stealth.** The mission asks whether an animal's Stealth is worth anything in play. It is: the game lets each hidden member of the party roll for itself, and an enemy that
  sees it is asked against that one's own Stealth (`UnitStealthController`). An animal in studded leather is often the one that is noticed, and then the fight begins. So the first idea stands. The
  game has one Stealth enchantment for armor, Shadow, with +5; a bonus of the mod's own would have been a new identity in every save for no gain.
- **Cartguard, +4 against fear.** A mount that is frightened runs with its rider. The bonus is a morale bonus, as that of Remove Fear and of a paladin's aura, so it does not add to
  them: it is worth most before those are at hand, which is when it is found. Other saves have nothing of it.
- **The Last Outrider, cold resistance 10.** The game counts the best resistance alone, so it does not add to Resist Energy.
- **The King's Courier, freedom of movement.** The one suit for the end of the game, for the animal that has to get through. The game has no armor with it, but it has the lasting effect, which a few worn things of
  its own use; the mod's enchantment lays exactly that on the animal as long as it wears the suit. What it does is what the game's effect does: no paralysis, no entangling, no slowness, no stagger, no difficult ground,
  no grapple, and no spell or effect that only hinders movement takes hold. The game counts such immunities by their source, so a spell of the same kind beside it neither adds to it nor ends it, and taking the
  suit off ends the suit's part alone. The rider has none of it. It gives no action and no speed, and the rules for mounted movement ask the same questions as before.

### Worth, beside what else there is

| Suit | Found | Then for sale | Who can wear it then |
|---|---|---|---|
| Stagrunner | Stag Lord's Fort, first chapter | Oleg's plain studded leather (+3); +1 only in the capital, for 1,250 | light training: a Cavalier's mount has it from the first level, others by one feat |
| Cartguard | Hodag Lair, second or third chapter | the smith's Breastplate +1, 1,950 | medium training: one feat for a Cavalier's mount, two for others |
| The Last Outrider | the Flintrock Grassland, on the way to the barbarians, fourth chapter | the smith's Full Plate +3, 15,150, which comes in the same chapter | heavy training: two or three feats. A quick animal is better off in studded leather +3 |
| The King's Courier | the harbor of Pitax, during the War of the River Kings | the smith's Chain Shirt +4, 16,550; the +5 for 25,550 only after Irovetti's fall | light training, as Stagrunner |

Each saves the price of its like and brings something that cannot be bought; Cartguard and The Last Outrider protect no better than what the smith sells in
their chapter; Stagrunner has its +1 before the capital offers one, and The King's Courier its +5 before the smith does.
The list of suits and the question before an exchange name the gift that comes and the one that goes ("no AC gain, loses cold resistance 10"), because the numbers of a named suit and its like are the same. A mount without the training cannot put it on and the
list says why. Sold, they bring 562, 737, 4,537 and 9,387 gold.

### How it is tested

- `barding-treasures` (native plan): each named suit and its like bought, worn and compared on the Horse; the Horse hidden in each of the two light suits while an enemy looks for it, with the
  game's own question to that enemy; a real Cause Fear and a real Flare; a real Snowball and Acid Splash, and the Snowball under a stronger resistance; the rider under the same spells;
  riding and on foot.
- `barding-courier` (native plan): The King's Courier and Chain Shirt +5 bought, worn and compared; a real Hold Animal at the Horse in each of the two, both times with a failed save: it takes no hold in the one and holds it in
  the other; a real Hold Person at the rider, who is held; riding, on foot and off again. `scripts/Test-BardingTiers.ps1` holds its rules and reader.
- `scripts/Test-BardingTreasures.ps1`: pictures, that plan's rules and reader, and with the game's own item classes: the gift is there once, on the wearer alone, over a load of the item, on
  another animal, and gone with the suit. The tests before it hold that none is on a merchant's table.

## Sites: where they lie

For players, without giving much away: a hunter's light suit is with the stolen goods in the stronghold of your first great enemy; a carter's suit was left where a beast took the cart; the suit of a rider who never
came back lies beside a wagon on the way to a barbarian king; and the last one waits with the goods of a harbor, in the city of your greatest rival.

Every one lies with something of horses, wagons and roads, in an open container that is there from the first visit on.

| | Stagrunner | Cartguard | The Last Outrider | The King's Courier |
|---|---|---|---|---|
| Area | `StagLordFort` 083fa331576e43047b3159d32c3474e5 | `MonsterLairHodag` b73e04776eac5e7499b1dbfd1690f4cd | `BrevoyBorderlandsOutdoor` 609170613556500419cc6e051db1dc0a, the Flintrock Grassland | `PitaxTown` 87eb9e17e4d796741960c48b0226e124, its part `PitaxTownPort` |
| Container | 8c4b6427-8cbf-489e-89a2-ff7b018cd71b at (7.3, 0, 3.7) | 9dc89475-b413-4bde-8811-651e7fe8e32c at (10.89, 0.74, 0.35) | a623aa52-91d8-4017-9219-da489fc832c3 at (-67, 0.4, -23.8) | 31696a9e-937e-4ef6-bf4f-c9f27de8c424 at (-351.7, 0.7, 16.9) |
| Its list of loot | `Forest_Chest1_244#2` ba2429d0f5b0f7043af90e00ee9d34a1 | `Forest_LootPoor` da9b19f85f722ea41bf67489b01c35ed | `RichHuman_BB_ChestFromCart` 9e0182371c1285c4a92bd82505a52bdb | `PoorHuman_PoorLoot_02` 1b319e91ea2c9a343920fe60291bcb55 |
| Beside it | the loaded wagon in the yard, where the bandits talk of their stolen goods | the broken cart | the broken supply wagon and a body, at the western edge of the battlefield | the covered wagon and the trader's cart, 12 m from Kharne Vereel |
| In it already | 19 gold, a turquoise, a Potion of Shield of Faith, two daggers | four Cure Light Wounds, a Heroism | an Elven Curve Blade +2 (frost), 17 rations | two heavy shields, two scrolls of Resist Sonic, a map, a green quartz, 344 gold |
| Lock | none | none | none | none |
| The way there | through the Fort's gate, as the story opens it | on foot from the entry | only with the story, which takes the party from the ledge at the entry down to the battlefield, whichever plan it chose; see below | on foot from the harbor's entry, `PitaxTownPort_Enter`, which the town's own list of ways offers as "Port" |
| On foot, as played, with enemies and story out of the way | 11 s from the door of the hall (`StagLordFort_StagFortOut`); the Fort's gate is nearer, 14 m away, and was not walked from | 7 s from the entry; also opened from the saddle | 66 s from the edge of the battlefield | 7 s from the harbor's entry |
| How long one can go there | until the party has returned to Jamandi, at the end of the first chapter: then the capital is built on the spot (`Location_Capital`) | at any time, once the lair is found (`Location_HodagsDen`, Perception 40) | on the one visit of the story, see below | at any time, once the city is open (`Location_Pitax_Entrances`) |
| Its scene | always there | always there | the base scene, the same before and after the battle | the mechanics of the harbor, the same in war and in peace |

These are from the game's own scenes. Whether the walk, the window and the sight of it are as they should be is for the native runs to say (see below).

**The Last Outrider has one visit.** The entry of the Flintrock Grassland is a ledge of 568 m² that no path joins to the plain of 14,280 m² below (the scene's own walking map, `BrevoyBorderlandsOutdoor_GraphCache`, and
`barding-sites` on OLD LAPTOP, 53168307963). From there the game's own dialogue takes the party down, to the edge of the battlefield (`BrevoyBorderlandsOutdoor_BattleStart`) or first into the camp; from the battlefield the
way to the wagon is open: 66 seconds on foot over ground that the test had cleared of its enemies and of the zones of the story. How it goes in the middle of the battle was not played. Once the battle is decided (`BattleResolved`), the game closes the Grassland on the map as soon as
the party leaves it (`MarkLocationClosed` in the area's own blueprint), and nobody can come back at all; who leaves before that stands on the ledge at the next visit, until the story takes the party down. The sword and the rations in the same chest are lost in the same way, as everything left in the Fort is when the
capital is built there. So a campaign that is past the battle cannot get this suit, and the rule "there again at the next visit" helps nobody here. Whether that is right for a find, or whether it should lie in a place one can return to, is the owner's to decide.

**A find is not always known at once.** The game identifies a suit for a member with a rank in Knowledge (Arcana) who makes the roll, as with every magic item. Its name and text are shown either way.

Two of them moved in R2. Stagrunner lay in the chest with the Cloak of Resistance behind the boxes at the Fort (`666567493e164a441abe48a38f06957b`, ef1ca02a-1fc3-4a2c-a3c6-b5197e038469), and The Last Outrider in the
locked chest outside Armag's Tomb (`2d63e87d70f79884ab344b2487ff511a`, 904f4210-574a-44b1-8dbf-4e62b13c886f). Those two are **former places**: nothing new is laid there. A campaign that had the suit there, or where it lies
there still, keeps what it has and gets none at the new place; the order of the visits does not matter. Before a suit is laid at a new place, or left lying there untouched, the mod also looks for one the campaign already has: with the party, with a merchant, and in what the game
kept of every other place.

Other containers that were looked at: in the Grassland another box from a cart (`41a4b0ee…`, c67258d5-…, locked, DC 27), which would be the next choice.

Each list is named by exactly one of the game's 1,421 scenes and by no other blueprint, so one row in the list is one suit in one container. `BardingSites` adds that row once
the suits are offered (`BardingOffer`), checks list, name and area first, leaves every other row and every other mod's row alone, and writes nothing twice. A list that is not the one that was
checked gets nothing, and the log says so. No suit is given by a script, no container is filled again, and nothing looks for things by name. Tabletop Expansion, Waking Rune and Last Azlanti use none of these lists.

### What a visit leaves behind

The game remembers for every container it has shown which rows its list had (`LootComponent.LootPersistentData`), and that memory names the suit by its identity. Before R2 it stayed, so a campaign needed this
mod from the first time the party passed such a place, whether anybody opened the chest or not. Now it does not outlast the visit:

| What happened | What the campaign keeps | At the next visit |
|---|---|---|
| nobody touched the suit | nothing: the suit and the memory of it are out of the container before the game writes the place away | the suit is there once, as if the place had not been seen |
| somebody took it | a note that this container had its find, in the game's own list of the places the party has visited (`Player.VisitedAreasData`); it names the container, which is the game's, and nothing of this mod | no second one, also when the story threw the place away and the game made it anew |
| somebody took it and laid it back, there or into any other container | the suit itself, which is the player's | it lies where it was laid |

The note is saved with the campaign, and the game never shortens that list. It means nothing without the mod, and the game does not ask for it.

| The container | What the player finds |
|---|---|
| never seen | the suit beside the rest |
| seen before the mod was there, looted or not | the suit once, by the game's own rule for a new row, the next time the party is there |
| seen, but without the game's memory of it (saves from before the game had one) | nothing: the game adds nothing to such a container, and neither does the mod |

One limit comes from the older draft builds: they wrote the note as soon as the party passed the place. In a campaign of such a build where the suit was left lying and the story threw the place away afterwards, that
note counts and the suit is gone. Giving it out again could make a second one, and nobody can tell the two cases apart afterwards.

The small window in which the game opens these containers has no side for the bags. The window at the edge of an area, which gathers what was left behind, does have one, and by the game's code puts
a thing from the bags into a container (read, not played).

The Fort, the lair and Pitax can be visited as long as the game's own map shows them, the Grassland only until the party leaves it after the battle. A campaign that can no longer get there has no other way to these suits.

### While the mod is switched off

Switched off in the mod manager, the mod lays out nothing new: every list is without its suit, so playing on does not make a campaign need the mod. A suit that lies in a container at that moment stays until the party
leaves, and what is taken is noted also then. Switched on again, the finds come by the rules above.

### Before this mod is removed

The check before the removal looks at the place the party is in and, in the files of the places it left and the game still keeps, for anything that names a suit: one that a player laid into a container, or the memory
that an older draft build left there, which goes away when the party visits the place once more with this build. Each is named with its place. A suit nobody has touched is no reason: it is taken out of the save
that is made for the removal. What cannot be read counts as a reason. The scan of the written save, which sees every other place as well, has the last word.

The same services stay as a guard after the mod was taken out of a running game, until the game is closed: it then takes the untouched suit out of a place that is left, lays out nothing any more, and owns nothing.

### How the sites are tested

- `barding-sites` (native plan): the Fort and the lair seen before the offer and the cart emptied before it; then the offer; then each suit taken out of the game's own loot window after a walk, the one in the cart from the
  saddle; the Grassland passed by once without touching anything and visited again; the former chest at the Fort, which has none; the Fort's chest opened and shut again; the Grassland emptied, thrown away as the story does it, entered
  again and found without a second suit; and at every look that no place left behind names the mod. The areas are entered by the game's own test starts, their enemies are taken out of the game and the zones of their story on the
  ground are switched off first. At the Fort, whose gate only the story opens, in the harbor, which the game joins to the town by a passage of its own, and in the Grassland, below the ledge of its entry, the walk begins at one of
  the game's own entry points on that side, to which the test puts the member who opens the container. The click on the container is handed to the game without the pointer. It proves the containers, not the way there.
- `scripts/Test-BardingSites.ps1`: that plan's rules and reader with made-up faults; with the game's own classes the row added once, beside other mods' rows, nothing on a list that differs, a
  place passed by, taken, made again, the former places in both orders, the mod switched off, unloaded and loaded again, and the removal check over the files of areas that were left.
