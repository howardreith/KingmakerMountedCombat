# Riding in turns beside Tabletop Expansion

**Repair of 0.2.30, offline checks only. The repaired mod itself has not run in the game.** It does not contain or need the new companions.

## What a player sees

With Mounted Combat 0.2.30 and Tabletop Expansion as the only mods, a mounted pair cannot walk in turn-based combat. Every ground order is refused with
"The mount has no movement available in this paired activation." Real-time movement and fighting work. 0.2.22 and 0.2.23 showed the same in Tabletop's own
tests. Whether it also happens with more mods is not known yet.

## Cause

At the start of a turn the mount's movement is made ready in a patch on `UnitCombatState.OnNewRound`, which the game calls inside `TurnController.Prepare`.
`OnNewRound` is 15 bytes long. The runtime copies such short methods into the callers it compiles, and a copy does not contain our patch. Patching a method
forbids further copies. We patched `Prepare` first, so its patched version could be compiled with the copy inside. With Mounted Combat alone that does not
happen; why it needs the other mod was not examined.

## Repair

`OnNewRound` is patched before everything else. Nothing else changes: same patch, same methods, no rule, save or setting.

## What was seen in the game

DATA, 2026-12-26, Tabletop's separate game copy, UMM 0.31.1, the exact public 0.2.30 (DLL `0476006a…`) and Tabletop's private build `bt-fix-321`. A private
test helper logged the calls; in the second session it also logged `UnitCommands.Run`. The fresh turn, the 2 m ground order and both mods were the same.

| Session | `Prepare` | Our patch on `OnNewRound` | Ground order |
| --- | --- | --- | --- |
| `20261226T104947Z` | as 0.2.30 leaves it | never called, for rider or mount | refused, 0 m |
| `20261226T110111Z` | patched once more by the helper, so compiled again after `OnNewRound` | called for both | the pair walks 2.0 m |

The repair gives the first compilation by us the same order as the second session. It is an inference that the repaired mod behaves alike until it has run.

## Checks

`scripts/Test-PatchOrder.ps1` reads the installed game and the order of our patches, and fails when a method of fewer than 20 bytes is patched after a caller
we patch. It refuses the order of 0.2.30. One other pair has that order, `UnitCommands.Run` after `ClickGroundHandler.RunCommand`. Both sessions show our patch
on `Run` being reached, so it stays as it is and the check names it as an exception.

The check cannot see a caller that only another mod patches.
