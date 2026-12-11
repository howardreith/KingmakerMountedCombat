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
`Cover.providesCoverToFrom(UnitEntityData, UnitEntityData, UnitEntityData, AttackType)` returning the installed flags exactly
(None 0, Low 1, Left 2, Right 4, Center 8, High 16, Full 14, NoCover 17), `hasCoverFrom` called by exactly the reaction and
armour-class prefixes (an IL walk of the whole assembly; a build where Coordinated Shot or anything else also called it would be
refused), and exactly the call site above. Anything else is left untouched (a partial rewrite is never applied), one warning is
logged, and Mounted Combat goes on. A second `ProperFlanking20` loaded later makes the binding ambiguous and removes it. The
binding line says whether the assembly is the qualified build (MVID `980f03cb...`) or another with the same contract. The
rewrite has its own Harmony owner (`KingmakerMountedCombat.ProperFlankingCover`), started after every core patch; it is removed
first when Mounted Combat unloads, and a removal Harmony refuses is thrown before anything else is released (so the unload is
not reported done, and a later attempt retries). A failure while starting cannot stop Mounted Combat from loading. `Bound`
follows every rebuild Harmony makes of the method: another owner's earlier transpiler that hides the site is reported as a loss,
and its removal restores the binding (a later transpiler that removed the four inserted instructions would not be seen).
Nothing is stored in a save; no fact, buff or setting is added. Disabling Mounted Combat dismounts every pair, so the filter
then returns Proper Flanking's own values.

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
5. Not changed, by request: Proper Flanking's Coordinated Shot asks `providesCoverToFrom` directly and reads the answer with
   `isNone`, so the Horse blocks Royon's Coordinated Shot bonus through it only when its line tests hit (High alone reads as
   clear there). Genuine cover by other units still refuses reactions and adds armour class exactly as Proper Flanking decides.
6. Native exemptions remain: in turn-based round one, an enemy that has not yet acted cannot react
   (`CanActInCombat`/initiative), Point-Blank Master shots do not provoke, a spent reaction is spent.

## Diagnostic candidate (trace on)

`BuildIdentity.RangedProvocationTrace` is `true` on this branch: a diagnostic candidate. A release sets it `false` (as at
0.2.19, `c473f277`); `scripts/QualificationPackaging.ps1` refuses a release-named package while it is on. With it on, besides
0.2.19's ranged provocation lines, `Integration/MountedReactionTrace.cs` writes at most 400 lines a session (at most 120 of
them cover lines outside a request), each starting `Mounted reaction trace:` and each about a member of a mounted pair:

- `on (...)` once at start; Proper Flanking's binding line (`Proper Flanking 2 compatibility bound (ProperFlanking20 1.0.0.0,
  mvid ...)`) or its refusal warning, in every build;
- `ranged roll: shooter=...; target=...; weapon=...; doNotProvoke=yes|no; nativeQueuedShooter=yes|no|unknown` for a pair
  member's ranged roll (each roll tracked separately: `yes` whenever native's queueing was seen; `unknown` when the roll site is not
  bound or too many rolls are open);
- `provocation walk: provoker=...; threatenProvoker=[...]; partner=...; threatenPartner=[...]; addedByMountedRepair=n` when
  native asks for a queued pair member's attacks of opportunity (empty lists are written `[]`);
- `request #n: attacker=...; target=...; reactionsBefore=a/b; canActInCombat=...; targetRemembersAttacker=...;
  properFlankingCover=<mask>|not-asked|not-observed; partnerCoverRemoved=[<partner>: <its mask>]; properFlankingDecision=allowed|refused|not-observed;
  answer=accepted|refused; refusedBy=-|proper-flanking-cover|mounted-combat-guard|native-eligibility-or-another-patch;
  reactionsAfter=c (spent)` for each request by or against a pair member. The cover answer and the decision are the ones
  Proper Flanking's own reaction prefix produced for that request: the binding observes that prefix (its UnitCombatState by
  position, its return value) and ties to it only the `hasCoverFrom` call made inside it; an armour-class question asked in
  between is not taken for it, and neither is a preview's (a simulated request has a silent scope of its own and writes
  nothing). `allowed` means Proper Flanking's prefix let the request go on; Mounted Combat's guard or native can still refuse
  it, which `refusedBy` says. Anything left open by a call that threw ends with its frame, and everything open is let go once
  the session's lines are written;
- `attack of opportunity resolved: attacker=...; target=...; weapon=...; hit=yes|no|no-roll` (a prefix and postfix on native's
  `RuleAttackWithWeapon.OnTrigger`: units and roles read before the attack runs, `no-roll` when no attack roll was made; the
  trace has no EventBus subscription, so the reviewed subscriber inventory is unchanged);
- `cover (armour class or other check): ... partnerCoverRemoved=[...]; properFlankingCover=...` when a partner was removed from
  an answer outside a request.

Units are written `Name#first-8-of-id[rider|mount]`, with `frame=` and `mode=turn-based|real-time`. Everything is observed where
native or Proper Flanking already runs it; nothing is asked twice, nothing is written back. Every observer catches its own
failures, and collecting stops once the session's lines are written. With the trace off, none of these patches exists
(checked below). The binding line and incompatibility warnings are written in every build (one line at start, as Mounted
Combat's other startup lines).

## Validation

| Check | Result |
| --- | --- |
| `scripts/Test-ProperFlankingCoverCompatibility.ps1` (new; installed Proper Flanking 2, installed Harmony12, built DLL) | `PASS=120 FAIL=0` (after Codex round 2) |
| `bin\Tests\Release\KingmakerMountedCombat.Tests.exe` (4 new `cover partner` tests) | `TOTAL PASS=1614 FAIL=0` |

What the new check does: (1) pins, by IL, the installed facts above, who calls the two methods (hasCoverFrom: the reaction and
armour-class prefixes; providesCoverToFrom: hasCoverFrom and Coordinated Shot) and that the decision reads no turn-based state;
(2) binds through the product's own code and shows the real method is its original IL plus exactly the four inserted
instructions (every other instruction, operand, branch destination, label and exception block compared), nothing else
patched, removal restoring it; (3) RUNS Proper Flanking's real `hasCoverFrom`, reaction prefix and
armour-class prefix with the rewrite unbound and then bound, under the same scripted conditions: 23 provider combinations
(partner alone with High, full or Low; genuine cover alone; partner and genuine cover in either order; several genuine providers;
a provider Proper Flanking itself exempts; the one-provider exemption three ways; against and by rider and mount; a pair between
unrelated units; another pair's member; two pairs; a riderless horse; genuine full cover returning before the Horse is asked; the
surviving adjacent wolf), the reaction prefix on 20 of them and the armour-class prefix on 6; then a dismount and remount, a
later owner's patch, another owner's site-hiding transpiler and its removal, and removal; (4) the trace on: the same answers,
a line exactly when Proper Flanking actually asked a partner, its request lines around Proper Flanking's REAL reaction prefix
(accepted, refused by cover, refused by Mounted Combat's guard, refused by native, an armour-class answer asked in between), no
line for a preview or for units outside a pair, installation on the real native methods at the intended priorities, the
400-line limit; (5) child processes: Proper Flanking absent, loaded after Mounted Combat (bound at the next poll), unloaded and
bound again, four incompatible builds (no call site, other parameters, a third caller of `hasCoverFrom`, other flag values),
two copies before the start and a second copy after the binding.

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
2. After the game loads, `Player.log`/`output_log` should contain `Proper Flanking 2 compatibility bound (ProperFlanking20 1.0.0.0,`
   `mvid 980f03cb-a29f-4ed1-9903-086f5ab23328, the qualified build)`
   and `Mounted reaction trace: on`.
3. Wolf Lair, turn-based, mounted Royon: let a wolf stand next to the pair (pressed, and at the Horse's edge if you can), wait
   until it has acted once this combat, then shoot a different wolf. Expected: the adjacent wolf attacks Royon; the log shows
   `ranged roll ... nativeQueuedShooter=yes`, `provocation walk ... threatenProvoker=[wolf...]` (or the wolf under
   `addedByMountedRepair`), and `request #n: attacker=<wolf>; target=Royon...[rider]; ... properFlankingCover=None;
   partnerCoverRemoved=[Horse...[mount] ...: High...]; properFlankingDecision=allowed; answer=accepted; ... (spent)`, then`r
   `attack of opportunity resolved: ... hit=yes|no`.
4. Repeat once in real time if convenient. Also watch for the Horse and Royon making attacks of opportunity of their own (new).
5. At the Horse's edge (a wolf that threatens the Horse only) the walk line should show `threatenProvoker=[]`, the wolf under
   `threatenPartner` and `addedByMountedRepair=1`. If another creature stands between, a remaining `High` alone still refuses the
   reaction (Proper Flanking's own rule) and adds no armour class.
6. If a wolf still does not react, the request line says why (`refusedBy=`, `properFlankingDecision=` and the readings before
   it). Send the log.

## Review and delivery

Self-review, then the Fast gate (`Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1`). The first gate, on
`be23252e`, failed twice: the replay subscriber contract refused the trace's new EventBus subscriber type, and the attack-path
harness did not compile (the spliced helpers reach `PatchBridge.ReactionTrace`). `a067d58c` replaced the subscription by a
postfix and gave the harness a recording trace facade, but its line-ending step wrote three files empty (a relative path); `92556ddc`
restored them. Fast on `92556ddc`: `TIER FAST PASS=4 FAIL=0` (3.59 min; harness 1309/0 with the trace branch active, the
provocation contract 93/0, this check 109/0, subscriber contract 29/0). Lab log `analysis-cache/mounted-ranged-aoo-wolf-lair-20261211/fast-92556ddc.log`.

Codex round 1 (`codex exec`, read-only snapshot of `92556ddc`, 16.4 min): CHANGES REQUIRED, 11 findings.

| Finding | Disposition |
| --- | --- |
| F1 an unload could report success with optional patches left | **Fixed.** Removed first in `MountedPatchController.Dispose`; a refused removal throws before anything else is released and keeps the instance for a retry (both classes unpatch before marking themselves disposed). |
| F2 a second `ProperFlanking20` loaded after the binding escaped the ambiguity guard | **Fixed.** Every such load is noted; the next poll removes the binding as ambiguous (child check). |
| F3 the binding verdict could disagree with a rebuild | **Fixed** for an earlier transpiler that hides the site and for its removal (`Bound` follows each rebuild; check), and for a failing success log. A later transpiler that removes the inserted instructions is recorded as not detected (no such mod is installed). |
| F4 the trace could take an armour-class answer for the request's | **Fixed.** The binding observes Proper Flanking's own reaction prefix; only the `hasCoverFrom` call inside it is the request's, and the line carries that prefix's decision; anything left open ends with its frame. The check now runs the real prefix. |
| F5 binding admitted builds with other flag values or other callers | **Fixed.** Exact flag values and exact callers of `hasCoverFrom` (IL walk) are required; the qualified MVID is reported. Four incompatible fakes are refused in the check. |
| F6 disable leaves the optional patches installed | **Not changed.** A successful disable dismounts every pair, so the filter returns Proper Flanking's own values; the trace exists only in diagnostic builds. A disabled Proper Flanking is not loaded by Unity Mod Manager and cannot be toggled at run time. |
| F7 the trace repeats gameplay queries | **Partly fixed.** It stops collecting once its lines are written and no longer reads the threat hand. It still reads the partner's `EngagedBy` through the game's getter for the walk line (a read, needed for the owner's question). |
| F8 a nested queued roll could be logged as not provoking | **Fixed.** Queued rolls are tracked per roll; `unknown` when the roll site is not bound. |
| F9 a resolved attack could vanish or be invented | **Fixed.** Units and roles are read in a prefix before the attack runs; `no-roll` when no attack roll was made. |
| F10 the trace-line expectation ignored early returns; the IL comparison dropped branches | **Fixed.** Expectations come from what Proper Flanking asked (new row: genuine full cover first); the IL comparison includes branch destinations, labels and exception blocks. |
| F11 the binding line is written in a release | **Not changed.** One line at start, like Mounted Combat's other startup lines; the per-request diagnostics are diagnostic-build only. |

Fast on `c5e7b688` (round-1 corrections): `TIER FAST PASS=4 FAIL=0` (5.66 min; this check 118/0, harness 1309/0, subscriber
contract 29/0). Lab log `fast-c5e7b688.log`.

Codex round 2 (read-only snapshot of `c5e7b688`, 17.7 min): CHANGES REQUIRED, 10 findings, mostly in the diagnostic trace.

| Finding | Disposition |
| --- | --- |
| F1 a failed rollback (late ambiguity, failed start) dropped the handle, so a later unload could report success | **Fixed.** A refused removal keeps the handle (the rewrite is made inert), and the controller keeps an instance whose removal failed, so the unload retries and refuses until it succeeds. Not exercised (Harmony's removal cannot be made to fail here). |
| F2 a nested preview could lend its answer to the enclosing real request | **Fixed.** A preview has a silent scope of its own; the answer and decision go to the innermost scope (check). |
| F3 an attack delivered after the pair ended has no resolved line | **Not changed.** The request line already records the accepted request and the spent reaction; the resolved line is about pair members at attack time. |
| F4 an incomplete caller scan could pass | **Fixed.** A type that does not load, an unreadable body or an unknown instruction refuses the binding. |
| F5 the walk line reads the Horse's `EngagedBy` again (Call of the Wild's getter) | **Not changed.** A read-only getter, once per walk of a pair member, in diagnostic builds only. |
| F6 a full line budget kept open observations (rules, units) | **Fixed.** Everything open is let go when the last line is written. |
| F7 `native-asked` overstated the decision; a missing observer read as `not-asked` | **Fixed.** `allowed`; `not-observed` for both when the decision was not seen (checks, including guard after allowed). |
| F8 the roll line used the joint seam status, and overflow read as `no` | **Fixed.** A seen queueing is `yes`; the roll site's own status decides `no` or `unknown`; overflow is `unknown`. |
| F9 the ranged reaction row ran as melee | **Fixed.** The row's attack type reaches hasCoverFrom and is checked. |
| F10 `AnyBound` stayed true while the site was hidden | **Fixed.** It follows the effective binding (checked while hidden). |

Fast on `223f755d` (round-2 corrections): `TIER FAST PASS=4 FAIL=0` (4.11 min; this check 120/0, harness 1309/0, subscriber
contract 29/0). Lab log `fast-223f755d.log`.

Codex round 3 (read-only snapshot of `223f755d`, 14.7 min, verification): **VERDICT: ACCEPT**, no new findings. Its playtest
advice is folded into the playtest steps above.

### Frozen candidate and diagnostic package

- Reviewed and frozen product commit: **`223f755d54321e7bac09b05381fdf775aa3f7610`** (later commits are records only).
- `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MmrAttackOrdersFocused.ps1` on `223f755d`:
  `TIER CANDIDATE PASS=8 FAIL=0` (6.74 min; assembly checks 844/0, the focused suite's 16 children including this check
  120/0). The Flight lab's private game copy was closed for it by agreement and the lane returned afterwards. Lab log
  `candidate-223f755d.log`.
- `scripts/Package.ps1 -ArtifactQualifier pf2-cover-wolf-lair` (Windows PowerShell 5.1, local alias branch
  `codex/mounted-combat-wolf-lair-native` at `223f755d`, 0.71 min): `PASS diagnostic package`, validator 12/0.
  - ZIP `C:\Dev\KingmakerMountedCombatLab\artifacts\KingmakerMountedCombat-0.2.19-pf2-cover-wolf-lair-diagnostic.zip`,
    SHA-256 `5a629a879544c5fcbf6220e30360158256b17e1b7a45edebcf4be3f6e51fd1b4` (4,449,779 bytes; members
    `KingmakerMountedCombat/Info.json` and `KingmakerMountedCombat/KingmakerMountedCombat.dll`).
  - DLL SHA-256 `97257f45cb8cf4ce0e9dbe2a1227f09c375f9662a597f5222148cfe08f6f1aca`, MVID `4c193a3f-8808-4492-acee-f0b86ab72296`:
    byte for byte the DLL the Candidate tier tested. Version label 0.2.19 (not incremented); trace on.
- Not done, by the mission's terms: no game launch, no installation, no merge, release, tag or version change.
