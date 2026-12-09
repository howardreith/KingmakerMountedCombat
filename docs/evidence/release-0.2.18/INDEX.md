# Release 0.2.18 evidence

Raw SHA-256 is of the original output bytes as written on Windows (CRLF where the producer wrote them). Committed SHA-256 is
of the file in this folder: LF line endings, the lab path replaced by `<lab>`, a byte-order mark dropped, nothing else
edited. Hash the Git blob, not a Windows checkout: `git cat-file blob HEAD:docs/evidence/release-0.2.18/<file> | sha256sum`.

| File | Producer | Raw SHA-256 (Windows output) | Committed SHA-256 |
|---|---|---|---|
| `KingmakerMountedCombat-0.2.18-release-diagnostic.zip.manifest.json` | `scripts/Package.ps1 -ArtifactQualifier release` at `a481a837` (clean worktree, local alias branch `codex/mounted-combat-release-0218-native`), written beside the mod ZIP | `0f61f5e97d8ea7cc09eab2920372fb4a612f94a8defd44806eaeced4655c0579` | `573be5d58791c491f61b9f765994abce0608ea05cf1bec122e4200ff1da2382c` |
| `validate-mod-frozen.txt` | `scripts/Validate-Package.ps1` at `a481a837` on the frozen mod ZIP `aed74b45…` | `007cf79e46b034f17fc79fb2c8c1aea5c9622aee6100db0eb0235be249209736` | `489493dc32c99ed8fff64920caa0622f47a65564b2ce553a4a7a40f37199f002` |
| `python-extract-check.txt` | Python `zipfile` on the frozen mod ZIP: the raw member names must be exactly `KingmakerMountedCombat/Info.json` and `KingmakerMountedCombat/KingmakerMountedCombat.dll`; `extractall` then lists each extracted file with the first 16 hex digits of its SHA-256 | `7ee16fcaf691f87b471d6ec6a296ce6b4a278b4c0fae233d908d699bf8f8f8dc` | `d0bbca22d5f0474d14fb46004c144bb6e864861a1c5d75cb145c6095aecc7710` |
| `smoke-release0218-smoke-1-runtime-game-result.json` | the game side of guarded run `release0218-smoke-1` (`scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1 -Scenario mod-load-smoke`) | `3272440605a290a772592c7e0b50a530ebd2bf58302b6514753eb829515accb4` | `5cac78264c68277f6d42361feeab7317857cdab6ae3182445d1b76428295c69e` |
| `smoke-release0218-smoke-1-runtime-result.json` | the launcher's verdict for that run | `443463a176bc9b017183dd90b800151711d34ce9623059348fb60930482fb91c` | `5b4bd304708d151eed92786da22316cfdb9e94443f833070e3e05ab4ea231732` |
| `smoke-release0218-smoke-1-orchestration.json` | the launcher's orchestration record for that run | `9b7c2535a206ab9c81d61e66017cd5ea2ea0075f1f499e8d186a239d06bd96df` | `28e7aa50f852192e93e45d1c6f1ea760018aadc07cab18d33410f4933b7af582` |
| `smoke-release0218-smoke-1-startup-smoke-quarantined-write.json` | the launcher's record of the one verified ZFavoredClass listing rewrite it accepted | `0e79a91c6bae6e8a9acbd9bed6c20170981f7be2491f7df6d16b0c82e1b7e5b7` | `000ac20bb182f2990829310109d59de6ddba25a2a00fdafa071c76b93dfe000f` |

The run's durable transaction state (lab `runtime-state/run-transactions/release0218-smoke-1.json`) is not committed: it
names a user profile folder. Its facts: mode `no-save-v1`, phase `restored`, `modsRestored`, `saveProtectionPassed`,
`baselineImmutable`, `workingRestored` and `saveWriteAllowlistPassed` all true, no restoration errors, and the Mods and
save inventory digests below identical before and after.

**Startup smoke `release0218-smoke-1`.** PASS on both sides. Game side: Kingmaker 2.1.7b, UMM 0.33.0, Harmony12 1.2.0.1, mod
`KingmakerMountedCombat` 0.2.18 with DLL `457c2d25…4edf` (MVID `3c1915b9…`), no errors. Launcher verdict PASS with no
errors: ZFavoredClass rewrote its own `loaded_blueprints.txt` during startup, as for 0.2.16 and 0.2.17; the launcher
verified and recorded the rewrite and accepted it. Mods digest `d3ba94b1…` and save inventory digest `6a8a8ad1…` were
identical before and after. No lab lock was left. Startup only: no save, area, unit or combat was exercised.

Validator: mod 12/0. No observer ships with 0.2.18 (as for 0.2.16 and 0.2.17).
