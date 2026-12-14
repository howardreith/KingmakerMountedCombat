# Cavalier Sprint 02: Challenge and mounted attack identity (02A `challenge` first)

## Launch (2026-12-14, owner authorization)

- Sprint 01 closed: #90, #91 and #92 merged in dependency order with merge commits (ancestry kept); integrated main
  `32c9b20fb45fea21b8b06b2ca190869d1bd55236` (version 0.2.22), verified in a clean checkout (combined Fast 13/0) and equal to the
  reviewed rehearsal apart from the final record fixes. The class stays hidden.
- Contract: the charter's Sprint 02 text (02A then 02B; C02A-1 to C02A-3, C02B). As in Sprint 01, no sprint kit
  (`sprints/02-challenge/contracts.json`) or installed controller exists for the Cavalier program; nothing is enrolled in a
  controller. Planned sprint id `kmc-cav-02-challenge`.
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

## Next

The native ability, resource, mark buff (caster-keyed, cleared on unconsciousness, death, combat end and invalidation), the
damage and AC hooks at the incoming events, then the first isolated native slice: a legal L5 mark, an invalid replacement that
spends nothing, and the marked-versus-bystander damage and AC checks.
