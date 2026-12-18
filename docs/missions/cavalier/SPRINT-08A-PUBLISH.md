# Sprint 08A · Publish the Cavalier

Draft branch `codex/kmc-cav-draft-publish`, on the Sprint 05, 06A and 06B stack (`a70ed57c`). Offline work only: nothing here has run in the game.
Order of the Flame is not on this branch. It arrives by a merge; nothing here names its contents, and the class cannot be offered without it.

## How the game reads its classes

- `ProgressionRoot.CharacterClasses` is the one list. Character creation and mercenary hiring (`CharBPhaseClassInChargen`), level-up and
  retraining (`CharBPhaseClass`), the controller screens (`CharGenClassPhaseVM`) and the loading-screen warm-up read it each time they fill.
- `SelectClass.Check` asks only `MeetsPrerequisites`. The archetype toggle asks the class's own `Archetypes`, then the progression data.
- Membership has rules of its own: `ApplyClassMechanics` gives the favored-class hit point and the full first hit die only to a listed class,
  and the class lines of the character sheet (`UIUtilityUnit.GetUnitClasses`, `CharSheetCommon`) list only listed classes.

So the narrow way in is the exact append-only lease the lab runs have used since Sprint 01. Nothing is patched.

## The public offer

- `CavalierClassService.OfferedInOrdinaryPlay` is the one switch. It is off in every commit of this branch except the last.
- `CavalierClassService.Offer` runs every frame while the services are on. It costs one lookup once the class is offered. It offers the class when every order has its abilities,
  the graph and its identities validate, and the borrowed native blueprints fit. It asks again after a reload or when another mod rewrote the
  list, at most every 30 seconds. A refusal leaves the array itself in place and is logged once per reason.
- Switching the mod off, a session stop and an unload withdraw the class. If that fails, the switch-off or unload is refused, as before.
- A guarded automation run never uses the public offer. It keeps its own private lease, because every earlier scenario checks that the list
  starts without the class. A manual review session does use it. **08B needs a scenario for the public route.**

## What a player sees

- Icons are borrowed from native facts, as the orders do: Smite Evil for Challenge and its mark, the Vanguard's Tactician for both Tactician
  forms, the martial weapon proficiency, Burst of Glory for the order choice, the Basic Feat selection for the combat feats, Charge for
  Cavalier's Charge and the Gendarme. An order shows the icon of its own Challenge modifier, Flame's included. The class shows the mod's horse.
- Every pool has the name and icon of the ability that spends it, or of the feature that holds it.
- The class and order descriptions are final, Flame's too. They say nothing about later versions.
- The character sheet keeps what grows in one row (Challenge, Tactician, Banner, the charge) and shows proficiencies, order and mount beside the
  class, as native classes do.
- **Two class tabs showing one pick.** The game files a chosen feat under its selection and its class level. Fighter and Cavalier shared the
  fighter's selection, so a fighter 6/cavalier 6 saw both level 6 feats in both tabs. `Gendarme.CombatSelection` is now the class's own
  selection (`CavalierCombatSelection`). It asks the fighter's live selection every question, so the legal feats are the same, also those
  another mod adds later. One character follows one path, so the base path uses it too; no second identity was needed.

## Removal protection

The live check read features and class levels only. A mark on a foe, a ward or shared feat on an ally, a toggle lent by a ward, a pool, or a
native condition that a Cavalier ability caused was found only in the written cleanup save, after the pair had been dismounted. The check now
names all of them first, with the first eight in the message and the whole list in the mod log.

A second gap was in no live state at all. The native action bar saves the name of every ability it ever placed by itself
(`UnitUISettings.m_AlreadyAutomaniclyAdded` and its toggle twin). `Player.RespecCompanion` keeps those settings, and the Danger Ward toggle is
placed on allies. A campaign would have stayed tied to the mod after the last cavalier was retrained. Preparation now forgets, just before
the cleanup save, the mod's abilities that a unit no longer has.

## Contract map

| ID | Offline evidence (`Test-CavalierCatalog.ps1`, about 6 seconds) | Needs the game |
| --- | --- | --- |
| C08A-1 | The genuine `LevelUpController` takes all twelve class and order paths from 1 to 20. Every level is compared with a table transcribed from the charter: choices, features by displayed name, base attack bonus, saves, class skills, the one class entry and archetype, the mount and its rank, and each pool with its daily or combat uses. Every registered blueprint is reachable from the class; every feature, ability, toggle, effect, choice and pool has a name, description and icon; every text is shown somewhere; every icon donor has an icon in the native dump. The class tabs and rows come from the genuine `UIProgressionLayout` and `UIUtilityUnit`. | The screens themselves: class list, tabs, tooltips, icons, clothes, starting kit, action bar. |
| C08A-2 | Each needed native blueprint missing in turn; each active identity taken in turn; a repeated load; all 184 identities of main `607afd67` unchanged; no reference to another mod. The offer: refused with one log line for an unfinished order, a changed graph, a taken identity and a changed native table; kept through a rewritten list and a reload; withdrawn exactly. On a genuine level-up preview: order reversed and restored, Gendarme on and off, another class and back, fighter/cavalier both ways, commit equal to preview. New character, level-up and retraining list the class once; an animal companion cannot take it. | The installed mods beside it (Q12), in their real load orders. |
| C08A-3 | All facts, choices and spent pools of each level 20 path written and read back by the game's serializer settings while the class is not offered. The removal check names each of them, and each registered blueprint alone on a stranger. The action bar forgets only what a retrained character lost. | A real save, a real retraining, a refused and an accepted removal preparation. An area effect still in the world is found only by the scan of the cleanup save. |

The level records use real facts, statistics, pools and selections. Only the native components that grant something are activated, and the
Braggart's feat; the mount's unit is recorded, not created. What an ability does in play has its own gates.

**Order of the Flame.** Its expected level 1, 2, 8 and 15 entries are already in the gate's table. Without its module the gate reports
`INCOMPLETE=1`, establishes 200 of the 240 records and exits with 3. A trial merge of `codex/kmc-cav-07-blaze` (`b37163bb`, not kept) gave 240
records, `INCOMPLETE=0` and exit 0 with no change to the gate.

## Decisions

- **The class is last in the list**, after the native classes. The exact lease only appends; sorting would mean rewriting the array.
- **The mod's horse as class icon.** No native class or archetype has an icon, and no native screen asks for one.
- **Lion and Cockatrice** now name their level 1 entry as Sword, Shroud and Paw do: "Challenge: Order of the ...".
- **The 30 second wait** applies also when another mod drops the class from the list, so two mods never fight over it every frame.

## Deliberate breaks

BREAKS

## Not done here

No version bump, package, release or tag. No run in the game. The scenarios and readers are 08B.
