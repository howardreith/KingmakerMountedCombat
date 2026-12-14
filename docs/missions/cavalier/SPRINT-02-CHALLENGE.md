# Cavalier Sprint 02: Challenge and mounted attack identity (02A `challenge` first)

## Launch (2026-12-14, owner authorization)

- Sprint 01 closed: #90, #91 and #92 merged in dependency order with merge commits (ancestry kept); integrated main
  `32c9b20fb45fea21b8b06b2ca190869d1bd55236` (version 0.2.22), verified in a clean checkout (combined Fast 13/0) and equal to the
  reviewed rehearsal apart from the final record fixes. The class stays hidden.
- Contract: the charter's Sprint 02 text (02A then 02B; C02A-1 to C02A-3, C02B). Enrollment check (2026-12-14, after Pro's review):
  the installed controller is `C:\Dev\agent-review` (`agent_review.py`, installed 2026-12-10; its review route is Codex, which is
  off by the owner's decision); no KingmakerMountedCombat project profile exists in `~/.agent-review/projects` (only Flight, Waking
  Rune, Dice Roller and Last Azlanti); `agent_review.py list` shows 11 enrollments, none for this repository or the Cavalier; no
  foreground sprint `kmc-cav-02-challenge` or `kmc-cav-01-foundation` exists (`sprint-status` refuses: no file under
  `C:\ProgramData\agent-review\foreground-sprints`); no `sprints/02-challenge/contracts.json` was found in the checked kit locations
  (`C:\Dev\missions`, `C:\Dev\development-process`, the repository). So Sprint 02 is **unenrolled** and proceeds under the owner's
  named fallback: the charter's C02A/C02B contracts with persistent manual launch, child, review, time and evidence records (this
  file, CURRENT.md, PR #96). The repository's validation-budget scripts (`scripts/WorkflowBudget.ps1`) are not a sprint controller;
  they only meter the validation minutes. Planned sprint id `kmc-cav-02-challenge`.
- Allowance: 12 elapsed development hours from 05:10 UTC on 14 December (to 17:10 UTC) and 90 validation minutes on the separate
  ledger `cavalier-sprint02-20261214` (created at the policy default of 90 minutes by its first tier run). Prior Sprint 02 seconds: none
  (the read-only Sprint 02 event map was Sprint 01 idle time, charged to nothing). Sprint 01's ledger closed at 177.68 of 240 and does
  not fund Sprint 02.
- Branch `codex/kmc-cav-02-challenge` from the integrated main; draft PR to main. 02B (`codex/kmc-cav-02-strike`) starts only from
  02A's reviewed source. Review: Pro primary; independent read-only Claude reviews for coherent changes; Codex review off.

## Native path trace (first slice)

- The engine owns the swift action and the daily use. KMC already builds the matching native shape for the Divine Mount's Celestial
  Smite (`HorseCompanionBlueprintService.DivineMount.cs`): a `BlueprintAbility` with `UnitCommand.CommandType.Swift`, an owned
  `BlueprintAbilityResource`, and a target buff. Challenge follows that shape: the ability spends the swift action and one resource
  use through the engine; refusals happen before activation and spend nothing.
- Swift-command accounting for mounted pairs is in `MountedCombatController.cs` (FreeOrSwift handling); the mark lifetime, attack,
  damage, AC and threat events are listed in the lab note `analysis-cache/cavalier-sprint01-20261212/sprint02-event-map.md`.

## Slice 1: the pure rules (`src/KingmakerMountedCombat/Domain/CavalierChallengeRules.cs`)

- C02A-1: daily uses 1 + floor((L - 1) / 3) for levels 1 to 20 (7 at L19 and L20); every refusal (no use, no swift action, the caster
  itself, a friendly, hidden or unconscious target, a second target while a mark is active) named so it costs nothing.
- C02A-2: +L damage only for the caster's own melee (including an eligible melee attack of opportunity) against its own mark; never
  ranged, area, pet or another attacker; the caster's -2 AC against everyone except its mark while the mark is active.
- C02A-3: Demanding Challenge from level 12 (never 11); the target's -2 AC against an attacker while another source threatens it; an
  attacker is exempt only from its own effect; any number of sources capped at one penalty.
- Focused gate `scripts/Test-CavalierChallenge.ps1` compiles this exact file and checks every table row and refusal: 39/0. Offline
  only; no native behavior is claimed.

## Post-integration harness correction (Pro review, P2) and records

- The diagnostic control contract of the isolated-create scenarios now compares the control's full feature identities (guid, rank,
  source, name) as a multiset and admits only exactly one added instance of `3ade320ab096401b9da60c6279701458|1||
  KMG_ExpandedSummoning_AlignmentMode_Feature` where none was present (shared `CavalierControlContract`; the same rules in the result
  reader); component tests through the real contract and reader cases (wrong guid, rank, source, duplicate, missing identities, an
  accompanying change). Commit `8a974039`; its new validation is charged to this sprint's ledger, nothing transferred from Sprint 01.
- Offline audit of the retained observations against it (`docs/missions/cavalier/control-identity-audit-20261214.json`): create
  `ac9ecd65` and Paw `328b0a64` unchanged; Paladin attempt 1 (`ac422b9b`) and closeout exactly one added explained identity, nothing
  removed or changed; original verdicts kept (attempt 1 FAIL). Limitation: in the Paladin case the last observation is at the finish,
  just after its control-after capture. No new game run was needed. The retained control objects carry no identities, so the current
  reader would refuse those receipts if re-read (by design: missing identities are never a match); their original verdicts stand
  with this audit attached.
- Review of `8a974039` (CHANGES REQUIRED): an extra copy beside a same-blueprint instance of another rank or guid was admitted; the
  reader compared culture-sensitively; identities, names and count were not required to agree. Corrected: no prior instance of the
  explained blueprint by guid or name, exactly one after; every reader comparison ordinal; each side's identities, names (as a
  multiset) and count must agree, and the identity list must be an array of four-part strings. New component and reader cases.
- CURRENT.md: the two leftover diff3 ancestor markers removed and a current Cavalier status added; the pure-test captions now state
  refusal selection and penalty calculation only (no budget, threat or source identity is observed by those 39 checks).

## Slice 2: the Challenge service core (`src/KingmakerMountedCombat/Domain/CavalierChallengeLedger.cs`, `b972d7d0`)

- Marks keyed to the individual caster (one active target per caster); several casters on one target independently; a replacement or
  duplicate refused with the original mark unchanged; closing removes only that caster's state; close by target (unconsciousness,
  death, invalidation: each caster's mark reported separately) and at combat end; a narrow `Closed(caster, target, reason)` hook for
  later orders' close reasons and kill attribution.
- Damage and caster AC through the ledger (the caster's own melee on its own mark; -2 AC against everyone but its mark).
- Demanding Challenge from an explicit source set: the casters marking the target, level at least 12, actually threatening it (level
  and threat supplied by the adapter), excluding the attacker (exempt only from its own effect), capped at one penalty. The gate
  distinguishes: A threatens and B not (A exempt; B, A's pet and a third attacker penalized); both threaten (each penalized by the
  other; a third attacker -2 only); a source leaving threat (its contribution ends, the other's stays); level 11 none, level 12 yes.
- Focused gate 55/0 (the rules and this core compiled from the exact files; identities, levels and threat are supplied inputs, not
  game observations).

- Review of `b972d7d0`: CHANGES REQUIRED (close loops unsafe with re-entrant or throwing handlers; pre-cast check mixed with recording;
  no rehydration; no kill-attribution seam; a misleading refusal for missing identities; tests too weak). Corrected in `82f69909`:
  `Evaluate` (pre-cast, records nothing), `Commit` (after the engine's spend), `Restore` (from the persistent native mark, no spend),
  remove-then-raise with exception-safe handlers, `ReportDeath(target, killer)` read before closing, `InvalidIdentity`, documented
  attacker and threat conventions; gate 61/0; recheck ACCEPT. Carried to the adapters: report swallowed handler faults
  structurally; decide whether a kill on an unconscious former mark is attributed (a hit that drops the target closes its marks
  first); a `Commit` refusal after the engine's spend is logged as an anomaly and never refunded.

- Freeze `82f69909`: clean combined Fast with the affected Cavalier gates (challenge, chassis, bond, isolated create, profile
  protection) `TIER FAST PASS=8 FAIL=0` (1.8 min). Ledger `cavalier-sprint02-20261214`: 3.02 of 90 minutes (two entries).

## Slice 3: the native Challenge adapters (`6ca52a8c`, review fixes `ad04f4f1`, recheck ACCEPT)

Engine contracts traced read-only in the installed 2.1.7b assembly and confirmed by the independent review:
- Resource: `BlueprintAbilityResource.GetMaxAmount`'s `IncreasedByLevelStartPlusDivStep` branch over `ClassDiv` = the Cavalier class
  alone (`OtherClassesModifier` 0, so only Cavalier levels count: multiclass-correct), `BaseValue` 1, `StartingLevel` 4,
  `StartingIncrease` 1, `LevelStep` 3, `PerStepIncrease` 1, unclamped: 1 + floor((L - 1) / 3), 7 at 19. `AddAbilityResources`
  (RestoreAmount) on the level 1 feature; a load turns facts on without activating them, so a load never refills a use.
- Ability: swift (`UnitCommand.CommandType.Swift`), extraordinary, enemies only, `AbilityResourceLogic` spending exactly one use (no
  custom or increasing cost). `UnitUseAbility.OnAction` checks `CanTarget` before the single `Spend`, so a target the
  `IAbilityTargetChecker` refuses (not hostile, not conscious, the caster, or while the caster's own mark is live) spends nothing;
  delivery runs after the spend and either starts the mark or reports an anomaly ("its cost stands": never a refund).
- Mark: a `BlueprintBuff` with `Stacking = Stack` carrying the caster's context (one per source). Its component mirrors it into the
  ledger and ends the mark's state at once on the target's unconsciousness or death, at party combat end and on load (the buff
  leaves by the native deferred removal, as `RemoveBuffIfPartyNotInCombat`). Saving is refused in combat, so no mark crosses a load.
- Effects (on the caster's feature): `RuleAttackWithWeapon` + temporary `AdditionalDamage` (as Celestial Smite) of the Cavalier
  level on the caster's own melee attacks (attacks of opportunity included; a pet or mount is its own initiator) against its live
  mark; `ITargetRulebookHandler<RuleCalculateAC>` + native `AddBonus(-2)` against every attacker but the mark.
- Lifetime: the caster losing Challenge (respec, removal; not a feature reapply) ends only its own mark. The ledger mirror empties
  with each game session (each load replaces the Player state) and at the mod's teardown.
- Binding: the four reserved Challenge identities are now active; the level 1 Challenge row binds the feature, later rows are
  resource increases (never a second binding); graph self-validation (`ChallengeShape`) pins the shape.
- Offline results at `ad04f4f1`: focused gate 64/0, chassis probe 150/0 (the built blueprints, the formula read back from the built
  resource at every level, shape refusals), bond 120/0, components 1666/0, isolated create 241/0 (incl. the reader's Challenge
  observation fixtures). Structure only: no swift spend, damage, AC or lifetime has been observed in the game.
- Not wired natively yet: kill attribution (`ReportDeath` is a seam only), Demanding Challenge (level 12; the core derivation is
  tested), order modifiers. Not traced: where the swift cooldown is consumed (shared with Celestial Smite). A cast that fails after
  acting spends its use natively.
- Native evidence path: the isolated create run (Cavalier 1) now records the Challenge grant as the game reports it (feature once,
  ability once, the resource's native maximum and amount, no mark), checked strictly by the game-result reader. The swift-action,
  damage and AC cases need a combat fixture this machine does not have (no KMC combat fixture on DATA).

## Next

The first combat slice needs a disposable combat fixture (owner input): a legal L5 mark spending exactly one swift action and one use,
a replacement that changes nothing, +5 on the mark versus nothing on a bystander, -2 AC against a bystander and none against the mark,
and closing one caster's mark only. Then Demanding Challenge (cases A/B), two casters, lifetime, rest/respec and reload.
