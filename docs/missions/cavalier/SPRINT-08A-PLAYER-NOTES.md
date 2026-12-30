# Cavalier: player notes (draft)

Draft text for the release notes and the mod page. Not published. Version, date and links are left to the release.

## What you get

The Cavalier is a full base class with 20 levels, six orders and one archetype. You can take it for a new main character, for a mercenary,
when an existing character levels up (multiclassing), and when you retrain a character. Animal companions cannot take it.

- **Class numbers.** d10 hit die, full base attack bonus, good Fortitude, 4 skill ranks per level. As for every class in Kingmaker, half
  your Intelligence bonus is added (rounded up at odd character levels, down at even ones). Class skills: Athletics, Mobility and Persuasion,
  plus those of the order if it has any. All simple and martial weapons, all armor, all shields except tower shields. Any alignment.
- **Mount** at 1st level, advanced by every cavalier level.
- **Challenge** once per day at 1st level, up to seven times per day at 19th. **Demanding Challenge** at 12th.
- **Tactician** at 1st level: a teamwork feat you can share with your allies. It becomes a swift action at 9th.
- **Cavalier's Charge** at 3rd, **Mighty Charge** at 11th, **Supreme Charge** at 20th.
- **Banner** at 5th, **Greater Banner** at 14th.
- A bonus combat feat at 6th, 12th and 18th.

**Orders** (choose one at 1st level; each changes your challenge and grants abilities at 2nd, 8th and 15th): Sword, Lion, Cockatrice, Shroud,
Paw and Flame. Only a halfling can join the Order of the Paw.

**Gendarme** (archetype): eight bonus combat feats and Transfixing Charge instead of the three Tactician features, the three combat feats
and Supreme Charge.

## Adapted for Kingmaker

These differ from the printed rules on purpose:

- You share one teamwork feat per use of Tactician, also at 17th level.
- The banner works by itself, on foot or mounted. You do not have to wave it.
- The game has no lance. At 20th level the longspear takes its place in the charge.
- Charge abilities count for the first melee attack against the charge target only, not for a whole full attack.
- Mighty Charge offers trip or bull rush. Choose one with a toggle before you charge, or leave both off. Rider and mount
  strike together at the end of the charge. The bull rush comes after the mount's blow, so it does not cost the mount its attack.
  If the mount cannot strike together with you, the bull rush comes at once and can cost the mount its attack.
- You can use Challenge before a fight begins. The mark survives saving and loading, in a fight and before one. If you then avoid that foe,
  the mark and its penalty stay until you leave the area or any fight of your party ends.
- Danger Ward (Order of the Paw) rerolls a failed save by itself, but only for characters whose Danger Ward Reaction is turned on.
- Only skills that exist in the game are granted. Order edicts are flavor and are not enforced.

## Mounts

- At 1st level you choose your mount from eleven animals: horse, riding dog, bear, boar, mammoth, dog, wolf, elk, smilodon, leopard or monitor lizard.
  Every order and the Gendarme have the same list. The horse stands first, for the Paw the riding dog.
- Read the animal's description before you choose. Most of them are too small for a Medium rider at first and grow at companion rank 7 (your
  cavalier level, if nothing else advances the animal). The riding dog never carries a Medium rider, the mammoth never a halfling or gnome. In the base game the
  leopard stays too small for a Medium rider even with a growth spell. Call of the Wild makes some animals smaller; the descriptions then say so.
- An animal you cannot ride yet follows you, fights and advances like any animal companion.
- A character who already has an animal companion keeps it, and cavalier levels advance it. You never get a second one. This holds for the Paw too.
- You can ride your companion while it is larger than you and there is a seat for you on it. The horse, bear, boar, dog, wolf, elk, smilodon, leopard and
  monitor lizard have seats for Medium riders and for halflings and gnomes, the mammoth for Medium riders only, the riding dog for halflings and gnomes only.
  Any other companion still advances, but you cannot ride it.
- The Order of the Paw's bonuses go to whatever animal of your own you ride. Canine Ferocity gives your ridden mount +4 on its own trip checks and no new trip attempt, so it only helps an animal that trips with its bite: dog,
  wolf, leopard, monitor lizard and riding dog.
- Older versions of Mounted Combat (0.3.6 and before) do not know the nine new choices. Keep a save from before the update if you may go back.
- A companion that cavalier levels cannot advance bars the class at 1st level. The level-up screen says so.

- Your mount turning or moving off no longer gives its rider a free attack of opportunity on a foe that stood still, and turning on the spot no
  longer gives a foe one on the rider. This holds for every mounted character, not only cavaliers.

## Existing saves

- Saves without a cavalier are not changed. You can add cavalier levels to existing characters.
- **Keep a separate save from before your first cavalier level.** It is your way back: an older version of this mod does not know the class, and
  we make no promise that it can load a save that has a cavalier in it.
- If the class is missing from the list, the mod log says why. There are two cases:
  - **"not offered"**: another mod or a game version changed something the class needs. Characters who already are cavaliers still load; some
    of their abilities may do nothing. If it concerns Tactician, no teamwork feat is shared, also not one that a save still shares.
  - **"not registered"**: for example another mod uses the same identifiers. The class then does not exist in the game, and **a save with a
    cavalier in it does not load**. Do not save over it. Go back to the set of mods it was made with, then load it.
- While the mod is switched off in the mod manager, nobody can begin a cavalier level, and the class is not listed on the character sheet. It
  returns when you switch the mod on. While a level-up is open for a character who has anything of this mod, the mod cannot be switched
  off: complete or cancel the level first.
- The random class bonus of a dungeon run is never drawn for the cavalier.

## Removing the mod

A save that has a cavalier in it, or anything a cavalier left behind, cannot be opened without the mod.

1. Make a copy of your saves folder.
2. Retrain every character who has cavalier levels, a horse or riding dog of this mod, one of its mounted feats or a divine mount. Let
   running effects end (challenges, wards, shared feats), also on enemies.
3. Outside combat, press Ctrl+Shift+F11 and confirm. The mod checks the characters of the campaign and tells you what still needs it, down to
   the action bar slot. It writes nothing while something does. A campaign with one save only (Last Azlanti) cannot be prepared.
4. When the characters are clean it writes a new save named KMC_CLEANUP and reads it through. Something else in the world can still need the
   mod, such as a banner's area. The save then exists, but the message says **Not prepared** or **Preparation unconfirmed**. Do not use it;
   follow the message and prepare again.
5. Remove the mod only after the message says **Prepared** and names that save, and load that save. No other save is safe without the mod.

**Going back to an older version** works the same way: load a save from before the first cavalier level. Do not open newer saves with the
older version.
