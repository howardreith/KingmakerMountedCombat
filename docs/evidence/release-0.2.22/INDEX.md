# Release 0.2.22 evidence

Raw SHA-256 is of the original output bytes as written on Windows (CRLF where the producer wrote them). Committed SHA-256 is
of the file in this folder: LF line endings, the lab path replaced by `<lab>`, nothing else edited. Hash the Git blob, not a
Windows checkout: `git cat-file blob HEAD:docs/evidence/release-0.2.22/<file> | sha256sum`.

| File | Producer | Raw SHA-256 (Windows output) | Committed SHA-256 |
|---|---|---|---|
| `KingmakerMountedCombat-0.2.22-release-diagnostic.zip.manifest.json` | `scripts/Package.ps1 -ArtifactQualifier release` at `0ba201ed` (clean worktree, local alias branch `codex/mounted-combat-release-0222-native`), written beside the mod ZIP | `738ba67ad64265507cbbd7f5eed016a894c7435bb1b02c09cebe9ac1bc063474` | `ea9518143808b161c65dbda7f8ebdfdd6ee34ccc96fe927717d886922dcabfe5` |
| `validate-mod-frozen.txt` | `scripts/Validate-Package.ps1` at `0ba201ed` on the frozen mod ZIP `6dd334e0...` | `1cc89462f71d7c383fbc44a250c0f1394b4b349717ef495f4c5fb2d601897efe` | `d3eab994cd8d09222a7f3aadc388c032860b9eca072c3e29826ffa53d4c7cbfe` |
| `python-extract-check.txt` | Python `zipfile` on the frozen mod ZIP: the raw member names must be exactly `KingmakerMountedCombat/Info.json` and `KingmakerMountedCombat/KingmakerMountedCombat.dll`; `extractall` then lists each extracted file with the first 16 hex digits of its SHA-256 | `66974cc2c65550813c1e2daeae680aea1abdd8376cc1992315b9ea6389ed7d7e` | `f5f39ef55092e1960b868c9f92a6e70385fd3f0e01d46ced08cc3cc339497ba5` |

**Startup smoke: not run.** The installed game on the build machine holds the owner's playthrough, and no live run is made on
it without the owner's say-so. No game process was started for this release and nothing was staged into the Mods folder. The
launcher's `-WhatIf` qualification of `mod-load-smoke` on the exact ZIP passed (`Runtime WhatIf purity PASS`: no evidence,
lock, transaction, Mods, process, game or save mutation; lab log `release-smoke-dryrun.log`, SHA-256
`36707ce2d695e644a0fbceba444fa34135094fdd8c0f095a7a7f830885dd49ce`).

Validator: mod 12/0. No observer ships with 0.2.22 (as for 0.2.16 to 0.2.21).
