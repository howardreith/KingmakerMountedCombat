# Cavalier Sprint 01A: chassis (handoff)

Charter: `docs/missions/cavalier/Kingmaker-Cavalier-Charter.md` (revision 1, draft PR #90), Sprint 01, child `chassis`,
acceptance IDs C01A-1 to C01A-3. Branch `codex/kmc-cav-01-chassis` from main `19551933` (0.2.21 plus records), draft PR #91.

## Owner decisions for this sprint (2026-12-12)

- The sprint kit (`sprints/01-foundation/contracts.json`, START-HERE, parent and child files) was not supplied. The owner chose
  to use the charter's Sprint 01, 01A and 01B text as the parent and child contracts. Nothing was captured in a controller.
- Review route: developer self-review, then the direct read-only Codex review used since 2026-12-09 (no agent-review
  controller sprint, enrollment or clock). The 12-hour development allowance is tracked by wall clock from 16:15 UTC.
- Validation budget: workflow budget `cavalier-sprint01-20261212` (90 minutes, `scripts/WorkflowBudget.ps1`).

## What the chassis delivers

- `src/KingmakerMountedCombat/Domain/CavalierProgressionTable.cs`: the charter's level contract as plain data. BAB L, good
  save 2 + L/2, poor save L/3, B = 1 + L/4, Challenge uses 1 + (L-1)/3, the full grant table for both paths (base and
  Gendarme), the six orders with their class skills, Paw's halfling rule, the pet rule. `ImplementedGrants` decides what the
  class progression binds: in this child proficiencies, the order choice and the base combat picks.
- `src/KingmakerMountedCombat/Domain/CavalierBlueprintIds.cs`: 10 active and 42 reserved identities, each
  MD5("KMC.Cavalier/" + key), written out as constants. Reserved ones (bond, Gendarme, Challenge, charges, Tactician,
  Banner, the 18 order abilities, the level 8 mounted feat choice) are never registered, but registration refuses if another
  blueprint holds one.
- `src/KingmakerMountedCombat/Integration/CavalierClassBlueprints.cs`: one transaction. Every identity is checked free and
  every native input resolved and checked before the first library write; a fault during the writes removes exactly what was
  written. The graph validates itself before and after the writes.
- `src/KingmakerMountedCombat/Integration/CavalierClassService.cs`: registers the graph after the native library and
  localization exist (composition root, beside the Horse service). It never publishes the class. The only way into
  `BlueprintRoot.Progression.CharacterClasses` is `SetPrivatePublication`, an exact append lease for the isolated test
  registration; no production path calls it. The registered blueprints stay in the library, so a save that names them loads.
- `MountedRemovalPreparation.RegisteredBlueprintGuids` names the 10 active Cavalier identities.

The class: d10, 4 + Int ranks, full BAB, good Fortitude, poor Reflex and Will (the native `BABFull`, `SavesHigh`, `SavesLow`
tables, each checked at levels 1 to 20 before use), class skills Athletics, Mobility and Persuasion, a proficiency feature
(simple and martial weapons, light, medium and heavy armor, shields; the armor and shield features are checked by what they
grant, and none may grant tower shields), the Fighter's starting gold, items and appearance (copied arrays), recommended
Strength, Constitution and Charisma. Level 1: proficiencies and the order choice (one obligatory pick of six). Levels 6, 12
and 18: the native Fighter bonus combat feat selection. No other level entry exists yet: unimplemented grants keep only their
reserved identity (no inert button). Class prerequisites: the vanilla `PrerequisiteNoClassLevel(AnimalClass)` (the
Gunslinger 0.0.154 fix) and `CavalierNotPetPrerequisite` (refuses any unit with a master, which also covers a companion
levelled without animal levels, such as through Call of the Wild's level-up screen).

Orders are `BlueprintProgression`s of this class with no level entries yet. Each carries its class skills as native
`AddClassSkill` components (Sword and Shroud: Knowledge (World) and
Lore (Religion), the first since alpha 5; Lion: Knowledge (World); Cockatrice: none; Paw: Lore (Nature); Flame: Knowledge (World) and Lore (Nature)), five hidden `PrerequisiteNoFeature` exclusions (one per other
order) and, for Paw only, a visible native `PrerequisiteFeature(HalflingRace)`.

### Native blueprints used (by GUID)

| Role | GUID | Expected name | Check |
|---|---|---|---|
| Fighter class (kit, appearance) | 48ac8db94d5de7645906c7d0ad3bcfbd | FighterClass | type |
| Animal companion class (excluded) | 4cd1757a0eea7694ba5c933729a53920 | AnimalClass | type |
| Full BAB | b3057560ffff3514299e8b93e7648a9d | BABFull | type, values 1-20 |
| Good save | ff4662bde9e75f145853417313842751 | SavesHigh | type, values 1-20 |
| Poor save | dc0c7c1aba755c54f96c089cdf7d14a3 | SavesLow | type, values 1-20 |
| Simple weapons | e70ecf1ed95ca2f40b754f1adb22bbdd | SimpleWeaponProficiency | weapon grant, no armor |
| Martial weapons | 203992ef5b35c864390b4e4a1e200629 | MartialWeaponProficiency | weapon grant, no armor |
| Light armor | 6d3728d4e9c9898458fe5e9532951132 | LightArmorProficiency | grants exactly Light |
| Medium armor | 46f4fb320f35704488ba3d513397789d | MediumArmorProficiency | grants exactly Medium |
| Heavy armor | 1b0f68188dcc435429fb87a022239681 | HeavyArmorProficiency | grants exactly Heavy |
| Shields | cb8686e7357a68c42bdd9d4e65334633 | ShieldsProficiency | light and heavy shield (buckler allowed), no tower |
| Combat picks | 41c8486641f7d6d4283ca9dae4147a9f | FighterFeatSelection | type |
| Halfling race (Paw) | b0c3ef2729c498f47970bb50fa1acd30 | HalflingRace | type |

The first nine and the combat-pick selection are the identities the Gunslinger mod's class has used in play. Medium armor and
shields are not used by another project here; the halfling race is from this repository's Sprint 5 small-rider scenario.
The real names are logged at registration ("Registered the unpublished Cavalier class graph ... native inputs: ..."); no game
run has recorded that line yet.

## Evidence by acceptance ID (offline; candidate `1fc27e87`)

Gate: `scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-CavalierChassis.ps1, Test-MountedShieldSelectionRollback.ps1,
Test-MountedPresentationContracts.ps1, Test-TierSelection.ps1` through the lab wrapper
`analysis-cache/cavalier-sprint01-20261212/Gate-Cavalier.ps1`, budget `cavalier-sprint01-20261212`:
`TIER FAST PASS=7 FAIL=0` (3.63 min). Components 1637/0 (7 new Cavalier cases), Validate-Source 154/0, Cavalier chassis
61/0, selection rollback 68/0, presentation contracts 239/0, tier selection 30/0 (selected because the impact map changed).
Log `fast-1fc27e87.log` (`b4162df8...`). DLL `e7d3ef4354861104b0da33f4f53db732dd2a45f8e2b65b387915e0c80cbd0130` (not packaged).

`Test-CavalierChassis.ps1` runs the compiled `CavalierClassBlueprints.Register` and `CavalierClassService` on genuine
Kingmaker objects created without the engine (the installed Assembly-CSharp, hash-pinned). The native stand-ins carry the
real types; their names and table values are the probe's own (what the real blueprints hold is a native observation).

- **C01A-1** (graph, twice): one class; d10, 4 ranks, no spellbook; BAB and saves read through the native `GetBonus` at every
  level, +20/+12/+6/+6 at 20; class skills; the six proficiencies; the Fighter kit copied; level layout
  `1:CavalierProficiencies+CavalierOrderSelection`, combat picks at 6/12/18, every other entry empty; six orders offered
  once; the animal exclusion. A second, fresh library gives the same identities and layout, and both graphs self-validate.
  Component tests check every level of the charter table for both paths.
- **C01A-2**: each order grants its own skills once from its own fact; the class carries none. Native `PrerequisiteFeature`,
  `PrerequisiteNoFeature` and `PrerequisiteNoClassLevel` decide: Paw open to a halfling and refused to a human, a gnome and a
  human whose race fact is unchanged by Reduce Person; the other five open to all; a cavalier with an order can take no
  second one. Native `MeetsPrerequisites` refuses a pet with animal levels and a pet without them; the control shows the
  animal-level rule alone would admit the second (the Call of the Wild route). Order options are rank 1, prerequisites on.
- **C01A-3**: a second initialization in the same library is refused with "already held by BlueprintCharacterClass
  'CavalierClass' ... nothing was changed" and the library is byte-for-byte the same (dictionary and list by reference). A
  missing BAB table, halfling race or shield proficiency, a foreign blueprint on an active or a reserved identity, a
  changed native save table and a shield feature that grants tower shields are each refused with an actionable message,
  and nothing is published; the foreign blueprint keeps its place. A fault at the sixth library write removes the five
  written. Registration leaves the class list untouched; the private lease appends once, adds nothing a second time, refuses
  to overwrite a foreign edit, and withdraws to the exact original. Source checks: one writer of the class list, no
  ordinary caller of the private publication. No Cavalier identity equals another KMC identity; the removal guard names the
  10 active ones and no reserved one.

## Not verified (native or human)

- No game run. This machine has no qualified disposable KMC fixture, and the installed game holds the owner's playthrough.
  Pending native observations: the real GUID-to-name identities above; the class in the native level-up screen under the
  private publication (L1 order choice, preview switching between orders and cancelling with no lingering class skill or
  free pick, Paw refused to a non-halfling with its tooltip); the absence of the class from character creation, mercenary
  hire and level-up without it; a companion's level-up under Call of the Wild.
- The class uses the Fighter's icon and appearance as placeholders (charter 08A owns presentation). Since 2026-12-25 the class has its own
  outfit (OUTFIT-CANDIDATES.md); the Fighter's clothes are only the fallback.

## Reviews

- **Codex round 1** on `a728c85f` (12.8 min, read-only snapshot; brief, result and events in the lab's
  `analysis-cache/cavalier-sprint01-20261212/chassis-codex-r01/`): CHANGES REQUIRED, 3 blocking, 9 should-fix, 1 note.
  Corrections in `e77042f0`:
  - B1 a list write fault after the dictionary write left the class registered: each blueprint is tracked before either
    write, and rollback takes it out of both (gate: a fault injected at the first list write).
  - B2 teardown after a foreign edit left the class published: withdrawal keeps the other mod's change and takes out only
    the Cavalier entry (gate: foreign edit, then withdrawal).
  - B3 a foreign blueprint on a reserved identity stopped registration and so the loading of saved Cavaliers: reserved
    clashes are now warnings in the registration log; only an active clash refuses.
  - S1 a second service faulted on its own retained graph: the process-wide retained graph is adopted unchanged when the
    library still holds exactly it.
  - S2 a logging fault after commit destroyed the committed graph: state is committed first; reporting cannot undo it.
  - S3 publication now also refuses a list that holds another class with the Cavalier identity.
  - S4 and S5 borrowed identities are checked by what they are: the race must be `Race.Halfling`, the combat pick a
    non-empty combat feat choice, the weapon families must each include named witnesses (simple: dagger, club,
    quarterstaff, spear, light crossbow, and no martial witness; martial: longsword, greatsword, scimitar, longbow), the
    shield feature exactly buckler, light and heavy shield. Each wrong donor has a refusal case.
  - S6 the removal guard names Cavalier identities only when this process registered them.
  - S7 the gate pins the service: only its two overloads and Dispose name the publication, and `Update` touches no class
    list.
  - S8 the gate checks the order menu holds exactly the six order progressions by reference.
  - Note: Cavalier text is added to the localization pack only after a committed registration.
  - S9 (the preview transition of an order change is not exercised) is accepted as a limit, not corrected: it needs the
    native level-up. The gate's labels now say "structure", and the transition is listed as a pending native check.
  Gate on `e77042f0`: `TIER FAST PASS=6 FAIL=0` (0.49 min; chassis 72/0, components 1637/0, selection rollback 68/0,
  presentation contracts all pass). Log `fast-e77042f0.log`.
- **Codex round 2** on `b105d13a` (14.8 min): CHANGES REQUIRED, 2 blocking, 9 should-fix, 1 note. Corrections in `f975aa19`:
  - B1 (reverses round 1 S6) the removal guard always names the active Cavalier identities, registered or not: a save from an
    earlier run can name them, and removal must err toward refusal. A foreign blueprint on a Cavalier identity can then cause
    a false refusal, never a false approval.
  - B2 disabling KMC (and the session stop that uses the same step) withdraws the private publication before the Horse
    selection's disable, whatever that answers. Not exercised offline (the composition root needs the game); the service's
    withdrawal itself is.
  - S3 publication binds its list's accessors; withdrawal and Dispose use only those, so they always act on the published
    list; the lease is held before the write, so a write that fails after assigning is still withdrawn.
  - S4 a reserved-identity clash keeps saved Cavaliers loadable but refuses new publication.
  - S5 retained graphs are kept per library (A, B, A adopts A's graph).
  - S6 adoption validates the order menu by reference and that no other object carries a Cavalier identity in the canonical
    list.
  - S7 more weapon witnesses (heavy crossbow, shortbow), and the registration log now records every armor and weapon each
    donor grants, so the first game run shows the actual families. Completeness against the real donors is a native
    observation.
  - S8 the combat pick must hold no null entry and at least one combat feat.
  - S9 the animal class must be the native root's animal companion class; the fighter donor must use full BAB, good
    Fortitude, poor Reflex and Will and carry a starting kit.
  - S10 the live removal assessment names a party Cavalier's class levels and active Cavalier facts.
  - S11 the gate drives the service: `TryRegister` with a report that throws, publication into a list, foreign edit and
    withdrawal, `Dispose` on a published list, a write that throws after assigning, a reserved-identity clash. Source pins:
    the publication is named only by its two overloads and one assignment writes the class list.
  - Note: the tower-shield case keeps the buckler, so it fails only for the tower shield; the reduced human remains a
    documentation case (the rule reads only the race fact).
  Gate on `f975aa19`: `TIER FAST PASS=6 FAIL=0` (0.51 min; chassis 85/0, components 1637/0, selection rollback 68/0).
  Log `fast-f975aa19.log`.
- **Codex round 3** on `d49b8dd1` (11.9 min): CHANGES REQUIRED, 3 blocking, 9 should-fix, 1 note. Corrections in `4c555791`:
  - B1 a publication write that fails after assigning is taken back at once; a failed publication never leaves the class.
  - B2 every service stop (disable, session stop, update-failure cleanup) withdraws the publication: it is in `StopRepair`,
    which all three run, as well as in the disable step.
  - B3 publication and adoption check the library again (`LibraryDrift`): an active identity no longer held only by the
    Cavalier blueprint, or a reserved one now held by another, refuses.
  - S4 the production publication captures the progression root it published into.
  - S5 adoption requires the same root animal class; S6 adoption validates the BAB and save tables at every level and the
    order menu's prerequisites (no `IgnorePrerequisites`).
  - S10 teardown completes (state Disposed) even when its report throws.
  - S11 the "registered and unpublished" check now uses a list made before registration.
  - S12 the documented native GUIDs are pinned literally in the gate.
  - Declined, with reasons: S7 (complete weapon families) and S8 (only combat feats in the fighter's selection) and S9 (a
    melee item in the fighter's kit). The donors are the game's own Fighter blueprints, identified by GUID and checked by
    what they are; their exact contents are the game's and cannot be known offline. Requiring more would risk refusing the
    real donors. The registration log records every grant and the kit, so the first game run settles them. Note 13 (removal
    errs toward refusal when another mod owns a Cavalier identity) is the deliberate trade-off of round 2 B1.
  Gate on `4c555791`: `TIER FAST PASS=6 FAIL=0` (0.79 min; chassis 90/0, components 1637/0, selection rollback 68/0).
  Log `fast-4c555791.log`.
- **Codex round 4** on `895001d0` (12.6 min): CHANGES REQUIRED, 1 blocking, 6 should-fix, 1 note, now about the test-only
  publication. Corrections in `efa4eb4d`:
  - B1 a collision found at a repeated publication withdraws the existing publication.
  - S2 the production publication refuses when the active library is not the one the graph registered in, and a held
    publication answers only for the root it was made in.
  - S3 publication revalidates the whole graph against the library (`LibraryDrift` runs `Validate`): a changed order menu
    or a substituted object in the canonical list refuses.
  - S4 reserved clashes are checked live at publication (not the registration-time warning), and adoption no longer treats
    them as drift, so a second service adopts and the class becomes publishable once the identity is free.
  - S5 a teardown whose withdrawal fails stays undisposed with its publication held, so a later teardown retries.
  - S6 the withdrawal report in the disable step cannot interrupt the disable sequence.
  - Note 8: the registration log records how many feats the combat pick offers and how many are in the combat feat group.
  - Declined: S7 (the "registered and unpublished" check observes a local list). Registration code has no route to a class
    list; the source pin over `Update` and `TryRegister` is the check for that path.
  Gate on `efa4eb4d`: `TIER FAST PASS=6 FAIL=0` (0.89 min; chassis 97/0). Log `fast-efa4eb4d.log`.
- **Codex round 5** on `cfd63ecd` (14.3 min): CHANGES REQUIRED, no blocking, 6 should-fix. Corrections in `ff1957ad`:
  - S1 a replaced blueprint library is noticed in `Update`: the publication is withdrawn and the graph registered (or
    adopted) again in the new library. Not exercised offline (it reads the native library).
  - S2 a borrowed blueprint must carry the identity it is found under.
  - S3 each order's exclusions are checked by reference against the other five orders.
  - S6 adoption re-reports reserved identities claimed since registration.
  - S4 the unload cannot retry a failed withdrawal of the test publication; the composition root now logs an error telling
    the player to restart. Accepted as a limit of the test-only surface.
  - Declined: S5 (a different `-ProductDll` could publish in `Update`). The source pins describe the checkout the gate
    builds; `-ProductDll` exists for old/new comparisons, not to certify a foreign build.
  Gate on `ff1957ad`: `TIER FAST PASS=6 FAIL=0` (0.44 min; chassis 100/0). Log `fast-ff1957ad.log`.
- **Codex round 6** on `d774bb4c` (8.4 min): CHANGES REQUIRED, 1 blocking, 2 should-fix, 1 note. Corrections in `bc740e96`:
  - B1 a failed attempt destroys only the objects it created; an earlier committed graph in another library keeps its own
    (gate: a sentinel owned object survives a failing attempt).
  - S2 a fault belongs to its library: a replaced library is tried again (native `Update` path, not exercised offline).
  - S3 validation (and so adoption and publication) requires every referenced native blueprint (tables, animal class,
    combat pick, halfling race, the six proficiency facts) to resolve to itself under its own identity.
  - Note 4: `PrivatelyPublished` reports a held lease whatever happened to the list, so the unload warning cannot be
    skipped.
  Gate on `bc740e96`: `TIER FAST PASS=6 FAIL=0` (0.46 min; chassis 103/0). Log `fast-bc740e96.log`.
- **Codex round 7** on `5f9646b7` (14.2 min): CHANGES REQUIRED, no blocking, 4 should-fix, 2 notes. Corrections in `27c31d27`:
  - S1 registration also waits for the progression root (the animal companion class), not only the library and text.
  - S2 every copied starting item must resolve to itself in the library (before the first write, and on adoption).
  - S3 the proficiency feature must grant exactly the six donors, in order.
  - S4 destruction is injectable; the gate now fails an attempt after it created its objects (a write fault at the sixth
    dictionary write through `TryRegister`) and checks exactly those are destroyed and an earlier owned object is not.
  - Notes: success clears the failed library and its message; a validation fault (a null grant) is reported as drift and
    so withdraws a held publication instead of escaping.
  Gate on `27c31d27`: `TIER FAST PASS=6 FAIL=0` (0.44 min; chassis 106/0). Log `fast-27c31d27.log`.
- **Codex round 8** on `bc00249c` (10.5 min): CHANGES REQUIRED, 4 should-fix. Corrections in `39c3e25f`: a fault is retried
  when the library or the root's companion class changes, and waiting for the companion class is reported once; every
  option of the combat pick must resolve to itself; adoption requires a non-empty starting kit; the rollback test now
  records each created object and requires exactly one destruction of each. Gate on `39c3e25f`: `TIER FAST PASS=6 FAIL=0`
  (0.81 min; chassis 108/0). Log `fast-39c3e25f.log`.
- **Codex round 9** on `ef395576` (13.6 min): CHANGES REQUIRED, 4 should-fix, 1 note. Corrections in `9c3cab73`: a library
  repaired in place (its blueprint count changed) is retried after a fault; validation (so adoption and publication)
  requires a combat pick offering combat feats; the service now tracks every object an attempt creates through
  `CavalierBlueprintHost.Tracking`, whichever host creates it, and the gate's recording host no longer fills the service's
  list; the "non-combat pick" and "missing greatsword" cases each isolate their one condition. Declined: S3 (the PowerShell
  archive scanner `scripts/runtime/CurrentRemovalEvidence.ps1` lacks the Cavalier identities). It is the frozen reader of the
  historical P07 removal scenario and already lacks the later Riding Dog and Divine Mount identities; changing a reader
  changes its identity and its evidence. Cavalier removal evidence belongs to the charter's Sprint 08B scenarios and readers;
  the in-game guard (`RegisteredBlueprintGuids`, archive scan included) is authoritative. Gate on `9c3cab73`:
  `TIER FAST PASS=6 FAIL=0` (0.91 min; chassis 109/0). Log `fast-9c3cab73.log`.
- **Codex round 10** on `bdccafe1` (18.0 min): CHANGES REQUIRED, 3 should-fix, 1 note, all about a library changed inside one
  process (the game loads it once). Corrections in `49e1f3ee`: a fault in an unchanged library is retried at most every 30 s
  and a repeated failure is not reported again; a library rebuilt in place is noticed by a constant-time check of the class
  identity and registered again; validation reruns the six donor checks and the combat-pick check, so a shared donor edited
  after registration is caught on adoption and publication; the source pin counts every assignment to a class list. Gate on
  `49e1f3ee`: `TIER FAST PASS=6 FAIL=0` (0.42 min; chassis 111/0). Log `fast-49e1f3ee.log`.
- **Codex round 11** on `353ec07e` (15.5 min): CHANGES REQUIRED, 1 should-fix, 3 notes. Corrections in `c9a45b8c`: the identity
  checks index the canonical list once per registration (one scan instead of one per identity, which mattered for the
  30-second retry); a failure report is recorded only after the logger succeeds; the source pin also counts writes to a
  class-list slot. Declined: note 2 (4 + Int skill ranks). The class sets the native `SkillPoints = 4`; the Intelligence
  modifier is the engine's own level-up arithmetic, a native observation listed under "Not verified". Gate on `c9a45b8c`:
  `TIER FAST PASS=6 FAIL=0` (0.46 min; chassis 111/0). Log `fast-c9a45b8c.log`.
- **Codex round 12** on `f1b9c84c` (17.6 min): CHANGES REQUIRED, 1 should-fix, 2 notes. Corrections in `a266cc6c`: a proficiency
  donor that also carries a fact-granting component (`AddFacts`, `AddFeature*`, for example a tower shield proficiency) is
  refused, since the Cavalier would receive it too; validation and drift count the canonical list in one pass; a reserved
  identity held only in the canonical list (not the dictionary) has its own refusal case. Gate on `a266cc6c`:
  `TIER FAST PASS=6 FAIL=0` (0.45 min; chassis 113/0). Log `fast-a266cc6c.log`.
- **Codex round 13** on `6b8a007b` (15.4 min): CHANGES REQUIRED, 2 should-fix, 2 notes. Corrections in `7544d27f`: only donor
  components that actually grant something are refused (an `AddFacts` with no facts registers; round 12's rule was too
  broad); armor and shield donors must grant no weapons; any fault while checking drift is reported as drift (and so
  withdraws a held publication). The nested tower-shield case now uses a registered feature that really grants tower
  shields. Gate on `7544d27f`: `TIER FAST PASS=6 FAIL=0` (0.49 min; chassis 115/0). Log `fast-7544d27f.log`.
- **Codex round 14** on `0f235d8f` (13.1 min): CHANGES REQUIRED, 2 should-fix, 1 note. Corrections in `26eee24b`: a proficiency
  donor may carry only its `AddProficiencies` grants, prerequisites (they grant nothing; a donor with its own feat
  prerequisite still registers) and an `AddFacts` that grants nothing; anything else (a class skill, a fact, a feature) is
  refused; the combat pick must honor feat prerequisites (`IgnorePrerequisites` false); another class with the Cavalier
  identity in the published list withdraws the Cavalier at a repeated publication. Gate on `26eee24b`:
  `TIER FAST PASS=6 FAIL=0` (0.49 min; chassis 119/0). Log `fast-26eee24b.log`.
- **Codex round 15** on `1a558f0f` (12.2 min): CHANGES REQUIRED, 2 should-fix, 1 note. Rounds 12 to 15 alternated between a
  donor check too strict (a harmless component stopped registration, so a saved Cavalier could not load) and too loose (the
  Cavalier would receive something wrong). Correction in `d21e1eb5`, a split by consequence: registration refuses only on
  structural problems (an identity collision, a missing or wrongly typed native blueprint, a blueprint carrying another
  identity, the wrong root animal class). Everything about what the borrowed blueprints contain (the six proficiency donors
  and their components, the BAB and save tables, the combat pick, now also requiring a base-game combat feat, the halfling
  race, the fighter's tables and kit) is `DonorProblems`: logged at registration with the offending component types, and
  rechecked live, refusing the offer (private publication) while any holds. Adoption therefore accepts such a graph and the
  offer refuses it. The impostor-withdrawal case now checks the foreign class is kept by reference. Gate on `d21e1eb5`:
  `TIER FAST PASS=6 FAIL=0` (0.93 min; chassis 120/0). Log `fast-d21e1eb5.log`.
- **Codex round 16** on `c27402b6` (11.5 min): CHANGES REQUIRED, 3 should-fix, 1 note. Corrections in `f706c66f`: the donor
  reading for the registration log cannot fault registration (a malformed donor is only a `DonorProblems` entry); adoption
  recomputes the donor warnings; every offer-gate case now requires a successful registration or adoption with all active
  identities resolving, a refusal that starts "The Cavalier class is not offered", and an unchanged class list; the
  retained-graph cases keep their change while a second service adopts the same graph object and attempts publication.
  Gate on `f706c66f`: `TIER FAST PASS=6 FAIL=0` (0.76 min; chassis 120/0). Log `fast-f706c66f.log`.
- **Codex round 17** on `379a5d65` (14.3 min): CHANGES REQUIRED, 1 should-fix (test strength), 2 notes. Corrections in
  `6ca32d05`: a refused offer must leave the class list's own entry (the fighter, by reference), not only the same array;
  donor diagnostics are null-safe, so one malformed donor does not hide the others; the retained-shield case checks the
  adopted graph's refreshed donor warnings. Gate on `6ca32d05`: `TIER FAST PASS=6 FAIL=0` (1.39 min; chassis 120/0). Log
  `fast-6ca32d05.log`.
- **Codex round 18** on `0db3c378` (13.2 min): **VERDICT: ACCEPT**. Two notes, recorded, not corrected here: (1) when the
  private publication's write assigns and then throws, the rollback restores the original entries in a new array (the class
  is withdrawn; a caller holding the old array reference sees a detached copy); (2) the donor cases with a prerequisite and
  with an empty `AddFacts` are exercised through registration only, not through a successful publication. Note 2 is taken
  up in the bond child's gate.

## Finalization

- Reviewed source **H = `0db3c37804d20a846f3e3c337827d049782cbfdc`** (accepted by Codex round 18; its product commit is
  `6ca32d05`, the last gate `TIER FAST PASS=6 FAIL=0`, chassis 120/0, components 1637/0, selection rollback 68/0,
  presentation contracts all pass; DLL not packaged).
- Archive commit **A**: the head of `codex/kmc-cav-01-chassis` (draft PR #91) after this section: `2c234ca3` added it and the
  commit correcting its review total is A. Both change only this handoff and CURRENT.md.
- The bond child starts at H, and its draft PR targets this branch. This branch stays frozen while the bond draft exists.
- Review totals: 18 Codex rounds, 4 h 4 min of review time (the per-round minutes above), findings fixed or declined as
  recorded above. Workflow budget
  `cavalier-sprint01-20261212`: offline gates only; no native run.
- Still pending (native or human): everything under "Not verified".
