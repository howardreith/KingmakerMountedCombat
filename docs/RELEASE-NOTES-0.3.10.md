# Mr. Bard's Kingmaker Mounted Combat 0.3.10

A mount with Pounce now pounces on a Mounted Charge. A grown Smilodon bites once and claws four times at the charged enemy, on turns and in real time.

## Pounce on a Mounted Charge

- **Every mount that has Pounce at that moment uses it by itself.** Nothing needs to be switched on. The game decides which natural weapons strike, so the Leopard bites once and claws twice. A mount that is lent Pounce for a while has it too. There is no list of animals.
- **The rider strikes once, as before.** A rider who has Pounce as well makes their own full attack. Pounce on the rider alone does not help the mount.
- **The price does not change.** The mount pays one Standard action for the whole attack, the rider pays the charge.
- **A mount without Pounce, or a staggered one, still makes one attack.**
- **If the charged enemy falls after the first blow,** or you press Stop, the remaining blows are lost. They do not go to another enemy.
- **If the rider's blow kills the enemy first,** a mount whose action is ready makes one ordinary attack at another enemy in its reach. A mount that is still recovering makes none and pays nothing.
- **The bull rush of Mighty Charge** comes after the last claw.

In real time, a mount that is still waiting for its initiative plays its five blows faster than usual. Their number and price are the same.

## What we verified

- **In the game,** with test plans on builds of this change made before 0.3.9 was merged in: the Smilodon on turns and in real time, the Leopard, the Elk with and without Pounce, the Horse under a rider with Pounce, and thirteen special cases with the Smilodon, among them all of the above. Failed runs are listed too, with their causes ([all runs](CHARGE-INTERACTIONS-SURPRISE.md#mounted-pounce)).
- **Once more on the second PC, on this version's code** (Mounted Combat alone, before the version number changed): the Smilodon on its turn, one bite and four claws, one blow of the rider; and the special cases again, fourteen this time, all passed.
- **Only outside the game:** a blow of the Pounce that an effect turns to another creature.
- See [the checks of this release](evidence/release-0.3.10/INDEX.md).

## Known issues

- The known issues of [0.3.9](RELEASE-NOTES-0.3.9.md#known-issues) still apply. In particular: **once a Cavalier has chosen one of the nine animals that 0.3.7 added, that save does not work in 0.3.6 or earlier.**
- With the Tabletop Rules Expansion, use its version 0.0.221 or later.

## Install and rollback

1. Close Kingmaker and back up your saves. **Keep a save from before the upgrade.**
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.3.10-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.3.10.

The mounted save format remains at schema 4 and is the one of 0.3.9, so you can go back: close the game and put 0.3.9 in place again. Going back further has the limits named in the [0.3.9 notes](RELEASE-NOTES-0.3.9.md#install-and-rollback). See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
