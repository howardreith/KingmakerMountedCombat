# Mr. Bard's Kingmaker Mounted Combat 0.3.6

Doors, chests, traps and everything else you click from the saddle now follow one set of rules. Nothing new to learn, and no change to your saves.

## Using things from the saddle

Until now the mod had a separate solution for doors, for traps, for skill checks and so on, and each went wrong in its own way. They are now one: the game's own order decides range, line of sight, cost and result, as on foot, and the mod only lets the mount do the walking. This covers doors, chests, loot, corpses, traps, skill checks, people, buttons and abilities.

- **A new order replaces the old one.** Walk off, attack, press Stop or Hold, or take the stick, and the pair no longer goes on to the trap, or uses an ability it was still riding to. Before, it could do so after your walk.
- **Hold and Stop** also work while only the mount is selected.
- **Gamepad:** an order given during a walk turns the pair at once, as a mouse click does. Before, it waited until the walk was over.
- **Turn-based, sending only the mount elsewhere** (a right click on the local map) calls off what it was carrying the rider to. Before, only a door ended that way, and the mount came back for a chest or a trap.
- **Turn-based, a walk refused because the mount was busy** no longer stays behind and holds up the pair until the turn ends.
- **Doors that move while the mount is busy** no longer leave the pair standing in their way.
- **An order given in another unit's turn** is refused with a message for every kind of object, not only for doors.

## The message when the mount has no movement left

In turn-based combat, an order to ride after the mount's last step could end with "Mounted ground movement ended: Interrupt." It now gets the proper answer: "The mount has no movement available in this paired activation." This was the first known issue of 0.3.5, and nobody lost anything by it.

## What we verified

- **Without the game's window, in the game's own code:** more than 800 scenarios, most of them also played on foot as the measure. Release 0.3.3 fails 87 of those that its mounts can play.
- **In the game, on the second PC:** a loot bag, on foot and from the saddle, from out of reach and in reach, during a ride, called off by a ride, by Hold and by Stop, and clicked during a Mounted Charge. Riding in turns, and an attack from the saddle right after a scene restarts a fight, passed again.
- **The message about the last step** depends on a rounding error that a game cannot be made to show. The case is proven without the game; in a game on the second PC the ordinary refusal came as it should.
- **Not tried in the game:** doors, chests, traps, skill checks, people and corpses from the saddle, and any object with the six mounts of 0.3.4. Their scenarios pass, but nobody has played them.
- **Not run in a game:** the released file itself. The second PC builds its own copy from the same source.
- See [design, tests and limits](MOUNTED-INTERACTIONS.md) and [the checks of this release](evidence/release-0.3.6/INDEX.md).

## Known issues

- **Please watch doors, chests and traps** after this update, since they were not played. If one goes wrong, tell us the object, what was selected, real time or turn-based and your last two orders, and send the game's log.
- An object clicked during a Mounted Charge waits until the charge and the mount's strike are over. Then the mount goes back to it and the rider uses it once.
- An ability ordered during a walk waits until the walk is over. One that is already in reach is used while riding.
- Not tried at all: a Mounted Charge ordered while the pair is on the way to an object, and Stop or Hold after clicking an object during a charge.
- **Rare:** if a Mounted Charge is still being finished when a scene ends the fight and the next one begins, that rider may still have to dismount to attack in the new fight.
- Except for the message repaired above, the known issues of [0.3.5](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.3.6/docs/RELEASE-NOTES-0.3.5.md#known-issues) and [0.3.4](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.3.6/docs/RELEASE-NOTES-0.3.4.md#known-issues) still apply. With the Tabletop Rules Expansion, use its version 0.0.221 or later. This version of Mounted Combat was not run together with it.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.3.6-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.3.6.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.3.5 and load your save from before the upgrade. **A campaign with a Cavalier, or where a character has chosen Cavalier as the favored class, cannot go back further than 0.3.0.** See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
