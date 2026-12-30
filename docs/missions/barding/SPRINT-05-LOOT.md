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

Each saves the price of its like and brings something that cannot be bought; none protects better than what is sold in its chapter. A mount without the training cannot put it on and the
list says why. Sold, they bring 562, 737 and 4,537 gold.

### How it is tested

- `barding-treasures` (native plan): each named suit and its like bought, worn and compared on the Horse; the Horse hidden in each of the two light suits while an enemy looks for it, with the
  game's own question to that enemy; a real Cause Fear and a real Flare; a real Snowball and Acid Splash, and the Snowball under a stronger resistance; the rider under the same spells;
  riding and on foot.
- `scripts/Test-BardingTreasures.ps1`: pictures, that plan's rules and reader, and with the game's own item classes: the gift is there once, on the wearer alone, over a load of the item, on
  another animal, and gone with the suit. The tests before it hold that none is on a merchant's table.
