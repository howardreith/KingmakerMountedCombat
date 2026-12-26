# Sprint 08B · Native runs, batch 1

Branch `codex/kmc-cav-08-scenarios`. Built to `SPRINT-08B-DESIGN.md`. **Nothing here has run in the game yet.** The public switch is not on this branch.

## The runs

| Run | Scenario and run ids | Reads | Writes | In-game assertions |
| --- | --- | --- | --- | ---: |
| **PUB** | `cavalier-public-create`, `cav08-public-create-01` `-02` | nothing | `Auto_1`, `Manual_1_KMC_CAV` | 10 |
| **BASE** | `cavalier-public-base`, `cav08-public-base-01` `-02`, with `-BaseGameOnly` | nothing | the same two | 10 |
| **PUB-COLD** | `cavalier-public-cold`, `cav08-public-cold-01` `-02` | the Manual of a PUB run | nothing | 8 |
| **REM** | `cavalier-removal`, `cav08-removal-01` `-02` | the Manual of a PUB run | `Manual_2_KMC_CLEANUP` | 11 |
| **REM-ABSENT** | `cavalier-removal-absent`, `cav08-removal-absent-01` `-02`, with `-ObserverPackagePath` | the cleanup save of a REM run | nothing (the game counts the load in the save's header) | 15 checks of the observer |
| **PRE** | `cavalier-public-pre`, `cav08-public-pre-01` `-02` | `Auto_1.zks` of `cavalier-create-ac9ecd65-live-1`, pinned | nothing | 6 |

Each needs `-CavalierDisplayPlanSha256` and the absolute `-PackagePath`, a loading run also `-PersistenceSourceRunId` and `-ExpectedPersistenceSourceSha256`. The outer
budget is 840 seconds, the game's own 600; the observer of REM-ABSENT stops itself after 300. Order: PUB, then PUB-COLD and REM, then REM-ABSENT. BASE and PRE stand alone.

## Who may reach the public offer

| Asked by | Condition |
| --- | --- |
| Launcher, before the ledger and again under the lock | `HEAD~1..HEAD` is exactly the one switch line. The branch is `codex/mounted-combat-cavalier-sprint08-<first 8 of HEAD>`. `origin/main` is known, does not contain HEAD and has the switch on nowhere. The DLL in the package sets the switch to true, read from its own code. The producer of a loading run has one completed launch, a passed result and unchanged files, and ran the same candidate |
| Game, first stage | The switch is on and the launcher's transaction is live. Otherwise the run ends before its isolation and world: "this build is not the private candidate" |
| Game, every frame of the offer | Declared scenario and run id, the switch, the run's own isolated save root (both save authorities and the native save path), the launcher's lock and its launch phase. `CavalierPublicOffer`, asked by the composition root |
| Game, every frame from the main menu to the result | The launcher's lock and launch phase and a screen without a message box; once the isolation stands, all of the row above. Asked whether or not the class is offered yet |
| Game, before every change: isolation, new game, load, each step, each save, and inside the menu's callbacks | The same, and the launcher's whole transaction: state file, token and running process. Nothing follows a first failure, also within one step |
| Game, from the offer until the run closes it | The class is still published, by the same publication, and in the native list |
| Observer of REM-ABSENT, every frame and inside the callback that loads | The launcher's lock and launch phase, no message box, no save asked for |

The host never publishes the class itself. The record names the route, and the readers refuse any other.

## How a run ends

A run that has to stop closes the offer and takes the class back in the same frame. It pauses an ordinary world; an open level-up window stays open, because closing it would let
the world under it go on. It gives no further order. Its result comes only when the game is neither loading nor saving: no loading process, no commit to disk, no save worker, no
routine of a save that has not ended, no save that the mod holds back or has admitted, no unclosed write, no pending menu callback, no removal check. The last three are waited for for
150 seconds from the first frame that finds only them, the others without a limit. The launcher's own limit stands behind both. The native plans end through the same wait
(`RuntimeAutomationHost.SaveDrain.cs`).

If an update of the mod failed, the order is fixed: the save settles, the composition root cleans up once, the run gives its result and quits. One state says where that stands
(`Domain/GuardedFailureCleanup.cs`); the declared scenario makes it, so it also holds in the first frame, before there is an offer. From the failure on the whole ordinary update of the mod is
replaced by what ends the save and the cleanup. Ordinary play and every other run have no such state and keep the older handling.

| State | Update failure | Save settles | Cleanup returns | Cleanup throws | Bound reached | Quit requested |
| --- | --- | --- | --- | --- | --- | --- |
| None (no declared scenario) | older handling | - | - | - | - | older handling |
| Not needed | outstanding | not needed | never asked | never asked | no clock | granted |
| Outstanding | outstanding | clock starts, first attempt | succeeded | outstanding, tried again after half a second | failed | refused by the run |
| Succeeded | succeeded | succeeded | never asked | never asked | no clock | granted |
| Failed | failed | failed | never asked | never asked | no clock | granted; the result names it |

The bound is 150 seconds without an outstanding save. What forbids an attempt (an owned save or load, a pair held by its stick movement, a question that fails) uses up the same time. The
record has the state, the number of attempts and the last obstacle (`cleanup`). A quit from outside goes the ordinary way of the session's end and leaves no result. The component tests play every
cell of the state, a quit only as the question whether the run may end. The gate plays runs through the real root, with the failure in the first frame, before and behind the old place of the
cleanup, and in the pairs, with a stand-in for the host's dispatcher and for the stop of the session; a real quit is not played. A native plan ends by its own finish alone, also when a second
update fails while its fixture is still being settled (`Test-CavalierPlan.ps1`).

A setting that cannot be given back fails the run it was changed in.

## Stages, and what each shows

**PUB and BASE.** Menu, isolation, new campaign and first autosave (the stages of `cavalier-isolated-create`). The offer: the class once, last, the native list otherwise. A
human Sword with a Horse: all six orders are read from the choice itself, the Paw refused with its reason and refused again by the native builder. A halfling Gendarme of the
Paw with a Riding Dog: in the complete level the Paw is changed for the Sword and back. The Paw takes level 2 and gets Danger Ward. The main character is unchanged. One Manual.
After saving, the run opens the human Sword's native level-up window. This is a record only here; PUB-COLD is the proof (see below). The stock control is Fighter in that same preview, with exactly the same active mods.
The window must show one Fighter row and one Cavalier row. The run clicks Fighter, takes Cavalier, then chooses Fighter again. It retains the old Cavalier
row across withdrawal, checks that the toggle is still clickable and that Fighter is still selected, then clicks the old row. Fighter must remain selected
through the redraw and Cavalier must disappear. The run cancels the preview. None of these choices creates another character or writes a save.

**The window's rows are reported apart.** The final reader prints `proved` or `not shown: <why>`. A failure there does not fail the run, because two other runs need its campaign,
and it is never counted as shown. If the window itself stays open, the run may end in full-screen mode, but only while that window is
shown with the run's own level of the human in it. Another full-screen window of the game fails the run.

**R5 observation boundary.** In the frozen `cav08-public-create-04` record with 17 active mods, the class list included Cavalier once and both hires and the save succeeded.
The first recorded difference from `cav08-public-base-02` was the transition to Class. The full run had a level controller, no active phase and zero rows
at the 15-second limit (`/True/0`). BASE reached `Class/True/24`. The earlier records cannot identify which initialization step or mod caused the difference.

The new `classRows` record reports the controller, level, actor, phase, setup flags, Unity frame, selection and class IDs on opening, while waiting,
at each input and after redraw. It distinguishes the two level-up selector layers and the two creation layers. Only active rows in the primary level-up
selector count. The run never clicks the Class tab: a window that does not open on its rows is not shown. It uses the native left-click handlers of the
row toggles. It never sets a phase, unlocks a tab or writes a choice. Six advancing Unity frames are required before the first choice and after withdrawal.
The offline probe stands in for the window and frame clock. A guarded PUB-COLD run must supply the actual full-profile observations.

**R6: why the window was blank.** The installed Dice Roller 0.1.6 (another mod) refreshes the game's level-up window when it sees a first-level character being built. PUB builds its hires without
that window. The refresh then fails inside the game's own setup and leaves the window's setup flag set, so every later level-up window of that session is blank. A player builds a first-level character in
the window and does not meet this. Read from both mods' code and the frozen records; no run has isolated it. PUB now records the state of the window before it opens it. PUB-COLD opens the
window last, for a loaded character's next level in a fresh process, as a player has it, and Q01.window rests on that run alone.

A class that another mod adds to the list meanwhile stays there, and the run says `INCONCLUSIVE`. It is no fault of the class, and no proof either.

The same word stands for a party that does not fit: the mounted controls are judged as those of the two Cavaliers, and anybody else with a supported mount of his own (a mammoth, for
one) has them by right. Every run asks the controls' own service who can have them, before it hires or changes anybody, and ends with his name and his mount's. It needs a campaign without one.

Every choice of the class is read twice, in the preview, built, saved, loaded and after the next level: the feature itself, and the entry in which the game files the choice. Tactician
shares only a feat that has this entry. By My Honor is judged by the identity of the alignment and of the save, all nine and all three. The record also holds what the choice offered, and the teamwork feat has to be one of the eleven native ones.

The whole world is read as well: every unit in it, with everything of the mod it is, has, carries or was given, its uses, its choices on file and its action bar, each by identity.
The two Cavaliers and their companions have exactly what the charter gives them, and nobody else has anything. This is read before the save, after each load and level, under the
ward, at the refusal and after the retraining. A native feature may name as its source only what its unit holds, or for a companion what his own rider holds, and the refusal names each of
these sources as often as the world has it. Mounted controls stand only where the mod's policy gives them, at each of these readings: the two to mount with on a rider on foot, the public one, the
dismount and the charge on the mounted one, none on a companion or on anybody else. Each of them has to be there, except right after a load, when the mod may not have given them yet. The reaction of the ward is never switched on here, so its effect may be on nobody.
These runs play with the controls of ordinary play; the helpers that older diagnostic rows select are off.

**PUB-COLD.** New process, the class offered from the main menu on. Both characters, pets, choices, uses, toggles and kept action bar slots as PUB recorded them right before its
save. The human takes level 2 from the public list.

**PRE.** A campaign of an earlier build, saved before any Cavalier, loads with the class offered. The removal check finds nothing in it. The main character has every feature the
older run recorded, and the party is the same.

**REM.** The halfling casts the Will ward: successful, one use, on himself and on the main character, whose bar shows the lent toggle. The human mounts. The ward ends. The removal is
refused for its content and for no other reason. Its lines are exactly what stands in the world, unit by unit and identity by identity, pets and bystanders included. The ward is over
by then, so nobody carries its buff or its toggle; only a slot of an action bar may still show the toggle, and then the refusal names it. No file, nobody dismounted. The manager's own switch during an open level that took the class: it writes its setting, asks, is refused, stays on, and its
setting is on again; the level canceled, nothing holds it. Both are retrained as Fighters. The removal is accepted: one `KMC_CLEANUP`, checked by the product, the bars' memory kept.
The same switch then turns the mod off.

A bar that takes nothing by itself (a setting of the game, or no free slot) does not stop REM. The reader then prints that the kept slot was not shown. A cold run whose save has no
ability of the class on a bar says the same about the slots.

**REM-ABSENT.** The existing observer starts the game with the mod taken out of the staged copy and loads that save: same campaign, the main character and both retrained ones in the
party, both Fighters of level 2 without a companion, the two old companions nowhere, no unit or patch of the mod, ordinary movement. The observer looks for every identity the
removed build registers: the game looked up none of them, answered or not. That list is pinned by its digest in `CavalierPublic.ps1` and compared with the compiled product, with REM,
with the observer's request and with the set the observer really used. A branch that adds identities needs a new pin. It refuses any save before it begins. In the save only the header's count of loads changed.

## What removal costs the player

Retraining is the game's own rebuild. It keeps the character, his experience, his portrait and his place. REM records the following before and after; it judges none of it.

- All 140 action bar slots are emptied. The bar fills itself again only if that setting is on.
- The ability set to repeat by itself (auto-use) is cleared.
- All equipment goes to the shared inventory and has to be put on again. The old choices, feats and skill ranks are gone.
- Running effects end, except the few the game restores after a retraining.
- The old companion is gone for good, with its levels and whatever layout it had. Its equipment is recorded, so the first run shows where it goes.
- The trainer takes his price and a day. REM goes without him, so it does not show either.

## What they do not show

- The creation screen, the hiring dialog and the look of rows and icons. Characters come from the native builder, not from clicks (M1).
- The trainer. Retraining uses `Player.RespecCompanion`, the game's own rebuild, without the trainer's price and the day it takes.
- A removal with a mounted pair on the map or a Cavalier left behind in another area.
- A save with a mounted pair from before the class (M3). PRE has no pair.
- BASE: that the partner mods work alone. Only that the mod needs none of them.

## Offline, and what it hides

`Test-CavalierPublic.ps1` runs the compiled host's own update, frame by frame, from the main menu to the result. Real in it: the host's stages, steps, custody and ending, over real
lock files and save authorities; the class service, class list, removal scan and the memory of the action bars; the manager's own switch with the product's answer to it; the
genuine level-up of the game. Each run is given up by the launcher, and stopped by a message box, at every place it can be in, also while it loads and while a save is still being
written, or held back until running actions end. The readers accept these records and refuse about 1,040 altered ones, each for the reason that is expected of it. The launcher's admission runs on small repositories, DLLs and producers, its reader scripts run whole,
and the observer's guard is asked over real lock files.

The host's own time limit (600 seconds), its constructor and the observer's frames are only read, not played.

Stood in for by name, so **first shown in the game**:

- the isolation itself, the menu, loading, the writing of a save and how long each takes;
- the message box;
- the hire itself, the map, the portrait and statistics of a new character;
- the pets and their own levels, and how long they take;
- uses right after a hire (here always full), time, the minute of the ward;
- the window's rows and their redraw;
- when a bar is filled and when it lets go of a slot;
- casting, mounting, the retraining's replacement of a character, the scan of the cleanup save;
- what the services do when the mod is switched off and on, and the counts of mounted controls and commands;
- the engine's behavior without the mod.

## Evidence of a first failure

The record keeps the step it ended in, the offer's refusal, both class lists, the order ladder, every builder level with refused and avoided options, the level being filled, the three
states of the changed order, the window's phase and number of rows, each wait's last observation (cast, wards, removal summary, writing state) and the files in the root. The
launcher hashes the root after the game has ended, whatever the verdict.

Most likely to fail first: a use that is not full right after a hire or a level; the window's rows; the bar that does not place the lent toggle; a trace left after the retraining, which
then shows by name in `removal.left`; a message of the engine about a member of the save it does not know.

## Size

The DLL has 10,436,608 bytes with the final order stack (`c258a8ca`) merged, about 60 KB of it for these runs. The limit at that revision was 10,485,760 bytes. The owner approved 16 MiB on 21 December 2026. In ordinary play these runs change nothing: what they add to the composition root applies to a guarded run alone.

## OWN, for the plan engine

The plan needs a `save` step under the one-write guard of `cavalier-party-save`, with a leaf of its own, and two cold runs (real time and turn-based) that read it. It has to contain:

- a level 15 Lion and a level 8 Paw, mounted and on foot, out of combat, with one ally who is no Cavalier;
- a Danger Ward on that ally with his toggle on, and one whose toggle is off;
- Lion's Call running, with its remaining time; For the King and one Challenge spent;
- a Tactician share on two allies, cast by the Lion;
- `observe` right before the save: every effect with its source, remaining time and owner, every pool, toggle and kept slot;
- after each load the same `observe`, then another when the last timed effect has ended: no effect, lent toggle or borrowed feat left, no use given back, and the toggle's state remembered by
  the next ward of the same cavalier.

## Private candidate batches

The `offer` batch covers PUB, PUB-COLD, BASE, REM and REM-ABSENT. The `saves` batch covers PRE, own-save and the two cold modes. Only a passed matching producer can be used. The following independent plan batches group the remaining cases for the private build.

| Batch | Plans |
| --- | --- |
| breadth1 | marks-l12, charge-tb, orders-gendarme, lion-share, flame-pair |
| breadth2 | paw-reaction, glory-pair, shroud-l15, paw-l15, cockatrice-l8 |
| orders1 | gendarme-l20, paw-base, supreme-l20, flame-kills, sword-l20 |
| orders2 | mighty-l11, lion-call, lion-shield, cockatrice-l15, paw-turns |
| flame | flame-l5, flame-turns, flame-l15, flame-blaze |

The manifest retains every older run ID and plan hash. Each candidate plan has IDs `cav08-plan-<name>-01` and `-02`. Use the second only after diagnosis and the applicable review and requalification. An entry in this table earns no credit. Record the exact candidate, attempts and gaps separately from the frozen source.
