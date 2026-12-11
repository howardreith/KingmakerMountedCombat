# Release 0.2.20 evidence

Raw SHA-256 is of the original output bytes as written on Windows (CRLF where the producer wrote them). Committed SHA-256 is
of the file in this folder: LF line endings, the lab path replaced by `<lab>`, nothing else edited. Hash the Git blob, not a
Windows checkout: `git cat-file blob HEAD:docs/evidence/release-0.2.20/<file> | sha256sum`.

| File | Producer | Raw SHA-256 (Windows output) | Committed SHA-256 |
|---|---|---|---|
| `KingmakerMountedCombat-0.2.20-release-diagnostic.zip.manifest.json` | `scripts/Package.ps1 -ArtifactQualifier release` at `73499462` (clean worktree, local alias branch `codex/mounted-combat-release-0220-native`), written beside the mod ZIP | `9bfcb801f785450c80b7406acb7515b99ed825fce96146b8202f5db02d0d3d58` | `e01d876ce7bcc79ccd6b85c8801ff0c54e404ec5952b66c408df26f631e1925d` |
| `validate-mod-frozen.txt` | `scripts/Validate-Package.ps1` at `73499462` on the frozen mod ZIP `f6fde8fe...` | `36d3a8171c2db982c0271070f78a5b82a71de3dd906dc5fc6aef2ca1a71d1ae3` | `3b835dd863c7ea6ac00aa75448175ede57f9369d391cd5ee9aabf729c6e59cec` |
| `python-extract-check.txt` | Python `zipfile` on the frozen mod ZIP: the raw member names must be exactly `KingmakerMountedCombat/Info.json` and `KingmakerMountedCombat/KingmakerMountedCombat.dll`; `extractall` then lists each extracted file with the first 16 hex digits of its SHA-256 | `2f957e2af8d3057d1ee4d283aaeef662ad12ee9fde267ce8ecf26a02f3947084` | `f99a307d499ffe34853526a2ac5af07c94fd366cd3afce87b825bc7b61765888` |

**Startup smoke: not run.** The installed game on the build machine holds the owner's playthrough, and no live run is made on
it without the owner's say-so (for 0.2.19 the owner chose to publish without one). No game process was started for this
release and nothing was staged into the Mods folder. The launcher's `-WhatIf` qualification of `mod-load-smoke` on the exact
ZIP passed (`Runtime WhatIf purity PASS`: no evidence, lock, transaction, Mods, process, game or save mutation; lab log
`release-smoke-dryrun.log`, SHA-256 `4ede1fd480502afc334283c330fc06ea67e6e9441ccd58169f26df059a1535ee`).

Validator: mod 12/0. No observer ships with 0.2.20 (as for 0.2.16 to 0.2.19).
