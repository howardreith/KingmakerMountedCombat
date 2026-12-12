# Release 0.2.21 evidence

Raw SHA-256 is of the original output bytes as written on Windows (CRLF where the producer wrote them). Committed SHA-256 is
of the file in this folder: LF line endings, the lab path replaced by `<lab>`, nothing else edited. Hash the Git blob, not a
Windows checkout: `git cat-file blob HEAD:docs/evidence/release-0.2.21/<file> | sha256sum`.

| File | Producer | Raw SHA-256 (Windows output) | Committed SHA-256 |
|---|---|---|---|
| `KingmakerMountedCombat-0.2.21-release-diagnostic.zip.manifest.json` | `scripts/Package.ps1 -ArtifactQualifier release` at `c790d875` (clean worktree, local alias branch `codex/mounted-combat-release-0221-native`), written beside the mod ZIP | `1e0a63a1cf7692900b86ea16f3864c1c671e86ea0b977b33265a88928c322217` | `091e2e2164b7a6013418e0db77a65a91322872c16333ed2448aa3d1dea8f8e90` |
| `validate-mod-frozen.txt` | `scripts/Validate-Package.ps1` at `c790d875` on the frozen mod ZIP `41df7354...` | `b78f9db91f8e5fc40d41b69cbb6a47d43d76c9ca0f6674ce4ea11a4d57b2998e` | `89439bf016c85ca0ae1ebf9c3e7f3af107de8fbaf4e546000db2a07a70fbae94` |
| `python-extract-check.txt` | Python `zipfile` on the frozen mod ZIP: the raw member names must be exactly `KingmakerMountedCombat/Info.json` and `KingmakerMountedCombat/KingmakerMountedCombat.dll`; `extractall` then lists each extracted file with the first 16 hex digits of its SHA-256 | `f32b016a601c57ec822113e5743d0ed66fc384736fba566d5581aaad702746ba` | `2a9e41a773ce4008ecdc2dc55279176a78b973c6f58135643877e1e8592b4cec` |

**Startup smoke: not run.** The installed game on the build machine holds the owner's playthrough, and no live run is made on
it without the owner's say-so. No game process was started for this release and nothing was staged into the Mods folder. The
launcher's `-WhatIf` qualification of `mod-load-smoke` on the exact ZIP passed (`Runtime WhatIf purity PASS`: no evidence,
lock, transaction, Mods, process, game or save mutation; lab log `release-smoke-dryrun.log`, SHA-256
`5858386277fb8ba33bdd3fc4c2b1266f418936658c4816d3cc586378b39169cb`).

Validator: mod 12/0. No observer ships with 0.2.21 (as for 0.2.16 to 0.2.20).
