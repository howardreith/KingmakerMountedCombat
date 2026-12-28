# Set down under a roof

**Draft, not released.** When a ride ended under a roof, the rider could be put on top of it, 17.6 m above the mount in the one case seen.

- **Cause.** The game's helper for a free place (`FreePlaceSelector.GetRelaxedPosition`) finds the place on the walking surface and then looks for its height
  from 5 km above. Under a roof the first thing it meets is the roof. The mod has used that helper since August.
- **Why it matters.** The unit itself is up there, not only its picture. A walking unit looks for the ground from 2 m above its own feet, so it goes on
  walking on the roof.
- **When.** Every end of a ride goes the same way: the Dismount control, a lost size, a fallen or dead mount, a forced end. So do a rider whom a load leaves on
  foot and a mount called to its owner's side.
- **Now** (`SetDownPlace`, `SetDownHeightPolicy`). The place is still the game's. Its height stands too, unless it lies more than 1.5 m from the walking surface
  the mount stands on; then the ground is looked for there, in the way of the game's own walking step. In the open nothing changes: of 743 recorded
  dismounts the steepest put the rider 2.2 m above the mount, 3.7 m away, and the rule leaves that one alone.
- **Two floors.** On a bridge or under one the walking surface may name the other floor. One that lies steeper than 45 degrees from the mount does not count;
  then the mount's own height decides.

The game's own summons and new companions use the same helper and are left as they are.

## Runs

Seen once: the Tabletop session's throne room test on DATA (session `20261226T185145Z`, launch 03, public 0.3.1), 17.6 m above the Horse.

The arrival hall of this repository's own area-change test is no example: its floor rises, and the riders of all 15 stored runs stood on it, at most 1.7 m
higher or 1.2 m lower than their mounts.
