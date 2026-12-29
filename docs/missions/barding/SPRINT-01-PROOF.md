# Barding, Sprint 01: one suit from Oleg to the animal and back

What Kingmaker 2.1.7b does with an ordinary armor item on an animal companion, measured before any player gets one. The two suits here
(leather and breastplate) are registered so that a save can hold them, and nothing in ordinary play offers them. Only a test plan puts one
on a merchant's table, in a disposable campaign.

## The native contract

| Step | Method, in call order | What decides |
|---|---|---|
| The slot | `UnitBody.Armor`, one `ArmorSlot` made for each unit | None of the eleven companions' bodies, nor the wolf's, locks it. Two animals of one blueprint have two slots |
| Ask | `ItemSlot.CanInsertItem`: `IsPossibleInsertItems` (lock), `ArmorSlot.IsItemSupported` (armor, wearer not in combat), `ItemEntity.CanBeEquippedBy` | One yes or no for all three |
| The item's part | `ItemEntityArmor.CanBeEquippedInternal`: the blueprint's `EquipmentRestriction` components, then `Proficiencies.Contains` | Our wearer rule is such a component. It is asked when a suit is put on, never when a save is loaded |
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
- `scripts/Test-MountedInteractionBehavior.ps1 -Scenario Barding`: the wearer rule with the installed game's own classes, all twelve wearers and seven who may not.

## Results

RESULTS
