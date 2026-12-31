# Set down under a roof

**Released in 0.3.4 (#159).** When a ride ended under a roof, the rider could be put on top of it, 17.6 m above the mount in the one case seen.

- **Cause.** The game's helper for a free place (`FreePlaceSelector.GetRelaxedPosition`) finds the place on the walking surface and then looks for its height
  from 5 km above. Under a roof the first thing it meets is the roof. The mod has used that helper since August.
- **Why it matters.** The unit itself is up there, not only its picture. A walking unit looks for the ground from 2 m above its own feet, so it goes on
  walking on the roof.
- **When.** Every end of a ride that sets the rider down in a running area goes the same way: the Dismount control, a lost size, a fallen or dead mount, a
  forced end. So do a rider whom a load leaves on foot because the size no longer fits, and a mount called to its owner's side. While an area unloads nobody is
  set down, and in an area without any walking map the rider is put at the mount's side at its height.
- **Now** (`SetDownPlace`, `SetDownHeightPolicy`). The place is still the game's, and so is its height, unless two things agree that it is a roof. The ground is
  looked for every 25 cm from the mount to the place, by the game's own walking step: it must be there each time, never more than 75 cm higher or lower than the
  last, and end more than 75 cm below the game's height. And a walking surface over or under the place must lie within 1.5 m of that ground, and nearer to it
  than to the game's height. Then the rider is set down on that ground.
- **When in doubt, as before.** Where one of the two is missing the game's own place stands. So a roof lower than about 2 m, one beyond a gap, or one lower than 3 m to which the coarse walking surface lies
  nearer than to the ground, is not repaired.
- **What it cannot know.** The looks are 25 cm apart and only downward: they do not see a thin wall or a narrow gap between them. No such wrong landing is known;
  the broken road of the last dungeon, where two floors lie over each other, was calculated from the installed map and keeps its right one.

The game's own summons and new companions use the same helper and are left as they are.

## Another body during a ride

KI08B, 31 December 2026. A ride also ends when the rider or the mount gets another model: a wild shape, a rebuilt character. Up to 0.3.10 the rider was then left at the
height of the seat, 1.3 m over the ground in two test games, until the next ride.

- **Cause.** The end comes in the middle of the game's own exchange of the model. There the cleanup moved nobody, and nobody made up for it later.
- **Now** (`LostSeatPolicy`, `LostSeatService`). The cleanup is as before. In the next frame of ordinary play the rider is set down once, by the same helper as after getting off. If the
  mount itself is gone, the rider stands where it stood.
- **Who has the say.** A load, a scene, a fall and an unfinished cleanup are waited for. A rider whom somebody has moved meanwhile (more than 50 cm from the saddle, seen from above), who rides again, or who
  has left the game or the area is left alone. No action is paid or given back, nobody remounts, and the mount is not moved.
- **Under a roof, beyond a gap and between two floors** the rules above hold unchanged.
- **Not seen in a game yet.** A save made by an older version with a rider in the air is not repaired by loading it: the rider comes down with the next ride.

A rider thrown by a fallen or dead mount is set down at once, as before. If they lie on the ground, the game itself saves that and lets them stand up in its own time; this mod saves nothing of a
fall and repeats none (`Bodies.MountDies`, `MountedRiderFallTests`). A full save and load of a lying rider in a game has not been run.

## Runs

| Run | Where | Result |
|---|---|---|
| Tabletop session `20261226T185145Z`, launch 03, throne room, public 0.3.1 | DATA | the fault: the rider 17.6 m above the Horse. The only real roof seen |
| `cav08-bearboar-cold-bear-save-04b`, carried to another area, `cf33c843` | OLD LAPTOP, job 52230622326 | passed, but proves nothing about roofs: the run found none over the places within 25 m. The rider came down at 13.794 m |
| the same with a forced roof, `10ae24ee` | OLD LAPTOP, job 52239909411 | passed. The run puts an unseen solid slab over the pair. The game proposed its top, 17.557 m; the rider was set down at 13.794 m, as in the open, and an ordinary walk ended on the ground 6.4 m away |

Since then the slab belongs to a run of its own: the load `cav08-bearboar-cold-bear-saveroof-*` of the save plan `bearboar-bear-saveroof`. An ordinary area change gets off
without a roof, and the reader refuses a run that shows a roof it did not declare (`scripts/Test-RoofDismountReader.ps1`).

**Not run:** a real roof with the repair, a bridge, a mount that falls unconscious or shrinks under a roof, and a mount called to its owner's side there. All of them use the same helper.

The arrival hall's floor rises, so a difference in height there is no fault: the riders of 15 earlier stored runs stood on it, at most 1.7 m higher or 1.2 m lower than their mounts.
