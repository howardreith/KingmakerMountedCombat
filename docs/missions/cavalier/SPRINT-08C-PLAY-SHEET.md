# Cavalier · play sheet for the owner

**M1, M2 and M3 are pending. Do not start the game for this test or install a test package.**
The [offline rehearsal](SPRINT-08C-OWNER-REHEARSAL.md) used throwaway files and two PowerShell processes.
Kingmaker starts listing saves before its main menu opens. We still need a verified way to keep your saves out of reach from startup.

## Prepare your notes

From the repository root, this prints a blank worksheet. Add `-Step M1`, `-Step M2` or `-Step M3` for just one step.
It reads the observation list and leaves every answer pending. It never opens the game or a save.

```powershell
.\scripts\New-CavalierOwnerWorksheet.ps1
```

| Step | Only you can report | Additional comparison |
| --- | --- | --- |
| M1 | The hire, the animal's class list and the explanation for an occupied pet | Class skills on both sheets |
| M2 | The pair in the encounter, remounting and prepared actions | None |
| M3 | The same older mounted pair on both loads | The rest of the older campaign |

That gives seven observations only a person can make and two comparisons with separate automated routes. All nine worksheet lines stay open for you.

## What is missing

Steps **M1, M2 and M3** fill gaps that no lab run can fill. They need a session in which a person plays the candidate and **cannot reach his own
saves**. A copy of the saves folder is not enough. A renamed copy of a campaign still carries that campaign's identity, and when the autosave
slots are full the game overwrites the oldest autosave with the same identity, also when you only walk into another area. So a copy played in your
own folder can replace your real autosaves.

The existing guarded routes have different limits.

| Existing way | Why it does not do |
| --- | --- |
| `Invoke-KingmakerManualReview.ps1` (scenario `manual-visual-review`) | A person plays and the class is offered, and Mods and saves are restored. But it opens one fixed lab save read-only and forbids saving, loading, combat and changing the area |
| `finalize-f1-creation-ui` | A person uses the creation screens. It is pinned to one build of November, stops before a character is finished, and never offers the class |
| `chunk7-normal-player-control` | Keeps the saves in a root of their own and offers the class. But it drives the game itself and accepts one save that is no longer on this machine |
| The automated Cavalier runs | Keep every save in a root of their own and restore everything. Nobody can play in them: the run gives the orders and ends the game |

A safe session needs all of this, and a trial of it on throwaway saves first:

1. every save of the session in a folder of its own, so that the game cannot list, load or overwrite one of yours, autosaves included;
2. the candidate put in place by the launcher, and your Mods folder, settings and caches put back afterwards and compared;
3. your saves compared before and after, folders as well as files, and a stop before your next ordinary start if anything differs;
4. Steam's cloud state left as it was before, and no synchronization until the comparison is done;
5. a record of the session that the ledger can check: its launch, its evidence and its restoration.

The trial has to show that a full set of autosaves in the session touches none of yours, and that a failed restoration stops everything.

The offline test exercised a full rotation and a cleanup failure on its own files. Live play stays on **HOLD** until the game itself passes
the [isolation and recovery checks](SPRINT-08C-OWNER-REHEARSAL.md#before-human-play) in a disposable environment.

## For the day it exists

You play the class yourself and write down what you saw. Every step stands alone. The session starts with the saves named under "Prepared". **None is qualified for owner play yet.** Each step says
what they must hold; without it the step cannot show what it is for. A clear "no" is as useful as a "yes". If something goes wrong, stop, do not save, and write down the first thing that differed.

For each line under "Must be seen" write what you expected, what you saw, and yes or no. What you find clear, dull or fun goes in a separate line; it is
not a test result. Keep the combat log open, with details on, and take pictures of the screen.

## M1 · Making a Cavalier (30 minutes)

**Prepared:** three saves. (a) A campaign whose party already has the **human Cavalier of the Sword with his Horse**, with a mercenary to be hired and the money for him. (b) A character who already has an
animal companion the Cavalier cannot advance. (c) A pair whose animal has a level open, so that its own level-up screen can be entered; ordinarily an animal may take its levels by itself.

1. Start a new game. Make a **halfling**: Cavalier, Gendarme, Order of the Paw. Change the order to Sword, then back to Paw. Finish.
2. In another new game make a **human** Cavalier of the Order of the Sword with a Horse. Look at the Order of the Paw first.
3. In save (a) hire a mercenary the usual way and make him a halfling Gendarme of the Paw.
4. In save (b) open a level for that character and look at the Cavalier.
5. In save (c) open the level of the animal and look through its classes.

| Must be seen | Name in the record |
| --- | --- |
| Both sheets list Athletics, Mobility and Persuasion as class skills. The Sword adds Knowledge (World) and Lore (Religion), the Paw adds Lore (Nature), and neither adds anything else | the skills of both |
| The hired halfling joins the human in one party, with his own order and his one dog, and nobody has a second animal | the other one hired |
| On the animal's screen the Cavalier cannot be chosen. It may be missing from the list or be there and grey | the animal cannot take the Cavalier |
| The class or the order is refused, and the reason names the companion | the occupied pet explained |

Look also at: the class as the last entry with name, text and picture; the mount, skills and Challenge text following each change of the order; the grey Order of
the Paw with its reason for the human; **the Gendarme's first bonus combat feat**; empty pictures, odd words or missing text on the bar, the sheet and the tooltips.

## Step 2 · Mark and charge (20 minutes)

**Prepared:** a mounted Cavalier of the Sword at level **8** (the order adds the mount's Strength to the charge only from 8th level), with three Challenges a day. He must have **Pounce**, or
something else that lets a charge end in a full attack: only then is there a second blow of the same charge. No way to get that in an ordinary campaign is named yet; without it, write "not
available" for line 2. Two foes at charging distance on open ground, one of them with enough hit points for several blows.

1. Use Challenge on one foe, then charge that foe. The first blow has Cavalier's Charge in the log (no penalty to armor class, a higher attack) and the mount's Strength in its damage.
2. Look at the **second and later blows of that same charge**. They have neither. An ordinary attack in the next round does not show this; it is only a second comparison.
   The Horse's own bite or kick has nothing of the rider's.
3. Do it twice in turn-based combat. Rider and mount share **one** turn and one entry in the turn order; the mount never acts for itself. What differs is who rolled
   higher: at the start of the fight the log shows an initiative roll for each of them. Play once with the rider's roll higher and once with the mount's. If the dice do not
   give you both within four fights, write that down.
4. Dismount, use Challenge and charge on foot. There is no Cavalier's Charge, no mount's Strength, and the Sword's mounted attack bonus is gone.

## Step 3 · A ward, and loading (20 minutes)

**Prepared:** a Cavalier of the Paw of level 2 or more with all three wards unspent, a companion with poor Fortitude and Will saves, and foes that ask him for **both kinds in one turn**, and something that asks him for one in his own turn, such as a stinking cloud. A second
companion who also stands under a ward and makes no save. A base Cavalier with a teamwork feat, and a Gendarme.

1. Give **two** wards, Fortitude and Will. They reach him and every ally near him. Each companion gets a button **Danger Ward Reaction**. It
   goes to his own bar if the game fills bars by itself; if not, select him and find it among his abilities. That the bar stays empty then is no fault. Turn it on for the first one.
2. Let him fail such a save with an immediate action free. The log shows both dice and the ward. The second roll has +4 **competence**, so it adds less if he already has a
   competence bonus on that save. The second die counts even if it is worse.
3. Watch what it costs. An answer takes his immediate action, and the ward that answered is used up. What he pays with depends on whose turn it is:

   | When he fails | He pays with | When he can answer again |
   | --- | --- | --- |
   | In somebody else's turn | the swift action of his **next** turn | after that turn |
   | In his own turn, for example when he walks into a stinking cloud | the swift action of **this** turn | as soon as it is somebody else's turn |
   | In real time | no swift or immediate action for six seconds | after six seconds |

   So two things are right, and both are worth seeing:
   - In **one turn of a foe** let him fail both saves, one after the other. Only the first is answered; the second is not, and that ward stays.
   - Let him fail the first in **his own turn** and the second in the foe's turn after it. Both are answered, also within one round.
4. A save that was already rolled twice, for example under Lion's Call, is not rolled again. That is meant so.
5. A ward lasts one minute, so save at once, outside combat, while the second companion still has his unused one, and note the time it has left. Use a new name, leave the game, load. The pair, the bar and the
   remaining uses are as before, and his ward has the time that was left. Then dismount, mount again and walk into another area. Pair, bar and uses are still the same.
6. With the base Cavalier share a teamwork feat with Tactician. The Gendarme has no such ability and more combat feats instead.

## Step 4 · High levels (30 minutes)

**Prepared:** a base and a Gendarme Cavalier of level 20, each with a longsword and a longspear and the charge's own damage low enough that the foe survives; a foe that is not immune to
critical hits or to stunning. A Flame of level **5** with a swift action each round, **five** weak foes that stand within 15 feet of one another and of him, and a Challenge
left. Charge damage can be read in the log beside the blow; the multiplier stands there.

| Weapon | Base, hit | Base, critical | Gendarme, hit | Gendarme, critical |
| --- | --- | --- | --- | --- |
| Longsword | ×2 | ×3 | ×3 | ×4 and one more roll of the weapon's dice |
| Longspear | ×3 | ×5 | ×4 | ×6 and one more roll of the weapon's dice |

1. Charge with each weapon until you have seen a hit, and a critical if the dice give one. If another mod multiplies the same blow, the charge leaves it alone and the mod log says so.
2. After a **critical** of the base Cavalier the surviving foe makes a Will save: failed, he is stunned, passed, he is staggered, for one to four rounds. After an
   ordinary hit, and after any blow of the Gendarme, there is no such save.
3. With the Flame: use Challenge on the first foe and bring him down **yourself**. Another foe you can see must be within 15 feet of you at that moment and when you use the offer. Use it with your
   next swift action, three times in all.

   | Foe | Damage on the mark | Your armor class |
   | --- | --- | --- |
   | First, the Challenge | +5 | 2 lower against everyone but him |
   | Second | +5 and +2 | 2 lower against him, 4 against others |
   | Third | +5 and +4 | 4 lower against him, 6 against others |
   | Fourth | +5 and +6 | 6 lower against him, 8 against others |

4. When a mark falls, its bonus and its penalty end at once, also while the next offer still stands. When the fourth falls, the **fifth** foe is offered. Let that offer pass: in real time it is gone after six seconds, in turn-based
   combat at the end of your next turn. Nobody is marked by itself.
5. Retrain one of them out of Cavalier. **Outside combat** press Ctrl+Shift+F11 and confirm the question. The message must **refuse** and name the other Cavaliers, and no save
   appears. Do not go further in this step.

   Retraining has its price, also in a test. The character, his experience and his place stay. The layout of his action bar is reset: the game may fill it anew, but not as you had it. What he
   wears goes to the shared inventory. Many running effects end, and some can stay. The Horse or Riding Dog is gone for good. Take off what the animal wears first; it is not known yet what becomes of it. All this is read from the game's code and was not seen in the game.

## M2 · On the road (15 minutes)

**Prepared:** a save on the edge of the world map with a mounted Cavalier, his uses partly spent, and an encounter on the road.

| Must be seen | Name in the record |
| --- | --- |
| In the encounter he rides the same animal, there is only one, and the remaining uses are right | the pair in the encounter |
| He dismounts and mounts again, and both work | dismounted and mounted again |
| His first turn there has all its actions, and what you had chosen before (a toggle, a maneuver for the charge) still stands | the prepared actions |

## M3 · A campaign from before (15 minutes)

**Prepared:** an ordinary copy of a qualified disposable campaign from version 0.2.22 with a mounted pair and no Cavalier, in the session's own folder.
Keep pictures of the pair, feats and action bar from before. The candidate never opens the original. Leave your personal campaign out of the test.

Load it and compare. Save under a new name, leave the game, load that save and compare again.

| Must be seen | Name in the record |
| --- | --- |
| Feats, action bar, uses and levels are as in the pictures, both times | the older campaign as it was |
| Rider and mount are the same pair, mounted as they were, both times | the older pair as it was |

## The record

When a guarded session is available, write the date and time, real time or turn-based, which save, and the lines above. The developer turns your notes into a small file without changing what you said and
shows it to you before it counts. The guard must supply the package, mods, launch, evidence and restoration. The following example is for that future record. The blank worksheet and offline rehearsal cannot count.

```json
{ "schema": "kmc-cavalier-play-2", "step": "M1", "session": "play-20261220-m1", "guardRunId": "", "player": "owner", "dllSha256": "", "packageSha256": "",
  "mods": [""], "mode": "real time", "save": "",
  "observations": [ { "name": "the skills of both", "expected": "", "seen": "", "result": "PASS or FAIL" } ] }
```
