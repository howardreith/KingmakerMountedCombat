# Cavalier native plan engine (Sprints 04 to 08)

One compiled scenario, `cavalier-plan`, executes a reviewed JSON plan in the guarded isolated-campaign fixture and records a structured trace. It makes no verdict about mechanics: readers judge. A new milestone case is a plan file, a manifest row and reader assertions, with no new product bytes (a new commit still needs its own package, because the launcher binds the package to the clean HEAD).

## Files

| Part | File |
| --- | --- |
| Engine and steps | `src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierPlan*.cs` |
| Trace and dice | `src/KingmakerMountedCombat/Diagnostics/CavalierPlanTrace.cs` |
| Plans, reviewed list | `scripts/runtime/cavalier-plans/<name>.json`, `manifest.json` |
| Admission, reader library | `scripts/runtime/CavalierPlan.ps1` |
| Per-plan assertions | `scripts/runtime/cavalier-plans/<name>.assert.ps1` |
| Tests | `scripts/Test-CavalierPlan.ps1`; `scripts/cavalier/CavalierPlanWorld.cs` (Sprint 04 plans played offline), `CavalierOrderWorld.cs` (the orders' plans), `CavalierPlanProbe.cs` |

## Admission

1. The plan's SHA-256 (UTF-8, LF line endings, no BOM) and its exact run IDs stand in `manifest.json`. Run IDs are `cav0N-plan-<name>-0M`; an unlisted run is refused before any ledger entry.
2. The launcher validates the plan against the closed vocabulary, then puts name, hash, plan text and manifest text in `runtime-request.json`. The launcher hashes the request it wrote, validates it, and refuses to launch if the file's hash has changed when it pins it on the game's command line. The last display preflight reads that file once more and refuses it unless it still carries exactly the tracked plan of its run.
3. The game recomputes both hashes, finds the plan and the run in the delivered manifest and refuses anything else. The request readers repeat this against the tracked files.
4. Everything else is the existing combat fixture: read-only foundation `cav02-foundation-horse-01`, isolated save root, no save, transaction lock, launch phase, private publication, display plan, session stamp, settlement and restoration. No plan code is reachable without it.
5. Custody is checked before every resumption of every plan sequence (`PlanFlatten`): first the launcher's launch phase and lock, then `CavalierCombatFixtureAdmission.AssertLive`. Whatever follows a wait therefore runs in the frame of its own check. A forced die asks for the launch phase and the lock again; without them every declaration is disarmed and the run is faulted. Retraining takes each native builder in the same call that opened it (the first by the respec, every later one by the commit before it) and commits or cancels only that one.
6. An early end (a fault, a lost custody, the deadline) goes through the fixture's cleanup: combat over, each pair dismounted, then the selection the plan found, verified. Without all of these the fixture is not settled.

## Plan

`actors`: `rider` and optionally `second`, hired and levelled through the native builder (`level`, `order`, `archetype`, `race`, `mount`, `choices` per level, other picks native first legal). Fixed names: `rider`, `riderMount`, `second`, `secondMount`, `owner`, `ownerMount`, `main`. `targets`: native blueprint plus disclosed `hp`, `stats`, `facts` and `fit`. `"fit": {"AC": 17, "CMD": 12}` sets the hostile's armor class that far above the spawning rider's own attack bonus with the weapon in hand, and its trip defense above the rider's maneuver bonus, so the declared dice decide whatever the native level-ups gave; the run ends at the spawn if the defenses do not take. A charge adds 4 to the attack (and the Banner up to 4), an exposed target loses its Dexterity. Blueprints are a KMC key (`MightyCharge.TripToggle`) or a 32-digit native GUID.

| Step | Meaning | Kind |
| --- | --- | --- |
| `arena` | choose a straight clear lane, put the pair at its start and every other party member away from it | injected |
| `equip`, `inject`, `place`, `rest` | a weapon from the native library; a stat, fact, condition, damage or kill; a position; a native rest | injected |
| `spawn`, `remove` | one disposable hostile (at most two at a time); its verified removal | fixture |
| `mount`, `dismount`, `toggle`, `cast`, `attack`, `charge`, `move` | one real native order, waited to its end | native |
| `stop` | the player's Stop for a mounted pair whose order an `attack` with `"hold": true` left running | native |
| `mode`, `end`, `wait` | the combat mode, native End of a turn, a condition with a deadline | native |
| `levelUp`, `retrain` | the native level-up and respec controllers | native |
| `observe` | a state snapshot | read |

The first step of every plan is a `mode`: real time or turn-based is never left to the installation's preference. Each `mode` returns the one before it exactly, and the finish returns the last.

A step that fails leaves `stopped` on its row: frame, pause, game mode, turn, lane, every unit's place, cooldowns, reactions and conditions, every native command with its state, and the pair's last order. A ground order that ends short is given again, three times at most (`orders`).

`attack` takes `also` (a second unit on foot gets the same order in the same frame) and `hold` (a mounted pair's order goes on through the next steps until a `stop`). A `wait` for an event takes `since`: the event is counted from the start of that earlier step, because it may already have happened. An ability of the caster's own runs at once, as the action bar runs it; a declared refusal of an ability that is unavailable gives no order at all.

An order that the game refuses fails the run, unless the step says `"refuse": true`; then the refusal is the recorded result, and an order that acts fails.

## Forced dice

Every native die goes through the private `RulebookEvent.Dice.D(int, DiceType)`. During a plan one Harmony prefix and postfix on that method record each roll with its enclosing rule, and return declared values, in order, for the named unit, roll and die size. Any step may declare them: `"dice": [{"unit":"rider","roll":"attack","die":"1d20","values":[17]}]`. `die` is the exact native formula: a declared `1d6` never answers a `2d6`, whatever its value. `roll` is `attack`, `confirm`, `parry`, `chance` (concealment and fortification), `save`, `maneuver`, `initiative`, `damage`, `skill`, `dice` (a native dice rule of its own, such as a duration), `none`, or a native rule type name. A forced roll carries its declaration's number in the trace, and the declaration lists the events that used it; a value its step did not use ends the run there, so it never steers a later case. The reader also ties every declared attack, confirmation and damage die to the one strike of its step. The patch is removed when the plan ends, on every path.

## Trace

`combatFixture.plan`: `identity`, `actors`, `units` (name to native ID and blueprint), `steps` (in order, with before and after states, result, frames, game time, first and last event), `events`, `forced`, `finish`. Each event has a sequence number, frame, game seconds, step and, in turn-based combat, round and current unit. Rule events carry their native object identity and their parent's, so an attack, its roll, damage calculation, delivery, saves and maneuvers form one tree.

| Event | Content |
| --- | --- |
| `attack`, `roll`, `weapon` | flags, number; every die, bonus sources and typed modifiers with blueprint and descriptor, AC, threat edge, confirmation, immunity, result; dice, bonus, multiplier |
| `calc`, `deal` | each chunk: dice, bonus, critical modifier, precision, type, rolled, before and after reduction; the delivered total and the target's HP |
| `save`, `maneuver`, `cmb`, `cmd`, `skill`, `init` | dice, modifiers, DC or defense, outcome, source |
| `buff+`, `buff-`, `cond`, `life`, `prone`, `aoo`, `command`, `die` | caster, duration, source; native command lifecycle |

The native order of events decides what each row can show:

- The threat range that counts is the roll's (`nativeEdge`, `edge`, `doubleEdge` on `roll`). A charge doubles it inside the roll, after the weapon statistics were recorded.
- A chunk's `critical` is the multiplier it carried when the native rule counted it (a prefix on `CountDamageValue`); `kept` is what is left on it afterwards. The capstones take theirs back on an ordinary hit. The reader checks `critical` against the number of dice rolled and the total.
- The target reduces the calculated damage in its own handlers, after this observer. `reduction`, `immune` and `after` are therefore written when the damage has been dealt.
- `prepared` on `roll` is the finished damage of the weapon statistics, from which the native attack builds its damage; `modifiers` on `weapon` are read inside that rule, where temporary damage terms stand.
- `attack` carries the command that delivered it (`order`), the product's own mark (`qualifies`) and every named unit's place and actions (`standing`), the attacker's toggles with both native states, switched on and running, and who threatens the target at that moment by the native test (`threats`); `maneuver` carries the same before and after itself.

A state also holds the modified Strength, Charisma, armor class, saves, Persuasion and the two attack and damage statistics. `autoConfirm` on `roll` is the native automatic confirmation; it shows a 20 that nobody rolled.

A rule whose result changes after it was recorded (a reroll) gets a `final` value on the same row, which the reader then judges, its dice included. The trace is bounded (6,000 events); reaching the bound or any observer fault fails the run.

A gate that uses the probes restarts itself once before its first check, with its own arguments (`scripts/cavalier/Start-CavalierGate.ps1`).

## What the reader binds

`Get-KmcPlanStrike` accepts one chain only: the step's order, its first attack, that attack's weapon statistics, roll, calculation and single delivery to the intended target, and the hit points the target lost. Every real delivery of the step, by anyone to anyone, must be one attack's own, one for each hit: damage without an attack roll is refused. `Assert-KmcPlanFactor` then requires exactly the prepared damage, the stated number of sneak attack and extra weapon rolls, and nothing else; no bonus against the target, pre-rolled or maximized value, or unexplained chunk passes.

`Assert-KmcPlanModifier` asks for one modifier of a named feature or buff and refuses it when a higher one of the same type hides it. An opportunity attack is read with `-Opportunity`. `Assert-KmcPlanEnded` and `Assert-KmcPlanRunning` hold a buff to its native clock: removed once with nothing left of its time, or still running with exactly the rest of it. In turn-based combat a buff goes when the turn of its caster or of its owner starts after its time, so a plan must not expect one round of a buff on another unit to reach that unit's own turn. A held order belongs to its pair from its own step to the `stop`; in every other step only the ordered units may attack, except by opportunity.

## Offline run of a plan

`CavalierPlanWorld.cs` plays a plan on the compiled product: the native attack, damage, maneuver and save rules, the product's transpiled call sites, Mighty Charge and the capstones, and the engine's trace, dice, states and target fitting are the real ones. The random number, movement, views, the buff collection, the scheduling of commands and the level-ups are stubbed by name. Its record goes through the same reader as a native run. The gate also plays worlds with one deliberate defect each, which the reader must refuse. `CavalierOrderWorld.cs` does the same for the orders' plans with the registered orders themselves: every feature, ability, pool and buff is the product's own on genuine facts, with the native save, armor class, skill and opportunity attack rules and the native buff clocks in both modes. Places are points on a line, reach and sight are stubbed, and ordinary commands strike at once. A new step kind or native fact has to be added there before its plan can be reviewed.

## Sprint 05 plans

| Plan | What it shows in the game | What it does not show |
| --- | --- | --- |
| `sword-l20` | the choices of levels 2 and 8 in two real builds, By My Honor on real Will saves, the mounted bonus and its end, Mounted Mastery and Knight's Challenge on charges at 15, the same with Supreme Charge at 20 | a longspear, the Gendarme, an alignment that changes |
| `lion-call` | Lion's Call in both modes with real fear saves, two Lions, the dodge bonus, For the King in turn-based combat | the edge of 60 ft, a save that fails, the Banner's own bonus |
| `lion-shield` | Shield of the Liege near, away, beside a real shield, on the mount and not on the Lion; For the King once in a fight and again in the next | a fallen Lion, a second Lion, turn-based combat |
| `cockatrice-l8` | the sole-threat damage, the free display, Steal Glory once, without an opportunity, twice in one moment and during a held full attack | another rider's mount, Outflank and Seize the Moment |
| `cockatrice-l15` | Moment of Triumph in both modes, Steal Glory in an ally's turn | a foe immune to critical hits |

Setup that the plans inject is named in their steps: Charisma, a fear immunity, opportunities per round, places, weapons and shields, and the abilities of the hostile that casts. Every class starts with a shield, so the ally of `lion-shield` first takes a two-handed weapon.

## Adding a plan

Write the JSON and its assertion script, run `Test-CavalierPlan.ps1 -UpdateManifest` to set the hash, add the run IDs, then have plan, manifest and assertions reviewed and packaged. Expected totals come from the trace's own dice and bonuses, never from constants that repeat the plan.

## Not covered

Saving and cold loads (the plan writes nothing), user-interface rendering, and any claim the trace does not contain.
