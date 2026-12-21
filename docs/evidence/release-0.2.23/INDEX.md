# 0.2.23 release checks on DATA

The annotated tag `v0.2.23` identifies `dd0bdbddc5c3d12d9524bfd6459a19d3b9120107`, built from PR #115's merge
`16292f6e`. The packaged source differs only in version strings and documentation.
The private gameplay probes are excluded. Cavalier remains hidden and the
ranged provocation trace is off.

- Windows PowerShell 5.1, clean worktree, branch `codex/mounted-combat-release-0223-native`,
  budget `release-0.2.23`. Logs are in `analysis-cache/kmc-release-0.2.23`.
- First build stopped in 4 seconds because the new checkout lacked the pinned
  loader references (`candidate.log`). Verified existing references with
  `Get-PinnedLoaderReferences.ps1 -VerifyOnly` before and after copying them.
- `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` passed 17/17
  in 9.98 minutes (`candidate-2.log`). Components passed 1,703/1,703, source
  159/159, runtime harness 287/287 and Kingmaker assembly checks 844/844.
  The toolbar suite caught all 41 mutations. The ten focused scripts were
  `Test-SkillCheckApproachContracts.ps1`,
  `Test-PostLoadViewReadinessContracts.ps1`,
  `Test-PersistenceContracts.ps1`,
  `Test-ToolbarLifecycleMutations.ps1`,
  `Test-WorldBoundaryChargeContracts.ps1`,
  `Test-Sprint3ApproachReaders.ps1`,
  `Test-ScenePlacementAttributionContracts.ps1`,
  `Test-MountedRangedMovementContracts.ps1`,
  `Test-MountedRangedMovementBehavior.ps1`,
  `Test-ContinuousDriveContracts.ps1`.
- `Package.ps1 -ArtifactQualifier release` passed in 68.8 s (`package.log`).
  Candidate and the extracted release DLL have the same SHA-256.
  `Validate-Package.ps1 -PackagePath <zip>` passed 12/12. Extracting the ZIP
  independently yielded exactly Info.json and the DLL, with both member hashes,
  the version and module ID verified.
- `Invoke-KingmakerRuntimeScenario.ps1 -Scenario mod-load-smoke -RunId release-0223-smoke-01 -PackagePath <zip> -WhatIf`
  passed the full inventory comparison in 688.4 seconds (`smoke-preflight.log`).
  No installation or gameplay launch was performed for release packaging.
  The [gameplay evidence](../../MOUNTED-KINGDOM-VENDOR-HANDOFF.md) uses instrumented
  builds on disposable campaigns. Real-time Mounted Archery still needs in-game testing.

The accompanying manifest and validator output use LF and replace the local
lab path with `<lab>`. The published ZIP SHA-256 is
`acf28d676ed5d5f06bb0543199c1a0854db51ad5ff864b55dbbfa2266f314150` and the raw manifest SHA-256 is
`9d60e1f1f586ac41febd28500ab75e0da5c36b5d6f152a503f500b2a8354497f`.
