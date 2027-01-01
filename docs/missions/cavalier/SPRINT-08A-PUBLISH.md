# Sprint 08A · Publish the Cavalier

Branch `codex/kmc-cav-08-publish`, with all six orders and the corrections of 07B. Offline work only: nothing here has run in the game.

## How the game reads its classes

- `ProgressionRoot.CharacterClasses` is the one list. Character creation and mercenary hiring (`CharBPhaseClassInChargen`), level-up and
  retraining (`CharBPhaseClass`), the controller screens (`CharGenClassPhaseVM`) and the loading-screen warm-up read it each time they fill.
- `SelectClass.Check` asks only `MeetsPrerequisites`. The archetype toggle asks the class's own `Archetypes`, then the progression data.
- Membership has rules of its own: `ApplyClassMechanics` gives the favored-class hit point and the full first hit die only to a listed class,
  and the class lines of the character sheet (`UIUtilityUnit.GetUnitClasses`, `CharSheetCommon`) list only listed classes.

- `BoonLogicPartyBuff.GetCharacterClass` draws the class of a random dungeon boon from it, and the save keeps that class.

So the narrow way in is the exact append-only lease the lab runs have used since Sprint 01. A few patches keep these uses right.

## The public offer

- `CavalierClassService.OfferedInOrdinaryPlay` is the one switch. It is off in every commit of this branch.
- `CavalierClassService.Offer` runs every frame while the services are on; once the class is offered that is one lookup. It offers the class when
  every order has its abilities, the graph and its identities validate, the borrowed native blueprints fit, and every patch the class needs is
  in place. A refusal leaves the array itself in place and is logged once per reason.
- Each frame it checks that the list the game reads now holds the class exactly once and no other class with its identity, and it looks up one
  registered identity, so the whole graph of 151 about every 2.5 seconds at 60 frames. If something is wrong the offer ends in that frame, in the old and in the
  current root. Foreign entries and their order stay. An entry that another mod puts back without an offer goes in the same frame, each
  time; only the next offer waits, at most 30 seconds after the last.
- **An open level and a switch-off or unload.** Both are refused while an open level belongs to a character who owns or has chosen anything of
  the mod. The switch-off takes the mod's entries out of the game's lists, and the native commit would then drop a choice that needs them
  without a word and still apply the level. That can be a choice of the game itself: the native "Continue" of a companion class admits the
  mod's horse only through the entry the mod adds to Call of the Wild's list. So ownership decides, not the choice. `CavalierLevelSessions` asks the screens themselves: the mouse window and
  the five gamepad contexts clear their session when they close. The session in `UIAccess`, which survives a cancel, is not asked.
- **The mod manager's own setting.** Unity Mod Manager (read in the installed 0.33.0) writes `Enabled` before it asks the mod and saves it at
  exit. After any refused switch-off `Main.OnToggle` sets it back, or the next start would skip the mod and its saves.
- **An open level when the offer ends for another reason** (a lost patch, a rewritten list). Nothing waits, because the mod's feats stay. The
  two reads in `ApplyClassMechanics.ApplyHitPoints` include the selected Cavalier in their own view of the class list.
  The level completes with its 11 hit points. Other classes see the original array.
- **Class rows from an earlier offer.** The mouse window builds its rows once and keeps them, so a withdrawn class stayed selectable and a new
  offer stayed invisible. Each change of the offer empties both selectors; the game builds them again when they are next filled. The native
  check asks only for prerequisites, so a patch of `SelectClass.Check` refuses a new Cavalier level without an offer. The choice a player
  has already made is the same action object at every replay and at the commit, and stays valid. Both screens give up the earlier class,
  archetype and feats before they ask, so a click on such a row is stopped at the screen (`CharacterBuildController.SetClass`,
  `CharGenClassPhaseVM.OnSelectorClassChanged`): everything chosen stays, and the screen shows the earlier class again. A gamepad screen that is open when the
  offer begins shows the class the next time it opens.
- **Only our own class.** These patches, and the one for the dungeon boon, know the class by the object this mod registered, never by its
  identity. A foreign class with that identity keeps the Cavalier from registering and stays fully usable itself.
- The dungeon boon uses a local view that excludes the Cavalier. The native draw gives the same class as before.
  Neither hook writes the global list, so an exception or nested draw leaves other mods' changes intact.
  `HideIfRestricted` would also keep the class out, but it would hide the reason why a character cannot take it.
- Switching the mod off, a session stop and an unload withdraw the class. If that fails, the switch-off or unload is refused, as before.
- A guarded automation run never uses the public offer. It keeps its own private lease, because every earlier scenario checks that the list
  starts without the class. A manual review session does use it. **08B needs a scenario for the public route.**

## Patches only the Cavalier needs

`CavalierPatchPolicy` is the one rule for them. Twenty-four registrations (class list, class rows, Challenge, Tactician, charge, bonus feat, Lion, Cockatrice, Paw) go through
`PatchCavalier`, and the transpilers go through `CavalierPatchPolicy.Change`. Where another mod changed the method, it stays as it is. One log line
names the method, the cause and the patches already on it. The class is then not offered, or is withdrawn if it was, with the method as the
reason. Saved Cavaliers load with what remains. When the method fits again, the class returns.

- Harmony runs a transpiler again for every later patch of the same method. A misfit therefore never fails the other mod's patch either.
- The attack roll carries two patches, registered one after the other: first Mounted Combat's own defense, which must fit, then the Cavalier's charge
  bonus, which may be left out. Another mod's strict check of the same place meets the game's method, not one the Cavalier changed, and stays.
- Every other patch keeps the old rule: if it does not fit, Mounted Combat does not start.
- **Patches that depend on each other form a group.** If one is lost, the others are taken back.

| Patches | Rule |
| --- | --- |
| Tactician, eight | Group. Alone, one could leave a lent feat on the character while a level or a retraining is applied, and the same feat chosen for good was lost. Without the group nothing is lent. A share in a save gives its feat back before any feature turns on: the Sacred Huntsmaster's class feature would otherwise copy it to the pet first. |
| Bonus combat feat with a second choice, two | Group. One refuses a feat, the other keeps the choice open. The refusal alone could end a level without the feat. |
| Charge damage, one | It also takes Transfixing Charge's extra roll back from a target immune to critical hits. Without it there is no extra roll. |
| Steal Glory's native answer, one | Without it the native attack and the order's own would both come. The order then gives none. |
| Charge armor; charge attack bonus | Independent: each only adds its own bonus. |
| The two saving throw origins of the Lion | Independent: each names only the saves it rolls itself. |
| Danger Ward | One transpiler with two places, both or neither. |
| Demoralize, Challenge interruption | Independent: without it the Braggart's bonus never applies, or the native interruption rule stays. |
| Class list while a level is applied; new choice of the class; its rows with mouse and gamepad; dungeon boon | Independent. Without either the class is not offered. No offer, no open level to protect. |
| Order of the Flame | Has no such patch. |

- The gate refuses a `PatchExact` line that names a Cavalier or Tactician hook, so a later order cannot forget the policy.

## What a player sees

- Icons are borrowed from native facts, as the orders do: Smite Evil for Challenge and its mark, the Vanguard's Tactician for both Tactician
  forms, the martial weapon proficiency, Burst of Glory for the order choice, the Basic Feat selection for the combat feats, Charge for
  Cavalier's Charge and the Gendarme. Since alpha.4 each order shows its own embedded picture
  (`assets-source/cavalier-orders/manifest.json`); a picture that is missing or cannot be read is named in the log, and that order shows the icon of its own
  Challenge modifier, as all six did before. The class shows the mod's horse.
- Every pool has the name and icon of the ability that spends it, or of the feature that holds it.
- The class and order descriptions are final, Flame's too. They say nothing about later versions.
- The character sheet keeps what grows in one row (Challenge, Tactician, Banner, the charge) and shows proficiencies, order and mount beside the
  class, as native classes do.
- **Two class tabs showing one pick.** The game files a chosen feat under its selection and its class level. Fighter and Cavalier shared the
  fighter's selection, so a fighter 6/cavalier 6 saw both level 6 feats in both tabs. `Gendarme.CombatSelection` is now the class's own
  selection (`CavalierCombatSelection`). It asks the fighter's live selection every question, so the legal feats are the same, also those
  another mod adds later. One character follows one path, so the base path uses it too; no second identity was needed.

**A second choice with nothing left.** A combat feat with its own list (Fencing Grace) is offered only while something in that list can be taken.
If another choice of the same level takes the last entry, the level stays open and the player goes back. Order of the Sword had this rule; it
now belongs to the class's combat feat selection, and both bonus choices share it.

## Removal protection

The live check read features and class levels only. A mark on a foe, a ward or shared feat on an ally, a toggle lent by a ward, a pool, or a
native condition that a Cavalier ability caused was found only in the written cleanup save, after the pair had been dismounted. The check now
names all of them first: one line for each creature in the message, and the whole list in the mod log.

A second gap was in no live state at all. The native action bar saves the name of every ability it ever placed by itself
(`UnitUISettings.m_AlreadyAutomaniclyAdded` and its toggle twin). `Player.RespecCompanion` keeps those settings, and the Danger Ward toggle is
placed on allies. A campaign would have stayed tied to the mod after the last cavalier was retrained. While the cleanup save is written, each bar
concerned holds a copy of that memory without the mod's abilities its character no longer has. A timeout leaves the result failed. While
the save can still write, the filtered lists stay in place and a second preparation, disable and unload are refused. After the save drains,
each bar gets its original list back with any legitimate additions, unless another service has replaced the list. A refusal before a save
starts releases the lists immediately.

A slot that still shows such an ability is different: it belongs to the player's bar and goes when the character is next selected. The
check names the character and the slot and refuses. A campaign with one save only is refused before anything else, as the game would
refuse the second save.

## Contract map

| ID | Offline evidence (`Test-CavalierCatalog.ps1`, about 10 seconds) | Needs the game |
| --- | --- | --- |
| C08A-1 | The genuine `LevelUpController` takes all twelve class and order paths from 1 to 20. Every level is compared with a table transcribed from the charter: choices, features by displayed name, base attack bonus, saves, class skills, the one class entry and archetype, the mount and its rank, and each pool with its daily or combat uses. Every registered blueprint is reachable from the class; every feature, ability, toggle, effect, choice and pool has a name, description and icon; every text is shown somewhere; every icon donor has an icon in the native dump. The class tabs and rows come from the genuine `UIProgressionLayout` and `UIUtilityUnit`. | The screens themselves: class list, tabs, tooltips, icons, clothes, starting kit, action bar. |
| C08A-2 | Each needed native blueprint missing in turn; each active identity taken in turn; a repeated load; all 184 identities of main `607afd67` unchanged; no reference to another mod. A level open while the offer ends, in three ways, beside a fighter level; the real switch-off (`CompositionRoot.SetEnabled`, the class service and the companion service with its lists) during a level 6 and a level 8 with Mounted Combat as bonus feat, base class and gendarme, completed and canceled, and with the native Continue choice of a companion class; the mod manager's switch; class rows kept by a screen, and clicks on them; a foreign class with our identity; a rewritten, doubled, copied or imitated list; a lost Tactician patch with a share new and saved. The offer: refused with one log line for an unfinished order, a changed graph, a taken identity and a changed native table; kept through a rewritten list and a reload; withdrawn exactly; left out, withdrawn and restored beside a mod that changes a patched method before or after us, through the product's own registration. On a genuine level-up preview: order reversed and restored, Gendarme on and off, another class and back, fighter/cavalier both ways, commit equal to preview. New character, level-up and retraining list the class once; an animal companion cannot take it. | The installed mods beside it (Q12), in their real load orders. |
| C08A-3 | All facts, choices and spent pools of each level 20 path written and read back by the game's serializer settings while the class is not offered. The removal check names each of them, and each registered blueprint alone on a stranger; the whole live check refuses a benched cavalier and an ally under his ward. The genuine boon draw at 60 stages with and without the class. The cleanup save of an action bar, and the bar afterward on each way out; a slot that outlived its toggle. | A real save, a real retraining, a refused and an accepted removal preparation. An area effect still in the world is found only by the scan of the cleanup save. |

The level records use real facts, statistics, pools and selections. Only the native components that grant something are activated, and the
Braggart's feat; the mount's unit is recorded, not created. What an ability does in play has its own gates.

**What some cases do not prove.** The mercenary case is character creation with the same class list; the unit is not a custom companion, so
hiring, its cost and its starting kit are open. The saved level 20 owner is his facts, choices, resources and action bar written with the
game's serializer settings, not a whole campaign file. The real switch-off is run without the world's own teardown (pairs, saves, controls),
which needs a running game. The class rows are shown to be emptied; that the window then draws them again is the game's own
code: after a rejected click a copy of it runs here without the engine, and the look on the screen is open. The companion class with Continue is a stand-in with the same native
selection, choice and list; Call of the Wild itself is not loaded. The mod manager's setting goes through its own property, callback, save
format and reading code in memory; its window and its file are not used.
The 184 old identities prove that the names continue, not that an old save loads.

**An unfinished order.** The table holds all six orders and the gate reads which of them the product has. Before the merge it reported Order of
the Flame as `INCOMPLETE=1`, established 200 of the 240 records and exited with 3. With Flame merged it establishes all 240, without a change
to the gate. The product itself refuses the offer while an order has no module.

## Decisions

- **The class is last in the list**, after the native classes. The exact lease only appends; sorting would mean rewriting the array.
- **The mod's horse as class icon.** No native class or archetype has an icon, and no native screen asks for one.
- **Lion and Cockatrice** now name their level 1 entry as Sword, Shroud and Paw do: "Challenge: Order of the ...".
- **One selection for both paths.** The reserved identity says Gendarme; its comment now says that the base path uses it too.
- **No class because of one lost patch.** A Cavalier without, say, Danger Ward's reroll could be played, but not honestly offered.
- **Two Armor Focus feats at the same class level.** The game files the second step of such a feat under the feat's own shared selection, so
  both class tabs show the first armor type; any two native classes with the fighter's feats do the same. Both feats always worked. Repaired for
  characters with a Cavalier level (KI10A2, `CavalierClassTabs`): of the picks filed there, a tab takes the one whose learned feat names that
  class as its source, as the game itself does for feats with a parameter. Other characters see what the game shows.
- **The 30 second wait** applies also when another mod drops the class from the list, so two mods never fight over it every frame.

## Deliberate breaks

Each rebuilt, each failed the named check, each restored: a blank name; a placeholder sentence; a missing icon; an icon donor without an icon; Cavalier's
Charge at 4; the second order ability at 9; the Challenge pool one level late; a wrong order skill; the base picks filed under the fighter; a
changed old identity; the offer ignoring an unfinished order; the offer ignoring a lost patch; the patch policy removed; the removal check
without buffs and toggles. After review 1: the open level not listed, or the list not given back; lent feats not inert; the group not taken back;
the extra charge roll or Steal Glory without its patch; a doubled entry, a foreign twin, a taken identity or a replaced root overlooked; the boon
seeing the class; the action bar's memory not given back, or its live list filtered; a stale slot not named; Knight's Challenge granted
empty; a combat use not renewed. After review 2: a switch-off that ignores an open level; a canceled level counted as open; an old row that admits
the class; an accepted choice forgotten; rows kept; stray entries left until the next offer; a lent feat left until the buffs turn on; a
used-up second choice offered, or dropped when another choice used it up. After review 3: a Continue choice overlooked; the manager's setting
left off; a late click passed on, with the mouse and with the gamepad; the class known by its identity. After review 4: the gamepad arrows left on the
withdrawn class; a redraw that does not happen. A duplicated identity, Greater Banner at 15 and an exchanged order ability never reach
the table: the registration itself refuses them, and the gate fails with that message.

## Not done here

No version bump, package, release or tag. No run in the game. The scenarios and readers are 08B.

`Test-MarkerOwnershipContracts.ps1` fails one check on this branch as it does on main: its reviewed inventory of move commands does not know the
two sites in `MountedPairAttackCommand.NewApproachMove`.
`Test-Harness.ps1` fails one source pin of Sprint 04 (line 6534 expects `return base.OnAction();`, which 04A turned into a result it reads first).
