# Barding, Sprint 02: the list on the page, and whose suit it is

Two changes on top of [Sprint 01](SPRINT-01-PROOF.md). `fitting`, this one: the finished list in the inventory. `custody`, the next: the suit survives whatever
happens to the animal. Still nothing in ordinary play offers a suit.

## The list (`BardingInventoryPanel`)

- It shows when the inventory shows an animal of the party, and a suit is worn by it or lies unworn in the bags. Otherwise it is not there.
- One row for what the animal wears, one for each spare suit, each with the item's own icon and the game's own tooltip. A long list turns pages.
- A suit in place of another one is asked for first, in the game's own confirm window. "No" changes nothing.
- An order counts only for the list, the window, the animal and the owner it was given for (`BardingTicket`): away to another portrait and back is a new
  list, and an old question then changes nothing. `BardingEquipment` judges it again when it is carried out: a fight, a lock, another shape, another suit
  by now, a suit somebody else took, an animal that no longer goes with the party, or a game that is saving or loading each refuse it, and nothing has moved.
- After an order the list makes itself again and has the game's stash, slots and numbers read again. It does not have the whole page filled again: Call of the
  Wild releases one lock of a slot each time that happens.
- The list ends the moment its window starts to close (the game counts the page behind it as open for another 0.4 seconds), and with the services when the mod is switched off.
- A row that cannot be used says why.

Where another mod uncovers the equipment page, the slot itself can be used. Then a button "Barding" at the left end of the name
line lays the list over the page and "Back to the equipment" takes it away again; both show the same slot. Only there does a suit take the place of armor that is
not barding, after the same question by its name: the player can put that armor back on in the game's own slot. The list never takes such armor off by itself.
In the game's own slot the game's own rules hold; there is no question there, as for a human. The suit itself says who may wear it, so that slot refuses an
animal that is not with the party too. The game asks that before it puts a suit on, and for its tooltips and highlights, but not
when a load ties a worn suit to its slot again: one that is worn stays on elsewhere and through a load.

## How it is tested

- `barding-fitting` (native plan, [NATIVE-PLAN-ENGINE.md](../cavalier/NATIVE-PLAN-ENGINE.md)): the exchange cancelled and agreed to, a question
  answered too late or while the window closes, portraits, the window opened again, a long list, a tooltip, a smaller interface, and a young animal that nobody rides.
- `barding-beside`: the same page beside Call of the Wild alone, which uncovers it: ordinary armor, the exchange and the way back, a slot locked while the question stands, dragging, and both views of the one slot.
- `scripts/Test-BardingFitting.ps1`: both readers against made-up faults, and the orders with the installed game's own classes.

Who may wear a suit is in [Sprint 01](SPRINT-01-PROOF.md) and `BardingWearerPolicy`; all twelve animals and nine refused cases are asked with the game's own classes. The
rule only looks at animals that exist: it makes none, so a missing animal has no list, and one that waits elsewhere takes no suit. In the capital the
companions who wait there are in the game's own row of portraits, and so are their animals.

The game's inventory has no menu command that puts an item on; clicking, double-clicking and dragging are all there is.

Commit, machine and result of every run are in the pull request.
