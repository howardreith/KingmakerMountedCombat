# Direct control of a pair: mouse, keyboard and pad

Remediation II, KI06C, 31 December 2026. Unreleased. **Checked offline in the game's own rules only. No game was started and no real pad has ever been used in this project.** The table gives the calls the game's pad code makes; it cannot certify a
device, its buttons, the pad's action bar or any screen size.
Scenarios: `tests/MountedInteractions/Stick.cs`, run by `scripts/Test-StickScenarios.ps1`, with the [verdicts on released main](evidence/known-issues-2/stick-scenarios.txt): 13 of 66 fail there.

## Repaired

1. **With a pad a mounted pair could not attack.** The game keeps the selection in another place when it is played with a pad (`UnitSelectionManager`). The mod asked the mouse's, found nobody and answered "select the rider of this pair to attack"
   although the rider was selected. Stop and Hold did not halt the pair either. The mod now asks for the selection the game itself uses (`NativeSelection`). One place still reads the mouse's on purpose: it counts the selected units at the opening of a
   turn-based fight exactly as the game does.
2. **The stick broke off a charge.** Pushed while the pair charges, the stick ended the animal's part and drove it away without a strike. A pair's charge cannot be called off by a click, and now not by the stick either.
3. **A pair stood still while a companion led with the stick.** The party gets a new walk several times a second. The mod halted the animal at each of them, so it had to wait its turn in the party again and never set off. Outside turns a new walk
   now replaces the one under way without a halt, as for anybody on foot. Repeated mouse clicks no longer make the animal stutter.
4. **The animal's AI switch in the pad's party window threw the rider off** in a turn-based fight, and so did the window's switch for all when it turned the AI on. The animal's switch is now its rider's, as it has been with the mouse since alpha 8.

## The stick and a charge

The game reads the stick only outside a fight, so the two meet only when a charge opens one.

| The stick is | Mounted | On foot, the game alone |
| --- | --- | --- |
| held before the order is given | the charge does not begin; the pair follows the stick | the same |
| pushed during the charge, held or let go | the charge is ridden to its end, one strike each | the charge is broken off, no strike |

Nothing moves after the stick is let go, and a later walk is only that walk. On foot, a stick pushed for a moment during a charge can leave an attack that never starts and holds up later orders. That is the game's own; the mod is not involved.

## The error that repeats while a unit is busy

When the unit that should walk is busy with an ability, the game's own stick code (`InGameInputLayer.UpdateMovement`) queues its order and then uses it as if it had been accepted. It throws once per frame until the unit is free: 40 times in two
seconds at 20 frames a second, **the same number on foot and mounted**. The mod writes no line of its own. Nothing was limited or hidden, because the loop is not the mod's. Afterwards the unit follows at once. A paralysed or prone unit causes no error.
An animal whose rider is busy or paralysed follows the stick.

## Who follows, and who decides for themselves

- A click for the rider, the animal or both moves the pair once. Slow and fast companions keep the party's pace; each has a place of their own. Companions who are not selected stay.
- With the stick, each follower's place is counted by the game without the animals. A follower may therefore be sent to the leader's own place; the game does that on foot too.
- **AI, real time:** the rider's switch counts for the pair. On, the rider attacks and the animal joins in. Off, neither does anything without an order. The animal's own switch reads and sets its rider's. Other companions keep theirs.
- **AI, turns:** the game does not use it for the party's own characters, mounted or not.
- **The animal selected with a pad, real time:** an attack is refused with "Select the rider to attack". With the mouse the click on the animal selects its rider. In turns the animal can be selected and attacks for itself with both.
- After the animal's switch is used, the rider's own mark in the pad's window is refreshed when the window is opened again.

## Not observed

A real pad and its buttons; the pad's action bar, including the look of Mount / Dismount and Charge there; the pad's cursor; screen sizes; frame rates other than 20 (the followers also at 60).
