# Barding, Sprint 02: the list on the page, and whose suit it is

Two changes on top of [Sprint 01](SPRINT-01-PROOF.md). `fitting`: the finished list in the inventory. `custody`: the suit survives whatever happens to
the animal. (Ordinary play offers suits since Sprint 06.)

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

## Custody (`BardingCustody`)

The game keeps a worn item in the party inventory, marked with the slot that holds it. A retraining strips the owner and not the animal, and then destroys the
animal: the suit stays marked as held, and nobody can reach it (runs `barding-retrain-01` and `-02` of Sprint 01 have that record).

| Event | What the game does | What happens to the suit |
|---|---|---|
| Level or rank | The feature that grants the animal is switched off and on: `SetMaster(null)`, and the same animal is given back at once | Nothing: a passing renewal (`Feature.IsReapplying`) is no farewell |
| A retraining given up, reserve, detachment, area change | The same animal goes on | Nothing |
| Growth and its end | Size only | Stays on |
| Another shape | `UnitBody` switches the slots off and on | Stays on, gives nothing meanwhile, and its numbers once afterwards |
| It collapses | The game wakes it when the fight is over | Stays on; its numbers once |
| It dies, Death's Door switched on | The first death leaves it at Death's Door; the game wakes it after the fight | The same |
| It dies for good | Nobody wakes it. The game's next rest raises the animals that carry its rule for that (`AddResurrectOnRest`): every companion animal of the game, but **not this mod's Horse and Riding Dog**, which were made without it long before barding. Those wait for a revival spell | Stays on while it lies dead, through the rest and through a save and a load too; its numbers once |
| Retraining, loss of the class, another animal | `UnitDescriptor.SetMaster(null)`, then the animal is destroyed | The very suit is back in the bags before the two are cut apart, with a message |
| A hired companion is dismissed | The owner's slots are emptied, the owner is destroyed | The same |
| A story companion leaves | `Player.Unrecruit` moves owner and animal with all their gear | The game's own transfer: they keep it, and have it when they come back |

Only suits of this mod, and only out of the party's own inventory. Nothing is created, copied or raised from the dead.

## Removing the mod

`MountedRemovalPreparation` names every suit it knows of: in the bags, worn, in the shared stash, on a merchant's table (sold out or only remembered by
it, too: the game writes that as well). What it cannot read counts as not clean. The scan of the written save stays the last word.

## How it is tested

- `barding-fitting` (native plan, [NATIVE-PLAN-ENGINE.md](../cavalier/NATIVE-PLAN-ENGINE.md)): the exchange cancelled and agreed to, a question
  answered too late or while the window closes, portraits, the window opened again, a long list, a tooltip, a smaller interface, and a young animal that nobody rides.
- `barding-custody`: one marked suit (the game's own +1) goes through
  every row of the table above but the falls, the dismissal, the story companion and the area change, beside two plain ones, one of them on a second rider's dog.
- `barding-fall`: a Horse, a Riding Dog and a Bear are brought down three times each by an enemy's own hits: collapsed, dead at Death's Door, dead for good. The plan orders the hits,
  the game's own rest and, for the Horse and the dog, which a rest leaves dead, the call of the game's revival spells; the waking is the game's. Afterwards each is ridden again in the same suit.
  Two things the first reader did not know, and refused a sound record for: an animal strikes back at its attacker by itself until it falls, and with the game's weak criticals on the party an enemy's critical multiplies
  the dice and not the bonus. The reader knows both now, for that animal and that enemy, and for blows at the party, reckoned one way in the whole run. Both verdicts are in the pull request.
- `bearboar-bear-savedead`: saved with the Horse dead in its suit and a second suit in the shared chest; a fresh process loads it, sleeps, revives the Horse by the call of the game's spells, takes the suit off and fetches the other.
- `bearboar-bear-savesuit`, loaded with its pair carried on: the rider goes to another area by the game's own call, and both animals are looked at there.
- The dismissal runs the game's own `Player.DismissCompanion` and the story companion its own list of those who left, both offline (`tests/MountedInteractions/Barding.cs`).
- `barding-beside`: the same page beside Call of the Wild alone, which uncovers it: ordinary armor, the exchange and the way back, a slot locked while the question stands, dragging, and both views of the one slot.
- `barding-retrain`: the loss of Sprint 01, now with the suit back.
- `scripts/Test-BardingFitting.ps1`, `scripts/Test-BardingCustody.ps1`: the readers against made-up faults, and the rules with the installed game's own classes.

Who may wear a suit is in [Sprint 01](SPRINT-01-PROOF.md) and `BardingWearerPolicy`; all twelve animals and nine refused cases are asked with the game's own classes. The
rule only looks at animals that exist: it makes none, so a missing animal has no list, and one that waits elsewhere takes no suit. In the capital the
companions who wait there are in the game's own row of portraits, and so are their animals.

The game's inventory has no menu command that puts an item on; clicking, double-clicking and dragging are all there is.

Commit, machine and result of every run are in the pull requests.
