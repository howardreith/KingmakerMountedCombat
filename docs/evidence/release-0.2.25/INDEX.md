# 0.2.25 release checks on DATA

The release source for `v0.2.25` is `bcc22daf8f1740e4cb27bd92816531b241b576fa` from PR #122.
After `88df9138` (#121) it changes three product version strings, documentation and one
harness check. The assembly version stays at 0.1.0.0 and the release trace is off.

The owner decided on 2026-12-23 to merge and release before the game run that the last review
of #121 asked for. **Nothing in this release was run in the game. X05 stays open.**

Budget `release-0.2.25`; logs in `analysis-cache/kmc-release-0.2.25`.

- **First Candidate run: FAILED** on `b9d32e44` (`candidate-b9d32e44-FAILED.log`), 286 of 287 harness
  checks. The failed check pins the exact party combat handler, to which #121 had added one statement
  (`persistence.ObservePartyCombat(inCombat)`). The Fast tier does not run this harness. The statement only
  sets two fields and cannot stop the cleanup after it. The check now requires it (`bcc22daf`); no product change.
- `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` then passed 13/13 in 9.6 min on `bcc22daf`
  (`candidate.log`). Components passed 1,706/1,706, source 159/159 and harness 287/287. Selected with `-Focused`:
  `Test-SaveDoorLockFocused.ps1`, `Test-OpeningChargeCallbacks.ps1`, `Test-ProperFlankingCoverCompatibility.ps1`,
  `Test-MmrTbApproachNativeContract.ps1`, `Test-CrowdedAttackPlans.ps1` and
  `Test-MountedAlpha2AttackPathHarness.ps1`.
- `Package.ps1 -ArtifactQualifier release` passed on the same clean commit, and
  `Validate-Package.ps1 -PackagePath <zip>` passed 12/12. The packaged DLL matches Candidate byte for byte.
- `scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1 -Scenario mod-load-smoke -RunId release-0225-smoke-01 -PackagePath <zip> -WhatIf`
  passed the inventory comparison in 16.2 min (`smoke-preflight.log`). It launched and installed nothing.
- Both published files were downloaded again and match.

After the tag, two offline test stubs were corrected for the same added statement. Those suites are outside
the tiers: `Test-Chunk7SixPairArchiveAdapter.ps1` (43/43) and `Test-MountedRangedMovementBehavior.ps1` (79/79).
`Test-Chunk7ArchivePostLoadIdentity.ps1` and `Test-Chunk7OwnedAreaAutosaveBoundary.ps1` do not compile either.
The names they miss were already missing from their templates at `v0.2.24`; they were not changed.

## KingmakerMountedCombat-0.2.25-release-diagnostic.zip

- ZIP SHA-256 `3318f876c1e9dd29c6542f6d0fa7d74f9e41294b2d8f46de19a51f8a67139bc4`
- DLL SHA-256 `96249007ded6ee0e57acb8637483031a4eafc4c9db2deac9aafa16a93dc1fd5b`
- DLL MVID `d4bbf459-a8ac-4a40-856c-8234f036ade1`
- Original manifest SHA-256 `233c72cabcd94e677f1f652bca93fbc90380f18582f36cef9efc93791b07266c`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
