# Mounted ranged attacks: attack-of-opportunity provocation

Owner report, 2026-12-09: Royon, mounted, fires a bow next to a melee enemy and no attack of opportunity follows; unmounted, the
same shot provokes. Required behavior: the mounted shot provokes exactly when, and exactly as, the installed game makes the same
unmounted shot provoke, and the reaction is aimed at the rider. Draft PR #84, branch `codex/mounted-ranged-aoo-provocation` from
main `c7073746` (release 0.2.18).

Status (2026-12-11): the owner accepted the change; PR #84 merged as `1fb7d0a3` and it is released in 0.2.19 (release
commit `d89f2e24`, with the trace switched off; [notes](RELEASE-NOTES-0.2.19.md)). The earlier status follows.

Status (2026-12-10): implementation, reproduction and offline checks done on Windows; see [Validation](#validation) and
[Independent review](#independent-review) for the gate and review state. Native gameplay NOT RUN (no fixture on this machine). No merge,
release, tag, version change or installation.

## Cause (read from the installed assembly, reproduced offline)

Installed Kingmaker 2.1.7b, `Assembly-CSharp.dll` SHA-256 `3b6450ff…5afb`, MVID `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`.

1. **Who provokes.** `UnitCombatEngagementController.OnEventDidTrigger(RuleAttackRoll)` (06009352) queues the roll's initiator when
   the roll's `AttackType` is `Ranged` (2) or `RangedTouch` (3) and `RuleAttackRoll.DoNotProvokeAttacksOfOpportunity` is false, by its
   one call of `ProvokeAttackOfOpportunity` (06009353). That flag is the native exemption: `PointBlankMaster` and
   `PointBlankMasterParametrized` set it in `OnEventAboutToTrigger`. The queue is a set: one entry per shooter per tick.
2. **Who is asked.** `UnitCombatEngagementController.Tick` (0600934C) first refreshes the engagement of every living unit in combat
   (`TickUnit`), then for each queued unit enumerates that unit's own `CombatState.EngagedBy`, one read, and calls each member's
   `UnitCombatState.AttackOfOpportunity(unit)` (060093A1); then it clears the queue. No other collection is consulted.
3. **Who answers.** `AttackOfOpportunity` owns eligibility (able to act in combat, `CanAttackOfOpportunity`, a threat hand, a reaction
   left, no motion this tick, the target's memory of the attacker, `ImmuneToAttackOfOpportunity`, the Mobility check), runs
   `UnitAttackOfOpportunity(target)`, sets the 5.4 s reaction cooldown on the round's first reaction and spends one reaction. The
   command triggers `RuleAttackWithWeapon(executor, target, threat weapon)` with `IsAttackOfOpportunity`.
4. **Who is in `EngagedBy`.** `UnitEngagementExtension.IsEngage(enemy, unit)`: the enemy can act, has a threat hand, sees the unit, the
   unit is not totally concealed from it, and `enemy.DistanceTo(unit) < enemy corpulence + unit corpulence + threat weapon range`.
   The distance is to the unit's **own position**, the radius is the unit's **own body**.
5. **What mounting changes.** The pair's `RiderMovementAgent` writes the rider's position to its saddle anchor on the mount every
   frame. The rider's body radius is 0.5 m; the Horse's is 0.9 m. A Medium enemy with a 2 ft weapon therefore threatens the Horse out
   to 0.5 + 0.9 + 0.61 = 2.01 m but the rider's saddle point only out to 1.61 m. An enemy that walked up to the pair and attacks the
   Horse stops inside the first and outside the second: it is in the Horse's `EngagedBy` and absent from the rider's. Step 2 then
   asks nobody. The mod's own `AttackOfOpportunity` prefix is not involved in this stationary bow shot: native never reaches it
   here. (That prefix refuses an attack of opportunity against the mount during the pair's own five-foot step in turn-based
   mode, and one made by a member of the pair while a pair command runs under the retired unified turn.)

The mission's leading hypothesis is confirmed in all five points. One refinement: the log is also consistent with native behavior in
one geometry. An enemy pressed against the Horse (within 1.61 m of the saddle point) is in the rider's own collection and reacts
today; the reproduction's "pressed" cases pass on main. The defect is the band between the two radii. That is also why the
Phase 3D real-time "native ranged AoO" row passed: its readiness gate required the target to engage the rider itself
(`Phase3dHorseScenarioTranche.IsRangedOpportunityControlReady`: `target.IsEngage(rider)` and `rider.CombatState.EngagedBy.Contains(target)`).

The owner's log `output_log(20261209-232131).txt` was not on this machine (searched both drives by name), so it is not hashed or
quoted here; the investigation rests on the installed assembly and the controlled reproduction.

## Repair

Native keeps the whole chain. The mod rewrites three exact call sites, observes native at six places, and keeps one thing of its
own that nothing native reads.

**What is kept: who holds the rider at the pair's body.** Native decides engagement once per unit per tick, in `TickUnit`
(0600934D): a unit that remembers a conscious enemy and `IsEngage`s it is admitted; a unit already engaged is kept for as long as it
`IsEngage`s, whatever it remembers; native ends a unit's engagements in `UnitCombatState.Clear` (060093A4, called when the unit
leaves combat). In the whole installed assembly those two methods are the only places native engagement changes. The mod applies
the same rule, at the same moments, for each rider of a mounted pair with the rider's body widened to the mount's:

- at the start of each tick, before native refreshes anybody, the mounted riders are read once; a rider in combat that has no
  holders yet gets native's own (`EngagedBy`, as the game's getter gives it), so that a unit native already holds keeps holding
  the rider when it steps back to the body's edge, as native keeps a holder that stays in reach (a rider out of combat gets them
  when a unit first holds it, or is first refused);
- around native's `TickUnit(unit)`, for each mounted rider (this mod's prefix has Harmony's lowest priority and its postfix the
  highest, so the prefix reads after other mods' prefixes and the postfix before their postfixes). Before it, as native reads
  its own:
  - whether the unit remembers the conscious rider as an enemy;
  - whether it already holds the rider: it is a holder as of its last refresh, or native registers it against the rider right
    now (a registration from before the holders were first read, which the game's collection may have left out);
  - for a unit that remembers the rider or already holds it, and that native registers against the mount or that the game's own
    engagement test says engages the mount (`unit.IsEngage(mount)`, with whatever another mod made of it): the rider's own
    terms (the rider is where its synchronizer put it: configured, no scene placement held, still at the position the
    synchronizer last wrote; the unit sees the rider; the rider is not totally concealed from it), and, whether they hold or not, whether
    native's own admission of the rider is due in this refresh (the unit remembers him and the game's own test says it engages
    him at his own position).

  After it, native's own answers are read: whether native registers the unit as engaging the rider
  (`unit.CombatState.IsEngage(rider)`) and whether it registers it as engaging the mount. A unit **engages the rider at the
  body** when the rider's own terms held and native registers it against the mount; except that a unit which does not hold the
  rider yet, for which native's admission of the rider was due and which native then does not register against him, was refused
  by something native honours (another mod's veto) and does not come to hold him at the body either. Such a refusal is noted
  when the admission was due before and after the refresh and native keeps a registration of the unit against the mount (one
  that is then older than whatever refuses the unit). It is noted for a holder too: the hold is kept as native keeps a holder,
  and once it has ended the refusal stops a new one. It ends when native registers the unit against the rider or no longer
  registers it against the mount. Native's registration of
  the mount is native's whole decision for the mount's own body: a remembered conscious enemy the unit reaches, sees and may
  engage, with whatever another mod does to any of it. None of it is decided again here. A unit that does not hold the rider
  becomes a holder when native holds it or when it remembers the conscious rider as an enemy and engages at the body; a holder
  stays while native holds it or it engages at the body; otherwise it is released. A unit that cannot be read holds nobody at
  the body;
- right after native's `Clear` for a unit, the unit stops holding anyone and nobody holds it; and when the unit is a pair's
  mount, nobody engages the rider at its body and only the units native registers against the rider himself still hold him;
- no order is kept. When native asks, native's own collections give it (the tick site, below).

This is native's own decision for the mount, read at the time native makes it, with the rider's own sight terms, so it is not
re-decided when a request is made. It is private to this repair: `EngagedBy`, flanking, defensive casting, movement and AI read native's collections,
which are never written.

**The three rewritten call sites.**

- **Roll site** (`OnEventDidTrigger(RuleAttackRoll)`): the one `call ProvokeAttackOfOpportunity` becomes a call of
  `PatchMethods.NativeRangedRollProvocation(controller, unit, rule)`, which makes native's own call first and then tells the bridge that
  native queued this unit for this roll. The mod never evaluates the attack type or the exemption flag; it only learns native's
  decision. A roll without a `RuleAttackWithWeapon` (a spell's ranged touch) is not recorded. A record is made only for the exact
  rider of a mounted pair, and it names that mount and the pair's owner object and generation.
- **Tick site** (`Tick`): the one `callvirt get_EngagedBy` becomes `ldarg.0; call PatchMethods.NativeProvocationCandidates(state, controller)`,
  which makes native's own read first. For any unit without a record, and for a recorded rider nobody holds at the body only, it
  returns that same collection object: native walks it as it always did. For a recorded rider of the same pair that somebody
  holds at the body only, it returns a sequence that is **native's own collection first, walked by native's own enumeration of
  it, and after it the units the body adds**:
  - the first part is a plain `foreach` over the object the game's getter returned. It is native's own enumerator, taking
    native's own steps at native's own moments: if native's collection changes while native walks it, the step throws as native's
    own walk does, native's tick ends there and its queue keeps the rider for the next tick. While that lasts this mod only
    notes each unit native's enumerator yields (for the second part and for the trace line); it asks, reads and changes
    nothing of the game's. So the units native itself holds are asked in native's order, exactly, whatever their history;
  - the second part begins when native's own walk is over. The units added are those that hold the rider at the body, that
    native still registers against the mount, that the mount's own collection has, that native's collection for the rider
    lacks, and that native does not register against the rider ("Other mods that patch engagement" below). They are asked in
    the order native walks the mount's own holders (the mount's `EngagedBy`, read once when the sequence is handed over). Before
    each one, it is checked again: a unit that no longer holds the rider at the body (it died, left combat, the mount left
    combat), or whose pair is no longer the pair the shot was recorded for (the mount died and the rider is on foot), is passed
    over. Nothing here throws for a reason of this mod's own, and nothing a unit of this part does can fail native's walk, which
    is over.
  Native's delegate then calls each unit's `AttackOfOpportunity(rider)`, which applies native's own gates, the rider's memory of
  its attacker among them.
- **Clear site** (`Tick`): the one `Clear` of native's provocation queue becomes `ldarg.0; call
  PatchMethods.NativeProvocationQueueCleared(queue, controller)`, which clears native's queue and then ends the records of that queue.

**The six observers** (ordinary prefixes and postfixes, void, no result, no skip): the tick's start and return, `TickUnit`'s
start and return, `UnitCombatState.Clear`'s return, and `AttackOfOpportunity`'s return (native's answer, for the trace line).

`MountedRangedProvocationPolicy` (Domain) holds the rules (when a roll is recorded, the admission and retention rule, the order
native is given); `MountedRangedProvocationBridge` (Integration) holds the holders and the records and reads the game;
`MountedRangedProvocationSeam` rewrites the two methods and reads native's queue.

What the repair does not do: it builds no attack rule or command, writes no engagement collection, reaction counter or cooldown,
reads no feat, grants or spends no action, and changes nothing for an unmounted unit, a melee or natural melee attack, an exempt
roll, a spell, a stand-up, a manoeuvre, movement, flanking (`EngagedBy` itself is unchanged), defensive casting, reach, targeting or
AI.

**Binding is exact, joint and soft.** The roll handler must be the installed method instruction for instruction (the ranged guard,
the exemption branch, every branch target). The tick must contain the installed provocation loop whole and contiguous: the
enumerator taken from native's queue field and stored, the branch to the condition at the start of native's protected region, the
body (the enumerator's `Current` put in one closure local, that unit's `EngagedBy`, native's own delegate and `ForEach`), the
condition advancing the same enumerator and returning to the body, the exit, and the installed queue clear after it, with no other
label or exception boundary inside. Anything else (another mod's transpiler ran first) leaves the method exactly as found, the mod
logs one warning (`Mounted ranged provocation is not bound; …`) when it installs its patches, and everything else loads. (Were
another mod to rebuild one of the two methods later in a session into something that no longer contains the installed
instructions, the helpers would stop and no second warning would be written; a rebuild that still contains them binds again.
Binding is decided on the instructions Harmony presents to this mod's transpiler: a transpiler of another mod that runs after
it and changes the loop it matched is not seen, and the helpers go on.) The helpers and observers do nothing
unless both methods are bound, so no half of the seam acts alone; unbound, the game behaves as 0.2.18. The exact method tokens are
still required, as for every other patch.

**Lifetime.** Everything is kept per engagement controller, in a table that holds a controller's state only while the controller
itself lives; what was kept for a controller that has neither ticked nor received a roll for more than a frame ends when another
one ticks (a load replaces the controller). A record belongs to the controller that received the roll, whether or not that
controller has ticked yet. It is added inside native's queueing call and removed where
native clears that queue. Two further rules end a record nobody cleared: a tick that called none of the helpers ran without them
(another patch rebuilt it) or threw before its first one, so the records made before that tick end, at its return or at the next
tick's start; and a record whose rider native's own queue (read, never written) no longer holds ends at the start and at the
return of every tick. A tick that throws inside or after its provocation loop but before its clear keeps native's queue, and the
records with it, for native's retry. Holders end where native ends engagement (above), with their pair (a dismount, another mount,
another pair owner or generation, checked at every tick's start) and when the seam is not bound. The holders of a rider are used
only in a tick whose start read that rider successfully. Native's `Clear` for the rider empties them, and native's `Clear`
for the mount ends every hold at its body. A failure inside the bridge returns native's collection and is reported (at most three times); one unit that
cannot be read at its refresh is skipped and reported while the others are still decided; a unit that cannot be read when
native asks, or a failing read on a later walk of the sequence, is passed over without a report; nothing the log does can reach
native's loop.
**Trace.** Written only by a build whose identity switches it on (`BuildIdentity.RangedProvocationTrace`). It is on in the
diagnostic candidate handed over for the playtest; a release sets it off, and `scripts/QualificationPackaging.ps1` refuses a main
package without a qualifier, or with a qualifier that begins with `release` (0.2.18 was published from `-ArtifactQualifier release`),
while it is on. With it off the repair does the same and
writes no trace line and no cap notice (a failure inside the bridge is still reported, at most three times a session). With it on: one `Info` line for each provoking mounted shot the repair added candidates to; none otherwise (a shot
nobody threatens, or one whose only threateners native already asks, logs nothing). At most 200 lines a session, then one notice.

```text
Mounted ranged provocation: rider=<id>; mount=<id>; weapon=<blueprint>; riderFromMount=<metres>m; reactionTarget=rider;
  riderThreateners=[<id>:accepted|refused|not-requested,…]; mountBodyThreateners=[<id>:accepted|refused|not-requested,…]
```

`riderFromMount` is the horizontal distance between the rider's position (its saddle point) and the mount's when native started
asking. `riderThreateners` are the units native's own collection holds; `mountBodyThreateners` are the ones the pair's body added;
each group is in the order asked, but the line does not show how the two groups interleave;
`accepted` means native ran the reaction, `refused` means a native gate said no, `not-requested` means native returned no answer for
that unit (its loop did not reach it, or its request did not return). Only the answer native gives to the unit it is asking, while
it enumerates that shot's candidates, is recorded (the last one before it moves on, so a request nested inside native's own does not
replace it; each walk of the candidates has its own line, also a walk started inside another); a request for any other cause, in
the same frame or later, is not. The product has no player diagnostics switch and no settings file (`DiagnosticSettings` is a
lab object with in-code defaults), so the switch is the build's own.

### Scope limits, recorded

- *(Up to 0.3.9; the cast itself is repaired since, see [Spells](#spells-casting-beside-an-enemy-that-reaches-only-the-animal).)* A mounted rider's **spell** rolls (rays, ranged touch) and the cast itself keep native's unpatched answer: with the enemy in the
  band, neither the defensive-casting check (`UnitUseAbility` reads the rider's own `IsEngaged`) nor the roll's provocation
  happens. The mission excludes spell casting; bridging the roll alone would give an attack of opportunity without the
  concentration check that precedes it natively.
- Other native provocations of the rider (standing up, unarmed strikes, manoeuvres) are unchanged.
- A **ranged natural weapon's** roll by the rider is treated like any other ranged weapon roll: native queues it on foot, so it is
  bridged mounted. The mission's exclusions name the mount's natural attacks and the rider's melee, which never reach the ranged
  roll handler.
- The pair's body is the mount's own body, as native engages it. A rider on a saddle far outside its mount's own footprint would
  be threatened both at the saddle (native) and around the mount (the body); no supported mount has such a saddle, and it was not
  measured here.
- **A walk native began for another provocation.** If the rider is queued by something else first (a spell) and then rolls a
  weapon inside one of that walk's requests (a handler that answers at once), native's queue holds him once and the walk it
  began, with nobody added, is not extended: the units at the body's edge are not asked for that arrow. Nothing installed was
  found to roll a weapon inside a request.
- **A unit native does not register against the mount is not added.** That is the rule's cost. An enemy that sees the rider and
  from which the Horse alone is hidden (totally concealed, or out of its sight), or that remembers the rider as an enemy and has
  never engaged the Horse because it does not remember it as one (a unit that forgets a Horse it already engages keeps its
  registration against it, and is still added), would threaten an archer on foot at the same gap; mounted, native registers it against neither actor and the repair
  adds nothing (as in 0.2.18). The earlier rounds' version of the rule covered that case with its own reach test and paid for it
  with every case in which another mod alters native's admission.
- **Holders are witnessed from when the pair is mounted.** When a pair mounts in the middle of a fight, native's current holders of
  the rider are taken over in native's order at the next tick's start, and a unit at the body's edge becomes a holder at that
  tick's refresh under native's admission rule. A unit at the body's edge that had already forgotten the rider before the mounting
  and that native does not hold is not a holder, where one body of that size on foot might have kept it from earlier.
- **A tick that fails early.** If native's tick throws before it reaches the provocation loop (in its refresh or its forced
  requests), the records made before that tick end, because such a tick cannot be told from one that ran without the helpers.
  Native's retry on the next tick then asks native's own holders only. For the same reason a tick another mod skips altogether
  ends the records made before it. Native's own enqueue method is not observed to tell these apart: it is a one-line method that
  the runtime may inline into its callers, where a patch on it would not be reached.
- **Request order.** The units native itself holds against the rider are asked first, in native's own order, by native's own
  walk (for them the reference is the archer on foot at the rider's position, exactly). The units at the body's edge are asked
  after them, in the order native walks the mount's own holders. So when pressed enemies and enemies at the edge threaten
  together, the pressed ones are asked first, where an archer on foot would have been asked in the order of native's one
  collection for him (the order they came to hold him, except that a unit can take a place another one freed). Rounds 5 to 17 tried to reconstruct that interleaved order from what the mod witnesses, and each round found another
  history in which the reconstruction was wrong, twice with ordinary pressed enemies reordered among themselves. It was given
  up for a rule that cannot reorder native's own units and cannot disturb native's walk. Who is asked, how often, and at whom is
  not affected while the holders stay as they are through the walk; which of two enemies' reactions is requested first, when
  one is pressed and one at the edge, can be. (A handler of another mod that, inside a pressed enemy's request, ends an edge
  enemy's hold, by clearing the Horse, leaves that enemy unasked where, asked first, it would have answered.)
- **Re-entrancy.** A native tick or refresh started by another mod's handler inside native's own tick is followed (a refresh has
  its own reading, and an older reading of the same unit decides nothing once a later one has returned; a tick inside a tick is
  part of it), and a walk in excess of eight nested walks has no log line. A recursive refresh of one unit whose exception a
  handler swallows is not told apart from the refresh that called it, and a tick inside a tick that returns is not checked on
  its own for having cleared native's queue without the helper.
- **A tick that throws.** It keeps what was read for it until the controller's next tick starts, and a shot native queues after
  the exception and before that next tick is treated as made during the failed tick: it ends with it when that tick called no
  helper. The mod's compile-time Harmony has no hook that runs when a patched method throws.
- **A second engagement controller.** Unmodified Kingmaker runs one. If two were live, a shot queued on one that then stays silent
  for more than a frame while the other ticks loses its record, and native's `Clear` is applied to the holders of the controller
  that ticked last.
- **Other mods that patch engagement.** The repair reads the game's engagement through native's own members as the running
  game has them: the rider's and the mount's `EngagedBy` getter, `UnitCombatState.IsEngage(target)` (native's registration),
  native's `AttackOfOpportunity`, and the game's own engagement test (`UnitEngagementExtension.IsEngage`). It asks a unit only
  if the rider's collection has it, or if the unit holds the rider at the body (native registered it against the mount), native
  still registers it against the mount when native asks, the mount's own collection has it, and native does not register it
  against the rider (a unit native registers for the rider and that the rider's collection lacks was left out by whatever
  produced that collection). So a veto of native's admission, a unit engaged from outside the enemy list, an ally filter and a
  changed reach are all honoured as native applies them to the mount, without knowing the mod. No mod is named or referenced in
  the product.
  Installed evidence, Call of the Wild 1.14.4c-2.1 (`Mods\CallOfTheWild\CallOfTheWild.dll`, SHA-256
  `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915`, decompiled locally and not copied; its own patch methods
  are applied to the real game methods in the native contract script): its `EngagedBy` getter prefix skips the original and
  returns the keys of a **new** dictionary without the queried unit's allies (checked in the contract script by the prefix's
  signature and by its body: `Where` with `IsAlly` in the predicate, `ToDictionary`, `get_Keys`, and `ldc.i4.0; ret`); its
  `TickUnit` prefix has a unit whose `UnitPartAooAgainstAllies` is active (it has a buff) engage every conscious unit it
  remembers and `IsEngage`s, allies included, before native `TickUnit` runs; it replaces `UnitEngagementExtension.IsEngage`
  (adding its special threat) and rewrites `AttackOfOpportunity`'s threat-hand read; its `Engage` prefix skips native `Engage`
  for a unit that carries its `UnitPartDoesNotEngage`; it also patches `ShouldAttackOnDisengage` and `IsFlanked`. It patches neither `Tick`, nor the ranged roll handler, nor
  `Clear`, so both sites bind exactly beside it, and the product's observers are accepted beside its patches. Because its getter
  returns a copy, native's own walk never fails under it, on foot or mounted.
  Limits: (a) see "A unit native does not register against the mount is not added" above. (b) A unit another mod has engage
  units from outside its enemy list (Call of the Wild's active "attacks of opportunity against allies"), which does not list the
  rider as an enemy and does not hold him yet, is added at the body's edge only once native has held it against the rider itself
  (pressed); on its first approach to the edge it is not. (A unit that came to hold him at the edge while it remembered him
  keeps that hold after it forgets him.) (c) The rider and the mount of a pair are taken to stand in the same relation to a third unit.
  If a pair's two actors ever differ there, the repair errs: a unit the mount's collection leaves out is not added although the
  rider's would have had it, and a unit the mount's collection has is added although the rider's would have left it out. (d) The
  contract script's survey lists patches declared by attribute; a patch a mod applies by code is not listed, and the getter
  prefix is checked by its calls and endings, not by running it. (e) None of this was run in the game, with or without Call of
  the Wild.
- **A refused admission and an earlier registration.** A refusal is noted for a unit when native's admission of the rider was
  due before and after a refresh (he is a remembered conscious enemy the unit engages by the game's own test, read without
  anything of this mod's), native does not register the unit against him, and native keeps a registration of the unit against
  the mount. That registration is then older than whatever refuses the unit and is not taken as a hold on the rider. A unit that
  already holds the rider is kept as native keeps a holder, also when it stands close (its request is then one the repair
  adds); once its hold has ended, the refusal stops a new one. The refusal ends when native registers the unit against the
  rider or no longer registers it against the mount. Native ends a registration only in the unit's own refresh and in `Clear`,
  and the repair sees both, so a registration against the mount that native makes afterwards is new and counts again, whichever
  mod's prefix made it. Limits:
  1. Recovery takes a new registration against the mount as showing that nothing refuses the unit any more. That holds for a
     veto on the engaging unit as a whole, as Call of the Wild's is; a patch that refused the rider alone as a target would let
     such a unit be added from the body's edge.
  2. After a veto has ended, a refused unit that stays inside the mount's reach without pressing in is not added until native
     registers it against the rider, or has dropped and renewed its registration against the mount. The repair asks less in
     between.
  3. A veto that begins while a unit stands at the body's edge, and under which it never presses in, is not seen: no admission
     of the rider is ever due. For a holder: if its hold then ends and the rider is seen again, the old registration against the
     mount admits the unit, where on foot native would not take it back. For a unit that registered the mount while the rider
     was hidden from it: when it first sees the rider from the edge, under the veto, it comes to hold him there.
  4. Installed evidence. In Call of the Wild 1.14.4c-2.1 the component that sets `UnitPartDoesNotEngage` is created in two
     methods only, `SpiritualWeapons.init` and `NewSpells.createArcaneEye` (every method body of the installed assembly was read
     for a use of the component or the part: 11,649 bodies, none unreadable; `Probe-CotwDoesNotEngage.ps1` in the lab folder).
     The weapon units' own blueprints list the features that carry it (`AddFacts`; the eye's was not traced), so those units
     have it for as long as they exist and native registers them against nobody. The sequences above need the veto to begin or
     end on a unit during a fight, which nothing installed was found to do.
- **Another mod's patches on `TickUnit`.** This mod's prefix has Harmony's lowest priority and its postfix the highest, so, among
  patches that set no explicit `before` or `after` order, its prefix reads after other mods' prefixes and its postfix before
  their postfixes. The native contract script registers both through production's own registration, applies them to the real
  method beside another owner's default-priority prefix and postfix in both registration orders, and reads the order from the
  installed Harmony's own sorter. What can still run between this mod's readings and native's own: a prefix that also declares
  the lowest priority and is registered later, a postfix with the highest registered earlier, and a callback from inside
  native's refresh (an engagement event of another unit). For those, two rules apply, each on both readings:
  1. A refusal is noted only when native's admission of the rider is due before the refresh and after it.
  2. A hold at the body begins only when the rider's terms and the unit's memory of him hold before the refresh and after it.

  So a change in between that takes away the terms or the memory begins no hold, also where native, having looked before the
  change, took the rider on foot; the unit is then not added until it remembers him again. A change that only ends the
  admission being due (the unit's reach shortened) leaves no refusal and a hold begins, also where native had in fact refused
  the rider under another mod's veto in that refresh. An existing hold is kept or ended on the reading before the refresh, for
  that tick. And a registration against the mount that another mod makes in a `TickUnit` postfix is read one refresh later,
  because this mod's postfix runs before it: an arrow drained in that tick does not have that unit added. (Call of the Wild
  makes its registrations in a prefix.)
- **Native ends a unit's engagements while this mod is reading.** The readings after the refresh ask the game (sight,
  concealment, memory, the engagement test). If a callback of another mod inside one of them takes a unit out of combat,
  nothing of that refresh is written for that unit and rider, and what the unit held of the rider ends; it comes to hold him
  again by a refresh of its own. Round 24 named five further sequences of this kind, each needing a callback of another mod
  inside one of this mod's own readings; they are recorded and not corrected (the reasons are in the round's record):
  1. With two mounted riders, a callback during the reading for the first that clears the second: the reading for the second
     starts after the count and keeps what the unit held of it before the clear.
  2. A rider that had no holders yet gets them from the game's getter when a unit first holds it or is first refused; a
     callback inside that getter that clears the rider is not seen, and the hold is written.
  3. A clear of a bystander during the reading discards what was read, a refusal included: a refused unit can then be added
     once from the body's edge.
  4. A callback that clears the rider and then completes a refresh of the same unit that rightly begins a new hold: the outer
     refresh ends that hold again, for that tick.
  5. A reading that throws after native dropped a refused unit's registration against the mount leaves the refusal standing.
- **A reach rule that is not only an outer limit.** Whether native's admission of the rider is due is read from the game's own
  engagement test for the rider. If another mod makes that test fail for a reason other than the rider being out of the outer
  reach (a weapon with a minimum distance, say, with a saddle inside it and the Horse's centre outside), no admission is due,
  nothing is refused, and native's registration of the mount admits the unit. No installed mod was found to do this for an
  ordinary melee hand.
- **Recovering from the hidden-Horse limit.** A holder that has forgotten the rider and from which the Horse is then hidden for
  a refresh stops holding the rider; when the Horse is visible again and native registers it once more, it does not become a
  holder again until it remembers the rider as an enemy (on foot its hold would not have been interrupted). A unit that forgets
  the Horse keeps its registration against it for as long as it still engages it, as native keeps any holder.
- **Cost.** `TickUnit`'s two observers run for every unit native refreshes, every tick. The roster of mounted riders is read
  once per tick, at its start; with nobody mounted each observer finds an empty list and returns, allocating nothing. With a
  mounted pair, each unit costs one scan of its remembered enemies and, when it remembers or holds the rider, one read of
  native's registration of the mount and, failing that, one evaluation of the game's own engagement test for the mount; a unit
  that passes costs one more read of that rider's pair (is the rider on its saddle now, in the same pair), the rider's sight and
  concealment, and, if it remembers the rider, one evaluation of the game's own engagement test for the rider (one more, with
  one more scan of its remembered enemies, in a refresh where that admission was due and native did not make it; and the rider's
  terms and that scan once more in the refresh in which a hold at the body begins). Every unit also costs one read of native's registration of
  the rider before the refresh and one of each actor after it. The rider's collection (the game's getter)
  is read once when a rider's holders are first made and where native's own loop asks; the mount's collection is read once per provoking shot whose rider has
  somebody at the body, and the rider's is then walked once more to tell what native already has (and once more for the trace
  line, in a build that traces). Where another mod's getter builds a new collection on every call (Call of the Wild's does),
  each of those reads is one such collection. A rider's holders are two sets and its refused units a third, each with at most
  one entry per unit in the fight; a refused unit leaves the third when native takes it against the rider, no longer registers
  it against the mount, or clears it or the mount, and all three go when native clears the rider or the pair ends. Nothing is
  scanned that grows with the length of a fight.
- Native's queue is a set drained once per tick, so several arrows resolved in one tick are one provocation, on foot and mounted
  alike.

## Spells: casting beside an enemy that reaches only the animal

Remediation II, KI05B, 31 December 2026, unreleased. **Checked offline in the game's own rules only; no game was started.**

**The gap.** About a second into a standard-action spell the game asks once whether anybody threatens the caster (`UnitUseAbility.OnTick` 06002734, `CombatState.IsEngaged`). If so it rolls for defensive casting, and a failed roll provokes
everybody who threatens the caster. An enemy that reaches the animal but not the saddle is not counted, so the rider cast without a roll and without risk. On foot the same enemy at the same gap counts.

**The repair.** That one question is also answered yes when the bow repair above knows of an enemy that holds the rider at the animal's body. If the roll then fails, the game's own request is recorded like a shot's, so that the same
enemies are asked; a cast that another mod keeps out of the game's queue is not recorded (one exception below). The roll, its difficulty, the exemptions, each reaction and its cost, and the concentration roll after a wound stay the game's. No engagement list is written. Both call sites are bound together or neither
(`MountedCastingProvocationSeam`); unbound, one warning is logged and casting is as before.

The scenarios use the game's own cast command, rules and reactions, with a spell from a spellbook and its slot. Who is asked to react, in which order and with what answer, each finished attack roll, the reactions left, the slot and the
actions are compared with fixed values that are the same for a rider and on foot. Each enemy has Combat Reflexes and three reactions a round, which the game itself gave it, so that one asked twice would strike twice; the game's wait of 5.4 seconds
for new reactions is checked too: it begins with the first reaction and not for an enemy that does not react. An arrow is the game's own weapon attack with its own roll. The table's dice for defence, concentration and the enemies' blows are set; its ray
is the game's ranged touch roll without the flight. [Main c24da019b](evidence/known-issues-2/casting-scenarios.txt) (0.3.9 and mounted Pounce) fails 15 of 65, all with an enemy that reaches the animal only;
[this branch](evidence/known-issues-2/casting-scenarios-now.txt) passes all.

| Case | Mounted, now | On foot |
| --- | --- | --- |
| Enemy reaches the saddle, the animal, or both; real time and turns | one roll; when it fails one attack on the rider, one reaction paid, one concentration roll; when that fails the spell is lost | the same |
| Enemy reaches neither | nothing | nothing |
| Supernatural ability, swift spell | nothing | nothing |
| Enemy gone before the check | no defensive check; what its leaving provokes is another matter | the same |
| Two or three enemies | each is asked once and strikes once, those at the saddle first and in the game's own order; one that a condition keeps from reacting pays nothing and stops nobody | each once, in the game's own order |
| An arrow in the same moment as the failed roll | one attack for both | the same |
| An arrow alone, enemy at the saddle, the animal or both | one attack | the same |
| A ray, enemy at the saddle or at both | the cast as above, then one more attack for the ray's roll, if the spell was not lost (a lost one makes no roll) and the enemy has a reaction left | the same |
| **A ray, enemy at the animal only** | the cast as above, and **nothing** for the ray's roll | **one more attack**, under the same two conditions |
| What it costs: cast, or lost to a wound | one slot; the rider's standard action as the game charges it; the animal nothing | the same |
| Enemy sees the rider but not the animal, and reaches the saddle | as usual | does not arise |
| **Enemy sees the rider but not the animal, and reaches only the animal** | **nothing** | one roll, as anyone it sees |
| Enemy sees the animal but not the rider | nothing | nothing |

**Three differences remain.**

- *Rays.* The game lets a ray provoke twice, by the cast and by the roll. For an enemy at the animal only, the second chance was left out on purpose. Adding it would match the game on foot exactly; it is an owner decision.
- *An animal the enemy cannot see.* The game itself decides who reaches the animal, and it does not count an enemy that cannot see it. To cover this the mod would need its own test of reach. An earlier version had one, and it
  overruled other mods. This stays unsupported, for bows as well.
- *Reactions to a cast that was defended.* A Magus with Counterstrike strikes whoever casts defensively with success (`MagusController.OnEventDidTrigger` 06009078), and so does Call of the Wild's Spellbreaker, which replaces that method. Both walk the
  caster's own `EngagedBy`, and the game's `ForceAttackOfOpportunity` asks again whether the attacker holds the caster. An enemy at the animal only fails both, so it does not get this attack; at the saddle and on foot it does. The mod
  changes neither check; whether and how it could is not examined here. Up to 0.3.9 there was no defensive roll in this case and so no such attack either. Counterstrike was played in the scenarios, Spellbreaker only read.

**A cast that another mod keeps out of the queue.** The game's queue holds a unit once, whatever put it there. Kept out, and the rider queued for something else afterwards: the cast does not count. But if the rider was already in the queue, for getting up
in the same moment for example, the queue looks the same whether the cast was accepted or kept out. The mod then counts it as a cast, so that a real one is not lost; an enemy at the animal only gets one attack that it would not have had.
The scenarios show all three cases. No installed mod is known to do this.

**An interrupted refresh.** With a fault thrown inside the game's engagement refresh during the cast, nobody vouches for who is at the body: the game's own answer stands and the cast goes on. Once the refresh works again, so does the check.
The five sequences of round 24 above, in which another mod's callback clears a unit in the middle of this mod's reading, stay hypothetical: no installed mod does that, and none was reproduced here.

**Not covered.** Items, untouched and not played here: the game exempts potions and wands, and asks for a scroll as for a spell. Spell animations (the table's cast lasts three seconds), Call of the Wild's change of the defensive roll (the roll is called as before),
and any game run.

## Reproduction and mutation evidence

`Test-MountedAlpha2AttackPathHarness.ps1` compiles the ACTUAL production bridge, helpers, click route, dispatch and pair commands
against a facade that mirrors the installed engagement controller's `Tick` (refresh, forced requests, provocation loop, queue
clear), `TickUnit`, ranged roll handler, `UnitCombatState.AttackOfOpportunity` (gates and spending), `UnitCombatState.Clear` and
`UnitAttackOfOpportunity`.
Its switch `-WithoutRangedProvocationBridge` leaves every native call site and observer unbound: the installed game without the repair. Both
builds run the same assertions; native's requests are recorded in order at the entry of `AttackOfOpportunity`.

| Run | Source | Result |
| --- | --- | --- |
| Baseline, sites unbound | main `c7073746` (detached worktree), this branch's template | 1,201 passed, 76 failed: main's 1,130 existing checks pass; of the 147 new behavior checks 71 pass and 76 fail |
| Repair bound | this branch | 1,309 passed, 0 failed (the 147 behavior checks and 32 checks of the bridge's own contract) |
| Mutation, sites unbound | this branch | 1,201 passed, 76 failed: the same 76 lines as the baseline; no other check fails |

The 76 failures are exactly the mounted cases whose enemy stands 0.5 m from the Horse's body (the band): the single shot (requests,
reaction count, the enemy's native spend), an enemy that is asked and refuses (spent, disabled, waiting on initiative), an immune
rider, three threateners, the three-arrow routine, coalesced rolls and two shooters in one tick, the rider struck down or disabled by
the reaction, real time, Stop and a new order after the first arrow, a native tick that throws before and after its queue clear,
three enemies at the body's edge in both
arrival orders, a shooter that has forgotten the enemy, an enemy the rider remembers without counting it an enemy, a holder that
forgets the shooter while the pair shifts, two pressed enemies with one at the edge, a saddle carried by the mount, a ranged
natural weapon, native's motion and per-frame prevention gates, a holder witnessed while the rider was unseated or before the
pair's first tick, the orders through a history, the shooter's engagements cleared and renewed in the tick, a holder's
engagements cleared inside its own request, and the cases under another mod's `EngagedBy` getter whose enemy stands in the band.
The 71 that pass on main are the controls: every unmounted case, out of reach, an
enemy that cannot act, Point-Blank Master, an enemy pressed against the Horse, melee and Horse-only attacks, dismount, deaths, a
displaced or moved rider and a held scene placement before the tick, a shooter that becomes visible only after native's refresh
or inside the enemy's own refresh, the two other native provocations, and three of the owner-review cases that native already
answers the same way without the repair (an enemy at the body's edge that dies inside another's request, a place native freed
taken by a holder that presses in, an enemy at the edge that has become an ally) of the round 15 and 16 cases (a hostile unit another mod keeps from engaging, a unit engaged from outside its enemy list at
the edge, and the like), and the recorded limit (a Horse hidden from an enemy that sees the rider: not added).

Lab files (`analysis-cache/mounted-ranged-aoo-20261209/`), final template: `r24-baseline-main-c7073746.log`,
`r24-mutation-unbound-worktree.log`, `r24-harness-bound.log`; hashes are in
[the validation record](evidence/mounted-ranged-aoo-provocation/windows-validation.json). The earlier reproductions are kept beside
them and listed in the same record: the first (62 behavior checks: 41 passed and 21 failed on main), the one after round 1
(77 behavior checks: 41 passed and 36 failed on main; bound 1,223/0), the one after round 2 (85: 44 and 41; bound 1,234/0), the
one after round 3 (96: 47 and 49; bound 1,250/0), the one after round 4 (104: 48 and 56; bound 1,264/0), the one after round 5
(107: 48 and 59; bound 1,268/0), the one after round 6 (108: 48 and 60; bound 1,269/0), the one after round 7 (109: 48 and 61;
bound 1,270/0) and the one after round 8, which the first candidate package was built on (110: 48 and 62; bound 1,271/0).

### Behaviors the mission lists

`MountedRangedProvocation` (MP) and `MountedRangedProvocationBinding` (MB) in the harness; `MountedRangedProvocationPolicyTests`
(PT) in the component tests; `Test-MountedRangedProvocationNativeContract.ps1` (NC) on the installed assembly.

| # | Behavior | Where |
| --- | --- | --- |
| 1 | Matched adjacent control, same result and cadence | MP: unmounted archer one request and reaction; mounted, both arrangements, the same requests for the same shot |
| 2 | The reaction targets the rider, never the Horse | MP: every request and reaction is the enemy's own, at the rider; Horse 0 |
| 3 | Out of reach | MP: 0.9 m and 5.6 m from the body, no request; the Horse's longer reach still follows through at 0.9 m; a rider placed 6 m from the saddle, moved 0.3 m by something other than its synchronizer, or held by a scene placement 0.4 m away borrows nothing, while a saddle carried 0.6 m by the mount keeps the rider seated |
| 4 | Reaction unavailable | MP: spent, disabled, waiting on initiative, moved this tick, prevented for the frame (asked, refused by native's gate), unable to act (not asked); counter and cooldown unchanged; both arrangements and unmounted |
| 5 | Native exemption | MP: Point-Blank Master (never queued) and `ImmuneToAttackOfOpportunity` (asked, refused inside native), both arrangements and unmounted; a Horse the enemy cannot see, or that is totally concealed from it, under a visible rider is a recorded limit (nothing is added); a shooter that has forgotten the enemy is asked about and refused by native's gate, as on foot; a shooter that becomes visible only after native's refresh, or inside the enemy's own refresh after native's admission check, is not threatened that tick, as on foot; a holder that forgets the shooter keeps holding it, as on foot, also one witnessed while the rider was unseated or before the pair's first tick; MB: no sight, no memory, total concealment of the rider; NC: the flag's native writers and the exact `IsEngage` and `IsReach` |
| 6 | Deduplication | MP: pressed enemy, with one and with three reactions, one request and one reaction; PT |
| 7 | Multiple threateners | MP: three on foot against two at the body plus one pressed, three at the body's edge, the first enemy arriving last, two pressed (one unable to see the Horse) plus one at the edge, a holder moving closer (also when it is the last one at the edge, so that nothing is added), a holder leaving and returning, and two holders leaving before two others arrive (native reuses the freed places): the same units as the unmounted control, one request each; the pressed ones first, in native's own order, then those at the edge in the order of the Horse's own holders ("Request order"; that is the control's order where their histories at the rider and at the Horse are the same, and can differ where they are not, as in the case of two enemies that step back to the edge); MB: two mounted pairs shooting in one tick, in both queue orders |
| 8 | Full or iterative routine | MP: three arrows on separate ticks (enemy with one reaction reacts once, with three reacts per arrow); two rolls in one tick; two shooters in one tick; each equal to its unmounted control, under both arrangements |
| 9 | Rider survives | MP: rider's shot and one Horse follow-through complete, two Standards, no movement, warning or retired order |
| 10 | Rider disabled or killed by the reaction | MP: outcome identical to the same strike from an enemy native already asks (existing policy, not a new rule) |
| 11 | Mounted melee | MP control: no roll queued, no request |
| 12 | Horse natural attack | MP control (rider spent, Horse attacks alone); MP 2 |
| 13 | Unmounted controls | MP ranged and melee; MB: native's own collection object is returned |
| 14 | Both combat modes | MP real time: adjacent requests and reaction equal the unmounted real-time control, out of reach none, the Horse's own attacks unchanged |
| 15 | Both initiative arrangements | every mounted turn-based MP case |
| 16 | Cancellation and lifecycle | MP: Stop, a click on a distant enemy during the routine (it does not replace the routine in flight here: every arrow and request stays on the adjacent enemy and the rider), a native tick that throws inside its loop (native's retry, equal to the unmounted control) and after its queue clear (nothing inherited by a provocation in the very next frame), dismount, enemy death, shooter death, displaced rider, held scene placement, the shooter's engagements cleared and the enemy engaging it again in the same tick, and the first holder's engagements cleared inside its own request (native's walk ends, native retries; equal to the unmounted control); MB: lookup failure at the tick, an enemy that cannot be read beside one that can, replaced controller (everything ended on its successor's first tick, queue empty or not), new pair generation, another pair owner, a tick that drains native's queue without the helpers (seam unbound or still bound), reset, seam not wholly bound, failing log sink, a request that throws inside native's loop, a nested request, a nested tick, the candidate sequence walked twice and abandoned, a holder that cannot be read at the shot's refresh, a rider that cannot be read at the tick's start, a tick without helpers that throws after its clear, an arrow that reaches a new controller before its first tick, and the holders' own life (reach, native `Clear`, dismount) |
| + | Review round 23 (C2, C4) | MP: native ends the rider's engagements while this mod reads for a hold that would begin: nobody is asked for the arrow of that tick, and the enemy answers a later one; the round-22 cases now use one gap mounted and on foot and show both arrows queued. NC: the patch-order check registers through production's own registration |
| + | Review round 22 (B1, B2) | MP: an enemy at the body's edge that first sees the shooter while, between this mod's reading and native's admission, its reach weapon is changed for an ordinary one (asked in that refresh) or it forgets the shooter (never asked); each equal to the on-foot control. NC: the installed Harmony runs the product's `TickUnit` prefix last and its postfix first beside another owner's default-priority patches, in both registration orders |
| + | Review round 21 (A1, A2) | MP: a pressed enemy that forgets the shooter between this mod's reading and native's admission is not asked; a second arrow rolled inside the first enemy's request leaves the enemy at the body's edge asked once; each equal to the on-foot control |
| + | Review round 20 (Z1, Z2) | MP: a holder refused under another mod's veto whose hold then ends for one refresh is not asked from the edge or pressed, and is asked once the veto ends; an enemy refused from the start with no registration against the mount is asked from the edge once the veto ends, also when another mod's earlier prefix registers the Horse; each equal to the on-foot control. PT: `RefusalStands` |
| + | Review round 19 (Y1) | MP: an enemy native refused to take against the rider steps to the body's edge and back under the veto (not asked), then the veto ends and native takes it (asked); equal to the on-foot control |
| + | Review round 18 (X1 to X3) | MP: an enemy that already holds the shooter and that another mod then keeps from engaging (kept, under the veto and after it forgot the shooter); the mount alone leaving combat while a holder that forgot the rider stood at the edge, through native's re-registration and a second arrow; a charmed enemy native registered against the shooter before the pair's first tick, whose charm then ends |
| + | Review round 17 (W1 to W9) | MP: two pressed enemies left after a history of edge holds, arrivals and departures (native's own collection, untouched, no line); a pressed enemy native refuses to take against the rider while it keeps an earlier registration against the Horse; the mount alone leaving combat inside the first request; the negative cases assert that native queued the shot; the mixed-order cases assert the native-first order; PT: a refused admission of the rider |
| + | Review round 16 (V9 to V16) | MP: a pressed enemy dies inside another pressed enemy's request while an edge enemy stands between them in the order (native's failure before the edge enemy is asked); the charm cases with the arrow rolled before the next refresh; a hostile unit another mod keeps from engaging with the Horse hidden; a unit native newly takes while an earlier holder keeps its own place; a registered unit becoming visible in the game's collection in mid-tick; a unit engaged from outside its enemy list at the edge on its first approach (limit); PT: `EngagesAtBody`, `AddedByBody` (the order tests of that round went with the order model in round 17); packaging: a `release` qualifier |
| + | Review round 15 (V1 to V7) | MP: the pressed enemy dies inside the request of an edge enemy asked after it; the mount dies and the pair ends inside the first request; a hostile unit another mod keeps from engaging, pressed and at the edge; a unit another mod registers after the holders diverged; a place native freed before the pair's first tick filled, then the first divergence by a retained holder; a place freed while watched after that; the charm cases shot at a separate hostile, one with the Horse alone hidden; an ally that remembers the rider alone; (the component tests of that round, for the holder order and the first veto rule, went with the order model in round 17) |
| + | Owner review F1 to F4 | MP: an enemy held at the body only dies inside another enemy's accepted request (no failure of the tick, nobody asked twice, an unrelated queued archer answered; both arrangements); the first holder leaving combat inside its own request (native's failure kept where native holds it, none where only the body does); another mod's `EngagedBy` getter that filters allies and returns a copy, with no ally, an ally that stays pressed, an ally that steps back to the body's edge, and an enemy at the edge that becomes an ally, each equal to the on-foot control; a place native freed taken by the next holder; MB: a build without the trace; PT: admission as an enemy, when the body's terms are read, what the game's collections leave out; NC: the installed Call of the Wild's patches applied to the real methods |
| 17 | PR #82 regressions | the 1,130 existing harness checks; MP 2 and 9 (adjacent: provoke, then follow-through); MP 3 (distant: no approach or attack) |

Limits: the harness and component tests run production members against a facade. Attack delivery, spending, death and movement
there are the facade's; they show the mod's decisions and the modelled native rules, not the game. The facade's attack command
keeps acting after its executor dies, so case 10 compares outcomes and does not show native interruption or the order of arrow,
reaction and Horse strike. The facade does not model Confusion, the before-initiative exception, force-move, the Mobility check,
untargetable units, the native reaction event or Manyshot's delivery, and it advances an enemy's reaction command right after the
engagement tick. The fixture has one mounted pair (no two mounted shooters), and it stands in for the rider synchronizer's
last-written position; the production reading of the saddle is exercised only in the game.

## Validation

See [the validation record](evidence/mounted-ranged-aoo-provocation/windows-validation.json) for commands, durations, counts and
log hashes. Budget `mounted-ranged-aoo-20261209`. Windows, installed Kingmaker 2.1.7b assemblies, pinned UMM 0.31.1 / Harmony12
compile references.

| Check | Source | Result |
| --- | --- | --- |
| `Test-Tiers.ps1 -Plan -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `b65d2100` | 4 steps selected: build, components, Validate-Source, the focused selection |
| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `b65d2100` (first implementation) | `TIER FAST PASS=4 FAIL=0` in 4.84 min: build; components 1,610/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,201/0; mounted ranged provocation native contract 31/0; lifecycle contract 116/0; presentation, Mounted Shield, Mounted Archery, selection, subscriber, localization and loader contracts) |
| Attack-path harness, after three assertions were tightened in self-review (test template only) | `11febee8` | bound 1,201/0; sites unbound 1,171/21 |
| After the round 1 corrections: components, native contract, harness bound, unbound and main baseline | working tree of `54b6cbf5` and `67a65a6a` | components 1,611/0; native contract 45/0; harness bound 1,223/0; unbound 1,171/36 on the branch and on main `c7073746` (the same lines) |
| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `67a65a6a` (round 2's candidate) | `TIER FAST PASS=4 FAIL=0` in 4.33 min: 15 of 15 focused children (attack-path harness 1,223/0; mounted ranged provocation native contract 45/0; lifecycle contract 116/0) |
| After the round 2 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,613/0; native contract 53/0; harness bound 1,234/0; unbound 1,174/41 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `b06dfee7` (round 3's candidate) | `TIER FAST PASS=4 FAIL=0` in 4.51 min: components 1,613/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,234/0; mounted ranged provocation native contract 53/0; lifecycle contract 116/0). The first attempt was refused by the gate wrapper while another lab held its runtime reservation; it ran when that cleared |
| After the round 3 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,611/0 (the policy tests were rewritten: eight replace ten); native contract 66/0; harness bound 1,250/0; unbound 1,177/49 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `e643b6cb` (round 4's candidate) | `TIER FAST PASS=4 FAIL=0` in 7.08 min: components 1,611/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,250/0; mounted ranged provocation native contract 66/0; lifecycle contract 116/0). It ran when another lab's runtime reservation cleared |
| After the round 4 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,611/0; native contract 72/0; harness bound 1,264/0; unbound 1,178/56 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `184fe745` (round 5's candidate) | `TIER FAST PASS=4 FAIL=0` in 3.98 min: components 1,611/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,264/0; mounted ranged provocation native contract 72/0; lifecycle contract 116/0) |
| After the round 5 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,611/0; native contract 74/0; harness bound 1,268/0; unbound 1,178/59 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `92e74325` (round 6's candidate) | `TIER FAST PASS=4 FAIL=0` in 3.63 min: components 1,611/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,268/0; mounted ranged provocation native contract 74/0; lifecycle contract 116/0) |
| After the round 6 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,611/0; native contract 74/0; harness bound 1,269/0; unbound 1,178/60 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `65fdf650` (round 7's candidate) | `TIER FAST PASS=4 FAIL=0` in 3.71 min: components 1,611/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,269/0; mounted ranged provocation native contract 74/0; lifecycle contract 116/0) |
| After the round 7 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,611/0; native contract 74/0; harness bound 1,270/0; unbound 1,178/61 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `3ac12343` (round 8's candidate) | `TIER FAST PASS=4 FAIL=0` in 3.96 min: components 1,611/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,270/0; mounted ranged provocation native contract 74/0; lifecycle contract 116/0) |
| After the round 8 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,611/0; native contract 74/0; harness bound 1,271/0; unbound 1,178/62 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `750e76c5` (round 9's candidate; the head whose code the later, documentation-only commits keep) | `TIER FAST PASS=4 FAIL=0` in 5.92 min: components 1,611/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,271/0; mounted ranged provocation native contract 74/0; lifecycle contract 116/0) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `185e157a` (round 10's candidate; documentation and records only on top of `750e76c5`) | `TIER FAST PASS=4 FAIL=0` in 5.40 min: components 1,611/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,271/0; mounted ranged provocation native contract 74/0; lifecycle contract 116/0) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `c9def7a7` (round 11's candidate; documentation and records only on top of `750e76c5`) | `TIER FAST PASS=4 FAIL=0` in 3.58 min: components 1,611/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,271/0; mounted ranged provocation native contract 74/0; lifecycle contract 116/0) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `0ba05a6c` (round 12's candidate; documentation and records only on top of `750e76c5`) | `TIER FAST PASS=4 FAIL=0` in 4.09 min: components 1,611/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,271/0; mounted ranged provocation native contract 74/0; lifecycle contract 116/0) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `422f9127` (round 13's candidate, accepted; documentation and records only on top of `750e76c5`) | `TIER FAST PASS=4 FAIL=0` in 6.20 min: components 1,611/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,271/0; mounted ranged provocation native contract 74/0; lifecycle contract 116/0) |

| `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MmrAttackOrdersFocused.ps1` (the one Candidate run, after review acceptance) | `e532a8e6` (the commit the package is built from; documentation and records only on top of `750e76c5`) | `TIER CANDIDATE PASS=8 FAIL=0` in 7.70 min: build; components; Validate-Source; the 15 focused children (attack-path harness 1,271/0; native contract 74/0; lifecycle contract 116/0); `Test-Harness.ps1` (234 s); `Test-PairedActivationContracts.ps1`; `Test-RuntimeArtifactManifestContract.ps1`; assembly contracts for Kingmaker 844/0. Offline verification only |
| `scripts/Package.ps1 -ArtifactQualifier ranged-aoo-provocation` (Windows PowerShell 5.1, local alias branch `codex/mounted-combat-ranged-aoo-native` at the same commit) | `e532a8e6` | `PASS diagnostic package` in 0.74 min; identities under "Owner playtest". The DLL is byte-identical to the one the Candidate tier tested (same SHA-256) |
| `scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1 -Scenario mod-load-smoke -WhatIf` | `e532a8e6`, the package above | `Runtime WhatIf purity PASS` in 0.81 min. The live smoke was not run |

| Owner review, reproduction: the harness with the new F1 to F3 cases against the unchanged product source | `03f63bf7` product source, working-tree template | 1,272 passed, 8 failed: the F1 case and its two unexpected tick failures, three of the four F2 cases, the F3 case, and one existing case whose native queue failure had been tolerated silently |
| Owner review, after the correction: components, native contract, packaging-core test, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,614/0; native contract 89/0 (15 of them the installed Call of the Wild composition); `Test-QualificationPackaging.ps1` 27/0 (five new cases); harness bound 1,278/0; unbound 1,181/65 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `07561c75` (the owner-review correction; round 15's candidate) | `TIER FAST PASS=4 FAIL=0` in 7.57 min: components 1,614/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,278/0; mounted ranged provocation native contract 89/0; lifecycle contract 116/0) |
| Round 15, reproduction: the harness with the new cases against the previous commit's product source | `07561c75` product source (the round-15 review snapshot), working-tree template | 1,279 passed, 10 failed |
| After the round 15 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,617/0; native contract 90/0; harness bound 1,287/0; unbound 1,185/70 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `35a824f2` (round 16's candidate) | `TIER FAST PASS=4 FAIL=0` in 4.21 min: components 1,617/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,287/0; mounted ranged provocation native contract 90/0; lifecycle contract 116/0) |
| Round 16, reproduction: the harness with the new cases against the previous commit's product source | `35a824f2` product source (the round-16 review snapshot), working-tree template | 1,285 passed, 9 failed |
| After the round 16 corrections: components, native contract, packaging-core test, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,615/0; native contract 90/0; `Test-QualificationPackaging.ps1` 30/0; harness bound 1,294/0; unbound 1,193/69 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `a5d29a50` (round 17's candidate) | `TIER FAST PASS=4 FAIL=0` in 3.66 min: components 1,615/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,294/0; mounted ranged provocation native contract 90/0; lifecycle contract 116/0) |
| Round 17, reproduction: the harness with the new cases against the previous commit's product source | `a5d29a50` product source (the round-17 review snapshot), working-tree template | 1,286 passed, 11 failed |
| After the round 17 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,610/0; native contract 90/0; harness bound 1,297/0; unbound 1,197/68 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `5455850c` (round 18's candidate) | `TIER FAST PASS=4 FAIL=0` in 3.19 min: components 1,610/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,297/0; mounted ranged provocation native contract 90/0; lifecycle contract 116/0) |
| Round 18, reproduction: the harness with the new cases against the previous commit's product source | `5455850c` product source (the round-18 review snapshot), working-tree template | 1,297 passed, 4 failed |
| After the round 18 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,610/0; native contract 90/0; harness bound 1,301/0; unbound 1,197/72 on the branch and on main `c7073746` (the same lines) |

| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `c42bd974` (round 19's candidate) | `TIER FAST PASS=4 FAIL=0` in 3.25 min: 15 of 15 focused children (attack-path harness 1,301/0; mounted ranged provocation native contract 90/0) |
| Round 19, reproduction: the harness with the new case against the previous commit's product source | `c42bd974` product source (the round-19 review snapshot), working-tree template | 1,301 passed, 1 failed |
| After the round 19 corrections: components, native contract, harness bound, unbound and main baseline | the working tree that became `501be277` (the code; this handoff's round 19 text follows in the next commit, because the script that writes it failed when `501be277` was made) | components 1,610/0; native contract 90/0; harness bound 1,302/0; unbound 1,198/72 on the branch and on main `c7073746` (the same lines) |
| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `81321e63` (round 20's candidate) | `TIER FAST PASS=4 FAIL=0` in 3.66 min: 15 of 15 focused children (attack-path harness 1,302/0; mounted ranged provocation native contract 90/0) |
| Round 20, reproduction: the harness with the two new cases against the previous commit's product source | `81321e63` product source (the round-20 review snapshot), working-tree template | 1,302 passed, 2 failed |
| After the round 20 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,610/0; native contract 90/0; harness bound 1,304/0; unbound 1,199/73 on the branch and on main `c7073746` (the same lines) |
| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `ecb3f5cb` (round 21's candidate) | `TIER FAST PASS=4 FAIL=0` in 3.19 min: 15 of 15 focused children (attack-path harness 1,304/0; mounted ranged provocation native contract 90/0) |
| Round 21, reproduction: the harness with the two new cases against the previous commit's product source | `ecb3f5cb` product source (the round-21 review snapshot), working-tree template | 1,304 passed, 2 failed |
| After the round 21 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,610/0; native contract 90/0; harness bound 1,306/0; unbound 1,200/74 on the branch and on main `c7073746` (the same lines) |
| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `d1850a81` (round 22's candidate) | `TIER FAST PASS=4 FAIL=0` in 3.14 min: 15 of 15 focused children (attack-path harness 1,306/0; mounted ranged provocation native contract 90/0) |
| Round 22, reproduction: the harness with the two new cases against the previous commit's product source | `d1850a81` product source (the round-22 review snapshot), working-tree template | 1,306 passed, 2 failed |
| After the round 22 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,610/0; native contract 93/0; harness bound 1,308/0; unbound 1,201/75 on the branch and on main `c7073746` (the same lines) |
| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `691aad5d` (round 23's candidate, accepted) | `TIER FAST PASS=4 FAIL=0` in 3.31 min: 15 of 15 focused children (attack-path harness 1,308/0; mounted ranged provocation native contract 93/0) |
| Round 23, reproduction: the harness with the new case against the previous commit's product source | `691aad5d` product source (the round-23 review snapshot), working-tree template | 1,308 passed, 1 failed |
| After the round 23 corrections: components, native contract, harness bound, unbound and main baseline | working tree of the commit that records this row | components 1,610/0; native contract 93/0; harness bound 1,309/0; unbound 1,201/76 on the branch and on main `c7073746` (the same lines) |
| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `5f5bca8b` (round 24's candidate, accepted) | `TIER FAST PASS=4 FAIL=0` in 3.12 min: 15 of 15 focused children (attack-path harness 1,309/0; mounted ranged provocation native contract 93/0) |
| `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MmrAttackOrdersFocused.ps1` (the one Candidate run of the correction, after review acceptance) | `5f5bca8b` (the commit the package is built from) | `TIER CANDIDATE PASS=8 FAIL=0` in 6.63 min: build; components; Validate-Source; the 15 focused children (attack-path harness 1,309/0; native contract 93/0); `Test-Harness.ps1` (202 s); `Test-PairedActivationContracts.ps1`; `Test-RuntimeArtifactManifestContract.ps1`; the Kingmaker assembly target. Budget `mounted-ranged-aoo-owner-review-20261210`, 44.95 of 90 min spent after it |
| `scripts/Package.ps1 -ArtifactQualifier ranged-aoo-provocation-2` (Windows PowerShell 5.1, local alias branch `codex/mounted-combat-ranged-aoo-native` fast-forwarded to the same commit) | `5f5bca8b` | `PASS diagnostic package` in 0.67 min; identities under "Owner playtest". The DLL is byte-identical to the one the Candidate tier tested (same SHA-256). The first package and its manifest are unchanged (same SHA-256 before and after) |
| Startup smoke of the new package | not run | Neither the `-WhatIf` dry run nor the live smoke was run for this package: the installed game holds the owner's playthrough, and a live run needs the owner's word first |

The commits from `750e76c5` to `03f63bf7` change this handoff and the records only; the owner-review correction after them
changes production code again, under the budget `mounted-ranged-aoo-owner-review-20261210` (a new assignment: the first budget
had 16.88 of its 90 minutes left). The Fast gate on a head is recorded in the commit that follows it (a commit cannot record a
gate on itself). Full was not run, by the validation policy. The component and contract runs made directly are console output without a log; each
Fast gate repeats both and has a hashed log.

## Independent review

Developer self-review first, then a direct read-only Codex review of the pushed head (the owner's pattern since 2026-12-09; the
agent-review controller is not used). Briefs, results and event streams are in the lab under
`analysis-cache/mounted-ranged-aoo-20261209/codex-rNN/`.

Self-review before round 1 tightened three harness assertions (native's requests where an enemy cannot react or the shooter is
immune; no engagement written) and restored two unrelated lines of a planning document that a documentation edit had re-encoded.

### Round 1 (`ac9c4743`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 16.2 min): CHANGES REQUIRED

All nine findings were accepted and corrected.

| Finding | Disposition |
| --- | --- |
| F1 (blocking). Native clears its queue before its last pass; a tick that throws there ran no postfix, so the record survived and a later non-ranged provocation of the rider would inherit the arrow's contribution. A skipped tick's postfix, or another controller's, cleared records wrongly | **Fixed.** The record now ends at native's own queue `Clear`, a third bound call site (`NativeProvocationQueueCleared`), for that controller only; the tick postfix is gone. Harness: a tick that throws after its clear, then another native provocation of the rider (nothing inherited); a tick that throws inside its loop (native's retry kept, equal to the unmounted control) |
| F2 (blocking). A rider the relationship still holds but a scene placed metres from the saddle could be struck from the Horse's location | **Fixed.** The contribution requires the rider's position inside the mount's body radius, at the roll and at the tick (`MountedRangedProvocationPolicy.Applies`). Harness: rider placed 6 m away between the arrow and the tick |
| F3 (blocking). A totally concealed Horse exempted a visible rider (the supplement was native's engagement of the mount) | **Fixed.** Candidates are the rider's remembered enemies that satisfy native's engagement terms for the rider, with reach measured to the mount's body by native's own `IsReach`; the mount's concealment plays no part. Harness: the Horse alone concealed, matched with the unmounted control |
| F4 (blocking). An earlier transpiler could change the cause (admit melee rolls) or the target (another closure local) and the seam still reported bound; a half-bound seam kept recording | **Fixed.** The roll handler must be the installed method whole (16 instructions, both guards, every branch target, no extra label or exception marker). The tick's loop body is verified from the closure's construction to native's `ForEach` (one local throughout, filled from the queue enumerator, the exact delegate, constructor and `ForEach`) with no label or exception boundary inside it, and the queue clear after it. The helpers act only when both methods are bound. Contract script: eighteen refused shapes, the joint rule, and the real transpile now compares labels and exception markers too |
| F5 (should-fix). A record could follow the rider into a replacement pair | **Fixed.** The record names the mount and the pair generation (`MountedPairGeneration`); both must match at the tick (`SamePair`). Dispose resets the bridge. Harness: a new generation, a reset |
| F6 (should-fix). Logging one rider's line could lose another rider's contribution, and a throwing exception logger could escape into native's loop | **Fixed.** Line formatting and both logger calls are contained and never throw; the line is closed before candidates are chosen. Harness: every logger call throws |
| F7 (should-fix). A later request for another cause could be credited to the shot's line; lines were unbounded and logged shots the repair added nobody to | **Fixed.** Only answers in the shot's own frame are recorded and a stale line is closed first; a line is logged only when the repair added candidates; at most 200 lines a session. Harness: a forced reaction in the frame after a faulted tick; the cap; no line for a pressed-only threatener |
| F8 (should-fix). The harness could not detect a reversed request order; the handoff promised a refusal line per later arrow although native coalesces rolls within a tick | **Fixed.** The facade records every request at `AttackOfOpportunity` entry; the three-threatener case asserts that order with the pressed enemy last in the fixture; new cases for two rolls in one tick and two shooters in one tick against unmounted controls. The playtest wording is corrected |
| F9 (should-fix). The unbound build skipped the request assertions; the unbound script could exit 0 after a crash | **Fixed.** The same assertions run in both builds (the unbound failures rose from 21 to 36); the unbound run requires a non-empty run, the program's own total line and an exit code consistent with its failures |

Developer review of the corrections before round 2 found one more exactness gap and closed it: the candidates are drawn from every
unit the rider remembers (`Memory.UnitsList`), not only those its group counts as enemies, because native's request requires only the
target's memory of its attacker. Harness: an enemy with one-sided hostility, matched with the unmounted control.

Codex's coverage notes are answered by the same cases: displaced rider, Horse-only concealment, request order, same-tick rolls, both
arrangements for the unavailable and exempt cases, the real-time Horse's attacks, a tick fault after the clear, a new pair
generation and a reset. Its remarks on what the facade omits are in the limits above.

### Round 2 (`67a65a6a`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 13.75 min): CHANGES REQUIRED

Round 1's F6, F8 and F9 were confirmed resolved; the rest were judged partly resolved, with the findings below. All were accepted.
One (G2) is corrected in part and its remainder is a recorded limit, with the reason. The table records what was done then; round 3
replaced four of these corrections with a different design (the evaluation at the request, the merge by the mount's engagement
order, the binding number and the 0.5 m tolerance).

| Finding | Disposition |
| --- | --- |
| G1 (blocking). `IsReach(mount, hand)` also requires sight of the mount, so an enemy that sees the rider and not the Horse was omitted | **Fixed.** Only the distance inequality of `IsReach` is evaluated against the mount (the attacker's own corpulence and threat-hand range); sight and concealment are the rider's. `IsReach` and `IsEngage` are pinned instruction for instruction in the contract script. Harness: the Horse alone out of the enemy's sight, matched with the unmounted control |
| G2 (blocking). Current memory does not reproduce native engagement history: (a) an engaged enemy that forgets the rider is retained on foot and dropped at the body; (b) an enemy that newly engages an archer who has forgotten it is asked on foot (and refused by native's gate) and was not asked at the body; (c) an enemy that left combat keeps its stale engagement on foot | **(b) fixed; (a) and (c) recorded as a limit.** Candidates are now drawn from the population the tick itself refreshes (`Game.State.Units`), not from the rider's memory; the target's memory is left to native's request. Harness: the shooter does not remember the enemy (asked and refused, as on foot). The bridge keeps no engagement history, so retained and stale engagements are not reproduced; see "No engagement history" under the scope limits for why the available substitute was rejected |
| G3 (blocking). The three-enemy case asserted different request orders on foot (`1,2,3`) and mounted (`3,1,2`) | **Fixed.** When units are added, the whole sequence is asked in the order native engaged the units with the pair's body (`MountedRangedProvocationPolicy.InBodyOrder` over the mount's own `EngagedBy`). Harness: the mixed case now requires the unmounted order exactly; three enemies all at the edge; the first enemy arriving last. Component test of the merge |
| G4 (blocking). The radius check accepted a rider whose scene placement is held inside the Horse's radius, and rejected a seated rider on an offset saddle | **Fixed.** Seatedness is the rider synchronizer's own reading (`RiderMovementAgent.RiderOnSaddle`: configured, no scene placement held, within 0.5 m of the saddle point), at the roll and at the tick. Harness: a placement held 0.4 m from the saddle; the 6 m case kept. Component test |
| G5 (blocking). A record made under one binding could be used after the tick was rebuilt unbound and bound again | **Fixed.** Each build of either method is a new binding number (`MountedRangedProvocationSeam.BoundEpoch`, zero unless both are bound); the record carries it and must match at the tick. Harness: bound, rebuilt unbound and drained natively, rebuilt bound, then a cast (nothing added); a rebuild before the tick. Contract script: the number is zero while unbound and changes on a rebuild |
| G6 (blocking). The tick matcher did not establish which set supplied the enumerator | **Fixed.** The one enumerator in the method must come from `ldarg.0; ldfld m_UnitsProvokeAttackOfOpportunity; callvirt GetEnumerator` into the local whose `Current` fills the closure and whose `MoveNext` branches back to the loop body. Contract script: the synthetic method now contains the acquisition and `MoveNext`; refused shapes for another set, another `Current` local, another `MoveNext` local and a `MoveNext` that returns elsewhere |
| G7 (should-fix). An abandoned controller stayed referenced | **Fixed.** A call from another controller releases the records and the reference, and nothing is held between shots. The trace now closes with native's own enumeration, not at the clear. Harness: the new controller's first tick releases everything, before any shot |
| G8 (should-fix). A replacement pair owner can have the same generation | **Fixed.** The record carries the exact `PairOwner` object; it must be the same at the tick. Harness and component test |
| G9 (should-fix). A frame does not identify a request; tracing continued past the cap | **Fixed.** The candidates are handed to native as a sequence that knows the unit native currently holds; only that unit's answer for that rider is recorded, and the line closes when the enumeration ends (normally or by an exception). Past the cap no line is built. Harness: see G10 |
| G10 (should-fix). Two fault tests passed with the original failure mechanism | **Fixed.** The post-clear case samples and provokes right after the faulted tick. The trace case throws inside the first enemy's request, then the second enemy reacts to the rider for another cause in the same frame: the shot's line credits neither |
| G11 (note). The real-IL comparison ignored operands and branch destinations; the unbound runner accepted inconsistent totals | **Fixed.** The comparison now requires the same operand everywhere else, each branch landing on the corresponding instruction and each local the same slot. The unbound run requires its printed totals, its `FAIL` lines and its exit code (0 or 1) to agree |
| G12 (note). The validation record lacked the candidate runs | **Fixed.** The record lists every run named here with its log hash |
| Coverage notes (rows 8-10, 14-17) | Coalesced and two-shooter cases run under both arrangements; the death, dismount and displaced cases assert the exact requests against unmounted controls; the Stop and new-order cases assert every request's attacker and target. One unreadable candidate no longer discards the others. What the facade cannot show (Manyshot delivery, interruption timing, the order of arrow, reaction and Horse strike) stays in the limits above and in the native rows below |

Developer review of these corrections found and removed one defect of its own before the push: the first form of the G7
correction read `Game.CombatEngagementController` to learn the live controller, but native sets that property only while the top
game mode is Default, so it is null under Pause, Dialog and Cutscene. The release rule now uses the controller that is actually
calling.

### Round 3 (`b06dfee7`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 14.23 min): CHANGES REQUIRED

G1, G8 and G10 were confirmed resolved; the rest were judged partly resolved, with the findings below. H1, H2 and H3 have one cause:
the round 2 design decided who threatens the rider when the request is made, while native decides it in its engagement refresh and
keeps a history. They are corrected together by the design described under Repair (the holders at the pair's body, decided in
step with native's `TickUnit` and ended with native's `Clear`), which replaces the round 2 evaluation and its recorded limit.

| Finding | Disposition |
| --- | --- |
| H1 (blocking). The scan at the request can admit an enemy native's refresh did not (concealment lifted between the refresh and the provocation loop of one tick) | **Fixed.** Nothing about a holder is decided at the request. Holders are decided right after native's own `TickUnit(unit)` and only read in the provocation loop. Harness: the shooter becomes visible between the refresh and the loop (nobody asked, on foot and mounted) |
| H2 (blocking). A holder native witnessed is lost when it forgets the rider, or when the rider falls unconscious, although native keeps a holder for as long as it engages | **Fixed.** Native's rule is applied whole: admission needs memory and a conscious rider; retention needs only that the unit still engages (natively or at the body). An always-body-only enemy is witnessed too, because holders are kept continuously while the pair is mounted, not only for a pending shot. Harness: a pressed enemy that forgets the shooter after the arrow while the pair shifts so that it is in the body's reach only, matched with the unmounted control. Component test of the rule |
| H3 (blocking). The merge by the mount's engagement order reverses native's own requesters when one of them cannot see the Horse | **Fixed.** The order is the order units came to hold the rider (the refresh order for simultaneous admissions), and the mount's own engagement plays no part. Harness: two pressed enemies, the first unable to see the Horse, and one at the edge, matched with the unmounted order |
| H4 (blocking). The tick matcher accepts the enumerator local being overwritten between the verified acquisition and the loop | **Fixed.** The whole loop must be contiguous and unlabelled apart from its two own labels: acquisition, store, branch to the condition at the start of native's protected region, body, condition, exit, then the clear. Contract script: refused shapes for a second store of the local, an instruction inside the condition, a second branch target on the body, a missing or different protected region and a boundary inside the body |
| H5 (blocking). Running a transpiler without installing its result (reading the current instructions) changed the binding number and dropped a live record; the number wraps | **Fixed.** There is no binding number. A record is valid exactly while native's own queue holds its rider, checked against the queue at the start and the return of every tick. Contract script: the queue reading on a real installed controller. Harness: a tick that drains the queue without the helpers, with the seam reporting unbound and still reporting bound. The last contract check is relabelled (it reports the latest build, after the patches were removed) |
| H6 (should-fix). The 0.5 m tolerance fails a rider whose saddle was carried further between the synchronizer's write and the tick | **Fixed.** Seated is: configured, no scene placement held, and the rider still at the position the synchronizer last wrote. Harness: the saddle carried 0.6 m (still seated); the rider moved 0.3 m by something else (not seated); the held placement and 6 m cases kept. The harness fixture still stands in for the production anchor read (`RiderMovementAgent.RiderOnSaddle`), which only native play exercises |
| H7 (should-fix). An unbound tick leaves the record, rider, mount and pair owner referenced; the successor test queued the rider | **Fixed.** The tick's own prefix and postfix (ordinary patches, present whatever the transpiler did) end records the queue no longer holds and forget everything while the seam is unbound; native's `Clear` at leaving combat (native makes the units in combat leave it when combat ends and when an area is unloaded) ends holders and records; the controller is referenced weakly. Harness: nothing kept while the tick stays unbound; a successor controller with an empty queue and with the rider queued |
| H8 (should-fix). The trace does not identify the request invocation (a nested request, a nested traced tick, double enumeration, an abandoned enumerator) | **Fixed.** The last answer before native moves on is kept, so a nested request does not replace native's own; each enumeration has its own trace and restores the one it interrupted; an enumeration abandoned by an exception leaves the current unit unanswered; a trace left open is dropped at the next tick's start or queue clear. Harness: a refused request nested in native's accepted one; the sequence walked twice and then abandoned |
| H9 (should-fix). A ranged natural weapon's roll is recorded | **Not changed, with the reason.** Native queues that roll on foot, and the required behavior is parity with the unmounted attack. The mission excludes the mount's natural attacks and the rider's melee, which never reach the ranged roll handler; the wording of my review brief ("natural attacks") was broader than the mission. Harness: a ranged natural weapon's roll, mounted equal to unmounted. Recorded under the scope limits |
| H10 (note). Three validator claims exceeded their assertions | **Fixed.** The unbound run requires at least as many `PASS` lines as its printed total. The real-rewrite comparison compares each exception marker's kind and catch type. `IsReach`, `IsEngage`, `TickUnit` and the roll handler are pinned with their branch destinations as well as their instructions |
| Coverage notes | Shooter death and enemy death now follow native's own path (the unit leaves combat and native's `Clear` runs) and assert the exact requests, on foot and mounted; the new-order case asserts the exact request sequence; an unreadable enemy beside a readable one; native's motion and per-frame prevention gates, matched with the unmounted control. Not added: two mounted shooters (the fixture has one pair), one ordered stream of arrow, reaction and Horse strike with a real interrupt (the facade's attack command keeps acting after its executor dies, so it could not show the order it would claim to), and a same-geometry real-time Horse reference. These stay in the limits and in the native rows |

Codex's open questions: two controllers receiving rolls (a roll delivered to a controller other than the one that ticks is now
ignored and erases nothing); a saddle far outside the mount's footprint (recorded under the scope limits); native's live key
collection during a reaction (recorded under the scope limits).

### Round 4 (`e643b6cb`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 17.97 min): CHANGES REQUIRED

H6 and H9 were confirmed resolved (the ranged natural weapon is accepted as in scope); the review confirmed that the holders are read
only by the provocation loop, that no native collection, counter or cooldown is written, and that the 0.2.18 Horse dispatch,
movement and retained order are untouched. It found thirteen further items in how the holders are seeded, ordered and
invalidated. All were accepted.

| Finding | Disposition |
| --- | --- |
| J1 (blocking). A refresh that fails to read a unit leaves its earlier "at the body" reading in place | **Fixed.** A unit that cannot be read holds nobody at the body for that refresh (it stays only as native's own holder, if native holds it). Harness: a holder whose concealment read throws at the shot's refresh is not asked |
| J2 (blocking). The holders were created lazily, so a hold native witnessed while the rider was unseated, or on the pair's first tick before native's refresh dropped it, was lost | **Fixed.** At the start of every tick, before native refreshes anybody, each mounted rider without holders starts from native's own, and native's own holders are kept whether or not the rider is seated. Harness: both histories, the first matched with the unmounted control |
| J3 (blocking). Substituting native's order into the holders' places reversed the order when a holder at the edge moved closer | **Fixed.** The holders are kept in a dictionary that is added to and removed from as native's own is, and each is asked as itself, in that dictionary's order: the order native gives for the same history. Harness: a holder moving closer, and a holder leaving and returning, each equal to the unmounted order |
| J4 (blocking). Queue membership cannot tell an arrow's record from a later cast when a tick without helpers cleared the queue and threw, or the rider was queued again before the next reading | **Fixed.** A tick that calls none of the helpers ends every record made before it started (at its return, or at the next tick's start when it threw). Harness: the tick without helpers throws after its clear and the rider is queued again at once; nothing is added to the cast |
| J5 (blocking). Native's `Clear` for the rider dropped the shot's record although native's queue still held the rider | **Fixed.** `Clear` ends holds only; the record ends with native's queue and with its pair. Harness: the conscious shooter's engagements are cleared between the arrow and the tick and the enemy engages it again in that tick, matched with the unmounted control |
| J6 (blocking). The postfix read the body's terms after native's refresh of the unit, so a change inside that refresh (a disengagement's reaction) was seen though native had already decided | **Fixed.** The body's terms and the memory term are read in a prefix of `TickUnit`, before native's own reads; the postfix only reads native's own answer and applies the rule. Harness: the shooter becomes visible inside the enemy's own refresh after native's admission check (nobody asked, on foot and mounted) |
| J7 (blocking). The copy handed to native kept going where native's walk of its live collection would have thrown | **Fixed.** The sequence steps native's own collection and the holders along with the candidates, through native's last step; a change to either ends the walk with the same exception at the same step. Harness: the first holder's engagements are cleared inside its own request: the tick faults, the second holder is not asked in that tick, native retries, on foot and mounted alike. The recorded limit about the live collection is removed |
| J8 (blocking). The matcher accepted a loop exit that jumps past the queue's clear, a region without native's finally, and a same-named `ForEach` | **Fixed.** The exit must land on native's two clears, through native's finally that disposes the same enumerator, with nothing between them; the game's own `ForEach` is matched by identity. Contract script: the synthetic method now has the finally and both clears; five more refused shapes |
| J9 (blocking). A roll delivered to a new controller before its first tick was ignored while the previous controller still existed | **Fixed.** State is kept per controller (a weak table); a record belongs to the controller that received the roll. Harness: the arrow reaches a new controller before its first tick and is answered on it |
| J10 (should-fix). The observer copied the pair roster for every unit and kept the last riders in a static list | **Fixed.** Riders and pairs are read once per tick into the controller's state and let go at the tick's return; the roster is read in place; nothing static holds actors; records of retired pairs are ended at every tick's start |
| J11 (should-fix). A nested tick erased the outer walk's trace | **Fixed.** Open traces are a list; an answer goes to the innermost walk holding that unit; a trace is dropped at a tick's start only when no tick is in progress. Harness: a native tick started inside native's accepted request |
| J12 (should-fix). Several assertions could pass with the behavior broken | **Fixed where the facade allows.** The click on a distant enemy never replaced the routine in flight; the case now says so and asserts the target of every arrow. Two mounted pairs shooting in one tick, in both queue orders (each rider's holders are its own). The two trace walks now differ in what they ask, so shared answers would show. Not added: a same-geometry real-time Horse reference and one ordered stream of arrow, reaction and Horse strike (see the limits); the production saddle reading is not compiled into the harness |
| J13 (note). Validators | **Fixed.** The harness program counts every line it prints and the runner requires the lines received to equal them. The caller scan decodes every method body instruction by instruction (49,523 bodies, none unreadable) and also pins `Clear`'s callers. The `Clear` pin includes the removal of the unit from each counterpart's dictionary |

Codex's remaining open question (a saddle far from the mount's centre, or a mount carried far between two synchronizer writes) is
recorded under the scope limits; which supported placements reach such a separation is for the playtest.

### Round 5 (`184fe745`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 18.58 min): CHANGES REQUIRED

J2 (membership), J5 and J8 (the reported shapes) were confirmed resolved, the rest partly. The brief asked for each finding to be
labelled as needed before an owner playtest of the reported case or as hardening. The review named K1 and K9 for the playtest, K2
and K3 for request-order parity with several enemies, and the rest as hardening that needs another mod's handler acting inside
native's tick, an exception inside native's tick, or a second engagement controller. It again found no bypass of the roll
exemption, no native engagement write, no reaction spend or refund by the bridge, and no change to the 0.2.18 Horse dispatch and
retained-order paths.

| Finding | Disposition |
| --- | --- |
| K1 (blocking). A relationship lookup that fails at the tick's start left the rider's earlier holders usable in the provocation loop | **Fixed.** Holders are used only for a rider that the tick's start read successfully; a failure is contained per rider, and that rider's holders and record end. Harness: the lookup throws once at the tick's start after the earlier holder has walked away (nobody asked) |
| K2 (blocking). With nothing to add, native's collection was returned although its order differed from the holders' (the last enemy at the edge moved to pressed) | **Fixed.** Native's object is returned only when it has the same units in the same order; otherwise the holders' order is handed to native (no log line: nothing was added). Harness: that history, equal to the unmounted order, with native's own (different) order shown |
| K3 (blocking). Dropping an empty holders' dictionary lost the places native reuses; the first seed cannot know places native had already freed | **Fixed for every history the bridge witnesses; the first seed recorded as a limit.** The dictionary is kept while the pair is that pair, also when empty, and emptied only where native empties its own (`Clear`). Harness: two holders leave and two others arrive; native asks the later arrival first, and so does the mounted pair. Limit: "Order after the first mounting" |
| K4 (should-fix). An arrow delivered during a tick without helpers survived that tick's drain; a skipped tick loses a legitimate arrow | **First part fixed; second recorded.** A record made while a tick is running ends with that tick when the tick called no helper. Observing native's enqueue method was not adopted (see "A tick that fails early") |
| K5 (should-fix). A reading taken before a refresh survived native's `Clear` during that refresh; seatedness was the tick-start answer | **Fixed.** `Clear` invalidates the readings of refreshes in progress for that unit, as holder or as rider; seatedness is read at the individual refresh, for units that remember or hold the rider |
| K6 (should-fix). Nested refreshes and ticks shared one reading | **Fixed.** Each refresh has its own reading (a stack); a postfix without a matching reading treats the unit as unread; a tick started inside the controller's own tick is part of that tick; a tick of an earlier frame that never returned is unwound |
| K7 (should-fix). Updating the "at the body" flag changed the collection a walk watches | **Fixed.** The flag is kept beside the holders' dictionary; only a unit starting or ceasing to hold changes the watched collection |
| K8 (should-fix). A controller switch was treated as retirement; a throwing final tick keeps its riders | **Fixed for the switch; the rest recorded.** State is let go only for a controller not heard from for more than a frame, so two controllers that both keep ticking keep their own. Harness: the replaced controller's state is gone three frames later; a successor's first arrow. Limit: "Re-entrancy" |
| K9 (should-fix before the playtest). The positive playtest step could pass on 0.2.18 with a pressed enemy | **Fixed.** Step 3 now requires the `mountBodyThreateners=[<enemy>:accepted]` line and says how to get the enemy to the Horse's edge |
| K10 (note). Walks that escape native's `ForEach` | **Fixed where it mattered.** Both watched enumerators are taken when the sequence is handed over, as native takes its own; a walk beyond eight in progress has no trace instead of evicting an active one; what a thrown tick left open is unwound at the controller's next tick |
| K11 (note). Changed call opcodes were accepted; the `ForEach` lookalike was an instance method | **Fixed.** Every pinned call must have the installed opcode. Contract script: a static lookalike of the same name and signature, and two wrong-opcode shapes |
| K12 (note). Three assertions missed their distinction | **Fixed.** The live-walk case runs with the first holder pressed and with it at the body's edge (only the holders change); the visibility case shows its callback ran and the enemy engaged afterwards; the facade's hook inside a request sits where native raises its reaction event (before the spend), and the nested request is refused by one of native's own gates |
| K13 (note). Two validator gaps | **Fixed.** The `Clear` caller scan's own unreadable count is checked; the bound harness run also requires the lines received to equal the lines printed |

Codex's open question (how far a rider's own reach can protrude beyond the Horse's when the saddle is off-centre: more than 0.40 m
of horizontal offset) stays recorded under the scope limits; it is for the playtest's trace lines to show.

### Round 6 (`92e74325`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 16.89 min): CHANGES REQUIRED

K1, K2, K7, K9 (step 3), K11 and K13 were confirmed resolved. This round's brief asked for the verdict on one decision: whether
the candidate can go to the owner for a playtest of the reported case (one and several enemies, both modes, no other mod patching
the engagement controller), with everything else listed as hardening. Two items were named as needed first: L1 and L2. The review
again found, on the ordinary bound path, no added reaction spend, exemption bypass, engagement write, or change to the Horse
follow-through or retained-order dispatch.

| Finding | Disposition |
| --- | --- |
| L1 (before the several-enemy playtest). A pair that mounts in the middle of a fight with two pressed enemies whose native order is not their arrival order got the holders' order although nobody was ever held at the body only | **Fixed.** Native's own collection is returned, untouched and in native's order, until a unit has actually been held at the body while native did not hold it (`Body.Diverged`); native's `Clear` for the rider starts that again. Harness: that history, mounted equal to the unmounted control, native's object, no log line; the earlier edge-to-pressed case kept |
| L2 (before the playtest, handoff only). The real-time step did not require the trace line and no step exercised several enemies | **Fixed.** Step 9 carries the same condition; step 10 is the two-enemy run with both enemies in the added group; a missing line is stated to be inconclusive. The line now also carries `riderFromMount` |
| L3 (hardening). An empty holders' dictionary kept its freed places through native's `Clear` inside a tick | **Fixed.** `Clear` empties it unconditionally |
| L4 (hardening). A tick that throws before its first helper leaves a later shot marked as made inside it | **Recorded** ("A tick that throws"): it needs an exception inside native's tick, and the compile-time Harmony has no hook for a throwing method |
| L5 (hardening). A later transpiler could keep the candidates site and restore native's direct queue clear | **Fixed.** A tick that returns without the clear helper having run ends every record |
| L6 (hardening). A reading still being taken could overwrite an invalidation by native's `Clear` | **Fixed.** The invalidation is a separate flag only `Clear` sets |
| L7 (hardening). An outer refresh of a unit could apply its older reading after an inner one returned; a swallowed exception in a recursive refresh | **First part fixed** (a reading superseded by a completed later refresh of the same unit decides nothing); **second recorded** ("Re-entrancy") |
| L8 (hardening). Two live controllers | **Recorded** ("A second engagement controller") |
| L9 (hardening). A second walk of the sequence reused the first walk's enumerators and candidates | **Fixed.** The first walk uses what was taken at the handoff, as native does; any further walk reads the holders and native's collection afresh; the watched enumerators are disposed. Harness: a walk after the holder left finds nobody |
| L10 (hardening, harness). Three assertions | **Fixed.** The visibility case shows a second arrow answered once the enemy holds the shooter; the nested tick's inner request is refused by one of native's gates and the outer accepted; the walked-again case changes the holders between walks |
| L11 (hardening, validators). The bound runner's total; rejected shapes compared without branch destinations and markers | **Fixed.** The bound run requires `0 < TOTAL PASS <= PASS lines received`; the "left as found" comparison includes each branch's destination, label counts and exception marker kinds |

Codex also pointed to an earlier native run in this repository's history that recorded 0.47 m of horizontal distance between rider
and Horse, more than the 0.40 m difference of their radii: on the saddle's side the rider's own reach can extend slightly past the
Horse's. The union of the two is what the repair asks, so this changes no result; `riderFromMount` in the trace line records the
value for Royon's own shot.

### Round 7 (`65fdf650`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 12.54 min): CHANGES REQUIRED

Judged on the same decision as round 6. L3, L5 (outermost tick), L6, L9 (same shot) and L10 were confirmed resolved. Five items
were named as needed before the playtest: two request-order histories (M1, M2) and three in the handoff (M3-M5). The review again
found that the native exemption precedes recording, that native constructs and spends each reaction against the queued rider, and
that the Horse follow-through and the retained order use the 0.2.18 path; its remaining production findings are about which enemy
is asked first.

| Finding | Disposition |
| --- | --- |
| M1 (before the playtest). The holders were seeded once, so native's later order (a returning enemy given its freed place back) was not the order kept when both enemies then moved to the Horse's edge | **Fixed.** Until an enemy is held at the body only, the holders are read from native's collection again at every tick's start, in native's order; that is the order they keep when they diverge. Harness: the round-6 history carried on through the move to the edge, equal to the unmounted control |
| M2 (before the playtest). With the saddle 0.47 m off centre, an enemy inside the rider's reach before the Horse's keeps native's place; a single body centred on the Horse would admit it later | **Not changed, with the reason and a matched case.** The mission's reference is the same shot on foot: for an enemy native itself holds, that is the archer at the rider's position, and native's own order. The Horse-sized single body is this handoff's picture for enemies only the body adds, which have no native reference. Harness: that geometry and sequence, mounted equal to the archer on foot at the rider's position, from native's own collection. Recorded under "Request order: what it is measured against" |
| M3 (before the playtest, handoff). Step 10 equated the order native asks in with the combat log's order of attacks | **Fixed.** Step 10 uses staggered arrivals for the expected request order, reads it from the mod's line, and uses the combat log for attackers, target and count only |
| M4 (before the playtest, handoff). A missing line was read as a pressed enemy or as nobody added | **Fixed.** Step 3, the closing paragraph and the table state that silence is inconclusive (pressed, out of reach, exempt, or past 200 lines) |
| M5 (before the playtest, handoff). Step 4 expected a Horse attack whenever Royon is still up | **Fixed.** The Horse's one routine is expected only if the enemy survives within the Horse's reach and the Horse can act |
| M6 (hardening). A nested tick that returns is not checked for a missing clear | **Recorded** ("Re-entrancy"): it needs another mod's direct queue clear, a nested tick and a handler that queues the rider |
| M7 (hardening). The new offset read could throw and stop the walk | **Fixed.** The read is contained; an unreadable position prints `?` |
| M8 (hardening). A sequence kept by a foreign consumer and walked after a dismount | **Fixed.** A later walk checks that the shot's record and the same holders still exist; otherwise it is native's own collection |
| M9 (hardening). The bound runner accepted a second total line | **Fixed.** Exactly one `TOTAL` line is required |
| M10 (hardening). The "left as found" comparison used member names | **Fixed.** Members are compared by module, token and signature, exception markers with their catch types |

### Round 8 (`3ac12343`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 10.93 min): CHANGES REQUIRED

Judged on the same decision. M2 (the order rule and its matched case), M4, M7 and M9 were confirmed resolved. Four items were named
as needed before the playtest, one in the code and three in the handoff. The review again found the native exemption ahead of any
recording, native's own request against the queued rider with each enemy spending its own reaction, and the Horse's dispatch and
retained order as in 0.2.18.

| Finding | Disposition |
| --- | --- |
| N1 (before the playtest). When native's order changes and the holders first diverge within one tick, the order read at that tick's start was already stale | **Fixed.** While the holders have not diverged, native's collection is read again right before each unit's refresh, so the order kept is the one native had immediately before the refresh in which they diverge. Harness: the first of two pressed enemies cannot act for a tick, comes back and gets its freed place, and a third enemy first holds the rider at the edge in the same tick; mounted equal to the unmounted control |
| N2 (before the playtest, handoff). The closing sentence still asked for a report when the combat log's attack order differed | **Fixed.** It asks for the log when the mod's line differs from the order of arrival, or the combat log from the line in attackers, target or count |
| N3 (before the playtest, handoff). Step 4 expected the Horse to follow through after a reaction that interrupts Royon | **Fixed.** The follow-through is expected only if Royon completed his routine normally |
| N4 (before the playtest, handoff). In real time an enemy still moving on the shot's instant is asked and refused | **Fixed.** Step 10 has both enemies settle first and says what a `refused` entry means |
| N5 (hardening). A sequence kept from one shot could be walked during the next shot of the same rider | **Fixed.** A later walk requires the very record it was handed over for, the same holders, and the same live pair |
| N6 (hardening). The "left as found" comparison could not tell `HashSet<A>.Clear` from `HashSet<B>.Clear` | **Fixed.** The closed declaring type is part of the comparison |

### Round 9 (`750e76c5`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 12.66 min): CHANGES REQUIRED (handoff only)

All six round-8 items were confirmed resolved, and the review found nothing further in the code. Its verdict rests on four
points in the owner playtest instructions, which the brief had asked it to read whole.

| Finding | Disposition |
| --- | --- |
| P1 (before the playtest, handoff). Step 10 expected two combat-log attacks whenever two requests are accepted; if the first attack drops Royon the second is not rolled | **Fixed.** Two attacks are expected only when Royon and both enemies are still standing; the line still shows both requests and their order |
| P2 (before the playtest, handoff). The on-foot control could show no reaction because the enemy was still moving, and step 1 treated that as the result to match | **Fixed.** Step 1 requires a settled enemy and, for the positive cases, a control in which the enemy did react; step 9 the same in real time; reactions restored after any repositioning |
| P3 (before the playtest, handoff). In step 10 the enemy that arrives first may not be the first to hold Royon (it must also see him) | **Fixed.** The first enemy is established alone and in plain sight before the second comes, and is the one shot at, so the rider command's `targetId` identifies it in the line |
| P4 (before the playtest, handoff). The Horse row accepted any `MountPrimaryNatural` terminal line, which is also printed for a Horse command that never struck | **Fixed.** The evidence is the Horse's attack roll in the combat log; the mod's line alone is stated not to be |
| P5 (hardening, documentation). The cost paragraph omitted the per-unit re-reading of native's holders | **Fixed.** Recorded under "Cost" |

### Round 10 (`185e157a`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 11.5 min): CHANGES REQUIRED (handoff only)

A review of the documentation-only change, asked to follow the owner playtest step by step. It confirmed that no file under
`src`, `tests` or `scripts` changed since round 9, and P4 and P5 resolved. Its findings are all in the handoff. Because rounds
8 to 10 each found further gaps in individual steps, the "Owner playtest" section was rewritten whole around rules that hold
for every graded shot, rather than amended sentence by sentence.

| Finding | Disposition |
| --- | --- |
| Q1 (before the playtest). In the two-enemy step an enemy can stand at the Horse's edge, see Royon, and not hold him yet; the other can then come to hold him first | **Fixed.** Step 10 first establishes A alone with its own `accepted` line, keeps A in place and able to act, and only then brings B |
| Q2 (before the playtest). The two-enemy count was not bound to one click and its requests: an arrow can drop an enemy before it is asked, several arrows fly per click, and the closing request lacked the survival condition | **Fixed.** Enemies with one reaction, counted per click; the first line of the click is the one graded; the trials that show nothing are listed; the closing request carries the same condition |
| Q3 (before the playtest). The enemy must be still and have its reaction when native asks, not when the owner clicks; repositioning after the reaction returned can spend it | **Fixed.** "Place, then restore the reaction, then shoot" and "standing a moment after the roll" are rules for every graded shot, with how the reaction returns in each mode; where a reaction falls among the arrows is an observation, not a criterion |
| Q4 (before the playtest). A negative control passes falsely if the accepted order ended before its first arrow | **Fixed.** Every graded shot needs Royon's attack roll in the combat log; steps 6 to 8 say so, and the log table no longer offers the two command lines as evidence of a shot |
| Q5 (before the playtest). "More than one step" is inside a reach weapon | **Fixed.** Setup excludes reach weapons, and step 6 places the pair farther than the enemy's weapon reaches from both Royon and the Horse |
| Q6 (documentation). The startup line is identical in 0.2.18 | **Fixed.** The row names the installed DLL's hash and the absence of the not-bound warning; the step-3 line is the candidate's own |
| Q7 (documentation). "When no holder is missing, native's collection is returned" omitted the order condition | **Fixed.** The sentence is replaced by the condition the code applies (same units in the same order) |
| Q8 (documentation). "Read once per tick" was true of the roster only | **Fixed.** The per-unit read of the rider's pair is named under "Cost" |
| Q9 (documentation). The existing opportunity-attack prefix was described too narrowly | **Fixed.** Its two jobs are stated; it is not reached in the stationary bow shot |

### Round 11 (`c9def7a7`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 14.42 min): CHANGES REQUIRED (handoff only)

A review of the rewritten "Owner playtest" section as a new text. It confirmed again that no file under `src`, `tests` or
`scripts` changed, and Q3, Q5 and Q7 to Q9 resolved. Its six findings come down to two things the section did not control:
other characters in the fight, and an archer who goes on shooting in real time. Both are now settled in the setup and the
rules, not step by step.

| Finding | Disposition |
| --- | --- |
| R1 (before the playtest). In real time one click keeps the archer shooting; after the cooldown the enemy can react again | **Fixed.** Only the first volley of a click is graded; in real time the owner pauses after it and stops the attack before the next trial; the setup keeps the archer idle between graded shots |
| R2 (before the playtest). The log table required no attack of opportunity for a pressed enemy, which does react (by the game itself) | **Fixed.** The pressed enemy has its own row; the row without a reaction is the exemption and out-of-reach cases only |
| R3 (before the playtest). Step 3 called a shot without a line inconclusive and then a failure after two; the suggested half step could leave the enemy's reach | **Fixed.** Three outcomes are told apart; reach is established by the enemy attacking the pair from where it stands; the silent case is a suspected failure to be sent in; the half step is gone |
| R4 (before the playtest). An enemy missing from the first line of the two-enemy shot fitted no reporting condition | **Fixed.** A graded first line that lacks A or B is reported; the `refused` retry applies to that first line only |
| R5 (before the playtest). Moving the pair to bring B in can end A's hold | **Fixed.** After A's line the pair does not move and B comes by itself; otherwise step 10 starts over |
| R6 (before the playtest). Step 7 allowed another archer but asked for Royon's roll, and a second character can draw the enemy's reaction | **Fixed.** The archer and the Horse fight alone; the rules ask for the tested archer's own roll and for who attacked whom; the negative controls count only the enemy under test against that archer |
| R7 (hardening). An enemy that cannot act may not be asked at all | **Fixed.** Both observations are described |

### Round 12 (`0ba05a6c`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 12.11 min): CHANGES REQUIRED (handoff only)

R1 to R7 were all confirmed resolved, and the code, tests and scripts again confirmed unchanged. Two contradictions the last
rewrite had introduced between its rules and its negative controls were named as needed before the playtest; four further
items were hardening.

| Finding | Disposition |
| --- | --- |
| S1 (before the playtest). The "in reach" rule applied to every graded shot, the out-of-reach control included | **Fixed.** The rule applies where a reaction is expected; step 6 has its own condition (the enemy still out of reach a second or two after the roll; in real time shoot while it is far and discard the trial if it arrived), and step 9 refers to it |
| S2 (before the playtest). "The archer's roll" and "against the archer" excluded the Horse's own attack in step 8 | **Fixed.** The rules speak of the attacker; step 8 asks for the attacker's roll and for any attack of opportunity against Royon or the Horse, naming the target |
| S3 (hardening). A `refused` line on an exempt shot would have been retried instead of reported | **Fixed.** The retry applies where a reaction is expected; any line for a confirmed exempt shot is sent in |
| S4 (hardening). `[A:accepted,B:not-requested]` fitted no reporting condition | **Fixed.** A first-line `not-requested` is reported |
| S5 (hardening). Step 7 credited the feat even with another archer | **Fixed.** The step shows mounted equals on foot; the feat's effect is claimed only for the same archer with and without it |
| S6 (hardening). Two statements about a missing line lacked their qualifiers | **Fixed.** The 200-line cap is named in step 3's first case, and the pressed row is the only-threatener case |

### Round 13 (`422f9127`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 8.87 min): ACCEPT

S1 to S6 confirmed resolved; code, tests and scripts confirmed unchanged since round 9 (`750e76c5`), whose code review found
nothing further. The review's closing statement of what the playtest establishes: in both modes the single-enemy positive
requires the on-foot reaction count against Royon and the same enemy's body-only `accepted` entry, which 0.2.18 cannot
produce; with two enemies the graded trial checks A then B in the body list and one combat-log attack from each against Royon.

Three hardening notes, none needed before the playtest, all applied in the commit that records this round:

| Finding | Disposition |
| --- | --- |
| T1 (hardening). In real time step 6 paused "right after the roll" while the rule asks for a second or two | **Fixed.** The pause is a second or two after the roll, and the trial is discarded if the enemy arrived in that time |
| T2 (hardening). Another line with the `Mounted ranged provocation:` prefix (a failed reading) is not a shot's line | **Fixed.** The shot's line is identified as `Mounted ranged provocation: rider=…`; any other line with the prefix is to be sent in |
| T3 (hardening). "Another order" in the reporting list could fire when one enemy is under `riderThreateners` | **Fixed.** The order condition applies when both are in `mountBodyThreateners` |

### Round 14 (`e532a8e6`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 1.89 min): ACCEPT

A confirmation of the exact commit the package is built from: T1 to T3 applied as asked; no file under `src`, `tests` or
`scripts` changed; the round 13 record accurate. One further hardening note:

| Finding | Disposition |
| --- | --- |
| U1 (hardening). The rule said any other line with the prefix "reports a reading that failed"; the routine notice after the 200th line has the prefix too | **Fixed** in the commit that records this round: the parenthetical is gone |

Review acceptance is not native proof: it says the code and the playtest instructions are fit to go to the owner.

### Owner-side review of `03f63bf7` (2026-12-10): request changes

A further independent review on the owner's side, by source inspection, found two correctness defects and two smaller issues
that the fourteen rounds above had not. Each was reproduced on the unchanged product code before anything was corrected: the
harness with the new cases, compiled against `03f63bf7`'s product source, 1,272 passed and 8 failed (lab log
`owner-review-reproduction-before-fix-03f63bf7.log`, hash in the validation record).

| Finding | Reproduced on `03f63bf7` | Disposition |
| --- | --- | --- |
| F1 (high). A change to the holders this mod keeps could throw into native's tick: the walk kept a live enumerator over them (round 4's J7). An enemy with two reactions could then answer one arrow twice | Yes. One arrow; the pressed enemy has two reactions; the enemy at the body's edge dies inside the pressed enemy's accepted request: `tick faults 1, requests [hostile-1>rider,hostile-1>rider,hostile-3>ally], accepted 3, the pressed enemy's reactions left 0` | **Fixed; J7 reversed** (final form after round 17). Native's own collection is walked by native's own enumeration (this mod only notes each unit it yields), and the units the body adds are asked after that walk is over; so only native's own failure can occur, at native's own moment. A unit the body added that no longer holds the rider at the body when its turn comes is passed over. The same case now: `tick faults 0, requests [hostile-1>rider,hostile-3>ally], accepted 2, reactions left 1, native queue 0`, both initiative arrangements, with the unrelated queued archer answered. The earlier case in which the first holder leaves combat inside its own request keeps native's failure where native itself holds that enemy (pressed), and has none where only the body does |
| F1, harness. A "collection was modified" failure of the tick was counted in every case, whether expected or not | Yes: the stricter harness failed three cases on `03f63bf7` (the two arrangements above and one existing case) | **Fixed.** Such a failure is counted only in a case that declares it and fails any other case. The existing case it exposed (a native tick started inside a request) has native's own queue cleared under native's own walk; it is declared and asserted |
| F2 (medium). An ally that Call of the Wild registers as engaging the rider and filters out of `EngagedBy` could be kept as a holder and added back | Yes, with that mod's getter and `TickUnit` prefix modelled in the facade: mounted `requests [hostile-1>rider,friend>rider]` where the on-foot control has `[hostile-1>rider]`, with the ally pressed and after it stepped back to the body's edge; and an enemy at the body's edge that becomes an ally still reacted (`requests [hostile-1>rider]`, control `[]`) | **Fixed** (the rule was replaced after rounds 15 and 16). A unit is held at the body only when native itself registers it against the mount, and is added only if the mount's own collection has it and native does not register it against the rider (details and the installed evidence: "Other mods that patch engagement"). The modelled cases equal the on-foot control. The installed assembly's own patch methods are applied to the real game methods in the native contract script (16 of its checks) |
| F3 (low). Clearing and rebuilding the holders from native's collection lost a place native had freed, so a later holder could be asked in another order than on foot | Yes: `requests [hostile-2>rider,hostile-3>rider]`, on-foot control `[hostile-3>rider,hostile-2>rider]` | **Fixed** (final form after round 17). No order is kept or reconstructed any more: the units native holds are asked in the order of native's own collection, by native's own walk, and the units at the edge after them in the order of the mount's own collection. The reported case equals the control; what the rule gives up is recorded under "Request order" |
| F4 (low). The trace was written unconditionally, up to 200 lines a session | By inspection | **Fixed.** The trace is a property of the build (`BuildIdentity.RangedProvocationTrace`): on in the diagnostic candidate, off in a release; a release-named package (no qualifier, or one beginning with `release`) is refused while it is on (eight packaging cases). A build without it answers the same shots and logs nothing (harness) |

The correction changes production code, so the candidate package recorded under "Owner playtest" is superseded; it is kept, with
its evidence, and a new one is frozen after the review of this correction.

### Round 15 (`07561c75`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 13.89 min): CHANGES REQUIRED

A code review of the owner-review correction. It confirmed the reported cases of F1 to F3 and F4 corrected, and found that the
correction was incomplete in two places and wrong in others. Reproduced before correcting: the harness with the new cases
against `07561c75`'s product source, 1,279 passed and 10 failed (`round15-reproduction-before-fix-07561c75.log`).

| Finding | Disposition |
| --- | --- |
| V1 (blocking). The walk took native's enumerator one step further after native's own walk had ended: a pressed enemy that dies inside the request of an edge enemy asked after it failed the tick, and the edge enemy could answer the arrow twice | **Fixed.** The enumerator takes one step before each unit of native's collection and its last right after the last of them was asked, and is not touched again. Harness: tick faults 0, the edge enemy asked once, one reaction left, queue empty, both arrangements |
| V2 (blocking). A hostile unit another mod keeps from engaging (Call of the Wild's "does not engage": native `Engage` skipped) is never held on foot but was added mounted; and an enemy at the edge that becomes an ally while the Horse alone is hidden from it was still added | **Fixed.** A unit whose native admission was due and that native does not register afterwards holds nobody at the body (pressed and at the edge, equal to the on-foot control). A holder that has forgotten the rider is held at the body only while native still registers it against the rider or the mount, so the charmed unit native registers against neither is released (equal to the control). The visible-rider, hidden-Horse case is unchanged |
| V3 (should-fix). After the holders diverged, a unit another mod registers and that the rider's collection does have was not marked as admitted, and was released when it stepped back to the edge | **Fixed.** When native newly registers a unit, native's collection is read once: membership admits it. Harness: asked while pressed and after stepping back, equal to the control |
| V4 (should-fix). With a place native freed before the pair's first tick, a returning holder was appended, and when the first divergence was a retained holder the stale order was kept | **Fixed.** A unit native newly takes is put where native walks it; where that is a place nothing here freed, the place is made. Harness: first, second, equal to the control |
| V5 (should-fix). The comparison rebuilt the holders when their order differed, discarding a place freed while the pair was watched; the handoff said no rebuild existed | **Fixed.** The holders are an explicit order of places (`MountedHolderOrder`); nothing is rebuilt and no place discarded. Harness: first, fourth, third, equal to the control. The handoff's statements are corrected |
| V6 (should-fix). The mount dying inside the first request ended the pair, and the next unit the body added was still asked to strike the rider on foot | **Fixed.** Before each unit the body added, the pair is checked again. Harness: the second edge enemy is not asked, both arrangements |
| V7 (note). The charm case shot at the unit that had become friendly; both step-back allies remembered the Horse | **Fixed.** The charm cases shoot a separate hostile and assert one provoking roll; one more ally case remembers the rider alone |
| V8 (note). The contract section checked the getter prefix by signature only, accepted partially loaded types, and the handoff's `TickUnit` description omitted two conditions | **Fixed.** The prefix is also checked by its body; the survey requires every type loaded; labels say what is checked; the description is completed |
| Open question. Can a pair's two actors stand in different relations to a third unit? | **Recorded** as limit (c) under "Other mods that patch engagement": if they do, the repair adds less |

### Round 16 (`35a824f2`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 14.41 min): CHANGES REQUIRED

It confirmed V1 (the terminal step), V3, V4 and V6 resolved and the reported cases of F1 to F4 corrected, and found the
admission logic of round 15 still wrong in further combinations of what another mod does to native engagement. Three of its
four blocking findings had that one cause, so the rule itself was replaced: a unit is held at the body on **native's own
registration of the mount** plus the rider's own sight terms, and nothing about admission is decided by the mod any more. The
price is recorded under the scope limits (a Horse hidden from an enemy that sees the rider). Reproduced before correcting: the
harness with the new cases against `35a824f2`'s product source, 1,285 passed and 9 failed
(`round16-reproduction-before-fix-35a824f2.log`; the failures include the hidden-Horse cases, whose expectation was changed
on purpose).

| Finding | Disposition |
| --- | --- |
| V9 (blocking). Native's enumerator was stepped only when the next unit of native's collection came up, so a change native's own walk would have met right after asking a unit was met only after a unit the body added had been asked between; that unit could answer the arrow again on native's retry | **Fixed.** The enumerator takes its first step before anybody is asked and one right after each unit of native's collection has been asked, as native's own walk does. Harness: the failed tick asks only the first enemy; the retry asks the edge enemy once; equal to the on-foot control for the pressed enemies |
| V10 (blocking). With the arrow rolled before the next refresh, an enemy at the edge that had become an ally with the Horse hidden from it was still asked; and the round 15 rule released a still-hostile holder that had forgotten the rider under a hidden Horse | **Fixed by the new rule** for the first: when native asks, the unit must still be registered against the mount and be in the mount's collection. The second is inside the recorded limit (hidden Horse) |
| V11 (blocking). A hostile unit another mod keeps from engaging was still added when no native admission was due for either actor (the Horse hidden) | **Fixed by the new rule.** A unit native registers against neither actor is not held at the body. Harness: pressed, at the edge, and at the edge with the Horse hidden, equal to the on-foot control |
| V12 (blocking, several enemies). A unit native newly took was placed after its nearest native predecessor only, and could come before a holder native walks before it | **Fixed.** It is placed after every holder native walks before it and before every holder native walks after it. Harness and component test |
| V13 (should-fix). A unit another mod has engage units from outside its enemy list, stopping at the edge on its first approach, was not added | **Recorded as limit (b)** under "Other mods that patch engagement": nothing native shows that it would have taken the rider. Once native has held it against the rider, it stays a holder at the edge (harness, both) |
| V14 (should-fix, several enemies). A registered unit that becomes visible in the game's collection in mid-tick kept the place it had been given while invisible | **Fixed.** The holders are made to agree with native's collection once more at the moment they first diverge. Harness: first, second, third, equal to the control |
| V15 (should-fix). A failed read for one rider inside the refresh stopped the other riders from being refreshed | **Fixed.** Each rider is refreshed in its own guard; what the unit held of the rider that failed ends |
| V16 (should-fix). The packaging guard did not cover the qualifier the project releases under (`release`) | **Fixed.** A qualifier beginning with `release` is refused too; three more packaging cases, the 0.2.18 invocation among them |
| V17, V5, V7, V8 (notes) | **Fixed.** The handoff's statements about the first divergence, the getter calls and the count of composition checks; a component test that fails if the holders were rebuilt; the charm and veto cases assert that native queued the shooter; the contract script pins the predicate handed to `Where` and its polarity |
| Open question (a pair whose actors stand in different relations to a third unit) | **Recorded** as limit (c), in both directions |

### Round 17 (`a5d29a50`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 18.59 min): CHANGES REQUIRED

It confirmed the owner's four reported cases, V9 to V11 and V15 to V16 corrected, and found two more blocking defects. One of
them (W1) reordered two ordinary pressed enemies among themselves, with nobody added: the reconstruction of a merged order had
failed again, as it had in rounds 5, 7, 8, 15 and 16. The order model was removed: native's own collection is now walked by
native's own enumeration, and the units at the body's edge are asked after it ("Request order" under the scope limits records
what that gives up). That also removes the last case in which a unit the mod adds could disturb native's walk (W4), and
everything that grew with a fight (W7). Reproduced before correcting: the harness with the new cases against `a5d29a50`'s
product source, 1,286 passed and 11 failed (`round17-reproduction-before-fix-a5d29a50.log`; the failures
include the mixed-order cases, whose expectation was changed on purpose).

| Finding | Disposition |
| --- | --- |
| W1 (blocking). After a history of edge holds, arrivals and departures, two pressed enemies that native alone ever held were asked in reverse order, with nobody added | **Fixed by removing the order model.** Native's own collection is returned untouched when nobody is added, and walked by native's own enumeration when somebody is. Harness: equal to the on-foot control, no log line |
| W2 (blocking). A registration against the Horse that native kept stood in for an admission native refused for the rider (a pressed enemy, another mod's veto) | **Fixed.** Where native's admission of the rider is due in a refresh and native does not register the unit against the rider, the unit does not engage at the body. Harness: equal to the on-foot control. What remains for a unit at the edge is recorded ("A refused admission and an earlier registration") |
| W3 (should-fix). A registered unit that becomes visible in the game's collection after the holders diverged kept the place it had been given | **Fixed by removing the order model**: the order is the game's collection as it is when native asks |
| W4 (should-fix). A unit the body added, asked between native's units, could invalidate the next native unit already fetched | **Fixed by the same**: the units the body adds are asked after native's own walk is over |
| W5 (should-fix). The rider's terms were skipped when the game's test for the mount failed before the refresh although native then registered the mount (another mod's later prefix) | **Narrowed and recorded.** The terms are also read when native already registers the mount. Where the mount first becomes engageable between this mod's prefix and native's refresh, the unit is held from the next tick |
| W6 (should-fix). The mount alone leaving combat inside the first request left the holds at its body in place | **Fixed.** Native's `Clear` for the mount ends every hold at its body, and each added unit must still be registered against the mount when its turn comes. Harness, both arrangements |
| W7 (should-fix). The order model could grow without bound in one fight | **Fixed by removing it.** Two unordered sets remain, bounded by the units that hold the rider |
| W8 (note). The hidden-Horse limit can outlast the concealment; statements in rounds 15 and 16 that the code has since left | **Recorded** ("Recovering from the hidden-Horse limit"). The round 15 and 16 records describe those rounds' corrections; where this round replaced them, this record says so. The mod does decide one thing about admission: a unit not yet a holder must remember the conscious rider as an enemy |
| W9 (note). Negative cases that could pass if the shot was never queued; no two-rider case with a failing postfix | **First fixed** (the limit cases assert that native queued the shooter). **Second not covered**: the per-rider guard is not exercised by a failing case |
| V8, V17 (qualifications). The predicate check establishes names and an ending; the count of getter reads | **Recorded** in limit (d) and under "Cost" |

### Round 18 (`5455850c`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 21.39 min): CHANGES REQUIRED

For the walk it reported, for the installed single native walk and Call of the Wild's getter: no skipped native unit, no
reordered native unit, no duplicate from the bridge, and no enumeration failure caused by the bridge; W1, W3, W4 and W7 resolved
and the owner's F1 to F4 corrected. Its findings concern when a hold at the body is kept. Reproduced before correcting: the
harness with the new cases against `5455850c`'s product source, 1,297 passed and 4 failed
(`round18-reproduction-before-fix-5455850c.log`).

| Finding | Disposition |
| --- | --- |
| X1 (blocking). The refusal rule of round 17 also released an enemy that already held the rider (another mod's veto acquired later; it steps into the rider's own reach) | **Fixed.** A refused admission stops a unit from coming to hold the rider; a unit that already holds him is kept as native keeps a holder. Harness: equal to the on-foot control under the veto and after the enemy forgot the shooter; round 17's never-admitted case still passes |
| X2 (should-fix). After the mount alone left combat, a unit that had held the rider only at the body stayed a holder and could be kept without being admitted again | **Fixed.** Native's `Clear` for the mount leaves as holders only the units native registers against the rider. Harness: the mount leaves combat, native registers the enemy against the Horse again, a second arrow does not ask it; the pressed enemy is still asked |
| X3 (should-fix). A registration native had against the rider when the holders were first read, left out of the game's collection by another mod's filter, was lost on the first refresh | **Fixed.** A registration native has against the rider before a refresh counts as an existing hold. Harness: equal to the on-foot control |
| X4 (note). A game engagement test that fails for the rider for another reason than outer reach | **Recorded** ("A reach rule that is not only an outer limit") |
| X5 (note). A unit another patch registers against the rider between the handing over and the walk could be yielded twice | **Fixed.** A unit native's own walk yielded is not yielded again |
| X6 (note). On a second enumeration a failing read of the mount's collection escaped | **Fixed.** It falls back to native's own collection |
| X7 (note). The Repair description, the behavior matrix's statement on order, and the cost of an idle mounted rider | **Fixed.** The description states the existing-hold and refused-admission rules; the matrix states the order rule as it is; a mounted rider out of combat no longer has its collection read every tick |

### Round 19 (`c42bd974`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 21.13 min): CHANGES REQUIRED

X1 to X3, X5 to X7 resolved, X4 recorded, the owner's F1 to F4 corrected. For the installed synchronous walk: no skipped,
duplicated or repositioned native unit, no enumeration failure caused by the bridge, and the order rule ("native's own first,
then the mount's holders") stated as acceptable for the playtest. One blocking finding. Reproduced before correcting: the
harness with the new case against `c42bd974`'s product source, 1,301 passed and 1 failed
(`round19-reproduction-before-fix-c42bd974.log`).

| Finding | Disposition |
| --- | --- |
| Y1 (blocking). A unit native refused to take against the rider could come to hold him by stepping to the body's edge for one refresh (no admission is due there) and back, where the hold then overrode the refusal | **Fixed.** A refusal is remembered for the unit until native registers it against the rider or newly registers it against the mount. Harness: not asked after the excursion under the veto, asked once the veto ended and native took it; equal to the on-foot control. Round 18's established-hold case still passes |
| Y2 (should-fix, compatibility). Another mod's later `TickUnit` prefix that hides or reveals the rider alone | **Recorded** ("Another mod's prefix that changes the rider's visibility") |
| Y3 (should-fix). A release for a rider that had no holders yet threw inside the per-rider guard | **Fixed.** The release is skipped when there is nothing to release |
| Y4 (note). The trace line could name a unit twice when native had taken it between the handing over and the walk | **Fixed.** The line's added units are those native does not have when the walk starts; a failing read there gives no line |
| Y5 (note). A consumer that starts its first enumeration after native cleared the shot | **Fixed.** The first enumeration checks the record, the holders and the pair as any later one does |
| Y6 (note). Handoff: the refusal statement, the meaning of the trace's two groups, component tests listed that no longer exist, a contract label, the fault-reporting statement | **Fixed** in the scope limits, the playtest's line rule, the behavior table, the contract script's label and the lifetime paragraph |

X5 and X6 (round 18) and Y3 to Y5 have no harness case of their own: each needs another patch's writer, a failing getter or a
consumer other than native's `ForEach`.

### Round 20 (`81321e63`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 15.16 min): CHANGES REQUIRED

Y1, Y3, Y4 resolved, Y5 resolved for a late first enumeration, the owner's F1 to F4 corrected, the order rule again stated as
acceptable for the playtest. Two blocking findings, both about the refusal that round 19 introduced. Reproduced before
correcting: the harness with the two new cases against `81321e63`'s product source, 1,302 passed and 2
failed (`round20-reproduction-before-fix-81321e63.log`).

| Finding | Disposition |
| --- | --- |
| Z1 (blocking). A refusal seen while the unit held the rider was not noted, so after the hold ended for one refresh the old registration against the mount admitted the unit again. Also: the reading of "admission due" depended on the rider being on its saddle | **Fixed.** A refusal is noted for a holder too and stops the next hold; "admission due" is the game's own test alone. Harness: not asked from the edge or pressed after the hold ended, asked once the veto ended; equal to the on-foot control |
| Z2 (blocking). The end of a refusal was read from "registered against the mount after and not before this mod's prefix", which another mod's earlier prefix defeats | **Fixed, by a different rule.** A refusal is noted only while native keeps an earlier registration against the mount, and ends when native no longer registers the unit against the mount or registers it against the rider; no before-and-after comparison is left. Harness: asked from the edge after the veto ended, with native or an earlier prefix registering the Horse; equal to the on-foot control |
| Z3 (should-fix). A patch that refuses the rider alone as a target | **Recorded** (limit 1 under "A refused admission and an earlier registration") |
| Z4 (should-fix). A later prefix that hides the rider for one refresh left a refusal that outlasted it | **Narrowed and recorded.** A refusal needs the admission to be due before and after the refresh; what remains is recorded under "Another mod's prefix that changes the rider's visibility" |
| Z5 (note). A consumer that keeps the enumerator past native's clearing of the shot | **Fixed.** Each added unit is yielded only while the shot and the holders are the ones the walk was started for |
| Z6 (note). Handoff: the first-hold and cost descriptions | **Fixed** in the repair's list and the cost paragraph; the per-unit read of the mount's registration that round 19 added is gone |

Round 19's rule for Y1 ("until native newly registers it against the mount") is replaced by the rule above; its harness case
still passes. Installed reach of these findings: see limit 4 under "A refused admission and an earlier registration" (the
installed Call of the Wild gives its veto only to units that carry it for as long as they exist). Z4, Z5 and the scene-placement
half of Z1 have no harness case of their own.

### Round 21 (`ecb3f5cb`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 19.86 min): CHANGES REQUIRED

Z1 and Z2 resolved, Z3 recorded, Z4 narrowed, Z5 resolved for an actual queue clear, the owner's F1 to F4 corrected, the order
rule again stated as suitable for the playtest; for the installed single walk no enumeration exception, duplicate request or
skipped or repositioned native holder. Two blocking findings, both regressions from round 20's corrections and both needing a
callback of another mod that the installed ones do not have. Reproduced before correcting: the harness with the two new cases
against `ecb3f5cb`'s product source, 1,304 passed and 2 failed
(`round21-reproduction-before-fix-ecb3f5cb.log`).

| Finding | Disposition |
| --- | --- |
| A1 (blocking). Round 20 made the refusal depend on the admission still being due after the refresh; a unit that forgot the rider between this mod's reading and native's admission was then admitted at the body in that refresh and kept | **Fixed.** The refusal of this refresh's own admission (due when read, not made by native) stops a new hold in that refresh whatever it came from; only whether the refusal is kept depends on the second reading. Harness: not asked, as on foot |
| A2 (blocking). Round 20's check of the shot's record in the walk dropped the remaining added units when a second roll by the same rider, made inside a request, replaced the record | **Fixed.** A roll inside a running tick by a rider that tick still has a record for keeps that record: native's queue holds the rider once for both rolls. Harness: the enemy at the body's edge is asked once, as the second pressed enemy is on foot |
| A3 (should-fix). The end of a refusal was not noted in a refresh whose reading before native had failed | **Fixed.** What native registers after the refresh is read and applied on its own |
| A4 (should-fix, playtest step 10). An enemy that engaged the Horse earlier and returns takes its earlier place, so "A before B" could be graded wrongly | **Fixed.** Step 10 records the order and says when either order is right |
| A5 (note). Handoff: the memory example of the hidden-Horse cost; limit 3 of the refusal rule | **Fixed** in both places |

A3 has no harness case of its own (it needs this mod's own reading to fail).

### Round 22 (`d1850a81`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 19.07 min): CHANGES REQUIRED

A1, A2, A3 and A5 resolved, the owner's F1 to F4 corrected; for the installed single walk no enumeration failure from the bridge,
duplicate request, or skipped or repositioned native holder, and the order rule stated as suitable for the playtest. One
blocking finding, "under the no-regression criterion", which needs another mod's later `TickUnit` prefix. Reproduced before
correcting: the harness with the two new cases against `d1850a81`'s product source, 1,306 passed and 2
failed (`round22-reproduction-before-fix-d1850a81.log`).

Rounds 19 to 22 each found a case of the same kind: something of another mod's running between this mod's reading (in its
`TickUnit` prefix) and native's refresh. This round answers the kind and not only the case.

| Finding | Disposition |
| --- | --- |
| B1 (blocking). Round 21's refusal used the reading before the refresh alone: an enemy whose reach changed in between (a later prefix) was kept out for an arrow queued that tick | **Fixed, in two parts.** The prefix now has Harmony's lowest priority and the postfix the highest, so other mods' prefixes run before this mod's reading and their postfixes after it (checked against the installed Harmony in the contract script). And a refusal needs the admission to be due before and after the refresh. Harness: asked in that refresh, as on foot |
| B2 (should-fix). An enemy at the body's edge that forgot the rider in between was admitted on the earlier reading and kept | **Fixed.** A hold at the body begins only when the rider's terms and the unit's memory of him hold after the refresh as well as before it. Harness: never asked, as on foot. Round 21's case for A1 passes under the same rule |
| B3 (should-fix). The rider is queued by a spell first and rolls a weapon inside a request of that walk | **Recorded** ("A walk native began for another provocation") |
| B4 (should-fix, playtest step 10). The order was still predicted from which enemy had attacked the Horse | **Fixed.** Step 10 records the order and grades neither |
| B5 (note). Limit (b) | **Fixed** (it applies to a unit that does not hold the rider yet) |
| B6 (note). The not-bound warning is written at installation only | **Fixed** in the binding paragraph |

Also corrected: the F1 row said nothing of this mod runs inside native's own walk; it notes each unit the walk yields.

### Round 23 (`691aad5d`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 14.86 min): ACCEPT

"The owner playtest can proceed. I found no blocking defect for the installed configuration." B1, B2, B4, B5 and B6 resolved,
B3 recorded, the owner's F1 to F4 corrected. For the installed single walk: no enumeration failure from the bridge, no duplicate
request, no skipped or repositioned native holder; native's holders first, then the eligible holders of the Horse alone in the
Horse getter's order, "suitable for the playtest". Five findings, none blocking, each needing a callback of a mod that is not
installed or concerning tests and this handoff. The brief for this round left it to the reviewer whether a difference from the
previous commit that needs a mod that is not installed should hold the playtest (rounds 15 to 22 counted any such difference
as blocking).

| Finding | Disposition |
| --- | --- |
| C1 (should-fix; "recording these is sufficient for this playtest"). A change after native's admission can reverse the answer either way: a callback that removes the rider from the unit's memory after native took him; or, under another mod's veto, a highest-priority postfix registered earlier that shortens the unit's reach after native refused | **Recorded** ("Another mod's patches on `TickUnit`") |
| C2 (should-fix). A callback inside this mod's reading after the refresh takes the rider out of combat; the hold was then written after native's `Clear` of him | **Fixed.** Nothing of a refresh is written when native cleared a unit while it was being read. Reproduced on `691aad5d` (harness 1,308/1, `round23-reproduction-before-fix-691aad5d.log`); now nobody is asked for that tick's arrow |
| C3 (should-fix). A registration against the Horse made in another mod's `TickUnit` postfix is seen one refresh later | **Recorded** (same paragraph) |
| C4 (note). The patch-order check set the priorities itself; the round-22 forgetting case used another gap on foot and did not show the arrows queued | **Fixed.** Production registers through one method (`MountedPatchController.Registration`) and the contract script registers through it too; the case uses one gap and shows both arrows queued |
| C5 (note). Handoff: what this mod does during native's own walk; a later rebuild of a patched method; the two rules for a change between the readings | **Fixed** in the tick site's description, the binding paragraph and "Another mod's patches on `TickUnit`" |

The production change of this round (C2, and the one registration method) is reviewed in the next round.

### Round 24 (`5f5bca8b`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 12.16 min): ACCEPT

"The owner playtest can proceed with the listed mods. The new guard fixes the reproduced C2 case." C2 and C4 resolved, C1 and
C3 recorded, C5 resolved, the owner's F1 to F4 corrected. For the installed single walk: native holders in their original
positions, eligible additions after them in the Horse getter's order; no enumeration failure from the bridge, duplicate request
or skipped native holder; no further ordinary loss at the edge, lifetime leak or material increase in per-tick work. Seven
findings, none blocking: "none follows from the supplied installed contracts".

| Finding | Disposition |
| --- | --- |
| D1 to D5 (should-fix hardening). Five sequences in which a callback of another mod, inside one of this mod's own readings, clears a unit or throws, and a hold or a refusal is then lost or restored wrongly. D3 and D5 also need a veto that begins or ends during a fight | **Recorded, not corrected** ("Native ends a unit's engagements while this mod is reading", items 1 to 5). The reason: rounds 19 to 23 each corrected sequences of this kind and each correction was followed by further ones of the same kind, several of them regressions from the correction before (D3 and D5 are, from round 23's); none can arise from the installed mods as read; and the last two reviews each accepted the commit they were given, this one included. They are the first candidates for a hardening pass if the owner wants one before a release |
| D6 (note). A later transpiler of another mod that changes the matched loop is not seen | **Fixed** in the binding paragraph |
| D7 (note). The on-foot order is native's collection order, in which a freed place can be reused; "who is asked" holds while the holders stay as they are through the walk | **Fixed** in "Request order" |

The commit that records this round changes this handoff and the records only. `5f5bca8b` is the candidate: the Candidate tier
passed on it and the package under "Owner playtest" is built from it.

## Native gameplay evidence: BLOCKED (no fixture on this machine)

Every combat scenario of the guarded launcher needs the qualified disposable Working fixture
(`runtime-state/fixture-qualification.json`). This machine has none, no `KMC_AUTOMATION_BASELINE` and no KMC Working save; the saves
present belong to other projects and to the owner. Nothing was done to work around it. A startup smoke proves loading only.

**Startup smoke: not run.** The launcher's `-WhatIf` qualification of `mod-load-smoke` for the candidate package passed
(`Runtime WhatIf purity PASS`: no evidence, lock, transaction, Mods, process, game or save mutation). The live run was not
started: another lab session was publishing a release that refuses while any Kingmaker process starts, and the installed game is
the owner's own. The game has therefore not loaded this candidate at all; the offline native contract applies all nine patches
to the installed game's real methods through the installed Harmony12, and the first row of the playtest's log table is the
check that they bound in the game.

Native rows this change needs when a fixture exists, none run: turn-based and real-time bow shot with a melee enemy holding a
reaction at the Horse's body (reaction on the rider, then the Horse's follow-through), capturing the enemy's actual attack rule,
executor, target and reaction spend; the same pressed against the Horse (one reaction); outside the enemy's reach; enemy's reaction
spent; a rider with Point-Blank Master; a full attack and Manyshot against an enemy with one and with several reactions (rolls,
requests and reactions in order); a rider interrupted or killed by the reaction; mounted sword and Horse-only controls; unmounted
archer control.

## Owner playtest

**Candidate package** (diagnostic, not a release; the version stays 0.2.18), built from commit `5f5bca8b` after the independent
review accepted that commit (round 24) and the Candidate tier passed on it. It carries the corrections of the owner-side review
(F1 to F4) and writes the trace line the playtest needs:

| | |
| --- | --- |
| Package | `C:\Dev\KingmakerMountedCombatLab\artifacts\KingmakerMountedCombat-0.2.18-ranged-aoo-provocation-2-diagnostic.zip` |
| Package SHA-256 | `0b7d86378661a7ab0967e8a8741337aeb4c8b37ca351800a46d242d6872d00d5` |
| `KingmakerMountedCombat.dll` SHA-256 | `7d654c5a13b512fbe952c3be80ef4ca2db085c3a35f8ece6aebc191e15b3c9e1` (the DLL the Candidate tier tested, byte for byte) |
| DLL MVID | `f641639c-631c-4821-b088-09c4673ce817` |
| Contents | `KingmakerMountedCombat/Info.json`, `KingmakerMountedCombat/KingmakerMountedCombat.dll` |

It is a diagnostic build: the packaging refuses to make a release-named package while the trace is on, so a release needs
`BuildIdentity.RangedProvocationTrace` set to `false` first.

**First package, superseded and kept.** It was built from `e532a8e6`, before the owner-side review; its production code has the
defects F1 to F3 of that review and it should not be playtested:
`KingmakerMountedCombat-0.2.18-ranged-aoo-provocation-diagnostic.zip`, SHA-256
`7d19d96806c33dbddcbe5617ed7dad4b2103815a4ffc732e842084a0997d9355`, DLL
`c8aa1893fc9aaf3b535d375bc498e16af759861a7bc337f3ac7b9cd280e96872`, MVID `bf353306-38cd-4883-9700-6f0659f13fc3`.

Nothing was installed. To try the candidate package: with the game closed, copy your current `Mods\KingmakerMountedCombat` folder somewhere safe,
then put the package's `KingmakerMountedCombat.dll` (and `Info.json`, which is unchanged) into that mod folder (the mod has no
settings file to keep). To go back: with the game closed, put the saved folder back. Use a save you can throw away, or a copy of one: the repair
writes nothing to a save, but a playtest fight is not one to keep.

"The archer" below is whoever is being tested: Royon, except in step 7 if you use another character there.

### Setup

- **The archer and the Horse alone.** Keep everybody else out of the fight (not in the party, or parked well away with their AI
  off). Another character near the enemy can draw the enemy's reaction, or its attention, and spoil a trial.
- Royon with the longbow, **without** Point-Blank Master for the positive cases.
- Melee enemies with an ordinary weapon (not a reach weapon) and one attack of opportunity a round (no Combat Reflexes), not
  surprised, and sturdy enough to survive the arrows of one click. An enemy that an arrow kills or drops is no longer asked, on
  foot and mounted alike, and that trial shows nothing.
- Turn-based mode first; real time is step 9.
- In real time the archer goes on shooting after one click and may shoot unprompted. Pause to set up each graded shot, and keep
  the archer idle between graded shots (his AI off, his attack stopped), without moving him.

### Rules for every graded attack

They apply on foot and mounted alike. Each is the game's own rule; the repair changes none of them. "The attacker" is the unit
whose attack is being tested: the archer, except in step 8 (Royon with the sword, then the Horse).

- **Place, then restore the reaction, then attack.** Do all the moving first: moving away from an enemy can draw its attack of
  opportunity and spend the reaction you need. Then let the reaction come back. In turn-based mode it comes back with the
  enemy's own next turn, so let the enemy take that turn and return to the attacker's. In real time wait six seconds or more
  after the enemy's last attack of opportunity. Then attack without moving anyone.
- **Where a reaction is expected (steps 1 to 3, 5, their repeats in step 9, and step 10): the enemy must be in reach,
  standing, and able to act a moment after the archer's attack roll.** That is when the game asks it, not when you click. You
  know an enemy is in reach when it is making its melee attacks from where it stands: on the archer for the on-foot shots, on
  the Horse (or the archer) for the mounted ones. It must also have acted already in this fight: an enemy that has not had its
  first turn does not react. An enemy that is walking in that instant is asked and refuses. An enemy that cannot act (stunned,
  prone and the like) either is not asked at all or is asked and refuses. (Step 6 is the opposite case and has its own
  condition: the enemy stays out of reach. Steps 7 and 8 keep the enemy in reach, standing and able to act, so that its silence
  means something.)
- **Grade only an attack whose roll, by the attacker, is in the game's combat log.** An order can be accepted and end before
  the first arrow is rolled; that provokes nothing and shows nothing. Once the roll is there, give the game a second or two
  before you conclude that nobody reacted. On foot the mod prints nothing: the game's combat log is the only record.
- **Grade the first volley of one click.** One click can loose several arrows, and an enemy with one reaction answers once to
  them. In turn-based mode that is the whole click. In real time the archer keeps shooting, and after some six seconds the enemy
  can react again to a later volley: pause when the first volley's arrows are rolled and a second or two has passed, count up to
  there, and stop the archer's attack before you set up the next trial. Note where each reaction falls among the arrows, but do
  not grade that: the enemy's attack is its own command and runs when the game gets to it.
- **Record who attacked whom.** For the bow shots only an attack of opportunity by the enemy under test against the archer
  counts, for a positive and for a negative alike. For step 8 note any attack of opportunity by the enemy against Royon or the
  Horse.
- **The mod's line.** `Mounted ranged provocation: rider=…` is printed only when the repair added somebody to a shot, and only
  for the first 200 such shots of a session (restart the game to log again). Any other line that begins
  `Mounted ranged provocation:` is not a shot's line; send me the log if you see one. The line that belongs to a click is the first one
  logged after it. A missing line is never a result by itself: it cannot tell an enemy pressed against the Horse (inside the
  archer's own reach, where the game asked it already in 0.2.18) from an enemy out of reach, an exempt roll, or a session past
  its 200 lines. Where a reaction is expected, an entry `<enemy>:refused` on that first line means the game asked that enemy
  and one of the game's own conditions said no (it was moving in that instant, its reaction was spent, it could not act): that
  is the game's answer, not a failure; meet the rules above and repeat. On a later line of the same click `refused` is
  expected (step 5). The `riderFromMount` value on a line tells how far the saddle point is from the Horse's position.
  `riderThreateners` are the units the game itself had for the rider, and
  `mountBodyThreateners` the ones the repair added; with ordinary enemies those are the ones inside Royon's own reach and the
  ones at the Horse's edge.

### Steps

1. **Unmounted control.** Dismount. Let the enemy come to Royon and attack **him** (if it goes for the Horse instead, it may be
   out of reach of Royon: move the Horse away and try again). With the rules above met, shoot it with one click. Note in the
   game's combat log how many attacks of opportunity the enemy makes against Royon in the first volley. This is the result to
   match. For the positive cases you need a control in which the enemy **did** react: if it did not, one of the rules above was
   not met; repeat until it does, before grading any mounted shot against it.
2. **Mounted, same enemy.** Mount. Let the enemy come to the pair and attack it; do not press the pair against the enemy. With
   the rules above met again (the reaction it spent is back, it is attacking from where it stands), shoot it with one click.
3. Expected: the same number of attacks of opportunity as in step 1, each by that enemy against **Royon** (the combat log names
   the target).
   **This step counts as the repair working only if the log also has a line `Mounted ranged provocation: … mountBodyThreateners=[<enemy>:accepted]`
   for the shot.** Otherwise:
   - *A reaction, and no line* (in a session that has logged fewer than 200 lines; past that, restart the game and repeat).
     This shows nothing about the repair: the enemy was inside Royon's own reach (it went for Royon rather than the Horse, or
     stands tight against the pair), and 0.2.18 does the same. You cannot choose whom the enemy attacks; start the encounter
     again until it settles on the Horse.
   - *No reaction, and no line.* If the enemy was attacking the Horse from where it stood, was standing, had its reaction, and
     the same enemy reacted in step 1, this is a suspected failure of the repair: repeat once, and send me the log if it
     happens again. If the enemy was not attacking the pair (it had stopped out of reach), the trial shows nothing.
   - *A line with `accepted`, and no attack by that enemy on Royon in the combat log*, with Royon and the enemy both still
     standing: send me the log.
4. Expected: if the reaction leaves Royon able to go on, his attack finishes. If he completed his routine normally, the enemy is
   then still alive and still within the Horse's reach, and the Horse can act, the Horse makes its one attack routine on it with
   its own action, as in 0.2.18, without moving. If Royon's arrows killed the enemy, or the reaction interrupted Royon (stunned,
   knocked down, killed), the order simply ends: that is 0.2.18 too, and no Horse attack is expected.
5. **Reaction spent.** With a full attack of two or more arrows the enemy answers once in the volley, as in step 1. A line for a
   later arrow of the same volley, when there is one, reads `refused` for that enemy (arrows that resolve in the same instant
   share one line).
6. **Out of reach.** Stand the pair well clear of the enemy, farther than its weapon reaches from both Royon and the Horse
   (three steps or more for an ordinary weapon), inside bow range, and shoot. The enemy must still be that far away a second or
   two after Royon's attack roll; in real time it will be closing in, so shoot while it is far, pause a second or two after
   the roll, and discard the trial if it reached the pair in that time. Confirm Royon's attack roll in the combat log: no attack of opportunity
   by that enemy against Royon and no `Mounted ranged provocation:` line, as on foot at the same distance.
7. **Exemption.** With an archer who has Point-Blank Master for the weapon (Royon after a respec, or another mounted archer
   who has it, tested alone as Royon is), repeat steps 1 and 2 with the enemy in reach, standing, able to act and with its
   reaction, attacking from where it stands. Confirm that archer's attack roll in the combat log each time: no attack of
   opportunity against that archer in either, and no `Mounted ranged provocation: rider=<that archer>…` line for the mounted
   shot. Such a line for a confirmed shot by that archer, `refused` included, means a request got past the exemption: send me
   the log.
   What this step shows is that mounted equals on foot for an exempt archer. That the feat is what silences the enemy is shown
   only by the same archer without the feat drawing a reaction in the same place: Royon in steps 1 to 3 if Royon is the one
   respecced; with another archer, do not draw that conclusion.
8. **Controls.** A mounted sword attack by Royon, and a Horse attack on its own (Royon's Standard spent), next to an enemy that
   is attacking from where it stands, able to act, and has its reaction. Confirm the attacker's roll in the combat log (Royon's for the sword, the
   Horse's for its attack): no attack of opportunity by the enemy against Royon or the Horse because of that attack. If there
   is one, send me the log and say whom it was against.
9. **Real time.** Repeat steps 1, 2, 3 and 6 with the game unpaused. For 1 to 3 the rules above apply: in particular a
   real-time on-foot control in which the enemy reacted, the enemy attacking from where it stands, six seconds or more since its
   last attack of opportunity, and only the first volley graded; the mounted positive counts only with a
   `mountBodyThreateners=[<enemy>:accepted]` line for the shot. For 6, step 6's own condition applies (the enemy still out of
   reach a second or two after the roll).
10. **Several enemies**, in a fresh encounter, in turn-based mode and again in real time. Call the two enemies A and B.
    1. With A alone at the pair, do steps 2 and 3 until a shot gives the line `mountBodyThreateners=[<A>:accepted]`. That line
       shows A holds Royon from the Horse's edge (an enemy can stand there and see him and still not hold him yet), and it gives
       you A's id.
    2. From then on **do not move the pair**, and A must stay where it is, attacking, able to act. Let B come to the pair by
       itself and attack it. If the pair has to move to bring B in, or A steps away, falls or is stunned, start step 10 over:
       A's hold may have ended, and B may then come to hold Royon first.
    3. With the rules above met for both (both reactions back, both attacking from where they stand), shoot either of them with
       one click.

    Expected in the mod's log, on the first line after that click: **both** enemies in `mountBodyThreateners`, each `accepted`.
    The order on the line is the order the game was asked in: write it down. Either order is right. The game asks in the order
    of its own list of the Horse's attackers, and an enemy that was in that list before, went away and came back takes the place
    it had, whichever of the two it was attacking.
    Expected in the combat log: one attack of opportunity from each enemy against Royon, two in the first volley, **in a trial
    in which Royon and both enemies stay standing until both attacks are rolled**. Trials that show nothing, to be started over
    at step 10.1: the first attack drops Royon (the second is then not rolled, although the line shows it `accepted`); an arrow
    drops an enemy before the game asks it (the line then lists only the other); an entry on that first line reads `refused`;
    an enemy appears under `riderThreateners` instead (it was inside Royon's own reach, and the line then says nothing about
    their order). The two attacks themselves can appear in the combat log in either order; compare the combat log for who
    attacked whom and how often, not for order.

### Log lines (`output_log.txt` or the UMM log)

| To show | Evidence |
| --- | --- |
| The candidate is what is installed | the installed `KingmakerMountedCombat.dll` has the SHA-256 recorded above for the frozen candidate, and the log has no line `Mounted ranged provocation is not bound`. The startup line `Installed exact-token Harmony12 …` is the same in 0.2.18 and does not tell the builds apart; the `Mounted ranged provocation:` line of step 3 is printed by this candidate only |
| The archer's shot | the archer's attack roll in the game's combat log. For a mounted shot the mod's log also has `Mounted combat command accepted: action=RiderRanged …; targetId=<enemy>; …` and `Mounted combat command terminal: action=RiderRanged …` around the order, but both are also printed for an order that ended before its first arrow, so they alone do not show a shot. An on-foot shot leaves no line in the mod's log |
| Threat discovery, the request, the target and the game's answer (required for step 3) | `Mounted ranged provocation: rider=…; mount=…; weapon=…; riderFromMount=…m; reactionTarget=rider; riderThreateners=[…]; mountBodyThreateners=[<enemy>:accepted]` |
| Reaction refused by the game (step 5) | the same line with `<enemy>:refused` |
| The only threatener is pressed against the Horse, inside the archer's own reach | the game asks it by itself, as in 0.2.18: its attack of opportunity against the archer is in the combat log, and there is no `Mounted ranged provocation:` line for the shot (in a session that has logged fewer than 200 of them). This shows nothing about the repair. (With a second enemy at the Horse's edge there is a line, and the pressed one is under `riderThreateners`) |
| Exemption, or nobody in reach (steps 6, 7) | the archer's attack roll in the combat log, no attack of opportunity against the archer after it, and no `Mounted ranged provocation:` line for the shot (in a session that has logged fewer than 200 of them) |
| The Horse's follow-through | the Horse's own attack roll against the rider's target in the game's combat log (hit or miss), after Royon's routine. In the mod's log the Horse's `Mounted combat command terminal: action=MountPrimaryNatural …` line follows the rider's terminal; that line alone is not the evidence, because it is also printed, with `observed=not-reached`, for a Horse command that ended before its first strike |

### What to send me

Please send the log, and say which step, if with the setup and the rules above met:

- the mounted count differs from the on-foot count in either direction (steps 2 and 3, 7, 9), as step 3 tells the
  cases apart;
- a negative control shows an attack of opportunity after the attacker's confirmed roll: by the enemy under test against the
  archer in steps 6 and 7, against Royon or the Horse in step 8; or a confirmed exempt shot (step 7) has a
  `Mounted ranged provocation: rider=…` line for that archer;
- in step 10, in a trial in which Royon and both enemies stayed standing and both enemies were attacking from where they stood
  with their reactions back: the first line after the click names A or B in neither list, has both in `mountBodyThreateners`
  in another order than A, B, or reads `not-requested` for either; or the combat log shows other attackers, another target or another number of
  attacks in the first volley than that line's `accepted` entries;
- the Horse does not follow through where step 4 expects it to.

Not discrepancies: the two attacks appearing in the combat log in the other order; a `refused` entry on a later line of a
click; a missing line by itself; a trial listed above as showing nothing.
