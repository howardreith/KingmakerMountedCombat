# 0.2.27 release checks on DATA

The release source for `v0.2.27` is `c25e97cdef761837b3c3f649f7ba3ddaf9b5ab6a`. It contains #125, #126 and #127. After
their merge it changes the product version strings and documentation only. The assembly version stays at 0.1.0.0 and the
release trace is off.

The owner ordered the three pull requests completed and released on 2026-12-24, and tests the release in their own game.
**Nothing in this release was run in the game before publication.**

Budget `release-0.2.27`; logs in `analysis-cache/kmc-release-0.2.27`.

- `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` passed 30/30 in 15.88 min (`candidate.log`), with 24 scripts
  selected with `-Focused`. The line `TOTAL PASS=0 FAIL=1` in it is the harness's own deliberate mismatch.
- `Package.ps1 -ArtifactQualifier release` passed on the same clean commit, and `Validate-Package.ps1` passed 12/12.
  The packaged DLL matches Candidate byte for byte.
- The guarded `mod-load-smoke` dry run (`-WhatIf`, run `release-0227-smoke-01`) passed in 26.68 min. It launched and
  installed nothing.

## KingmakerMountedCombat-0.2.27-release-diagnostic.zip

- ZIP SHA-256 `8aa5524f808d3c5718489f3bfe0254af84076ec881aff9be4e8daa8440928f90`
- DLL SHA-256 `8bb3211362c2515b9c4eba7a7a4af3143fc643c6458cbe9ee398f4e1e51f704e`
- DLL MVID `fcb5e494-caf2-4aa7-80e2-7aeefc3c86db`
- Original manifest SHA-256 `03ad3a021cfbe159b69acaa4915265ab5e9214d9a73f2835c5562e549a81523e`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
