# Riders on a Horse or Mammoth that grows, 28 December 2026

**Released in 0.3.4.** The faults are in every release up to 0.3.3.

## What was wrong

A Horse or Mammoth can grow from Large to Huge for a while, by a spell or another mod. The rider does not grow with it. Three things went wrong ([measurements](HORSE-RULES-POINT.md#a-mount-that-grows-under-its-rider)):

- **Grown under the rider:** a Medium rider was drawn 1.5 times too large.
- **Mounted when already Huge:** the rider kept their own size but sat too low, with a knee in the coat; when the growth ended during that ride they shrank to about two thirds.
- **Attack to the rear on a Huge Horse:** the rider's place for the rules came forward with the Horse, 0.709 m ahead of its point. An ordered attack is taken up to 5 cm beyond the pair's reach, and the rider may
  stand at most 75 cm farther from the enemy than that reach (`MountedCombatSpatialPolicy`). Straight behind the Horse, in the last centimetre, both together were more than the 75: the strike was refused
  from where the pair stood. The Horse then turned and stepped closer, 28 cm in real time and 18 cm in the rider's turn, where it cost movement (run 52342411189 on the old code). Without any movement left the attack would not come.

## What changed

- The rider keeps their own size at every size of the mount.
- The hips stay as far above and behind the back's own point as at the ordinary size, in metres. The legs spread to the measured width of the larger back, without a jump: from none at the ordinary size to all at 1.25 times.
- The place for the rules stays as many metres from the mount's own point as at the ordinary size: 46.8 cm ahead on the Horse. So the rider threatens equally far at every size, and the 75 cm are kept. **The 75 cm were not raised.**
  On the Mammoth the drawn rider hangs on that place, so it keeps its distance from the back instead, and the back lies farther behind on a Huge one: 36.8 cm behind the Mammoth's point, at the ordinary size 22.7, before this change 34.4. All are far inside the limit.
- At the ordinary size nothing changes: same seat, same place, same numbers. One thing by the way: the game draws effects that cling to a rider's body by the rider's own scale. On the Mammoth that number was
  two thirds of the one on foot, and is now the same.
- Riders of the Bear, Boar and the six animals of 0.3.4 always sat on the measured back and are unchanged. Halflings and Gnomes on the Horse keep their drawn seat; only their place for the rules follows the rule above.

Code: `GrownMountSeat` (`Domain/AnimatedSaddlePosition.cs`), `SupportedMountedProfile.GrownBack`, `MountedRiderPoseAdapter.FollowMountSize`.

## Checks

Offline: the admission rule on every side of the mount at up to two size steps, with proof that the old place fails it; and the real mounting code in a stand-in scene, mounted before and after the growth, through two
cycles, then on foot (`Test-MountedAlpha2SeatAttachment.ps1`). Four faults were planted in copies of the code; the scene refuses each.

In the game, the plans are:

| Plan | What it does |
|---|---|
| `horse-grows`, `mammoth-grows` | mounted at the ordinary size, grown and shrunk during the ride; mounted once more while Huge |
| `horse-held`, `mammoth-held` | mounted while Huge, still mounted as the growth ends, grown and shrunk once more, then on foot |
| `horse-rear` | an enemy straight behind a Huge Horse, 4.5 cm beyond the reach, attacked in real time and in the rider's turn; and once 10 cm inside it |
| `horse-rear-large`, `mammoth-rear-large` | a rider made Large by Enlarge Person on the Huge animal: the same enemy 4.5 cm beyond the reach, struck straight behind and then, as the animal has turned to it, straight ahead; in real time and in turns |

On OLD LAPTOP the old code failed `horse-rear` (52342411189: the strike refused in real time and in the turn, the Horse stepped 28 and 18 cm) and `horse-held` (52342444995: 0.66 of the own size after the growth, a knee
5 cm in the coat). With the repair both pass (52345458490, 52345637020): the strikes land from 2.718 m, 4.5 cm beyond the reach of 2.673 m, with the Horse unmoved and no movement spent; the rider is drawn 1.00 times at
every size, the hips 35 to 37 cm over the coat in the world, no knee in it, and threatens 2.076 m ahead and 1.141 m behind at every size. All runs of the release are in [its evidence](evidence/release-0.3.4/INDEX.md).

On the Mammoth the body keeps its place while the back moves under it, as in every release. When the Huge Mammoth trumpets, its back sinks by 19 cm and the rider stands with straight legs for that moment.
On the Huge Horse the legs hang straighter than in the ordinary seat, so the rider looks a little as if standing in the stirrups. Between the start of a strike and its end only changes of the order's verdict are recorded, so
a Horse that left its place and came back within one unchanged moment would not be seen in real time; in the turn its metres are counted.

## Not tried

A Halfling, Gnome or dwarf on a growing Horse, and saving while the mount is Huge.
