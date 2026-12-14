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

## Next

The native ability, resource, mark buff (caster-keyed, cleared on unconsciousness, death, combat end and invalidation), the
damage and AC hooks at the incoming events, then the first isolated native slice: a legal L5 mark, an invalid replacement that
spends nothing, and the marked-versus-bystander damage and AC checks.
