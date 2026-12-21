# Mr. Bard's Kingmaker Mounted Combat 0.2.23

## Mounted vendors and kingdom management

- **Click a merchant once.** Your mount carries you into reach and the game starts the conversation. You can trade as usual. Move away before reaching the merchant to cancel the interaction.
- **Click the throne-room table icon once.** The mount approaches and kingdom management opens. Exit returns eligible riders to their mounts, including after a settlement visit.
- **Save and reload in management.** You can save again before leaving. Moving Mount / Dismount to another slot or removing it now survives those saves even with toolbar autofill enabled.

## Other changes since 0.2.22

- Real-time combat now uses the mounted ranged attack penalty. Moving more than one move action in the last six seconds of combat gives a −4 penalty. Mounted Archery reduces it to −2. Pausing freezes the clock.
- The cinematic dismount notice stays in the battle log.
- Cavalier remains unavailable for character creation.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. Use Unity Mod Manager 0.31.1 or later. Extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.23-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and check that Unity Mod Manager shows version 0.2.23.

The mounted save format stays at schema 4. Older versions ignore the new real-time movement history. **Downgrading to 0.2.22 while in kingdom management can leave a pair dismounted.** Use your pre-upgrade save to roll back.

## Verification

The [interaction tests](MOUNTED-KINGDOM-VENDOR-HANDOFF.md) passed in Kingmaker 2.1.7b on disposable campaigns with instrumented builds. They covered the Honest Guy's shop, cancelling an approach, the throne-room table, Exit, a settlement visit, saving twice in management, cold reloads and toolbar placement. Real-time Mounted Archery has offline coverage and still needs gameplay verification. See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
