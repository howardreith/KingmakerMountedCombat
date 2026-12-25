# 0.2.29 release checks on DATA

The release source for `v0.2.29` is `1bd43862c7ce11fa3f3905d08b476c9cadbc07bb`. It contains #141. After #141 it changes the product
version strings and documentation only. The assembly version stays at 0.1.0.0.

The owner ordered #141 merged and released on 2026-12-25, before a game run. **Nothing in this release was run in the game before
publication.** The fault it corrects comes from the owner's log of 0.2.28.

Budget `release-0.2.29`; logs in `analysis-cache/kmc-release-0.2.29`.

- `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` passed 34/34 in 12.16 min on `1bd43862` (`candidate.log`), with the 28
  scripts of the 0.2.28 release selected with `-Focused`. Two other lines in it are not this gate's result: `TOTAL PASS=0 FAIL=1` is
  the harness's own deliberate mismatch, and an indented `TIER CANDIDATE PASS=9` is a test of the tier script.
- #141's own gate passed 34/34 in 10.82 min on `e5fb6c67`.
- `Package.ps1 -ArtifactQualifier release` passed on the same clean commit, and `Validate-Package.ps1` passed 12/12.
  The packaged DLL matches Candidate byte for byte.
- The guarded `mod-load-smoke` dry run (`-WhatIf`, run `release-0229-smoke-01`) passed in 33.02 min. It launched and
  installed nothing.
- Not in the selection and failing before this release too: `chunk7/Test-Chunk7OwnedAreaAutosaveBoundary.ps1` does not compile (see
  the 0.2.25 index).

## KingmakerMountedCombat-0.2.29-release-diagnostic.zip

- ZIP SHA-256 `2074c6d3fb00d9ff8600b431e81e6c30a15806d751c307bc43a65a34a2b32a29`
- DLL SHA-256 `0e5380d2493bdb9e1da38b044043bc89f362ef898db119d739d1c7733ab8b327`
- DLL MVID `3478d9b0-c45c-4b4d-9493-93b90b5fcb7c`
- Original manifest SHA-256 `a0efc2b7bc3cff9c36a47584b1e6eb5835720bb0f89cd29d749aa6ad779c833c`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
