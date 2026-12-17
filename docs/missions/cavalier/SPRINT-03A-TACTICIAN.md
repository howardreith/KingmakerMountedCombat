# Sprint 03A · Tactician, Greater Tactician and Master Tactician

Branch `codex/kmc-cav-03-tactician` starts at main `7ae2de1ed2be9b9c4aaf2281677909ffc67f009e` (the Sprint 02 integration) and targets main. Draft [#99](https://github.com/howardreith/KingmakerMountedCombat/pull/99). Developer: Claude, taking over from Codex on 17 December 2026 under the owner's manual charter workflow. There is no KMC project profile in the installed review controller and `sprint-status --id kmc-cav-03-party` reports no sprint file, so no enrollment exists; review is independent local review. The class stays hidden. No merge, tag, release, version change or installation.

## Sprint 02 integration (Phase 1)

Pro accepted Sprint 02 for integration on 17 December 2026. Main had not advanced from the reviewed `90aab3afde0cc071ea60070942e645e69a3ad5a1`, the repository has no branch rules and does not delete merged heads.

| Step | Identity |
| --- | --- |
| Disposable rehearsal of main + #96 A + #98 A | step 1 `bde65765`, step 2 `9becdb69`; final tree `41baff137dd30b7b6b46cf219f22026999033302` |
| #96 reconciliation merge (parents `92003b1a`, `90aab3af`) | `8fb5e8db54fd35d3717dc0d3b41ef05cf3702f4e`, tree `4de552fa` = rehearsal step 1 |
| #96 merged into main | `3e97e24d608cc390d4b97338e7d8eaebfbf6bc57` at 17:07:16 UTC |
| #98 retargeted to main; reconciliation merge (parents `e9b7f502`, `3e97e24d`) | `8beddffe7386107932391bada4926c4f1810cbf4`, tree `41baff13` |
| #98 merged into main | `7ae2de1ed2be9b9c4aaf2281677909ffc67f009e` at 17:07:53 UTC, tree `41baff137dd30b7b6b46cf219f22026999033302` |

The integrated tree equals the handoff's records overlay tree. Against the reviewed combined rehearsal `ff4053bacd1720a7215f5987086ee1d4d2007f0c` (tree `39f14e81`) it differs only by #98's four records files, and that delta has the same patch identity as `c38e9a1e..e9b7f502`. The only conflicts were the head of CURRENT.md, where #96 and #97 each prepended a section (kept in the rehearsal's order: Cavalier, then Mounted Archery), and its title (the newer Cavalier heading). #96 itself removes two stale `|||||||` lines that main still carried. Project includes: 757 product and 348 test compile entries, all unique. Both the #97 ranged-movement hooks (`TickMovement` and `BeginMovementFrame`) and the Charge AC and attack hooks are present. Ancestors on `origin/main`: `55998bac`, `92003b1a`, `c38e9a1e`, `e9b7f502`, `90aab3af`. Both branches are retained.

Clean integrated checkout `worktrees/kmc-cav-02-integrated-7ae2de1e`:

- Windows Candidate 23/23 in 8.89 minutes (ledger `cavalier-sprint02-20261214` row 337): build, components, source validation, the 16 focused selections of the reviewed combined rehearsal (Cavalier publication, chassis, Challenge fixture, Charge, charge ownership, Sprint 7 admission, isolated create, profile protection, Challenge, casting observer, display, Sprint 4 readers, withdrawal, mounted ranged movement behavior and contracts, six-pair archive), the harness, paired activation, artifact manifest and the Kingmaker assembly contracts. Log SHA-256 `2868403c466e181b5498317ec227989fc50b5d61423ce4cb89f607931a633621`.
- Release DLL SHA-256 `fe2da7265bd58c670cdf7fc3e114ffd0c9d3ad94e26ae6527986e965065145db`, 10,442,240 bytes (43,520 below 10 MiB), MVID `17fd93e9-f20f-4f73-a6df-87bf4b6ea79b`: byte-identical to the tested combined DLL (the Release build is deterministic). The Combat (28/498), Lifecycle (14/160) and Boundary (13/200) serializer fingerprints matched.
- Diagnostic package 12/12, ZIP SHA-256 `2d5f8c6cbc576db17c24d362e5d70b4f73f224c788fd27d0dd30655302f83410`; its DLL member is the tested DLL. Imported as row 338 (62 seconds, run outside the tier wrapper).
- The Sprint 02 ledger closed at row 338 with 573.59 of 690 minutes charged. The remaining time was not carried into Sprint 03. No game run was needed or made.

## Sprint 03 launch

Verified launch 17 December 2026 at 17:25:25 UTC, deadline 19 December 2026 at 05:25:25 UTC (36 elapsed hours). New ledger `cavalier-sprint03-20261217`, created at the policy default and raised once to 420 cumulative minutes with the authority recorded in its `allowanceAdjustments`, shared by 03A, 03B and the combined rehearsal. 30-minute block ceiling and 600-second launch reservation unchanged.

## Contract map

| ID | Production | Focused (offline) | Native |
| --- | --- | --- | --- |
| C03A-1 | One `Tactician.Selection` of the eleven native teamwork feats bound at Cavalier 1, 9 and 17 with Tactician, Greater and Master Tactician. Native prerequisites, uniqueness and preview rollback. Variants are visible and castable only for a feat in the caster's own Tactician selection data that it still holds. | Pick table; registration shape and refusals; visibility for an earned pick, a second pick at 9, another selection's copy, a lost pick and a non-Cavalier. | Real level-up selection on a new isolated producer; the action bar shows exactly the earned variants; respec removes the variant and the caster's shares. |
| C03A-2 | Standard form through 8, swift form from Greater Tactician. Common pool `1 + floor(L/5)` through the native resource formula, spent by the variant. Recipients snapshotted at delivery: allies other than the caster, conscious, not blinded, able to see an invisible caster, within 30 ft by the native footprint helper with line of sight. Duration `3 + floor(L/2)` rounds on a native buff. | Every level's pool, rounds and form; the four pool transitions and the 8 to 9 action change; each recipient refusal. | Action cost and pool before and after; rest; refused cast; swift contention with Challenge; actual recipients and remaining rounds across pause, movement and reload; the 30-ft boundary leaver and entrant. |
| C03A-3 | One share buff per source. The fact is created only when no source holds the feat; one live holder carries it and hands it on before ending; an independent owner is never adopted or removed. Recasting ends only the caster's own previous share, inside a paid delivery. Level-up isolation (below). | The production holder algorithm against a model of the native collection: untrained and pre-trained allies, two sources in both orders, different feats, an independent pick during a share, respec, a foreign capture, preview strip; the native capture reproduced as the failing baseline. | A real teamwork interaction with prerequisites and combat effect recorded; overlapping sources, expiry, dispel where native rules allow, death, respec and a cold reload. |

## Native contracts and event map (installed Assembly-CSharp 2.1.7b, SHA-256 `3b6450ff...5afb`)

- Teamwork components test the ally with `Descriptor.HasFact(featBlueprint)` or the owner's Solo Tactics flag (`BackToBack`, `OutflankAttackBonus`, `PreciseStrike`, `CoordinatedManeuvers` and the others). A share therefore has to put the feat itself on the recipient.
- `FeatureCollection.AddFact` returns the existing feature for a held, non-parametrized feat and calls `AddRank`, which does nothing at `Blueprint.Ranks` (1 for every teamwork feat). `RemoveFact(Fact)` of a rank-1 feature removes it. The native share buffs, `AddFacts` and `AddFactsFromCaster` (used by the Vanguard and Tactical Leader Tactician blueprints), store whatever `AddFact` returned and remove it on deactivation: they adopt an ally's own permanent feat and delete it when the share ends, and two shares of one feat collapse into one fact that the first to end removes. Native `ShareFeaturesWithCompanion` has the same removal pattern. The native `AbilityShowIfCasterHasFact` accepts a feat from any source. None of these is used; only the Vanguard variants' list of teamwork feats is read.
- The eleven native teamwork feats, from the native Vanguard Tactician `00af3b5f43aa7ae4c87bcfe4e129f6e8` (owner's native catalog of 2.1.7b): Outflank, Tandem Trip, Coordinated Defense, Shielded Caster, Coordinated Maneuvers, Shake It Off, Seize the Moment, Precise Strike, Shield Wall, Back to Back and Allied Spellcaster. Registration resolves each feat through its variant's visibility component and refuses (nothing changed) if a variant is missing from the list, names a non-teamwork or multi-rank feat, or two name one feat. The first game run records the eleven feat identities in the registration log.
- Volley Fire is not part of the Tactician. The native base lists twelve variants, but its Volley Fire variant `53f4d8597163db24f8309462aadc4348` shows on `VolleyFireFeature` `c4b555225f565bb40a855c1bfeeff07e`, which has `Groups []` (not `TeamworkFeat`), `Ranks 1` and an `AuraFeatureComponent`, and is in no feat selection; the native TeamworkFeat selections `90b882830b3988446ae681c6596460cc` and `d87e2f6a9278ac04caeb0f93eff95fcb` list exactly the eleven above (extracted 2.1.7b blueprint dump, read-only). The base may keep listing the Volley Fire variant; registration does not read it. The three `Tactician.VolleyFire.*` identities stay in the table as reserved (retired, never reused, never registered).
- `LevelUpController`: a manual level-up builds its preview from a JSON copy (`RequestPreview` `0x0600283C`), applies actions to it, and `Commit` (`0x0600285D`) re-applies every action to the real unit through `ApplyLevelup` (`0x0600283A`), which re-checks each action against the real unit and drops an invalid one. An automatic level-up (`.ctor` `0x06002832` with `autoCommit`) applies its plan to the real unit inside the constructor. A live temporary feat would therefore block a permanent pick of the same feat or satisfy a prerequisite. Isolation: temporary facts are removed from each preview copy; on the real unit they are suspended for the duration of `ApplyLevelup` (Commit) or the automatic constructor and then resumed; Harmony12 has no finalizer, so a share also resumes on the unit's native `TurnOn` that follows Commit. After a level change the caster's shares of any pick it no longer earns are removed.
- `AbilityData.ActionType` is the blueprint's action unless an item, potion, Quicken or a free-action entry applies; the swift form is therefore its own ability. `IAbilityVisibilityProvider` filters variants in the action bar (`MechanicActionBarSlotAbility`, `ActionBarGroupSlot`).
- `GameHelper.IsUnitInRange(point, radius, checkLOS)` counts a unit when its distance to the point is within the radius plus its own footprint (`Corpulence`), with an optional line-of-sight check; native `AbilityTargetsAround` and area effects use the same footprint rule. The share uses it from the caster's position.
- Per-fact component state is saved by `Fact.PreSave` from `[JsonProperty]` fields only, with object references preserved by the save settings (`PreserveReferencesHandling.Objects`), as native `AddFacts` relies on. `PostLoad` drops a carried reference whose fact is gone.

## Kingmaker adaptations and decisions

- **See and hear.** Kingmaker has no deafness condition. A recipient must be conscious, not blinded, able to see an invisible caster (See Invisibility) and have native line of sight. No new visibility model.
- **Recipients.** Allies other than the caster (the caster already holds an earned feat). Pets, mounts and allied companions are ordinary recipients. Snapshot at delivery; later movement changes nothing.
- **Range.** The native footprint helper from the caster's centre, as native area abilities measure.
- **Pick exhaustion.** The selection is obligatory, like the order choice. A character who already holds every legal teamwork feat at 9 or 17 is a recorded limit.
- **Older hidden checkpoints.** A Cavalier saved before Sprint 03 never received the level 1 tier. No migration grants it or chooses a feat for an existing character. Its saved identities still resolve. What it receives at its next level 9 or 17 is checked on an older checkpoint in game and recorded.
- **Gendarme.** The three tier features and the three selection entries are the removable chain for Sprint 04.

## Capacity

The integrated DLL left 43,520 bytes. Two diagnostic anonymous types with 222 and 212 members (the movement telemetry sample and movement row evidence) were converted to named classes of public object fields in the original order (`b8821363`, DLL 10,276,352 bytes). `Test-DiagnosticRecordShapes.ps1` checks the compiled member names and order against the `fe2da726` anonymous types and the serializer equivalence under both writers' settings. Independent review accepted it with two low findings: the shape gate runs only when selected (it is included in every Sprint 03 Candidate selection) and the serializer check covers value categories rather than the real records (accepted on the contract argument). The Tactician production code adds 38,400 bytes (10,314,752).

## Independent review

| Round | Subject | Verdict | Disposition |
| --- | --- | --- | --- |
| R1 | `b8821363` capacity | Accept with two low findings | Shape gate added to every Sprint 03 Candidate selection; serializer category coverage accepted on the contract argument. |
| R2 | `b7a13c9b` Tactician | Reject (one high, two medium, five low) | Corrected in `eb2ae054`, below. |
| R3 | `eb2ae054` corrections | Accept with findings | Residual limits recorded below. |
| R4 | `d7fb4d85` live driver, registration and reader (pre-live) | Reject (one blocker, two high, four medium, five low); no safety concern | Corrected before any launch: hires admitted by a Tactician-specific admission with their own level ceilings (the shared level and pet helpers refused them); refused-cast reading uses the native command result (native marks a refused command as acted); the main character placed beyond 30 ft and every share expired before the finish; waits bounded by game time; the swift rest recorded; every share in the area recorded and recipients re-derived from native facts; expiry order and carrier transfer checked; held pause; 1 m boundary margins; AI and auto-level restoration recorded. |
| R5 | `d5b1acd3` R4 corrections | Accept with four low findings, all failing closed | Corrected before packaging: the main character placed at any walkable point beyond the range plus its footprint plus 4 m; the expiry wait capped at 150 real seconds (an 81-second swift share); a refused cast must finish with the native `Fail` (an interrupted one is inconclusive and fails); every swift recipient that lacked the feat before the cast must lack it at the end. The Candidate gate started on `d5b1acd3` was superseded (the worktree was edited while it ran) and is not used as qualification. |

R2 findings and corrections (`eb2ae054`):

- **High.** `Player.RespecCompanion` (`0x06000DE7`) copies every feature of the old unit without a source progression, class, race or item and not a class feature into the new unit. A share's created fact matched, so a respec during a share would have kept the feat for good. The unit's shares are now suspended for the duration of that synchronous call.
- **Medium.** Another grant that asks the native collection for a feat a share created receives that same fact (a story `AddFact` action, `AddFeatureOnApply`, `AddUnitFeatureEquipment`, another mod's `AddFactsFromCaster`). A postfix on `FeatureCollection.AddFact` (`0x06001E3B`) now hands ownership to that grant: the share stops carrying it and never removes it; if the grant later removes it while the share lasts, the share recreates its own.
- **Medium.** A suspension left behind by a throw (Harmony12 has no finalizer) could never be cleared. Suspensions are now tagged with the frame; a stale one is repaired at the next level-up start, the next suspension or the share's `TurnOn`.
- **Low.** Recipients are decided before the previous share ends; only the caster's allies are recipients (not neutral units); a unit without a view is out of range; after every level change or respec, every share whose caster is gone or no longer earns its feat ends (the respec replaces the caster's data in the same unit object); a malformed native Vanguard list no longer refuses registration but leaves that feat unoffered and refuses publication, so saves that name the class load.

Known limits after R3:

- A source that adds a teamwork feat only when it is absent (native `AddTemporaryFeat`, `AddFeatureToCompanion`, `ShareFeaturesWithCompanion`) adds nothing while a share's fact exists, so when the share ends that source lacks the feat until its next activation or `TurnOn`.
- A holder suspended by a level-up that threw recovers its fact at the next `TurnOn` or suspension of that unit, possibly not before its share expires.
- If every native teamwork feat were missing, an existing Cavalier's obligatory Tactician selection would have no option; the class is then not offered.
- Older hidden Cavaliers (above level 1 before Sprint 03) never received the level 1 tier or its pool: at 9 they receive a swift form without uses. Hidden class only; recorded, no migration.

## Stable-session protection

Every declared Sprint 03 live run carries the stable-session protection (the Strike guard; 45 minutes as Pro carried it over, lowered to 5 minutes by the owner on 17 December 2026 at about 23:05 UTC): `Get-KmcSprint03StableAttempts` lists the four Tactician run IDs explicitly and case-sensitively, `Get-KmcStrikeSession` stamps any ID in either set, and the launcher compares the stamp at preflight, under the lock and immediately before the game starts. `Test-CavalierChallengeFixture.ps1` checks the exact mapping, a changed and a missing stamp for every Sprint 03 ID, and that an undeclared or differently-cased ID gets no stamp (it is also refused by the runtime protocol).

## Foundation producer ledger

The first package-matched WhatIf (`cav03-tactician-share-01`, 19:44 UTC) refused at cold-source admission: the read-only foundation `cav02-foundation-horse-01` completed its launch under the Sprint 02 ledger, and admission looked only in the current ledger. `Get-KmcCavalierProducerLedger` now names that one producer's declared ledger explicitly (case-sensitive), consulted only when the current ledger holds no entry for it; the single-completed-launch rule is unchanged and an entry in the current ledger stays decisive. `Test-CavalierIsolatedCreate.ps1` adds the admitted case and six refusals (failed, duplicate, absent ledger, ledger naming another budget, an undeclared producer, a failed current entry).

## Native attempts

| Ledger row | Run | Candidate | Result | Diagnosis and change |
| --- | --- | --- | --- | --- |
| 7 | `cav03-tactician-share-01` WhatIf | `c0429bab`, ZIP `0f4bd7a4...`, DLL `7799f828` | PASS (purity verified) | Earlier WhatIf on `8b49836c` refused at cold-source admission before any ledger entry (foundation ledger, corrected in `c0429bab`). |
| 8 | `cav03-tactician-share-01` live, batch `tactician1-20261217`, attempt 1 of 2 | same | FAIL at fixture stage 4: "Missing private hire authority"; Mods restored, save protection passed, profile settled | The launcher issues the lab-only publication authorization (needed to hire a Cavalier through the native level-up) only to a fixed scenario list; the Tactician scenarios were missing. Added both (`Test-CavalierIsolatedCreate.ps1` pin updated). The next attempt is a changed experiment. |
| 12 | `cav03-tactician-share-02` live, batch `tactician1-20261217`, attempt 2 of 2 | `2627ad42`, ZIP `83d9ae80...`, DLL `7799f828` | FAIL at fixture stage 4: "Guarded Tactician publication failed: ... VolleyFire variant does not name one rank-1 native teamwork feat"; Mods restored, save protection passed, `withdrawnExact` true | The native Vanguard Tactician lists twelve variants, but its Volley Fire variant names `VolleyFireFeature` (`Groups []`, `Ranks 1`, an `AuraFeatureComponent`, in no feat selection); the native TeamworkFeat selections list exactly the other eleven. The offline synthetic natives had modeled Volley Fire as a teamwork feat, which hid this. Change: the Tactician offers and shares exactly the eleven native teamwork feats; the Volley Fire identities become reserved; the synthetic library now models Volley Fire as native. Batch `tactician1` is exhausted; the next attempt is a new batch. |
| 20 | `cav03-tactician-share-03` live, batch `tactician2-20261217`, attempt 1 of 2 | `7903b192`, ZIP `0bcd8ed7...`, DLL `0e7997bc` | FAIL at fixture stage 4: "No walkable point at 11.044 m"; Mods restored, save protection passed, publication withdrawn exactly, auto-level and AI restored | First native confirmation of the eleven-feat registration: the class published privately, both L1 hires took a Tactician pick through the real level-up (native first legal pick: Tandem Trip, `d26eb8ab...`; the second hire the same feat through its own selection), pool 1 of 1 and the standard variant castable. The placement then demanded a walkable point within 0.2 m of an exact boundary distance in 16 bearings, which the hub lacks. Changed: every unit takes a distance band (boundary units 0.5 to 1.5 m inside or outside their footprint limit, near recipients with native line of sight, distinct radii), searched over 48 bearings from the caster and then from up to 48 nearby origins; the chosen origin, distances and origins tried are recorded (`layout`), and a layout that does not fit fails before the cast. After the pre-live review each band also starts at its own bearing and keeps 2 m from every chosen point, and an origin with a conscious ally outside the observed units within 30 ft plus 8 m is skipped (counts recorded). The Candidate of `4221e51c` was stopped and is void: the worktree was edited and rebuilt while it ran. |

Batch `tactician1-20261217` is exhausted (two attempts). The changed experiment (the eleven native teamwork feats) runs as batch `tactician2-20261217` under the newly declared runs `cav03-tactician-share-03` and `-04` (the readers, display plan, request reader, protocol and the 45-minute stable-session guard name them; `-05` is the refused negative case).

## Offline evidence so far

| Check | Result |
| --- | --- |
| Components (`KingmakerMountedCombat.Tests.exe`) | 1,677/0, including the bound grants, identities and Tactician rules |
| `Test-CavalierChassis.ps1` (direct) | 235/0 with the Vanguard (twelve variants, Volley Fire as native) and the eleven teamwork natives in the synthetic library |
| `Test-CavalierTactician.ps1` (direct) | 109/0 including 22 compiled registration and visibility checks (native Volley Fire shape publishes the eleven; Volley Fire never offered or shared) |
| `Test-DiagnosticRecordShapes.ps1` (direct) | 12/0 |

These are development runs outside the ledger. Qualification runs through `Test-Tiers.ps1` on the ledger.
