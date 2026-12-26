# Riding in turns when another mod patches the turn's start

**Released in 0.3.1. Repair of a fault in 0.3.0, 0.2.30 and probably earlier releases. Seen repaired in the game, with Mounted Combat alone and beside Tabletop
Expansion.** It does not contain or need the new companions.

## What a player sees

In turn-based combat a mounted pair cannot walk: every ground order is refused with "The mount has no movement available in this paired activation." Real
time does not use this movement. Attacks on an enemy within reach work.

With the repair the mount really has its movement, so more than plain rides can change: a melee click on an enemy out of reach, which Mounted Combat admits
only if the mount can still walk there, may now lead to an approach that spends movement. That follows from the code; no run has shown it.

| Mods | Riding in turns with 0.2.30's order | Repaired |
| --- | --- | --- |
| Mounted Combat alone | **refused** | **works** |
| Mounted Combat and Tabletop Expansion | **refused** | **works** |
| This PC's full set, with Bag of Tricks | works | works |

Bag of Tricks patches `UnitCombatState.OnNewRound` itself and loads before both mods. That fits the cause below, but it is a reading of its code, not a test.
It would also explain why the fault was not noticed: the owner plays with Bag of Tricks, and the older automated tests either rode in real time or used tools
that patch `TurnController.Prepare` again, which hides the fault. The patch and its place are older than the first public release.

## Cause

At the start of a turn the mount's movement is made ready in our patch on `UnitCombatState.OnNewRound`, which the game calls inside
`TurnController.Prepare`. Measured in the failing session: `Prepare` ran for rider and mount, and our patch was reached for neither.

The likely reason, inferred and not observed directly: `OnNewRound` is 15 bytes long, and the runtime copies such short methods into the callers it compiles.
A copy does not contain our patch. A patched caller is compiled when it is patched, and we patched `Prepare` first. Once a method is patched, it is not copied
any more.

## Repair

The two short methods whose callers we also patch are now patched before everything else: `UnitCombatState.OnNewRound` (15 bytes) and
`UnitCommands.Run(UnitCommand)` (10 bytes). The second one has shown no fault; in the sessions below other mods had patched it before us, so they do not show
that the old order is safe. Same patches, same methods; no rule, save or setting changes.

Another mod may have patched `Prepare` before us. Our own patch of `Prepare` then builds and compiles it again, after `OnNewRound` is patched.

## How the cause was found

DATA, 2026-12-26, Tabletop's separate game copy, UMM 0.31.1, the public 0.2.30 (DLL `0476006a…`) and Tabletop's private build `bt-fix-321`. In both sessions a
private helper patched `OnNewRound` to count its calls; in the second it also patched `Prepare` and both `Run` methods.

| Session | `Prepare` | Our patch on `OnNewRound` | 2 m ground order on a fresh turn |
| --- | --- | --- | --- |
| `20261226T104947Z` | as 0.2.30 leaves it | never reached, for rider or mount | refused, 0 m |
| `20261226T110111Z` | patched once more by the helper, so compiled again after `OnNewRound` | reached for both | the pair walks 2.0 m |

Both sessions have the verdict PASS, because Tabletop's scene accepts this refusal as a known one. The table is the result, not the verdict.

## Runs that decide it

One plan in three surroundings: a ride on a fresh turn, one on the next turn, and one step after rider and mount have attacked. Its reader demands one ground
order each, carried out by the mount's own move and paid with its move action. The plan's tools do not patch `Prepare`. All runs: OLD LAPTOP, 2026-12-26. The
old order is this branch with only `MountedPatchController.cs` as in 0.2.30 (`dd340fd8`, branch `codex/turn-walk-old-order`, never to be merged).

| Plan | Mods | 0.2.30's order (`dd340fd8`) | Repaired (`85ceeb9b`) |
| --- | --- | --- | --- |
| `turnwalk-alone` | Mounted Combat alone | 51941902664 **failed**: three orders on a fresh turn, no movement | 51942560777 **passed**: 4.4 m, 4.0 m, then a step of 2.0 m |
| `turnwalk-tabletop` | beside this PC's Tabletop Expansion only | 51941669218 **failed**: the same | 51943110628 **passed**: 4.0 m, 4.0 m, then a step of 2.0 m |
| `turnwalk-horse` | the PC's full set | 51938189383: both rides worked, 4.0 m and 3.8 m; the plan then asked for more than the one step the game leaves, corrected since | 51943806670 **passed**: 4.0 m, 4.0 m, then a step of 2.0 m |

The Elk was refused in the same way on the companions branch (run 51940871902, Mounted Combat alone), before the repair was merged there.

The plan does not record the refusal's text. It records that nothing had been spent, that the orders were given and that the mount never moved. The text is
from the sessions above.

The step of the third ride is free: rider and mount had spent the same before and after it.

`turnwalk-controls` (Mounted Combat alone) holds what the repair must leave alone: walks on foot and rides in real time, a walk on foot in turns, and the
refusal once the mount's movement is spent, which may neither move nor cost anything. Run 51947297421 (OLD LAPTOP,
`a5b22a3f`): **game PASS, reader FAIL**. Everything asked for happened: on foot 6.5 and 2.4 m in real time and 2.5 m in turns, mounted 6.0 and 6.6 m in real time, one step of
2.29 m after a full attack, then the refusal in its own words with nobody moved and nothing spent, and 3.7 m on the next turn. The reader also asked where the Horse stood
while nobody rode it, which such a step does not record. That question is gone.

Run 51951107688 (OLD LAPTOP, `93237220`) repeated it: **game PASS, reader FAIL**, again by my reader. The same numbers, but the rider had got off 1.77 m from the point he was sent to on foot, and
the reader wanted 2 m of him. He reached the point. The reader now asks for that instead of a length. With it both stored runs pass the whole evidence check,
and run 51954221659 (OLD LAPTOP, `4ba360ba`) is a **PASS** of game and runner.

With 0.3.0 merged in, `turnwalk-alone`, `-controls` and `-tabletop` passed again on the release source of 0.3.1 ([runs](evidence/release-0.3.1/INDEX.md)).

In these runs each of the two rolled the higher initiative at least once, but every paired turn belonged to the rider. Not run: turning the mod off and on
again in one session.

For `turnwalk-tabletop` the runner stages the one other mod from its own verified copy of the live Mods folder and puts it away again (`Get-KmcBesideMod`).

## Check

`scripts/Test-PatchOrder.ps1` reads the registrations from the built mod in the order its constructor makes them, and the method bodies from the installed game.
It demands both patches exactly once, unconditionally and with all their hooks, both before every caller we patch, and refuses 0.2.30's order. It is part of
the Fast tier and accepts only a file whose build receipt matches the sources. It cannot see callers that only
other mods patch, or callers compiled before Mounted Combat loads.
