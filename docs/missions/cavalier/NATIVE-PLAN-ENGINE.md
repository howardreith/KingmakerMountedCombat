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
| Tests | `scripts/Test-CavalierPlan.ps1`; `scripts/cavalier/CavalierPlanWorld.cs` (Sprint 04 plans played offline), `CavalierOrderWorld.cs` with `CavalierOrderWorldSix.cs` (the orders' plans), `Test-SprintSixPlans.ps1` (the defects of the Sprint 06 plans), `CavalierBreadthWorld.cs` with `Test-BreadthPlans.ps1` (the same for the Sprint 08 breadth plans), `CavalierPlanProbe.cs` |

## Admission

1. The plan's SHA-256 (UTF-8, LF line endings, no BOM) and its exact run IDs stand in `manifest.json`. Run IDs are `cav0N-plan-<name>-0M`; an unlisted run is refused before any ledger entry.
2. The launcher validates the plan against the closed vocabulary, then puts name, hash, plan text and manifest text in `runtime-request.json`. The launcher hashes the request it wrote, validates it, and refuses to launch if the file's hash has changed when it pins it on the game's command line. The last display preflight reads that file once more and refuses it unless it still carries exactly the tracked plan of its run.
3. The game recomputes both hashes, finds the plan and the run in the delivered manifest and refuses anything else. The request readers repeat this against the tracked files.
4. Everything else is the existing combat fixture: read-only foundation `cav02-foundation-horse-01`, isolated save root, no save (one plan excepted, see `save` below), transaction lock, launch phase, private publication, display plan, session stamp, settlement and restoration. No plan code is reachable without it.
5. Custody is checked before every resumption of every plan sequence (`PlanFlatten`): first the launcher's launch phase and lock, then `CavalierCombatFixtureAdmission.AssertLive`. Whatever follows a wait therefore runs in the frame of its own check. A forced die asks for the launch phase and the lock again; without them every declaration is disarmed and the run is faulted. Retraining takes each native builder in the same call that opened it (the first by the respec, every later one by the commit before it) and commits or cancels only that one.
6. An early end (a fault, a lost custody, the deadline) goes through the fixture's cleanup: combat over, each pair dismounted, then the selection the plan found, verified. Without all of these the fixture is not settled.
7. A run stopped by a native dialog, or by lost custody, stays as it is. No `finally` block and no cleanup lets the game go on, changes its combat mode, dismounts or selects: `PlayMayGoOn` is asked before each of these. For a plan it is the whole admission that every step needs (`PlanLive`), not only the two locks, and any exception closes it. What could not be returned is tried again for the eight seconds of the cleanup, then recorded (`stopHeld`, `custodyLost`, `modeHeld`, `pauseRestored`) and fails the run. The older scenarios return their combat mode and the flask's selection the same way (`ReturnWhenClear`). The dice, the observers and the AI lease are always released.

## Plan

`actors`: `rider` and optionally `second`, hired and levelled through the native builder (`level`, `order`, `archetype`, `race`, `mount`, `choices` per level, other picks native first legal). Fixed names: `rider`, `riderMount`, `second`, `secondMount`, `owner`, `ownerMount`, `main`. `targets`: native blueprint plus disclosed `hp`, `stats`, `facts` and `fit`. `"fit": {"AC": 17, "CMD": 12}` (with `"by": "riderMount"` measured against the mount instead of the spawning rider) sets the hostile's armor class that far above the spawning rider's own attack bonus with the weapon in hand, and its trip defense above the rider's maneuver bonus, so the declared dice decide whatever the native level-ups gave; the run ends at the spawn if the defenses do not take. A charge adds 4 to the attack (and the Banner up to 4), an exposed target loses its Dexterity. Blueprints are a KMC key (`MightyCharge.TripToggle`) or a 32-digit native GUID.

| Step | Meaning | Kind |
| --- | --- | --- |
| `arena` | choose a straight clear lane, put the pair at its start and every other party member away from it | injected |
| `equip`, `inject`, `place`, `rest` | a weapon from the native library; a stat, fact, condition, damage or kill; a position; a native rest | injected |
| `spawn`, `remove` | one disposable hostile (at most two at a time); its verified removal. With `peace` it keeps a faction the library has, so that it can be saved, and no fight begins; only beside a `save` | fixture |
| `mount`, `dismount`, `toggle`, `cast`, `attack`, `charge`, `move` | one real native order, waited to its end | native |
| `stop` | the player's Stop for a mounted pair whose order an `attack` with `"hold": true` left running | native |
| `mode`, `end`, `wait` | the combat mode, native End of a turn, a condition with a deadline | native |
| `levelUp`, `retrain` | the native level-up and respec controllers | native |
| `observe` | a state snapshot; with `actor` and `ability` also which of the units that ability could take at that moment (`targets`: available, native `CanTarget`), without an order | read |
| `save` | one guarded Manual of the plan's own leaf, with the record it was written from and the record after it; only in a plan whose manifest row declares the leaf | fixture |

The first step of every plan is a `mode`: real time or turn-based is never left to the installation's preference. Each `mode` returns the one before it exactly, and the finish returns the last.

A cast or stock charge is done when its command acted once and itself ended in success; an ability that engages acts before it has a result. The attack of a stock charge on foot is a command of its own that the engine queues when the cast has ended: the step waits for it and records it as its `order`. A mounted charge records the product's `range` at the order. Every end of a plan, also an early one, waits until no unit has a command, a queued command, a maintained order or a waiting reaction, and records the four counts (`drained`).

A step that fails leaves `stopped` on its row: frame, pause, game mode, turn, lane, every unit's place, cooldowns, reactions and conditions, every native command with its state, and the pair's last order. A ground order (`move`, to the start of the lane or to a `lane` distance) that ends short is given again, three times at most (`orders`); `walks` holds one entry for each order, measured frame by frame: metres, the game seconds in which the mover moved and its speed, with a new part wherever its speed changed, then the number of frames in which it moved and in how many of them it was still on its path afterwards. A mounted charge records its `run` the same way, apart from the strike.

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
| `defense` | the product's decision whether a ridden mount is defended against a hit: the roll, the reason it was not, whether the check was made, whether it negated the hit |
| `turn`, `speed` | the start and the end of each native turn (a ridden mount's preparation is a start inside its rider's turn); every change of a named unit's speed |

The native order of events decides what each row can show:

- The threat range that counts is the roll's (`nativeEdge`, `edge`, `doubleEdge` on `roll`). A charge doubles it inside the roll, after the weapon statistics were recorded.
- A chunk's `critical` is the multiplier it carried when the native rule counted it (a prefix on `CountDamageValue`); `kept` is what is left on it afterwards. The capstones take theirs back on an ordinary hit. The reader checks `critical` against the number of dice rolled and the total.
- The target reduces the calculated damage in its own handlers, after this observer. `reduction`, `immune` and `after` are therefore written when the damage has been dealt.
- `prepared` on `roll` is the finished damage of the weapon statistics, from which the native attack builds its damage; `modifiers` on `weapon` are read inside that rule, where temporary damage terms stand.
- `attack` carries the command that delivered it (`order`), the product's own mark (`qualifies`) and every named unit's place and actions (`standing`), who still waits for his initiative (`waiting`), who of the other side is conscious, fighting, visible and targetable (`foes`), which of them itself sees the attacker (`sight`: blind, the attacker hidden from it, its own native line of sight), the attacker's toggles with both native states, switched on and running, and who threatens the target at that moment by the native test (`threats`); `maneuver` carries the same before and after itself.

A state also holds the modified Strength, Charisma, armor class, saves, Persuasion and the two attack and damage statistics. Beside them stand the speed and whether the unit still waits for its place in the initiative (`waits`). `autoConfirm` on `roll` is the native automatic confirmation; it shows a 20 that nobody rolled.

A rule whose result changes after it was recorded (a reroll) gets a `final` value on the same row, which the reader then judges, its dice included. The trace is bounded (6,000 events); reaching the bound or any observer fault fails the run.

A gate that uses the probes restarts itself once before its first check, with its own arguments (`scripts/cavalier/Start-CavalierGate.ps1`).

## What the reader binds

`Get-KmcPlanStrike` accepts one chain only: the step's order, its first attack, that attack's weapon statistics, roll, calculation and single delivery to the intended target, and the hit points the target lost. Every real delivery of the step, by anyone to anyone, must be one attack's own, one for each hit: damage without an attack roll is refused. `Assert-KmcPlanFactor` then requires exactly the prepared damage, the stated number of sneak attack and extra weapon rolls, and nothing else; no bonus against the target, pre-rolled or maximized value, or unexplained chunk passes.

`Assert-KmcPlanModifier` asks for one modifier of a named feature or buff and refuses it when a higher one of the same type hides it. An opportunity attack is read with `-Opportunity`. `Assert-KmcPlanReached` compares who was given an effect with everyone the recorded places put in its reach and sight. `Assert-KmcPlanSpent` accepts a refusal only of a held ability whose own conditions hold and whose pool is empty. `Get-KmcPlanAnswers` finds the opportunity attacks one feature gave for one attack roll: the product's own record of the cause, native's command, its strike and the opportunity spent. `Assert-KmcPlanGiven`, `Assert-KmcPlanEnded` and `Assert-KmcPlanRunning` hold a buff to its native clock: removed once with nothing left of its time, or still running with exactly the rest of it. In turn-based combat the rounds count from the start of the turn (`turn` carries round, unit and start), game time stands still until the next turn, and a buff goes when the turn of its caster or of its owner starts after its time. Inside a turn a plan therefore waits for `idle`, never for seconds. `pause` holds the native pause for a number of frames and records the game time at both ends. A held order belongs to its pair from its own step to the `stop`; in every other step only the ordered units may attack, except by opportunity.

## Offline run of a plan

`CavalierPlanWorld.cs` plays a plan on the compiled product: the native attack, damage, maneuver and save rules, the product's transpiled call sites, Mighty Charge and the capstones, and the engine's trace, dice, states and target fitting are the real ones. The random number, movement, views, the buff collection, the scheduling of commands and the level-ups are stubbed by name. Its record goes through the same reader as a native run. The gate also plays worlds with one deliberate defect each, which the reader must refuse. `CavalierOrderWorld.cs` does the same for the orders' plans with the registered orders themselves: every feature, ability, pool and buff is the product's own on genuine facts, with the native save, armor class and opportunity attack rules and the native buff clocks in both modes. A hire has the two traits the fixture builder gives every hire (+1 to confirm criticals, +2 against charm and compulsion) and the Banner's bonuses by its own rules, its pools grow as its levels leave them, an order acts some time after it starts and pays six seconds less that time, a full attack swings on one command with one act for each swing, and the clock stands still inside a turn, all as the first native runs showed or the native code says. Everybody rolls initiative and waits by the native rule, a foe without hit points falls by the native life decision, a walk is followed by the product step by step, and a turn begins and ends with the native events (`CavalierFlameWorld.cs`). Places are points on a line; an undeclared die shows the middle face or, for a seed, what falls (`seed-1`); every turn comes in the order of the initiative; reach, sight, the cast itself, the skill check's own roll, the scheduling of commands and the turns are stand-ins, and the level-ups are written by the sample. A new step kind or native fact has to be added there before its plan can be reviewed.

## Sprint 05 plans

| Plan | What it shows in the game | What it does not show |
| --- | --- | --- |
| `sword-l20` | the whole offer of the bonus slot in two real builds, By My Honor on real Will saves, the mounted bonus against the mark and not another foe, its end on foot, no second mark, Mounted Mastery and Knight's Challenge on charges with Charisma 5 and 2 | a longspear, the Gendarme, an alignment that changes, a mount of other Strength, a negative Charisma, Pounce, a miss |
| `lion-call` | everyone in reach of each Lion's Call, each call alone and both together in real fear saves, the dodge bonus with its type, the call and For the King in turn-based combat | the edge of 60 ft, a save that fails, the end of the long call, For the King with no Charisma bonus |
| `lion-shield` | Shield of the Liege near, away, beside a real shield, on the mount and not on the Lion, on foot or riding; For the King once in a fight and spent again in the next | a fallen Lion, a second Lion, the ally's own opportunities, turn-based combat |
| `cockatrice-l8` | the sole-threat damage riding, beside the unridden mount and alone on foot, the feat and the free display, a foe shaken otherwise, Steal Glory traced to each critical: once, without an opportunity, to two criticals close together and between two swings of a held full attack | another rider's mount, a critical of the mount, Outflank and Seize the Moment, an unarmed display |
| `cockatrice-l15` | Moment of Triumph in both modes: attack and damage rolls, the sheet's saves, armor class and Persuasion; Steal Glory in an ally's turn | a foe immune to critical hits, real saves and checks in the moment, a negative Charisma |

Setup that the plans inject is named in their steps: Charisma, a fear immunity, opportunities per round, places, weapons and shields, and the abilities of the hostile that casts. Every class starts with a shield, so the ally of `lion-shield` first takes a two-handed weapon.

## Sprint 06 plans

| Plan | What it shows in the game | What it does not show |
| --- | --- | --- |
| `shroud-l15` | real time, riding: the attack bonus inside and after its minute, Spiritual Shield on ordinary and confirmation rolls, damage reduction of a marked and an unmarked skeleton and of a marked living foe, each with another fighter as control, Stand Against Darkness after a hit on the rider, on an adjacent and on a distant ally and with the opportunity spent; a Gendarme of the order on foot | a ring of protection, a type that changes, a mark that ends early, energy, incorporeal foes and immunity, the mount's own attacks, a neutral rider, a ranged or touch hit, turn-based combat, a confirmed critical |
| `paw-l15` | real time, a halfling Gendarme: the dog's dodge bonus far from and near the mark, its own tripping bite with Canine Ferocity, his Mighty Charge trip without it, Giant Slayer on a critical hit against the same mark at Medium and at Large size and on another large foe, the bonus mounted feat; every ward on him and on an ally, the reaction turned off, a worse second die, the six seconds of the immediate action | the dodge bonus after a dismount, a second cavalier's ward, a ward that expires, a save rerolled by something else, a recipient outside 30 ft, the dog as recipient of a spell, both capstones |
| `paw-turns` | turn-based, a base Cavalier of level 8 and one hostile (no second one has to join while a turn runs): the three wards on three turns, each answering for him and for an ally in the hostile's turn, the debt, a second failed save in the same turn while it is owed, its payment at the next turn and a free swift action after a quiet round | a reaction in the recipient's own turn, a change of mode with a debt, the Mounted Combat check in contention for the same action |
| `paw-base` | a native retraining from the Gendarme to the base Cavalier of the same order: the sheets, another Riding Dog, the old grant's ward without an answer from an ally who could have reacted, then the new ward, the new dog's dodge and trip, Giant Slayer | a retraining out of the order or of the mount |

The wards are tested with spells the hostile really casts: Flare (Fortitude), Chains of Light (Reflex) and Litany of Entanglement (Will), chosen because they deal no damage, and the last because neither the Banner nor a trait of the hires touches it. The hostile's Charisma is raised by 40, so that the first die, an ordinary 5, fails by the difficulty class and not as a natural 1. The declared dice come from the native random number, below every rule: to the product they are rolled dice. A die imposed on the rule (`RuleRollD20.Override`) would silence the ward, as intended.

`Get-KmcPlanWard` reads one such save: that the recipient could react at that moment (`able` on `save`: initiative, ability to act, swift action), its dice, its bonus over the recipient's own statistic, which ward went or that the very same one stands with its first end, what was paid to the second, and the spell's effect. `Assert-KmcPlanWardCast` reads the cast and its payment. `Get-KmcPlanDogArmor` reads an armor class of the ridden dog with `around` on `roll`: its rider, his living marks and whom the dog itself threatens, by native facts. `Assert-KmcPlanDogTrip` binds the trip to the bite that caused it, and `Get-KmcPlanSlay` holds the flat damage of both native channels to Strength, Challenge and one Giant Slayer. Each damage chunk also shows its alignments and whether it ignores reduction, so a weak hit still tells whose rules it carried. A tripped foe gets up three seconds later, and everyone engaged may answer with an opportunity attack; a plan waits for that before its next declared strike.

## Sprint 07 plans

| Plan | What it shows in the game | What it does not show |
| --- | --- | --- |
| `flame-l5` | in real time, mounted: one paid Challenge and three continuations, each blow's damage over a blow of his at a foe without a mark (+5/+7/+9/+11), armor class -6 and -8 at the third; each cast's one action and daily use; the offer at the blow with a foe fit for it, used up by the cast; a blow from each side while the next offer stands; the paid restart | a fourth continuation and more, a foe that becomes ineligible between kill and cast, splash, a save |
| `flame-kills` | in real time, on foot: the shared mark, the offer's six seconds with a pause in them, and the kills that give none (an ally's, his mount's, of another foe, with the other foe too far), each with a foe recorded that was fit to be offered | a hidden, untargetable or Ferocious foe, damage over time, a ridden mount's kill, a Riding Dog |
| `flame-turns` | in turn-based combat: the critical that fells the mark with Daunting Success and the continuation in his very next turn, a critical off his turn with the borrowed swift action, opting out with everything else ready, and, mounted, the unused offer to the end of his next turn | a delayed turn, a change of the combat mode, a qualifying kill off his turn, an opportunity that a foe's own act provokes |
| `flame-l15` | Foolhardy Rush by the natural 11 and 10 with the totals reversed, its speed over the whole first move and not in the second, mounted and on foot, the blow while he waits to act; Daunting Success off, on two foes, a second time, and on the mark | level 2, the unused Rush's end, fear or confusion in its window, a failed or immune demoralization, a touch spell |
| `flame-blaze` | Blaze of Glory's cost, 4 rounds, one use in a fight and its return; the speed of the mount or of himself; the whole attack bonus of a charge over an ordinary attack, mounted and on foot; range and real pace of the mounted charge in difficult terrain | a Charisma bonus of 1 or less, a blocked path, ordinary movement in the terrain, dismounting under it, a natural terrain area |

Injected beside places, weapons and Charisma: hit points that a declared blow takes, points of damage before some of the kills, the bonus of 10 to initiative that reverses the totals, and the condition of difficult terrain on the mount. The opportunity attacks are asked of the native combat state, not provoked. The mount that kills alone fights beside its dismounted rider: no native order makes only the ridden mount strike. The initiative is declared wherever Foolhardy Rush would enter a number: from level 2 a natural 11 gives every fight's first move 10 feet more. The swift action that pays for Daunting Success in real time returns only when the offer ends, so that the continuation after such a blow is shown in turn-based combat. None of these plans shows a Gendarme.

## Sprint 08 breadth plans

They fill what the orders' own plans leave open in the matrix Q01 to Q12. A run ID is `cav08-plan-<name>-01` or `-02`.

| Plan | What it shows in the game | What it does not show |
| --- | --- | --- |
| `marks-l12` | Q03 in both modes: two riders mark one foe, each with his own mark, use and swift action; 12 damage for the caster alone and the Sword's 4 to attacks while he rides; one penalty of 2 to the mark's armor class for everybody else, his own horse included, while a standing caster threatens it; a caster on foot, one who falls unconscious, one out of reach and back; the uses after the fight and after a rest. Q08 in turn-based combat: the Shroud's attack, deflection (once on a confirmation) and damage reduction with the mark and without it, and its answer in the undead's turn | a caster who dies, a third mark, what the reduction takes from the fighter's small blows |
| `charge-tb` | Q04: a delivered charge at 3, one at 11 whose Pounce follows it up, and one out of the reach of a hostile that answers it, all in real time; in turn-based combat the rider first and the mount first in initiative; who pays for a charge. Q05: a critical capstone charge in turn-based combat with its stun | an opportunity attack that stops the charge, one in turn-based combat, a natural Pounce (it is injected), a delayed turn |
| `orders-gendarme` | Q05: Transfixing Charge of a Sword Gendarme, a critical longsword charge on his mark and a longspear hit without one, with the mount's Strength once. Q07: a Cockatrice Gendarme as the only threat, his own critical on an opportunity attack, an immune foe, and Steal Glory beside Outflank | the recursive case, a critical on Steal Glory's own attack: open. Seize the Moment; precision and energy (`gendarme-l20`) |
| `flame-pair` | Q10 in turn-based combat, a mounted Gendarme of the Flame: the Rush for one move and never again, one turn a round for the pair, Blaze of Glory once in a fight, the mounted charge refused for a creature on its landing point with and without it, and then through difficult terrain at its whole speed | a wall (the arena is clear of walls), a Rush on foot |
| `lion-share` | Q06: Tactician of a base Lion at 5 with a trained ally at the edge of 30 feet, untrained ones and horses, one beyond it; who leaves and who comes late; a second cavalier's share of the same feat; what stays when each ends; a Gendarme of the Lion without the command | the share's effect in combat, the edge of 60 feet of Lion's Call |
| `paw-reaction` | Q09 in turn-based combat: Mounted Combat and Danger Ward for one immediate action, in one turn of a hostile with the hit first and in its next with the save first, and each debt | the same contention in real time |

With them every order has a hired Gendarme and a hired base Cavalier in a listed plan, so no separate roster plan is needed. Injected beside places, weapons and Charisma: Constitution 30 and 100 hit points for the caster who falls (220 with his level; 235 damage leaves him unconscious if his build adds at most 15, and the plan asks for that state); the initiative statistics; Pounce; Outflank on three; three opportunities a round; the immunity to opportunity attacks; Shake It Off on the foundation's owner; 60 and then -200 Mobility, which decide the two checks. Nothing permanent goes to `main`: the fixture compares that character with itself at the end, and the offline record of it is the world's own.

`acSources` on a roll names the mark that cost the target armor class, but not its caster: the reader takes the casters from the target's marks before the attack, who of them threatened from `threats`, and who had fallen from the `life` events. A mounted charge is paid by its ability; the order it gives is `free` (native IgnoreCooldown) and pays nothing, which its acts show. A charge with Pounce holds several acts of one order; every swing is a charge, only the first `qualifies`, and `Get-KmcPlanStrike` reads them with `-Several -At`, while it still accepts an ordinary charge of one strike alone. `pace` on a charge is the speed its mount's agent was given, the measure in turn-based combat, where no game time passes during the run. `defense` is the product's decision whether a ridden mount is defended against a hit, with the reason it was not. Whether a unit holds a feat no state shows: a `wait` for the `fact` asks the native facts, ends at once or not at all, and records which `instance` it found. The fighter `main` carries a rapier that threatens from 18.

In turn-based combat a second hostile joins a fight only while time passes between turns, so these plans have one hostile there; and a pair's rider stands up to half a metre before his mount, so a hostile appears at least 6 m away and is then placed.

## Places

A lane distance counts from the arena's start, over its checked 11 m; a mounted pair stands at 0, a rider on foot 2.2 m behind. A `place` may add a second band (`beside`, `least`, `most`): the point then lies in both, such as an ally whom the mark reaches and who stands next to the cavalier. A band (`of`, `min`, `max`) is tried at its middle first, then at a quarter, three quarters and both ends, on walkable nodes in sight that are at least 2 m from every other unit of the plan. A hostile must appear 3 to 20 m from the rider named as `actor` (`MountedCombatSpatialPolicy`), and at most two live at a time. The validator refuses a plan outside these bounds; whether two metres are free is decided in the game.

## Measuring against the fixture

Every hire carries fixed extras that no plan declares: the two traits above, the Banner from level 5, armor and shield of the starting kit, and the feats the native builder takes first. A reader therefore compares with another roll of the same rider, never with a bare number, and measures what an order cost from a unit that a `wait` for `ready` left without a cooldown: an ordinary attack still holds about five seconds when its step ends. `paid` on a command's act is what native charged for it, read after the act.

## What a player owns over a save (Sprint 08, `own-save` and `cavalier-own-cold`)

`own-save` is the one plan that writes. Its manifest row has a fourth field, `"save": "Manual_2_KMC_CAV_OWN.zks"`; the row, the runs `cav08-plan-own-save-01` and `-02` and exactly one `save` step belong together, and the launcher, both request readers and the game refuse each of them without the others. There is no second way to write: the step uses the checkpoint of `cavalier-party-save`, the authority of one load of the foundation and one write under its own name, with its own declared operation (`own-manual-save`).

Immediately before the write, on the same frame, the step asks for the launch phase, the lock and the whole admission, and then for a world in which nothing is under way. A refusal names its condition by number:

| | Condition |
| --- | --- |
| 0 to 4 | nobody in combat; no command, queue, maintained order or waiting reaction; the mounted controls settled; no declared die unused; real time |
| 5 to 8 | not paused; no dialog; no cutscene; the ordinary game mode |
| 9, 10 | the kept hostile is the only one and the peace guard is held; no challenge runs |
| 11 to 14 | nothing loading; no write pending; no save before it in this run; the native rule allows a save |

Between the request and its completion the two plans of the authority do not apply; its binding and the launch are checked on every frame, only to go on watching: until the loading process, the save's routine, its worker and its lease have all ended, the step touches no unit and nothing lets the game go on. The step then checks the whole admission again.

If the run ends while its save is still outstanding (a message box, a lost launch phase or authority, the time limit, an abort), the shared wait of `RuntimeAutomationHost.SaveDrain.cs` comes before everything else: no cleanup, no order, no resumed time, no result and no quit until the save has ended, and no second request. A lease that nothing works on any more is given 150 seconds and is then named. Such a run has failed whatever the save became. Its admission does not stand again, so the plan's mode, its pair and its selection stay as they are and are reported as not returned; the launcher restores the profile.

`cavalier-own-cold` is a fixed observer: `cav08-own-cold-01` and `-02` in real time, `-03` and `-04` turn by turn, each reading `own-save-01` and `-02` in turn. It loads that one Manual, which the launcher admits only from a settled, accepted run of the same package, and writes nothing. It records the first eligible frame, the settled frame, three seconds later and every change of a timed effect until the last has ended. A record holds, for all seven of the party and the kept hostile, the native unique ID, level, hit points, master and companion, pools, toggles and effects with caster, source, rank and absolute end; with `features` in the full records; and the mounted pair with its state, whether the rider sits, and both places. The final reader compares the first frame with the record of the write, and prints the pair as it was found. Native code may present a mounted pair some frames after the first one; that is accepted and printed with its frame, as long as the pair is back before the world has settled. A pair that never comes back fails the run.

In real time, one ally's unused Danger Ward then answers a failed save: the record holds both dice, the bonus and the immediate action it cost, and that ward is gone from there on. In a turn-based run nobody answers, and the ward's remaining time is what is shown.

The final readers do not take the save run's record on trust. They derive who holds which share, call and ward from the casts themselves (recipient, effect, caster, source ability, rank and absolute end) and the levels and companions from the plan's actors, so the same error in both records of the save run is refused. Through every later record they follow one pair by its ID, its generation, its rider and its mount. Where a share ends, the lent feat goes and the ally's own feats and choices stay; where a ward ends, its reaction and the reaction's own effect go with it. Turn by turn, the records have to hold every turn without a gap, and an effect has to go in the first turn of its holder or its caster that begins at or after its end.

Shown: For the King full again after a fight, a Challenge, a Tactician use and a ward spent, a Tactician share, Lion's Call and a Danger Ward running, the ward's reaction chosen by one ally and not by the others, and a level 15 pair mounted and a level 8 pair on foot: all of it the same after the load, nothing twice, and every effect ended on its own time in both modes. Not shown: a save in combat, a running Challenge mark, what the ward remembers of a choice after it has ended, a ward that answers in a turn-based reload, a save of an older build, a second save in one session.

`CavalierOwnWorld.cs` plays both runs offline on the product's own records and the native ends of the effects. It has no file and no second process, so it tests the readers and nothing about a save. `Test-CavalierOwn.ps1` is the focused gate; it also runs the compiled guard of the step (`CavalierOwnProbe.cs`) and the launcher's own two admission blocks. What happens to a run that ends during its save is in `Test-CavalierPlan.ps1` (`CavalierPlanProbe.cs`), on the product's own update, step and finish.

## Adding a plan

Write the JSON and its assertion script, run `Test-CavalierPlan.ps1 -UpdateManifest` to set the hash, add the run IDs, then have plan, manifest and assertions reviewed and packaged. Expected totals come from the trace's own dice and bonuses, never from constants that repeat the plan.

## Not covered

Saving in combat, a second save in a session, a save of an older build, user-interface rendering, and any claim the trace does not contain.
