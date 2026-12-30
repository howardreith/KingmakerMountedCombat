# Mr. Bard's Kingmaker Mounted Combat 0.3.7

A new Cavalier now chooses his companion from eleven animals, instead of always getting the Horse or the Riding Dog.

## Choosing a companion

- **Eleven animals:** Horse, Riding Dog, Bear, Boar, Mammoth, Dog, Wolf, Elk, Smilodon, Leopard and Monitor Lizard. The choice comes with the first level of Cavalier, in all six orders and for the Gendarme. The Horse stands first in the list; in the Order of the Paw, which stays for halflings only, the Riding Dog does.
- **Choosing and riding are two things.** A mount must be larger than its rider, and most of these animals start small. Every description in the list says from which companion rank a Small and a Medium rider can ride the animal. Until then it follows and fights beside the cavalier.
- **For a human, dwarf, elf or any other Medium rider:** the Horse at once. Bear, Boar, Mammoth, Dog, Wolf, Elk, Smilodon and Monitor Lizard from companion rank 7, when they become Large. The Riding Dog never, and the Leopard not by itself.
- **For a halfling or gnome:** the Horse, Riding Dog, Bear, Boar, Dog, Wolf, Elk, Smilodon and Monitor Lizard at once, the Leopard from rank 4. The Mammoth never.
- **Beside Call of the Wild** some animals grow differently. The Boar and the Dog start Small and become Medium at rank 4, and the Monitor Lizard stays Medium, so a Medium rider can ride these three only while a growth spell lasts. The descriptions follow the game you are playing.
- **You already have a companion?** If Cavalier levels can advance it, you see one row, *Your Current Companion*, and keep the same animal.
- **Existing Cavaliers** keep the mount they have.

## Order of the Paw

The order's bonuses now work with whatever animal of his own the cavalier rides, not only with the Riding Dog. The text of **Canine Ferocity** is clearer: the mount gets +4 on the trip checks it makes itself. The ability gives no new trip attempt, so a mount that never trips, such as a Horse or Bear, gains nothing from the bonus. The bonus feat stays.

## What we verified

- **In the game, on the second PC:**
  - the choice in the level-up window, scrolled through all eleven animals, with the texts of the Dog and the Riding Dog on the screen
  - a newly chosen Bear in turn-based combat: mounting, riding, an attack from the saddle for exactly one standard action, dismounting
  - a Smilodon refused as too small and ridden once it had grown; the Dog and the Riding Dog; the Wolf and the Riding Dog in the Order of the Paw; an Elk saved while ridden and loaded again
  - a Ranger's Wolf kept as the Cavalier's companion, with Mounted Combat alone and beside Call of the Wild and ten other mods
- **Not tried in the game:** Boar, Mammoth, Leopard and Monitor Lizard as a Cavalier's own choice, a Mounted Charge on a newly chosen animal, and the list in the creation of a new character. All of these animals were ridden in the game by other classes.
- **Not run in a game:** the released file itself. The second PC builds its own copy from the same source. With this version it ran the Elk, the Bear and a loot bag used from the saddle; the other games ran on earlier builds of the same work.
- See [each animal, the rules and the limits](CAVALIER-MOUNT-INVENTORY.md), [the companion checks](evidence/cavalier-companions/INDEX.md) and [the checks of this release](evidence/release-0.3.7/INDEX.md).

## Known issues

- **Once you have chosen one of the nine new animals, you cannot go back to 0.3.6 or earlier with that save.** Those versions do not know the choice. This holds for every animal but the Horse and the Riding Dog.
- **After retraining into a class with a companion at its first level**, a Druid for example, Cavalier is barred as the very next level. Close the level-up window and open it again. Nothing is lost.
- After a retraining you may have to put the Mount button on the action bar by hand.
- A rider whom a spell has made larger or smaller cannot mount until it ends.
- Beside Call of the Wild a companion takes its own levels. If yours seems to lag, a level-up is waiting for it.
- If another mod has damaged one of the nine new animals, it is missing from the list and named in the mod's log. The class and the other animals stay.
- The known issues of [0.3.6](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.3.7/docs/RELEASE-NOTES-0.3.6.md#known-issues) still apply. With the Tabletop Rules Expansion, use its version 0.0.221 or later. This version of Mounted Combat was not run together with that one.

## Install and rollback

1. Close Kingmaker and back up your saves. **Keep a save from before the upgrade.**
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.3.7-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.3.7.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.3.6 and load your save from before the upgrade. **A campaign with a Cavalier, or where a character has chosen Cavalier as the favored class, cannot go back further than 0.3.0.** See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
