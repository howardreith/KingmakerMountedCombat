# Cavalier Sprint 01B: bond (handoff)

Charter: `docs/missions/cavalier/Kingmaker-Cavalier-Charter.md` (revision 1, draft PR #90), Sprint 01, child `bond`, acceptance
IDs C01B-1 to C01B-3. Stacked on the chassis (draft PR #91): branch `codex/kmc-cav-01-bond` starts at the chassis's reviewed
source commit H and its draft PR targets `codex/kmc-cav-01-chassis` (archive commit A). The H and A identities are recorded in
the chassis handoff (`SPRINT-01-CHASSIS.md`, "Finalization"). Process and owner decisions are the chassis's (contracts from
the charter, direct Codex review, budget `cavalier-sprint01-20261212`).

## What the bond delivers

- `src/KingmakerMountedCombat/Domain/CavalierBondPolicy.cs`: one effective companion rank per Cavalier level (the bond
  choice gives level 1, the bond progression one per level 2 to 20), added to the Paladin's Divine Mount ranks and any other
  contributor on the same native rank, capped by the native mapping (rank 20, 16 Hit Dice); the choices per order and
  existing companion; who can ride what.
- `src/KingmakerMountedCombat/Integration/CavalierBondBlueprints.cs`: the bond graph, built in the same registration
  transaction as the chassis.
  - Each order's own level 1 entry holds its bond choice, so the order is resolved before the companion inside the same
    native level-up: the native `SelectFeature` applies a chosen progression's level 1 entry (`LevelUpHelper.UpdateProgression`,
    installed 2.1.7b), and changing the order in the preview takes the child choice with it.
  - Sword, Lion, Cockatrice, Shroud and Flame: `CavalierMountSelection` = continue the current companion (needs one) or the
    KMC Horse (needs none). Paw: `CavalierPawMountSelection` = continue the KMC Riding Dog (needs exactly that companion) or
    the KMC Riding Dog (needs none). Each case has exactly one legal choice, so nothing is replaced, duplicated or traded.
  - Order of the Paw itself is refused before commit to a character whose companion is anything but the KMC Riding Dog
    (its own or the Divine Mount's); the other orders stay open.
  - The choice adds one native `AnimalCompanionRank` and the bond progression; the stock Ranger selection's owner and pet
    benefits are copied as the Divine Mount copies them.
  - The continue choice says before commit that Mounted Combat seats a rider only on its Horse, its Riding Dog (Small riders)
    or a supported Mammoth; another companion still advances.
- `HorseCompanionBlueprintService.CavalierBond.cs`: the Cavalier companion features join the Horse service's synchronization
  sources (deferred `AddPet` progression: six sources now) and the stock pet-benefit sync, and Call of the Wild's mixed-class
  companion list (the exact lease is rebuilt from the same original with the two Cavalier companions appended, applied or
  withdrawn as found; drift by another mod is reported and not overwritten).
- The Cavalier is offered only when the Horse service has registered its Horse and Riding Dog (no order is offered without its
  companion); without them the graph still registers, so a saved Cavalier who continued a stock companion loads (one who took
  the missing KMC mount names its absent blueprint, as the KMC companion itself is absent; later rounds, see "Reviews").
- Removal: the serialized guard and the live scan name every active Cavalier identity, the bond's included, for any
  character the scan reaches (benched companions' owners too, through `Player.AllCharacters`).

## Evidence by acceptance ID (offline)

Gate: `scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-CavalierBond.ps1, Test-CavalierChassis.ps1,
Test-PersistenceContracts.ps1, Test-PostLoadViewReadinessContracts.ps1, Test-MountedShieldSelectionRollback.ps1`
(results in "Reviews"). `Test-CavalierBond.ps1` runs the compiled builder on genuine Kingmaker objects and decides every
case with the native `PrerequisitePet`, `PrerequisiteFeature` and the bond's companion rule on characters owning real
companion facts (KMC `HorseCompanionAddPet` and native `AddPet`).

- **C01B-1**: each bond choice adds exactly one native rank and the bond progression; the progression adds one rank at each
  Cavalier level 2 to 20, counted by Cavalier levels only. Cavalier 1, 4 and 20 give rank 1, 4 and 20 and 2, 4 and 16 Hit
  Dice through the product's own rank mapping. Paladin 5 plus Cavalier 1 gives rank 6 in either order; Paladin 4 adds
  nothing; the cap holds (rank 20, 16 Hit Dice). Both companions read the same native rank the bond adds; no Cavalier
  blueprint has more than one rank. Component tests check every level and the mixed cases.
- **C01B-2**: Paw accepts a fresh halfling and a halfling continuing the KMC Riding Dog (its own or the Divine Mount's), and
  refuses a halfling with the Horse, a stock Dog or another companion; the other five orders stay open for all of them.
  Paw without a companion offers only the new Riding Dog; with the Riding Dog only continuing it. Another order without a
  companion offers only the Horse; with any companion only continuing it. The continue choice states the riding limits.
- **C01B-3**: the class holds no bond choice of its own (each order resolves its own); the serialized removal scan names
  every bond identity; the live scan reports an unmounted Cavalier's class, order and bond facts with no pair present, and
  a character without Cavalier content stays clean; the mixed-class list gains the two Cavalier companions after the
  existing KMC ones and still withdraws to its exact original; a drifted list is reported and kept; without the KMC Riding
  Dog (or the KMC Horse) the Cavalier still registers, so a saved Cavalier who continued a stock companion loads; a saved
  Cavalier who took that missing KMC mount names its absent `Bond.RidingDog` or `Bond.Horse` (as the KMC companion itself
  is absent); the missing mount and the class are not offered (later rounds; see "Reviews").

## Not verified (native or human)

No game run (no qualified disposable KMC fixture on this machine; the installed game holds the owner's playthrough). Pending
native observations: the order-before-companion flow in the level-up preview (choose, switch and back out of an order; the
child choice follows); pet creation, advancement at levels 1, 4 and 20 and with Paladin 5 in both orders; a respec; death and
recovery of the companion; a save and cold load of the pair through the production persistence; Call of the Wild's
mixed-class route; removal preparation with a Cavalier present.

Also pending from the review (native, or declined as recorded in "Reviews"): the removal path's enumeration of benched owners
and of save members (round 9 S5); the builder's preview identity (`LevelUpController.Preview`/`Unit`) as the native builder
really holds it (rounds 12 and 13); the shared stock benefit staying on the pet after a real bond withdrawal (round 12 S7);
removal of a sole-grantor benefit while a save worker runs (round 13 B1, the native AddFeatureToCompanion has the same
window); same-library reinitialization of the companion service (round 12 S6, refused when explicitly faulted since round
13); and the round 14 findings left open below.

## Owner playtest (when a disposable save or the private publication is available)

1. With the private publication (test registration) active, create a human Cavalier of the Lion: one order choice, then the
   mount choice offering only the Horse. Commit; the Horse appears at 2 Hit Dice.
2. Create a halfling of the Paw: only the Riding Dog. A halfling who already has the Horse cannot pick Paw (tooltip: "No
   animal companion, or the riding dog"); Lion stays open and continues the Horse.
3. Level a Paladin 5 to Cavalier 1, and a Cavalier 1 to Paladin 5 (Divine Mount: keep the companion): the companion has
   rank 6 either way.
4. Switch the order in the level-up preview and back out: no second choice, no extra companion.
5. Save, quit, cold-load: one pair, the same companion, the same rank.

## Reviews

- Self-review gate on `79511d18` (implementation `f636d391`; budget `cavalier-sprint01-20261212`):
  `TIER FAST PASS=9 FAIL=0` (5.62 min): components 1639/0 (2 new bond cases), Validate-Source 154/0, bond 41/0 (including the
  chassis round 18 note: donors with a feat prerequisite or an empty `AddFacts` are offered), chassis 120/0, persistence
  contracts 228/0, post-load view readiness 38/0, selection rollback 68/0, tier selection 30/0 (the impact map gained the bond
  gate). Log `analysis-cache/cavalier-sprint01-20261212/bond-fast-79511d18.log`. Draft PR #92.
- **Codex round 1** on `b1f5c9d3` (13.0 min; lab `bond-codex-r01/`): CHANGES REQUIRED, 3 blocking, 8 should-fix. Corrections in
  `394a2265`:
  - B1 the bond's copied stock pet benefits use a new `CavalierPetBenefit`, which takes a benefit off the pet only when no
    other fact of the owner (a Ranger's or Druid's selection, the Divine Mount) grants the same one; the Horse service syncs it.
  - B2 continuing requires a companion whose source advances it by the native companion rank the bond adds (an Eidolon-like
    companion on another rank cannot be continued, and no Horse is added beside it).
  - B3 when the Divine Mount holds no lease of Call of the Wild's mixed-class list, the Cavalier leases that list itself (the
    KMC Horse and Riding Dog plus the Cavalier's two), and withdraws it exactly at teardown.
  - S4 companion sources that disagree (with each other or with the linked pet) admit neither Paw nor a continue choice.
  - S6 a missing KMC Riding Dog no longer stops registration (saved Cavaliers load): Paw then offers no new dog and the class
    is not offered (the offer gate's bond problems).
  - S7 the bond choices must honor prerequisites (adoption and the offer check it).
  - S8 the live removal scan also names a native fact whose recorded source is a Cavalier blueprint.
  - S9 a supported Mammoth seats Medium riders only: `CanRide` and the continue text say so.
  - Declined: S5 (a replaced blueprint library): the Horse service registers once per process and does not follow a library
    replacement either; the Cavalier's bond inputs come from it. S10 and S11 (order-dependent or repeated native grants, the
    preview's withdrawal of the child choice, reload through the production persistence): native behaviors, listed under
    "Not verified" and in the owner playtest; the offline gate checks the graph and arithmetic they rest on.
  Gate on `394a2265`: `TIER FAST PASS=8 FAIL=0` (0.51 min; bond 50/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0, selection rollback 68/0). Log `bond-fast-394a2265.log`.
- **Codex round 2** on `9fc83e0c` (14.9 min): CHANGES REQUIRED, 4 blocking, 5 should-fix. Corrections in `c97725b7`:
  - B1 a pet linked to the owner without a companion fact the bond can read (another provider's link) admits nothing: not
    Paw, not a continue choice, not a new Horse or Riding Dog (the new-mount choices now use the bond's own rule, which reads
    the linked pet, instead of the native `PrerequisitePet`, which reads only facts).
  - B2 `CavalierPetBenefit` records whether the bond added a benefit (a saved flag on the fact's component, as
    `DivineMountSmiteBonus` saves its target) and removes it only then, and only if no other source grants it.
  - B4 a refused or drifted Call of the Wild list (`CavalierBondFailure`) refuses the offer.
  - S5 the Cavalier's own list lease follows the services: appended while enabled, withdrawn on disable, released at teardown.
  - S6 Paw also requires the existing Riding Dog to be advanced by the native rank (otherwise its mandatory continue choice
    would be impossible).
  - S8 the Horse choice says Medium riders and halfling or gnome Small riders (the declared Small rigs).
  - S9 the gate pins the live synchronization lookup's call of `CavalierCompanionFact` (deferred `AddPet` progression).
  - Declined: B3 (saved Cavaliers when the Horse service's Riding Dog or Ranger lease faults). The Cavalier's mount bond
    depends on the Horse service; when that service faults, KMC reports it and existing saves with KMC companions are
    affected in the same way. A missing Riding Dog already keeps the class registered and unoffered; registering a
    dog-less `Bond.RidingDog` placeholder would hand saves a mount with no pet. S7 (a rank replaced in the same library): the
    Horse service holds the same captured rank and does not follow a mutation either.
  Gate on `c97725b7`: `TIER FAST PASS=8 FAIL=0` (0.55 min; bond 54/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-c97725b7.log`.
- **Codex round 3** on `6a75bab8` (12.2 min): CHANGES REQUIRED, 3 blocking, 6 should-fix. Corrections in `482d8358`:
  - B1 (supersedes round 2's B3 decline) when the Horse service faulted, the Cavalier service reads the native companion
    rank and the stock Ranger selection from the library itself and registers the graph without the missing KMC mounts, so
    a Cavalier who continued a stock companion still loads; no new Horse (or Riding Dog) is offered and the class is not
    offered.
  - B2 while the services are on, the offer also requires Call of the Wild's mixed-class list (when present) to hold the
    Cavalier companions, so a Divine Bond rollback or another mod's edit that removed them refuses the offer.
  - B3 the benefit flag now records the pet it was added to (its unique id); a replacement pet's own benefit is never
    removed.
  - S4 the Divine Mount no longer removes a pet benefit the owner's Cavalier bond also grants.
  - S5 more than one companion source is ambiguous (admits nothing), whatever species they name.
  - S6 the five non-Paw orders are refused before commit to a character whose companion Cavalier ranks cannot advance (the
    mandatory bond choice would otherwise be empty).
  - S7 the continue text names the Small riders the rigs support (halflings and gnomes).
  - S8 the gate checks that no bond choice leaf grants a rank of its own.
  - S9 the live synchronization lookup is exercised: an owner's Cavalier Horse is found once the bond is attached.
  Gate on `482d8358`: `TIER FAST PASS=8 FAIL=0` (0.81 min; bond 59/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-482d8358.log`.
- **Codex round 4** on `bca4ea5f` (16.9 min): CHANGES REQUIRED, 2 blocking, 7 should-fix. Corrections in `e5c3c218`:
  - B1 a pet link the bond cannot read (a `PetUniqueId` with no readable companion source, even while the pet is not
    resolved) admits nothing.
  - B2 when the Divine Bond's rollback restores Call of the Wild's mixed-class list, the Cavalier companions are listed again
    under the Cavalier's own lease, so an existing Cavalier's companion can still be advanced by a later class.
  - S3 the bond's Horse and Riding Dog choices keep the KMC companions' `ReapplyOnLevelUp` (the native level-up refresh
    `Feature.Reapply` then `AddPet.TryUpdatePet`, observed on the KMC Horse).
  - S5 a benefit another owner source (the Divine Mount) also grants is shared: the bond records the pet, so whichever source
    leaves last takes it away; a benefit the pet had of its own is still never claimed.
  - S7 a list reconciled again clears the earlier failure.
  - S8 the continue text says the Mammoth carries a Medium rider once it has grown larger than its rider.
  - S9 the per-update synchronization lookup is a plain loop with no allocation.
  - S6 (test half): the gate now exercises the production fallback that reads the rank and stock selection from the library.
  - Declined: S4 (a pet detached alive keeps a benefit the bond granted): the native `AddFeatureToCompanion` behaves the same,
    the bond follows the owner's current pet. S6 (runtime half: retrying a late-arriving pet's benefit while the Horse
    service is faulted): with that service faulted the class is not offered; a saved character's benefit is applied again
    when the pet is present at load (`OnTurnOn`).
  Gate on `e5c3c218`: `TIER FAST PASS=8 FAIL=0` (0.86 min; bond 63/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-e5c3c218.log`.
- **Codex round 5** on `1609c851` (13.1 min): CHANGES REQUIRED, 3 blocking, 5 should-fix, 1 note. Two of the blocking
  findings were caused by round 4's B2 correction (relisting the Cavalier companions after a Divine Bond rollback replaced
  the shared lease, dropping the Divine Mount's entries and adopting a foreign edit as the original), and the third by round
  4's S5 (claiming a shared benefit could remove a pet's own benefit). Corrections in `0979f0ab`:
  - Both round 4 changes are reverted. Round 4 B2 is instead **declined and recorded as a known limitation**: when another mod
    changes a leased Paladin level-5 slot, the Divine Bond rolls back and restores Call of the Wild's mixed-class list; an
    existing Cavalier's companion is then absent from that list until the conflict is resolved (KMC logs the Divine Bond
    failure, and the Cavalier offer is refused while the list lacks the Cavalier companions). Round 4 S5 is declined: the
    remaining case (Divine Mount first, then the Cavalier bond, both withdrawn) leaves an extra benefit on the pet, never
    removes one.
  - S6 a refused first attachment (the list had drifted) is retried at each enable; once the list is exactly as KMC left it,
    the Cavalier companions join the lease and the failure clears.
  - S4 the order rules ignore the bond's own provisional Horse or Riding Dog in the same level-up preview, so switching from
    Lion to Paw stays legal.
  - S8 the Horse and Riding Dog choices each keep their own KMC companion's `ReapplyOnLevelUp`.
  - Note 9 the per-update bond check is a plain loop.
  - Declined: S5 (a relink to another animal of the same blueprint while a single source still names the first): telling
    two spawned animals apart needs native pet identity beyond the companion source; recorded. S7 (late-arriving pet under
    the faulted-Horse fallback): as in round 4.
  Gate on `0979f0ab`: `TIER FAST PASS=8 FAIL=0` (0.74 min; bond 64/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-0979f0ab.log`.
- **Codex round 6** on `76e5cf4e` (12.1 min): CHANGES REQUIRED, 2 blocking, 3 should-fix. Corrections in `f3f72009`: the linked
  animal must be the one its companion source spawned (`AddPet.SpawnedPet`), not merely the same blueprint (supersedes round
  5's S5 decline); the Divine Mount keeps a pet benefit any other owner source still grants (the Cavalier bond, a Ranger's or
  Druid's own selection; this also fixes the pre-existing Paladin-plus-Ranger case); the offer checks the live Call of the
  Wild filter (a replaced component refuses); a lease release refused by another mod's edit stays owned and is reported.
  Declined: S5 (Paladin contribution internals in the rank gate): the Divine Mount's own rank grants are the existing,
  separately reviewed Paladin bond; its replay and catch-up behaviour are native and listed under "Not verified".
  Gate on `f3f72009`: `TIER FAST PASS=8 FAIL=0` (0.73 min; bond 66/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-f3f72009.log`.
- **Codex round 7** on `a83b9b52` (15.5 min): CHANGES REQUIRED, 1 blocking, 5 should-fix, 1 note. Corrections in `82024f10`: a
  saved pet link that does not resolve right now admits nothing even with a companion source (it cannot be compared with
  the source's animal); the bond's pet benefits touch only the owner's own pet (its master is the owner); the offer also
  checks a mixed-class filter another mod added after registration; the handoff's missing-mount wording is corrected.
  Declined, recorded as a **known limitation of pet-benefit provenance**: S3 and S4 (a pet whose own progression later grants
  the same stock benefit, or a benefit the pet had before both bonds, can be removed when the bonds are withdrawn in some
  orders). The native `AddFeatureToCompanion` keeps no grantor either; the bond tracks the pet it added a benefit to, and the
  Divine Mount keeps a benefit any owner source still grants, which covers the ordinary single-source and Ranger/Druid
  cases. S6 (unload with a refused lease release): unload is final; the refusal is logged and the in-memory list is
  restored at the next start. Not exercised offline: the unresolved link (it needs the game's unit registry).
  Gate on `82024f10`: `TIER FAST PASS=8 FAIL=0` (0.55 min; bond 66/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-82024f10.log`.
- **Codex round 8** on `6e2f946e` (12.4 min): CHANGES REQUIRED, 1 blocking, 4 should-fix, 1 note. Corrections in `a805007d`: the
  linked pet's saved id must match the companion source's spawned id (compared by saved ids, with no unit lookup, so a
  preview with an ordinary linked pet stays legal; a positive case now binds both to the same dog); a pet linked but not yet
  settled (its master link unresolved) is not marked synchronized, so its benefit is applied when it settles; the late-filter
  check accepts a replaced filter that already lists the Cavalier companions; a refused disable re-applies the Cavalier's own
  list lease; the handoff limits the fallback claim to Cavaliers who continued a stock companion. Declined: S3's stranding
  of an existing Cavalier by a filter another mod adds after startup (Call of the Wild's blueprints load before the Cavalier
  registers; a later mutation is reported by the offer check).
  Gate on `a805007d`: `TIER FAST PASS=8 FAIL=0` (0.95 min; bond 67/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-a805007d.log`.
- **Codex round 9** on `72f39277` (14.5 min): CHANGES REQUIRED, 1 blocking, 4 should-fix, 1 note. Corrections in `1f44393b`: a
  linked dog the companion source never spawned (no spawned id) admits nothing; the bond's pet benefits are written only
  when the world may be written (the Horse service's update write gate, so not while a save worker serializes the units);
  every live list filter on the empty companion must admit the Cavalier companions (a second or replaced filter included);
  attaching again on a readoption adds no duplicate; the handoff's opening summary limits the fallback claim. Declined: S5
  (the removal gate's enumeration of benched owners and of save members): those paths read the live game and a written
  archive; they are listed under "Not verified".
  Gate on `1f44393b`: `TIER FAST PASS=8 FAIL=0` (0.7 min; bond 69/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-1f44393b.log`.
- **Codex round 10** on `c95d262c` (13.7 min): CHANGES REQUIRED, 1 blocking, 4 should-fix. Corrections in `d7af072a`: the
  deferred companion progression retry (all six KMC companion sources, the existing Horse, Riding Dog and Divine Mount ones
  included) waits, still pending, while the world may not be written; the linked pet's saved id and the source's spawned id
  must agree exactly (both empty for a companion not yet spawned), so a spawned dog the owner is no longer linked to is
  refused too; the mixed-class filter check follows the native combination (every All-group filter, one Any-group filter,
  each needing its Amount of matches from one Cavalier companion); a successful attachment clears an earlier failure; the
  publication refusal is tested on an already registered service.
  Gate on `d7af072a`: `TIER FAST PASS=8 FAIL=0` (0.46 min; bond 70/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-d7af072a.log`.
- **Codex round 11** on `9012b990` (14.2 min): CHANGES REQUIRED, 2 blocking, 4 should-fix. Corrections in `e390b28d`: every pet
  benefit (the Divine Mount's included) waits for the world write gate before any write; a failed Divine Mount registration
  leaves no mixed-class list lease behind, so the Cavalier takes its own; the mixed-class filter check counts the facts every
  such owner has (the companion feature, the native rank, the bond choice) against each filter's Amount; the Ranger case now
  shares the very benefit the bond copies. Declined: B1 (a linked dog whose own master is another character): checking the
  pet's master against the owner needs the level-up preview's unit identity, which is native and unverified offline; a
  wrong guess would refuse every real continuation. It is listed under "Not verified". S5 (same-library adoption after the
  Horse service recovers): the Horse service does not recover within a process.
  Gate on `e390b28d`: `TIER FAST PASS=8 FAIL=0` (0.42 min; bond 70/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-e390b28d.log`.
- **Codex round 12** on `3384b750` (12.8 min): CHANGES REQUIRED, 1 blocking, 6 should-fix. Corrections in `73287440`: a linked
  pet whose saved master is another character is refused (the owner is matched by its own unit id or by the native
  builder's leveling unit, `LevelUpController.Unit.Unit`, so a preview stays legal; this supersedes the round 11 decline);
  the pet-benefit activation callbacks honor the same world write gate (a benefit they skip is applied by the
  synchronization once the gate opens; deactivation still follows the native fact lifecycle, as AddFeatureToCompanion does);
  the mixed-class filter check credits only the companion feature and the native rank (no order-specific bond choice) and
  no longer requires the companion to be listed in every filter; a held private offer is withdrawn on the next update when
  the filter stops admitting the companions. Declined: S6 (same-library reinitialization with a faulted Horse service; a
  guard requiring a registered companion service was tried and refused the detached publication cases, and was reverted),
  S7 (observing the shared benefit on the pet after a real withdrawal needs the native fact lifecycle; under "Not verified").
  Gate on `73287440`: `TIER FAST PASS=8 FAIL=0` (0.73 min; bond 72/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-73287440.log`.
- **Codex round 13** on `27948a6a` (14.5 min): CHANGES REQUIRED, 1 blocking, 4 should-fix, 1 note. Corrections in `206e3ca1`:
  the Divine Mount benefit's activation callbacks honor the same world write gate; an activation skipped at a closed gate
  drops the owner's settled entry, so the synchronization applies the benefit once the gate opens even for the same pet at
  the same Hit Dice; the builder's leveling identity counts only for the builder's own preview or unit descriptor; each
  companion owner is credited with its own bond choice (the Horse with the ordinary choice, the Riding Dog with Paw's) in the
  mixed-class filter check; a faulted companion service refuses the offer (a pending one is the detached cases' state); the
  composition root releases the gate delegate at unload and on constructor rollback (an unbound gate refuses writes).
  Declined: the deactivation half of B1 (removal of a sole-grantor benefit during a save; deferring a removal needs a
  pending-removal record the native fact lifecycle does not offer; the native AddFeatureToCompanion has the same window;
  recorded under "Not verified"); S4's request to exercise the credit through the service (the helper is tested directly).
  Gate on `206e3ca1`: `TIER FAST PASS=8 FAIL=0` (0.42 min; bond 72/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-206e3ca1.log`.
- **Codex round 14** on `75552a69` (12.4 min): CHANGES REQUIRED, 0 blocking, 5 should-fix, 2 notes. **Left open** (the sprint's
  development allowance was spent; no code changed after this round): S1 a deferred benefit whose retry fails while the
  pet's master link is unresolved can stay missing for the same pet at the same Hit Dice (the skip marker is consumed before
  the apply succeeds); S2 with the Horse service faulted, a skipped activation of a saved Cavalier's stock-pet benefit has no
  retry; S3 a mixed-class filter requiring `AnimalCompanionRank` and `Bond.Progression` (Amount 2) is wrongly judged unmet
  (the progression is not credited); S4 the preview-identity probe injects the descriptor comparison it claims to test; S5
  the credit probe would pass with the Horse and Paw credits swapped; note 6 the Divine Mount synchronization evaluates the
  write gate before its cache check (per-frame allocations for a settled Paladin); note 7 the impact map does not map
  `HorseCompanionBlueprintService.CavalierBond.cs` to the bond gate.

## Finalization

- Reviewed source **H = `75552a692412215efb91b48685492317c6895062`**: the last snapshot Codex reviewed (round 14, CHANGES
  REQUIRED with no blocking finding; its findings are open above). Its product commit is `206e3ca1`. H contains the chassis's
  reviewed source `0db3c378` (verified with `git merge-base --is-ancestor`), and the merge base with the chassis archive
  `ac4b11f6` is `0db3c378`.
- Combined-source check: a clean disposable worktree at H (only `LocalGamePaths.props` and `obj/loader-references` copied in)
  gave `TIER FAST PASS=8 FAIL=0` (2.05 min; bond 72/0, chassis 120/0, components 1639/0, persistence 228/0, post-load 38/0,
  selection rollback 68/0). Log `final-H-fast-75552a69.log`.
- Archive commit **A**: the head of `codex/kmc-cav-01-bond` (draft PR #92) after this section; it changes only this handoff
  and CURRENT.md.
- Review totals: 14 Codex rounds, 192 min of review time (the per-round minutes above). Acceptance was not reached: the bond
  is handed to the owner with the round 14 findings open (none blocking).
- No game run, nothing packaged, installed, merged, released, tagged or version-bumped; no runtime was used, so nothing
  needed restoring. Still pending (native or human): everything under "Not verified".

## Follow-up (owner review `Cavalier-Sprint-01-Review.md`, 2026-12-13)

Started at 03:23 UTC inside the original window (16:15 UTC 12 December to 04:15 UTC 13 December); the review grants no extra
time, so only what fits the remaining 52 minutes was done. Direct Codex review stays the review route (no controller).

- Corrections in `d302af90` (review items 2, 4 and 5, partly): an owner whose benefits did not settle keeps its skipped marker
  and drops any stale settled entry, so the same pet at the same Hit Dice is retried until a grant succeeds (round 14 S1);
  the settled fast path precedes the world-write check, and every write still follows it (note 6); the mixed-class check
  credits the bond progression as well as the native rank (S3); probe cases: the correct Horse/Paw credits meet both
  one-match filters [Horse, Paw choice] and [Dog, ordinary choice] while the swapped credits do not (S5), and a two-match
  [rank, bond progression] filter is met only with both common grants credited (helper level; the live library lookup is
  not reachable offline); the impact map routes `HorseCompanionBlueprintService.CavalierBond.cs` to the Cavalier gates
  (note 7; `Test-Tiers.ps1 -Plan` with only that file edited printed "impact cavalier-class ... focused tests:
  Test-CavalierChassis.ps1, Test-CavalierBond.ps1").
  Gate on `d302af90`: `TIER FAST PASS=8 FAIL=0` (0.63 min; bond 74/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-d302af90.log`.
- Corrections in `15c3e226` (item 1 and S4): the class carries the union of the six order rules (Paw's rule is narrower than
  the others' "advanceable companion"), so a first-level candidate whose companion another rank advances is refused at the
  class with the order rule's reason, and a character who already has Cavalier levels passes it (graph validation now
  expects this third class component). Probe: over the fixture candidates (fresh, KMC dog, Divine dog, Horse, stock dog,
  wolf, other-rank owner, two sources), every one the class admits has at least one legal order (Paw only for halflings),
  the other-rank human is refused at the class, and a level 2 Cavalier with that companion still passes. Whether the native
  class phase evaluates the class prerequisites before or after the preview applies the level is not verified (if after,
  the rule passes there and the orders still refuse, as before). The builder's identity comparison is now production code
  with only the external builder lookup replaceable: the builder's own unit and preview get its identity, an unrelated
  descriptor does not.
  Gate on `15c3e226`: `TIER FAST PASS=8 FAIL=0` (0.55 min; bond 76/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0). Log `bond-fast-15c3e226.log`.
- **Not done in the window (open):** item 2's faulted Horse
  service recovery for a continued stock companion (round 14 S2), the exception and repeat-synchronization cases and the
  existing-Paladin case; item 3 (benefit ownership in both grant orders, replacement pet, respec and reload); item 4's
  service-level filter test (the live library lookup is not reachable offline); and the evidence items: real
  progression in both orders, order switching and cancelling, respec, recovery, persistence round trip, both removal paths
  with a benched owner, and a guarded lab-only private-publication invocation for the owner playtest. Test names that call
  registration "load" evidence are not yet corrected. These need either more time or a qualified disposable fixture.
- **Codex round 15** on `de37ee60` (14.9 min, the fresh direct decision on the corrected source): CHANGES REQUIRED, 0 blocking,
  6 should-fix. Codex found the follow-up's open items honestly recorded (native progression, rollback, persistence and
  removal evidence; the class check's dependence on preview timing), confirmed the builder-identity probe now uses the
  production comparison and the impact map covers the bond service file.
  - Corrected after the review in `bb2cb7ca`, **not independently reviewed**: S2 (a retried list attachment dropped the bond
    progression, a regression from `d302af90`; it is now kept, and the retry case checks it), S3 (an activation callback
    whose apply cannot settle now marks the owner, so the synchronization retries the same pet at the same Hit Dice).
    Gate on `bb2cb7ca`: `TIER FAST PASS=8 FAIL=0` (1.21 min; bond 77/0, chassis 120/0, components 1639/0, persistence
    228/0, post-load 38/0); clean disposable checkout of `bb2cb7ca`: `TIER FAST PASS=8 FAIL=0` (1.89 min). Logs
    `bond-fast-bb2cb7ca.log`, `final-fast-bb2cb7ca.log`.
  - **Open:** S1 (a linked dog with an empty saved master passes Paw; requiring a master needs every probe fixture to model
    one, not done in the window), S4 (faulted Horse service: no retry for a saved stock companion's deferred benefit; also
    follow-up item 2), S5 (the mixed-rank probe uses final level totals and cannot catch a duplicate grant; needs real
    progression), S6 (order switch, benched-owner and save-member checks observe hand-built inputs, not the native flow).
- Owner playtest: no product route calls `PublishPrivately` (the only callers are the detached probes), so there is no
  guarded lab-only invocation of the private publication yet. Supplying one needs a lab-only runtime driver with its own
  review and a qualified disposable fixture; both remain pending, and the playtest steps above cannot run until then.

## Follow-up finalization

- Reviewed source **H = `de37ee60805b0395a083e757016508892aecea04`** (Codex round 15: CHANGES REQUIRED, 0 blocking). The
  branch head after it, `bb2cb7ca`, adds the two unreviewed corrections above. Both contain the chassis's reviewed source
  `0db3c378`; the chassis branch stays at `ac4b11f6`.
- Archive commit **A**: the head of `codex/kmc-cav-01-bond` after this section (records only).
- Review totals: 15 Codex rounds, 207 min. Engineering verdict: not accepted; offline gates pass; no blocking finding open.
- Time: the follow-up ran from 03:23 to about 03:55 UTC, inside the original window (16:15 UTC 12 December to 04:15 UTC
  13 December, about 11 h 40 min used in all). Validation ledger: about 43 of 90 minutes.
- No game run, nothing packaged, installed, merged, released, tagged or version-bumped; no runtime used, nothing to restore.

## Second follow-up (independent review of PR #92 on `bb2cb7ca`, 2026-12-13)

The independent review asked for four repair batches with reproductions, offline evidence and a fresh independent decision.
The original window had closed (04:15 UTC); the owner granted a new allowance of 24 hours at 04:38 UTC on 13 December
("24 hours. Get it done."). The direct Codex review route and the validation ledger (budget `cavalier-sprint01-20261212`)
continue. Kept from the review: the attachment repair, the production builder comparison, the crossed-filter test, the fast
path before the write predicate and the impact map entry.

- **Batch 1, deferred benefits** (`7eb5f4bf`). The callbacks of both bond components go through `BondPetBenefits.Attempt`:
  an apply that returns false or throws marks the owner (the exception still propagates as the native diagnostic). A write
  that threw after adding the fact leaves a pending claim, so the next apply claims the fact without writing again. The
  synchronization keeps an owner marked until every benefit settles, drops a stale settled entry, and keys the settled
  entry on the pet, its Hit Dice and its fact count (a benefit another source took away is applied again). The Divine Mount
  apply now reports whether it settled. With the Horse registration faulted, `Update` keeps one guarded step,
  `SynchronizeBondBenefitsWhileFaulted`, which runs only the bond benefits (behind the same write gate, only when a
  Cavalier bond is attached, no mount offered). A missing write gate counts as closed.
- **Batch 2, shared ownership** (`7eb5f4bf`). The native fact model keeps one fact per blueprint (`FeatureCollection.AddFact`
  adds a rank capped at the blueprint's `Ranks`; the native `AddFeatureToCompanion` adds when missing and removes
  unconditionally), so ranks cannot count grantors. Both bonds now keep a claim (pet unique id) on their own component, saved
  with the owner's fact: a bond claims a benefit it added, or one the other bond already claims (a shared hold). At
  withdrawal a claiming bond hands its claim to the other bond if that one grants the feature, keeps it while a native
  grantor exists, and otherwise removes it. A benefit the pet holds with no claim is never removed by a bond. The Divine
  Mount's untiered benefit follows the same rules; its celestial tiers are unchanged. A Divine Mount fact whose `PostLoad`
  finds no recorded claims (a save made before this change) holds the benefit it finds, as before, so existing Paladin
  saves keep their behaviour; a new Divine Mount fact records claims from the start. Withdrawal stays ungated, as the native
  component's is; a withdrawal overlapping a save worker is an observation still to verify in the game.
- **Batch 3, Paw ownership and complete paths** (`7eb5f4bf`, `adbd1775`). A resolved linked animal with no saved master is
  refused (as a mismatched master already was); the probe's linked pets now carry their owner as master. Every first-level
  candidate the class admits (12 of 15 fixtures) has a complete class, order and legal companion path; the other-rank
  owner and two ambiguous companions are refused at the class. Native contract (decompiled 2.1.7b, read-only):
  `SelectClass.Check` evaluates class prerequisites only while `LevelUpState.SelectedClass` is null, before
  `AddClassLevel`, and the class selector checks `LevelUpController.Unit`; so a first-level candidate is judged at Cavalier
  level 0 and a Cavalier 1 advancing to 2 is exempt.
- **Batch 4, Call of the Wild through the service** (`cce412f4`). Only the external lookup of the live list filters is
  replaceable (`LiveEmptyCompanionListsLookup`). The probe registers the actual graph, leases and attaches it, and asks the
  service's own publication for the decision. That test found a defect: the check credited the Horse service's own rank
  field, which a faulted Horse registration leaves null; it now credits the bond's own rank (passed at attachment with the
  progression, and kept by the retry).
- **Evidence** (`adbd1775`). A grant ledger walks the actual graph (the order's level 1 entry, the bond choice's grants, the
  bond progression's later entries) level by level: Paladin 5 then Cavalier 1 and the reverse reach rank 6, a replay gives
  the same, pure Cavalier 1, 4 and 20 give rank 1, 4 and 20 (2, 4 and 16 Hit Dice), and every split of 20 levels in both
  orders equals `CavalierBondPolicy.EffectiveRank`; a deliberately duplicated rank (in the progression or on the choice) is
  caught. The Paladin side is modelled from `DivineMountPolicy`; the ledger is not a native level-up and cannot show one
  unchanged companion. Check names no longer infer a load from registration, a direct descriptor check or a source
  pattern; the faulted bond-benefit branch is pinned as a labelled source pattern.
- **Lifecycle probe** (`7eb5f4bf`): the components' own `OnFactActivate`, `OnTurnOn`, `OnFactDeactivate` and `PostLoad`
  run on detached owners and pets; only the two pet-fact writes are replaced (`BondPetBenefits.AddToPet/RemoveFromPet`: a
  native `Feature` cannot be built offline, its construction reaches the engine), adding and removing one fact per blueprint
  as the native collection does for an unranked benefit. Covered: a settled pet then a new benefit at a closed gate; an
  unresolved master link; an exception before the grant; an exception after a partial write; a fault inside the
  synchronization; a Paladin without Cavalier levels; a legacy Divine Mount fact; the four grant and withdrawal orders; a
  bond withdrawn while the pet is away; a benefit held before either bond; a Ranger's native grant; a replacement pet;
  retraining and a modelled reload; the faulted registration. Mutation checks (each product change reverted temporarily,
  then restored): no mark on an exception, no shared join, no Divine hand-over, no pending claim, the rank taken from the
  Horse service, the progression dropped by the retry, no progression credit: each makes at least one check fail.
- Gate on `adbd1775`: `TIER FAST PASS=9 FAIL=0` (0.78 min; bond 102/0, chassis 120/0, components 1639/0, persistence 228/0,
  post-load 38/0, selection rollback 68/0, Paladin readers 75/0). Ledger: 36 of 90 min. Log `bond-fast-adbd1775.log`.
- **Still native or pending:** one unchanged companion through real Paladin and Cavalier level-ups; order switching and
  cancelling in the native preview; respec, pet loss and recovery, cold reload through the production persistence; a real
  removal with a benched owner; a clean older save round trip; the Divine Mount's existing behaviour in the game after the
  claim change (the Sprint 8 Paladin scenario); a withdrawal overlapping a save worker. The guarded lab-only private
  publication route is the next item (below).

- **Codex round 16** on `3ed54374` (13.9 min): CHANGES REQUIRED, 1 blocking, 7 should-fix, 1 note. Corrections in `01646dbb`
  (each confirmed by reverting it temporarily and watching its check fail):
  - B1: the Divine Mount never writes to, claims on or removes from a pet whose saved master is not its owner (the apply
    reports unsettled and is retried), as the Cavalier bond already required.
  - S2: a benefit the pet earns on its own (a progression it holds grants it at a level it has reached) survives a bond's
    withdrawal; the native collection keeps one fact per blueprint, so the pet's own progression is the record checked.
  - S3: both bonds claim before writing (the claim is saved with the fact), so a write that throws after adding the fact is
    removed by a withdrawal that comes before any synchronization; the unsaved pending claim is gone.
  - S4: every activation marks its owner, whatever the outcome (a pet link away at activation included), so the next
    synchronization runs the owner's benefits once.
  - S5: the settled entry records the benefits the bonds keep on the pet and checks each is still there (no allocation), in
    place of the fact count.
  - S7: the ledger has a second advancement pass (entries up to the current level not yet applied) that must add nothing,
    and catches an entry a second pass would grant; a Paladin-first character continues its companion.
  - S8: the Call of the Wild test leases the list before registration, so the registration's own attachment (now the
    service's `AttachBond`) is tested; swapping its bond choices or dropping its progression fails the test.
  - Note 9: an unbound callback gate refuses writes.
  - Declined: S6 (a Horse fault during enable leaves the composition root disabled by the existing policy; Mounted Combat
    is then off and no KMC component writes; the faulted bond-benefit step covers a fault after enable).
- **Guarded lab-only private publication** (`0e2b5988`, `5162e5b1`). Two schema-v1 no-save scenarios through the existing
  guarded launcher (`scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1`): `cavalier-private-publication` publishes the
  class (`CavalierClassService.PublishPrivately`), verifies the native class list is exactly the original classes followed
  by the Cavalier, withdraws, and verifies the list is restored exactly; `cavalier-private-publication-hold` holds the
  publication at the main menu while a person inspects the character creator and withdraws after the creator has been
  opened and cancelled twice (deadline 1100 s). Both stay at the main menu (an area load fails and withdraws), always
  withdraw (also on a fault or the deadline), carry the smoke's observation of no gameplay state, and record a
  `cavalierPublication` observation in the game result. The protocol admits them only as schema-v1 no-save requests, the
  launcher refuses base-game, observer and human-review modes for them, the harness keeps the known startup rewrite receipt
  for them, and the readers check the observation (five assertions, the exact published and restored lists). Ordinary builds
  never publish: the only product caller of the publication outside the service is this scenario file, pinned by the
  chassis gate. Offline: `scripts/Test-CavalierPublicationScenario.ps1` (31/0, the real readers on synthetic files and source
  patterns), the startup receipt test, and a component test of the request admission.
  - Invocation (lab only, after independent review and the owner's consent for a live run on the installed game): from a
    clean worktree at the reviewed commit on a local alias branch `codex/mounted-combat-cavalier-bond`, run
    `scripts/Package.ps1 -ArtifactQualifier cavalier-bond` under Windows PowerShell 5.1, then
    `scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1 -Scenario cavalier-private-publication -RunId <id> -PackagePath <zip> -WhatIf`
    and, only then, the same with `-Confirm:$false` (or `-Scenario cavalier-private-publication-hold` for the creator check).
    Prerequisites: no Kingmaker process, no other lab's lock, the guarded transaction (exact Mods snapshot, staging, exact
    restoration), and the lane free (Waking Rune has priority). Proof of activation and withdrawal: the game result's
    `cavalierPublication` lists (before, published, after) and the readers' verdict; restoration: the runtime result's
    `modsRestored` and `saveProtectionPassed`. A cold restart needs nothing: the publication lives only in memory, and the
    process exits at completion. No save is read or written.
- Gate on `01646dbb`: `TIER FAST PASS=12 FAIL=0` (1.46 min; bond 109/0, chassis 120/0, publication scenario 31/0, components
  1640/0, startup receipt, tier selection 30/0, persistence 228/0, post-load 38/0, selection rollback 68/0, Paladin readers
  75/0). `Test-ScenarioDispatchEvidence.ps1` fails identically on the frozen chassis baseline `ac4b11f6` ("Compound registry
  differs from reviewed exact families"): pre-existing, not part of this change. Ledger: 38.6 of 90 min.

- **Codex round 17** on `d945c5af` (18.2 min): CHANGES REQUIRED, 4 blocking, 7 should-fix, 2 notes. Corrections in `3a5d4a97`:
  - B1, B3, S7: the held creator variant (`cavalier-private-publication-hold`) is **withdrawn**: an interactive main menu could
    reach Continue or Load and read a human save (save authorization is inactive in a no-save run), and a person inspecting
    the creator could outlive the launcher's restoration timeout. The automatic scenario alone remains; a creator check needs
    a save-backed scenario on a qualified disposable fixture (pending). The protocol, launcher, harness, readers and tests no
    longer name it (the request reader and the component test refuse it).
  - B2: the launcher binds the startup-receipt scenario only for a no-save run; a save-backed launch binds none (it failed
    parameter binding before).
  - B4: a failed withdrawal no longer ends the scenario: it is retried on later updates (30 attempts) before the result is
    committed; every failure path (`TryCompleteFailure`, so an abort and an update fault included) withdraws first.
  - S8: the scenario publishes only while a live guarded transaction holds the lab's lock (`runtime-state/active-transaction.lock`
    exists and is held exclusively by the launcher); after a run the lock is gone and the class is not published.
  - S9, S10: the game-result reader requires the Cavalier's stable class id (`a6e90935699aeabbd4a3f3b15fe9f5f0`), compares the
    lists element by element, accepts a failure from before publication (no class lists) and an overall failure from the smoke
    observation after a passing publication, and refuses an overall PASS carrying a failed publication.
  - S5: independent earning follows a level feature's `AddFacts` (nested a few levels). S6: a claim taken before the write is
    released if the write throws before adding the fact. Note 13: an unbound callback gate is tested. Note 12: the request
    reader names the scenario only in its schema-v1 rule and the harness's save-backed list does not name it (checked).
  - Declined: S11 (the ledger's second pass skips entries it applied): a second advancement pass is the native level-up's
    own (each committed entry applied once); no product code reapplies entries, so the ledger's replay is labelled as a model
    and the native second pass stays pending native evidence.
  - Each product correction was confirmed by reverting it temporarily (its check fails).
- Packaging and WhatIf (`d945c5af`, before these corrections): `scripts/Package.ps1 -ArtifactQualifier cavalier-bond` from the
  local alias branch `codex/mounted-combat-cavalier-bond` in the disposable worktree gave a validated diagnostic package
  (12/0; version unchanged); `Invoke-KingmakerRuntimeScenario.ps1 -Scenario cavalier-private-publication -WhatIf` reported
  "Runtime WhatIf purity PASS ... no evidence, lock, transaction, Mods, process, game, or save mutation occurred". Logs
  `package-d945c5af.log`, `whatif-d945c5af.log` in the lab folder. No live run.
- Gate on `3a5d4a97`: `TIER FAST PASS=12 FAIL=0` (2.52 min; bond 112/0, chassis 120/0, publication scenario 29/0, components
  1640/0). Ledger: 42.2 of 90 min.

- **Codex round 18** on `1caee21f` (16.2 min): CHANGES REQUIRED, 2 blocking, 5 should-fix, 1 note. Corrections in `cb32b0a9`:
  - B1: the live-transaction check binds the exclusively held lock to this run's own transaction state
    (`runtime-state/run-transactions/<runId>.json`: this run id, this request's token, no-save mode, not restored) and treats
    a lock that vanishes during the check as not live; it is now tested on real files in a temporary lab (held lock, unheld
    lock, no lock, another run, another token, restored, save-backed).
  - B2: the finisher marks itself finished only once withdrawal is settled, and from there always commits a result: a fault
    in the restoration check or the smoke observation is recorded as a failure, never left to stop the completion.
  - S3: an abort makes one withdrawal attempt and leaves the rest to later updates (the host keeps updating until a result is
    committed); the attempt count is the real one. The deadline failure is recorded once.
  - S4: a fact the pet holds (a selected feat, a level feature) whose `AddFacts` adds the benefit counts as earning it.
  - S5: a claim released after a write that threw before adding is cleared, not restored (a claim only ever names a fact the
    bond added).
  - S6, S7: the reader refuses null lists and non-id elements, and accepts a bootstrap failure (written before the
    composition root exists) that has no publication observation. Note 8: the already-listed negative keeps the other lists
    consistent, so only the hidden-before check refuses it.
  - Product corrections confirmed by reverting each temporarily (B1, S4, S5).
- Gate on `cb32b0a9`: `TIER FAST PASS=12 FAIL=0` (2.32 min; bond 115/0, chassis 120/0, publication scenario 31/0, components
  1640/0). Ledger: 44.5 of 90 min.

- **Codex round 19** on `12f132ba` (16.5 min): CHANGES REQUIRED, 2 blocking, 6 should-fix. Corrections in `2d449466`:
  - B1: the live-transaction check also requires this run's state to be still `prepared` and to be the only unrestored run
    transaction (the lock is global; another run's unrestored transaction, a recovery or a stale run, means the lock is not
    provably this run's). Tested on real files with two distinct, internally consistent runs, and with each condition isolated.
    Residual: a lock held by a fixture or profile recovery (which writes no run transaction) while this run's own state is
    stale and unrestored; that needs an ordinary build launched by hand with this run's runtime arguments after a crash.
  - B2: after a failed completion the host keeps withdrawing on every update until the process exits.
  - S3, S4: a write that throws before adding clears every bond's claim on that pet for that feature (they are all stale),
    and keeps a claim on another pet (a failed grant to a temporary replacement no longer erases the original pet's claim).
  - S5: a smoke observation fault records a not-observed placeholder, so the result writers never observe again and a result
    is always written. S6: the service counts every withdrawal call (the composition root's failure cleanup included), and
    the evidence records that count.
  - S7, S8: the reader accepts a missing publication observation only for a bootstrap failure (its service observations not
    observed) and requires the class lists to be JSON arrays.
  - Product corrections confirmed by reverting each temporarily (B1 twice, S3, S4).
- Gate on `2d449466`: `TIER FAST PASS=12 FAIL=0` (2.44 min; bond 117/0, chassis 120/0, publication scenario 36/0, components
  1640/0). Ledger: 47.0 of 90 min.

- **Codex round 20** on `a28f4c1e` (13.7 min): CHANGES REQUIRED, 2 blocking, 5 should-fix. Corrections in `049e8500`:
  - B1: the publication is authorized by the launcher itself: just before it starts the game, the launcher writes
    `runtime-state/cavalier-publication-authorization.json` (this run id, token, its own process id and start time) and removes
    it first thing in settlement; the scenario requires it to name this run and token and a launcher process that is still
    running with that start time, besides the held lock and this run's prepared no-save state. The scan of other runs is gone,
    so a closed historical run left `restoration-attempted` (as `alpha9-smoke-1` is) no longer blocks a valid run.
  - B2: an unload while the lab-only publication is still held retries the withdrawal and, if it still fails, refuses before
    anything is disposed (the host keeps retrying); ordinary play never holds it.
  - S3: a bond's saved claim is a set of pet ids (a single id, as older saves hold, is a one-element set), so a grant to a
    temporary replacement pet keeps the original pet's claim.
  - S4: a repeated Horse service teardown retries the Cavalier's list release refused earlier by another mod's edit.
  - S5: the result writer reads the game mode and loaded area defensively, so a persistent fault there cannot suppress the
    game result. S6: the reader accepts a missing publication observation only with zero frames and zero elapsed time (the
    bootstrap writer's shape). S7: a publication PASS must record at least one withdrawal call.
  - Product corrections confirmed by reverting each temporarily (B1 twice, S3, S4).
- Local checks on `049e8500`'s sources before the lane hold: bond 119/0, chassis 120/0, publication scenario 40/0. The Fast
  gate is deferred: the Waking Rune session asked at 08:13 UTC for about 40 minutes of quiet CPU for its timed gate (Waking
  Rune has testing priority), so builds and tests are held; the review runs meanwhile.

- Gate on `049e8500`'s successor after the lane hold: see below (the round 20 corrections are included in it).
- **Codex round 21** on `3d99c994` (12.1 min): CHANGES REQUIRED, 3 blocking, 5 should-fix. Corrections in `44c11e8e` (built and
  tested after the Waking Rune session released the lane at 08:52 UTC) and `9332e085`:
  - B1, B3: the publication, the check of the published list, the withdrawal (retried within the same call) and the check of
    the exact restoration now happen synchronously in one update call on the main thread, right after the launcher's
    authorization is checked; no UMM toggle, unload, stall-and-resume or other update can interleave between publication and
    withdrawal. Only a withdrawal that kept failing outlives the call (a failure result; the host keeps withdrawing).
  - B2: a disable (UMM toggle) refuses while the publication could not be withdrawn, as the unload already does.
  - S4: at withdrawal a bond also removes its copy from a claimed pet other than the current one (an original pet replaced by
    a temporary one), found through the game's unit pool, when that pet is loaded and still names the owner as its master,
    under the same keep rules (the lookup is replaceable only for the probe).
  - S6: settlement removes only the launcher's own authorization (its run, token and process); a launcher that lost the lock
    never removes another's.
  - S7: the result writer reuses the validated smoke snapshot's game mode and loaded-area values (read again, defensively,
    only when the snapshot holds no mode), so the shared smoke writer publishes what its verdict was made from.
  - S8: the reader requires the bootstrap shape's real zeros (frame count and elapsed time present and zero) and a PASS's
    error list and integer counts.
  - Declined: S5 (Call of the Wild list entries left after a refused release at a successful unload): the KMC definitions
    stay in the blueprint library until the process exits (a deliberate existing rule), so the entries stay valid; the drift
    is reported.
  - Confirmed by reverting temporarily: the other-pet withdrawal (S4).
- Gate on `9332e085`: `TIER FAST PASS=12 FAIL=0` (2.28 min; bond 120/0, chassis 120/0, publication scenario 45/0, components
  1640/0). Ledger: 49.2 of 90 min.

- **Codex round 22** on `d8b3161a` (19.0 min): CHANGES REQUIRED, 2 blocking, 5 should-fix. Corrections in `77fe6544`:
  - B1, S3: the round 21 withdrawal from claimed former pets is **reverted**: a native respec preview shares the owner's unit
    id, so reaching a former pet through the unit pool could let a cancelled preview change the live pet. A bond again touches
    only the current pet, as the native `AddFeatureToCompanion` does; round 21's S4 is declined with this reason (a former pet
    recovered later keeps the bond's copy without a grantor, as with the native component).
  - B2: the launcher's authorization is held open (others may read it, not delete or change it) for the whole publication
    window, from the check through the withdrawal and the restoration check, so the launcher cannot revoke the run in the
    middle; a revocation before the window means nothing is published. Tested on real files (delete refused while held,
    allowed after), and confirmed by allowing delete sharing temporarily (the check fails).
  - S4: the scenario waits for the exact loaded, idle PC main menu (scene, menu UI, loading screen, no loading in process), as
    the Working fixture loader requires, before publishing.
  - S5: the bootstrap shape also requires zero load and save requests. S6: the same-call finish inside the held authorization
    is pinned as a source pattern. S7: the no-save result's reuse of the validated snapshot is pinned as a source pattern.
- Gate on `77fe6544`: `TIER FAST PASS=12 FAIL=0` (2.67 min; bond 119/0, chassis 120/0, publication scenario 49/0, components
  1640/0). Ledger: 51.9 of 90 min. The Waking Rune session asked at 09:26 UTC for about 55 more quiet minutes; builds and tests
  are held meanwhile.

- **Codex round 23** on `54ede318` (12.6 min): CHANGES REQUIRED, 3 blocking, 3 should-fix. Corrections in `44d859b3` (built and
  tested after the Waking Rune session released the lane):
  - B1: the launcher's lock is re-checked at the very moment of publication (inside the held authorization), so a launcher
    that abandoned its transaction after a stall is not followed. A stall between that check and the list write itself (a few
    instructions) remains the irreducible limit of a non-transactional file check; the launcher's own policy for a game that
    does not exit (restoration blocked, lock abandoned with an error) is unchanged.
  - B2: a publication that could not be withdrawn keeps the launcher's authorization held open until a later retry withdraws it
    (or the process exits), so the launcher cannot end the run while the class is published.
  - B3: an unexpected native dialog over the main menu (`DialogMessageBox` shown, or the dialog game mode) stops the run before
    anything is published, as the native bootstrap does.
  - S4: the bond benefit code is checked to contain no unit-pool lookup (a behavioural regression test of the reverted
    former-pet withdrawal is not possible offline once the lookup is gone). S5: the source pattern now requires the publication
    inside the held authorization and its release only once nothing is published. S6: the bootstrap shape requires every
    service observation unobserved (null).
- Gate on `44d859b3`: `TIER FAST PASS=12 FAIL=0` (1.89 min; bond 119/0, chassis 120/0, publication scenario 52/0, components
  1640/0). Ledger: 53.8 of 90 min.

- **Codex round 24** on `36e43ead` (14.4 min): CHANGES REQUIRED, 1 blocking, 3 should-fix. Codex accepted the remaining interval
  after a write-boundary check and the current-pet-only cleanup as limits. Corrections in `6634d9e4`:
  - B1: `PublishPrivately` takes an optional write guard, asked after every check, immediately before the lease is taken and
    the class list written; the scenario passes the launcher-lock re-check as that guard (tested: a refusing guard leaves the
    list unchanged and is asked once per publication; confirmed by removing the guard temporarily).
  - S2: an unexpected native dialog (the dialog mode or a message box) stops the unattended run at once, even while the menu
    is still loading, before the readiness wait. S3: a publication PASS must be observed in the main menu's game mode `None`
    (the mode every recorded smoke run reports). S4: the bootstrap timing negatives start from the accepted bootstrap fixture
    (the writer's own shape, `movementExperimentEnabled` false) and change one field each.
- Gate on `6634d9e4`: `TIER FAST PASS=12 FAIL=0` (2.71 min; bond 120/0, chassis 120/0, publication scenario 56/0, components
  1640/0). Ledger: 56.5 of 90 min.

- **Codex round 25** on `d7d1eedb` (12.0 min): CHANGES REQUIRED, 1 blocking, 3 should-fix (Codex again accepted the final
  scheduling interval and the current-pet-only cleanup as limits). Corrections in `800f26b9` (committed while the Waking Rune
  session held the machine's CPU; built and tested afterwards, see the next gate entry):
  - B1: the write guard also honours the launcher's terminal failure record (`launcher-failure.json` in the run's evidence
    root, written before settlement), so a game that resumes during the exit wait does not publish; settlement removes its own
    authorization first and again once the game has exited.
  - S2: the dialog check precedes the registration wait (a message box during registration is reported, not waited out).
  - S3: the write-guard probe revokes the authorization during the service's own read of the list and requires the writer to
    be uncalled. S4: an early result before the game singleton exists reports the game mode `Unavailable`, as the bootstrap
    writer does.
- Gate on `dfa4f45e` (after the Waking Rune session released the lane at 12:43 UTC): `TIER FAST PASS=12 FAIL=0` (2.53 min;
  bond 120/0, chassis 120/0, publication scenario 57/0, components 1640/0). Ledger: 59.1 of 90 min.

- **Codex round 26** on `c869d41e` (10.8 min): CHANGES REQUIRED, 1 blocking, 3 should-fix (no companion, rank or removal defect;
  the same accepted limits). Corrections in `218f0857`:
  - B1: revocation needs no evidence write: just before the game starts the launcher opens
    `runtime-state/cavalier-publication-live.lock` with write access and holds it, and closes it first thing in settlement
    (closing a handle cannot fail); the publication's write guard requires that hold (opening the file without sharing write
    access fails exactly while the launcher holds it), besides the held transaction lock. The `launcher-failure.json` check is
    gone. Tested on real files (absent, held, released) and confirmed by weakening the detection temporarily.
  - S2: past the host deadline, an unexpected native dialog is reported (withdrawing first) before the loading wait.
  - S3: when nothing is published, the game releases its authorization before committing the result; the launcher's first
    removal failure (expected while the game holds it) is a warning, and only a failure after the game exits is an error.
  - S4: the `Unavailable` game mode is pinned in the producer and accepted by the reader in an early-failure fixture.
- Gate on `218f0857`: `TIER FAST PASS=12 FAIL=0` (2.81 min; bond 120/0, chassis 120/0, publication scenario 62/0, components
  1640/0). Ledger: 61.9 of 90 min.

- **Codex round 27** on `3cdf251e` (13.8 min): CHANGES REQUIRED, 1 blocking, 3 should-fix (no companion, rank or removal defect;
  the same accepted limits). Corrections in `6c427647` (committed during another Waking Rune lane hold; tested afterwards):
  - B1: the launcher revokes the launch phase (closes the held live file) on entry to its failure handler, before writing
    `launcher-failure.json` or any other failure I/O.
  - S2: a dialog state that cannot be read counts as a dialog (the run stops; fail-safe).
  - S3: after the game exits, an authorization file whose ownership cannot be verified is preserved and reported as an error.
  - S4: the early release of the authorization is pinned exactly (conditional on nothing published, immediately before the
    result is committed).
- Gate on `670ffe33` (after the lane was released at 14:03 UTC): `TIER FAST PASS=12 FAIL=0` (1.9 min; bond 120/0, chassis 120/0,
  publication scenario 65/0, components 1640/0). Ledger: 63.8 of 90 min.

- **Codex round 28** on `efa5f9ec` (14.0 min): CHANGES REQUIRED, 0 blocking, 2 should-fix, 1 note (no ordinary-play publication
  path; no companion, rank or removal defect; the round 27 checks distinguish the corrections; the same accepted limits).
  Corrections in `b95f8ea2`:
  - S1: the Cavalier authorization cleanup runs only in the invocation that issued an authorization (a smoke or save-backed run
    no longer touches it); a file left by an earlier run is moved aside with its bytes preserved
    (`...authorization.json.preserved-<runId>`), never deleted unverified.
  - S2: the final result reader requires a publication PASS's preserved `runtime-game-result.json` to exist and match the
    recorded `gameResultSha256` (tested: matching, mismatched, missing).
  - Note: the live file is removed in settlement whenever this invocation created it.
- Gate on `b95f8ea2`: `TIER FAST PASS=12 FAIL=0` (3.71 min; bond 120/0, chassis 120/0, publication scenario 68/0, components
  1640/0). Ledger: 67.5 of 90 min.

- **Codex round 29** on `77cd7005` (10.5 min, rerun after a lane hold stopped the first attempt): **ACCEPT**. No blocking or
  should-fix defect; ordinary play has no publication caller, the held variant is refused, smoke and save-backed launches skip
  the Cavalier cleanup, and both round 28 corrections hold. Notes (accepted limits): the scheduling interval between the final
  lock check and the class-list write; a detached former pet can keep a bond-granted benefit if the bond is withdrawn while it
  is away (current-pet-only cleanup protects the live pet during a cancelled respec preview); native order reversal,
  mixed-class advancement on the same pet, respec, death and recovery, cold load and benched-owner removal remain pending.

## Second follow-up finalization (2026-12-13)

- **Reviewed source H = `77cd70054a00ab5d02c1ce16cd2cc44327ff82a5`**, accepted by Codex in round 29 (14 rounds after the
  independent review, rounds 16 to 29; 29 bond rounds in all). Its last product commit is `b95f8ea2`; the commits after H
  (`c138a9ea` and this one) change only this handoff and CURRENT.md. H contains the chassis's reviewed source `0db3c378`; the
  chassis branch stays at `ac4b11f6`.
- **Clean-checkout gate on H** (the disposable worktree on the local alias branch `codex/mounted-combat-cavalier-bond`, only
  `LocalGamePaths.props` and `obj/loader-references` copied in): `TIER FAST PASS=11 FAIL=0` (2.5 min; bond 120/0, chassis
  120/0, publication scenario 68/0, components 1640/0, startup receipt, persistence 228/0, post-load 38/0, selection rollback,
  Paladin readers 75/0). Log `final-fast-77cd7005.log`.
- **Guarded lab-only publication, up to the live boundary on H**: `scripts/Package.ps1 -ArtifactQualifier cavalier-bond-77cd7005`
  gave `KingmakerMountedCombat-0.2.21-cavalier-bond-77cd7005-diagnostic.zip` (SHA-256 `a1b4a4d0bf0dd7df1fd312447f5696a6646eda4ce9c3e921e797aaa9fa9fe94c`,
  validated, version unchanged); `Invoke-KingmakerRuntimeScenario.ps1 -Scenario cavalier-private-publication -RunId
  cavalier-publication-whatif-2 -PackagePath <that zip> -WhatIf`: "Runtime WhatIf purity PASS ... no evidence, lock,
  transaction, Mods, process, game, or save mutation occurred". Logs `package-77cd7005.log`, `whatif-77cd7005.log`. No live
  run: it needs the owner's consent (the installed game holds the owner's playthrough) and a free lane.
- **Time and ledger**: the owner's 24-hour allowance began at 04:38 UTC on 13 December; finalization at about 16:15 UTC (about
  11 h 35 min, of which about 3 h 20 min idle while the Waking Rune session held the machine's CPU, and about 45 min while the
  Mounted Combat 0.2.22 release check ran). Validation ledger (budget `cavalier-sprint01-20261212`): 70.8 of 90 min.
- **Accepted limits** (recorded by Codex): the scheduling interval between the publication's final lock check and the
  class-list write; a detached former pet can keep a bond-granted benefit if the bond is withdrawn while it is away (the bonds
  touch only the current pet, as the native `AddFeatureToCompanion` does, which protects the live pet from a cancelled respec
  preview).
- **Pending native evidence**: one unchanged companion through real Paladin and Cavalier level-ups in both orders; order
  switching and cancelling in the native preview; respec, pet death and recovery, cold reload through the production
  persistence; a real removal with a benched owner; a clean older save round trip; the Divine Mount's behaviour in the game after
  the claim change (the Sprint 8 Paladin scenario); a withdrawal overlapping a save worker; the live run of
  `cavalier-private-publication`.
- Nothing merged, released, tagged, version-bumped or installed; no runtime used for the live boundary (WhatIf only), nothing to
  restore. `Test-ScenarioDispatchEvidence.ps1` fails identically on the chassis baseline (pre-existing).

## Owner review before the live run (2026-12-13)

The owner's independent review accepted the bond as an offline milestone and authorized exactly one unattended
`cavalier-private-publication` run once two items were addressed (the second need not block the run). Corrections in `2b2c8de9`:

- **Profile protection (high).** The Cavalier scenario was excluded from the launcher's profile snapshot, so UMM `Params.xml`,
  Kingmaker's PlayerPrefs and the game profile were not captured or verified for it. It now takes the existing snapshot
  (`New-KmcPersistenceProfileSnapshot`) before the game starts, so settlement runs the existing
  `Restore-KmcPersistenceStartupSettings` (only admitted UMM startup deltas and attributed native preference deltas are restored;
  anything else, or a stale overwrite, is refused) and `Wait-KmcPersistenceProfileUnchanged`; any failure is an error and clears
  `saveProtectionPassed`, which the final reader requires for a no-save PASS. A launch that was never issued counts as exited, so a
  failed launch restores too. `scripts/Test-CavalierPublicationProfileProtection.ps1` (11/0): the launcher wiring as source
  patterns, and the real snapshot and restoration functions in a sandbox (a failed launch restores exactly; an unadmitted
  `Params.xml` change, a new profile file, an edited profile file and stale PlayerPrefs are each refused, nothing overwritten; the
  real registry is never written).
- **Probe exceptions (medium).** The lifecycle helpers (`Call`, `Withdraw`, `Sync`) return only a deliberately injected fault
  ("injected fault ..."); any other exception propagates and fails the probe (confirmed: a stray exception injected into the
  Cavalier withdrawal aborts the bond probe).
- Gate on `2b2c8de9`: `TIER FAST PASS=13 FAIL=0` (1.54 min; bond 120/0, chassis 120/0, publication scenario 68/0, profile protection
  11/0, components 1640/0). Ledger: 72.4 of 90 min.
- Housekeeping noted by the owner: main has advanced to 0.2.22 and #91 now conflicts with it; the reviewed stack is left intact for
  the test and is to be reconciled before any merge.

Codex round 30 (narrow review of the safety change) required changes; corrected in `07c2dbeb`:

- **Late exit (blocking).** If the game exits after the launcher's 30-second grace, profile restoration is deferred to
  `Recover-KmcPersistenceProfile -AfterTransactionRecovery`, whose admission (`Assert-KmcCompletedTransactionRecovery`) required a
  Working-save receipt that a no-save run never has. It now admits exactly the no-save Cavalier publication transaction
  (`no-save-v1`, `startupSmokeScenario` cavalier-private-publication) without one, only when its combined restoration recorded the
  saves exactly equal to the pre-run inventory; a save receipt present for that run is refused; every other run keeps both receipts.
- **Receipt (should-fix).** `profileBytesRestoredExactly` is true only after restoration and verification complete
  (`$profileVerified`), so a refused restoration is never reported exact.
- **Test strength (should-fix, note).** The focused test now reads the launcher through the PowerShell parser: exactly one capture,
  under exactly one condition with no outer conditional, loop or script block; the condition is evaluated (Cavalier yes, mod-load
  smoke no, earlier selections kept, case-sensitive); the verification flag follows the profile check; line endings do not matter.
  It also drives the recovery admission (Cavalier admitted; save drift, a stray save receipt and the smoke shape refused; save-backed
  admitted). 22/0; each correction confirmed by reverting it (an outer save-backed gate, the old receipt, the flag never set, the
  admission removed, the save-digest proof removed), and passing with the launcher in either line-ending form.
- `Test-PersistenceProfileProtection.ps1` (which exercises the changed admission) passes 130/0 when the untouched
  `Recover-KmcPersistenceProfile.ps1` is LF; on a CRLF checkout its final source pin fails identically on `a280ff19` (before this
  change), so it was recorded rather than added to the gate.
- Gate on `07c2dbeb`: `TIER FAST PASS=12 FAIL=0` (2.73 min). Ledger: 77.5 of 90 min.

Codex round 31 required three should-fix changes; corrected in `915baeb2`:

- **Replay.** The no-save Cavalier admission for post-transaction profile recovery now also refuses a run whose launcher already
  settled the profile (its `profile-cache-changes.json` receipt exists, written whenever the game exited in time), so only the
  deferred late-exit case is admitted and a settled PASS is never replayed over a newer value.
- **Settlement placement.** The focused test refuses any condition, loop, function or script block around the settlement block
  itself (a save-backed-only settlement fails it).
- **Flag initializer.** The test pins `$profileVerified=$false` exactly, at script level, before settlement.
- Focused test 24/0, each case confirmed by reintroducing it; `Test-PersistenceProfileProtection.ps1` 130/0 (LF recovery tool, as
  before). Gate on `915baeb2`: `TIER FAST PASS=11 FAIL=0` (1.48 min). Ledger: 79.0 of 90 min.

Codex round 32 required changes (the receipt was the wrong discriminator: a refused settlement still writes it, and a failed receipt
write after a good settlement leaves it absent); corrected in `07eb49ba`:

- The launcher writes `cavalier-profile-settled.json` for the Cavalier run immediately after `Wait-KmcPersistenceProfileUnchanged`
  succeeds (inside the settlement try, before `$profileVerified`); post-transaction recovery refuses a run with that marker and
  admits one without (a late exit, or a settlement refused, for example by a dialog at exit). Accepted residual: if the marker write
  itself fails after a good settlement, the run fails with that error, its lock is abandoned, and the operator's recovery still
  requires the reviewed current UMM and PlayerPrefs hashes.
- The focused test requires restoration and the receipt to be the settlement block's own two statements (nothing nested between),
  pins the marker's position and drives both recovery outcomes (marked: refused; receipt only: admitted). 27/0; an inner
  save-backed wrap, a marker before restoration and an admission reading the receipt each fail it.
- `Test-PersistenceProfileProtection.ps1` 130/0 (LF recovery tool). Gate on `07eb49ba`: `TIER FAST PASS=11 FAIL=0` (1.56 min).
  Ledger: 80.6 of 90 min.

**Review route change (2026-12-13, owner).** Codex round 33 on `b73e2089` was started and stopped unfinished (a lane hold for
Waking Rune); it produced no verdict. The owner then retired the direct Codex review: from here the owner sends each completion to
Pro. State at the switch: current source `07eb49ba`, records `b73e2089`; the launcher safety change has no accepting review yet
(rounds 30 to 32 required changes, all corrected and gated, but not re-reviewed). Still pending, in order: that review; a fresh
diagnostic package and launcher WhatIf on the reviewed commit; then the owner-authorized single unattended
`cavalier-private-publication` run (main menu only, no save, no retries) once Waking Rune and every other game operation are idle,
reporting the five publication assertions and the before-and-after restoration evidence. Known test caveat: the two CRLF-literal
source checks in `Test-CavalierPublicationScenario.ps1` fail on an LF working copy, and the LF-literal final pin in
`Test-PersistenceProfileProtection.ps1` fails on a CRLF one; both predate this change. Ledger: 80.6 of 90 min.

## The authorized publication run (2026-12-13)

Pro accepted the launcher and probe corrections at `07eb49badc5455125ab1d4d20b515addba61d1c4` for exactly one unattended
`cavalier-private-publication` run (main menu only, no save, no retry), with a recovery restriction: never the default stale-lock mode of
`Recover-KmcPersistenceProfile.ps1`; if cleanup is incomplete, keep the machine reserved, preserve everything, report, escalate.

**Freeze.** Chassis #91 at archive `ac4b11f6` (reviewed source `0db3c378`, an ancestor of the reviewed bond source). #92's records head
was `f05e918a`: `07eb49ba..f05e918a` changes only `CURRENT.md` and this handoff. Clean disposable worktree
`worktrees/kmc-cav-01-final-07eb49ba` at the full reviewed hash on the local alias branch `codex/mounted-combat-cavalier-bond-07eb49ba`
(the older `kmc-cav-01-final-H` worktree and its alias branch at `77cd7005` are kept intact). Window: until 2026-12-14 04:38 UTC. Ledger
`cavalier-sprint01-20261212` read before planning: 80.57 of 90 min (63 entries).

**Lane.** No Kingmaker process, no runtime lock, no other lab lock; the owner's own RDP session was active (Steam running, no game).
Waking Rune and Factory-Repair were told and acknowledged; both hold until "restored".

**Package (Windows PowerShell 5.1, `scripts/Package.ps1 -ArtifactQualifier cavalier-bond-07eb49ba`, 1.2 min).**
`artifacts/KingmakerMountedCombat-0.2.21-cavalier-bond-07eb49ba-diagnostic.zip`: SHA-256 `a2c809842ff5fc3078a48c112cdc7719513d47d568e75382fee55a4b0850f3d3`;
manifest SHA-256 `9875f2d190f4784b1e8bf9153208b53bece5d1e866396359ca1cb5e44895b7a0` (branch `codex/mounted-combat-cavalier-bond-07eb49ba`, commit
`07eb49ba...`, worktreeClean, qualificationEligible); DLL SHA-256 `65217e4d80b18fbd7f2a047efa11d444932c06b629499f522adc8b89e0fb70e6`;
MVID `7a78c274-7cd4-445d-9633-e738d5f52387`; version 0.2.21 (unchanged). Log `analysis-cache/cavalier-sprint01-20261212/package-07eb49ba.log`.

**WhatIf** (run `cavalier-publication-07eb49ba-whatif-1`): full purity check PASS ("no evidence, lock, transaction, Mods, process, game,
or save mutation occurred"), 0.49 min; ledger 81.0 of 90. Log `whatif-07eb49ba.log`. Independent read-only intake readings just before
launch: `independent-before-07eb49ba.json` (Params.xml `d5985a92...`, 66 PlayerPrefs values, 1057 Mods files, 95 save files).

**The live run** (run `cavalier-publication-07eb49ba-live-1`, `-Confirm:$false`, no `-SaveAccessAllowed`; game 19:52:12 to 19:52:45 UTC,
launcher 19:51:49 to 19:52:53; ledger charged 1.18 min, now 82.18 of 90). Log `live-07eb49ba.log`; evidence
`runtime-evidence/cavalier-publication-07eb49ba-live-1/`. **Final result: FAIL** (`Test-RuntimeResult.ps1`: "Runtime result does not
prove no-save protection"). The game result was structured and read (FAIL, 3 of 5 assertions):

| Observation | Result |
| --- | --- |
| Cavalier starts absent | PASS (class list of 49, Cavalier `a6e90935699aeabbd4a3f3b15fe9f5f0` absent, nothing published) |
| Publication succeeds | **FAIL**: refused before any write: "the borrowed blueprints do not fit: the martial weapon proficiency 203992ef5b35c864390b4e4a1e200629 grants ... weapons [... ,Estoc,4934986] with components [AddProficiencies, PrerequisiteNotProficient, CanHoldIn1Hand, PrerequisiteNoClassLevel x3, PrerequisiteNoArchetype x2, AddFactIfFeature, AddProficienciesIfFeature x5]" |
| Ordered list gains exactly Cavalier at the end | **FAIL** (consequence: the published list equals the original 49) |
| Publication withdrawn | PASS vacuously (nothing published; `withdrawAttempts` 0, no withdraw error) |
| Original ordered list returns exactly | PASS (after-list equals the original, same order) |

Game mode `None`, no loaded area, 0 save and 0 load requests, 10 frames, 32.4 s; ordinary startup otherwise clean (KMC 0.2.21 loaded;
game 2.1.7b, UMM 0.33.0.0, Harmony12 1.2.0.1 as pinned). The lists are in `runtime-game-result.json` (`cavalierPublication`).

**Native finding (product).** The owner's installation carries other mods that extend the martial weapon proficiency
(`203992ef...`) with an extra weapon category (`4934986`) and conditional grant components (`AddFactIfFeature`,
`AddProficienciesIfFeature`, `CanHoldIn1Hand`). `CavalierClassBlueprints.ProficiencyFits` refuses any donor component that could grant
something other than its proficiencies, so the class is never offered there. The refusal itself behaved as designed (actionable
diagnostic, no half-published class, list unchanged: evidence for C01A-3), but it means the class cannot be offered in this modded
installation. A design decision is needed (own proficiency features instead of borrowed donors, or an explicit tolerance for
foreign conditional components); not changed in this frozen run.

**Restoration (separate from the game outcome).**

- Stable game exit: yes (attributed process exited; no Kingmaker process afterwards).
- Authorization cleanup: `runtime-state/cavalier-publication-authorization.json` and the live lock file are gone.
- Mods: restored exactly; digest before `d3ba94b1...` = restored `d3ba94b1...` (1057 files); independent listing hash unchanged
  (`2366cd50...`). One expected runtime write (KMC's DLL cache) and one known unexpected write, `ZFavoredClass/loaded_blueprints.txt`,
  quarantined at `runtime-staging/cavalier-publication-07eb49ba-live-1/Mods-staged-after/ZFavoredClass/loaded_blueprints.txt` (as the
  mod-load smoke does).
- Protected save metadata: exact; inventory digest before `6a8a8ad1...` = restored; independent listing unchanged (95 files, `435fae90...`).
- Combined transaction and Mods transaction: phase `restored`, no restoration errors.
- **UMM Params.xml: NOT restored.** Restoration refused: "UMM parameter delta is outside the observed native startup append." The only
  difference is `<LastUpdateCheck>` 2026-12-09T12:29:11 to 2026-12-13T14:52:43-05:00 (UMM's periodic update check came due). The
  ordinary startup rule (`Assert-KmcNativeUmmStartupDelta`) admits only the historical SkipIntro append; the forward-only
  `Step-KmcUmmLastUpdateCheck` rule exists but applies only in the base-game and removal-observer modes. Current Params.xml
  `9252b0be...`; preserved original `runtime-backups/profile-cavalier-publication-07eb49ba-live-1/Params.xml` = snapshot `d5985a92...`.
- **PlayerPrefs: NOT restored** (the refusal came before any write). Exactly two Unity values differ: `unity.player_session_count`
  2338 to 2339 and `unity.player_sessionid` (new id). Snapshot in `runtime-backups/profile-cavalier-publication-07eb49ba-live-1/snapshot.json`.
- Profile files: `profile-cache-changes.json` records no admitted cache change and `profileBytesRestoredExactly=false` (verification
  did not complete). No settled marker (correct: settlement did not succeed).
- **Lock: still held** (`runtime-state/active-transaction.lock`, run `cavalier-publication-07eb49ba-live-1`, owner process 38144 exited):
  the launcher abandoned it because save protection did not pass.
- Nothing recovered or edited by hand. The machine stays reserved (the other sessions hold until "restored").

**Why no recovery was attempted.** The permitted sequence (guarded transaction recovery, then profile recovery with
`-AfterTransactionRecovery` and reviewed current hashes) would reach the same `Assert-KmcNativeUmmStartupDelta` refusal, so it cannot
finish without a reviewed decision. Escalated to Pro with two options: (a) a reviewed change applying the existing forward-only
`LastUpdateCheck` rule to the ordinary startup path, then the permitted sequence restores Params.xml and the two Unity values
byte-exact from the preserved backup; or (b) the owner accepts the three native values as they are (what any ordinary launch
writes) and only guarded transaction recovery closes the lock. Either needs Pro's and the owner's decision.

**Combined clean-worktree check: not run (gap).** `Gate-Cavalier.ps1` in the clean worktree refused: "A protected runtime/strict build
reservation is active" (the held lock). Exact-source receipts that do exist: `bond-fast-07eb49ba.log` (`TIER FAST PASS=11 FAIL=0`,
1.56 min, in the bond worktree at HEAD `07eb49ba`, focused profile protection 27/0, bond 120/0, chassis 120/0, publication scenario
68/0, components 1640/0). The earlier clean run at `77cd7005` covers only that snapshot.

**Contract evidence (C01A-1 to C01B-3).** Offline: all six contracts have focused offline evidence (graph, tables, orders, Paw rules,
registration and refusal, ranks and ledger, Paw ownership, claims, removal guards) in `Test-CavalierChassis.ps1` and
`Test-CavalierBond.ps1`. Native, from this run: the class registers in the real game, stays hidden (absent from the native list at
the main menu), and a publication refused by the donor check leaves the list exactly unchanged with an actionable diagnostic (C01A-3,
partial). Not observed natively: publication and withdrawal themselves, and everything behind level-up (C01A-1, C01A-2, C01B-1 to
C01B-3). The native milestone stays open.

**Follow-ups recorded (not done here).**

1. Profile recovery default path: `Recover-KmcPersistenceProfile.ps1` without `-AfterTransactionRecovery` (stale-lock mode) does not
   check the Cavalier settled marker. Before any broader recovery use, make that entry refuse a no-save Cavalier transaction or enforce
   the same marker and save-proof safeguards; exercise the real entry point with an original stale lock, marked and unmarked states,
   and an unchanged save-backed control.
2. Ordinary-path `LastUpdateCheck` rule (option a above), reviewed and tested with a forward and a backward timestamp.
3. The donor-fit decision for modded installations (the product finding above).

## Recovery, publication repair and the corrected run (2026-12-13, owner assignment)

The owner authorized option A (exact guarded recovery), the compatibility repair and one further corrected main-menu run, raised
`cavalier-sprint01-20261212` once from 90 to 120 minutes (recorded in the record's `allowanceAdjustments`: 65 prior entries and
4931 charged seconds kept; record copy `analysis-cache/cavalier-sprint01-20261212/preserved/budget-before-allowance-adjustment.json`),
and made Pro the primary reviewer with a fresh read-only Claude reviewer for changed production or safety code. Codex stays off.

### Recovery of `cavalier-publication-07eb49ba-live-1` (the original failure stays FAIL)

- Preserved first: the lock, both transaction receipts, the run evidence, the profile backup and the quarantine, 326 files, hashes in
  `preserved/original-cavalier-publication-07eb49ba-live-1.sha256` (lock `5d860730...`, combined `14f04f08...`, Mods `be1c48b2...`).
- Sibling checkout `worktrees/kmc-cav-01-recovery`, branch `codex/kmc-cav-01-recovery` from `07eb49ba`: the exact Pro-reviewed
  four-line patch in `Assert-KmcNativeUmmStartupDelta` (commit `dcbd045c`); committed blob `a724bdff...` became exactly
  `47f944f2a082d3e131afd6a45f22dd5b733bc958`. No other recovery code changed.
- Isolated sandbox cases (`Test-CavalierPublicationProfileProtection.ps1`, commit `33664074`, now 34/0): the observed stamps
  (`2026-12-09T12:29:11.275822-05:00` to `2026-12-13T14:52:43.5569735-05:00`) with SkipIntro installed and a forward stamp plus the
  SkipIntro append are admitted and restore the original bytes; unchanged input passes byte-identical; backwards, malformed,
  duplicated stamps and an unrelated edit beside the stamp are refused with the current bytes left alone. With the unpatched rule the
  two admitted cases fail (reproduction log `recovery-patch-reproduction-unpatched.log`). Profile protection 130/0 (LF recovery
  tool), base-game isolation 121/0.
- Preflight (`Recovery-Preflight.ps1`, read-only, `recovery-preflight-1.json`): no game; lock run, token
  `1a8ac87f...398d`, owner process exited; lock and both receipts byte-identical to the preserved copies; no save transaction, no
  prior recovery receipt, no settled marker; Mods `d3ba94b1...` and saves `6a8a8ad1...` equal the recorded digests; Params differs only
  by `LastUpdateCheck`; PlayerPrefs differ only by `unity.player_session_count` 2338 to 2339 and `unity.player_sessionid`; no profile
  delta; no authorization file. Pins: snapshot `4e04272f8d6d12f6f83d878d2ebc5749c54fe3eebc7ec98c5fd2c8b905c4f55b`, current Params
  `9252b0be4fd29adc9c6af22d31479fedfcd74e08b9c1422cbbe53a32839e696f`, current canonical PlayerPrefs
  `2df24bab57e7735f93b3740b52459a40106b9b00dc2c39ef01cb220616253a80`.
- `Recover-KingmakerRuntimeTransaction.ps1 -WhatIf`: purity PASS. Identity rechecked, then `-Confirm:$false` (a first attempt failed at
  argument binding before running, because pwsh passed the switch as a string; nothing executed): "PASS recovered transaction
  ...; Mods=d3ba94b1...; saves=6a8a8ad1...". The already-restored Mods phase is only re-verified, never replayed. Lock released.
- `Recover-KmcPersistenceProfile.ps1 -AfterTransactionRecovery` with the exact pins: `-WhatIf` PASS, then `-Confirm:$false`:
  "PROFILE RECOVERY PASS; exact actual intake restored". Receipt `runtime-evidence/cavalier-publication-07eb49ba-live-1/profile-recovery.json`
  (`mode` after-transaction-recovery, `nativeScenarioStatus` FAIL, no admitted cache change).
- Verified (`recovery-verify.json` plus independent readings): Params.xml byte-identical to the preserved original (`d5985a92...`,
  `LastUpdateCheck` back to 2026-12-09); PlayerPrefs equal to the snapshot (`819224c9...`; independent 66-value listing equal to the
  pre-run reading); no profile delta; Mods and save metadata exact (independent listings equal); no game, lock or authorization.
  Waking Rune and Factory-Repair were sent "restored" (20:31 UTC). Recovery charged no validation minutes.

### Product correction: verified proficiency extensions (the publication refusal)

- Diagnosis from the failed run's evidence and the installed mods' contracts (read-only decompilation into the session scratchpad;
  summaries only, nothing imported): the shared martial weapon proficiency `203992ef...` carries TweakOrTreat's
  `AddProficienciesIfFeature` (the stock race-restricted grants moved behind the racial weapon familiarity features) and
  `AddFactIfFeature` (grants a hidden `DwarvenWaraxeFullProfFeature` whose only component is Call of the Wild's
  `WeaponsFix+FullProficiency`, to dwarves with weapon familiarity), Call of the Wild's `HoldingItemsMechanics.CanHoldIn1Hand`
  (one-handed hold for a category; grants no fact), and an extra martial category `4934986` (already accepted by the superset rule;
  its defining mod was not verified and is not relied on). The donor rule refused any component other than AddProficiencies,
  Prerequisite or an empty AddFacts.
- Correction (`4f780a28`, `094045d0`, `6cc25d57`): `Integration/CavalierProficiencyExtensions.cs` keeps sharing the native
  proficiency facts (as the Gunslinger does) and admits exactly these extensions, each by defining assembly name, full type name and
  exact public field types, checked by content: the conditional proficiency grant only inside the donor's role (weapons for the
  weapon donors; the donor's own armor, never tower shields, for armor donors) and with a condition feature; the conditional fact only
  on weapon donors, only when it is exactly a `BlueprintFeature` carrying full-proficiency markers (and prerequisites) and nothing
  else; the one-handed hold and the full-proficiency marker only on weapon donors. Anything else still refuses the offer. Nothing
  loads, resolves or references another mod. Accepted extensions are written to the registration log with all their values.
  `Validate-Source.ps1` admits exactly the three private constants naming Call of the Wild (each once, in that file, which resolves
  no foreign type, and is used elsewhere only through `Admits` and `Describe`); any other mention still fails.
- Tests: the chassis probe builds the observed shapes from stub assemblies compiled per run with the mods' assembly names, type names
  and field shapes only (`TweakOrTreat`, `CallOfTheWild`, an impostor, and a second `TweakOrTreat` with a retyped and a renamed
  field): the observed modded martial donor and a Call of the Wild-only donor are offered; a buckler conditional on the shield donor is
  offered; with the modded donor the private publication appends exactly the Cavalier and its withdrawal restores the list; a late
  edit after registration is checked at publication (an unrelated grant refuses, verified extensions publish); fifteen refusals
  (stat-granting, empty, prerequisite-only or progression conditional facts; facts on armor donors; armor through the weapon donor;
  weapons or out-of-role armor on armor donors; conditional tower shields; no condition; a hold or a marker on armor donors; an
  impostor assembly; a retyped and a renamed field). Chassis 140/0. Reproduction: with no extension admitted the five positive cases
  fail with the run's refusal; removing each guard in turn fails exactly its case. Stock shape and ordinary play: the existing cases
  (stock donors offered, no ordinary publication caller, one class-list writer) are unchanged and pass.
- Multiclass ownership and respec: the Cavalier receives the same shared proficiency features as the fighter (no KMC grant, no
  copy), so a foreign extension is **expected** to reach a fighter/Cavalier once through the native fact. Not yet observed: the stub
  assemblies reproduce the foreign components' structure, not their behaviour, so the effective proficiencies at level-up, after
  respec and after reload remain a native check (Pro review, 2026-12-13).

### Default recovery entry (separate safety follow-up)

- `2cd103a5`: `Recover-KmcPersistenceProfile.ps1` without `-AfterTransactionRecovery` refuses a no-save Cavalier publication
  transaction before any change (dry run and real), naming the guarded route. `Test-CavalierProfileRecoveryEntry.ps1` runs the actual
  entry, as a child Windows PowerShell process, from a git-initialised copy of the scripts in a temporary lab, each case from an
  original stale lock made by the harness's own lock functions: unmarked and marked Cavalier transactions refused with the lock
  unchanged and no receipt; a save-backed control and the smoke shape still reach the dry-run PASS. With the fix reverted both
  Cavalier cases reach the dry-run PASS (the replay gap reproduced). The original recovery evidence is untouched (the test never
  uses the real lab).

### Independent review

- A fresh read-only Claude reviewer reviewed `ba676ae2..094045d0`: CHANGES REQUIRED (three should-fix: conditional fact subtypes,
  the validator exception's missing usage check, untested guards; six notes). All addressed in `6cc25d57` (above).
- Follow-up verification of `6cc25d57`: findings 1-3 resolved, one new blocking finding: the new registration-log helper recursed
  without bound through blueprint references, so a self-referencing prerequisite (a standard "cannot take twice" pattern) on the
  conditional fact or its condition would overflow the stack during registration in ordinary play (an uncatchable crash). Fixed in
  `85a8b6e6` (a blueprint prints only its identity; only the conditional fact's own components are expanded, one level); a probe case
  with self-referencing prerequisites on both registers, is offered and keeps every log line bounded (the unbounded version
  terminates the probe with StackOverflowException, exit 127). Final verification of `85a8b6e6`: **ACCEPT** (remaining notes:
  extension contents are recorded rather than pinned; assembly identity is the simple name, an inherent risk for unsigned mods;
  stub cleanup is best-effort).

### Combined clean check, package and WhatIf on the corrected source

- Reviewed source `85a8b6e6b717371b6a6da4a5c6d557fc81ffbf57` (contains reviewed chassis `0db3c378`). Clean disposable checkout
  `worktrees/kmc-cav-01-final-85a8b6e6` on local alias branch `codex/mounted-combat-cavalier-bond-85a8b6e6`.
- Combined clean check: `TIER FAST PASS=12 FAIL=0` (2.6 min; components 1640/0, bond 120/0, chassis 142/0, publication scenario
  68/0, profile protection 34/0, recovery entry 4/0, base-game isolation, startup smoke, persistence contracts, Paladin readers).
  Log `analysis-cache/cavalier-sprint01-20261212/final-fast-85a8b6e6.log`. (On `6cc25d57` the bond worktree's gate also ran tier
  selection: 13/0.)
- Package (Windows PowerShell 5.1, `-ArtifactQualifier cavalier-bond-85a8b6e6`):
  `artifacts/KingmakerMountedCombat-0.2.21-cavalier-bond-85a8b6e6-diagnostic.zip` SHA-256
  `e74c500b2c386367eb3555856318bbfa768839ea7c5c37675fcb402a2a3097d8`; manifest `629cdbe3ccf6ccdcbae7a8103b0a946458e3e0bd31cc95cf0e1ec2aea8f5d28b`
  (worktreeClean, qualificationEligible); DLL `00960903f86b62d1b1c3883481518221f0b9aea740b35d9a63dfbab8c2ad5ad4`; MVID
  `aa019763-5708-4078-91a1-d509e22b6219`; version 0.2.21 unchanged. Log `package-85a8b6e6.log`.
- Launcher WhatIf (run `cavalier-publication-85a8b6e6-whatif-1`): full purity PASS. Log `whatif-85a8b6e6.log`.

### The corrected run: PASS

Run `cavalier-publication-85a8b6e6-live-1` (the one further run the owner authorized, after a material correction; launcher 21:20:44
to 21:22:00 UTC; `-Confirm:$false`, no `-SaveAccessAllowed`; lane reserved with Factory-Repair and the Gun Chemist session, both
released afterwards). Log `live-85a8b6e6.log`; evidence `runtime-evidence/cavalier-publication-85a8b6e6-live-1/`. Both readers PASS
("Runtime scenario PASS"); game result SHA-256 `d3834eee...`.

| Observation | Result |
| --- | --- |
| Cavalier starts absent | PASS (49 classes, `a6e90935699aeabbd4a3f3b15fe9f5f0` absent) |
| Publication succeeds | PASS (no publish error) |
| Ordered list gains exactly Cavalier at the end | PASS (published list = the 49 originals in order, then the Cavalier) |
| Publication withdrawn | PASS (`withdrawAttempts` 1, no withdraw error) |
| Original ordered list returns exactly | PASS (after-list = the original 49, same order) |

Game mode `None`, no loaded area, 0 save and 0 load requests, 10 frames, no errors. Restoration: game exited; no lock and no
authorization file remain; Mods restored exactly (`d3ba94b1...` before and after; independent 1057-file listing unchanged), with the
known `ZFavoredClass/loaded_blueprints.txt` runtime write quarantined in the run's staging folder; save metadata exact (`6a8a8ad1...`;
independent 95-file listing unchanged); UMM Params.xml and PlayerPrefs restored and verified (Params byte-identical to the intake,
`LastUpdateCheck` back at 2026-12-09; PlayerPrefs equal to the intake listing); `profile-cache-changes.json`
`profileBytesRestoredExactly=true` with no admitted cache change; settled marker `cavalier-profile-settled.json` written. Ledger
92.82 of 120 min (the run charged 1.57).

**What this proves and what it does not.** Natively, in the owner's real modded installation: the class registers hidden, the
private publication appends exactly the Cavalier and its withdrawal restores the exact class list, and the guarded run restores
every protected surface. It does not exercise level-up, the order or companion choices, pets, respec, death, persistence or
cold-load (C01A-1, C01A-2 and C01B-1 to C01B-3 stay offline-only); the native milestone remains open.

### Contract evidence after this checkpoint

- C01A-1 (graph, tables, orders): offline (chassis probe). Native: registration of the graph in the real game (not the level-up view).
- C01A-2 (order skills, Paw race, pets cannot take Cavalier): offline only.
- C01A-3 (registration, refusal, no half-published class, hidden in ordinary play): offline, plus native: the first run's refusal left
  the list unchanged with an actionable diagnostic; the corrected run published and withdrew exactly.
- C01B-1 to C01B-3 (ranks, Paw ownership, lifecycle and persistence): offline only.

### Next: the isolated level-up and cold-load milestone (proposal, not run)

The smallest separate authorization: a qualified disposable fixture save (this machine has none: no `KMC_AUTOMATION_BASELINE` or
Working fixture; owner provenance or an authorized isolated save root), a guarded Cavalier level-up route with readers (the existing
chunk7 progression scenario family is the pattern), and a fresh ledger of about 90 minutes (fixture qualification about 15, then runs
of 4 to 6 charged minutes). Cases in charter batches of at most five selections and two attempts each: A (human with Horse; halfling
with Paw; continuing the KMC dog; an incompatible pet refused; the existing Paladin regression), B (pet advancement L1 to L4 and a
second pass; Paladin 5 then Cavalier; Cavalier then Paladin 5; order switch and cancel in preview), C (respec watching the detached-pet
limitation; death and recovery; cold reload of a valid pair; benched-owner removal; an unchanged older save).

Costs of this assignment: validation 82.18 to 92.82 of 120 min (clean gates and WhatIf 6.4, live run 1.57); recovery charged none.
