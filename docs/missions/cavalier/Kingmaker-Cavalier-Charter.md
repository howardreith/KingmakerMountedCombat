# Cavalier for Pathfinder: Kingmaker

**Implementation charter   /   Kingmaker Mounted Combat   /   12 December 2026   /   Revision 1**

**Decision** — Deliver one playable level 1–20 Cavalier, one archetype (Gendarme) and six orders (Sword, Lion, Cockatrice, Shroud, Flame and Paw). **Order of the Paw occupies the order slot.** A halfling Gendarme on a Riding Dog must be a first-class, tested build. Every order works on both paths. A character gets exactly one order.

**Outcome** — A player can start a new game or recruit a mercenary, choose a legal mount at level 1, level through 20, participate in both combat modes, save, reload and retrain without breaking another character, a mount or an existing campaign. A player who never takes Cavalier keeps today's mounted behavior.

This is a plan for eight foreground sprints and nineteen reviewable draft PRs. It grants no hours, starts no enrollment, and authorizes no publication or changes to a game installation. Each sprint has its own owner launch. Each child has a complete outcome, acceptance IDs and a focused gate. The last sprint produces a qualification decision for the owner. Release is a separate decision.

## How to use the charter

- **Owner** — Read the scope, eight exits and adaptation decisions first. All mechanical choices beyond the selected roster are recommended Kingmaker defaults. They become the working specification when captured for a sprint. Amend them before capture if needed.
- **Foreground Claude or Codex** — Use the matching folder in the companion kit. Read the parent, your child and the runbook. Use the current repository and installed controller. Treat the other children as context. Report a material incompatibility with a reproducible case and the smallest viable alternative.
- **Independent reviewer** — Evaluate the enrolled child against its assigned IDs and real regressions on its diff. The parent explains intent. Future features, broad release work and unselected tabletop variants are outside that review. Cite observed failures or a concrete path to one.
- **Planning** — Each row is an integration boundary. The number of PRs reflects how much code needs separate review. Elapsed time will depend on the findings and lab availability. Charge, save ownership, rerolls and chained marks carry the most uncertainty. Use observed completion and review times to size subsequent allowances.

## Sprint map

| Sprint | Child PRs in review order | Exit |
|---|---|---|
| **01** Class, order selection and mount bond | `chassis` → `bond` | A private level-up fixture creates one Cavalier, one legal order and one correctly scaled companion. Existing characters remain unchanged. |
| **02** Challenge and mounted attack identity | `challenge` → `strike` | A level 3 rider marks a target and charges once. Level 12 threat changes affect the correct attackers. The same events are usable by all orders. |
| **03** Tactician and Banner | `tactician` → `banner` | The base path shares an earned feat and projects the correct aura. Temporary grants coexist with permanent feats and other sources. |
| **04** Mighty Charge, Supreme Charge and Gendarme | `mighty` → `supreme` → `gendarme` | Both class paths level through 20 with exclusive capstones. A reproducible damage breakdown explains each contributing term. |
| **05** Sword, Lion and Cockatrice | `sword` → `lion` → `cockatrice` | The first three orders each change play from level 1 through 15 on either path, with no shared-source leaks. |
| **06** Shroud and Paw | `shroud` → `paw` | Undead defenses and dog-specific abilities work for both classes. Save rerolls, attack reactions and pet maneuvers stay with the correct actor. |
| **07** Flame and chained Challenge | `glorious` → `blaze` | The player can extend a personal victory into a new mark without an extra daily use, a second action budget or a stale penalty. |
| **08** Public integration and qualification | `publish` → `scenarios` → `verdict` | The complete roster is visible in the candidate. The owner receives a source-bound verdict, outstanding risks and a playable acceptance script. |

## Product boundary and design decisions

Ship inside the existing standalone KingmakerMountedCombat.dll. Keep the live paired movement model, supported rider profiles, Horse and Riding Dog, equipment, recovery, skill system and rule events. The Gunslinger mod is a design reference only. No product dependency on it, Buff Planner, Call of the Wild (CotW), Proper Flanking 2 (PF2), Wrath or any new library. Inspect the installed 2.1.7b assemblies before relying on a game type, event order or serialization path.

**Deliberately deferred** — Other archetypes or orders, alternate pet species, new rigs, lances, barding, the full mounted feat tree, training minigames, tabletop-only skill subsystems, enforced order edicts, dialogue and campaign scripting. Do not add a Paw archetype, an orderless Gendarme, an extra class or a hidden seventh order. Edicts may appear as original flavor text without conduct tracking.

### Kingmaker defaults to freeze

These are design choices for this mod. Where printed rules, Wrath and this charter differ, use the charter. Record any owner-approved change against affected IDs before capture. During a frozen sprint, preserve the original record and escalate a genuine scope conflict through the controller. Routine API and implementation choices remain with the developer.

| Decision | Rule for this release | Reason |
|---|---|---|
| Base progression | Full class with the simplified sharing and passive Banner described below. Use Cavalier class level for scaling. | Fits Kingmaker's party and action UI. |
| Gendarme | Eight legal combat picks, same pet and orders, exclusive Transfixing Charge. | Supports existing mounted feats without requiring a new feat pack. |
| Paw | Native halfling plus KMC Riding Dog. Select order before resolving pet. | Keeps the dog theme and both build paths on a supported rig. |
| Charge | First committed mounted rider melee strike only. Longspear substitutes for lance at level 20 only. One preselected maneuver at 11. | Avoids multiplying a whole Pounce sequence or modifying all spear users. |
| Teamwork and support | Share one chosen Cavalier teamwork feat per activation even at 17. Greater Banner is passive. Lion grants adjacent defense and, since 25 December 2026, redirects an attack as printed. | Avoids a universal save replay. The redirect is made where the engine makes the attack, never inside a rule. |
| Order adaptations | Sword alignment choice, passive Shroud defense, automatic opted-in Ward, limited Flame continuation window and normal-turn Rush. | Preserves choices while respecting the native command and reaction budgets. |
| Skills | Map only the listed Kingmaker skills. No conditional world-dialogue checks or hidden substitutes for missing tabletop skills. | Keeps tooltips and actual character-sheet behavior identical. |

### Level contract

**L** is Cavalier class level, including Gendarme. **B** is 1 + floor(L / 4). **C** is max(0, current Charisma modifier). Use the native rules for actual size, threat, reach, visibility, hostility, immunities, stacking and durations. Use six seconds per round in real time where the engine requires seconds. A daily use resets through the ordinary rest path. A combat use resets only on a real new combat. A use marked once per combat requires an active encounter. Selecting a target, cancelling, loading, changing modes or toggling registration creates no free uses.

Both paths have a d10 hit die, full base attack bonus (BAB), good Fortitude, poor Reflex and Will, 4 + Int class skill ranks subject to the game's normal conversion, and Athletics, Mobility and Persuasion. Use simple and martial proficiencies, all armor and shields except tower shields. No alignment gate on the class. Choose an ordinary existing legal melee loadout for fresh characters. Verify items, encumbrance and equipment slots. Never replace an existing character's gear when multiclassing.

| Level | Both paths, including recurring changes | Base only | Gendarme only |
|---:|---|---|---|
| 1 | Order and skill grants, mount bond, Challenge 1/day | Tactician I, 1/day | Combat pick 1 |
| 2 | First order ability | — | — |
| 3 | Cavalier’s Charge | — | Combat pick 2 |
| 4 | Challenge 2/day, B = 2 | — | — |
| 5 | Banner +2 fear / +1 charge | Tactician 2/day | — |
| 6 | — | Combat pick 1 | Combat pick 3 |
| 7 | Challenge 3/day | — | — |
| 8 | Second order ability, B = 3 | — | — |
| 9 | — | Greater Tactician, pick II, swift | Combat pick 4 |
| 10 | Challenge 4/day, Banner +3 / +2 | Tactician 3/day | — |
| 11 | Mighty Charge | — | — |
| 12 | Demanding Challenge, B = 4 | Combat pick 2 | Combat pick 5 |
| 13 | Challenge 5/day | — | — |
| 14 | Greater Banner | — | — |
| 15 | Third order ability, Banner +4 / +3 | Tactician 4/day | Combat pick 6 |
| 16 | Challenge 6/day, B = 5 | — | — |
| 17 | — | Master Tactician, pick III | — |
| 18 | — | Combat pick 3 | Combat pick 7 |
| 19 | Challenge 7/day | — | — |
| 20 | Banner +5 / +4, B = 6 | Tactician 5/day, Supreme Charge | Combat pick 8, Transfixing Charge |

A dash leaves ordinary advancement intact. Pet rank increases once per contributing level. Sword and Paw grant a separate level 8 feat on either path. Keep ordinary character feats separate. An order changes only its own class skills, rider or mount effects and Challenge behavior. A Gendarme can still learn eligible teamwork feats through other legal selections.

### Shared rules for all six orders

| Order | Additional class skills | Challenge modifier | 2 / 8 / 15 |
|---|---|---|---|
| Sword | Knowledge (World), Lore (Religion) | Mounted +B morale to attacks vs mark | By My Honor / Mounted Mastery / Knight’s Challenge |
| Lion | Knowledge (World) | +B dodge AC against mark | Lion’s Call / For the King / Shield of the Liege |
| Cockatrice | None | +B morale melee damage if sole threat, ignore own mount | Braggart / Steal Glory / Moment of Triumph |
| Shroud | Knowledge (World), Lore (Religion) | +B morale attacks against marked undead, up to one minute | Spiritual Shield / Destroyer of the Undead / Stand Against Darkness |
| Paw | Lore (Nature) | +B dodge AC for ridden dog threatening mark | Danger Ward / Canine Ferocity / Giant Slayer |
| Flame | Knowledge (World), Lore (Nature) | Paid opener, then optional personal-kill chain | Foolhardy Rush / Daunting Success / Blaze of Glory |

- **Class skills.** Owner decision of 25 December 2026: what the printed order asks of Knowledge (local) or Knowledge (nobility) is Knowledge (World) in Kingmaker. So the Sword and the Shroud have it beside Lore (Religion). The Lion (local, nobility), the Flame (local, Survival), the Paw (nature, Survival) and the Cockatrice (Appraise, Perform: not in Kingmaker) already follow the rule.
- **Eligibility and range.** Use a stable race fact for Paw. Check rideability separately. Ranges are inclusive using the game's distance helper and actual unit footprints. Use the same native adjacent definition throughout. Party buffs include the source and allied companions where native ally targeting includes them. "Adjacent allies" in defensive abilities excludes self. Snapshot recipients at cast for timed calls and shares. Re-evaluate auras, mark, threat, type and mount conditions when used. No new team, reach or visibility model.
- **Ownership.** Associate a grant with its source, recipient and originating fact or cast. Keep independent sources independent. Same named aura/penalty does not add to itself, including two Demanding Challenges. Resolve typed bonuses using the native descriptor rules. Revoke only what this source supplied. Remove stale effects on invalidation, respec, death, area exit, combat end or duration expiry as appropriate. Persistent selections and daily budgets survive reload. No inferred new grant on reattachment.
- **Actions.** Native rules own swift, standard, free, opportunity and maneuver resolution. A reaction consuming an immediate action uses the existing Mounted Combat accounting for that reacting unit, including an off-turn swift debt or real-time cooldown. Share that budget with the existing defense. An attack of opportunity (AoO) uses the actual AoO allowance separately. No cost when an event is ineligible. No double spend, repeated save event, synthetic initiative, hidden extra movement or reentrant attack loop.
- **Level 8 bonus selection.** Offer installed eligible mounted combat feats using the same native prerequisite checks and existing KMC choices. If exhausted, offer a normal legal combat pick with a clear explanation. Handle already learned feats, retraining and level-up backtracking. No duplicate grants or progression dead end.
- **Charge arithmetic.** Keep a source-specific charge contribution. Combine charge multiplier M and confirmed weapon critical multiplier K additively as M + K − 1 for eligible base damage. Treat an ordinary hit as K = 1. Critical-eligible flat physical bonuses such as Challenge, Mounted Mastery and Giant Slayer join that base once. Precision, energy riders and independent extra dice apply once. No other mod's multiplier is silently folded in. Preserve its independently verified behavior or document the conflict and disable only the unsafe interaction.

### What to verify early

| Earliest check | Observation needed | Consequence if unavailable |
|---|---|---|
| 01 · level-up and save | Prove that previewing an order can constrain the pet choice, roll back cleanly and commit both facts once. Inspect the actual dog’s accessible maneuver actions. | Use one coordinated level-up flow if selection order varies. Before 06 record which dog maneuver can actually trigger Ferocity. Preserve Paw as an order. |
| 02 · combat events | Trace a lethal hit through mark cleanup, and a mounted attack from command acceptance to individual damage packet. | If a rule event lacks stable attribution, locate a narrower hook before building damage or chaining atop it. Never guess from the last selected unit. |
| 03–04 · overlapping effects | Prove borrowed feats can be removed without revoking independently owned facts. Identify the point at which threat interval and physical damage can be changed exactly once. | Isolate temporary grants by source. Critical and charge support cannot ship on a whole-attack or final-HP multiplier. |
| 05–06 · reactions | Distinguish demoralization, fear, save result, reroll and native AoO provenance. Trace behavior during another unit’s turn. | Reject a second reaction or reroll on the same trigger. Avoid inventing a second action ledger or globally replaying a save. |
| 07 · timing | Verify the natural initiative roll and how the engine represents terrain costs, turn transitions and effective range. | Document the missing observation and affected feature if the hook cannot support it. Keep legal pathing and unaffected orders working. |

An unavailable behavior that changes a player-facing rule calls for a documented decision. If an implementation detail alone changes, preserve the observable contract and record the technical reason. No silent substitutions or placeholder benefits.

### Safety and engineering rules

1. Read `AGENTS.md`, `docs/VALIDATION-POLICY.md`, `CURRENT.md` and `AUTONOMOUS-RESUME.md` at the actual launch revision, then the applicable action, diagnostic, save and architecture contracts. Preserve .NET Framework 4.7, C# 7.3, Harmony12, UMM compatibility, explicit project includes and current package allowlists. No changes to another mod. Wrath is a read-only design reference. Do not launch it, import assets, copy decompiled code or ship external game data.
2. Preserve Architecture B. The rider owns the ability and attack, the paired mount supplies travel, the engine owns every turn, initiative, preparation and expenditure. Keep existing turn coordination, movement accounting and unrelated commands intact. No action refunds, manual preparation, global charge edits or replacement movement system. Put rules and lifecycle in services, with narrow game adapters. Keep hooks and UI thin.
3. Allocate stable namespaced IDs for the class, archetype, progression, selections, order effects, resources, actions, toggles, feats and serialized state. Record ownership and explicit compatibility decisions. Resolve required native contracts before publication. Reject collisions with an actionable diagnostic and no partial selection. Failed publication must leave older content and foreign blueprints usable. Never silently discard an existing save reference.
4. Keep unfinished content unavailable through normal play in sprints 01–07. Use isolated test registration against the real builder for validation. Preserve existing production paths. Never seed protected saves with a preview class. Public exposure belongs to 08. A registered or saved Cavalier remains discoverable for safe loading and removal checks even when new selection is disabled.
5. Prefer tests that exercise real services, blueprint graphs, rule events, save payloads and actual game contracts. Stub only unavailable external boundaries. Assert visible state, resources and log outcomes. Include a control, an eligible case and a failure or cleanup case. Strings in source, screenshots, compilation and detached reflection alone cannot prove gameplay. Update `scripts/workflow-impact-map.json` where affected. Never widen validation or weaken a guard to produce a pass.

## Contract for evidence and handoff

**Each child** owns its assigned acceptance IDs, actual implementation, player-facing explanations, regression tests and a focused gate. The named `Test-Cavalier*.ps1` files are proposed deliverables. Implement each directly under `scripts/` using repository conventions. Make it exercise the affected behavior and relevant neighbors without nesting a broad tier or rebuilding unchanged inputs. Treat a run that selects zero tests as a failure. The suggested neighboring scripts help identify relevant regressions. Include the scope-relevant tests and record exclusions. Never substitute a receipt for a different gate.

**For each ID** bind the candidate commit to a named test or scenario, inputs, expected and actual observable behavior, and artifact or log location. Include negative cases. Capture the source version, DLL hash and module version ID where built, fixture/reader identity, relevant actor IDs, timing and mode. A useful combat trace has caster, target, rider, mount, command, attack or save, item, roll and typed modifiers, before/after resources, elapsed duration and expiration cause. No private save contents or giant logs in Git. Use stable references. Keep failed evidence.

**Child versus release** — A complete production implementation and focused verification can earn engineering review before in-game acceptance. Every claimed property needs evidence at the level claimed. Where a milestone needs a game observation, run it through the authorized guarded path after independent review. If unavailable, state what was verified offline and exactly what remains pending. Never mark a required gate or an ID that specifically depends on missing evidence as passed. If the change cannot be justified without that observation, report the blocker. Do not request release on a pending native claim.

**Exit** — All child checkpoints receive independent review. Inspect each finalized draft's source and archive separately. Verify the exact combined reviewed source in a disposable worktree and retain the result. Provide a concise handoff with PRs, source/target and archive hashes, gate receipts and counts, disposition of findings, unresolved limits, actual use of both budgets, state of restoration and the next dependency. Leave drafts for the owner. A reviewed draft, an integrated main branch, a successful runtime test and owner acceptance are four distinct facts.

### Live lab rules

- Before live use get the required independent review of coherent product and safety changes. Use only repository-owned guarded scripts. Check the selected task, dry plan, identity guards, WhatIf where supported, lab availability and cross-project locks. Coordinate one runtime executor. No human session, simultaneous deployment or package swap during the transaction.
- Preserve the current installation. Snapshot actual Mods, UMM settings and Params, relevant caches, profiles, saves and every writable or exposed surface. Validate backup, controlled staging, rollback and exact restoration. Preserve guards around every launch and always finish cleanup even on interruption or budget expiry. If restoration is uncertain, stop, report pending and recover before any more work on the installation.
- Protect human saves and KMC_AUTOMATION_BASELINE. Use the qualified disposable Working fixture or an authorized isolated root. For a supplied seed, require owner provenance, archive validation and a successful isolated cold load. Keep its master immutable outside the writable root. Use a fresh ordinary copy per load, never a hard link. A mod-absent control requires a genuinely reference-free fixture. Never strip or downgrade a live save.
- Limit a native batch to five declared case selections, with at most two attempts per selection per batch. Diagnose equivalent failures and change the experiment before another attempt. Never reset ledgers. Stop at authentication, purchase, update, cloud, entitlement or unexpected dialogs. No arbitrary process termination. Preserve original evidence and exact restoration receipts.
- Reader-only fixes may re-evaluate unchanged raw inputs if all observations exist. Retain both verdicts. Changed observer/fixture or missing data needs the affected run again. Compiled instrumentation changes product identity. Reuse a frozen build only for unchanged, proven inputs. No package, entire historical campaign, Full tier or public release unless separately selected.

## Sprint contracts

The named gates are to be built as part of the assigned PR. For every child apply the shared evidence contract above. The kit repeats it in context so each enrollment is self-contained.

## Sprint 01 · Class, order selection and mount bond

**Exit** — A private level-up fixture creates one Cavalier, one legal order and one correctly scaled companion. Existing characters remain unchanged.

**Entry and approach** — Start from current main. Inventory installed contracts, prior GUIDs, test fixtures and other active mod work. Resolve the riskiest assumptions early, especially pet ownership and reliable target/attack attribution. Do not allocate fake orders or rig support to get a green prototype.

**Milestone demonstration** — In an isolated fixture try a human with Horse, a halfling with Paw, a continuing dog, an incompatible pet and a pet leveling up. Save and cold-load the valid pair. Archive a short list of verified hooks and unresolved risks for 02–07.

**Manifest** — `sprints/01-foundation/contracts.json`. Planned sprint ID `kmc-cav-01-foundation` if unused. Each next child starts only from the finalized predecessor’s reviewed source. No later sprint starts solely on the strength of this sprint's draft handoff.

### 01A · Build the class and mutually exclusive order progression

**Child** `chassis`   ·   **Branch** `codex/kmc-cav-01-chassis`   ·   **Focused gate** `Test-CavalierChassis.ps1`

**Start** — Recorded sprint launch base on main.

Model the level table independently of Unity. Bind real Kingmaker stats, features, UI groups and six order progressions in the mod’s existing composition root. Build an atomic, repeatable registration path with a test-only selection surface. Reserve identities for later grants without exposing inert buttons. Document observed signatures, update the project and establish a reusable integration fixture.

**Boundaries** — Use GunslingerClassChassis and GunslingerClassBlueprints as patterns. Verify the native class array, progression, level-up restrictions and rollback. Pet resolution belongs to bond. Later children implement combat, order features and the archetype.

**Acceptance and verification**

- **C01A-1** — Inspect the actual graph twice. Expect one class, six mutually exclusive orders, a single order at L1, correct d10, BAB, saves, skills, proficiencies, starting equipment and the base combat selections at 6, 12, 18. Check BAB and saves through all 20 levels, including +20/+12/+6/+6 at 20 before other modifiers.

- **C01A-2** — Grant the appropriate order skill set once. Cancel a choice and switch orders in preview. Verify no lingering skill, duplicate option or free pick. Paw requires the native halfling race. A reduced human, gnome and animal companion cannot obtain Paw. Pets cannot take Cavalier, including the CotW pet-level route.

- **C01A-3** — Run a second initialization, a missing required reference and a preoccupied ID. Show deterministic identities, no foreign replacement, no half-published class and an actionable diagnostic. A normal intermediate build offers no unfinished class. Record the exact native blueprints and test fixture used.

**Regression neighbors** — Test-MountedPresentationContracts.ps1 and Test-MountedShieldSelectionRollback.ps1. Confirm relevance against the current diff. Hand off the frozen draft for `bond`.

### 01B · Resolve one mount and extend save protection

**Child** `bond`   ·   **Branch** `codex/kmc-cav-01-bond`   ·   **Focused gate** `Test-CavalierBond.ps1`

**Start** — Finalized `chassis` reviewed source H, targeting its frozen draft branch at A.

Resolve the order and current pet during the same level-up transaction. Use a proven supported Horse for other orders when starting without a pet. Paw grants the KMC Riding Dog. Continue a legal existing companion where advancement permits it, explaining any riding restriction before commit. Preserve other classes’ ownership on rollback. Extend synchronization, companion-selection filters and removal checks for all new references.

**Boundaries** — Inspect HorseCompanionBlueprintService and its DivineMount partial, HorseCompanionProgressionPolicy, SupportedMountedProfile and MountedRemovalPreparation. Trace both the four-source synchronization list and the CotW empty-choice filter. Reuse exact compatible sources or update both. No new pet species or Paladin catch-up grant.

**Acceptance and verification**

- **C01B-1** — Show L1, L4 and L20 grant one effective rank per Cavalier level, producing 2, 4 and 16 pet HD respectively under the current table. Test a mixed progression in both orders, including Paladin 5. Preserve other contributors and existing caps. Check that a second advancement pass adds nothing.

- **C01B-2** — Prove Paw accepts a fresh halfling or a halfling continuing the actual KMC dog. Block Paw for Horse, a generic Dog or an incompatible existing pet. Leave legal alternatives available. For other orders continue an eligible existing pet once. A non-rideable pet gets an explicit explanation. Reject impossible combinations before commit without silently trading pets.

- **C01B-3** — Switch order, back out, respec, lose or recover a mount and reload through the production persistence adapter. No orphaned pet, ghost pair, extra rank or changed pre-existing owner. Validate live and serialized removal guards for class, order, source, pet and child facts including an unmounted, benched owner. A clean older save stays clean.

**Regression neighbors** — Test-PersistenceContracts.ps1 and Test-PostLoadViewReadinessContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for the combined sprint check and owner decision.

## Sprint 02 · Challenge and mounted attack identity

**Exit** — A level 3 rider marks a target and charges once. Level 12 threat changes affect the correct attackers. The same events are usable by all orders.

**Entry and approach** — Require 01 integrated on main. Trace the actual cast, mark lifetime, paired charge lease, initiating attack and cancellation events. This is the first vertical combat milestone. Preserve the old rider and pet paths.

**Milestone demonstration** — Compare one level 3 Cavalier and one ordinary rider on the same target and a bystander. Record action spend, movement owner, roll breakdown and cleanup in both modes. Retry with two sources at level 12. Cold-load a disposable active mark if the game permits that save.

**Manifest** — `sprints/02-challenge/contracts.json`. Planned sprint ID `kmc-cav-02-challenge` if unused. Each next child starts only from the finalized predecessor’s reviewed source. No later sprint starts solely on the strength of this sprint's draft handoff.

### 02A · Implement personal marks and Demanding Challenge

**Child** `challenge`   ·   **Branch** `codex/kmc-cav-02-challenge`   ·   **Focused gate** `Test-CavalierChallenge.ps1`

**Start** — Recorded sprint launch base on main.

Implement a swift ability against one conscious, visible hostile creature, including undead and constructs. One active target per caster. Reject replacement while active. Key the target link to the individual caster. Clear on target falling unconscious, death, combat end or invalidation. Keep the mark useful on foot. Expose narrow hooks for order modifiers, kill attribution and mark close reason.

**Boundaries** — DivineMountComponents shows source ownership. Avoid inheriting its daily duration or pet as caster. Resolve attacker, target and threat at the incoming event. Order riders and chaining are assigned separately.

**Acceptance and verification**

- **C02A-1** — Challenge grants 1 + floor((L−1)/3) uses per day through 7 at L19. Check every boundary, cancellation, invalid/hidden/friendly target, insufficient swift, rest and respec. One valid use costs one swift and one use. A second active target is rejected without cost.

- **C02A-2** — At L5, rider melee on the mark gets +5 damage and this rider has −2 AC against everyone except that mark. Compare ranged, mount, area effect, another rider, a different enemy and an eligible melee AoO. Two riders on one target keep separate ownership. Close one and retain the other. No stale modifiers on revive or combat end.

- **C02A-3** — At L11 there is no Demanding penalty. At L12 apply −2 target AC only against other attackers while this rider actually threatens it. Include the pet, a second source, loss of reach, incapacitation and leaving range. A rider is exempt from their own penalty only. Overlapping copies cap at −2. Verify reload or supported invalidation without refreshing uses.

**Regression neighbors** — Test-PairedActivationContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for `strike`.

### 02B · Bind Cavalier’s Charge to the actual rider strike

**Child** `strike`   ·   **Branch** `codex/kmc-cav-02-strike`   ·   **Focused gate** `Test-CavalierStrike.ps1`

**Start** — Finalized `challenge` reviewed source H, targeting its frozen draft branch at A.

Carry a narrow identity from the accepted paired charge through the first committed rider melee roll. Match rider, pair, intended target, command and attack instance. Consume on that roll even on a miss. Revoke on cancellation, path failure, target invalidation, forced dismount, death, replacement, load or mode interruption. Cancel the native charge AC penalty only for a qualifying rider and only over the relevant charge duration.

**Boundaries** — Trace MountedCombatController.Charge, MountedChargeLease, MountedChargeBuffSurface and MountedPairAttackCommand. Preserve the existing contract checks, including CotW. No global blueprint mutation. Mighty Charge, multiplication and order bonuses follow later.

**Acceptance and verification**

- **C02B-1** — Compare level 2, level 3 and a non-Cavalier. The L3 rider gets +4 total charge attack and no native −2 charge AC, leaving Challenge’s −2 against bystanders and unrelated modifiers intact. L2 and ordinary mounted and on-foot controls retain stock behavior. Verify the untouched native buff shape.

- **C02B-2** — Demonstrate matching and rejection with a hit, miss, target switch, interrupted approach, intervening AoO, pet attack, Pounce follow-ups and another attack while the shared charge buff lingers. A rejected match cannot leak into a later command. Assert the attack and armor contributions independently.

- **C02B-3** — Observe one native action expenditure, one path travelled by the mount, no separate rider movement, no duplicate attack, preparation or refunded turn. Cover both initiative arrangements, both combat modes and the original engine response to an illegal charge. Correlate events in a bounded trace.

**Regression neighbors** — Test-ChargeBuffSurface.ps1, Test-ChargeOwnershipContracts.ps1 and Test-Sprint7ChargeAdmission.ps1. Confirm relevance against the current diff. Hand off the frozen draft for the combined sprint check and owner decision.

## Sprint 03 · Tactician and Banner

**Exit** — The base path shares an earned feat and projects the correct aura. Temporary grants coexist with permanent feats and other sources.

**Entry and approach** — Require 02 on main. Inspect Tactical Leader and Vanguard in local assemblies for recipients and fact lifetimes. Establish grant ownership, event refresh and descriptor rules for later Lion and Paw effects.

**Milestone demonstration** — Run a party at the edge of both ranges. Include a permanent feat owner, untrained recipient, pet, second source and hostile. Move, pause, reload, expire and retrain. Record who retains which fact and why.

**Manifest** — `sprints/03-party/contracts.json`. Planned sprint ID `kmc-cav-03-party` if unused. Each next child starts only from the finalized predecessor’s reviewed source. No later sprint starts solely on the strength of this sprint's draft handoff.

### 03A · Grant and share earned teamwork feats

**Child** `tactician`   ·   **Branch** `codex/kmc-cav-03-tactician`   ·   **Focused gate** `Test-CavalierTactician.ps1`

**Start** — Recorded sprint launch base on main.

Offer a legal teamwork feat at 1, 9 and 17. Share one feat actually earned through this line, chosen via a native variant. Use one common class-level pool and prevent duplicate variants. Temporary recipients need no prerequisites. Recast by this caster replaces its own previous sharing effect. Preserve independent owners and pre-existing facts.

**Boundaries** — Use native selection and targeting conventions. Verify that a shared feat functions in the rulebook and cannot qualify a permanent level-up choice. Gendarme removes this whole feature chain in 04.

**Acceptance and verification**

- **C03A-1** — Check prerequisite filtering, no duplicate picks, cancel/backtrack and level loss. At L1/9/17 there are 1/2/3 earned choices. A feat learned only through another source is unavailable for sharing. Losing a pick removes its button and own dependent grants.

- **C03A-2** — Spend standard through L8 and swift from L9. Grant one choice to eligible allies able to see and hear within 30 ft at cast for 3 + floor(L/2) rounds. Verify L1/9/17/20 durations 3/7/11/13 and uses 1/2/4/5 per day per 1 + floor(L/5). Include an out-of-range ally, changed position, rest and failed activation.

- **C03A-3** — Exercise a real teamwork interaction. Expire, replace, dispel where allowed or reload overlapping shares. A permanently trained ally and another source retain their benefit. An untrained recipient loses only the temporary fact. No permanent grant or lost selection after respec.

**Regression neighbors** — Test-PairedActivationContracts.ps1 and Test-PersistenceContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for `banner`.

### 03B · Apply Banner and Greater Banner to eligible allies

**Child** `banner`   ·   **Branch** `codex/kmc-cav-03-banner`   ·   **Focused gate** `Test-CavalierBanner.ps1`

**Start** — Finalized `tactician` reviewed source H, targeting its frozen draft branch at A.

Implement a visible 60 ft party aura around the conscious source, on foot and mounted. No physical banner item. Use the existing aura infrastructure and native descriptors. Scope charge attack modifiers to actual qualifying charge rolls by beneficiaries, including allies outside the mounted pair. The aura does not confer Cavalier charge eligibility.

**Boundaries** — Use the common ownership model. Keep timed party calls separate from continuous membership. No mass reroll for existing spells. Do not scan the roster each frame when a native area or event can track it.

**Acceptance and verification**

- **C03B-1** — Show no aura at L4. At L5/10/15/20 grant morale +2/3/4/5 vs fear and +1/2/3/4 on charge attacks. Compare ordinary attacks, maneuvers, unrelated saves and an enemy. At L13/14 verify the transition to a separate +2 morale against charm or compulsion, once on a multi-descriptor save.

- **C03B-2** — Check just inside, on and outside 60 ft, loss of visibility, dismount, unconscious source, re-entry and two overlapping Banners of different strengths. Preserve stronger existing morale. Losing that source restores the weaker benefit once.

- **C03B-3** — Trace base and ordinary ally charge events with the same aura. Only eligible charge rolls get the morale term. No stale aura after area exit, load, death, removal or respec. Confirm no leaked listeners or duplicated pair recipients.

**Regression neighbors** — Test-MountedPresentationContracts.ps1 and Test-ChargeOwnershipContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for the combined sprint check and owner decision.

## Sprint 04 · Mighty Charge, Supreme Charge and Gendarme

**Exit** — Both class paths level through 20 with exclusive capstones. A reproducible damage breakdown explains each contributing term.

**Entry and approach** — Require 03 on main. Verify the order of threat-range calculation, critical confirmation, damage preparation, damage reduction and hit resolution in 2.1.7b. Keep an instrumented case for the first qualifying attack and a deliberately unrelated hit.

**Milestone demonstration** — Run level 11 Trip and Bull Rush against legal and immune targets. Compare L20 base and Gendarme on the same physical, precision and energy fixture with a normal hit, confirmed critical and miss. Retain attack identity, damage before and after mitigation, save DC and duration.

**Manifest** — `sprints/04-charges/contracts.json`. Planned sprint ID `kmc-cav-04-charges` if unused. Each next child starts only from the finalized predecessor’s reviewed source. No later sprint starts solely on the strength of this sprint's draft handoff.

### 04A · Implement Mighty Charge with one maneuver choice

**Child** `mighty`   ·   **Branch** `codex/kmc-cav-04-mighty`   ·   **Focused gate** `Test-CavalierMighty.ps1`

**Start** — Recorded sprint launch base on main.

Provide a mutually exclusive Off / Trip / Bull Rush preference at L11. Default to Off. Use a free native combat maneuver check once after a qualifying hit against a still valid target. No feat prerequisite or new action cost for this grant. Preserve legal size, reach, terrain, immunity and forced-movement rules. Do not grant a free attack when the rider or victim has moved away.

**Boundaries** — Use the strike identity from 02. Check the installed attack and maneuver contracts. Keep free maneuvers isolated from ordinary Trip/Bull Rush actions. Treat a missing safe route as a named blocker, never as a cosmetic toggle.

**Acceptance and verification**

- **C04A-1** — Show L10 unchanged. At L11 double the ordinary threat interval for the qualifying roll only. A 19–20 weapon becomes 17–20. Keen, Improved Critical or both do not double it again. Do not modify the weapon blueprint, mount or follow-up interval.

- **C04A-2** — Exercise Off, Trip and Bull Rush on a hit and miss. Get zero or one nonprovoking maneuver as selected, no bonus movement for the rider, no action refund and no recursion. Miss, immunity, dead target, blocked space and a failed check leave the original strike intact.

- **C04A-3** — Save the preference and switch weapons and modes. Confirm it cannot follow a new actor, second Pounce hit, unrelated AoO or interrupted command. Remove the setting on respec. Prove ordinary unmounted maneuvers still have their own costs.

**Regression neighbors** — Test-ChargeOwnershipContracts.ps1 and Test-PairedActivationContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for `supreme`.

### 04B · Resolve eligible damage and Supreme Charge

**Child** `supreme`   ·   **Branch** `codex/kmc-cav-04-supreme`   ·   **Focused gate** `Test-CavalierSupreme.ps1`

**Start** — Finalized `mighty` reviewed source H, targeting its frozen draft branch at A.

Build a single per-strike calculation serving both capstones. At L20 the base path gets ×2, or ×3 for a longspear. On confirmed critical resolve one Will save at DC 10 + current BAB and one 1d4 duration. Failure stuns, success staggers. Respect effect immunities, dead targets and native resolution order. Verify critical-trigger effects and the maneuver can coexist.

**Boundaries** — Apply the parent arithmetic to individual eligible damage components before normal defenses. No blanket final damage rewrite, second hit or duplicated on-hit effect. Gendarme activation and extra dice belong to the next PR.

**Acceptance and verification**

- **C04B-1** — Trace L19 and L20 ordinary and longspear hits, confirmed and unconfirmed threats, plus miss and critical immunity. A ×3 longspear critical gives ×5 eligible base. With 10 eligible damage, 4 precision and 3 energy the pre-defense result is 57. Show one set of subsequent defenses. No extra dice multiplied.

- **C04B-2** — At pure L20 expect DC 30. Force both save outcomes, durations 1 and 4, stun immunity and a target killed by the hit. One save and one duration at most, no condition on an unconfirmed threat or an unrelated strike. Log which result applied.

- **C04B-3** — Use Mighty Charge and a marked target in the same command. The mark bonus joins eligible damage once. Test cancellation, a second swing, a mount hit, separate ordinary rider and a later critical. Demonstrate a single delivery and intact action and event counts.

**Regression neighbors** — Test-ChargeBuffSurface.ps1 and Test-ChargeOwnershipContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for `gendarme`.

### 04C · Register Gendarme and Transfixing Charge

**Child** `gendarme`   ·   **Branch** `codex/kmc-cav-04-gendarme`   ·   **Focused gate** `Test-CavalierGendarme.ps1`

**Start** — Finalized `supreme` reviewed source H, targeting its frozen draft branch at A.

Attach a single native archetype to the one Cavalier class. Remove the three Tactician selections with every supporting fact, resource and command, the base three combat picks and Supreme Charge. Add legal combat selections at 1/3/6/9/12/15/18/20 and replace the capstone. Use the ordinary eligible combat pool including KMC feats. Preserve access to all six orders.

**Boundaries** — Follow Gunslinger’s level-by-level removal/addition pattern. Verify prerequisites and UI ordering in the same preview. No duplicate parent progression or new feat pack. This charter uses a fixed eight-pick schedule and one extra weapon roll on a confirmed critical as Kingmaker choices.

**Acceptance and verification**

- **C04C-1** — Diff base and archetype levels 1–20. Exactly eight class combat picks, zero Tactician picks, hidden resources or dangling buttons, and no duplicate picks at 6/12/18. Show a legal mounted feat and an ineligible feat. Ordinary selection of an eligible teamwork feat remains possible and confers no sharing action.

- **C04C-2** — Retain order, mount contribution, Challenge, Banner, charge upgrades at 3 and 11, and Demanding Challenge. Build both paths with all six order identities, including Paw with dog. Respec in both directions. No stale action, pet, feat count, selection or capstone.

- **C04C-3** — Transfixing alone gives ×3 or ×4 with longspear. A confirmed crit adds exactly one extra unmultiplied roll of base weapon dice, no bonuses, stun, stagger or Will save. A ×3 longspear critical gives ×6 eligible base. A hit with 10 eligible damage, 4 precision, 3 energy and a bonus die of 5 yields 72 before defenses. Prove ordinary hit, immunity, miss and other rider controls.

**Regression neighbors** — Test-MountedShieldSelectionRollback.ps1 and Test-ChargeOwnershipContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for the combined sprint check and owner decision.

## Sprint 05 · Sword, Lion and Cockatrice

**Exit** — The first three orders each change play from level 1 through 15 on either path, with no shared-source leaks.

**Entry and approach** — Require 04 integrated. Use the six existing progression identities. Build out each complete order as a separate reviewed change. Use the existing Challenge, attack, party and AoO services. Each child owns its own tooltips and level-up entries.

**Milestone demonstration** — Demonstrate mounted mastery plus capstone, two Lions with different Charisma, and a Cockatrice sharing a threatened enemy with its pet and a party member. Use both modes for the timed call and interrupt paths.

**Manifest** — `sprints/05-orders/contracts.json`. Planned sprint ID `kmc-cav-05-orders` if unused. Each next child starts only from the finalized predecessor’s reviewed source. No later sprint starts solely on the strength of this sprint's draft handoff.

### 05A · Deliver Order of the Sword

**Child** `sword`   ·   **Branch** `codex/kmc-cav-05-sword`   ·   **Focused gate** `Test-CavalierSword.ps1`

**Start** — Recorded sprint launch base on main.

On the marked target apply +B morale to the rider’s attack rolls while riding. By My Honor gives a level 2 alignment and save selection. Mounted Mastery grants the mounted feat and attack-specific damage at 8. Knight’s Challenge is a distinct swift option with its own once-daily pool at 15, sharing the same single active mark limit.

**Boundaries** — Use the shared level 8 feat fallback for Sword and later Paw. The missing Ride skill and tabletop set-against-charge subsystem are excluded. Read the current mount’s Strength modifier when the attack resolves.

**Acceptance and verification**

- **C05A-1** — At L1/4/20 show +1/2/6 against this mark only, switching off on dismount. Choose an alignment and one save at L2. Grant +2 morale to only that save during an exact alignment match. Check mismatch, return, existing higher morale, cancellation and respec.

- **C05A-2** — At L7/8 prove the feat arrives once, including the exhausted mounted list. Add current mount Strength modifier once to the qualifying charge damage before applicable multipliers. Change Strength, dismount, miss and test Pounce. At 20 confirm both capstones use the same eligible term.

- **C05A-3** — At L15 spend one separate Knight’s use and no ordinary Challenge use. Preserve normal mark effects. Add +C to rider attack and damage against that mark and +4 circumstance on confirmation rolls only. Verify ordinary Challenge, negative Charisma, exhausted resource, mutual exclusion, termination, save/load and rest.

**Regression neighbors** — Test-MountedShieldSelectionRollback.ps1 and Test-ChargeOwnershipContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for `lion`.

### 05B · Deliver Order of the Lion

**Child** `lion`   ·   **Branch** `codex/kmc-cav-05-lion`   ·   **Focused gate** `Test-CavalierLion.ps1`

**Start** — Finalized `sword` reviewed source H, targeting its frozen draft branch at A.

Grant +B dodge AC against the marked foe. Lion’s Call is a standard party buff. For the King is a distinct swift burst. Shield of the Liege is the printed one (owner decision of 25 December 2026): +2 shield AC to adjacent allies, and an immediate action that redirects an attack to the Lion before it is rolled. The other two are the CRPG forms. Never rerun an already resolved fear effect.

**Boundaries** — Reuse party targeting and eligibility checks from 03. Scope the better-of-two mechanic to new eligible saves. Verify native morale, competence and shield behavior, especially when the source is riding.

**Acceptance and verification**

- **C05B-1** — Compare attacks by the mark and a bystander. At L2 use a standard action to snapshot eligible allies within 60 ft for L rounds, no daily pool. Apply +1 competence attack and +C competence on fear saves. On a new save against frightened or panicked roll twice and take the better result. Recasting refreshes without adding another roll.

- **C05B-2** — At L8 grant eligible allies within 30 ft +C competence to attacks and damage for one round, swift once per combat. Compare C = 0 and C = 4, overlapping Call and another Lion, Banner and other competence effects. Check the next turn and six-second boundary, combat reset and reload.

- **C05B-3** — At L15 move the ally in and out of adjacency, include a mounted pair and a stronger equipped shield. Exactly one applicable shield benefit and no self-grant. With the toggle on, one weapon attack by an enemy in reach is made against the Lion for his immediate action, and no other is (owner decision of 25 December 2026). Check source collapse, death, area transfer and respec.

**Regression neighbors** — Test-MountedShieldFocused.ps1 and Test-PairedActivationContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for `cockatrice`.

### 05C · Deliver Order of the Cockatrice

**Child** `cockatrice`   ·   **Branch** `codex/kmc-cav-05-cockatrice`   ·   **Focused gate** `Test-CavalierCockatrice.ps1`

**Start** — Finalized `lion` reviewed source H, targeting its frozen draft branch at A.

Grant +B morale melee damage against the mark only when the Cavalier threatens it and no other creature except the rider’s own mount does. Braggart supplies Dazzling Display and a demoralization payoff. Steal Glory consumes a native opportunity on someone else’s confirmed critical. Moment of Triumph is a free, once-daily one-round burst.

**Boundaries** — Inspect native demoralization facts and the AoO route with Outflank, Seize the Moment and PF2. Preserve independently known feats. Use a source-event key and recursion guard rather than a whole-round lockout.

**Acceptance and verification**

- **C05C-1** — Compare rider alone, rider plus own mount, extra threatening ally, near but nonthreatening ally and another rider’s mount. Toggle live threat. At L2 grant Dazzling Display without its usual selection prerequisites, with a Cavalier-only standard unarmed use. Add +2 morale melee attack against actually demoralized foes. Exclude unrelated shaken effects and preserve a previously known feat on removal.

- **C05C-2** — At L8 another attacker’s confirmed crit, including the rider’s mount, on a threatened target permits one legal AoO. Reject self, mere threat, exhausted AoOs, loss of reach, dead victim and recursive critical loops. Overlapping native triggers cannot generate duplicate responses by this actor to that same strike. A later independent trigger can still work.

- **C05C-3** — At L15 one free action grants +C competence on ability and skill checks, attacks, damage, saves and AC for one round. Auto-confirm genuine critical threats only, respecting immunity. Verify expiry, negative Charisma, a second activation refused, rest, save/load and no auto-confirm on the pet.

**Regression neighbors** — Test-ProperFlankingCoverCompatibility.ps1 and Test-PairedActivationContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for the combined sprint check and owner decision.

## Sprint 06 · Shroud and Paw

**Exit** — Undead defenses and dog-specific abilities work for both classes. Save rerolls, attack reactions and pet maneuvers stay with the correct actor.

**Entry and approach** — Require 05 on main. Verify undead classification, damage reduction (DR), final saving throw outcomes and actual KMC Riding Dog maneuver routes. Reuse the mounted bonus-feat selection and event deduplication. Do not extend a global maneuver or save handler beyond the precise effect.

**Milestone demonstration** — Stage marked and unmarked undead plus a living control. Then play a halfling Gendarme with Paw, use each ward, consume a reaction, save/reload, change size and switch back to base Cavalier. Record dog identity and reaction debt.

**Manifest** — `sprints/06-specialists/contracts.json`. Planned sprint ID `kmc-cav-06-specialists` if unused. Each next child starts only from the finalized predecessor’s reviewed source. No later sprint starts solely on the strength of this sprint's draft handoff.

### 06A · Deliver Order of the Shroud

**Child** `shroud`   ·   **Branch** `codex/kmc-cav-06-shroud`   ·   **Focused gate** `Test-CavalierShroud.ps1`

**Start** — Recorded sprint launch base on main.

Use the native undead type, evaluated on the target. On a challenged undead grant +B morale to attacks for up to one minute or until mark end, whichever comes first. Spiritual Shield is a passive deflection effect in this adaptation. Destroyer of the Undead changes only the source’s eligible weapon damage. Stand Against Darkness uses a normal opportunity.

**Boundaries** — Keep all other Challenge effects useful against living foes. Inspect actual damage packet ownership and immunity types. No blanket damage-reduction removal, target blueprint edits or hit redirection.

**Acceptance and verification**

- **C06A-1** — Compare undead, living and unmarked undead, type change, just before and after one minute and early mark termination. The L2 +C deflection defense against the marked undead persists only for that mark. A stronger ring wins. A save and reload must not restart the attack timer.

- **C06A-2** — At L8 use the rider’s alignment for weapon DR against undead and bypass all DR for this rider against this marked undead only. Test aligned and neutral attackers, an ally, the dog, energy resistance, incorporeal restrictions and immunity. Trace the eligible physical packet separately.

- **C06A-3** — At L15 a melee hit by the marked undead on the rider or an adjacent ally permits one legal rider AoO with +2 morale to that roll. Check miss, ranged, nonadjacent, out-of-reach and spent allowance. Against confirmation on the rider apply +C deflection once even when Spiritual Shield is active. Never grant that confirmation defense to an ally.

**Regression neighbors** — Test-ProperFlankingCoverCompatibility.ps1 and Test-PairedActivationContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for `paw`.

### 06B · Deliver Order of the Paw on either path

**Child** `paw`   ·   **Branch** `codex/kmc-cav-06-paw`   ·   **Focused gate** `Test-CavalierPaw.ps1`

**Start** — Finalized `shroud` reviewed source H, targeting its frozen draft branch at A.

Extend the same order framework and dog bond. No second selection, archetype, wolf or generic dog conversion. Implement Danger Ward, Canine Ferocity and Giant Slayer. Verify entitlement on each user, including unmounted ward recipients. A missing legal dog maneuver is an implementation finding, never grounds to ship an unreachable benefit.

**Boundaries** — Read the native saving throw event and compare the Gunslinger reroll pattern. Reuse MountedCombatDefensePolicy and its service for immediate costs. Confirm dog-owned Bull Rush/Overrun paths first. If neither is actually playable, apply the same +4 to an existing dog Trip instead and name Trip explicitly in the UI and decision log. If none exists, raise an owner decision before inventing a new maneuver.

**Acceptance and verification**

- **C06B-1** — Create halfling base and Gendarme through the normal progression in the fixture. Only the ridden KMC Riding Dog receives +B dodge AC while it threatens the rider’s current mark. Test loss of threat, dismount, rider threat alone, death, replacement, recovery and respec. A non-Paw dog stays unchanged.

- **C06B-2** — At L2 offer standard Fortitude, Reflex and Will Ward variants, one daily use each. Snapshot allies within 30 ft for one minute. Expose a recipient reaction toggle, default off for player-controlled units. Allow the player to opt in for a controlled companion. For each willing recipient with automatic reaction enabled, on the first matching failed save with an immediate action available, spend that recipient’s immediate and ward, reroll once at +4 competence and keep the new result even if worse. Never reapply the underlying effect twice.

- **C06B-3** — Demonstrate two recipients and two sources, success, wrong type, expiry, opt-out, no available reaction, an already rerolled save and an existing competence bonus. Ineligible events consume nothing. At most one ward per original save, no nested reroll. Preserve the unused entitlement, debts and remaining time through save/load. Check off-turn swift, defense contention and real-time cooldown.

- **C06B-4** — At L8 grant the separate legal mounted feat and +4 combat maneuver bonus on supported dog-owned maneuvers while ridden. Verify one real eligible action, its check, a rider-owned Mighty Charge control and no size or global CMB change. At L15+ grant floor(L/2) critical-eligible melee damage only vs the rider’s mark at least two current sizes larger than the rider. Test size gaps 1/2, L15 +7, L20 +10, mounted and dismounted and both capstones.

**Regression neighbors** — Test-PairedActivationContracts.ps1, Test-MountedShieldSelectionRollback.ps1 and Test-PersistenceContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for the combined sprint check and owner decision.

## Sprint 07 · Flame and chained Challenge

**Exit** — The player can extend a personal victory into a new mark without an extra daily use, a second action budget or a stale penalty.

**Entry and approach** — Require 06 on main. Trace lethal-hit attribution before the mark is removed. Document callback order for simultaneous hits, encounter end and load. Verify access to the natural initiative die and reachability of difficult terrain in the real paired movement path.

**Milestone demonstration** — Walk a level 5 rider through the third continuation. Save at a legal pending window and during an active mark. Alternate a rider kill, dog kill, unrelated kill, empty range and shared target. Repeat under real-time pausing and at a turn boundary.

**Manifest** — `sprints/07-flame/contracts.json`. Planned sprint ID `kmc-cav-07-flame` if unused. Each next child starts only from the finalized predecessor’s reviewed source. No later sprint starts solely on the strength of this sprint's draft handoff.

### 07A · Implement Glorious Challenge as an explicit player choice

**Child** `glorious`   ·   **Branch** `codex/kmc-cav-07-glorious`   ·   **Focused gate** `Test-CavalierGlorious.ps1`

**Start** — Recorded sprint launch base on main.

Use three states per rider. Idle has no mark or debt from the chain. Active carries this mark and count n, starting at 0 for a paid opener. Pending retains only one expiring opportunity plus prior count and eligible target identities after a qualifying drop. Close the previous mark and modifiers immediately. Never silently auto-target, spend a daily use on continuation or transfer another rider’s count.

**Boundaries** — Grant the offer only when the Cavalier personally reduces their own conscious marked foe from positive HP to 0 or below. Correlate the resolving damage once before cleanup. No dog, ally, environmental kill, unrelated summon, ambiguous delayed source or unconsciousness without the qualifying damage. No extra counter persisted on the target.

**Acceptance and verification**

- **C07A-1** — At the drop capture visible legal hostile alternatives within 15 ft of the rider in the same combat. Require a surviving member of that set still in range, visible and legal at cast. Offer an optional targeted swift through the end of the rider’s next turn or six seconds of active real-time simulation. A spent opening swift stays spent. Pausing never spends the window. Changing modes never renews it.

- **C07A-2** — On successful continuation spend a normal swift, no daily use and advance n once. Apply +2n morale melee damage vs the current mark and −2n AC against all while active, plus ordinary Challenge. At L5, n = 3, expect +11 total damage, −6 AC vs the mark and −8 vs others, before other effects. Verify n = 0, 1, 2, 3 and a later continuation without an arbitrary cap.

- **C07A-3** — Test duplicate callbacks, failed cast, target lost, distant newcomer, another Cavalier, ally or dog kill and no follow-up target. A failed cast cannot create a mark or extend the window. Decline, expiry, paid restart, combat end, invalidation and respec clear the chain. A new paid opener starts at zero. Pending grants no AC or damage adjustment.

- **C07A-4** — Round-trip supported active and pending state. Preserve the same remaining window, combat and target identities or invalidate safely on mismatched state. No replay of a kill, duplicate discount or lasting AC penalty. Verify save transitions and off-turn kills in both modes.

**Regression neighbors** — Test-PersistenceContracts.ps1 and Test-PairedActivationContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for `blaze`.

### 07B · Implement Foolhardy Rush, Daunting Success and Blaze of Glory

**Child** `blaze`   ·   **Branch** `codex/kmc-cav-07-blaze`   ·   **Focused gate** `Test-CavalierBlaze.ps1`

**Start** — Finalized `glorious` reviewed source H, targeting its frozen draft branch at A.

Adopt a bounded Kingmaker Rush. On a natural initiative roll of 11+ the rider avoids flat-footedness from waiting to act and gains +10 ft movement speed for the first voluntary move of their first activation. No out-of-turn movement, borrowed move, initiative rewrite or extra turn. Protect unrelated reasons for being flat-footed. Tie the effect to the source and actual mover.

**Boundaries** — Inspect the real initiative and terrain paths. Require a verified die before applying Rush. In real time use the start of combat and first six seconds for the movement window, ending initial defense on first action. Share the existing immediate budget for Daunting Success. Do not widen a navmesh or disable a path validator.

**Acceptance and verification**

- **C07B-1** — At L2 test natural 10 and 11 with reversed modified totals. Verify the defense ends at first activation, movement bonus ends after the first move or unused window, and a paired actor receives speed once on the mover. No trigger on load, repeated initiative callback, new enemy joining or mode change. A high modified initiative alone is insufficient.

- **C07B-2** — At L8 provide an explicit automatic-reaction toggle, default off. On a confirmed rider melee critical, once per combat spend an available immediate action to attempt one native demoralize per visible enemy within 15 ft that can see the rider. Check opt-out, no targets, exhausted reaction, own mount, immunity, multiple targets and a simultaneous Glorious trigger. Preserve the swift cost for the next legal continuation.

- **C07B-3** — At L15 spend standard once per combat for max(1,C) rounds. Add +10 ft speed once to the active mover and ignore only difficult-terrain movement cost on a legal charge. Set the charge attack term to +4 total, including unmounted legal charges. Never stack it to +6 or +8 with Cavalier’s Charge. Compare normal terrain, blocked path, ordinary movement, independent morale, expiry, dismount and mid-buff reload.

**Regression neighbors** — Test-Sprint7ChargeAdmission.ps1, Test-ChargeBuffSurface.ps1 and Test-PairedActivationContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for the combined sprint check and owner decision.

## Sprint 08 · Public integration and qualification

**Exit** — The complete roster is visible in the candidate. The owner receives a source-bound verdict, outstanding risks and a playable acceptance script.

**Entry and approach** — Require 07 on main and all five prior order implementations plus Flame. Review real assembly bindings and the actual installation before selecting any guarded run. Child A publishes the selection in source. B supplies reviewed fixtures and readers. C qualifies the frozen product and reports gaps. Do not release a partial build.

**Milestone demonstration** — Execute the qualification matrix within selected authority, recording any unrun case as pending. An offline-only result can hand off engineering progress. It cannot constitute a native pass or a recommendation to ship.

**Manifest** — `sprints/08-qualification/contracts.json`. Planned sprint ID `kmc-cav-08-qualification` if unused. Each next child starts only from the finalized predecessor’s reviewed source. No later sprint starts solely on the strength of this sprint's draft handoff.

### 08A · Enable complete class selection and finish compatibility

**Child** `publish`   ·   **Branch** `codex/kmc-cav-08-publish`   ·   **Focused gate** `Test-CavalierCatalog.ps1`

**Start** — Recorded sprint launch base on main.

Switch from private construction to normal class discovery only after the full graph validates. Run chargen, mercenary, level-up, archetype toggle, order preview and retraining through real adapters. Audit original descriptions, valid icons, class/spellbook tabs, action bar grouping, hotkeys, availability reasons, feature rows, combat log attribution and localized fallbacks. No public debug unlock or temporary assets.

**Boundaries** — Use Mounted Combat localization and error reporting conventions. Update player-facing notes on Kingmaker adaptations, pet restrictions, existing saves and safe removal. Include the previous no-Cavalier package as a historical input where available. No package publication, marketing or version bump.

**Acceptance and verification**

- **C08A-1** — Produce 12 complete level-by-level paths using the production builder, validating every level against the charter, including the 2/8/15 order unlocks, baseline class features, resources, skill flags and feat choices. Verify a legal pet, one class entry and no duplicate order/archetype, dead selector, orphan resource, blank string or placeholder on either path.

- **C08A-2** — Test bad dependency, duplicate GUID, repeated load and optional integrations absent or present. Preserve all prior KMC GUIDs and unrelated class choices. Show pets cannot select Cavalier. Cover mercenary and multiclass preview, order reversal and backtracking across both classes. Ensure vanilla, CotW, PF2 and the Gunslinger mod can be evaluated independently.

- **C08A-3** — Exercise migration from older KMC data, save and restore all new ownership types, removal protection with orders/marks/resources and no pair present, and post-respec cleanup. Reject unsafe removal with a useful reason. Give players a backup and rollback path using a pre-Cavalier save. Do not promise that an older DLL can load new class records.

**Regression neighbors** — Test-MountedPresentationContracts.ps1, Test-PersistenceContracts.ps1 and Test-MountedShieldSelectionRollback.ps1. Confirm relevance against the current diff. Hand off the frozen draft for `scenarios`.

### 08B · Build auditable, bounded native scenarios and readers

**Child** `scenarios`   ·   **Branch** `codex/kmc-cav-08-scenarios`   ·   **Focused gate** `Test-CavalierScenarios.ps1`

**Start** — Finalized `publish` reviewed source H, targeting its frozen draft branch at A.

Implement or extend the existing guarded scenario and result-reader path for the qualification cases below. Prefer actual level-up and combat actions. Where a disposable fixture sets up a forced roll or event, disclose what it bypasses. Separate actual user interaction tests from injected setup. Provide exact prerequisites, commands or manual steps and expected structured evidence for each scenario.

**Boundaries** — This PR owns test infrastructure, raw evidence capture and reader behavior. Keep product bytes unchanged if possible. Any compiled diagnostic change requires a newly identified candidate, review and relevant reruns. Never alter the lab’s baseline, save protections, acceptance history or broad qualification defaults.

**Acceptance and verification**

- **C08B-1** — Map each listed family Q01–Q12 to a named fixture, reproducible setup, actor, mode, actions, expected event sequence and assertion. Supply a guarded path or a precise manual path for UI-only steps. Preserve identity, build, input and restoration evidence. A dry plan and negative controls refuse protected or misidentified inputs before live access.

- **C08B-2** — Use actual reader code on deterministic valid and corrupted samples. Reject missing activation, wrong caster/pet, duplicated command or grant, wrong die or damage total, stale hash, missing mode, premature end, zero cases and absent restoration. Synthetic inputs are labeled and never accepted as native evidence.

- **C08B-3** — Generate bounded batches and a rerun map. Verify no more than five selections per batch. Cover at least one cold process restart, controls with the class absent, deliberate blocked removal and a supported recovery. Make it possible to tell an unsupported save phase from a failed restore. Observe all exposed write surfaces.

**Regression neighbors** — Test-PostLoadViewReadinessContracts.ps1 and Test-PersistenceContracts.ps1. Confirm relevance against the current diff. Hand off the frozen draft for `verdict`.

### 08C · Qualify the frozen product and deliver the owner decision record

**Child** `verdict`   ·   **Branch** `codex/kmc-cav-08-verdict`   ·   **Focused gate** `Test-CavalierVerdict.ps1`

**Start** — Finalized `scenarios` reviewed source H, targeting its frozen draft branch at A.

Implement a focused evidence consistency check and produce a concise qualification ledger, player test script, known issues and draft release notes. Record candidate source tree, DLL and package if selected, all reviewed child identities, tool/reader/seed versions, class and order coverage, regression results and restoration. Keep generated evidence and binaries outside tracked code where repository policy requires.

**Boundaries** — Freeze the product after the previous reviewed child. This PR owns the verdict and its validator. Product defects need a scoped fix, independent review, a fresh identity and affected reruns. Do not mutate an archived predecessor or make publication part of this PR. If required runtime access is unavailable, deliver a hold with specific missing evidence.

**Acceptance and verification**

- **C08C-1** — Prove the validator distinguishes PASS, FAIL, BLOCKED and NOT RUN. Reject stale evidence, an omitted path, an absent negative control, empty results or pending restoration as grounds for an affirmative verdict. Demonstrate using mixed-success inputs and a complete synthetic set labeled solely as a validator test.

- **C08C-2** — Run the approved candidate checks and each authorized Q01–Q12 case available to this sprint. Record real counts, failed attempts, per-case result, mode, input identities, raw evidence and restoration. For a gap give the precise missing permission, fixture, time or technical cause plus executable steps. Never promote a simulated result or a previous binary’s pass.

- **C08C-3** — Deliver the owner a reviewed source and archive map, exact combined-tree check, concise changes and limitations, safe upgrade/rollback guidance and a human play sheet. Recommend consideration for release only if all required cases pass with safe restoration and no open blocking regressions. Otherwise record HOLD. Controller finalization and human acceptance stay distinct.

**Regression neighbors** — Test-PersistenceContracts.ps1 and the reviewed Cavalier scenario readers. Confirm relevance against the current diff. Hand off the frozen draft for the combined sprint check and owner decision.

## Integrated qualification matrix

The product proof is cumulative in coverage, specific to the frozen candidate in identity. **All 12 class × order combinations** must be validated at each level, including 240 level records in the production progression checks. For native coverage, exercise each combination at least once in a playable setup, each order on both paths across the suite, and the paired high-risk behaviors in both turn-based (TB) and real-time with pause (RT) play. The production progression tests cover all 240 level records automatically. The kit assigns the minimum playable builds separately. Q numbers designate case families. Split each into individually identified runs and respect the five-selection batch limit.

| ID | Setup and action | Pass signal |
|---|---|---|
| Q01 | Create human base Sword and halfling Gendarme Paw. Recruit the other as mercenary. Inspect the pet level-up screen, switch Paw to another order and back in preview, then commit. | One class and legal order, one correct pet, correct skills, no illegal animal class or orphan. Illegal race and occupied pet give a clear explanation. |
| Q02 | Advance an existing supported companion before and after Cavalier, try existing incompatible pet, Paladin bond and a level 20 save. Travel from world map into an encounter. | One owner, correct effective rank and pair after cold load, no duplicate advancement, no regression in normal remount or prepared actions. |
| Q03 | Two riders mark one foe near a third attacker. Move out of reach, drop one caster, end combat and rest. Use a bystander and an unmounted Cavalier. | Separate marks and daily counts, L12 AC delta follows threat. No bonus for pet or bystander and no stale penalty. |
| Q04 | L2/3 and 11 charge, cancel, miss, follow with Pounce and interrupt with an AoO. Run TB both initiative orders, RT and an ordinary rider control. | One spend and travel, one eligible strike, no extra threat range, Trip or Bull Rush on any later hit. Original controls unchanged. |
| Q05 | L20 base and Gendarme Sword, ordinary weapon and longspear, confirmed and failed threats, precision and energy. Include a rider with a non-Sword order. | Pre/post-defense packet breakdown matches 04. Only base can stun or stagger. Sword contribution occurs once. |
| Q06 | Base Lion shares a feat with another trained ally and untrained pet. Add Gendarme Lion. Cross 30/60 ft and adjacency, overlap calls, expire and retrain. | Permanent feats and other sources survive. Native descriptor results, costs and durations match 03 and 05. Gendarme lacks the share command. |
| Q07 | Base and Gendarme Cockatrice. Pet and third-party threat, demoralize, critical from another actor, Outflank or Seize, exhausted AoOs, Triumph. | Sole-threat exception applies only to own mount. No duplicated retaliation, critical loop or bypassed immunity. |
| Q08 | Base and Gendarme Shroud. Undead with DR, living target, adjacent ally, marked undead hit and critical threat. | DR and deflection limited to relevant packets and rolls, no duplicate deflection. Legitimate AoO only. |
| Q09 | Base and Gendarme Paw, threat changes, all Ward saves, simultaneous defenses, dog maneuver, size gap 1/2, crit and respec. | Dog AC, recipient reroll and swift debt, bonus feat, maneuver and critical contribution all attributed to the correct unit. |
| Q10 | Base and Gendarme Flame. Initiative 10/11, independent vs shared kill, third chain, expiring offer, demoralization, terrain and obstruction. | No free swift or second activation. L5 totals match 07. No auto-target or lasting penalty. Barriers remain effective. |
| Q11 | Cold-start pre-Cavalier KMC save. On a disposable new save restore spent uses, feats, pet, mount, preference, timed effect and a pending mark where permitted. Respec, bench, transfer, recover and try removal. | Existing content unchanged. No duplicated use, missing reference, drift, leaked fact or unsafe uninstall. Use the actual teardown and cold-load path. |
| Q12 | Compare minimal supported install, CotW pet/charge path, PF2 own-partner cover/AoO, and Gunslinger alongside Cavalier. Test applicable load orders and ordinary mounted and unmounted controls. | Record exact versions. No hard dependency, doubled class, changed cover from unrelated units, regression to old pairs or broken optional integration. |

A real environment restriction is a recorded gap. If a phase cannot be saved through normal game rules, preserve that refusal and test nearest legal saves plus the actual state serializer separately. If the order of a native hook cannot be verified offline, name the exact missing observation. Do not silently remove a row. On new product bytes rerun affected scenarios and re-establish every release claim against its declared inputs. Preserve unaffected prior runs as historical evidence only.

### Short human play sheet

1. Use an authorized disposable copy with a recorded baseline. Start a halfling Gendarme, choose Paw and inspect the dog, skill list, combat feat and action bar. Reverse the choice once before committing. Verify a second pet is never offered.
2. With a regular Sword Cavalier in the same party, mark a target, charge it, inspect the combat log and finish the round in both initiative arrangements. Check that a second swing or the mount never inherits the rider’s charge damage. Compare on foot.
3. Cast one Ward, observe the recipient’s failure, replacement roll and next swift availability. Mount and dismount, change areas and cold-load. Check the pair, action bar and resources. Compare the base path’s teamwork grant with the Gendarme’s extra feats.
4. From a prepared late-level copy, compare both capstones. Chain three Flame targets, allow the next offer to lapse and inspect AC. Respec one character out of Cavalier. Confirm remaining Cavalier references still prevent unsafe removal.
5. Record build, mod list, mode, save identity, actions, expected and actual results, logs and the first divergence. Restore the lab before handing off. Human impressions about clarity and fun are separate from automated checks.

## Foreground sprint runbook

### 1. Before capture

The companion kit supplies one `contracts.json` per sprint. Extract it with its relative files intact. Capture only the selected sprint. The full charter explains the project. The controller takes `parent.md` as context and each named child file as the governing contract. Ignore worksheets as controller inputs. Keep plans, reports and evidence outside the product worktree unless selected as tracked project documentation.

1. Confirm the owner-selected sprint, foreground session, reviewed installed controller version, approved origin, budget, prior elapsed work and lab authority. Identify current project policy and any existing sprint, active child or pending restoration first. A sprint ID is unique and cannot be recreated. For interrupted work, inspect the stored status and resume its next permitted operation.
2. Check the current project profile named `kingmaker-mounted-combat`. Its internal ID is `kmc`. Capture its actual fingerprint, configured role, required gates and default branch. Verify the installed version supports foreground sprint children. Do not silently upgrade, activate, switch provider or refresh a pinned project.
3. Fetch origin/main and confirm prior sprint outcomes are present after authorized integration. Compare the reference paths in this charter to the new revision. Check local and remote branch availability. Resolve any collision before freezing a plan. No cross-sprint `after` references. All stacks here are intentionally linear because they touch shared registration, progression, tests or reviewed runtime behavior.
4. Charge the approved positive integer hours and actual prior seconds once for this sprint before substantive work. Elapsed time is continuous through reviews, retries, idle time and restarts. Check `sprint-status` before work chunks and external pushes. Reserve verification and handoff time. Only the owner can authorize an extension recorded via `sprint-extend`. Never recreate a plan or choose a new budget ID to recover time.
5. Independently identify the existing repository workflow budget via `KMC_WORKFLOW_BUDGET_ID` and the actual ledger for this sprint. Its default is 90 minutes of validation. Ordinary blocks target 15 minutes with a 30-minute ceiling excluding required safety settlement. Do not confuse these with the controller clock. Reconcile interrupted spend through the repository procedure. No silent extensions or time grants.

PowerShell examples are templates. Set `$repo`, `$kit`, `$role` (claude or codex), `$sid` (unique sprint ID), `$folder` (for example 01-foundation), `$approvedIntegerHours` and `$prior` from the actual authorized session. Inspect each result and stop on an error. Never run the examples as one unattended script.

```powershell
$ar = 'C:/Dev/agent-review/agent_review.py'
$project = 'kingmaker-mounted-combat'
$contracts = Join-Path $kit "sprints/$folder/contracts.json"
python $ar preflight --project $project --developer $role
python $ar check-project --project $project --repo $repo
git -C $repo fetch origin main
python $ar sprint-create --id $sid --project $project --repo $repo --contracts $contracts --hours $approvedIntegerHours --prior-active-seconds $prior --developer $role
python $ar sprint-status --id $sid
```

### 2. One worktree and enrollment per child

- The first child starts at the launch base recorded by the controller. For an `after` child the predecessor must have completed finalization in `AWAITING_OWNER_REVIEW`. Confirm its open draft branch points to archive commit **A** and obtain reviewed source **H** from the handoff. Fetch and verify A. Start the new source at **H**. Its PR targets the predecessor’s draft branch. Confirm `git merge-base HEAD <A>` equals **H**. Keep A on the target side only.
- Create a new linked clean worktree `$wt` with the exact declared branch. Preserve other worktrees and unknown state. Make a small substantive child-scoped starting commit sufficient to open a draft, such as the actual child behavior specification or a regression fixture. Audit the tracked diff, clean state, upstream and fast-forward relation. Use the repository's current guarded initial push route if available. Otherwise make an ordinary audited first push to the approved origin. Enroll promptly from that foreground session. Leave creation of the draft and review artifacts to the controller.
- Use the manifest child ID as `$child`. Record the resulting enrollment as `$e`. Verify session identity and empty foreground problems. Do not add a mission, custom target or round cap to these sprint children. Freeze each predecessor while any dependent draft exists. If branch, target, archive or fingerprint changes, diagnose stale comparisons before any further review.

```powershell
python $ar enroll --project $project --worktree $wt --plan single --mode foreground --sprint $sid --chunk $child --developer $role
python $ar status --enrollment $e --remote
```

### 3. Implement, verify and review

Read the controller’s current instructions. Inspect the whole proposed diff on first submission and the changed behavior and evidence on each repair. Fix concrete defects. Commit and push via the configured route. Use `$gateFile` for the one named basename in this child's contract. From the child worktree, plan the selection first. The captured profile allows one focused basename with this spelling. Inspect actual controller status and policy if they differ.

```powershell
python $ar sprint-status --id $sid
python $ar push --enrollment $e
.\scripts\Test-Tiers.ps1 -Plan -Tier Fast -Focused $gateFile
python $ar verify --enrollment $e --gate focused -- -Tier Fast -Focused $gateFile
```

When freezing a previously reviewed product for an authorized candidate, plan that tier and use the following verification in place of Fast for that selection. Candidate includes Fast. Reuse the verified frozen product for compatible evidence-only work under policy. Keep required controller receipts on the exact candidate. No broad automatic qualification.

```powershell
.\scripts\Test-Tiers.ps1 -Plan -Tier Candidate -AssemblyTarget Kingmaker -Focused $gateFile
python $ar verify --enrollment $e --gate focused -- -Tier Candidate -AssemblyTarget Kingmaker -Focused $gateFile
```

Write `$report` outside the tracked worktree using the installed `agent-review.developer.v1` schema and active checkpoint (normally `final`). Record the candidate hash, bounded self-review, real scope, validation results, commands, duration and limits, findings, evidence references, runtime restoration and any blocker or owner decision. For `checkpoint_ready`, include nonempty `self_review` and a `criterion_evidence` object with exactly the assigned IDs as keys and a nonempty source-bound evidence string per ID. The CSV tracker is an index, never proof.

For each pending finding supply the controller disposition, commits and evidence. When status lists `repair_diagnoses_required`, give one `repair_diagnoses` entry per listed finding with `finding_id`, `underlying_blocker`, `why_repairs_failed`, `required_property`, `changed_approach` and `new_evidence`. Address the cause with fresh evidence. Preserve pending restoration explicitly. Never submit an incomplete checkpoint as ready.

```powershell
python $ar review --enrollment $e --report $report
```

Follow the independent review’s structured findings and next operation. Report the correction batch and continue routine repairs without owner relay while authorized. Reproduce the failure, test affected neighbors, then repush and rerun required gates. No invented review-round stopping rule. Respect the installed controller's time, no-progress, identity and safety stops. For a genuine decision, give the affected ID, observed conflict, feasible options, recommendation and exact work still available. For an authorized session change use the controller’s foreground transfer procedure with the existing enrollment and clock.

### 4. Finalize and hand off

Only after `ready_for_owner_review` run the following and verify the draft, source receipts, archived handoff and state.

```powershell
python $ar finalize --enrollment $e
python $ar status --enrollment $e --remote
python $ar sprint-status --id $sid
```

Finish one child before launching its named dependent. Record each H and A, PR target and URL. When all are final, verify ancestry and test the combined reviewed source in a disposable checkout. The last H suffices when it contains every preceding H. A final handoff cannot be evidence in its own earlier review report. Attach the final mapping to the external closeout record after finalization. Keep all predecessor drafts frozen until stack review completes. Integration, retargeting, reconciliation after squash or changed ancestry, version changes, release packaging, tags, Nexus publication and permanent installation require appropriate later authorization. Recheck the integrated tree before launching the next sprint.

### Handoff outline

- Sprint and child, allowance remaining on each clock, actual branch, target, PR, H and A, combined source, controller state.
- Behavior delivered and IDs with evidence, exact commands and receipts, duration and pass/fail counts. Distinguish offline from native and human verification.
- Build/fixture/reader identity, failed attempts, restoration, known compatibility limits, unresolved IDs and executable reproduction or play steps.
- Independent review verdict, deferred optional items and owner-only decisions. State whether this is a draft handoff, integrated sprint, HOLD or release recommendation.

## Launch brief for the development session

Use this brief only with the owner's actual authorization for the selected sprint. Resolve bracketed values from that instruction. This text supplies no allowance.

> Work in howardreith/KingmakerMountedCombat on Cavalier sprint [NN and title] only, with the installed reviewed foreground controller and the kit's matching contracts.json. Use [Claude or Codex] in this session. The approved sprint allowance is [hours] with [actual prior seconds] already incurred. Honor the separate existing KMC validation budget and [approved runtime scope]. Confirm status and current launch prerequisites before capture. Resume an existing sprint rather than recapturing it. Read the sprint parent, enrolled child, live repository instructions and controller status. Deliver each child as a separate draft PR in manifest order. Use the reviewed predecessor source, preserve its archive and bind evidence for every assigned ID. Continue through ordinary independent review corrections and finalization within the approved allowance. Verify combined reviewed source and report what was actually run, what is pending, restoration and the next dependency. Do not merge, tag, release, change versions, permanently install, start a later sprint or expand the roster.

## Source map

This is a planning snapshot. The files below are reading pointers. Check the installed controller, current main, game assemblies and actual lab at launch. The raw code and any external game assets stay in their source environments.

| Work | Reviewed entry points |
|---|---|
| Process c442e6d1 | [Foreground sprints](https://github.com/howardreith/development-process/blob/c442e6d188d108c102d2947f71d364eb6efde87d/agent_review/README.md#L460-L603) · [Plan capture](https://github.com/howardreith/development-process/blob/c442e6d188d108c102d2947f71d364eb6efde87d/agent_review/agent_review.py#L8469-L8540) · [Sprint reports](https://github.com/howardreith/development-process/blob/c442e6d188d108c102d2947f71d364eb6efde87d/agent_review/agent_review.py#L4467-L4498) · [KMC project profile](https://github.com/howardreith/development-process/blob/c442e6d188d108c102d2947f71d364eb6efde87d/agent_review/projects/kingmaker-mounted-combat.json) · [Developer report](https://github.com/howardreith/development-process/blob/c442e6d188d108c102d2947f71d364eb6efde87d/agent_review/developer-report.v1.schema.json) |
| Mounted Combat 0fdf8ee2 | [Repository instructions](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/AGENTS.md) · [Validation policy](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/docs/VALIDATION-POLICY.md) · [Composition root](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/CompositionRoot.cs) · [Build includes](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/KingmakerMountedCombat.csproj) |
| Gunslinger 12c1dbf5 | [Class chassis](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Classes/GunslingerClassChassis.cs) · [Native class and UI](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Blueprints/GunslingerClassBlueprints.cs) · [Stable registration](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Blueprints/BlueprintRegistry.cs) · [Archetype deltas](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Blueprints/PistoleroBlueprints.cs) · [Pet-level regression](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/docs/RELEASE-NOTES-0.0.154.md) |
| Mount and persistence | [Synchronization and locale](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Integration/HorseCompanionBlueprintService.cs#L243-L342) · [Paladin bond and CotW](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Integration/HorseCompanionBlueprintService.DivineMount.cs#L243-L420) · [Effective ranks](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Domain/HorseCompanionProgressionPolicy.cs) · [Rider eligibility](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Integration/SupportedMountedProfile.cs) · [Removal checks](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Integration/MountedRemovalPreparation.cs) |
| Marks and reactions | [Smite ownership](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Integration/DivineMountComponents.cs#L125-L180) · [Reaction policy](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Domain/MountedCombatDefensePolicy.cs) · [Runtime defense](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Integration/MountedCombatDefenseService.cs) · [Saving throw reroll reference](https://github.com/howardreith/KingmakerGunslingerAndOtherTabletopRules/blob/12c1dbf5a2acc1e31fb3d7c507ea76a5847bc972/src/KingmakerGunslinger/Deeds/SlingersLuckSavingThrowReroll.cs) |
| Charge | [Command](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Integration/MountedCombatController.Charge.cs#L225-L292) · [Lease](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Integration/MountedChargeLease.cs) · [Validated charge effects](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Integration/MountedChargeBuffSurface.cs#L43-L91) · [Paired attack lifecycle](https://github.com/howardreith/KingmakerMountedCombat/blob/0fdf8ee2249a7c4078169f4080da8f65789dc2d2/src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs#L2741-L2775) |

**Rules references** — [PF1 Cavalier](https://www.aonprd.com/ClassDisplay.aspx?ItemName=Cavalier), [Gendarme](https://www.aonprd.com/ArchetypeDisplay.aspx?FixedName=Cavalier+Gendarme), [damage multiplication](https://legacy.aonprd.com/coreRulebook/combat.html) and [Wrath class progression](https://wotrdb.wiki/classes/cavalier). Compare the published [Sword](https://www.aonprd.com/CavalierOrders.aspx?ItemName=Order+of+the+Sword), [Lion](https://www.aonprd.com/CavalierOrders.aspx?ItemName=Order+of+the+Lion), [Cockatrice](https://www.aonprd.com/CavalierOrders.aspx?ItemName=Order+of+the+Cockatrice), [Shroud](https://www.aonprd.com/CavalierOrders.aspx?ItemName=Order+of+the+Shroud), [Paw](https://www.aonprd.com/CavalierOrders.aspx?ItemName=Order+of+the+Paw) and [Flame](https://www.aonprd.com/CavalierOrders.aspx?ItemName=Order+of+the+Flame) rules with the chosen adaptations. In particular, the capstone extra die, Paw maneuver adjustment and Flame timing are explicit design choices for Kingmaker. These links explain precedent. The acceptance criteria specify the planned behavior.
