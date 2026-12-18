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
| Tests | `scripts/Test-CavalierPlan.ps1` |

## Admission

1. The plan's SHA-256 (UTF-8, LF line endings, no BOM) and its exact run IDs stand in `manifest.json`. Run IDs are `cav0N-plan-<name>-0M`; an unlisted run is refused before any ledger entry.
2. The launcher validates the plan against the closed vocabulary, then puts name, hash, plan text and manifest text in `runtime-request.json`. The request's own hash is on the game's command line, as for every scenario.
3. The game recomputes both hashes, finds the plan and the run in the delivered manifest and refuses anything else. The request readers repeat this against the tracked files.
4. Everything else is the existing combat fixture: read-only foundation `cav02-foundation-horse-01`, isolated save root, no save, transaction lock, launch phase, private publication, display plan, session stamp, settlement and restoration. `CavalierCombatFixtureAdmission.AssertLive` runs at every provisioning step. No plan code is reachable without it.

## Plan

`actors`: `rider` and optionally `second`, hired and levelled through the native builder (`level`, `order`, `archetype`, `race`, `mount`, `choices` per level, other picks native first legal). Fixed names: `rider`, `riderMount`, `second`, `secondMount`, `owner`, `ownerMount`, `main`. `targets`: native blueprint plus disclosed `hp`, `stats` and `facts`. Blueprints are a KMC key (`MightyCharge.TripToggle`) or a 32-digit native GUID.

| Step | Meaning | Kind |
| --- | --- | --- |
| `arena` | choose a straight clear lane, put the pair at its start and every other party member away from it | injected |
| `equip`, `inject`, `place`, `rest` | a weapon from the native library; a stat, fact, condition, damage or kill; a position; a native rest | injected |
| `spawn`, `remove` | one disposable hostile (at most two at a time); its verified removal | fixture |
| `mount`, `dismount`, `toggle`, `cast`, `attack`, `charge`, `move` | one real native order, waited to its end | native |
| `mode`, `end`, `wait` | turn-based preference (restored), native End of a turn, a condition with a deadline | native |
| `levelUp`, `retrain` | the native level-up and respec controllers | native |
| `observe` | a state snapshot | read |

An order that the game refuses fails the run, unless the step says `"refuse": true`; then the refusal is the recorded result, and an order that acts fails.

## Forced dice

Every native die goes through the private `RulebookEvent.Dice.D(int, DiceType)`. During a plan one Harmony prefix and postfix on that method record each roll with its enclosing rule, and return declared values, in order, for the named unit, roll and die size. Any step may declare them: `"dice": [{"unit":"rider","roll":"attack","die":20,"values":[17]}]`. `roll` is `attack`, `confirm`, `parry`, `chance` (concealment and fortification), `save`, `maneuver`, `initiative`, `damage`, `skill`, `dice` (a native dice rule of its own, such as a duration), `none`, or a native rule type name. A forced roll carries its declaration's number in the trace, and the declaration lists the events that used it; the reader refuses a value left over or used outside its step. The patch is removed when the plan ends, on every path.

## Trace

`combatFixture.plan`: `identity`, `actors`, `units` (name to native ID and blueprint), `steps` (in order, with before and after states, result, frames, game time, first and last event), `events`, `forced`, `finish`. Each event has a sequence number, frame, game seconds, step and, in turn-based combat, round and current unit. Rule events carry their native object identity and their parent's, so an attack, its roll, damage calculation, delivery, saves and maneuvers form one tree.

| Event | Content |
| --- | --- |
| `attack`, `roll`, `weapon` | flags, number; every die, bonus sources and typed modifiers with blueprint and descriptor, AC, threat edge, confirmation, immunity, result; dice, bonus, multiplier |
| `calc`, `deal` | each chunk: dice, bonus, critical modifier, precision, type, rolled, before and after reduction; the delivered total and the target's HP |
| `save`, `maneuver`, `cmb`, `cmd`, `skill`, `init` | dice, modifiers, DC or defense, outcome, source |
| `buff+`, `buff-`, `cond`, `life`, `prone`, `aoo`, `command`, `die` | caster, duration, source; native command lifecycle |

A rule whose result changes after it was recorded (a reroll) gets a `final` value on the same row. The trace is bounded (6,000 events); reaching the bound or any observer fault fails the run.

## Adding a plan

Write the JSON and its assertion script, run `Test-CavalierPlan.ps1 -UpdateManifest` to set the hash, add the run IDs, then have plan, manifest and assertions reviewed and packaged. Expected totals come from the trace's own dice and bonuses, never from constants that repeat the plan.

## Not covered

Saving and cold loads (the plan writes nothing), user-interface rendering, and any claim the trace does not contain.
