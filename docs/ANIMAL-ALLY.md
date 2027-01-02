# The Horse and the Riding Dog with the feat Animal Ally

**Not released. Checked outside the game only; not yet played.** What was run, and what was not, is in [Checks](#checks).

Animal Ally is a feat of the mod Call of the Wild. It gives a character of a class without an animal companion one of its own. Mounted Combat now adds its two
mounts to that feat's list:

| The feat offers | From |
|---|---|
| No companion, Dog, Ekundayo's wolf, Leopard, Wolf | Call of the Wild |
| Riding Dog, Horse | Mounted Combat |

So a human Wizard of level 5 can take the feat, choose the Horse and ride it. Up to 0.3.10 the Riding Dog was offered there, the Horse was not.

## What a player needs to know

- **The feat's rules stay Call of the Wild's:** character level 4, Skill Focus (Lore Nature), no companion yet, no class or archetype that brings one. The companion's
  rank is three below the character's level (rank 2 at level 5, which is a companion of level 3); Boon Companion helps as it does for the feat's other animals. Share Spells comes with the feat.
- **The feat's description names only leopard, dog and wolf.** That text belongs to Call of the Wild and is left alone. The list itself is what counts.
- **Who can ride what** is the same as for these animals from any other source: Medium and Small characters ride the Horse, Small characters the Riding Dog.
- **Whoever already has an animal from this feat keeps it.** To change it, retrain the character.
- **A save with the Horse or the Riding Dog needs Mounted Combat,** whichever feat or class the animal came from ([removal](CURRENT-SUPPORT.md#which-campaigns-need-kmc)).
- Without Call of the Wild there is no Animal Ally, and nothing changes. Mounted Combat does not need that mod.

## Rule

`HorseCompanionBlueprintService.AnimalAlly.cs` looks once, at registration, after the mod's two companions exist:

1. The feat is known by its id, `cdf20424f0ed4e70bc80fd35bfc8a65e`. Both of the game's registries must hold the same single object there, and it must be a feature list.
2. Its options must be sound: none missing, without an id or repeated, no other object under the ids of this mod's companions, and the game's own Dog among them.
3. Whichever of the two companions is missing is put behind the options found, Riding Dog first. An option that is already there is not added again.

Only the list's `AllFeatures` is written, and by nothing else in this mod: the searches for lists with the stock Dog and with the combat feats both leave it out. If one of these conditions fails, the log names it and the list stays as it was; everything else in the mod works. The same holds if
another mod changes the list later: that is reported and never overwritten, and it does not stop Mounted Combat from being switched on or off. Switched off, the
list is exactly what it was before, unless another mod has changed it.

The general search for lists with the stock Dog, which brought the Riding Dog there until now, leaves this list alone, so nothing is added twice. The lists of the Ranger, the
Paladin, the Cavalier and all other classes are handled as before.

## Checks

Offline, 1 and 2 January 2027, on a build from this branch (DLL SHA-256 `0082c25d…`), with the real registration and switch of the mod on stand-ins for the game's and Call
of the Wild's blueprints. None of this is a run of the game.

| Check | Result |
|---|---|
| `Test-AnimalAllyRegistration.ps1`: options and their order, switching off and on, faulty or later changed lists, no Call of the Wild, undoing the registration, an open level-up | 39 of 39 |
| The same before the change (code `c24da019`, 37 cases then) | 6 of 37. Six of the failures show the missing Horse; the other 25 only ask for messages or code that this change adds |
| `Test-MountedShieldSelectionRollback.ps1`: switching while another mod has changed a list | 76 of 76 |
| `Test-RangerCompanionAdmission.ps1`: the Ranger's list | 93 of 93 |
| `Test-AllyPlan.ps1`: what the game runs may do and what their readers accept, on written samples | 112 of 112 |
| `Test-MountedInteractionBehavior.ps1`, all scenarios | 666 of 666 at `b5229662`; to be repeated on this build |
| `Test-CavalierPlan.ps1`: the native plans and their readers | short mode 4864 of 4864 at `b5229662`; the whole gate is pending |
| `Test-Tiers.ps1 -Tier Fast` with the tests of this change | pending |

**Not tried in the game, so unproven:**

- a human Wizard 4 without an animal who takes Animal Ally and the Horse at level 5 and rides at once: the decisive case;
- rank and the Horse's upgrade with and without Boon Companion, and Share Spells;
- the Halfling with the Riding Dog, and Call of the Wild's own Dog as the comparison;
- changing the animal by retraining, or cancelling before the choice is made;
- loading a save with the mounted Horse in a fresh game, and a later class that continues the same animal;
- an old save with a Riding Dog from this feat: no test save of that kind is known, and the contents of the saves were not searched;
- the game with Mounted Combat alone.

The first three are written as runs of the game's own level-up, `ally-horse`, `ally-dog` and `ally-controls`
([engine](missions/cavalier/NATIVE-PLAN-ENGINE.md)); they need Call of the Wild. The others are not written yet.
