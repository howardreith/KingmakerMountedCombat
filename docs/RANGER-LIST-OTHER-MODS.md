# The Cavalier beside Evocation Plus

**Corrected in 0.3.2 and checked offline. Evocation Plus itself has not been run in the game with it.** Independent of the companions (#147) and the charge (#153).

## What a player sees

With Mounted Combat 0.3.1, Call of the Wild and Evocation Plus 0.1.4 active, the Cavalier is missing from character creation, and so are the Horse and the Riding Dog. All
three mods show a green light. With the correction the Cavalier is offered again with his mounts, and a Ranger keeps Sir Maximus and every other companion.

## Cause

Evocation Plus adds its leopard Sir Maximus to every companion list that holds the Leopard, the Ranger's among them. Mounted Combat took the Ranger's list only when it was
exactly one of two: the game's twelve options, or the seven that Call of the Wild leaves. The player's log shows the seven and Sir Maximus. The companion registration refused the
eighth entry and rolled back, and without its mounts the Cavalier is withheld on purpose. That protection stays.

## Rule now

`RangerCompanionOptions` decides once, at registration:

1. A **known list** begins with the complete twelve or the complete seven, by id and in order. Nothing stands between them.
2. Each option behind them is a feature that the library holds under its id, as this object and once. No option comes twice, by object or by id, and none has the id of a Mounted
   Combat blueprint, whether that blueprint was registered or not. It has exactly one `AddPet`, whose animal is registered in the same way.
3. Only these additions are examined. The base options are left alone: some of them are not ordinary companions.
4. **Any other list is kept as it was found too, and the Horse and the Riding Dog go behind it** (after 0.3.9; 0.3.2 to 0.3.9 refused it, and the Horse, the Riding Dog and the Cavalier were
   missing). The log warns once and names the difference. Mounted Combat uses none of these options, so another mod's fault in one of them costs nothing here; the option itself works or
   fails as it would without Mounted Combat.
5. Nothing is added where nothing can be added safely: there is no list, a place in it is empty, or an option in it has the id of a Mounted Combat blueprint. **Then only the Ranger goes without
   the two;** the Horse, the Riding Dog, the Divine Mounts, the three feats and the other classes' lists register as usual, so this list gives no reason to withhold the Cavalier. The log says so as an error.
6. Mounted Combat's feats never go into the Ranger's list, even where another mod put Power Attack and Dodge among his companions. Until the review of this change they did, and Mounted Combat then took its
   own feats for another mod's edit and gave up the Horse, the Riding Dog and the Cavalier.

An option that merely **stands in the list** with an id of Mounted Combat's is one thing. A blueprint that another mod has **registered in the game's library** under such an id is another, and costs more,
as before: one of the Horse's ids stops every companion, feat and Divine Mount of the mod; one of the Riding Dog's only the Riding Dog; the feat's only the feats. The Cavalier is not offered without both the
Horse and the Riding Dog.

What the Horse and the Riding Dog are built from is checked apart from this list, by identity: the game's Mammoth, its Dog and the riding horse. If the Mammoth's or the Dog's animal is missing, has no class
levels, no class or another class than the other, a level of its own or no dying condition, the Horse, the Riding Dog, the Divine Mounts and the feats are not registered, every list is left as it was, and
the Cavalier is not offered. His class itself may still be registered then, out of reach at character creation, so that a saved Cavalier loads. Damage to another stock animal costs only that one choice of the Cavalier's.

The mod keeps the list it found, additions included, and puts Horse and Riding Dog behind it. Every later enable, disable and rollback compares by object. If another mod has changed
the list since, nothing is overwritten and the mod stays on. The same holds for a list that was left alone (rule 5): if another mod has copied the Horse or the Riding Dog into it, from the Druid's list for
example, Mounted Combat refuses to switch off and names the option, because a Ranger could still choose that animal. Once it is gone from the list, switching off works. The separate list `Features` is never written.

The warning names its cause: the base list and the first differing place, or the place of the addition and its fault. A known list is logged as
`Ranger companion options: base=7; from other mods=<name>/<id>.`

**Limits.** A companion that a mod adds after registration is not taken into the capture. Sir Maximus stays a Ranger's companion: he cannot be ridden and is no Cavalier's mount.

The base-only test scenarios still demand the native twelve and Mounted Combat's pair alone. The seven with five additions are also twelve, and are refused there.

| Ranger list at registration | Before | Both mounts on | Off | Base-only check |
| --- | ---: | ---: | ---: | --- |
| Call of the Wild + Sir Maximus (reported) | 8 | 10 | 8 | refuses |
| Native + Sir Maximus (predicted) | 13 | 15 | 13 | refuses |
| Call of the Wild alone | 7 | 9 | 7 | refuses |
| Native alone | 12 | 14 | 12 | accepts |

## Checks

- **Before the change**, main `20f92e96` with the two new lists added to its own test: 354 passed, **16 failed**, all of them for the lists of 8 and 13.
- `chunk7/Test-Chunk7RangerSelectionContract.ps1`: the actual source of the rule, the base-only check and the audit, with stand-ins for the engine's types. 521 passed.
- `Test-RangerCompanionAdmission.ps1`: the compiled mod on the game's own blueprint types, for every row of the table: take the list, on, on again, off, on, another mod's later
  edit, rollback, Horse alone; unsound additions; and the reasons that withhold the Cavalier without his mounts. 103 passed. It does not play the offer of the class itself:
  `Test-CavalierPublic.ps1` does, with both mounts registered and without another mod (1294 passed). Its options with an id of Mounted Combat's stand in the list alone.
- `Test-RangerListRegistration.ps1`: the built mod's whole registration and its own switch, on stand-ins for the shipped blueprints, with each of these changes in turn: nine lists that are kept, six that are left alone,
  five that are copied in later, nine ids that another mod's registered blueprint holds already, and six kinds of damage each to the Mammoth and to the Dog. 41 passed. The Cavalier's own registration is not in it: it waits
  for the game's root there. What a damaged animal costs him is in `Test-CavalierBond.ps1` (550 passed), with the Bear and the Monitor Lizard as examples.
- `chunk7/Test-Chunk7ObservationLifetime.ps1` does not compile, here and on main `20f92e96` alike. Not repaired here.
- The evidence reader of the in-game scenario `horse-companion-blueprint-registration` knew only the time before the Riding Dog and refused today's evidence of main as well. It
  keeps that contract for old evidence and has a second one for evidence that names its captured list: base, additions, both mounts, exact restore.
- Left as found: the reader of the base-only bootstrap runs (`Chunk7NativeBootstrapEvidence.ps1`) still expects thirteen options, though the game-side check has asked for fourteen
  since the Riding Dog. It is older than this change and has nothing to do with other mods.

## Review

Astra (Codex, read-only) reviewed `1a87529a`, `820f93e5`, `f4795fa8` and the release source of 0.3.2. The last two rounds found nothing left in the mod itself, only faults in the evidence
reader and in the release notes; they are corrected.

- **Corrected in the rule:** ids of every Mounted Combat blueprint are refused, not only those of the two companions; so are a destroyed `AddPet`, a blank id, and every feature
  that offers a choice of its own. Ids and names of other mods are shortened in the log.
- **Corrected in the checks:** the base-only check and the audit want Mounted Combat's own Riding Dog object under its fixed id; the evidence reader has a contract for today's evidence.
- **Left, with reasons:** a rollback after another mod's edit would leave removed options in that mod's list. Registration and its rollback are one uninterrupted call, so no mod can edit
  between them. And the bootstrap reader named above.

## Other reports looked at with this list (KI10B, 2026-12-31)

- **Blank level-up window with Dice Roller 0.1.6: Dice Roller's.** The game's `CharacterBuildController.SetupUI` marks itself busy at the start and clears the mark only at its end. Dice Roller
  0.1.6 calls it (`SkillsPhaseSynchronizationService`) when it has seen a first-level character being built. If the window was never opened for that character, the call fails half way
  ([recorded](missions/cavalier/SPRINT-02-CHALLENGE.md)), the mark stays, and every later level-up window of that session is blank. Mounted Combat is not needed for it. The only known way there
  is a character built without the window, which this project's own tests do; no player's way is known, and the pair was not isolated in a run of its own. If it happens: restart the game with
  Dice Roller off. The same call is still in Dice Roller 0.2.1; whether that version can still reach it was not examined.
- **A companion source that points to another character's animal (#169): not reachable by play.** The game writes that link in one place, `AddPet`, and only with the animal it has just made for that
  same owner. A save edited by hand, or another mod that writes the private field, would be needed. No defence was added.
- **Game data rebuilt inside a running game (#169): not reachable by play.** The game reads its library once, when it is first asked for. No defence was added.
- **No other mod is needed.** `Info.json` requires none, and every bridge to another mod asks by name whether it is there. An option that is refused is never granted, and no saved blueprint of
  Mounted Combat is removed because of another mod's Ranger list: the definitions stay in the library for characters who have them.
- **Smallest combination that lost the class:** Call of the Wild + Evocation Plus 0.1.4 with Mounted Combat 0.3.1. The fault was in Mounted Combat's integration, corrected in 0.3.2 and kept here as
  the control. Since this change no change to the Ranger's list alone is known that costs more than the Ranger's own two options.

## In the game

**Not run: Evocation Plus with this change.** It is not installed on DATA, its GitHub page offers no build, only source marked 0.1.0 (the player has 0.1.4), and the guarded launcher stages
only installed mods. So nobody has seen the class list, Sir Maximus in the Ranger's list, or a save and reload with all three mods.

The ordinary lists ran in the game on 27 December 2026, on DATA and on OLD LAPTOP: Call of the Wild's seven and the native twelve, each with the Cavalier registered
([runs and Candidate](evidence/release-0.3.2/INDEX.md)).
