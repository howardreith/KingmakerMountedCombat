# 0.2.28 release checks on DATA

The release source for `v0.2.28` is `1c837811e9775f3f04afbadffd9b86a0f2efaef9`. It contains #136. After #136 it changes the
product version strings, documentation and one offline test only. The assembly version stays at 0.1.0.0.

The owner ordered #136 merged and released on 2026-12-25, before a game run. **Nothing in this release was run in the game before
publication.**

Budget `release-0.2.28`; logs in `analysis-cache/kmc-release-0.2.28`.

- `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` first **failed** on `ad1ba945` (`candidate-ad1ba945-FAILED.log`):
  `chunk7/Test-Chunk7SixPairArchiveAdapter.ps1` did not compile, because its stand-ins lacked the two members #136 added. #136's own gate
  had not selected that script. `1c837811` adds the stand-ins and one case (44/0); the mod's source is unchanged.
- The same command then passed 34/34 in 18.35 min on `1c837811` (`candidate.log`), with 28 scripts selected with `-Focused`. The line
  `TOTAL PASS=0 FAIL=1` in it is the harness's own deliberate mismatch.
- `Package.ps1 -ArtifactQualifier release` passed on the same clean commit, and `Validate-Package.ps1` passed 12/12.
  The packaged DLL matches Candidate byte for byte.
- The guarded `mod-load-smoke` dry run (`-WhatIf`, run `release-0228-smoke-01`) passed in 44.27 min. It launched and
  installed nothing.
- Not in the selection and failing before this release too: `chunk7/Test-Chunk7OwnedAreaAutosaveBoundary.ps1` does not compile, also on
  0.2.27 (see the 0.2.25 index).

## KingmakerMountedCombat-0.2.28-release-diagnostic.zip

- ZIP SHA-256 `db3c0ff99c3acc09b14bbd8acbee34bcbf9a4bdce7758fa43dcff1e9e2105f97`
- DLL SHA-256 `4417dfb0b444c0d52d86b288d367c763d206bd28d64e35851fb67e9c50ce5565`
- DLL MVID `334b9ebb-783b-41c3-81b1-c79c3265cd52`
- Original manifest SHA-256 `8dc28e0faefd63dda7d1b85dca5e3d312b5acc9d5f0cdcd72cc6c50d0ec3a003`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
