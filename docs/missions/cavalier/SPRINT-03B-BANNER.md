# Sprint 03B · Banner and Greater Banner

Branch `codex/kmc-cav-03-banner`, developed from the 03A review head `8b49836c` and kept current by merging each later 03A head (last: `7903b192`). When 03A is frozen its final reviewed source H is merged here, the draft PR targets `codex/kmc-cav-03-tactician`, and the merge base is verified to equal H. Developer: Claude, under the owner's manual charter workflow (no controller profile; independent local review). The class stays hidden. No merge, tag, release, version change or installation.

## Contract map

| ID | Production | Focused (offline) | Native |
| --- | --- | --- | --- |
| C03B-1 | `Banner.Feature` at Cavalier 5 (not 4), `GreaterBanner.Feature` at 14. Morale +2/+3/+4/+5 on saves against fear and +1/+2/+3/+4 on charge attack rolls at 5/10/15/20; from 14 a separate +2 morale on saves against charm or compulsion, read from the source's actual Greater Banner feature (an archetype may remove it). One save gets one morale value: the two terms share the morale descriptor, so the native rule applies the higher once. | Every level's values; L4/L5 and L13/L14; the combined fear+compulsion save; unrelated saves, maneuvers, ordinary attacks and a hostile get nothing; registration shape and the level entries. | Hired L5 and L20 Cavaliers through the real level-up path; Will saves through native rules with fear, charm, compulsion and combined descriptor contexts; attack rolls with and without `IsCharge` and as attacks of opportunity. |
| C03B-2 | A native 60-ft cylinder area effect (`Banner.Area`) spawned by the aura buff (`Banner.AuraBuff`, granted by the feature through `AuraFeatureComponent`, which removes it while the source is unconscious or dead). Members are the source's allies (`ContextConditionIsAlly`, the source included) by native area membership (2D distance within the radius plus the member's footprint, native line of sight). The bonus re-checks per rule: no benefit while the member is blinded, while the source is asleep or has the Unconscious condition, or when the source is invisible to a member without See Invisibility. Works on foot or mounted. | Membership conditions; two Banners of different strength give the stronger once and the weaker returns when it leaves (native morale non-stacking); a stronger existing morale bonus is kept. | Seven phases: one Banner, two Banners, the stronger leaving, a blinded member, a sleeping source (injected and released), re-entry, Greater Banner on a combined save; positions just inside, on and just outside 60 ft with the native area's own member list recorded beside `IsUnitInRange`. |
| C03B-3 | `CavalierBannerBonus` adds the charge term inside `RuleAttackRoll` when `RuleAttackWithWeapon.IsCharge` is set (native and the KMC paired charge both set it), as a temporary modifier of that roll only, so an on-hit maneuver of the same attack never sees it. | Charge scoping, attack-of-opportunity refusal, cleanup and no duplicate listeners in the compiled probe. | Stock, Cavalier and Banner attribution on a mounted Cavalier's charge and an ordinary ally's charge under the same Banner; later attacks, a cancelled charge, area exit, reload, death, removal and retraining. |

## Native facts used

- `RuleSavingThrow.OnTrigger` reads the stat after the before-trigger handlers, so the Banner's temporary morale modifiers count; morale is not in the native stacking descriptors. The battle log skips automatically passed saves.
- With `IgnoreConcealment` and no miss chance, `RuleCalculateAttackBonus` always runs and its additional bonus (with temporary modifiers) enters the attack bonus. An untriggered `RuleAttackWithWeapon` deals no damage and provokes nothing.
- Area membership uses `ScriptZoneCylinder` (2D distance within radius plus corpulence) and the same line-of-sight geometry as `CheckLOS`. Candidates are gathered from a sparse grid in 10-ft cells over a square of half-width equal to the radius, so a large unit just inside the footprint limit near a world axis may be missed; the live driver places its boundary unit about 30 degrees off the axes and records the native member list.
- A sleeping source keeps its aura (`AuraFeatureComponent` reacts only to life state); the bonus refuses it per rule.
- Kingmaker has no deafness condition.

## Kingmaker adaptations and decisions

- **No ring.** Kingmaker 2.1.7b has no native 60-ft area ring. The first design borrowed the ring of the native Aura of Greater Courage area; the extracted 2.1.7b blueprint dump shows that area has none (`Fx` NULL), and the native aura rings are 20 or 30 ft, which would misstate the range. The Banner draws no ring; members show the Banner effect's icon (`30ce19d2`).
- **Allies.** Allied non-player NPCs that are not in the player's faction fail `IsAlly` and get nothing (recorded limit).
- **Older hidden Cavaliers.** A Cavalier saved before Sprint 03 is not migrated; it receives the Banner when it next reaches level 5 through a level-up.

## Live observation driver

Scenario `cavalier-banner-aura` (runs `cav03-banner-aura-01`, `-02`) on the read-only Sprint 02 foundation, through the guarded launcher with the lab-only hire authorization, the post-completion withdrawal retry and the 45-minute stable-session guard. All placement points are searched and recorded before any hire (`geometry.fits`); probes are unregistered diagnostic abilities named `KMC_Lab_BannerProbe`; any unit carrying a lasting-effect handler a probe could fire (self-dispelling `ModifyD20`, `AddTargetBeforeAttackRollTrigger`, `AddFallProneTrigger`) is skipped and recorded. Injected conditions are removed and verified before release; the prone side effect of the injected sleep is recorded and awaited. Reader `Assert-KmcCavalierBannerEvidence` (`scripts/runtime/CavalierBanner.ps1`) derives every expected value itself from recorded levels, descriptors, existing morale and the attack-bonus floor; self-test `scripts/Test-CavalierBannerReader.ps1` (56 checks, including seven mutations that each fail by their named check). Independent pre-live review: accepted with findings (two medium, six low), all corrected before commit.

## Offline evidence so far

| Commit | Check | Result |
| --- | --- | --- |
| `0327c7ba` | Windows Candidate, ledger `cavalier-sprint03-20261217` row 17 (Sprint 03 focused selections plus `Test-CavalierBanner.ps1` and `Test-CavalierBannerReader.ps1`) | 24/24 in 10.76 minutes; DLL `b035e675...`, 10,378,240 bytes (107,520 below 10 MiB) |
| `25037e8a` | components; Banner; Tactician; chassis; Banner and Tactician readers | 1678/0; 76/0; 109/0; 237/0; 56; 87 |

## Native attempts

None yet.

## Process note

The merge commit `85dbe078` was committed with conflict markers in `tests/CavalierProgressionTableTests.cs` because a chained command committed after the resolver had failed; `25037e8a` completes the resolution (not pushed in between; no history rewritten). Later merges commit only after a marker scan.
