# Mr. Bard's Kingmaker Mounted Combat 0.2.16-alpha.7 (alpha)

**Alpha prerelease.** 0.2.15 remains the latest stable release. **Nothing in this alpha was run in the game before
release, not even startup.** Use a separate save (see Install).

This alpha is the Mounted Melee Repair (MMR-01 to MMR-07). Versions 0.2.16-alpha.3 to alpha.6 were earlier private
test builds of this work (PR #64) and were never published; this is the first published build of it. It builds on
[0.2.16-alpha.2](https://github.com/howardreith/KingmakerMountedCombat/releases/tag/v0.2.16-alpha.2) (Mounted Shield and
the UMM 0.31.1 loader baseline), which it includes unchanged.

## Changed

- **Horse follows the pair's attack (MMR-03).** An ordinary melee attack order for the mounted pair now carries to the
  Horse: after the rider strikes, a ready Horse makes its own native attack on the same target in the same activation,
  with no separate mount order. Explicit rider-only or mount-only orders keep their meaning. A Horse that has already
  acted, ended its turn, is suspended (Delay) or is not yet prepared does not attack. A ranged order never spends the
  Horse.
- **Turn-based attack approach (MMR-02).** An attack order on a target just out of reach moves the pair into reach
  with the mount's legal movement, then attacks. The movement uses the native budgets (Move action, five-foot step). A
  route that is blocked, too long for the remaining movement, or ends without a clear line to the target is refused
  cleanly: the previous order and Hold stay, and no movement or Standard action is spent. The work of each route check is
  bounded, so an unusual route ends in the same clean refusal instead of an unbounded search.
- **Real-time melee engagement (MMR-04, MMR-05).** In real time, an idle mounted melee pair with AI on now engages the
  nearest valid hostile when combat begins, as an unmounted character would. An explicit attack order starts moving
  promptly instead of waiting for the attack to be ready; the attack itself still waits for native readiness. AI off,
  Stop, Hold, Pause and newer player orders are respected, and a chosen target is not replaced by a nearer one.
- **Rider seat on the Horse (MMR-01).** The rider's seat is calibrated once from the Horse's settled idle pose, not from
  whatever pose the Horse happened to be in at mounting (casting, turning or an unevaluated frame). Remount, reload and a
  replaced Horse view recalibrate cleanly.
- **Horse Trip (MMR-06).** New KMC Horses no longer receive the stock "Tripping Bite" fact, so an ordinary bite no
  longer trips by itself. Wolves, dogs, the Riding Dog and any trip you granted yourself are unchanged.
  - **Existing saves:** a Horse made by 0.2.16-alpha.2 or earlier may still carry that fact. The mod does not remove it
    automatically. The log names each such Horse, and the Unity Mod Manager window (Ctrl+F10) has a **Horse Trip repair**
    section. It lists each affected party Horse and removes exactly that one fact from the Horse you choose, after you
    confirm. Back up your save first. Bite and hoof attacks stay.
- **Horse Bite (MMR-07).** The Horse's ordinary bite plays from the native attack's own animation handle, and each Horse
  strike is written to the log (limb, weapon, animation). The native attack event, damage and timing are unchanged.

## Known limitations (alpha)

- **None of this has been observed in the game.** Native play, visuals and save/reload are owner playtest rows
  ([checklist](#owner-playtest-checklist)).
- Everything listed as open for 0.2.16-alpha.2 and 0.2.15 still applies, including the post-combat save and door lock
  (X05).

## Owner playtest checklist

Group these into one or two encounters. None of them has been run.

| ID | Check | Also confirm |
| --- | --- | --- |
| N01 | First mount, dismount/remount and a mounted reload seat the rider the same way (same camera angle). | Idle, then a short move/turn/stop; normal pose after dismount. |
| N02 | Turn-based: one ordinary attack order on a target just outside reach closes the distance and attacks. | No extra ground click; note weapon reach, path, step or move, and movement left. |
| N03 | Turn-based: five-foot step and ordinary movement use the native budgets. | After incompatible movement or exhaustion, no extra free step or full attack; a blocked path fails cleanly. |
| N04 | The Horse follows the pair's target and makes its own attack(s), attributed to the Horse in the log. | Both initiative arrangements; a Horse that already acted does not attack again. |
| N05 | Real time, AI on: an idle pair engages the nearest valid hostile when combat begins (two targets if possible). | AI off and Stop/Hold are respected; a chosen target is not swapped for a nearer one. |
| N06 | Real time: an explicit attack order starts moving promptly, like an unmounted character. | The attack itself never happens early. |
| N07 | A plain Horse's bite hits without an automatic Trip; natural attacks still happen. | A dog or wolf trip still works. On an older save, try the Horse Trip repair section. |
| N08 | The visible bite matches the logged bite at normal zoom; hooves still animate. | No duplicate damage or roll, stuck animation, delay or rider detachment. |
| N09 | Mounted Shield AC and Mounted Combat contribution are still right for your shield setup. | Removing the shield or dismounting removes it. |
| N10 | One save/reload or area transition keeps a single pair with the right effects. | An existing Horse stays usable; no duplicate shield, stale seat or extra action. |

N02 and N03 were the open turn-based observations when this alpha was cut.

## Install

1. Back up `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games` and your current
   `<Kingmaker>\Mods\KingmakerMountedCombat` folder.
2. Use a **separate save** (or a copy) for alpha testing. Saves made with this alpha may not load cleanly in 0.2.15.
3. Close the game. Unzip the `KingmakerMountedCombat` folder from
   `KingmakerMountedCombat-0.2.16-alpha.7-release-diagnostic.zip` into `<Kingmaker>\Mods\`, replacing the earlier version.
4. UMM lists **Mr. Bard's Kingmaker Mounted Combat** with version `0.2.16-alpha.7`.

The second asset, `KmcRemovalObserver-0.1.0-observer.8-release-diagnostic.zip`, is the separately shipped **KMC Removal
Observer** (unchanged from 0.2.16-alpha.2). It is a diagnostic mod that does nothing unless started with its own
command-line request. You do not need it to play.

## Roll back

Close the game, restore your backed-up `KingmakerMountedCombat` folder (for example 0.2.16-alpha.2 or 0.2.15), and use
saves made before this alpha. A Horse Trip fact you removed with the repair section stays removed.

## Testing

- **Offline only.** The release gate, packages and their identities are recorded on this GitHub release and in the first
  section of `CURRENT.md` on `main`. The release tag points to the commit that built the packages.
- **Not tested in the game:** startup, and every row of the playtest checklist above.
