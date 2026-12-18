# Cavalier: player notes (draft)

Draft text for the release notes and the mod page. Not published. Version, date and links are left to the release.

## What you get

The Cavalier is a full base class with 20 levels, six orders and one archetype. You can take it for a new main character, for a mercenary,
when an existing character levels up (multiclassing), and when you retrain a character. Animal companions cannot take it.

- **Class numbers.** d10 hit die, full base attack bonus, good Fortitude, 4 + Intelligence skill ranks. Class skills: Athletics, Mobility and
  Persuasion, plus those of the order. All simple and martial weapons, all armor, all shields except tower shields. Any alignment.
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
- Mighty Charge offers trip or bull rush. Choose one with a toggle before you charge, or leave both off.
- Danger Ward (Order of the Paw) rerolls a failed save by itself, but only for characters whose Danger Ward Reaction is turned on.
- Only skills that exist in the game are granted. Order edicts are flavor and are not enforced.

## Mounts

- Every order except the Paw starts with a horse. The Paw starts with a riding dog.
- A character who already has an animal companion keeps it, and cavalier levels advance it. You never get a second one. The Order of the Paw
  accepts only a character without a companion or with the riding dog.
- You can ride the horse (Medium riders, and halfling or gnome riders), the riding dog (halfling and gnome riders) and a mammoth that has
  grown larger than its rider (Medium riders). Any other companion still advances, but you cannot ride it.
- A companion that cavalier levels cannot advance bars the class at 1st level. The level-up screen says so.

## Existing saves

- Saves without a cavalier are not changed. You can add cavalier levels to existing characters.
- **Keep a separate save from before your first cavalier level.** It is your way back: an older version of this mod does not know the class, and
  we make no promise that it can load a save that has a cavalier in it.
- If the mod cannot offer the class safely, for example because another mod uses the same identifiers, the class is missing from the list
  and the mod log says why. Characters who already are cavaliers still load.
- While the mod is switched off in the mod manager, nobody can take cavalier levels, and the class is not listed on the character sheet. It
  returns when you switch the mod on.

## Removing the mod

A save that has a cavalier in it, or anything a cavalier left behind, cannot be opened without the mod.

1. Make a copy of your saves folder.
2. Retrain every character who has cavalier levels, a horse or riding dog of this mod, one of its mounted feats or a divine mount. Let
   running effects end (challenges, wards, shared feats), also on enemies.
3. Outside combat, press Ctrl+Shift+F11 and confirm. The mod checks the campaign, tells you what still needs it, and writes nothing while
   something does. When the campaign is clean it writes and checks a new save named KMC_CLEANUP.
4. Remove the mod only after that check has passed, and load KMC_CLEANUP.

**Going back to an older version** works the same way: load a save from before the first cavalier level. Do not open newer saves with the
older version.
