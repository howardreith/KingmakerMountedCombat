# 0.2.24 release checks on DATA

The release source for `v0.2.24` is `5cd93d2cbbd100433dc35fedfd6d26ddee456759` from PR #120.
It changes three product version strings and documentation after `15c34920` (#118 and #119).
The assembly version stays at 0.1.0.0 and the release trace is off.

Windows PowerShell 5.1 used budget `release-0.2.24`. Logs are in
`analysis-cache/kmc-release-0.2.24`. The loader references passed
`Get-PinnedLoaderReferences.ps1 -VerifyOnly` before and after copying.

- `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` passed 12/12 in 542.2 s
  on local candidate `e8c4f54c3e1b4b4b95f4b9dc4e857c3c669cf5fa` (`candidate.log`).
  Only README, current support, known issues and release notes differ from PR #120.
  Components passed 1,706/1,706, source 159/159, harness 287/287 and Kingmaker assembly 844/844.
  The five scripts selected with `-Focused` passed all checks.
  - `Test-OpeningChargeCallbacks.ps1` (213)
  - `Test-ProperFlankingCoverCompatibility.ps1` (129)
  - `Test-MmrTbApproachNativeContract.ps1` (122)
  - `Test-CrowdedAttackPlans.ps1` (278)
  - `Test-MountedAlpha2AttackPathHarness.ps1` (1,533)
- On clean `5cd93d2c`, `Package.ps1 -ArtifactQualifier release` passed in 58.2 s
  (`package.log`). `Validate-Package.ps1 -PackagePath <zip>` passed 12/12 in 1.1 s.
  Independent extraction in memory verified the two members, lengths, hashes,
  version and MVID. The DLL matches Candidate byte for byte.
- `scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1 -Scenario mod-load-smoke -RunId release-0224-smoke-01 -PackagePath <zip> -WhatIf`
  passed the inventory comparison in 845.7 s (`smoke-preflight.log`).
  No installation, gameplay or Full campaign ran for this release.

[Opening Charge](../../OPENING-CHARGE.md) and [mounted reach](../../CROWDED-ATTACKS.md)
describe earlier gameplay on instrumented builds. The strict reach comparison failed
on the second remount height and required settings recovery. Restoration was verified.
The original crowded click, reaction report, full retreat and turn-based reach case remain open.

## KingmakerMountedCombat-0.2.24-release-diagnostic.zip

- ZIP SHA-256 `b1e91561dd80b8f708bb67729ce6b0546bede2b5dac3fc21aed3de3df73d48b3`
- DLL SHA-256 `dd69857d860c97be3b8c7d62dc02ddff5fbbfa3377eba91d24f368eecb0122ea`
- DLL MVID `d72b4e7a-24aa-4159-bf34-2c6ceab0b25d`
- Original manifest SHA-256 `fa41b4cfb7f4eee5307c8e8c10575a42c6becc3d93c3a9be3ab2e922e09bd058`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
