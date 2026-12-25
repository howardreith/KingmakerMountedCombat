# First World fog: mounted riders and the in-place area reload (2026-12-25)

**Status: corrected in code and proven offline. Not run in the game.** No merge, release or installation.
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

- An observing prefix and postfix on `06000CD4` mark the synchronous extent of the native call (`MountedMechanicsReloadScope`,
  valid only in its own frame). An unload raised inside it is a reload; any other unload is handled as before.
- `MountedMechanicsReloadPolicy` then decides:

| Situation at the reload | Result |
|---|---|
| Mounted pairs, no combat, nothing else owns them | Suspended into the existing retained custody, kind `ScriptedEvent` |
| Nothing mounted, custody already held (a second reload, a staged pair) | Custody is kept |
| A scene placed the rider in the same tick, before KMC's poll saw it | That pair is handed to the scene first, so the placement stands |
| An unfinished door or area transfer owns the pairs | The transfer keeps them |
| Combat, a save in progress, unsettled participation, or a failed suspension | Hard cleanup, as before |

- Restoration is the existing retained-intent restore. It waits until the loader is idle and Default play has held for the settle
  time, so following scenes (Nyrissa_Trial, Nyrissa_Curse) are waited out. It uses no Mount action, preparation, refund or turn.
- If camp or world-map custody is still pending for another pair, the pair joins it under those rules (combat then cancels it).
  Refusing would always dismount it.
- `RestoreAreaPair` at `OnAreaDidLoad` was rejected: attachment is refused in Cutscene mode, and a refused arrival locks the party's
  commands and saving.
- The suspension sets the rider down beside the mount, which can be farther than the 2 m allowed after scene staging. The two
  positions are recorded, so a pair nobody moved is seated at once. If a scene moves either one, the staging rules apply: the mount
  walks to the rider, at most 30 m.

## Checks

Component tests `first world reload: ...` (9) drive the real scope, policy, coordinator and retained-intent decisions through a
model of the integration; the Unity-side wiring itself needs the game. `Test-PersistenceContracts.ps1` proves the native facts
above from the installed IL and the product's own order of calls. `Test-AssemblyContracts.ps1` pins the two tokens.

On DATA, before the gate: component tests 1729/1729, persistence contracts 274/274, assembly contracts (Kingmaker) 850/850. Four
deliberate defects were each caught: no recorded placement, a second reload dropping custody, a retained reload cleaned up anyway,
and a skipped scene handoff. An independent review of `7676b680` found the same-tick scene placement; it is corrected here.

The first Candidate gate, on `ee5c9ec1`, failed: a check lists the methods that may record a pair's placement, and this repair adds
one. The list now names it, and the check also requires that it marks only rows it captured itself.

Candidate on DATA, 25 December 2026: **11/11 on `38dcc1ba`** in 4.87 minutes (offline only). DLL SHA-256
`fe25c0c26059cd30798cb96b2a3b6b79a077d85ed1068954718167d7fa23dc40`, MVID `97f0e225-140a-471f-bc2d-61d8e2053e1f`. Later commits on
the branch change documents only. Deferred: the Full tier, packaging and any run in the game.

## Limits

- Not run in the game. That needs a disposable copy of a First World save and the owner's agreement.
- The rider still stands beside the mount during the cutscene; the pair is seated again when control returns.
- If a scene leaves the two more than 30 m apart, or the mount cannot reach the rider, the pair stays dismounted with a message.

## Owner's check in the game

1. Load "Womb of Lamashtu - 12 Pharast (III) 4711 - 10 59 52", mount, and take the portal into the First World.
2. Walk through the fog. After the cutscenes the rider should be mounted again without pressing Mount. Walk back through it.
3. Walk through once with nobody mounted: nobody should be mounted afterwards.
4. Save and load after a pass, and check that the party still takes orders.

Log lines to look for: `Mounted area mechanics reload N: outcome=Retained; suspended; pairs=...`, then
`1 mounted relationship suspended while the area changes; ...`, then the usual remount line. `outcome=HardCleanup` names its reason.
