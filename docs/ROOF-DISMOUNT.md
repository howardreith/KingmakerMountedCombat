# Set down under a roof

**Draft, not released.** When a ride ended under a roof, the rider could be put on top of it, 17.6 m above the mount in the one case seen.

- **Cause.** The game's helper for a free place (`FreePlaceSelector.GetRelaxedPosition`) finds the place on the walking surface and then looks for its height
  from 5 km above. Under a roof the first thing it meets is the roof. The mod has used that helper since August.
- **Why it matters.** The unit itself is up there, not only its picture. A walking unit looks for the ground from 2 m above its own feet, so it goes on
  walking on the roof.
- **When.** Every end of a ride that sets the rider down in a running area goes the same way: the Dismount control, a lost size, a fallen or dead mount, a
  forced end. So do a rider whom a load leaves on foot because the size no longer fits, and a mount called to its owner's side. While an area unloads nobody is
  set down, and without a walking surface the rider is put at the mount's side at its height.
- **Now** (`SetDownPlace`, `SetDownHeightPolicy`). The place is still the game's, and so is its height, unless two things agree that it is a roof. The ground is
  looked for every 25 cm from the mount to the place, by the game's own walking step: it must be there each time, never more than 75 cm higher or lower than the
  last, and end more than 75 cm below the game's height. And a walking surface over or under the place must lie within 1.5 m of that ground, and nearer to it
  than to the game's height. Then the rider is set down on that ground.
- **When in doubt, as before.** Where one of the two is missing the game's own place stands. So a roof lower than 2 m, or one beyond a gap, is not repaired.
- **What it cannot know.** The looks are 25 cm apart and only downward: they do not see a thin wall or a narrow gap between them. No such wrong landing is known;
  the broken road of the last dungeon, where two floors lie over each other, was calculated from the installed map and keeps its right one.

The game's own summons and new companions use the same helper and are left as they are.

## Runs

Seen once: the Tabletop session's throne room test on DATA (session `20261226T185145Z`, launch 03, public 0.3.1), 17.6 m above the Horse.

The arrival hall of this repository's own area-change test is no example: its floor rises, and the riders of all 15 stored runs stood on it, at most 1.7 m
higher or 1.2 m lower than their mounts.
