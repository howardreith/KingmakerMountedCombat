# First World fog: mounted riders and the in-place area reload (2026-12-25)

**Status: 0.2.28 repaired only half of this. The owner played it on 25 December and the rider still came off and mounted again.** The
second half is [below](#the-second-half-the-scene-places-the-party): from #141, released in 0.2.29 by owner order, not run in the game.
The first half is from #136, released in 0.2.28 by owner order.
Branch `codex/kmc-first-world-reload`, from main `cbe93ba5` (0.2.27).

## Report

In the First World (area `3db9ff1b0e4bc574b9c0aff2b927214e`) every walk through the fog into the other version of the map
dismounted the rider, who was not remounted. The owner's log (`output_log(3).txt`, 12,094,621 bytes, SHA-256
`32fedd42...857e3c`, kept local) shows it twice, at lines 82243-82260 and 82464-82476: the pair is preserved at the start of the
cutscene, then `PASS: state=Unmounted, trigger=AreaUnloading`, with `OnAreaBeginUnloading` and `OnAreaDidLoad` both in Cutscene
mode. The player mounted again by hand after each (82416, 82523). No exception was logged between the first pass and the second mount.

## Cause

Installed assembly, SHA-256 `3b6450ff...5afb`, MVID `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`:

- `ISceneHandler.OnAreaBeginUnloading` (`060074E2`) has two raisers: `Game.HandleAreaBeginUnloading` (`06000CC7`: full load, loaded
  save, main menu) and `Game.ReloadAreaMechanic(bool)` (`06000CD4`).
- The only caller of `06000CD4` is the `ReloadMechanic` action (`RunAction`, `06008EB3`). It raises the event at once, then queues the
  loading process `SceneLoader.ReloadAreaMechanicsCoroutine` (`0600808B`, `<ReloadAreaMechanicsCoroutine>d__25`). The callback raises
  `OnAreaDidLoad`.
- It never reaches `LoadArea` (`06000CD5`), `Game.Teleport` (`06000CCB`) or `OnAreaLoaded` (`06000CD7`), and it changes no game mode.
- It exchanges the area's dynamic scenes and the UI scene. The party is in the cross-scene state: it is not moved and keeps its views.
- `Game.Tick` does not tick a game mode while the loading process runs.

KMC therefore had no transfer for this unload, took it for the loss of the world, and dismounted the pair for good. That
`ReloadMechanic` is the action in this map's cutscene is concluded by elimination (the log names no cutscene action): it is the only
way to raise the event without a full load, and none of a full load's lines are present.

## Change

The pair stays attached through the reload. An earlier version of this branch (`38dcc1ba`) suspended the pair and seated it again
afterwards; the owner's review of 25 December asked why it detaches at all, and nothing native requires it:

- The party is not moved and keeps its views. The coroutine (`0600BF68`) replaces neither native root (`DynamicRoot`,
  `CrossSceneRoot`), and the only dynamic views it destroys belong to no game state. The rider's anchor is a child of the mount's view.
- `UnitEntityView.OnAreaBeginUnloading` destroys only the view of a finally dead unit outside the player's faction.
  `AddPet.OnAreaDidLoad` re-reads the existing pet.
- KMC's per-frame code reads the UI scene only through access that allows for its absence, and the pair already stays attached
  through Cutscene mode.

How it works:

- An observing prefix and postfix on `06000CD4` mark the synchronous extent of the native call (`MountedMechanicsReloadScope`, valid
  only in its own frame). An unload raised inside it is a reload; any other unload is handled as before. A fault in either is logged
  and never stops the native reload.
- `MountedMechanicsReloadPolicy` then decides:

| Situation at the reload | Outcome in the log | Result |
|---|---|---|
| Mounted pairs, no encounter | `KeepAttached` | They stay attached; only the portrait badge and tracker hover of the exchanged UI scene are released |
| Nothing mounted | `NothingMounted` | Nothing is done; custody held for a pair a scene set down is kept |
| An unfinished door or area transfer owns the pairs | `LeaveToTransfer` | The transfer keeps them |
| An encounter, or KMC's services off | `HardCleanup` | Dismounted for good, as before |

- Native `CombatController` switches itself off at the unload event. With turn-based mode on, it switches on again at `OnAreaDidLoad`,
  which KMC would take for a change of mode and cancel the pair's work, a scene's order on the mount included. That repeat is told
  apart and only recorded.
- An encounter keeps the dismount because native ends and rebuilds the turn-based encounter around the reload; that path is unproven
  for a mounted pair.
- A scene that places or orders the rider alone still hands that pair to the scene, by the existing cutscene rules, and the pair is
  seated again afterwards. Only then can the rider be on foot when control returns.
- `CavalierChallengeMark`, `CavalierGloriousChain` and `CavalierOpportunity` also listen to the unload event and still treat the
  reload as leaving the area. They hold state only in a fight, where the pair is dismounted anyway, so they are unchanged.

## The second half: the scene places the party

The owner's log of 0.2.28 (`Log.txt`, 2,316,419 bytes, SHA-256 `86fdf2aa...5eefb`, kept local) has five mounted reloads, all
`outcome=KeepAttached`: that half works in the game. After the scene's reload each of its four mounted passes then logs
`state=Unmounted, trigger=EventSuspension`, `handed to native scene staging at scene placement of the rider`, a walk of the mount to
the rider, and `Retained mounted pair restored ... regroups=1`. The distance is always 3.1 m one way and 3.6 m the other, so the scene
puts rider and mount on fixed places. No line names one of the placement operations KMC watches as placing the rider alone.

**Cause.** `UnitEntityData.Position` moves no view. A standing unit's view follows in the next `UnitMoveController.Tick` (`06009183`).
KMC's synchronizer samples before that, saw the rider about 25 m from a saddle that had not moved yet, and took it for a placement of
the rider alone (the 3 m rule). It never looked at the mount's own position. Any scene that moves the whole party more than 3 m does
this. Which native operation the fog scene uses is not in the log; `CommandTeleportParty` and `AreaEnterPoint.PositionCharacters`
both write positions this way.

**Repair.** If the standing mount's own position is 1 m or more from its view (the gap native itself treats as a teleport), the scene
placed the mount too: the pair stays together and the rider follows the saddle. The rider then stands where the scene put the mount,
however far apart the scene placed the two, as with a proven `CommandTeleportParty` of the pair.

Until the mount's view has moved, the saddle is still where the pair stood before, so KMC writes nothing and leaves the rider at the
scene's place. Writing at once, as `cb5fb649` did, could put the rider back into the script zone the pair had just left, if the scene
places the party between `UnitMoveController.Tick` and `ScriptZoneController.Tick`: the fog scene could then start again. Native
registers the first before the second, with other controllers between them that can run a scene's actions, so the order is possible.
Whether it happens here is unknown. The same rule makes an earlier placement of the rider alone obsolete when the pair is placed after it.

A rider placed alone, or beside a mount that is still moving, is handed to the scene as before. Each such placement logs
`Scene placed the whole pair; the rider stays seated`.

## Checks

Second half, after the review of `cb5fb649`: component tests 1728/1728 on DATA. They drive the compiled hold, placement rule and
script-zone observations through all six orders of the move tick, the scene's placement and the zone tick, and reproduce both the
reported dismount and the reviewed zone entry. Scene placement contracts 28/28, persistence 277/277, post-load view 43/43.
Candidate on this code: **34/34 on `e5fb6c67` in 10.82 minutes** on DATA, offline, with the same 28 focused scripts; DLL SHA-256
`7182e3593b1fd6e1f35d0efcdafa1323a3bd7abcfad08e165019fc4db4f2d316`. Later commits of #141 change documents only.

The version before the review, `e8fa623a`: Candidate **34/34 in 13.38 minutes** on DATA, offline, with the 28 focused scripts of the
0.2.28 release; DLL SHA-256 `f52dbc789a1a9c7eca5878a0f1b70119af6ec4d1d1cac6b4c2e72f4caa8092b7`. (`cb5fb649` recorded this as "9/9 in 0.04
minutes": that line belongs to a test of the gate's own script inside the same log.) It does not apply to the present code.

Packaging and the startup dry run: see the [0.2.29 release checks](evidence/release-0.2.29/INDEX.md). Not done: any run in the game.

First half:

Component tests `first world reload: ...` (7) drive the real scope, policy and coordinator through the native callback orders; the
Unity-side wiring itself needs the game. `Test-PersistenceContracts.ps1` proves the native facts above from the installed IL and
that the product's reload path detaches and cancels nothing. `Test-AssemblyContracts.ps1` pins the two tokens. The placement-writer
check in `Test-PostLoadViewReadinessContracts.ps1`, which the earlier version had extended, is again exactly main's.

Candidate on DATA, 25 December 2026: **11/11 on `6e331572`** in 9.39 minutes (offline only): component tests 1727/1727, persistence
contracts 277/277, assembly contracts (Kingmaker) 850/850. DLL SHA-256
`af5cfed6b02215790c0b7d1653fc78e73736a299ece2ebd44db2c198ebea5bd2`, MVID `d96a200b-04df-49ea-b9ba-3b29f98b9199`. Later commits on the
branch change documents only. Three deliberate defects were each caught: an encounter that keeps the pair, a mode repeat recognised
only after `OnAreaDidLoad`, and the product's guard for that repeat removed. The earlier version's gates (`ee5c9ec1` failed, `38dcc1ba`
11/11) do not apply to this code. Deferred: the Full tier, packaging and any run in the game.

## Limits

- The first half is confirmed by the owner's log; the second is not run in the game.
- A scene that places the rider more than 3 m away and the mount less than 1 m still parts them for the scene.
- The mount's placement is recognised only until its view has followed, normally one tick. If a scene writes the same places again after
  that, or writes the rider to its place later, the mount has not moved and a rider more than 3 m from the saddle is handed off as before.
- A reload during an encounter still dismounts the pair for good.

## Owner's check in the game

1. Load "Womb of Lamashtu - 12 Pharast (III) 4711 - 10 59 52", mount, and take the portal into the First World.
2. Walk through the fog. The rider should stay in the saddle through the change and the cutscenes. Walk back through it.
3. After a pass, look at the rider's seat, the mounted badge on the portrait, the action bar and the party selection, and give an order.
4. Walk through once with nobody mounted: nobody should be mounted afterwards. The log says `outcome=NothingMounted`; that is correct.
5. If a fight starts as control returns, check that the rider fights mounted.
6. Save and load after a pass, and check that the party still takes orders.

Each reload writes one line: `Mounted area mechanics reload N: outcome=KeepAttached; pairs=...`. If the rider is on foot after a pass,
send the log. If the fog scene runs twice, or a line `Mounted script-zone membership followed the carried rider ... inside=True` follows
`Scene placed the whole pair`, send it too. A line `Scene placed the whole pair` is the expected one. `handed to native scene staging` means KMC took the rider for moved alone; then `Retained mounted pair restored`
should follow, and its `regroups=` value says whether the mount had to walk to the rider.
