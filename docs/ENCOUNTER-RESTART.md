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

Two neighbours of the same gap concern the rule that a mount whose rider drops out of the fight waits for the next round:

- it could outlive its fight and cost the animal its first turn in the next one;
- a scene that only interrupts a fight lifted it too early, and the animal could get a turn in a round it had already shared. That
  held for a rider who fell out of the fight and for one who dismounted.

## Correction

The hook the mod already had on the end of a turn-based fight (`CombatController.HandleCombatEnd`) now also runs the ordinary
out-of-combat maintenance of each pair: forget the old fight, register the seated pair. The hook does
nothing while the party still fights (turns switched off in a fight), during a load, a save, an area change or a combat restoration, or
for another controller. The waiting rule now lasts as long as the game's turn-based fight does, scene or not. If an unsettled charge
holds back the end of the fight, the same maintenance runs when the end is held back. The rule for registering has one new condition: never while
the game still holds a turn of the old fight. It
prepares nobody, gives back no action, replays no order and mounts nobody. No new hook, setting or save data.

New log lines, one per event:

- `Paired encounter end settled: ...` when a fight ends for a seated pair, or when an old exclusion is dropped
- `Mounted pair enters a native encounter without paired turns: ...` (warning) if a pair is ever unregistered at the start again
- `Mounted stock attack refused with its action unspent: ...;codes=...` names the real reason beside the older "spent actor" line, whose
  text is unchanged

## Checks

`scripts/Test-EncounterRestart.ps1` runs the product's own hooks and turn service on real game types, without the game: 17 cases. On main
`860f9d484` 12 fail, on this branch none (three of the twelve only because main lacks the new log line or method). It is in `scripts/Test.ps1` and in the impact map (family `paired-encounter`).

The same was judged with the offline game table of draft PR #161 (the game's own controllers, commands and rules on stand-in Unity): 17
scenarios. On main 13 fail, on this branch none. They cover: the animal or the rider leaving combat first, either one first in initiative, peace
in between, an attack cut off by the scene, walking up and striking afterwards, two pairs, a dismounted rider, turns switched off and on, a
scene without an end of combat, and the rider alone leaving, with and without a return. A strike there is a real `RuleAttackWithWeapon` of the rider
in the rider's own turn. These scenarios are not in this branch, because the table is not on main. They can join #161.

## Not shown

- Nothing here ran in the game: neither a representative restart nor the palace fight itself.
- Mounted Charge: on the first turn after the restart it gets the same answer as in the first fight, where main refuses it for the animal's
  missing action. That answer is still a refusal, because the offline table lacks the game's Charge buff, which the mod checks last. No charge
  was offered or carried out.
- Save, load and area change right around such a scene: the hook stands back there by its conditions; one case checks the load.
- If unsettled work (a charge still being cleaned up) holds back the end of the fight past the start of the next one, the pair enters that
  fight unregistered: turns are sound, but the animal has its own and the rider's mounted attacks are refused, as before. On main the rider's
  turn broke, or the fight stopped for good with an error. The game keeps running charges during a scene and the mod keeps clearing them, so this needs a scene of a few
  frames or a failed cleanup. The new warning shows the case.
- A pair that stops being valid (the animal shrinks) after the mod's last update and before the new fight is still registered; it dismounts on the
  next update and the animal waits one round. The start of every ordinary fight has the same moment.
- If the rider or the animal alone leaves a fight that goes on, and returns, the pair still has no shared turn for the rest of that fight.
  That was so before. Correcting it would mean giving out turns in the middle of a fight, so it is left alone.

## Review

Codex reviewed two commits read-only.

- `efdfad8c9`, six findings. Corrected: the waiting rule during a scene, a failing log line at a delayed end, the repeated-end case that also
  passed on main, the sentence about Charge. Kept as limits above: the delayed end after a charge, and the pair that becomes invalid at the last
  moment (Codex agreed with the latter in round two).
- `23048f5a6`, five findings. Corrected: the old shared turn and the old wait carried over a delayed end (reproduced on main with the offline
  table), the wait after a voluntary dismount, the retirement log line, the impact map. Not taken: registering the pair in the delayed start itself.
  It would add a second way to register, in the middle of the game's start, for a case not known to happen.
- `6f2c193f6`, two findings. Corrected: the ordinary update registered the pair while the old turn still stood, and the delayed start then stopped
  for good (reproduced on main with the offline table); the released wait is now in the log. Codex accepts the limit on the delayed start.

Older neighbours that Codex named and this branch leaves alone: the older "spent actor" log line is not guarded against a failing log, and a
repeated, outdated end notice can push out a waiting start in the charge queue (not known to happen in the game).
