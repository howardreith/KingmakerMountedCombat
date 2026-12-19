# Cavalier · play sheet for the owner

**Do not play any of this yet, and do not install a test package in your game.** Your installed game holds your real playthrough, and there is
no safe way to keep a test away from it today. What is missing stands in the next section. The steps below are written for the day it exists.

## What is missing

Steps **M1, M2 and M3** fill gaps that no lab run can fill. They need a session in which a person plays the candidate and **cannot reach his own
saves**. A copy of the saves folder is not enough. A renamed copy of a campaign still carries that campaign's identity, and when the autosave
slots are full the game overwrites the oldest autosave with the same identity, also when you only walk into another area. So a copy played in your
own folder can replace your real autosaves.

The repository has four guarded ways to start the game. None of them gives such a session:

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

**Your decision:** whether this tool is to be built. Until then M1 to M3 stay open, the recommendation stays HOLD, and the ledger refuses any record of a
step played outside such a session.

## For the day it exists

You play the class yourself and write down what you saw. Every step stands alone. The session starts with the saves named under "Prepared"; they do not exist
yet either. A clear "no" is as useful as a "yes". If something goes wrong, stop, do not save, and write down the first thing that differed.

For each line under "Must be seen" write what you expected, what you saw, and yes or no. What you find clear, dull or fun goes in a separate line; it is
not a test result. Keep the combat log open, with details on, and take pictures of the screen.

## M1 · Making a Cavalier (30 minutes)

**Prepared:** a save in which a mercenary can be hired, and one with a character who already has an animal companion the Cavalier cannot advance.

1. Start a new game. Make a **halfling**: Cavalier, Gendarme, Order of the Paw. Change the order to Sword, then back to Paw. Finish.
2. In another new game make a **human** Cavalier of the Order of the Sword with a Horse. Look at the Order of the Paw first.
3. In the prepared campaign hire a mercenary the usual way and make him the other one of the two.
4. Level a pair up once, the animal as well.
5. With the character who has the unsuitable companion, open a level and look at the Cavalier.

| Must be seen | Name in the record |
| --- | --- |
| Both sheets list Athletics, Mobility and Persuasion as class skills. The Orders of the Paw and the Sword add what their text says, and nothing else | the skills of both |
| The hired one joins the party with his animal and his own order, and nobody has a second animal | the other one hired |
| The animal's own level-up screen does not list the Cavalier | the level-up screen of the animal |
| The class or the order is refused, and the reason names the companion | the occupied pet explained |

Look also at: the class as the last entry with name, text and picture; the mount, skills and Challenge text following each change of the order; the grey Order of
the Paw with its reason for the human; **the Gendarme's first bonus combat feat**; empty pictures, odd words or missing text on the bar, the sheet and the tooltips.

## Step 2 · Mark and charge (20 minutes)

**Prepared:** a mounted Cavalier of the Sword at level **8**, because the order adds the mount's Strength to the charge only from 8th level; at that level he has three
Challenges a day. Two foes at charging distance on open ground, one of them with enough hit points for a second blow. The same rider with a light mount of his own for
the part on foot.

1. Use Challenge on one foe, then charge that foe. Compare the first blow in the log with a blow from an ordinary attack of the next round. The charge has Cavalier's Charge
   (no penalty to armor class, a higher attack) and the mount's Strength in its damage. The later blow has neither.
2. In the same fight let the Horse bite or kick. Its blow has nothing of the rider's.
3. Do it twice in turn-based combat. Rider and mount share **one** turn and one entry in the turn order; the mount never acts for itself. What differs is who rolled
   higher: at the start of the fight the log shows an initiative roll for each of them. Play once with the rider's roll higher and once with the mount's. If the dice do not
   give you both within four fights, write that down.
4. Dismount, use Challenge and charge on foot. There is no Cavalier's Charge, no mount's Strength, and the Sword's mounted attack bonus is gone.

## Step 3 · A ward, and loading (20 minutes)

**Prepared:** a Cavalier of the Paw of level 2 or more, a companion with a poor Fortitude save, and a foe or trap that asks for one again and again. A second, base Cavalier with
a teamwork feat, and a Gendarme.

1. Give one Danger Ward (Fortitude) to the companion. A button **Danger Ward Reaction** appears on the companion's own bar. Turn it on.
2. Let him fail such a save with an immediate action free. The log shows both dice and the ward. The second roll has +4 **competence**, so it adds less if he already has a
   competence bonus on that save. The second die counts even if it is worse.
3. Watch what it costs. On another's turn: the swift action of his next turn. On his own turn: this turn's swift action. In real time: no swift or immediate action for six
   seconds. A second failed save before that is paid is not answered.
4. A save that was already rolled twice, for example under Lion's Call, is not rolled again. That is meant so.
5. Dismount, mount again, walk into another area. Save under a new name, leave the game, load. The pair, the bar and the remaining uses are as before; a ward keeps the time it had.
6. With the base Cavalier share a teamwork feat with Tactician. The Gendarme has no such ability and more combat feats instead.

## Step 4 · High levels (30 minutes)

**Prepared:** a base and a Gendarme Cavalier of level 20, each with a longsword and a longspear and the charge's own damage low enough that the foe survives; a foe that is not immune to
critical hits or to stunning. A Flame of level **5** with a swift action each round, four weak foes that stand within 15 feet of one another and of him, and a Challenge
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

4. When a mark falls, its bonus and its penalty end at once, also while the next offer still stands. Let one offer pass: in real time it is gone after six seconds, in turn-based
   combat at the end of your next turn. Nobody is marked by itself.
5. Retrain one of them out of Cavalier. **Outside combat** press Ctrl+Shift+F11 and confirm the question. The message must **refuse** and name the other Cavaliers, and no save
   appears. Do not go further in this step.

## M2 · On the road (15 minutes)

**Prepared:** a save on the edge of the world map with a mounted Cavalier, his uses partly spent, and an encounter on the road.

| Must be seen | Name in the record |
| --- | --- |
| In the encounter he rides the same animal, there is only one, and the remaining uses are right | the pair in the encounter |
| He dismounts and mounts again, and both work | dismounted and mounted again |
| His first turn there has all its actions, and what you had chosen before (a toggle, a maneuver for the charge) still stands | the prepared actions |

## M3 · A campaign from before (15 minutes)

**Prepared:** a **copy** of a campaign from version 0.2.22 with a mounted pair and no Cavalier, put into the session's own folder. Pictures of the pair, the feats and the action bar from
before. The original is never opened with the candidate.

Load it and compare. Save under a new name, leave the game, load that save and compare again.

| Must be seen | Name in the record |
| --- | --- |
| Pair, feats, action bar, uses and the mount's level are as in the pictures, both times | the older campaign as it was |

## The record

Write for each step: date and time, real time or turn-based, which save, and the lines above. The developer turns your notes into a small file without changing what you said, and
shows it to you before it counts. The session adds the rest by itself: package, mods, launch, evidence and restoration.

```json
{ "schema": "kmc-cavalier-play-2", "step": "M1", "session": "play-20261220-m1", "guardRunId": "", "player": "owner", "dllSha256": "", "packageSha256": "",
  "mods": [""], "mode": "real time", "save": "",
  "observations": [ { "name": "the skills of both", "expected": "", "seen": "", "result": "PASS or FAIL" } ] }
```
