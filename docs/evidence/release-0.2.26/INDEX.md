# 0.2.26 release checks on DATA

The release source for `v0.2.26` is `baaa67a803cdc7f67892de4cd8700753fa37319c` from the release PR. After `7902b1af`
(#123) it changes three product version strings and documentation only. The assembly version stays at 0.1.0.0 and the
release trace is off.

The owner ordered the merge of #123 and a regular release on 2026-12-23, after Pro's approval, and tests it in their own
game. **Nothing in this release was run in the game before publication.**

Budget `release-0.2.26`; logs in `analysis-cache/kmc-release-0.2.26`.

- `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` passed 25/25 in 15.63 min (`candidate.log`): harness 287/287,
  assembly contracts 848/848, and 19 scripts selected with `-Focused` for the charge, interaction and save code.
- `Package.ps1 -ArtifactQualifier release` passed on the same clean commit, and `Validate-Package.ps1` passed 12/12.
  The packaged DLL matches Candidate byte for byte.
- The guarded `mod-load-smoke` dry run (`-WhatIf`, run `release-0226-smoke-01`) passed in 25.41 min. It launched and
  installed nothing.
- Both published files were downloaded again and match.

**Known limit, found by reading during these checks.** A rider's `UnitAttackOfOpportunity` that the game queues while the
charge strike is still ending is taken for a newer order, and the mount's attack is skipped with `reason=a newer order`. Paths:
`MountedCombatController.ChargeCleanup.cs:165` and `:170`, and `CountForeignQueued` in `MountedCombatController.cs`. It is named
in the published release notes. The notes in the tagged source do not have it. Not repaired.

## KingmakerMountedCombat-0.2.26-release-diagnostic.zip

- ZIP SHA-256 `f15c5662d61abbb833e4a98365c09c0a9ce0a819a016ef7dc26c43c03ce03c41`
- DLL SHA-256 `4cebef317b4267f02030924f5aa4ceb63088daa5f1ff04959df71e4de6cfe731`
- DLL MVID `0c9cf295-3895-4792-a1de-fde24efba76f`
- Original manifest SHA-256 `36398862e55c81615ecb0d4e4f2ec9f62a2447f08e3674b19047b21a7997b944`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
