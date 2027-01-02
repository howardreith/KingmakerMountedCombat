# Sprint 05B: Order of the Lion (C05B-1 to C05B-3)

Status: offline draft. Nothing here has run in the game. Gate: `scripts/Test-CavalierLion.ps1`.

Code: `Domain/CavalierLionRules.cs` (rules), `Integration/CavalierLion.cs` (blueprints and components), one module row in
`CavalierOrderBlueprints.Modules`. Which mount a rider is on comes from `MountedPatchController.MountOf` (05A). One Harmony transpiler, on the two native methods
that roll a save for a list of actions (see below); everything else is component handlers.

## C05B-1: dodge against the mark, Lion's Call

**Behaviour**
- Level 1: +B dodge to Armor Class (B = 1 + L/4, rounded down) in an armor class calculation whose attacker is the cavalier's live mark.
- Level 2, Lion's Call: standard action, personal, no pool. The cavalier and every conscious ally within 60 feet (footprint, inclusive,
  line of sight) at the cast get one buff for L rounds: +1 competence on attack rolls, +C competence on saves against fear, and two d20s,
  keeping the better, on a save against a frightened or panicked effect. C is read once, at the cast.
- A recast replaces that cavalier's own buff on each unit it reaches. An ally out of the new call's range keeps the earlier one to its end.
- Two Lions leave two buffs. The higher competence value counts once; a save gets one extra die at most.

**Which saves get the second die: failing this very save could frighten this recipient now** (reviews r01 and r02)
- Kingmaker has one condition for both, `UnitCondition.Frightened`; flight is `UnitState.IsPanicked`, derived from it by `UnitFearController`.
- The descriptors cannot answer. `SpellDescriptor.Fear` is also on effects that never frighten (Bane, Doom, Castigate, Weird), and what a
  failure does can depend on the recipient.
- Nothing in `RuleSavingThrow` says which action list the save decides, and one blueprint can hold several (Striking Fear has two attack
  triggers, Banshee Blast two saves). The two native methods that roll a save for a list, `AbilityEffectRunAction.Apply` and
  `ContextActionSavingThrow.RunAction`, therefore hand that list over as they make the save (`MountedPatchController`,
  `SaveActionsTranspiler`: one call after the one `new RuleSavingThrow`). A component handler cannot see it, hence the patch. If another mod
  has changed a method so that this is not plain, it is left alone and its saves get no second die ("A patch that does not fit" below).
- Only that list is read. A buff counts when it imposes `UnitCondition.Frightened` (`AddCondition`, `BuffStatusCondition`) or applies such a
  buff at once. Native conditions are asked in the effect's own data scope about the recipient, as the effect will ask them. No action runs
  and no rule is triggered.
- What native `RuleApplyBuff` does to the buff is followed: `BuffSubstitutionOnApply` (the Forest Knight's bracers give Hideous Laughter
  instead), `BuffDescriptorImmunity`, `SpecificBuffImmunity`, the condition's own immunity, and the easiest difficulty (`ExtraDecline`),
  where a fighting party member suffers each kind of negative effect once: kinds already suffered, and those that earlier buffs of the same
  failure add (Eyebite's sickness before its fright). Last, a buff the recipient's live `UnitPartBuffSuppress` lists hold
  down by descriptor, school or name (Unbreakable Heart) does nothing and does not count. The lists are read, not the effects that fill them
  (review r04): the game does not save them, and a loaded effect does not fill them again, so after a load Unbreakable Heart runs and
  suppresses nothing. If the part cannot be read, the buff counts as suppressed.
- Only the save's original die gets the second one. The native rule stores its die at once (`RuleSavingThrow.D20`), so a die asked for under a
  save that already shows one is a replacement, such as Gunslinger's Slinger's Luck or Call of the Wild's Persistent Spell, and stays single.
- From the 2.1.7b dump, what depends on the recipient: Eyebite (9 Hit Dice), Terrifying Croak and Striking Fear (already shaken), both
  dragon Frightful Presence areas (4 Hit Dice, else shaken), Cause Fear and Scare (5 Hit Dice, Remove Fear), Wild Gaze (creature type).
  Always, for any recipient that saves: Fear, Banshee Blast (Will, not its Reflex half), Trollhound Howl, Frightful Moan, Frightening Tune,
  Nightmare weapons. Briar and the devil apostate frighten by chance and count. Never: Bane, Doom, Castigate, Phantasmal Killer, Weird.
- The +C bonus is separate: the native Fear descriptor, or a save that gets the second die (several frightening effects lack the descriptor).

**The safe answer is no second die.** It is given, as a known and accepted miss, for:
- a save made anywhere else: a buff's own save each round (in the dump only Turn Undead's `FrightenedUndead` frightens there) or a
  save a condition, a pit or another mod rolls itself;
- a condition that cannot be evaluated (another mod's condition class, one that throws, `ContextConditionIsFlatFooted` because it runs a
  rule, `ContextConditionFavoredEnemy` because it adds a unit part, a comparison with a custom property because its getter can do anything),
  unless the remaining conditions decide or both branches frighten;
- action types other than the native conditional, saved, apply buff and the two random actions, and whatever a further save decides;
- anything past 64 nested levels or 1024 actions. Each action is read once, so a graph that contains itself or shares parts ends;
- on the easiest difficulty, a fright that follows one of several possible outcomes of the same failure, if any of them adds its kind.
Other mods' own rules for buffs are not followed, with one exception since 31 December 2026 (K05). Call of the Wild replaces the native
suppression components with its own, keeps its own lists in `UnitPartBuffSuppressSaved`, saves them, and lets `Buff.Activate` ask only those; the
native lists are then empty, and until then a second die, and the +C it brings, was given against a fright that such an effect holds down. That part is
now looked for by its name among the recipient's unit parts and its three lists are read as the native ones are, with no dependency on the mod; lists that
cannot be read count as holding the buff down. **Corrected on 1 January 2027**, after reading the supported build itself (1.14.4c-2.1, SHA-256 `4ebf8e1e...`): its
Unbreakable Heart is not such an effect. That mod takes the suppression off it and has it clear the fears once, when it is cast; a later fright does land, so the
second die is right then. Intellect Fortress is an effect there that does hold fears down. `Test-CavalierLion.ps1` now runs that mod's own classes from the
installed file where it is present, and says `NOT RUN` where it is not. Conditions are asked before the roll, so a change an earlier action of the same failure
makes to them is not seen; no native frightening effect in the dump depends on one. A d20 that another mod rolled under the save before the game rolls the save's own would
pass for the original; none is known.

**Native contracts**
- `RuleCalculateAC` with a temporary `ModifierDescriptor.Dodge` modifier on `Stats.AC`: dodge stacks and is lost when flat-footed.
- `AddStatBonus` on `AdditionalAttackBonus`, Competence, as Inspire Courage uses that stat.
- `RuleSavingThrow.OnTrigger` rolls `Dice.D20`, a nested `RuleRollD20`; `SetReroll(1, true, ...)` there is what native `ModifyD20` does.
  The save itself runs once. A roll some other effect already rerolls is left to that effect, in either order.
- The Charisma value travels in `AbilitySharedValue.StatBonus`; `MechanicsContext` copies shared values to the buff's context and saves them.

- Attack log: the dodge bonus ends with the armor class rule, before the log reads the stat. When it counted, the component adds
  its `BonusSource` after the calculation. `RuleCalculateAC.BonusSources` is only the log's list; `AddBonus`, which changes the sum, is not used.

**Offline evidence**: the product's components on the native rulebook, event bus, buffs and stats: boundary, recipients, recast, two Lions,
expiry, zero and negative Charisma, both orders against another effect's reroll. The effects above are run by the native actions with every die a
natural 1, through the product's transpiler: the save has two dice exactly when the native game then leaves the recipient frightened. Both
sides of each limit in alternating order, both Striking Fear triggers, bracers on, off and with another substitute, the complete Eyebite
list on and off the easiest difficulty, in and out of combat and the party, suppression by descriptor, school and name,
Unbreakable Heart through the game's own serialization, post-load and turn-on, and a replacement die. Unknown conditions and cyclic, shared (2^40 paths), very deep
and very wide graphs are read only.

**Only the game can show**: the cast, its action and its area display; companions and summons as recipients; real Fear, Cause Fear and
Frightful Presence saves in the combat log; a save and reload with the buff on.

## C05B-2: For the King

**Behaviour**: level 8, swift action, only in combat, once per combat. The cavalier and conscious allies within 30 feet get +C competence on
attack and damage rolls for one round.

**Once per combat**: a native `BlueprintAbilityResource` with a maximum of 1, spent by `AbilityResourceLogic` when the engine commits the
cast; a cancelled cast never reaches the spend. `AbilityCasterInCombat` requires the encounter. The use returns:
- when the party's combat ends (`IPartyCombatHandler`, false);
- when the cavalier joins a combat the party is not yet in (`IUnitCombatHandler` join while `Player.IsInCombat` is false).

A native party "combat started" event is not used, because it is also raised after loading into a saved fight. That load is Mounted
Combat's own: `NativeCombatActorPersistence.RestoreActor` calls `UnitCombatState.JoinCombat`, which raises no unit join, so it renews nothing.
The amount is in the native save. A rest also refills the resource, outside combat.

**Duration**: the native buff clock. Real time: six seconds. Turn-based: the start of the cavalier's next turn (or of the recipient's, if
that comes first after six seconds of game time).

**Offline evidence**: C = -2, 0 and 4, overlap with the Call and a second Lion, a morale bonus beside it, both clocks, the use through
rejoin, restored fight, combat end and retraining.

**Only the game can show**: the real combat start and end events in both modes, a mid-fight save and reload, the swift action spent.

## C05B-3: Shield of the Liege

**Behaviour**: level 15. While the cavalier is conscious and awake, an adjacent ally has +2 shield bonus to Armor Class. Not the cavalier.
His mount is an ally and is adjacent.

**How**: the level 15 feature itself handles each `RuleCalculateAC` (a global rulebook handler) and adds a temporary
`ModifierDescriptor.Shield` modifier to that ally for that calculation. There is no area and no buff, so nothing can be left behind by
movement, collapse, death, an area change or retraining. The cost: allies show no icon, and their character sheet does not include the bonus.

**Adjacent**: `CombatMountDismountPolicy.IsAdjacent`, the pair's existing rule: centre distance within both footprints plus 1.5 metres, in
line of sight. A rider is measured as its mount, on either side.

**Only what it adds is on the stat** (review r02). Shield bonuses do not stack, so the component puts on the stat only what +2 adds beyond the
ally's best other non-stacking shield modifier, nothing when that is +2 or more, as a modifier that adds to it (`StackMode.ForceStack`). An
equipped shield is one Shield modifier that already includes its enhancement (`ItemEntityArmor.RecalculateStats`). A second Lion finds the
first one's and gives nothing. Nothing is added for a touch attack, which passes every shield; flat-footed attacks meet it.
- The reason: native Brilliant Energy, and Call of the Wild's shielded spell combat and Irresistible Dance penalties, take a shield away by
  adding the raw shield modifiers up. That mod does it in the target's handlers, before the attacker's Brilliant Energy is known, so a
  correction afterwards cannot reach them. Now each of them takes exactly what was given, and the ally has the armor class it has with no
  Lion near. No dependency on that mod, and `MountedShieldService.CorrectBrilliantEnergy` is Mounted Shield's alone again.
- The bus calls global handlers, then the target's, then the attacker's. Within the global phase the only other shield that can change is the
  rider's on its mount (Mounted Shield), so the Lion has it settled first (`SettleMount`), whichever handler was called first.
- What comes later in the same calculation is settled when it is done (K05; before, both were accepted limits). Another mod's shield added in the target's
  phase came on top of the Lion's part: now only what +2 adds beyond it stays, and that mod's modifier keeps its value.
- **A covered ally loses its shield once.** Call of the Wild has two effects that subtract the whole shield from the target's side (Irresistible Dance, and a Skirnir's
  spell combat with a shield), and Brilliant Energy subtracts it again from the attacker's. An ally with a +1 shield had 9 in place of 10, with a +5 shield 5. Since
  1 January 2027 one loss stays, the weapon's or else the largest, and the others are given back. What stays is no more than the shields had given: the effects and the
  weapon add up every shield, also two that do not stack, so a +1 shield under another mod's +4 was worth 4 and cost 5 (armor class 9), a +5 shield beside a +4 cost 9
  (6). Both are 10 now. What the Mounted Shield's own correction already gives back is not given twice. One effect alone stays as the game has it (9 and 6). The two effects are
  known by the exact type names of their components in the attack's bonus sources. Left as they are: the same attack on someone no Lion covers, a touch attack, a shield
  taken away by an effect with another name, and the game's own sum, which counts two shields that do not stack both.

**Attack log**: the list gets one entry, what the Lion added to the resolved armor class, by name. It gets none where a better shield left him nothing to add, or where the
shield was taken away: the loss is then listed without his part, and only once. The ally's sheet and its icons never show the bonus, because it holds only for one attack (the icons are read from the game's
own list, `CharacterBuffPartVm`, before, during and after each attack; the same list does show a visible effect, and leaves out a hidden one and a class feature). Its type text is the native "Other": `AddBonusSources` fixes that word
for every bonus source.

**Offline evidence**: inside and outside the boundary, a wall, two Lions, both pair sides, unconscious, dead, absent, hostile, retrained, and
the native turn off and on. 864 calculations with the Mounted Shield service listening before or after the Lions: zero, one or two Lions; no,
a weaker or a stronger shield; no, a weaker or a stronger Mounted Shield; melee or touch; flat-footed or not; with and without a raw shield
penalty in the target's phase and Brilliant Energy set in the attacker's. The log's terms add up. A Mounted Shield that appears in the event
itself is counted once, whichever is asked first.

**Only the game can show**: real footprints and a real mounted pair, an actually equipped shield, the armor class in the combat log.

### The redirect (owner decision of 25 December 2026: the printed rule, not +3)

**Printed** (Advanced Player's Guide): as an immediate action, declared before the attack roll, the cavalier redirects to himself an attack made
at a creature adjacent to him by a creature within his reach. It is made against his Armor Class and defenses; he loses cover and concealment.

**Behaviour**: a toggle, Redirect Attack, off until the player turns it on, as Danger Ward's. While it is on, the next attack that qualifies
is made against the cavalier and pays his immediate action (`MountedCombatDefenseService.TrySpendImmediate`, the native swift action and
its debt). One attack for each immediate action; the toggle stays on. It qualifies when:
- a unit's own attack command makes it with a weapon: melee, ranged, natural, a touch weapon, one of a full attack, a charge or an
  attack of opportunity;
- the attacker is the cavalier's enemy and in his reach, with the melee weapon he threatens with, else his natural reach, from his mount's
  footprint while he rides, with a clear line;
- the target is another living creature adjacent to him (the rule above), his mount included, and not his enemy;
- he is in the fight, has had his initiative, can act and has an immediate action left.

**How** (`CavalierLiegeRedirect`): `RulebookTargetEvent.Target` is read-only and every listener reads it, so nothing is swapped inside a rule.
`UnitAttack.TriggerAttackRule` and `UnitAttackOfOpportunity.OnAction` each make one `new RuleAttackWithWeapon`. A transpiler puts one call in
its place, which returns that same rule, or one aimed at the cavalier. Mirror Image, damage reduction, saves, Challenge and Mounted Combat
then all see one attack at one target. The first method's later reads of its target (the hit and its animation) follow the attack. The
attacker's order keeps its own target for the next attack. A redirected roll ignores the cavalier's concealment (`IgnoreConcealment`),
gets no cover from the optional cover mod, and does not rend; nor does the claw after it on the ally (`UnitAttack.IsRend`), because rending
needs both on one creature. The rule is made before the payment, and a fault gives back the engine's own attack.

**Left out**
- Rays, touch spells and every other spell: they roll without an attack rule and keep their target apart from the roll, so the damage would
  land on the ally.
- Attacks an ability makes (Cleave, Vital Strike, a spell that carries a weapon attack) and scripted scenes: they give their other effects to
  the target they were cast on.
- Combat maneuvers.

**All three patches or none, also later.** The ordinary attack, the attack of opportunity and the Rend are one group. When a mod that comes after
the start takes away one hook, `Redirect` asks the patch policy first and leaves every attack alone: the ally keeps it with his +2, and the Lion
pays and owes nothing. Without that mod it works again. Until 26 December 2026 the other kind of attack was still redirected and paid for; the
probe's `LateConflict` fails on the build before (`193a12d5`) in both directions and passes on the repair. A mod that removes this mod's own patch
by name is noticed since 31 December 2026 (K05): just before a payment the policy asks Harmony whether this mod's three hooks still stand. If one is
gone, no attack is redirected, nothing is paid or owed and one log line names Redirect Attack and the method (the +2 stays); no other mod's patch is touched or put back.

**Offline evidence** (`scripts/cavalier/CavalierLiegeProbe.cs`, on both native methods as rewritten): each kind of attack; every refusal at no
cost; two Lions; riding; reach; both clocks; both claws of a creature that rends; a fault. The native plan `lion-liege` is also played offline
(`scripts/cavalier/Test-LiegePlan.ps1`).

**Native evidence**: `cav08-plan-lion-liege-02` passed in the game on DATA on 25 December 2026 (build `c32bcc6a`, made from `34c8bf42`): on foot
and in real time, one ordinary attack and one attack of opportunity. On the old laptop, on 26 December 2026 and on the
repaired code (one DLL, `5d795070`, built from `aac78839` and again from `01397a61`): `cav08-plan-liege-mounted-02` (his horse, and an ally beside it,
from the saddle) and `cav08-plan-liege-turns-02` (the debt in turn-based combat) passed, with the installation restored and verified.
`cav08-plan-liege-turns-01` stays a FAIL: the native surprise round gave him a turn the plan did not expect; its five redirect cases passed. Both plans
are also played offline (`scripts/cavalier/Test-LiegeRidingPlans.ps1`). The late mod conflict is proved by the probe only.
`cav08-plan-liege-foot-02` (31 December 2026, old laptop, build `c7e27bb8` from `1e7af96b`; the laptop's own mods, Call of the Wild among them): Redirect
Attack for an ally on foot in turn-based combat. In the Lion's own turn it cost that turn's swift action; in the enemy's turn it was owed and taken from his next
turn; without a swift action nothing was redirected or paid. The run's page on GitHub says "unknown", because the upload of the result was refused; the
result read from the laptop itself is a pass, the installation was restored and verified, and the plan's reader run again on that result passes all 16 general
checks and all four cases. Its identities, verdicts, restoration and every attack, payment and next turn are in `docs/evidence/known-issues-2/lion-foot-run.txt`, made by a script from the run's own records.
Two rules were not kept then, and that stays recorded: this run was started before an independent review had read its code, and the whole plan check (`Test-CavalierPlan.ps1`, 4244 seconds)
was run although an ordinary check may take 30 minutes. `Test-CavalierPlanReader.ps1` now checks the reader of this plan alone in half a minute: four sound worlds and 19 that it must refuse.
Its whole output, exit code, seconds and commit, with the sprint's test budget at that time, are in `docs/evidence/known-issues-2/lion-foot-reader.txt`, written by `scripts/cavalier/New-LionReaderRecord.ps1`.

**Only the game can show**: a real full attack, bow shot and charge that change target in the middle, the animations, a real cover bridge.

## Gates
Review r01 (Codex): four findings. Review r02: three P2 (an inactive sibling trigger, substitution and the easiest difficulty, raw shield
penalties) and one P3 (custom properties). Review r03: two P2 (a replacement die, native suppression) and one
P3 test gap (the recipient outside the party is now in combat). Review r04: one P2 (suppression after a load). Each was confirmed in the native code, and a mod's in its source, first.
`Test-CavalierLion` 50/0, with 113/0 in its probe. Eighteen deliberate product faults each fail the gate (removing the read-once rule makes it run without end).
`Test-CavalierChassis`, `-Bond`, `-Banner`, `-Sword`, `-Challenge`, `Test-MountedShieldNativeContract`, `Test-PairedActivationContracts` and
the component runner pass.

## Left to the owner or lead
- The native teamwork feats that say "adjacent" use a radius of 5 metres, not 5 feet: their integer `Radius` of 5 binds to the metre
  overload of `GameHelper.GetTargetsAround`. This order does not copy that.
- The call is heard, so a blinded ally receives it, unlike the Banner and Tactician.

## A patch that does not fit

Both patches of this order go through `CavalierPatchPolicy` (Sprint 04 exit review, F1; the rule is in `SPRINT-04B-SUPREME.md`). Another mod that changed one of the methods no longer stops Mounted Combat.

| Patch | Rule |
| --- | --- |
| `UnitAttack.TriggerAttackRule`, `UnitAttackOfOpportunity.OnAction`, `UnitAttack.IsRend` | One group (Redirect Attack): without all three no attack is redirected. The +2 needs no patch. |
| `ContextActionSavingThrow.RunAction`, `AbilityEffectRunAction.Apply` | Independent: each names only the saves it makes itself. Without it those saves name no list and earn no second die; the native save is untouched, and the saves of the other place still count. |

`SaveActionsTranspiler` no longer logs on its own. If the one `new RuleSavingThrow` is not there, the policy returns the body unchanged, writes the one log line and makes the hidden class unavailable. `Test-CavalierSupreme.ps1` shows both places beside a mod that makes the save through its own method, and with each patch made impossible: only that one hook is missing.
