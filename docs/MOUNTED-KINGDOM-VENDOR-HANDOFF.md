# Mounted vendor clicks and kingdom management

20 December 2026. Local review branch `codex/kmc-kingdom-vendor`, code and tests
`8347cc5b68b192603805920ac4252a0d88dda8e2`, based on `63100870` from the supplied investigation.
Worktree `C:\Dev\KingmakerMountedCombatLab\worktrees\kmc-kingdom-vendor`.
The primary checkout was still at `fb743911` with untracked work and was left alone.

**Fast passed 8/8 in 69 seconds, with 2,253 offline checks and no failures.** Gameplay verification is pending.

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

## Native verification still needed

After independent review and scheduling the shared lab, use the guarded workflow and a qualified disposable
fixture with access to the merchants and throne room. Capture structured command and transfer logs.

1. Compare a mounted selected rider and a walker clicking a vendor and the table from outside and inside
   reach. Confirm one native interaction, correct actor and no spurious movement. Test switching targets,
   moving away, an unreachable route, and an unmounted party member chosen from a group.
2. Enter from the throne room, visit a settlement and return. Compare the global-map shortcut and an
   unmounted control. Verify exit, saving where vanilla allows, one eligible remount per pair, control slots,
   no duplicates or grants, and a fresh save and cold load. Check the subsequent world-map encounter.
3. Check the original log for a different blocker if available. The offline evidence cannot establish which
   route the reporter used or prove Unity input, navigation, scene changes or saves in play.
