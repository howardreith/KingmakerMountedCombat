# Mr. Bard's Kingmaker Mounted Combat 0.3.0

## New class: the Cavalier

You can now choose the Cavalier for a new character, a mercenary, or when you gain a level. It follows the printed Pathfinder rules as closely as Kingmaker allows.

- **A mount from 1st level:** a Horse, or a Riding Dog in the Order of the Paw. It advances with your Cavalier level.
- **If you already have an animal companion**, you keep it and your Cavalier levels advance it, if it is one that can advance with this class (such as a druid's or ranger's). With any other companion you cannot take the first Cavalier level. The Order of the Paw accepts no companion except this mod's Riding Dog. You can ride a companion you keep only if Mounted Combat supports it: a Horse, Riding Dog, Mammoth, Bear or Boar that is larger than you.
- **Challenge (1st level):** a swift action against one foe. You add your Cavalier level to melee damage against it and take -2 to Armor Class against everyone else.
- **Tactician (1st level):** share a teamwork feat with your allies.
- **Stronger mounted charges** at 3rd, 11th and 20th level, and a **Banner** that helps your allies from 5th level.
- **The Gendarme archetype** has more combat feats and a stronger last charge instead of Tactician.

| Order | Its style |
| --- | --- |
| Sword | Better attacks while mounted, and a second kind of challenge at 15th level |
| Lion | Protects and inspires allies. At 15th level you can take a weapon attack meant for someone beside you |
| Cockatrice | Fights alone for glory, and frightens enemies |
| Shroud | Hunts the undead |
| Paw | Halflings only, on a Riding Dog. Protects allies' saving throws and fights giants |
| Flame | Follows one challenge with the next |

The texts in the game give the exact numbers.

**Differences from the printed rules**

- Tactician shares one teamwork feat per use. The banner works by itself and needs no item.
- Kingmaker has no lance. At 20th level the longspear takes its place in the charge.
- The Cavalier's charge abilities count only for the rider's first melee attack against the target of the charge.
- For Mighty Charge, choose trip or bull rush with a toggle before you charge.
- Redirect Attack, Daunting Success and the Danger Ward Reaction are toggles, and all are off at first. They act by themselves while they are on.
- A challenge can be issued before a fight and survives saving and loading.
- With the Favored Class mod you can choose Cavalier as the favored class. There are no race rewards for it yet.

## Mounted Charge, for every rider

- In real time it starts as soon as the rider can act.
- Rider and mount strike together if the mount is ready and can reach the target too. In real time a mount that is still recovering can strike a little later. With a reach weapon the rider may strike alone. Each pays its own action. **The mount charges too:** it gets the charge's +2 to hit and takes its -2 to Armor Class.
- Most orders you give during the charge wait until it is done. If you give several, the last one counts. Stop and Hold no longer end a charge that has started.
- While you aim, you see the range circle and the charge line. The ability has the ordinary Charge icon.
- A pair cannot charge while the rider or the mount is fatigued, exhausted or entangled, or on difficult ground. The ordinary Charge has the same limits. The Order of the Flame's Blaze of Glory (15th level) lifts the one for difficult ground.

## Repairs

- **Shooting from the saddle with Proper Flanking 2:** the penalty after a long ride now reaches the attack roll. Before, the log only said so.
- **Attacks of opportunity when a pair moves:** a foe that stands still no longer gives the rider a free attack because the mount turned or rode off. A foe gets none on a rider whose mount only turned on the spot.

## Known issues

- **Riding in turn-based combat can be refused** with "The mount has no movement available in this paired activation." 0.2.30 has this fault too, and earlier versions probably as well. We saw it with Mounted Combat alone and with Tabletop Expansion, but not with Bag of Tricks installed. Attacks and real-time play are not affected. A repair is being tested for a later version.
- **Another mod can stand in the way of the class.** If it changes the same parts of the game, the Cavalier is not offered, or some of its abilities stop working, while the rest of Mounted Combat continues. Look in the mod's log for details. If you have a Cavalier, go back to the set of mods that worked before you play on or save.
- If the level-up window opens blank and Dice Roller 0.1.6 is installed, turn Dice Roller off.
- Using Challenge outside combat while a save is being written cancels that save. Save again.
- With a gamepad, holding the stick during a mounted charge may still end the charge.
- An enemy with Combat Reflexes can get two attacks of opportunity when a mounted pair rides away: one on the rider and one on the mount.
- **With the Gunslinger mod (Tabletop Expansion):** it recognises Mounted Combat by its exact build. Until it is updated for this one, its automatic escape for a mount held by Black Tentacles stays switched off.
- The limits listed for [0.2.30](RELEASE-NOTES-0.2.30.md#known-limits) still apply.

## What we verified

- **Played:** the owner played Cavalier alpha 5 and was very happy with it. The class has had small repairs since then, and 0.2.30 was merged in.
- **Run in the game:** automatic test plans covered the class, its orders, saving and loading, and mounted charges in real time and in turn-based combat, on different earlier builds. After the merge with 0.2.30, six plans passed on a second PC: Redirect Attack, mounted charges and a charge on a Bear.
- **This exact build** passed two automatic games with 17 mods installed, among them Call of the Wild, Proper Flanking 2 and Favored Class: two new Cavaliers were hired, one gained a level and both were saved; and a pair made its mounted charge in real time. All offline checks passed, one of them after its own version check was corrected ([details](evidence/release-0.3.0/INDEX.md)).

**Not tried in the game:** a campaign from an earlier Cavalier alpha loaded in this version, a level-20 Cavalier raised by playing, and Redirect Attack for an ally on foot in turn-based combat.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.3.0-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.3.0.

**A campaign with a Cavalier needs this mod from then on.** So does one where a character has chosen Cavalier as the favored class, even without a Cavalier level. Such a campaign cannot go back to 0.2.30 or earlier, and the mod cannot be removed from it. To roll back, close the game, restore 0.2.30 and load the save you kept from before the upgrade. The mounted save format remains at schema 4. See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).

## License

Some class texts are based on the Pathfinder rulebook under the Open Game License 1.0a. The ZIP contains it as `OPEN-GAME-LICENSE.txt`. Earlier releases also contain texts of this kind but lack the file.
