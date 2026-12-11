# Proper Flanking 2 compatibility: a mounted pair is not its own cover (2026-12-11, owner mission)

Owner report on 0.2.19, Wolf Lair (`WolfLairHE2`, turn-based): mounted Royon fires a bow next to wolves and draws no attack
of opportunity; on foot the same shot does. Branch `codex/mounted-ranged-aoo-wolf-lair` from main `5d3fea44` (the 0.2.19
release plus records). The owner approved, on 2026-12-11, "a narrow, optional, reversible Harmony12 compatibility hook into
Proper Flanking 2 from Mounted Combat", with a diagnostic candidate for the next playtest, Proper Flanking 2 left enabled.

## Cause (installed assemblies, by IL; not yet observed in a game)

Proper Flanking 2 1.2.3-2.1 (`Mods\ProperFlanking2\ProperFlanking20.dll`, SHA-256 `b12baf53...8b2666`, assembly 1.0.0.0, MVID
`980f03cb-a29f-4ed1-9903-086f5ab23328`) is active in the owner's log. Its prefix on `UnitCombatState.AttackOfOpportunity`
(`UnitCombatState__AttackOfOpportunity__Patch`) refuses the request, before native runs, whenever
`Cover.hasCoverFrom(target, reacting unit, ...)` is not zero: no reaction is spent, no attack is made.

`hasCoverFrom` asks every living unit around the midpoint of target and attacker (`GameHelper.GetTargetsAround`, no line of
sight) for its contribution (`providesCoverToFrom`), counts the providers, combines their flags and returns early once the
cover is full. `providesCoverToFrom` starts every provider at `High` (16) after its exemptions (a no-cover fact, the attacker
ignoring cover, two sizes smaller, prone, dead, unconscious, condition 16), whatever its line tests add. A seated rider's
position is its saddle point, about 0.17 m from the Horse's centre (the Horse's body radius is 0.9 m), so the Horse is always
around the midpoint between Royon and any enemy, and always counts: every attack of opportunity against a seated rider was
refused, from an enemy pressed against the pair or at the Horse's edge alike, whatever 0.2.19's ranged provocation repair adds
to native's walk. On foot nobody stands at the midpoint of Royon and an adjacent wolf, so the shot provokes.

The same code, in the other directions (shown by the check below on Proper Flanking's own methods; not measured in a game):

- an attack of opportunity against the Horse is refused because of its rider;
- an attack of opportunity by the rider or by the Horse is refused because of its partner;
- Proper Flanking's armour-class prefix (`RuleCalculateAC__OnTrigger__CoverFix`, same `hasCoverFrom`) gives +4 (full) or +2
  (partial) soft-cover armour class out of the pair's own partner when its line tests also hit: to the rider against attacks,
  and to the targets of the rider's arrows.

Nothing in the repository named Proper Flanking before this change; 0.2.19's contract script surveyed Call of the Wild only.
The other installed mods were read for this path: Bug Fixes' TickUnit prefix is not applied beside Call of the Wild, Gunslinger
patches after acceptance, Tweak or Treat has no engagement patch.

## Repair

`src/KingmakerMountedCombat/Integration/ProperFlankingCoverCompatibility.cs` rewrites exactly one call site of one method,
through Harmony12, without touching Proper Flanking's files or settings. In `Cover.hasCoverFrom`, right after Proper
Flanking's own call of `providesCoverToFrom` for one provider:

    ldloc <provider>; ldarg.0; ldarg.1; ldarg.2; call providesCoverToFrom;
    ldloc <provider>; ldarg.0; ldarg.1; call ProperFlankingCoverCompatibility.Contribution;   (inserted)
    stloc <contribution>

`Contribution` returns none when the provider and the target, or the provider and the attacker, are the two distinct members of
one current mounted pair (`MountedPatchController.PatchBridge.SameActivePair`: the relationship that owns the first is
mounted and holds both as its exact active pair units, read at each question), and Proper Flanking's own value otherwise
(`Domain/MountedCoverPartnerPolicy.cs`). Proper Flanking still asks the partner once, in its own order; its counting, combining,
early return and one-provider exemption then run on the filtered value. So:

- all four directions are corrected: against the rider, against the mount, by the rider, by the mount; and the soft-cover armour
  class computed from the same answer;
- cover from any other creature is kept, alone, beside the partner in either order, or with several providers; a mounted pair
  still covers two units outside it; another pair's member still covers; a riderless horse still covers;
- the raw-mask rule is accounted for: Proper Flanking's reaction prefix refuses on any non-zero mask, `High` or `Low` alone
  included (its armour-class check reads those as no cover). The partner's whole contribution is removed, not only its
  armour-class flags; a third party's `High` alone still refuses, as Proper Flanking intends;
- `providesCoverToFrom` itself, and its other caller (the Coordinated Shot prefix), are not touched.

Binding (`Start` at Mounted Combat's patch installation, `Poll` once a frame from `CompositionRoot.UpdateCore`): a scan of the
loaded assemblies, then the AppDomain's `AssemblyLoad` event (it only notes the load; binding waits for the next poll). The
owner's log loads Mounted Combat before Proper Flanking; both orders bind. The binding requires one assembly named
`ProperFlanking20`, one `Cover.hasCoverFrom(UnitEntityData, UnitEntityData, AttackType, ItemEntityWeapon)` and one
`Cover.providesCoverToFrom(UnitEntityData, UnitEntityData, UnitEntityData, AttackType)` returning a 32-bit flags enum with
`None = 0`, and exactly the call site above. Anything else is left untouched (a partial rewrite is never applied), one warning
is logged, and Mounted Combat goes on. The rewrite has its own Harmony owner (`KingmakerMountedCombat.ProperFlankingCover`),
started after every core patch and removed with them; a failure there cannot stop Mounted Combat from loading. If another mod
later patches the same method and hides the site, the loss is reported. Nothing is stored in a save; no fact, buff or setting
is added.

Unchanged: native reaction eligibility, spending, cooldowns, exemptions, targeting and attack execution; 0.2.19's ranged
provocation repair; Mounted Shield; everything when Proper Flanking is absent.

## Gameplay consequences (with Proper Flanking 2 installed)

1. Enemies threatening a seated rider now get their attack of opportunity when the rider shoots (or casts, or does anything
   else native counts as provoking), subject to native's own rules. Before, Proper Flanking refused all of them.
2. Enemies threatening the Horse get their attacks of opportunity against it.
3. **New:** Royon and the Horse make their own attacks of opportunity (and spend their reactions on them). Before, each
   partner's presence refused them.
4. Soft-cover armour class no longer comes from the pair itself: Royon loses the +2/+4 his Horse gave him against some
   attacks, and his arrows' targets lose the +2/+4 the Horse gave them against him (the same for the Horse with Royon).
5. Not changed, by request: Proper Flanking's Coordinated Shot still treats the Horse as in the way (`providesCoverToFrom`
   is called directly there), so Royon does not get Coordinated Shot's bonus through his Horse. Genuine cover by other units
   still refuses reactions and adds armour class exactly as Proper Flanking decides.
6. Native exemptions remain: in turn-based round one, an enemy that has not yet acted cannot react
   (`CanActInCombat`/initiative), Point-Blank Master shots do not provoke, a spent reaction is spent.

## Diagnostic candidate (trace on)

`BuildIdentity.RangedProvocationTrace` is `true` on this branch: a diagnostic candidate. A release sets it `false` (as at
0.2.19, `c473f277`); `scripts/QualificationPackaging.ps1` refuses a release-named package while it is on. With it on, besides
0.2.19's ranged provocation lines, `Integration/MountedReactionTrace.cs` writes at most 400 lines a session (at most 120 of
them cover lines outside a request), each starting `Mounted reaction trace:` and each about a member of a mounted pair:

- `on (...)` once at start; Proper Flanking's binding line (`Proper Flanking 2 compatibility bound (ProperFlanking20 1.0.0.0,
  mvid ...)`) or its refusal warning, in every build;
- `ranged roll: shooter=...; target=...; weapon=...; doNotProvoke=yes|no; nativeQueuedShooter=yes|no` for a pair member's
  ranged roll;
- `provocation walk: provoker=...; threatenProvoker=[...]; partner=...; threatenPartner=[...]; addedByMountedRepair=n` when
  native asks for a queued pair member's attacks of opportunity (empty lists are written `[]`);
- `request #n: attacker=...; target=...; reactionsBefore=a/b; canActInCombat=...; threatHand=...; targetRemembersAttacker=...;
  properFlankingCover=<mask>|not-asked; partnerCoverRemoved=[<partner>: <its mask>]; answer=accepted|refused;
  refusedBy=-|proper-flanking-cover|mounted-combat-guard|native-eligibility-or-another-patch; reactionsAfter=c (spent)` for each
  request by or against a pair member (simulated previews are followed silently);
- `attack of opportunity resolved: attacker=...; target=...; weapon=...; hit=yes|no` (a postfix on native's `RuleAttackWithWeapon.OnTrigger`; the trace has no EventBus subscription, so the reviewed subscriber inventory is unchanged);
- `cover (armour class or other check): ... partnerCoverRemoved=[...]; properFlankingCover=...` when a partner was removed from
  an answer outside a request.

Units are written `Name#first-8-of-id[rider|mount]`, with `frame=` and `mode=turn-based|real-time`. Everything is observed where
native or Proper Flanking already runs it; nothing is asked twice, nothing is written back. Every observer catches its own
failures. With the trace off, none of these patches or subscriptions exists (checked below).

## Validation

| Check | Result |
| --- | --- |
| `scripts/Test-ProperFlankingCoverCompatibility.ps1` (new; installed Proper Flanking 2, installed Harmony12, built DLL) | `PASS=109 FAIL=0`, 0.07 min |
| `bin\Tests\Release\KingmakerMountedCombat.Tests.exe` (4 new `cover partner` tests) | `TOTAL PASS=1614 FAIL=0` |

What the new check does: (1) pins, by IL, the installed facts above, who calls the two methods (hasCoverFrom: the reaction and
armour-class prefixes; providesCoverToFrom: hasCoverFrom and Coordinated Shot) and that the decision reads no turn-based state;
(2) binds through the product's own code and shows the real method is its original IL plus exactly the four inserted
instructions, nothing else patched, removal restoring it; (3) RUNS Proper Flanking's real `hasCoverFrom`, reaction prefix and
armour-class prefix with the rewrite unbound and then bound, under the same scripted conditions: 22 provider combinations
(partner alone with High, full or Low; genuine cover alone; partner and genuine cover in either order; several genuine providers;
a provider Proper Flanking itself exempts; the one-provider exemption three ways; against and by rider and mount; a pair between
unrelated units; another pair's member; two pairs; a riderless horse; the surviving adjacent wolf), the reaction prefix on 19 of
them and the armour-class prefix on 6; then a dismount and remount, a later owner's patch, and removal; (4) the trace on: the same
answers, its lines, its request attribution (accepted, refused by cover, refused by Mounted Combat's guard, refused by native),
no line for a preview or for units outside a pair, installation on the real native methods at the intended priorities, the
400-line limit; (5) child processes: Proper Flanking absent, loaded after Mounted Combat (bound at the next poll), unloaded and
bound again, an incompatible call site, incompatible parameters, two assemblies of that name.

Limits, stated plainly:

- **No game was run.** The calls those methods make into the game (positions, views, `GetTargetsAround`, the one-provider part,
  `providesCoverToFrom`, the first weapon, the rule's reason, `AddBonus`, Cover's static bonus values) are redirected to
  doubles (`tests/Fixtures/ProperFlankingCoverDoubles.cs`). Rows are provider combinations with scripted contributions, not
  measured geometry; the geometry argument above is from the code and the seat calibration.
- The pair reading is scripted in the check; production's `SameActivePair` is read by inspection.
- The native provocation chain around the request (who is asked, perimeter and pressed holders, Point-Blank Master, spent and
  duplicate reactions, turn-based and real-time) is 0.2.19's, unchanged here, and stays covered by
  `Test-MountedAlpha2AttackPathHarness.ps1` and `Test-MountedRangedProvocationNativeContract.ps1` (run in the gates below).
- Whether the owner's game copy runs exactly this Proper Flanking build is known from its version string only.

Gates, review and package identities: see "Review and delivery" below.

## Owner playtest (diagnostic candidate, Proper Flanking 2 enabled)

1. Install the diagnostic ZIP over 0.2.19 on a copy of your save; keep Proper Flanking 2 enabled.
2. After the game loads, `Player.log`/`output_log` should contain `Proper Flanking 2 compatibility bound (ProperFlanking20 ...)`
   and `Mounted reaction trace: on`.
3. Wolf Lair, turn-based, mounted Royon: let a wolf stand next to the pair (pressed, and at the Horse's edge if you can), wait
   until it has acted once this combat, then shoot a different wolf. Expected: the adjacent wolf attacks Royon; the log shows
   `ranged roll ... nativeQueuedShooter=yes`, `provocation walk ... threatenProvoker=[wolf...]` (or the wolf under
   `addedByMountedRepair`), and `request #n: attacker=<wolf>; target=Royon...[rider]; ... properFlankingCover=None;
   partnerCoverRemoved=[Horse...[mount] ...: High...]; answer=accepted; ... (spent)`, then `attack of opportunity resolved`.
4. Repeat once in real time if convenient. Also watch for the Horse and Royon making attacks of opportunity of their own (new).
5. If a wolf still does not react, the request line says why (`refusedBy=` and the readings before it). Send the log.

## Review and delivery

Recorded after the reviews and gates (see the PR and CURRENT.md).
