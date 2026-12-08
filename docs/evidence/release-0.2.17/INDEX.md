# Release 0.2.17 evidence

Raw SHA-256 is of the original output bytes as written on Windows (CRLF where the producer wrote them). Committed SHA-256 is
of the file in this folder: LF line endings, the lab path replaced by `<lab>`, a byte-order mark dropped, nothing else
edited. Hash the Git blob, not a Windows checkout: `git cat-file blob HEAD:docs/evidence/release-0.2.17/<file> | sha256sum`.

| File | Producer | Raw SHA-256 (Windows output) | Committed SHA-256 |
|---|---|---|---|
| `KingmakerMountedCombat-0.2.17-release-diagnostic.zip.manifest.json` | `scripts/Package.ps1 -ArtifactQualifier release` at `4ae39745` (clean worktree, local alias branch `codex/mounted-combat-release-0217-native`), written beside the mod ZIP | `967e7fd3feeb987518710790cf7a5c8624a28db5377617b4a146ec0efc8c1434` | `94e42f37953cae729d20e62a8edbd99c245984e3bfbd7b0ecd154631cba7b6b9` |
| `validate-mod-frozen.txt` | `scripts/Validate-Package.ps1` at `4ae39745` on the frozen mod ZIP `a634c75d…` | `5576d33c877398c83f419a33a096df356c719461da307f62e773b2d89db6f8f3` | `ea077dddfc7941d90a55cce0bd5d980e9de29a07b4effcfa052e70968d46d6bf` |
| `python-extract-check.txt` | Python `zipfile` on the frozen mod ZIP: the raw member names must be exactly `KingmakerMountedCombat/Info.json` and `KingmakerMountedCombat/KingmakerMountedCombat.dll`; `extractall` then lists each extracted file with the first 16 hex digits of its SHA-256 | `713c9903ff6a050b72e1279d33a4cfb50eab425b1d59bd644a3e9654146683e7` | `728e6e94fea88ee7c003208c969a9d34c943e984ccca504a57a3b672015de119` |
| `smoke-release0217-smoke-1-runtime-game-result.json` | the game side of guarded run `release0217-smoke-1` (`scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1 -Scenario mod-load-smoke`) | `dd3d9ab9c7852d569f9ad5f1b0cf402a16eee4c95755a4601adb40718c3331e6` | `45f4e06936db62cfd17fdde116964f4ae090efde3625a56456f146f571d985f9` |
| `smoke-release0217-smoke-1-runtime-result.json` | the launcher's verdict for that run | `1835610e829c315b7ae352572cd854149ef53c9b98a003ea6704a4c5414aa60f` | `c5f3c33997557688a7aed29946721d7a7ea6f20a9028ac233372bedf5e8dfa11` |
| `smoke-release0217-smoke-1-orchestration.json` | the launcher's orchestration record for that run | `ef82ee86b1e35ff45e5d5ec9369b12af5a150268cbc52328aa3e7cc397eefbda` | `681c8320d7a1e9bd6f40f273ae665e14c95958c0d63a828da56b61a2473582b1` |
| `smoke-release0217-smoke-1-startup-smoke-quarantined-write.json` | the launcher's record of the one verified ZFavoredClass listing rewrite it accepted | `c99ecbd9d4453c2e272271b4869d51a9c81cdc72a2c3bd664521f85629ab180d` | `ed291165ebff260950ec511917c076703ec92f6c1bb7144276c02fc6313e5b51` |
| `smoke-release0217-smoke-1-transaction-state.json` | the run's durable transaction state (phase `restored`) | `d8f34fc6a865e64e1381ee03338f1a359750bd71d5f8070c9802bdd43266ca76` | `f4262aa9a2c7bda3a92a9576df6958810509a39d9c97e024dee38b60c5a79d79` |

**Startup smoke `release0217-smoke-1`.** PASS on both sides. Game side: Kingmaker 2.1.7b, UMM 0.33.0, Harmony12 1.2.0.1, mod
`KingmakerMountedCombat` 0.2.17 with DLL `dcaa6cf0…a222b` (MVID `ff7abaa7…`), no errors. Launcher verdict PASS with no
errors: ZFavoredClass rewrote its own `loaded_blueprints.txt` during startup, as for 0.2.16; the launcher verified and
recorded the rewrite and accepted it. Mods digest `d3ba94b1…` and save inventory digest `6a8a8ad1…` were identical before
and after. No lab lock was left. Startup only: no save, area, unit or combat was exercised, and the 0.2.17 change has not
been played in the game.

Validator: mod 12/0. No observer ships with 0.2.17 (as for 0.2.16).
