# Cavalier · play sheet for the owner

A draft. The package you need does not exist yet; its name will stand here: **TO FILL IN**.

You play the class yourself and write down what you saw. About two hours in all, but every step stands alone. Steps **M1, M2 and M3** fill gaps that no lab run can
fill. The other steps are for your judgment: is it clear, is it fun, does anything look wrong.

## Before you start

1. Play on a **copy**. Never continue your own campaign with this package, and do not save over an old save.
2. Close the game. Copy the folder `Saved Games` to another place. It is in `AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker` of your user folder. Switch Steam's cloud saves
   off for the game while you test.
3. Keep the package of your present version (0.2.22). Then install the test package in Unity Mod Manager.
4. Write down the mods you have on, and the checksum in "The record" below.

If something goes wrong, stop, do not save, and write down the first thing that differed. A clear "no" is as useful as a "yes".

## M1 · Making a Cavalier (30 minutes)

Start a new game.

1. The class list: the Cavalier is the last entry and has a name, a text and a picture.
2. Make a **halfling**. Choose Cavalier, the Gendarme and the Order of the Paw. Then change the order to Sword, then back to Paw. The skills, the mount and the text of the
   Challenge follow each time.
3. Finish. He has one Riding Dog. Nowhere were you offered a second animal.
4. Make a **human** in another new game, or go back: the Order of the Paw is grey, and the reason is shown.
5. In a campaign that has got that far, hire a mercenary the usual way and make him a Cavalier of the Sword with a Horse.
6. Level the pair up once. On the animal's own level-up screen there is no Cavalier.
7. Look at the action bar, the character sheet and the tooltips. Write down every empty picture, odd word or missing text.

## Step 2 · Mark and charge (20 minutes)

With the Cavalier of the Sword at level 3 or more, mounted, in a fight:

1. Use Challenge on one enemy, then charge that enemy. The combat log names Cavalier's Charge on the first blow.
2. A second blow in the same round, and every blow of the Horse, have no part of it.
3. Do it in turn-based combat twice: once when the rider acts before his mount, once when the mount acts first.
4. Do it once on foot. There is no Cavalier's Charge, and the Sword's mounted bonus is gone.

## Step 3 · A ward, and loading (20 minutes)

With the Cavalier of the Paw at level 2 or more:

1. Give one Danger Ward to a companion, and turn on **Danger Ward Reaction** on that companion's bar.
2. When he fails such a saving throw, the log shows both dice and the ward. It is rolled again once with +4, and that costs him his next swift action.
3. Dismount, mount again, walk into another area. The pair, the bar and the remaining uses are as before.
4. Save under a new name, close the game completely, load. Look again.
5. With the first Cavalier, share a teamwork feat with Tactician. The Gendarme has no such ability; he has more combat feats instead.

## Step 4 · High levels (30 minutes)

This needs a prepared save with two level 20 Cavaliers and one of the Order of the Flame. **It does not exist yet: TO FILL IN.**

1. Charge with each level 20 Cavalier. The base Cavalier's blow does double weapon damage, a critical hit triple, and the target must save or be stunned. The Gendarme's does
   triple, a critical hit four times with one more roll of the weapon's dice, and no stun.
2. With the Flame: mark an enemy, kill it yourself with another enemy within 15 feet, and use the offer on that one. Do it twice more. Each time the damage grows by 2 and your Armor
   Class drops by 2.
3. Kill one more and let the offer pass. Your Armor Class is back to normal.
4. Retrain one of them out of Cavalier. Press Ctrl+Shift+F11: the message must **refuse** and name the other Cavaliers. Do not go further in this step.

## M2 · On the road (15 minutes)

Leave the capital with a mounted Cavalier, travel on the map until you meet an encounter, fight one round, and go back. There is one mount, the two are still a pair, and
the remaining uses are right.

## M3 · A campaign from before (15 minutes)

You need a **copy** of a campaign from version 0.2.22 with a mounted pair and no Cavalier.

1. Load it. Compare the pair, the feats and the action bar with what you remember, or with a screenshot from before.
2. Save under a new name, close the game, load that save. Everything is still the same.
3. Never continue the original with the test package.

## When you are done

1. Close the game. Delete the saves you made, and copy your saved folder back over it.
2. Install your old package again and start the game once. Your own campaign loads.
3. Switch the cloud saves back on.

## The record

For each step: date and time, the package, your mods, real time or turn-based, which save, what you expected, what you saw, and the first difference. A few words are enough, and
pictures of the screen help. What you find clear, dull or fun goes in a separate line; it is not a test result.

For M1, M2 and M3 the developer turns your notes into a small file, without changing what you said, and shows it to you before it counts:

```json
{ "schema": "kmc-cavalier-play-1", "step": "M1", "player": "owner", "dllSha256": "", "packageSha256": "", "mods": [""], "mode": "real time",
  "save": "", "startedAtUtc": "", "expected": "", "seen": "", "result": "PASS or FAIL", "restored": true, "savesBefore": "", "savesAfter": "" }
```

The two checksums show that your own saves came back unharmed. Run the first part before you play and the second after you have copied the folder back. Each prints one
line; they must be equal.

```powershell
$saves = "$env:USERPROFILE\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games"; $list = "$env:USERPROFILE\Documents\kmc-saves"
function Write-SaveList($Name) { Get-ChildItem -LiteralPath $saves -File | Sort-Object Name | ForEach-Object { (Get-FileHash -LiteralPath $_.FullName).Hash + ' ' + $_.Name } | Set-Content "$list-$Name.txt" -Encoding UTF8; (Get-FileHash "$list-$Name.txt").Hash.ToLower() }
Write-SaveList before    # before you play
Write-SaveList after     # after you have put everything back (run the two lines above again first)
```
