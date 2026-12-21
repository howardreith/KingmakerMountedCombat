# Mounted vendor clicks and kingdom management

## PR #115 closeout on DATA

**Recommend merging.** On 21 December 2026 the selected mounted rider reached
the merchant and throne table with one click each. Trade, management entry,
Exit, saving, cold reload and toolbar persistence passed on DATA. The actual
table icon exposed one additional approach failure, reproduced and fixed below.

Product commit `a221ba94ba5f47c4750bdef2e86c3d82edfc9c53` follows reviewed head
`8290c67d`. The first management save after a cold load can precede the first
Default frame. Both header capture and area departure now apply validated toolbar
rows once for the selected player, load sequence, campaign and area, with the
feature enabled. This only records placement. It cannot mount a rider in management.
The attack harness now includes the production tracker and cancellation cleanup
dependencies and keeps the original assertions.

### Windows verification

Paths here are relative to `analysis-cache/kmc-kingdom-vendor-20261220/closeout` in the DATA lab.

- Applied the supplied resave probe to scratch tree `kmc-pr115-resave-8290c67d`.
  `Test-ToolbarLifecycleMutations.ps1` reproduced all four failures on the reviewed
  code in 34.85 s. Save B recorded slot 0 instead of slot 9 or a removal, directly
  and via settlement. All four early-placement controls passed. See `resave-old.log`.
- Permanent tests use the production placement decision and check B, the returned
  toolbar and the next save. They also check an occupied slot and the compiled
  call order at both boundaries.
- `Test-Tiers.ps1 -Tier Fast -BudgetId kmc-kingdom-vendor-20261220` with the seven
  focused scripts below passed 10/10 in 5.48 minutes. See `fast-1.log`. The Release
  build took 39.4 s. The 1,703 components and 159 source checks took 3.8 and 26.2 s.
  DLL SHA-256 `63c377f16d8aa26f0557c855e15a9e8c50f8c32958ac43ea711eb09334f4716a`,
  MVID `10cf9037-549c-408c-a97e-5b0b1a4de9a7`.

| Focused script | Passing checks | Seconds |
| --- | --- | ---: |
| Test-SkillCheckApproachContracts.ps1 | 27 | 1.7 |
| Test-PostLoadViewReadinessContracts.ps1 | 43 | 2.7 |
| Test-PersistenceContracts.ps1 | 228 | 2.6 |
| Test-WorldBoundaryChargeContracts.ps1 | 8 | 0.6 |
| Test-Sprint3ApproachReaders.ps1 | 98 | 3.1 |
| Test-ToolbarLifecycleMutations.ps1 | 61 lifecycle, 21 wiring, all 41 mutations caught | 33.5 |
| Test-MountedAlpha2AttackPathHarness.ps1 | 1,331 printed including 1,316 main | 213.8 |

### What the game revealed

A direct mouse click on the scenery produced no command on foot or mounted.
Kingmaker routes this table through the floating interaction icon. In
`pr115-throne-mounted-04`, the icon sent the selected mounted protagonist a
`UnitInteractWithObject` on the right table from 9.52 m away. The command had
`CreatedByPlayer=false`, no AI action and a 4 m radius. It stayed unstarted.
The mount travelled 0 m. From within reach in `pr115-throne-near-01`, the same
icon opened management, Exit restored the pair once and slot 9 survived.

Product fix `4d86f8af` observes the one construction immediately before
`UnitCommands.Run` in the installed `InteractiveObjectOvertipController.OnClick`
(06003795). A weak record ties the exact command to its original skill check.
It does not set the native flag. The AI veto, marker, action tree and trigger
checks still apply. No substitute interaction is issued. The detached regression
in `095cca1c` feeds the installed instructions to the product's Harmony12 patch
and checks rejection of a different command, target or AI source. An initial
reader used HarmonyLib objects and failed the type check (`icon-contract-1.log`).
Replaying the opcodes and operands with the installed Harmony12 type passed
27/27 (`icon-contract-3.log`). The attack harness rerun passed 1,331/1,331 in
171.0 s (`icon-attack.log`).

### Guarded gameplay on DATA

No qualified Working fixture or disposable campaign with a kingdom was available.
Local branch `codex/mounted-combat-pr115-native` adds instrumentation to the
same product code. It is excluded from the PR. The disposable starts use
Kingmaker's installed throne-room preset or Endless hub. The throne-room copy
enables the first autosave and starts with the level-one hub hero, no active
companions and the native kingdom. The game built the Cavalier and horse. The
isolated campaign assigned that rider as baron because only the protagonist
and their pet are controllable in the capital. The original control and new
rider have distinct IDs and the same name for the engine's frozen campaign
identity. No control, dialogue, table action or ability cost was forced.

The lab package uses `scripts/Package.ps1 -ArtifactQualifier pr115-<10 hex>`.
The first probe exceeded 10 MiB by 54,784 bytes (`package-c982d5457e.log`).
No launch used it. The private build excludes two unused Working-save test
drivers and refuses unrelated requests. All package limits and the normal
product build stay unchanged. Each launch used the matching package and
display pin with `Invoke-KingmakerRuntimeScenario.ps1`, first with
`-WhatIf -DevelopmentScopedAudit`, then with the full live guards. That dry
run checks exposed state and the run's own archive surfaces. Cold runs use
a copy of the verified producer's Manual and its exact SHA-256. Each management
writer admits one load and a distinct new Manual, with the input immutable.

The first two attempts stopped on fixture setup (high-level protagonist and
capital control). The next mounted and on-foot attempts tested scenery.
The in-range attempt reached Exit but the save guard rejected the changed
campaign name. These attempts and the failed icon approach were preserved.
The guard remained intact. The corrected fixture names match from creation.

With the fix, `pr115-throne-mounted-05` started with just the baron selected,
mounted, idle and 7.22 m from the table. The active icon's `OnPointerClick`
created one original interaction. The horse moved 3.21 m into the 4 m radius
with no follow-up move. One management entry held the pair, with zero remounts.
The active Exit button returned to the throne room. The rider was selectable,
mounted once with the same horse and slot 9, and could save and dismount.
The native Manual SHA-256 is
`d4b1800176804349d28b0db9ff0ed0504fc3858ea063dd62f399195b6b2d866c`.
The first reload reached the native checks but the observer required a live
launch marker that the cold launcher had not issued. That run remains failed.
The next diagnostic launcher supplies that marker for the guarded observation.

The merchant setup in `pr115-merchant-01` stopped before the click. The hub
assigns a fresh ID to its merchant. The launch also crossed from remote
1920×1200 to console 1920×1080. The guard blocked automatic profile restoration.
The repository transaction recovery completed. Profile recovery used a separate
local revision `ceca99cc` pinned to this failed launch, its six receipts, process,
exact intake and resulting hashes, two resolution keys and two session keys.
The dry run and recovery passed. Independent checks matched the original
player preferences, parameters, Mods and save inventory, with no game or lock.
See `merchant-01-transaction-recovery.log`, `merchant-01-profile-whatif.log`
and `merchant-01-profile-recovery.log`. The failed verdict remains intact.
A later display change stopped `pr115-throne-near-02` at preflight, before
a transaction or game launch.

The on-foot control `pr115-throne-foot-02` approached from 7.13 m, walked
3.17 m, opened management, allowed saving there, exited and made a Manual
with zero remounts. In `throne-slot-01` and `resave-slot-01` the mounted route
also allowed saving in management. The second Manual retained slot 9.
`return-slot-01` loaded it and exited to one eligible remount and control in
slot 9. The probe rejected the next descriptor before requesting a write.
There was no new archive. The single input still matched its SHA-256 and
the profile, installation and protected saves matched intake. Kingmaker's
`CreateNewSave` copies the last saved area. Its native save routine sets
the current area at IL 018A before preparing the header at IL 01ED. The
corrected probe checks the old and new area at their respective boundaries.

The final PR Release build at `095cca1c9497f6ce09ab0932a026133159a9bf0b`
is 10,466,816 bytes, MVID `ec377a91-5254-468a-b6fb-b82468e6661c`,
SHA-256 `8e13b4660a836704416b734a5740865f28a6235373195d90dd4168c4b98b5457`.
The same Fast command with the first six focused scripts passed 9/9 in
1.43 minutes (`fast-2.log`). Build, 1,703 components and 159 source checks
took 12.0, 3.2 and 31.5 seconds. Focused durations in table order were
1.5, 2.3, 2.2, 0.5, 2.4 and 29.4 seconds. All 41 toolbar mutations were
detected. The seventh script's separate post-fix result is above.

### Completed save chains

The rows below identify the isolated Manuals. Each ID has prefix `pr115-`.
Times are WhatIf and live seconds from the shared budget. A is created at
the table in management. A fresh process loads A and resaves B there.
Another process loads B, exits and saves C in the throne room. In addition
to the native verdicts, the archive checks compared both KMC records in A
and B, then the one physical pair, cleared retention and slot records in C.

| Run | Seconds | Manual SHA-256 |
| --- | ---: | --- |
| throne-slot-02 | 22 / 97 | `676e5aa4dcc67e075681853b7ad671831a2a30f2573194909f9a70a90f94564e` |
| resave-slot-02 | 21 / 83 | `e9b1b99b368fee1f5b56efc491591222dc34419f24098d8cd56536e12914f39e` |
| return-slot-02 | 19 / 91 | `37ff1889a25be1fd6a7af42ae644c098e3db217ded8da92c0c2774410d0254eb` |
| throne-absent-01 | 20 / 95 | `a3c1c3b90b61d6e49e8b5dbac9c0f43cf02f7334051b5712ca15ce4f9ae38c25` |
| resave-absent-01 | 21 / 84 | `f4110fb87a0238f9bc8e2c64f3dd216f1c5aaaddbca0b4fe597f15382f5a111a` |
| return-absent-01 | 21 / 101 | `113feb9603720289f184d6bb244cb052272c0fc2ceb323f292a366798069d0b1` |

With autofill on, slot 9 survived the direct route. After deliberate removal
the next campaign had zero shortcuts in A and B. The active capital marker
opened the settlement (`803a04f33683ec14bab41bb6ca4c76c0`) and Back returned
to management. There were zero physical mounts in either screen. In each
campaign Exit returned the same rider and horse, one remount, one active
ability, successful selection, a new save C and a working native dismount.
C kept slot 9 on the direct route and zero shortcuts via settlement. The
four combinations of placement choice and route also have detached coverage.

The near table check `pr115-throne-near-03` (22 / 103 s) opened management
at 2.50 m with no travel. After Exit the game saved a mounted pair with
slot 9. Manual SHA-256
`08ad407a1a14559affda22ff1375a15e32b50d3797cc9bb354ae48828eabb0f0`.
`pr115-throne-reload-02` (21 / 86 s) cold-loaded it, selected the same
rider with the same horse, one active control and slot 9, verified saving
was available and dismounted normally. This read-only trial wrote no saves.

### Diagnostic builds

These are local DATA builds of the same PR product logic. The differences
are in the lab fixture, packaging configuration and test code. Each ZIP is
`artifacts/KingmakerMountedCombat-0.2.22-pr115-<first 10 commit characters>-diagnostic.zip`,
with the adjacent manifest recording full source and artifact identities.

- Mounted approach `227cf334a61c60a858f6ab492385ab9ad6860eba` and on-foot
  control `c874582e093c536d097c8c31ddb1e5a2266547d9` share DLL SHA-256
  `a9560f529c3b74b24a35ea005505c29c96949a2019576c40ca57935aa47b0f1a`,
  MVID `4716d513-0fb3-4349-878c-289c43a68468`.
- Both completed chains and the physical reload used
  `fd8546b299f8a6e0a9238c106831d05f483839f7`. DLL SHA-256
  `a841379007b3f0e9aaf1acb4c1421bd679eb1c5bc5bb58d331fb7c06299e4095`,
  MVID `4540d02b-8809-481f-a69b-df6517106a3c`, ZIP SHA-256
  `1ef4f7db8ed02558242637445fd77422f6c003f86ae7d438645aa415d8d419b6` (49.6 s).
- Final merchant pair `0662f1a1d1d78ab27d15a4ea3d8ac940c63b753c`.
  DLL SHA-256 `8f1d817c546815f0f4f65d3daf15dfd3118488532141c835c506a121acd2577a`,
  MVID `10880a9d-7e6e-4a4a-a6e0-eff6686a17d4`, ZIP SHA-256
  `1ec7f7ec84519012b3ed2565a7dec42967f1389f5af68d734045c4b834b27e90` (59.0 s).

### Vendor

`pr115-merchant-02` reached the Honest Guy, opened trade, and talked again
without moving. It failed a diagnostic assumption that an in-range command
would never bind. Both clicks use one binding. The final observer requires a
completed original order, the exact rider, horse, speaker and target, and checks
the actual movement counters and displacement. The earlier verdict is preserved.

`pr115-hub-03` (21 / 84 s) produced the Manual for `pr115-merchant-03`
(20 / 102 s), SHA-256
`fe9b17386c85adc28426fac628162489ed23a895ff90a05da08ea113ec6afe61`.
The mounted rider was selected alone. After 1.83 m of approach, moving
away finished the order without interacting. Four seconds later no dialogue
had appeared. From 12.59 m a fresh `ClickUnitHandler.OnClick` produced one
original command, one delegated move, 9.71 m of horse travel and one dialogue
without any follow-up order. The rider selected the offered trade answer.
The Honest Guy's 204-item store opened, then closed with no purchase.
The next click in range (1.82 m mechanics distance, 2 m radius) opened a
second dialogue and the same store, with zero move starts, ticks or travel.
The rider returned to physical control and dismounted. No save writes.

### Restoration and scope

All 26 launch transactions restored. The 10 failed observations remain
failed. The extra display preflight had no launch. The final readback
matched the original Mods and protected save digests, baseline, Working
state, profile parameters and preferences. Game and locks were clear before
handoff at 06:31 UTC on 21 December. The shared budget used 64.32 of 90
minutes in 60 settled entries. The mounted and on-foot reference launches
took 20 / 96 s and 20 / 103 s respectively.

DATA evidence is under `runtime-evidence/<run ID>/` in the lab. See
`runtime-game-result.json` (the `pr115` trace in the isolated scenario),
`runtime-result.json`, `isolated-campaign-root.json`, profile receipts and
`runtime-state/run-transactions/<run ID>.json`. The failed return before a
write had no inventory receipt and was checked directly. The exceptional
display recovery is detailed above. WhatIf and live logs are in the closeout
directory. No saves, private drivers or game artifacts are in the PR.

This addresses the two reported gameplay paths on disposable campaigns,
using native UI handlers. The reporter's own campaign was unavailable.
Candidate, Full, release qualification and the separate map-transition
timing question were outside this pass. The checkpoints below record earlier
evidence and limitations before the native runs.

## PR #115 review follow-up

Code and tests `72a5010c0c09d91282210b459d87feb954a14866` follow reviewed head `6398215c`.
Windows Fast passed all 9 steps in 1.29 minutes at that checkpoint.

- Leaving a completed selected load before presentation now seeds the saved toolbar rows before
  clearing the archive or allowing autofill. The load sequence, exact player, campaign and loaded area
  must match. This only sets placement records. No actor is mounted and no controls are updated here.
  A saved removal stays off the bar. A newer observed edit still wins over replay.
- A pending kingdom request saved on its departure map keeps world-map travel for a travelling pair.
  Camp and scripted custody stay unchanged. The modeled save, adoption and fresh encounter passed.
  Whether native saving is possible in this interval remains unknown.
- An interaction retains a command only while it has earlier player travel to replace. Consumption,
  refusal, completion, dequeue, interruption and cancellation release matching references. A late tick
  or interrupt cannot consume a successor's move.
- The detached reader now executes the compiled BlueprintArea decision on the raw names checked in
  the installed assets. It supplies mouse input mode and Unity object liveness in the reader process.
  The installed normalizer resolves both management aliases. The returned kind goes directly into
  the arrival test and the Default-mode hold decision. Map and physical controls passed.
- The installed table has one MapObjectView and no FactHolder or derived component. Both native cache
  getters resolve siblings. No holder can supply extra authored triggers there. The compiled trigger
  reader accepts that empty input and returns two branches for an added empty trigger. The same table
  then stays native and qualifies again when the trigger is removed.

### Reproduction and rerun

Evidence files below are in `analysis-cache/kmc-kingdom-vendor-20261220` under the lab root.
Inputs were `Mounted-Combat-PR115-Review.md` (SHA-256 prefix `e2cf1e7f`) and
`Mounted-Combat-PR115-Repro.patch` (`be29e357`).

1. Applied the supplied patch in detached worktree `kmc-pr115-repro-6398215c`. Ran MSBuild on
   `tests/KingmakerMountedCombat.Tests.csproj /t:Build /p:Configuration=Release /m:1` and the Release
   component executable. In 3.21 s, 1,698 passed and all four reported cases failed at slot 0.
   All four early-seed controls passed. See `review-repro.log`.
2. Repeated with the current sources and the original probe using
   `/p:CustomAfterMicrosoftCommonTargets=<evidence>/review-probe.targets` and separate outputs.
   The production arm calls SeedDepartingLoad where the control explicitly seeds rows. All eight
   cases passed including next-save assertions, 1,703 total in 3.66 s (`review-probe.log`).
3. The detached scene reader initially had a C# local name collision. After correction, the old DLL
   passed 42 checks and failed the new ordering check (`review-scene-2.log`). The first Fast rerun
   stopped after 0.94 minutes with 26/27 approach checks (`review-fast-1.log`). The table's Highlighter
   resolves from Assembly-CSharp-firstpass. The corrected reader requires all sibling types to resolve.
4. Repeated the Fast command below with `Test-ToolbarLifecycleMutations.ps1` appended to `$checks`.
   `review-fast-2.log` SHA-256 `7bb382d34adc97c864cf97d41065d75266022416cf7d00b63c4c095e20ebfd09`.
   Build 5.8 s, components 1,703 in 3.6 s, source 159 in 24.7 s, approach 27 in 1.5 s, placement
   43 in 2.4 s, persistence 228 in 2.3 s, world boundary 8 in 0.5 s and approach readers 98 in 4.8 s.
   Toolbar mutation testing took 30.8 s. All 61 lifecycle and 13 adapter checks passed and all 41
   deliberate mutations were detected. The workflow ledger totals 5.10 of 90 minutes over five entries.

Release build `bin/Release/KingmakerMountedCombat.dll`, SHA-256
`8df575dafb70f18a14e130de59c9cb126773a3ad37b1732c55acc6683e115a4b`,
MVID `5b97e9b7-966a-41ed-a548-b42701c4b2dd`. No launch, installation, save or profile change.
No restoration was required at this checkpoint. The later native results are above.

## Initial implementation

20 December 2026. Local review branch `codex/kmc-kingdom-vendor`, code and tests
`8347cc5b68b192603805920ac4252a0d88dda8e2`, based on `63100870` from the supplied investigation.
Worktree `C:\Dev\KingmakerMountedCombatLab\worktrees\kmc-kingdom-vendor`.
The primary checkout was still at `fb743911` with untracked work and was left alone.

**Fast passed 8/8 in 69 seconds, with 2,253 offline checks and no failures.**

## What changed

- The mount approaches for the original player-issued `UnitInteractWithUnit` with a target.
  The game still chooses the actor, checks availability, sets distance, starts the interaction and opens dialogue.
  Native AI, other actors, the cursor simulation and already acting commands stay outside this change.
- The throne-room table uses `UnitInteractWithObject` on an exact Approach `InteractionSkillCheck`.
  Its scripted actions correctly exclude it from the ordinary skill-check rule.
  A separate player-click rule requires the native `KingdomEnterFlag`, no added trigger lists, the verified
  conditional action set including an actual `EnterKingdomArea`, and all the existing component safety checks.
  Unrecognized objects and scripted passages stay native.
- Both new clicks use the existing bounded movement, native range and sight checks, and replacement rules.
  A new ground order addressed to the rider can retire an abandoned click from a slot or queue.
  The mod never submits a second interaction or calls the table actions.
- A full arrival into kingdom management or the settlement builder takes the existing suspension path before
  resolving actors or attaching views. The same world, campaign, area and placement checks still run first.
  Even a transient Default frame on these screens holds the pairs. The next physical arrival uses the existing
  restored-owner, placement, invalidation and capital rules. A refused dispatch uses the actual departure area.
  Real cleanup or restoration failures still block travel and saving. Loading a valid save remains the recovery
  path for an already latched failure.
- The optional `kmc-retained-intent` member gains the kind `KingdomManagement`. It retains the same actor,
  profile, pair owner, generation and control-slot format. The mounted-state schema and existing kind names
  are unchanged. Staged and camping custody keep their kind during management. Fresh encounter handling
  still requires a separate departure from the actual global map with world-map custody.
  **Downgrade caveat** — 0.2.22 rejects the new kind and ignores that optional member. A save with that
  pending record may load dismounted on 0.2.22. A pre-entry save avoids relying on it.

## Evidence and limits

The supplied `Mounted-Combat-Kingdom-and-Vendor-Investigation.md` (SHA-256 `42075695…`) and
`Mounted-Combat-Interaction-Probes.zip` (`bbe8395c…`) match the copies in Downloads. Their four GAP rows
use missing classification facts or force physical placement. They describe the original failure, and still
should not authorize an arbitrary order or a physical mount inside Kingdom. The new tests exercise the
missing decisions upstream. The reporter's exact click, selected actor, entry route, build and log remain unknown.

Read-only checks against installed Kingmaker 2.1.7b, Assembly-CSharp SHA-256
`3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb`,
`sharedassets1.assets` (`cc779caf…`) and `level251` (`ed069700…`) established the following.

- Oleg and Bokken at the trading post have both vendor inventory and click dialogue, with the two-metre
  native default. The peaceful branch of `ClickUnitHandler.OnClick` selects an interaction and submits
  one player command. Its Init reads the chosen distance and OnAction calls the native interaction once.
- `KingdomEnter` is a four-metre Approach check with the flag on the same object. Both outcomes contain
  conditional kingdom entry, founding and bark actions. Entry and return call `Game.LoadArea`.
  `KingdomArea` stores `UI_Kingdom_Scene_Console` even in the PC installation, the capital settlement uses
  `CityBuilderUI`, and the global map uses `UI_Globalmap_Scene`. The adapter uses the game's
  `SceneName.GetCustomUIName` for management aliases.

## Focused offline verification

Evidence root `C:\Dev\KingmakerMountedCombatLab\analysis-cache\kmc-kingdom-vendor-20261220`.
Comparison DLL from the hash-verified release package at `0ba201ed`, SHA-256
`ed7b6b3f407c1b92736be8586dfd2726f2a33d6b91b25e49380bc0625357b074`.
Running the two changed contract scripts under Windows PowerShell with `-ProductDll <evidence>\release-0222.dll`
gave 18 pass / 4 fail for approach (1.56 s, `baseline-SkillCheckApproach.log`) and 39 / 2 for placement
(3.01 s, `baseline-placement-2.log`). The old NPC verdict was NotInteraction, the table was Other and the
NPC redirect removed zero orders. The two placement checks found the new route absent.
Earlier harness mistakes, an abstract AI fixture and a local name collision, are preserved in
`baseline-approach.log` and `baseline-PostLoadViewReadiness.log`. The final approach reader adds three
asset and native checks after that comparison.

```powershell
$checks = 'Test-SkillCheckApproachContracts.ps1', 'Test-PostLoadViewReadinessContracts.ps1',
          'Test-PersistenceContracts.ps1', 'Test-WorldBoundaryChargeContracts.ps1', 'Test-Sprint3ApproachReaders.ps1'
./scripts/Test-Tiers.ps1 -Tier Fast -BudgetId kmc-kingdom-vendor-20261220 -Focused $checks
```

- `fast-1.log` stopped during build after 5.9 s for missing ignored loader inputs in the new worktree.
  Verified the cached DLLs with `scripts/Get-PinnedLoaderReferences.ps1 -VerifyOnly -ReferenceDirectory <cache>`,
  copied just those two inputs to `obj/loader-references` and ran `-VerifyOnly` there.
- `fast-2.log` (99.9 s) built Release in 48.6 s. Components 1,694 / 0, source 159 / 0 and approach
  22 / 0 passed. Placement was 39 / 2, so this tier invocation remains failed. The reader looked for
  a State getter where Kingmaker uses a field, and its three-copy check expected both arrival copies
  inside RestoreAreaPair. The corrected check requires one each at departure, non-physical retention and
  deferred physical restoration, rejecting every other site.
- Only readers changed after compilation. Ran each corrected or outstanding script directly with
  `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Test-<name>.ps1` on the same verified DLL.
  Another executor's WhatIf correctly detected the initial Fast ledger change before launch.
  Held ledger updates until the other executor confirmed restoration and released the lane.
  No game transaction in this worktree.

| Reader | Passed | Failed | Seconds | Evidence file |
| --- | ---: | ---: | ---: | --- |
| SkillCheckApproachContracts | 25 | 0 | 2.26 | readers-2-SkillCheckApproachContracts.log |
| PostLoadViewReadinessContracts | 41 | 0 | 3.40 | readers-1-PostLoadViewReadinessContracts.log |
| PersistenceContracts | 228 | 0 | 2.93 | readers-1-PersistenceContracts.log |
| WorldBoundaryChargeContracts | 8 | 0 | 0.77 | readers-1-WorldBoundaryChargeContracts.log |
| Sprint3ApproachReaders | 98 | 0 | 4.36 | readers-1-Sprint3ApproachReaders.log |

**Final supervised run** — `fast-3.log` (SHA-256
`5af8e3b4a10aa7a74dca41c9e8b182565fb78a33e856128640c66a043c04c66e`), Windows PowerShell, code
`8347cc5b`. The `-SkipBuild -Plan` check from PowerShell 7 had reported a stale receipt, so the regular
Fast invocation verified the compiler inputs again. The incremental build produced identical DLL bytes to
`fast-2-KingmakerMountedCombat.dll` preserved in the evidence root. Build 6.2 s, components 1,694 / 0
in 4.4 s, source 159 / 0 in 46.3 s. The five readers above passed together with the same counts in 1.8,
2.5, 2.8, 0.6 and 3.4 s respectively. Total budget spent across three entries was 2.88 of 90 minutes.
The earlier failures remain in the ledger.

`codec.log` (0.47 s) records synthetic text Decode/Encode against both DLLs. All three older kinds round-trip
exactly in both, and the new kind round-trips only in the new DLL. No player archive was used.
`git diff --check` passed. The local development DLL is `bin/Release/KingmakerMountedCombat.dll`, SHA-256
`f59026b8eb5b5ba871473da9e08ee022086a6f20628cba25f87642bf56c4c4ac`,
MVID `dec98a70-2354-4cf7-8001-d24c0ec7625a`. No version bump, package, deployment, launch, save edit,
merge or release. No restoration needed. Candidate, Full and native qualification are deferred.

## Original playtest ideas before the focused closeout

After independent review and scheduling the shared lab, use the guarded workflow and a qualified disposable
fixture with access to the merchants and throne room. Capture structured command and transfer logs.

1. Compare a mounted selected rider and a walker clicking a vendor and the table from outside and inside
   reach. Confirm one native interaction, correct actor and no spurious movement. Test switching targets,
   moving away, an unreachable route, and an unmounted party member chosen from a group.
2. Enter from the throne room, visit a settlement and return. Compare the global-map shortcut and an
   unmounted control. Verify exit, saving where vanilla allows, one eligible remount per pair, control slots,
   no duplicates or grants, and a fresh save and cold load. Check the subsequent world-map encounter.
3. Cold-load inside management with autofill on and slot 0 free. Test slot 9 and deliberate removal on both
   direct exit and a settlement hop. Check the live bar, delayed remount and next save. If native saving is
   available during a pending map departure, check that save separately before the next encounter.
4. Check the original log for a different blocker if available. The offline evidence cannot establish which
   route the reporter used or prove Unity input, navigation, scene changes or saves in play.
