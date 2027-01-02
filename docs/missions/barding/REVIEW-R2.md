# The owner's review R2 of the barding drafts

What the review of 2026-12-31 asked for, what was found, what was changed, and what is still open. The criteria of Sprints 01 to 08 stay as they were; the points CAT1, CAT2, SHOP1, SHOP2, LOOT1, LOOT2 and LOOT3 are kept beside them
in [EVIDENCE.json](EVIDENCE.json) under `review`, each with the games it needs, and decisions on equipment, commerce, loot, visuals and the combined draft. `scripts/runtime/BardingLedger.ps1` refuses a claim that rests only on older games
without a word on why they still count.

Reviewed head: `3fcd4b44`, with main `14d10728` (0.3.10) merged in, history intact. Everything stays a draft.

## Findings, and what was done

"Before" is the build of the reviewed head, "after" this one; both by the same offline cases, which run the game's own assemblies without the game (`scripts/Test-MountedInteractionBehavior.ps1`). The logs are kept in the lab.

| Finding | What it was | What was done | Before | After |
|---|---|---|---|---|
| Custody: the very suit | A suit on its way between bags and animal could be lost, doubled or taken for another's | The transfer names the one item and its lock outlives a failure; nothing is ever made in its place, nothing of anybody else's is taken back | 9 of 14 fail | 14 of 14 pass |
| Armor of another mod | The look that reckons a trained animal's numbers again stopped before the guard was asked, so another author's armor and its second modifier could be counted wrongly | The question whether it is a suit of this mod comes first; a gain, loss or penalty of Call of the Wild counts once | 5 of 5 fail | 5 of 5 pass |
| The list said "no change" | Leather against a chain shirt under Mage Armor changes Mobility, Athletics and Stealth by two while armor class, speed and attack stay | The checks are named in the list and in the question before an exchange; where the effect cannot be reckoned safely the list says so | 8 of 10 fail | 10 of 10 pass |
| A drawing that failed once | One failure to read a model stayed in the shared store, so a second wearer and both wolves went without | A failure belongs to the one figure and is tried again a few times, at longer intervals, and logged once | 5 of 7 fail | 7 of 7 pass |
| The first frames of a ride | The closed back could lie across the rider's legs while the open one was being made | It is taken off in the frame the rider gets on, before it is seen, and nobody else's | 4 of 4 fail | 4 of 4 pass |
| A place passed by | A chest that had once shown a suit kept its identity in the save, so a mere visit tied the campaign to the mod | The chest's memory of a suit goes when the area is left; the campaign's own visit note stays ([Sprint 05](SPRINT-05-LOOT.md)) | no case of its own on the older build | passes |
| A second suit, found while testing this review's own work | The memory of a suit that was taken went at once, its row on the list only with the next place. Where the game takes a part of a place away and brings it back within one visit, the container would have been given a second one | The row goes in the same moment | 2 of 4 fail, on a build of this branch that was never pushed | 4 of 4 pass |
| Unloading the mod | After an unload the lists of loot still held the suits, so another campaign in the same process could be given one | The unload takes this mod's rows out again, and only those; a start that failed leaves none behind | 9 of 9 fail, 5 of them by this; the other 4 ask for places the older build did not have | 9 of 9 pass |
| The evidence | Twelve criteria were called carried by older games without a reason, one by no game at all | The reader refuses both; the ledger was written anew | accepted | refused |
| The test of the removal | `Test-CavalierPublic.ps1`, which the ordinary gate does not run, had been failing since Sprint 05: its made-up campaign had no map objects, no merchants' tables and no places left behind, and the check before the removal now reads them | The made-up campaign has them; the check itself was not loosened. `Test-CavalierCatalog.ps1` had the same gap, and the same cure; the made-up mount of `Test-CavalierIsolatedCreate.ps1` lacked its training for light armor, and has it now | fails | 1439 of 1439 pass |
| The games of the removal | They could not start at all since 0.3.0: the launcher admits only a build whose last commit switches the Cavalier class on, and only while main has it off; main has offered it since that release | If main holds the one switch, on and in its own file, the build must hold exactly the same and nothing else may set it; its branch, its package, the switch inside the packaged file and that it is not on main are asked as before | refused | admitted; nine faulty ones beyond such a main are refused |

### What a second reader found in this review's own work

Codex read commit `3256d0a8` before any game was played with it and called it not ready. "Before" is that build, "after" the repaired one, by the same new cases.

| Finding | What it was | What was done | Before | After |
|---|---|---|---|---|
| A suit from an older draft | One that a review build had laid into a chest, or that a player had put back there, was treated as a find nobody had touched, and could be taken away or passed over | With the old visit note it counts as the player's: it stays where it is, its old place keeps its say, and the new place gives no second | 6 of 31 fail | 31 of 31 pass |
| The player's own suit beside a find | The check before a removal excused everything in that chest along with the untouched find | It excuses the one untouched piece alone | read in the code; the new case cannot put its question to the older check | pass |
| Later suits whose models of the game are missing | A save that already held one could not find it, and a row of an earlier, complete catalog could stay on sale | The suits stay known so that the save loads; they are not offered, and older rows go | 4 of 4 fail | 4 of 4 pass |
| Stock while the mod is switched off | The smith could still be given a new stage | Nothing new is laid out while the mod is off or unloaded; what the campaign has already had is kept | 2 of 22 fail | 22 of 22 pass |
| A cleanup save the game never begins | The world stayed without the finds and the stock until the next save | The request fails at once and everything is put back | read, no case of its own | read, no case of its own |
| Drawings that failed for good | Two kinds of failure were not counted: one was tried 601 times in the case, the other was never reported | They count as failures like the others, with the same few tries and one line in the log | 2 of 9 fail | 9 of 9 pass |
| The test host completed a quest | Travelling by a preset of the game's finished its quests with the game's own call, which can unlock achievements in Steam | The host writes only the state of a quest, and refuses every achievement while a plan is played. Two earlier games on the laptop (52684046769, 52753008707) had finished "Return to Jamandi"; neither that objective nor its quest carries an achievement in the game's data | | |
| Three plans, and four readers | Three new plans would have been refused by the host before their first step; a right answer of the Fort's yard was refused by its reader; the first frames of a ride could have had gaps; a decision could have rested on an older host or on a plan nobody has written | The plans were corrected, and every plan's words are now compared with the host's own list; a look in the middle of a fight is a step of its own that asks no rule; the readers refuse all four | | |

### And what its second reading found

Codex read the repaired commit `ec640cfe`: ready for guarded games, not for the draft. "Before" is that build.

| Finding | What it was | What was done | Before | After |
|---|---|---|---|---|
| A suit put back in the very first draft | The first draft build wrote no visit note, so a suit its player had taken and laid back into the chest passed for an untouched find and was taken away | The game writes on a thing when it came into the party's bags, and nothing on one that never was there. Only the latter is a find nobody touched | 2 of 2 fail | 2 of 2 pass |
| A table opened while the mod was off | Oleg was met, the mod switched on, and then the game gave him something: it wrote down his two starter designs as received, and they never came | No new row goes to a table that is open already. They come with the next load, a delivery at once | 2 of 2 fail | 2 of 2 pass |
| A table opened while a campaign is being loaded | Better Vendors opens the smith's table before any word of a place, when the rows were still those of another campaign or of the menu: with the mod switched off or unloaded, stock could vanish, and what was bought out could come again | The rows of a table are decided in the moment before it is opened, by the memory of the campaign that opens it. That hook stays after an unload, like the two listeners | 3 of 6 fail | 6 of 6 pass |
| A suit left in any other place | The check before a removal looked only into the places that have a find. The window at the edge of a place lets the player leave a suit anywhere; only the scan of the finished save would have said so | It reads the file of every place the game still keeps | fails | passes |
| A missing effect of the game | Without the game's Freedom of Movement the Courier's own enchantment was not there either, and a save that held the Courier could not be read | The enchantment stands, with nothing in it. The case writes the Courier as the game's save does and reads it again | 2 of 2 fail | 2 of 2 pass |
| The test host | A preset that ends a quest the test campaign never began would have stopped four plans; the prototype saddler left her table and her talk in the test campaign, and could have taken a stranger's identity for her own | The quest comes into the book as the game puts it there, not begun; she takes everything of hers away, and nothing else | read in the code | read in the code; the games stand under *Played* |
| Three readers | The Courier's reader did not ask for the gift in the fight, for the same piece, or for whose spell it was; the first frames of a ride could run backwards; READY for one part could rest on an older product | They refuse all of it | accepted | refused |

One of the game's own things that is missing keeps every save that names it from loading, with this mod or without it: the enchantments +4 and +5, and the lasting Freedom of Movement itself, which the save of an animal that *wears* the Courier names as well.
This mod puts nothing in their place. No mod is known that takes them away.

### And its third reading

Codex read `b5375550`: ready for guarded games, not for the draft. "Before" is that build.

| Finding | What it was | What was done | Before | After |
|---|---|---|---|---|
| The Last Outrider twice | The very first draft laid it outside Armag's Tomb and wrote no note. Who had it from there and then came to the Flintrock Grassland first was given a second; a Stagrunner left lying at its former place was taken away from there | Before the new place is made, the mod looks into what the game kept of the former one. If that names the suit, the campaign has had it. What lies at a former place stays there | 4 of 6 fail | 6 of 6 pass |
| A part of the place the party is in | The game writes only the parts of a place it has loaded and takes the file of any other along. A suit left in such a part (the River Ford after the trolls) was not named by the check before a removal; the scan of the finished save would have refused it | The check reads those files too | fails | passes |
| A copy of the mod that cannot start | It took the watch on the merchants' tables from the one that had stayed behind | It takes it only once it has started | fails | passes |
| The prototype saddler | She stayed behind, unseen, in a square the test had left | She goes before the test travels; and a test that could not clear away its own things is refused by its reader, which did not ask before | read in the code | read in the code; `barding-saddler` under *Played* |
| Three readers | Other magic on the Courier in the fight, or a spell under another identity; frames without a time; a part called READY that cites a failed run, a run without its hashes or a plan nobody has written | They refuse all of it. The time a frame took is compared in whole thousandths | accepted | refused |

### And its fourth reading

Codex read `983076fb`: ready for guarded games, not for the draft. "Before" is that build.

| Finding | What it was | What was done | Before | After |
|---|---|---|---|---|
| A suit of the very first draft, and the story is done with its place | The game throws away what it kept of such a place, and with it the only sign that the suit was had. Whoever came back then got a second | Before a named suit is laid anywhere new, the mod looks for one the campaign has already: in the bags, the chest, on anybody, with a merchant, and in what the game kept of every other place | 6 of 6 fail | 6 of 6 pass |
| A second suit laid by the build of the day before, and saved beside it | That container remembered it, so nobody asked for the first one | One that nobody has touched is asked about like a new one, and goes if the campaign has another. One that the party had in hand and put back always stays | 2 of 3 fail | 3 of 3 pass |
| Something of the place that is not seen any more | The game hides a thing of the surroundings that was emptied (the heavy pick at the Fort), saves it with the rest, and the window at the edge of the place can still lay a suit into it. The check before a removal did not see it; the scan of the finished save would have refused it | The check asks everything that is saved with the place and with the party, seen or not | fails | passes |
| Readers and the prototype | A verdict of somebody's own making, a plan without a name, a claim without the game on a bare run; armor that was gone for 2.8 seconds while the two grew; nothing told of whether the Courier's wearer could move; a stranger under the saddler's identity | All refused; the saddler is known by the very object | accepted | refused |

What cannot be told any more: somebody had a suit from the very first draft (`d5fde046a`, a commit of 2026-12-30 that was never released), threw it away, and the story is done with its place. That campaign gets the suit once more.

### And its fifth reading

Codex read `1b544697`: ready for guarded games, not for the draft. "Before" is that build.

| Finding | What it was | What was done | Before | After |
|---|---|---|---|---|
| A suit sold to Bokken | He shares his goods with nobody, and the game saves them with him. The check before a removal did not look there; the scan of the finished save would have refused it | The check names him and says what to do | fails | passes |
| A suit the campaign has, and the mod did not see | One lying on the ground at the very place, with a merchant like Bokken, or made better by Craft Magic Items | All of them count | 4 of 7 fail | 7 of 7 pass |
| A name that is an identity | Craft Magic Items writes the name a player gives a thing into its identity. A thing named with the 32 signs of a suit, left in another place, cost the campaign that suit | Only an identity that stands by itself counts | fails | passes |
| The lists made twice in one visit | After a file that could not be read, the second time forgot that nobody knew | The answer holds for the visit, and is asked again at the next | fails | passes |
| The growth of a small rider's animal | The reader did not ask for the very frame of the change, nor that both bodies and the saddle change in it, and nobody watched the way back | It asks for all of it, and the way back is watched like the way there | accepted | refused |
| The ledger | A criterion could rest on a game that does not ask its question; an honest "unknown" was refused; "read again" could name no commit | Each criterion of the game names its own plans; the other two are put right | accepted | refused |

### And its sixth reading

Codex read `22082a89`: ready for guarded games, not for the draft. "Before" is that build.

| Finding | What it was | What was done | Before | After |
|---|---|---|---|---|
| A suit somebody is still working on | Craft Magic Items saves the piece it began with and the one it is to become with the one who works, also after the first was sold. The check before a removal did not look there; the scan of the finished save would have refused it | The check names the worker and the piece, and says to finish or cancel it. It only reads what the other mod keeps | 3 of 4 fail | 4 of 4 pass |
| Bokken, once the party has left | The box spoke of an old chest only | It speaks of a merchant like him as well | read in the code | read in the code |
| The growth of a small rider's animal | Another pair on the way back, bodies that stay small, a way back in the frames of the way there, a watch that ends too early and a later look without armor were all accepted | All refused. The watch now holds a whole growth | accepted | refused |
| The ledger | Claims without a game could rest on any test, the old places on games alone, and the games of removing the mod could not be named | Each names the test that asks its question; those games count | accepted | refused |

### And its seventh reading

Codex read `3bf898b7`: ready for guarded games, not for the draft. "Before" is that build.

| Finding | What it was | What was done | Before | After |
|---|---|---|---|---|
| What a sold suit leaves with a creature | Call of the Wild's Magical Vestment keeps the armor it was laid on until it ends; an ability that Craft Magic Items put into a suit stays on the action bar, set for automatic use, or held as a touch. The check named none of it; the scan of the finished save refused, without a word on what to do | The check names creature, suit and way out for each. Should anything else ever hold a suit, the refusal after the scan says what to try | 5 of 8 fail; the other three ask for silence | 8 of 8 pass |
| The box could cost a crafter their work | It showed the first thing of each character, so a feat hid the unfinished work, and it recommended a respec, which loses the work and its price | Work stands first and by itself, and is to be finished or cancelled before a respec; a respec is advised only for what goes with one | fails: the work is not shown, and a respec is the advice | passes |
| An old chest with a suit in it | The box spoke only of a suit the player laid there; an older draft may have left one too | It says to take that one and sell it | in the same case | passes |
| Better Vendors | Its own settings keep a kind of item marked as trash, outside the campaign | [README](../../../README.md#before-removing-the-mod) says to take the mark off first. This mod does not touch another mod's settings | not said | said |
| The readers of a growth | Frames between the old and the new size were not asked about, nor whether the frames were those of the step, nor whether anybody saw the armor, and how it lay, during the change | All asked: both bodies on their way and equally far, the step's own frames, three looks or more in the change itself, and the limits of a ride | accepted | refused |
| The ledger | "The mod can be removed", said of the game, could rest on any game | It needs the one that makes the clean save and the one that plays on without the mod | accepted | refused |

### And its eighth reading

Codex read `3b919d32`: ready for guarded games, not for the draft, for the first row. "Before" is that build.

| What | Before | Now | Before the change | After |
|---|---|---|---|---|
| A respec over any other work | The box advised a respec to a character with a feat of this mod and said nothing of a wand they were making with Craft Magic Items: a respec loses every such work with what was paid for it. This could happen without any barding | Whoever still has work of that kind is named first, with the word not to respec or dismiss them before it is finished or cancelled. Such work is no reason against the removal itself | 1 of 4 fails | 4 of 4 pass |
| Two ways out for one creature | The box showed one of them, the log both | Each way out is shown once for each creature. An ability set for automatic use is cleared by a right-click beside the action bar, which is the game's own way | fails | passes |
| A held touch | It was said to go with a rest, which is not sure | The box says to touch somebody with it | read in the game's code | read in the code |
| The growth of two bodies | The reader let them shrink for sixty frames, jump to the new size, or stop short of it, and a last frame be left out | Every frame is held to the game's own rule: of what is missing, twice the time of the frame, at most 0.04 s. Two real changes of size (laptop, run 52989175923) fit it within 0.004 | the reader accepted each (Codex) | each is refused, the two real ones are accepted |
| The looks at the armor in between | Three entries of one look were enough, and a gap was let through; a look without a rider in the saddle was not counted as missed | Each look has a frame of its own, their number fits, none that was due is missing from before the change until both have settled; the test host counts a look without the rider as missed | accepted (Codex) | refused |
| The two games of a removal | They could come from two different cleaned saves | The second names the first, which is part of the same claim and the same build | accepted (Codex) | refused |
| The tiers in a fight | The reader took the sheet's word for the armor class, never asked the check before a removal, and took the animal's name from the question itself | It asks the game's own rule against a blow, a touch and a brilliant weapon, and that check, at every step; the animal is the Horse | accepted (Codex) | refused; 55 steps of the real game of run 53112892000 agree with the check |

### And its ninth reading

Codex read `e5ea1ee7`: ready for guarded games, not for the draft, for the first row. It looked once over the whole change against main and found nothing else that an ordinary campaign could meet. "Before" is that build.

| What | Before | Now | Before the change | After |
|---|---|---|---|---|
| A bonded item made better | Craft Magic Items keeps the better form of a wizard's bonded item in an effect on the wizard. Once the work on it was finished the box advised a respec without a word, and a respec loses it. This needs no barding | The box names the character and the item, and says what a respec or a dismissal would cost. It is no reason against the removal itself | fails | passes |
| Whatever else a mod keeps in an effect | Nothing was said | Every advice to respec ends with the word to keep a save from before it, since a respec takes every effect of that character away | 3 of 3 fail | 3 of 3 pass |
| Two halves of two removals | A removal could count as proven by the first game of one attempt and the second game of another | The second game counts only beside the whole first game whose save it opened | accepted | refused |
| "Another armor" in an earlier test | The test laid nothing at all into the effect, so it could not fail | It lays a real armor of the game's own kind there | passed for nothing | passes |

Two notes stay as they are. At 400 frames a second the camera of the test would run out of room and refuse a sound game; the game asks for 90. And six frames at the end of a camera's record could be cut out by hand without the reader seeing it.

### And its tenth reading

Codex read `ed901477`: ready for guarded games, not for the draft. What the ninth reading had led to said too much in one place and too little in another. "Before" is that build.

| What | Before | Now | Before the change | After |
|---|---|---|---|---|
| A bonded item whose work is not finished | It counted as unfinished work alone: finish it, said the box, and nothing of what a respec after that would cost | The item is named while the work lasts, and that it can be lost even once it is finished. Cancelling gives back what was paid | fails | passes |
| A bonded item of somebody else | Whoever wanted to keep it was told to keep this mod, though only another character had to respec | The box says that the item is safe while its owner stays as they are; to keep this mod is only for an owner who has to respec | fails | passes |
| "Cannot be kept through a respec" | Not always so: one that lay in the bags when its work was finished stays there | "Can be lost" | read in the code | read in the code |
| "Takes every effect away" | The game makes some of them anew; what is gone is what another mod had stored in them | The box says just that | read in the game's code | read in the code |

### And its eleventh reading

Codex read `3fa3302a`: ready for guarded games, not for the draft. "Before" is that build.

| What | Before | Now | Before the change | After |
|---|---|---|---|---|
| Work that only later comes to a bonded item | A ring can become the bonded item while work on it waits, and Craft Magic Items lets the work of a ring that was sold go over to another of its kind, a bonded one too. The box saw neither beforehand | It does not guess. Whoever has unfinished work is told to ask again once it is finished, before anybody is respecced or dismissed | 4 of 4 fail | 4 of 4 pass |
| What cancelling gives back | "What was paid": a scroll used up for the work does not come back | "The money" | read in the code | read in the code |

### And its twelfth reading

Codex read `547e70e1`: ready for guarded games; both findings of the eleventh reading repaired. One sentence of the box, older than that commit, was still untrue: a suit that was sold "has to" be bought back to finish the work on it. Craft Magic Items goes on with a spare of the same kind if the party has one, so buying the first back could cost 75 gold for nothing. It now says "may have to".

### And its thirteenth reading

Of `e27f08a9`: ready for live runs and for the draft. Two things to mend, both in the launcher's reading of the Cavalier's switch: an assignment split over two lines passed unseen, and a git set to print line numbers was read wrongly. `8a7dd89c` reads whole files instead; cases for both are in `Test-CavalierPublic.ps1`.

### And its fourteenth reading

Of `47565fc4`: ready for live runs, not for the draft. The launcher test wrote three git settings where a `GIT_CONFIG` of somebody else could have led them; it now names its own small repository's file. Main could still hold the switch in spellings the launcher did not know; it is now asked to hold the one line or nothing.
The account of the cost game left out the wrong windows, and said too little of the game that failed before it; the walk at the Fort began at the door of the hall and not at the gate; and the Grassland is closed by the story after the battle, which is stricter than we wrote. All of it is corrected where it stands.

### And its fifteenth reading

Of `ad9440dc`: ready for live runs, not for the draft, for the same launcher test: a `GIT_DIR` or `GIT_INDEX_FILE` of somebody else could still lead the small repository's commits elsewhere. It now works without any of them, and without hooks. The launcher compares the files themselves instead of git's way of showing a change, passes over
comments and texts, and knows a static constructor. Three sentences were put right.

### Blood on a saddle

On main, a pad made for a Riding Dog that is wounded at that moment takes the blood along: `RidingDogTackService.TackMaterial` copies the surface of the living dog. It is seen only where the Horse's saddle cannot be read, since otherwise
that saddle's own surface replaces it; and this computer's game shows no blood at all, so no game here can show it. It was there before barding and is left for a repair of its own. Reproduced offline with the released 0.3.10 build.

A library of the game replaced in the running process by one that lacks the models but keeps this mod's suits is left as it is: the game never does that, and the suits would go on working.

## When the mod can be removed

`KMC_CLEANUP` is refused, with the reason in its box and in the log, while the campaign holds anything of this mod: a suit worn, in the bags, in the stash, or laid into a container by the player in any place the game still keeps; the memory of a suit that an older draft build left in a container; a suit that such a build laid there and nobody took, which counts as the player's; the feat; or an area file that cannot be read.
It is also refused while a merchant with goods of his own (Bokken) has a suit that was sold to him: the game saves those goods with him. The box names him; buy it back, and sell it to a merchant like Oleg.
And while something still has to do with a suit that was sold: unfinished work of Craft Magic Items, a spell that was laid on it (Magical Vestment with Call of the Wild), or an ability another mod put into it, on the action bar, set for automatic use, or held as a touch. The box names the creature and the way out.
It becomes possible when the suits are sold to such a merchant, the feat is gone with a respec, and a place with such an old memory was visited once more, and any suit there taken and sold. Not in the way are: what the merchants still offer and what they remember of it, which the clean save leaves out; a named suit that nobody has taken, which
is this mod's own row and goes with it; and the visit notes, which stand in the game's own list of visited places, name nothing of this mod and mean nothing without it. What the game with and without the mod showed stands under *Played*.

## What was added

- **Catalog:** 25 designs for sale: leather plain; studded leather, chain shirt, breastplate and full plate each plain and +1 to +5 ([catalog](CATALOG.md)). If a donor of the game's own for the later part is missing or another than expected, none of
  the later part is offered, the log says so once, and the older suits go on.
- **Shops:** Oleg as before; the capital's smith in five stages, 9, 13, 17, 21 and 25 designs, each delivered once with a receipt of its own ([shops](SPRINT-04-COMMERCE.md)).
- **Saddler:** Mara Venn by the horses, in the test host alone. An ordinary campaign never meets her. What is missing for her stands in [Sprint 04](SPRINT-04-COMMERCE.md).
- **Finds:** The King's Courier, and new places for Stagrunner and The Last Outrider ([places](SPRINT-05-LOOT.md)). Who has one from a former place keeps it and gets no second.

## New games

| Plan | What it asks |
|---|---|
| `barding-tiers-light`, `barding-tiers-heavy` | every tier bought, compared, worn and sold |
| `barding-supply` | the five stages, with the quests' own states |
| `barding-courier` | Freedom of Movement on the animal alone, against the same suit without it |
| `barding-saddler` | the prototype, in both squares |
| `barding-pounce` | a Smilodon in plate pounces in real time and in turns, under a Halfling at their own size and enlarged |
| `barding-reducedboar` | a reduced human on a second animal; with `barding-reduced` and `barding-onmammoth` also every drawn frame from the mounting on |
| `barding-crowded` | the cost of drawing in a fight of twelve enemies |
| `cavalier-removal` and its second part | both merchants stocked, a suit bought, the removal refused, the suit sold, the save cleaned and opened without the mod |

## Played

One game failed by its own plan and stays recorded as failed (laptop, run 53112892000, 3bf898b7, `barding-tiers-light`). The names of the two tier plans were not on the list of plans that run with this mod alone, so the whole mod set was loaded and Call of the Wild uncovered the game's own slot, which the reader rightly did not
take for this mod's list; and as nobody mounted, the trace of events was empty. All thirteen light designs were bought, worn and sold back for the written prices in it, through the game's own slot. The names are on the list now, the plans mount once, and `Test-CrowdedAttackPlans.ps1` asks every barding plan for its mod set.

`barding-sites` (laptop, run 53168307963, 2d54731e) was played to its end, and its reader refused it in four checks. All four were the reader's own: it asked that every find be identified in the bags, which the game decides by a roll of a member with a rank in Knowledge (Arcana); it asked for the word Success at the end of a walk, where the
game says Interrupt when the walk ends more than 0.3 m from its spot (here 0.53 m, beside the goods); and it did not know the ledge at the entry of the Flintrock Grassland, from which only the story takes the party down. The reader is right about these now, and asks in return that the first walk at the Fort, in the harbor and in the Grassland begin at the one entry named for it. It accepts
the same evidence, read with the list of plans of that build. The run stays recorded as failed, and a fresh one is to carry the criteria. What the ledge means for The Last Outrider is in [the places](SPRINT-05-LOOT.md): it can be had on one visit only, and the owner decided on 2 January 2027 that it stays there.

`barding-cost` failed twice, on the laptop (53149457892, 2d54731e) and on DATA (`cav08-plan-barding-cost-03`, 8a7dd89c): both times the plan ran out of its 480 seconds, because it counts frames and those were longer that day. On DATA the fight also missed one limit by a hair, with other work on the PC. Its six standing windows are half as long now and its limits are the same.
So shortened it passed on DATA (`cav08-plan-barding-cost-04`, 7a5d6cd7), also by its first two rounds alone, as another session built on the PC during the third ([the cost](SPRINT-06-PLAYABLE.md)).

`barding-crowded` (laptop, run 53254523147, 5bbb1290) was played to its end, and its reader refused it in two checks. Both were the reader's own: it did not know the arrows of the ten extra archers of this plan, which nobody had played before, and so took their strikes for the two named enemies'. The reader now knows each such arrow by its shot, its hitting
roll and its one deal, and admits no more archers than the plan asks for; the cases are in `Test-BardingCustody.ps1`. It accepts the same evidence; the run stays recorded as failed. What it measured, two suited animals, one of them ridden, against twelve enemies in one game: the middle frame took 37.7 ms with the drawing off and 38.9 ms with it on, the mean frame 43.1 and 43.2 ms, and 24 and 21 frames
took longer than 0.15 s. The long frames come with and without the drawing. It compares the drawing on and off, not this build with one that has none.

**What "restored" means.** Mods, settings and saves are as they were after every game counted here, on both PCs. The game's own caches (its copies of the list of achievements, its logs of use) may be left rewritten, by the launcher's standing rule for them: in one of this review's first 14 games on DATA
(`cav08-public-create-10`), and in 56 of the 100 games kept from OLD LAPTOP that have a record of them, those of the earlier drafts included (four older ones have none).

@PLAYED@

## Two short stops

Twice on the laptop a look at the animals took about 0.18 s (52907636798, 52857005746). The kept results say where: both times as the first plate of a game was made, once within the work itself (181.9 of 182.5 ms) and once outside it (184.5 ms, the work
13.8). The same work took 8 to 17 ms at every other time. That speaks for a stop of the whole game that happened to fall there, such as the clearing of its memory, but it does not prove it. The mod now counts how often the memory was cleared in its
longest look, so the next such stop says so itself. @STOPS@
