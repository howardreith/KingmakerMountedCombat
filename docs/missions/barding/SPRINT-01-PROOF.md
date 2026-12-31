# Barding, Sprint 01: one suit from Oleg to the animal and back

What Kingmaker 2.1.7b does with an ordinary armor item on an animal companion, measured before any player gets one. The two suits here
(leather and breastplate) are registered so that a save can hold them, and nothing in ordinary play offers them. Only a test plan puts one
on a merchant's table, in a disposable campaign.

## The native contract

| Step | Method, in call order | What decides |
|---|---|---|
| The slot | `UnitBody.Armor`, one `ArmorSlot` made for each unit | None of the eleven companions' bodies, nor the wolf's, locks it. Two animals of one blueprint have two slots |
| Ask | `ItemSlot.CanInsertItem`: `IsPossibleInsertItems` (lock), `ArmorSlot.IsItemSupported` (armor, wearer not in combat), `ItemEntity.CanBeEquippedBy` | One yes or no for all three |
| The item's part | `ItemEntityArmor.CanBeEquippedInternal`: the blueprint's `EquipmentRestriction` components, then `Proficiencies.Contains` | Our wearer rule is such a component. It is asked when a suit is put on, never when a save is loaded, and only for units of the player's faction in their own shape. For the others the game asks nothing, so the mod's own orders refuse them |
| Active | `ItemSlot.Active` | Not part of the question: an inactive slot takes a suit and gives none of its numbers. The mod's orders refuse it |
| Put on | `ItemSlot.InsertItem`: an item already there goes back to the party inventory, then `OnDidEquipped` and `RecalculateStats` | Armor bonus, check penalty on Mobility, Athletics and Stealth, Dexterity limit, speed |
| Take off | `ItemSlot.RemoveItem` if `CanRemoveItem` (not in combat, not locked): `OnWillUnequip`, then the holding slot is cleared | The item never leaves the party inventory: a worn one is the same entry with a holding slot |
| In the window | A double click on a stash row: `InventorySlotsController.TryEquipItem`, `CharDoll.EquipItem`, the first slot that takes it | Out of combat a refusal says nothing. Only the combat refusal has a message |
| Trade | `VendorLogic.AddForBuy` / `AddForSell`, `Deal` | Price from the item's cost and the merchant's modifiers. A merchant with a shared table shares it with every unit of that table |
| Retraining | `Player.RespecCompanion` strips the retrained unit's own slots, rebuilds it, then releases and destroys the old pet | The pet's slots are not stripped |

A refusal has four different sources, and the plan's record keeps them apart (`asks`): the lock, the kind or combat, the wearer rule, the training.

## How it is tested

The plan step `barding` ([NATIVE-PLAN-ENGINE.md](../cavalier/NATIVE-PLAN-ENGINE.md)) drives the game's own trade and inventory windows. Before each click it asks the
game's pointer test what lies on top at that place, and it does not click a control that something covers. The trade is made with Oleg's own unit and his own
table, but in the test campaign's hall and not in his trading post; the plan puts the suit on the table.

- `barding-horse`: bought, refused, worn, ridden, exchanged, sold, taken off.
- `bearboar-bear-savesuit` and its loading run: saved on the Horse; in a new process off the Horse, onto the Bear, off and sold.
- `bearboar-bear-savesold` and its loading run: the same way before the save; gold, table and animals are as saved.
- `barding-retrain`: what retraining does to a worn suit.
- `scripts/Test-MountedInteractionBehavior.ps1 -Scenario Barding`: the wearer rule with the installed game's own classes, all twelve wearers and nine cases that are refused.

## The narrow fix

While the inventory shows an animal, the game lays a drawing over the equipment page (`Inventory.Placeholder`). The slot below it is active, unlocked and
takes armor, but the pointer test meets the drawing first, over the slot and over the stash. So the slot is **unreachable, not locked**.

`BardingInventoryPanel` puts a list on that drawing: one of the game's own buttons for what the animal wears, one for each suit at hand, or the reason
instead. `BardingEquipment` judges each order again when it is carried out and then uses only `ItemSlot.InsertItem` and `RemoveItem`. An order counts only for
the list it was given on, and only while the animal still wears what it wore then. Armor that is not barding stays on, and no suit takes its place: the list could not put it back. If another mod takes an identity later, a suit at hand goes on nobody, and one that is worn still comes off. The list is a child of the
drawing, so it is not there where the drawing is not (humans; a mod that uncovers the page). It needed no patch of its own: the mod already follows
`CharacterScreenController.SetupInfo` for the Rename button. Nothing shows until the party owns a suit or the animal wears armor.

## Results

A Horse of level 2 in a campaign with this mod alone. Commit and machine of every run are in the pull request.

| | AC / touch / flat-footed | Dexterity | Speed | Mobility / Athletics / Stealth |
|---|---|---|---|---|
| Bare | 18 / 11 / 16 | +1 | 50 | +1 / +3 / -3 |
| Leather, ridden or not | 20 / 11 / 18 | +1 | 50 | +1 / +3 / -3 |
| Breastplate | 24 / 11 / 22 | +1 | 40 | -3 / -1 / -7 |
| Bare again | 18 / 11 / 16 | +1 | 50 | +1 / +3 / -3 |

| ID | What was seen | Limit |
|---|---|---|
| BD01A1 | The slot of a bare Horse is open, unlocked and empty, a human's holds armor. Dog and Riding Dog of one party have two slots; a suit on one leaves the other bare | The two dogs with the installed game's own classes, not in a running game |
| BD01A2 | Leather for 40 gold: the window shows -40 and 2000, then 1960, as the party has; one suit fewer on the table, one more in the bags. Put on by one click on the list, ridden, dismounted: same numbers, same suit | Oleg's unit and table stand in the test campaign, not in his trading post. The plan stocks the table and grants the training |
| BD01A3 | A human and a Horse without the training are refused and nothing moves. The exchange returns the leather. Saved with the suit on the Horse and loaded in a new process: the same suit on it, AC 20, 1960 gold. Off the Horse, on the Bear (AC 19 to 21), off, sold for 10: 1970 gold, no suit in the party, that one on the table. A second game saved after the sale and loaded: the same 1970 gold and the same suit on the table | A summon only with the installed game's classes. The second reopening follows a sale of its own game, not the sale made after the first load: the harness lets a loading run load once and write nothing. A save keeps of a sold suit only its kind and number on the merchant's table (`LootEntry`), so nothing of the item's earlier life can be in it; that is checked with the game's own classes |
| BD01A4 | Breastplate without training: the slot is open, the kind right, the wearer allowed, only the training is missing. With it: -4 on the three skills, no change to the attack bonus of the bite or either hoof, speed 50 to 40. Retraining: the suit stays held by the animal that is gone; the party cannot reach it | Attacks as bonuses, not as rolls in a fight |

## Verdict: NARROW FIX

The ordinary slot carries real armor for an animal, with right numbers. Three things have to be added, each small:

1. a control on the page, because the game covers its own (a first form is here; Sprint 02 finishes it);
2. the suit has to come back when the game replaces the animal (Sprint 02, before any suit can be bought);
3. speed: the game takes 10 feet from 50, the rule wants 15 (Sprint 03).

Open risks: a mod that uncovers the page (then its slot and our list have to agree), and the training, which no animal has in an ordinary campaign yet.
