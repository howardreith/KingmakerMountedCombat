# First World fog: mounted riders and the in-place area reload (2026-12-25)

**Status: corrected in code and proven offline. Not run in the game.** From #136, released in 0.2.28 by owner order.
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
- A scene that places or orders the rider itself still hands that pair to the scene, by the existing cutscene rules, and the pair is
  seated again afterwards. Only then can the rider be on foot when control returns.
- `CavalierChallengeMark`, `CavalierGloriousChain` and `CavalierOpportunity` also listen to the unload event and still treat the
  reload as leaving the area. They hold state only in a fight, where the pair is dismounted anyway, so they are unchanged.

## Checks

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

- Not run in the game.
- A reload during an encounter still dismounts the pair for good.

## Owner's check in the game

1. Load "Womb of Lamashtu - 12 Pharast (III) 4711 - 10 59 52", mount, and take the portal into the First World.
2. Walk through the fog. The rider should stay in the saddle through the change and the cutscenes. Walk back through it.
3. After a pass, look at the rider's seat, the mounted badge on the portrait, the action bar and the party selection, and give an order.
4. Walk through once with nobody mounted: nobody should be mounted afterwards. The log says `outcome=NothingMounted`; that is correct.
5. If a fight starts as control returns, check that the rider fights mounted.
6. Save and load after a pass, and check that the party still takes orders.

Each reload writes one line: `Mounted area mechanics reload N: outcome=KeepAttached; pairs=...`. If the rider is on foot after a pass,
send the log. A line `handed to native scene staging` means the scene itself moved the rider; then `Retained mounted pair restored`
should follow, and its `regroups=` value says whether the mount had to walk to the rider.
