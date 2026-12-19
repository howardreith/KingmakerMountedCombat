# Sprint 08B · Native runs, batch 1

Branch `codex/kmc-cav-08-scenarios`. Built to `SPRINT-08B-DESIGN.md`. **Nothing here has run in the game yet.** The public switch is not on this branch.

## The runs

| Run | Scenario and run ids | Reads | Writes | In-game assertions |
| --- | --- | --- | --- | ---: |
| **PUB** | `cavalier-public-create`, `cav08-public-create-01` `-02` | nothing | `Auto_1`, `Manual_1_KMC_CAV` | 10 |
| **BASE** | `cavalier-public-base`, `cav08-public-base-01` `-02`, with `-BaseGameOnly` | nothing | the same two | 10 |
| **PUB-COLD** | `cavalier-public-cold`, `cav08-public-cold-01` `-02` | the Manual of a PUB run | nothing | 8 |
| **REM** | `cavalier-removal`, `cav08-removal-01` `-02` | the Manual of a PUB run | `Manual_2_KMC_CLEANUP` | 11 |
| **REM-ABSENT** | `cavalier-removal-absent`, `cav08-removal-absent-01` `-02`, with `-ObserverPackagePath` | the cleanup save of a REM run | nothing (the game counts the load in the save's header) | 12 checks of the observer |
| **PRE** | `cavalier-public-pre`, `cav08-public-pre-01` `-02` | `Auto_1.zks` of `cavalier-create-ac9ecd65-live-1`, pinned | nothing | 6 |

Each needs `-CavalierDisplayPlanSha256` and the absolute `-PackagePath`, a loading run also `-PersistenceSourceRunId` and `-ExpectedPersistenceSourceSha256`. The outer
budget is 840 seconds, the game's own 600. Order: PUB, then PUB-COLD and REM, then REM-ABSENT. BASE and PRE stand alone.

## Who may reach the public offer

| Asked by | Condition |
| --- | --- |
| Launcher, before the ledger and again under the lock | `HEAD~1..HEAD` is exactly the one switch line. The branch is `codex/mounted-combat-cavalier-sprint08-<first 8 of HEAD>`. `origin/main` is known, does not contain HEAD and has the switch on nowhere. The DLL in the package sets the switch to true, read from its own code. The producer of a loading run has one completed launch, a passed result and unchanged files, and ran the same candidate |
| Game, first stage | The switch is on and the launcher's transaction is live. Otherwise the run ends before its isolation and world: "this build is not the private candidate" |
| Game, every frame of the offer | Declared scenario and run id, the switch, the run's own isolated save root (both save authorities and the native save path), the launcher's lock and its launch phase. `CavalierPublicOffer`, asked by the composition root |
| Game, before every step, so after every wait | The same again. The first condition lost ends the run, closes any open level and takes the class back |

The host never publishes the class itself. The record names the route, and the readers refuse any other.

## Stages, and what each shows

**PUB and BASE.** Menu, isolation, new campaign and first autosave (the stages of `cavalier-isolated-create`). The offer: the class once, last, the native list otherwise. A
human Sword with a Horse: all six orders are read from the choice itself, the Paw refused with its reason and refused again by the native builder. A halfling Gendarme of the
Paw with a Riding Dog: in the complete level the Paw is changed for the Sword and back. The Paw takes level 2 and gets Danger Ward. The main character is unchanged. One Manual.
Then, after the save, the native level-up window: the class row is there and can be taken, the Fighter row too; the offer ends, a click on the old Cavalier row changes
nothing, the redrawn window has no such row.

**The window's rows are reported apart.** The final reader prints `proved` or `not shown: <why>`. A failure there does not fail the run, because two other runs need its campaign,
and it is never counted as shown.

**PUB-COLD.** New process, the class offered from the main menu on. Both characters, pets, choices, uses, toggles and kept action bar slots as PUB recorded them right before its
save. The human takes level 2 from the public list.

**PRE.** A campaign of an earlier build, saved before any Cavalier, loads with the class offered. The removal check finds nothing in it.

**REM.** A Danger Ward on the main character; his bar shows the lent toggle. The human mounts. The ward ends. The removal is refused: both Cavaliers, both companions, and the
toggle's slot exactly when the bar still holds it. No file, nobody dismounted. An open level that took the class refuses the switch-off, and the manager's setting stays on; canceled,
it holds nothing. Both are retrained as Fighters. The removal is accepted: one `KMC_CLEANUP`, checked by the product, the bars' memory as before. The mod is switched off.

**REM-ABSENT.** The existing observer starts the game with the mod taken out of the staged copy and loads that save: same campaign, the main character and both retrained ones in the
party, no unit, patch or complaint of the mod, ordinary movement, and no member of the save changed but its header.

## What they do not show

- The creation screen, the hiring dialog and the look of rows and icons. Characters come from the native builder, not from clicks (M1).
- The trainer. Retraining uses `Player.RespecCompanion`, the game's own rebuild, without the trainer's price and the day it takes.
- A removal with a mounted pair on the map or a Cavalier left behind in another area.
- A save with a mounted pair from before the class (M3). PRE has no pair.
- BASE: that the partner mods work alone. Only that the mod needs none of them.

## Offline, and what it hides

`Test-CavalierPublic.ps1` plays every stage on the compiled product: its own gate over real lock files and save authorities, its class service, its class list, its action bar and
removal scan, and the genuine level-up of the game. Each run is also given up by the launcher at every one of its steps. The readers accept these records and refuse more than 120
altered ones. The launcher's admission runs on small repositories, DLLs and producers, and its reader scripts run whole.

Stood in for by name, so **first shown in the game**:

- the hire itself, the map, the portrait and statistics of a new character;
- the pets and their own levels, and how long they take;
- uses right after a hire (here always full), time, the minute of the ward;
- the window's rows and their redraw;
- when a bar is filled and when it lets go of a slot;
- casting, mounting, the retraining's replacement of a character, the save and its scan;
- the engine's behavior without the mod.

## Evidence of a first failure

The record keeps the step it ended in, the offer's refusal, both class lists, the order ladder, every builder level with refused and avoided options, the level being filled, the three
states of the changed order, the window's phase and number of rows, each wait's last observation (cast, wards, removal summary, writing state) and the files in the root. The
launcher hashes the root after the game has ended, whatever the verdict.

Most likely to fail first: a use that is not full right after a hire or a level; the window's rows; the bar that does not place the lent toggle; a trace left after the retraining, which
then shows by name in `removal.left`; a message of the engine about a member of the save it does not know.

## Size

The DLL grows by about 38 KB, to 10,409,984 bytes with the final order stack (`c258a8ca`) merged. The limit is 10,485,760. Without the diagnostics of these runs nothing in ordinary play changes but the one condition in the composition root.

## OWN, for the plan engine

The plan needs a `save` step under the one-write guard of `cavalier-party-save`, with a leaf of its own, and two cold runs (real time and turn-based) that read it. It has to contain:

- a level 15 Lion and a level 8 Paw, mounted and on foot, out of combat, with one ally who is no Cavalier;
- a Danger Ward on that ally with his toggle on, and one whose toggle is off;
- Lion's Call running, with its remaining time; For the King and one Challenge spent;
- a Tactician share on two allies, cast by the Lion;
- `observe` right before the save: every effect with its source, remaining time and owner, every pool, toggle and kept slot;
- after each load the same `observe`, then another when the last timed effect has ended: no effect, lent toggle or borrowed feat left, no use given back, and the toggle's state remembered by
  the next ward of the same cavalier.
