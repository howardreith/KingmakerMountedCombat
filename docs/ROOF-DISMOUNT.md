# Set down under a roof

**Draft, not released.** When a ride ended under a roof, the rider could be put on top of it, 17.6 m above the mount in the one case seen.

- **Cause.** The game's helper for a free place (`FreePlaceSelector.GetRelaxedPosition`) finds the place on the walking surface and then looks for its height
  from 5 km above. Under a roof the first thing it meets is the roof. The mod has used that helper since August.
- **Why it matters.** The unit itself is up there, not only its picture. A walking unit looks for the ground from 2 m above its own feet, so it goes on
  walking on the roof.
- **When.** Every end of a ride that sets the rider down in a running area goes the same way: the Dismount control, a lost size, a fallen or dead mount, a
  forced end. So do a rider whom a load leaves on foot and a mount called to its owner's side. While an area unloads nobody is set down.
- **Now** (`SetDownPlace`, `SetDownHeightPolicy`). The place is still the game's, and so is its height, unless two things agree that it is a roof: the ground,
  followed from the mount in steps of 25 cm by the game's own walking step, leads without a break to a floor more than 75 cm lower, and the walking surface has
  a floor within 1.5 m of that height. Then the rider is set down on that floor.
- **When in doubt, as before.** Where the ground has a break on the way (a gap, a wall, a ceiling lower than 2 m), or nobody can walk on the floor found, the
  game's own place stands. So such a roof is not repaired, but a right landing on the upper of two floors is not moved to the lower one.

The game's own summons and new companions use the same helper and are left as they are.

## Runs

Seen once: the Tabletop session's throne room test on DATA (session `20261226T185145Z`, launch 03, public 0.3.1), 17.6 m above the Horse.

The arrival hall of this repository's own area-change test is no example: its floor rises, and the riders of all 15 stored runs stood on it, at most 1.7 m
higher or 1.2 m lower than their mounts.
