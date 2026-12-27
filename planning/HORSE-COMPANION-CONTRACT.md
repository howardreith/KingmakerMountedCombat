# Horse animal-companion contract

Superseding status (2026-08-27T23:34:08Z): `BLOCKED — CRITICAL` at lifecycle qualification, while real Ranger creation and persistent ownership are technically PASS. Exact dev.23 run `20260827T230400Z-horse-levelup-dev23-passA` passed registration `13/0` and reached Horse `21/1`: four native Ranger commits created and retained the exact Ranger-4/rank-1 Horse, reciprocal AddPet/SetMaster ownership, active Large HorseRiding view, direct control, stock movement, Bite/Hoof/Hoof, and exact RT/TB Bite chains. The sole failure is now event-backed: direct damage changed the exact Horse from `0` to `27` damage against `11` HP, but no exact `IUnitLifeStateChanged` `Conscious -> Unconscious|Dead` transition occurred during the 30-second death window. Recovery and respec removal were not reached and remain unqualified. This blocks the lifecycle contract without proving that ordinary combat death itself is broken. Exact external restoration passed before evidence read; the failed artifact is not installed. No further lifecycle cycle, mounted testing, Paladin work, or merge is authorized without new user direction.

Superseding status (2026-08-27T21:43:31Z): IN PROGRESS - dev.22 run `20260827T205200Z-horse-levelup-dev22-passB` again proves real Ranger-4/rank-1 creation, persistent reciprocal ownership, active Large HorseRiding view, direct control, stock movement, and exact RT/TB Bite chains, but remains restored `FAIL 34/1` because its later `IsConscious` poll never observed a non-conscious frame. That polling gate is non-authoritative: exact `UnitLifeController` publishes `IUnitLifeStateChanged` inside its tick, and existing credited native-incapacitation evidence proves recovery may complete before the next scenario update. Dev.23 observes the exact Horse event by reference, requires one exact `Conscious -> Unconscious|Dead` transition, rejects a conscious poll alone, then retains visible recovery, feature removal, exact orphan destruction, Ranger append restoration, and isolation gates. Production companion behavior is unchanged. One final clean event-backed run and later human disk save/reload remain required.

Superseding status (2026-08-27T19:58:00Z): IN PROGRESS - dev.21 run `20260827T192000Z-horse-levelup-dev21-passB` technically proves the real Ranger level-up now creates and retains the exact companion: native Ranger-4/rank-1 selection and commit, reciprocal ownership, active Large HorseRiding view, direct control, stock movement, correct natural topology, and exact RT/TB Bite chains all pass. Its historical `FAIL 34/1` occurs only because the single 180-second scenario clock preempts `AwaitDeath` one frame after lethal damage is applied; no death state was evaluated. Dev.22 preserves the pre-lifecycle budget and adds a separate 30-second fail-closed death/recovery/respec window so the already-required cleanup assertions can execute. One clean final unmounted run and later human disk save/reload remain required.

Superseding status (2026-08-27T18:22:00Z): IN PROGRESS - dev.20 real Ranger qualification `20260827T173700Z-horse-levelup-dev20-passB` is immutable restored `FAIL 19/1`. Four native commits selected the exact Horse and created the exact pet at Ranger 4/rank 1, but it vanished before stable view spawn. Native `LevelUpController.Commit` turns the owner off/on after applying level-up; stock `AddPet` preserves its temporarily masterless pet for reattachment, whereas KMC's immediate orphan cleanup destroyed it during deactivation. Dev.21 defers cleanup one frame and destroys only an exact live KMC Horse that remains masterless and is no longer the former owner's reciprocal pet. This preserves native level-up reattachment while retaining exact respec/removal cleanup. Full unmounted runtime qualification and later human save/reload remain required.

Superseding status (2026-08-27T16:01:32Z): IN PROGRESS - dev.19 is immutable restored `FAIL 4/14` because its new dual-array hardening required the non-authoritative live `Features` field to equal the seven-entry Items surface; registration stopped before level-up. Installed `BlueprintFeatureSelection.Items` enumerates `AllFeatures`. Dev.20 therefore leaves `Features` reference/content untouched, leases only exact seven-entry `AllFeatures`, and retains canonical list+dictionary registration, `DlcType.None`, explicit Horse labeling, native AddPet, Ranger-4 rank-1/pet-level-2 semantics, and one eligible Items entry. Offline gates pass; one clean unmounted qualification and later human save/reload remain required.

Superseding status (2026-08-27T14:16:40Z): IN PROGRESS - dev.17 failed the human Ranger-creation gate and is withdrawn as a current artifact. Exact dev.18 native observation `20260827T123600Z-horse-levelup-dev18-observation` proves four real Ranger commits select the nested Horse feature and immediately create the exact pet, but remains historical `FAIL 17/2` because the diagnostic incorrectly expected rank 4 and queried selection records at total character level. The exact Ranger-4 contract is selection level 4, effective companion rank 1, native pet target level 2 (or exact target-XP handoff), and no rank-4 upgrade. Dev.19 makes canonical list+dictionary registration, coherent `Features`+`AllFeatures` leases, base-game DLC entitlement, explicit `Animal Companion — Horse` labeling, and exact activation telemetry. Offline gates pass; one clean unmounted-only qualification and later human save/reload remain required.

Final superseding status (2026-08-27T03:40:27Z): PASS (technical) - exact dev.17 aggregate `20260827T014000Z-horse-mounted-dev17-passF` passes in-game registration `13/0` and horse behavior `38/0`, with independent audit-before-read restoration. The run proves the KMC blueprint trio, Ranger `7->8->7->8` transaction, creation, reciprocal ownership, direct control, Large HorseRiding view, native manual-leveling XP handoff without duplicate progression, selection, stock movement, Bite/Hoof/Hoof topology, exact RT/TB Bite chains, death/recovery, respec removal, cleanup, and non-horse isolation. Actual disk save/reload remains human-gated under the guarded harness safety policy; respec-before-uninstall remains mandatory for any save that selected the KMC horse.

Superseding status (2026-08-26T22:58:55Z): PASS (production topology and RT/TB runtime) - dev.15 again proves the exact companion creation, ownership, progression handoff, control, movement, Bite/Hoof/Hoof topology, and RT/TB Bite chains. It also advances the aggregate through mounted RT/TB movement. Its later restored `FAIL 41/1` is confined to a Rider-primary diagnostic click while native post-TB mode remained `Pause`; it is not a companion failure. Dev.16 changes only that diagnostic transition and leaves the production companion contract unchanged. Death/recovery/respec remain pending the continued aggregate.

Superseding status (2026-08-26T21:30:54Z): PASS (production topology and RT/TB runtime) - dev.14 again proves the exact companion registration, progression handoff, control, movement, Bite/Hoof/Hoof topology, and one exact RT and TB Bite chain. Its later restored `FAIL 33/1` is confined to the mounted aggregate's scenario-owned post-TB Pause boundary before remount; it is not a companion failure. Dev.15 changes only that diagnostic transition and leaves the production companion contract unchanged. Death/recovery/respec and mounted rows remain pending the single final aggregate.

Superseding status (2026-08-26T20:02:37Z): PASS (production topology, RT/TB runtime) - dev.13 proves exact stock RT and TB Bite chains, one attack/roll/damage each, zero unexpected pair attacks, and zero post-dispatch turn restarts. Its later aggregate failure is a guarded-scenario ordering defect at target-selected Mount, not a companion failure. Dev.14 waits for exact production exploration admission before proceeding to the remaining mounted and lifecycle rows. Production companion and Mammoth behavior remain unchanged.

Superseding status (2026-08-26T15:03:02Z): PASS (production topology, partial runtime) - dev.10 proves the complete TB readiness and exact Standard-slot admission boundary but remains historical restored `FAIL 32/1` because Kingmaker's preexisting queued next-unit handoff replaced the first public diagnostic horse turn before the Bite started. Exact installed `CombatController` code confirms that `StartTurn` does not clear `m_NextUnit`. Dev.11 changes only the guarded scenario: it requires two-frame exact horse-turn stability and performs at most one public reassertion after an observed replacement. It neither accesses nor mutates private turn state. Production horse and Mammoth behavior remain unchanged; one clean aggregate still gates mounted-profile admission.

Superseding status (2026-08-26T13:18:19Z): PASS (production topology, partial runtime) - credited dev.9 run `20260826T124422Z-horse-companion-unmounted-dev9-passI` passes registration `13/0` and unmounted RT/progression/movement/ownership/cleanup `18/1`; its only failure is a zero-rule TB Bite submitted on the first merely admissible native turn frame. The TB leaf must follow the already-qualified combat readiness contract: exact horse turn, Preparing/Acting admission, empty command surface after native `StartTurn` preparation, available Standard action, conscious target, attack eligibility, unpaused game, idle hands, and no scheduled equipment update. It must not issue a second blanket `InterruptAll` after native turn preparation. The exact player-created single Bite must own the horse Standard slot, finish successfully, and retain exact `1 attack / 1 roll / 1 damage`, at least one forced D20, and zero unexpected pair attacks. Failure evidence must preserve bounded dispatch/terminal command state. This is a guarded-scenario repair only; production horse and Mammoth behavior remain unchanged.

Superseding status (2026-08-26T11:20:50Z): PASS (production topology, partial runtime) - dev.8 proves reference-identical Standard ownership and one exact RT Bite/roll/damage chain. Its remaining compound failure came from requiring exactly one D20 rule event, contrary to credited stock critical evidence. Dev.9 requires at least one forced D20, serializes RT/TB forced-roll and unexpected-pair counters, and retains exact rule cardinality plus zero duplicates. Production horse behavior is unchanged; TB attack/death/respec remain uncredited pending one clean aggregate.

Superseding status (2026-08-26T09:47:04Z): PASS (production topology, partial runtime) - dev.7 establishes native same-target command merging as a guarded-scenario identity defect. Dev.8 clears only the temporary horse's commands at explicit RT/TB test dispatch and requires exact player-command admission. Production horse behavior is unchanged; combat/death/respec remain uncredited pending one clean aggregate.

Superseding status (2026-08-26T08:08:44Z): PASS (production topology, partial runtime) - dev.6 proves exact Bite/Hoof/Hoof enumeration and every prior unmounted gate. Its first stock RT Bite remained preterminal to the old deadline; dev.7 observes the exact native start/approach boundary without changing production behavior. Combat/death/respec remain uncredited pending that bounded result.

Superseding status (2026-08-26T06:33:22Z): PASS (offline repair) - dev.5 reached combat and exposed one duplicate Bite from the obsolete hands-enabled body. Dev.6 follows the credited native horse's disabled-hands contract and orders natural limbs Bite/Hoof/Hoof; one clean aggregate remains required.

Superseding status (2026-08-26T05:10:00Z): PASS (partial runtime) - dev.4 proves exact native XP handoff, zero duplicate update, creation/ownership/control, selection, view/stats, and stock movement. Combat/death/respec remain uncredited after a later diagnostic-target geometry failure; dev.5 repairs that guarded test only.

Superseding status (2026-08-26T03:40:00Z): PASS (offline) - native progression means committed target class level or exact target-XP handoff for manual companion leveling; one dev.4 runtime aggregate remains required.

Superseding status (2026-08-25T21:29:32Z): PASS — construction and unmounted runtime contracts implemented; live aggregate qualification remains required.

Status: PASS - production construction and bounded runtime qualification complete; human save/load review required

Date: 2026-08-25

## Owned blueprint identities

The following deterministic KMC identities are reserved. Runtime registration must fail closed if any GUID already resolves to a non-identical blueprint.

| Blueprint | KMC asset GUID |
|---|---|
| `AnimalCompanionUnitHorse` | `4016c7db400ab721ff125aef9e65e202` |
| `AnimalCompanionFeatureHorse` | `7db7c50677e39f09feef56f3831fc723` |
| `AnimalCompanionUpgradeHorse` | `98e651899e6278d938de77af1d69bd32` |

These are runtime blueprints owned by KMC. They are not copied native GUIDs and do not overwrite stock objects.

## Construction seam

Exact Kingmaker 2.1.7b contracts:

- `ResourcesLibrary.LibraryObject.GetAllBlueprints()` and `BlueprintsByAssetId` are the canonical loaded library surfaces; every KMC definition must occur exactly once by reference and GUID in both.
- `BlueprintScriptableObject.AssetGuid` and `ComponentsArray` are writable runtime surfaces.
- `BlueprintFeatureSelection.Items` filters `AllFeatures` through `IsDlcAvailable()`. The live `Features` field is a distinct non-authoritative surface and is left reference/content untouched. KMC owns one compare-before-restore append lease on exact seven-entry `AllFeatures`, while KMC-owned features use base-game `DlcType.None`.
- native `AddPet` owns spawn, reciprocal `SetMaster`, party event delivery, rank-to-level mapping, upgrade-level application, area-load recovery, and feature deactivation cleanup.
- `AddClassLevels` applies the animal-companion class progression and can level an existing pet when `AddPet.TryUpdatePet` advances it.
- `UnitDescriptor.SetMaster` establishes the reciprocal master/pet link, copies group/faction control, updates unit grouping, and supplies pet identity used by party/selection/save systems.

Implementation must use those native seams. Harmony/UMM callbacks may schedule registration, but blueprint construction and validation belong in a dedicated service. No persistent mounted relationship is added.

## Resolved construction inputs

The credited audit `20260825T180000Z-horse-native-asset-audit-repair-passB` binds:

1. `AnimalCompanionSelectionRanger` GUID `ee63330662126374e8785cc901941ac7`, whose exact seven pre-KMC options are Empty, Dog, Ekun, Elk, Leopard, Monitor, and Wolf;
2. stock Mammoth feature/unit/upgrade `6adc3aab7cde56b40aa189a797254271` / `e7aa96d15a45238438ae4cfb476f6bb9` / `6a23d16a4476af644af89d91f9f96790` and its `AddPet` rank `1670990255e4fe948a863bafd5dbda5d`, upgrade level `7`;
3. Dog as a Ranger-present rank-4 companion baseline: feature/unit/upgrade `f894e003d31461f48a02f5caec4e3359` / `918939943bf32ba4a95470ea696c2ba5` / `9763e77bfdcd32541848a9095ac53455`;
4. native `CR1_HorseRiding` Large view/stats/body/movement/rig contract, including `Chest` and both stirrups;
5. all three reserved KMC GUIDs as unclaimed across the initialized 104,660-blueprint library;
6. the save consequence below: a selected KMC companion is persistent content even though mounting remains transient.

Production construction may now begin. It must still fail closed if any exact lookup changes at runtime, and runtime evidence—not construction or compilation—must qualify creation, progression, lifecycle, and uninstall guidance.

## Product behavior

The horse must be Large, player-controlled through ordinary pet ownership, and fully usable unmounted. It receives its own natural attacks and resource/action ledgers. The Ranger owner receives exactly one companion through the stock `AddPet` relationship; the new option does not remove, reorder unnecessarily, or mutate existing options.

The initial mechanical profile must be evidence-derived from a working native animal companion and the native horse prototype. Blind field cloning is forbidden. Fields intentionally shared by reference must be listed; mutable arrays/components owned by KMC must be copied before modification.

## Progression and lifecycle gates

- creation at the Ranger companion-selection level;
- rank-to-pet-level mapping identical to the native `AddPet` contract;
- correct animal-companion class, BAB/saves/skills/feats, natural armor, ability scores, speed, and upgrade threshold;
- exact `SetMaster`, party list, selection, portrait, and group behavior;
- RT and TB movement and bite/hoof attack coverage while unmounted;
- death, resurrection/recovery, owner death, party removal, respec, save/load, and area transitions;
- KMC disable/uninstall behavior with no mounted residue and an honest save-compatibility policy;
- no effect on another Ranger companion choice, non-Ranger companions, or non-horse units.

Save truth: a selected KMC companion blueprint is necessarily referenced by the save. Therefore "uninstall behavior" cannot truthfully promise that the save remains valid after removing the defining mod. The implementation must fail clearly, never leave a partially registered blueprint set, and document that users must respec away from the KMC horse before uninstalling. This persistence decision is confined to the companion itself; the mounted relationship remains transient.

## Ranger integration transaction

Registration must snapshot the exact stock selection array and append the horse feature once. Disable/unload may restore the exact in-process array only when it is still the KMC-produced value; it must not overwrite later changes by another mod. Duplicate registration is idempotent. A collision, missing stock contract, or third-party mutation ambiguity is a hard failure, not permission to replace the selection. Since 26 December 2026 the snapshot may hold sound companions of other mods behind the exact base list ([rule](../docs/RANGER-LIST-OTHER-MODS.md)).

## Implemented production checkpoint

Version `0.1.0-phase3b-dev.11` contains the construction and current unmounted-runtime contracts behind `HorseCompanionBlueprintService`:

- original KMC unit/feature/upgrade definitions with the reserved GUIDs above;
- exact native `CR1_HorseRiding` prefab/visual/speed and a proven stock companion class;
- explicit Large size and base ability scores `16/13/15/2/12/6`;
- the exact native no-hands animal topology with null hand fallbacks and ordered natural limbs `[Bite1d4, Hoof1d4, Hoof1d4]`; stock single attack therefore selects Bite and stock full attack enumerates each intended limb once;
- stock `AddPet` with exact `AnimalCompanionRank` and a KMC-owned rank-4 upgrade containing only racial `+2 Strength` and `+2 Constitution`;
- exact zero-level blueprint bootstrap parity with the stock Mammoth and Dog, followed by native `AddPet` rank-to-level application after spawn;
- exact native progression recognition for either committed target class level or exact `XPTable.GetBonus(targetLevel)` settlement ready for manual companion leveling;
- one bounded deferred invocation of the exact native `AddPet.TryUpdatePet` only when the exact owned KMC horse has neither settlement and no `DefaultBuildData` context exists; a second attempt, another pet, ambiguous ownership, exact XP settlement, or an already synchronized horse is rejected;
- a narrow `HorseCompanionAddPet` deactivation extension that first invokes stock master removal and then destroys only the exact KMC horse, preventing respec orphan residue;
- four KMC-owned localization keys and a native/fallback Kingmaker icon;
- a reference-exact, append-only Ranger selection lease with compare-before-restore semantics.

Exact installed Call of the Wild SHA-256 `4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915` establishes why target XP is a valid native outcome: its animal-companion prefix sets `Progression.Experience` to the stock XP-table target, raises the native gain-experience event, applies the upgrade, and preserves manual player level-up rather than committing levels synchronously. KMC does not depend on or patch Call of the Wild and never directly mutates progression state.

The current offline contract is `PASS`: source `21/0`, Release, component `251/0`, visual/source-order `17/0`, harness `231/0`, assembly `349/0` (`325` Kingmaker + `24` Wrath), PowerShell parser `26/0`, JSON parser `7/0`, diff, and prohibited-payload validation. Historical dev.2 through dev.10 aggregate evidence remains immutable and uncredited; each passed exact restoration and progressively established progression, movement, target, natural-attack, RT attack, and TB admission boundaries. One clean dev.11 aggregate remains required; actual disk save/reload stays human-gated under the guarded harness's crash-safe save restriction.
