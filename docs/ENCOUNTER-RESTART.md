# A fight that a scene ends and starts again

Status: corrected on `codex/mounted-combat-encounter-restart`, proven offline, **not run in the game**. Not merged, not released.

## What the player saw

In Pitax a scene interrupts the fight against Irovetti. When the fight went on, the rider still sat on the animal but could not attack until
they dismounted. The rule was general: any scene that ends a turn-based fight and hands the party straight back to its enemies did it.

## Cause

A mounted pair shares one turn only if it was registered before the fight begins, while the party, the rider and the mount are all out of
combat. The mod did that in its own update.

1. The scene takes everybody out of combat. The pair's shared turn is retired, as it should be. The game's own "party in combat" mark
   stays on for the whole scene, because the controllers that keep it do not run in a scene. So the pair could not be registered yet.
2. When the scene ends, the game takes the mark off, closes the old fight and starts the new one inside one `Game.Tick`. No update of the
   mod runs in between.
3. The pair entered the new fight unregistered. The game gave the animal a turn of its own, and every attack from the saddle was refused as
   an action in the wrong turn. The log called that refusal "spent actor".

A second effect of the same gap: the rule that a mount left behind in the middle of a fight waits for the next round could outlive its fight
and cost the animal its first turn in the next one.

## Correction

The hook the mod already had on the end of a turn-based fight (`CombatController.HandleCombatEnd`) now also runs the ordinary
out-of-combat maintenance of each pair: forget the old fight, register the seated pair. The rule for registering is unchanged. The hook does
nothing while the party still fights (turns switched off in a fight), during a load, a save, an area change or a combat restoration, or
for another controller. It prepares nobody, gives back no action, replays no order and mounts nobody. No new hook, setting or save data.

New log lines, one per event:

- `Paired encounter end settled: ...` when a fight ends for a seated pair, or when an old exclusion is dropped
- `Mounted pair enters a native encounter without paired turns: ...` (warning) if a pair is ever unregistered at the start again
- `Mounted stock attack refused with its action unspent: ...;codes=...` names the real reason beside the older "spent actor" line, whose
  text is unchanged

## Checks

`scripts/Test-EncounterRestart.ps1` runs the product's own hooks and turn service on real game types, without the game: 12 cases. On main
`860f9d484` 6 fail, on this branch none. It is in `scripts/Test.ps1` and in the impact map (family `paired-encounter`).

The same was judged with the offline game table of draft PR #161 (the game's own controllers, commands and rules on stand-in Unity): 13
scenarios. On main 9 fail, on this branch none. They cover: the animal or the rider leaving combat first, either one first in initiative, peace
in between, an attack cut off by the scene, walking up and striking afterwards, two pairs, a dismounted rider, turns switched off and on, a
scene without an end of combat, and the rider alone leaving and returning. A strike there is a real `RuleAttackWithWeapon` of the rider
in the rider's own turn. These scenarios are not in this branch, because the table is not on main. They can join #161.

## Not shown

- Nothing here ran in the game: neither a representative restart nor the palace fight itself.
- Mounted Charge: the mod's own conditions allow it on the first turn after the restart. The charge itself was not carried out.
- Save, load and area change right around such a scene: the hook stands back there by its conditions; one case checks the load.
- If the rider or the animal alone leaves a fight that goes on, and returns, the pair still has no shared turn for the rest of that fight.
  That was so before. Correcting it would mean giving out turns in the middle of a fight, so it is left alone.
