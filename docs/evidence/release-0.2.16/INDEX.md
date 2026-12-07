# Release 0.2.16 evidence

Raw SHA-256 is of the original output bytes as written on Windows (CRLF where the producer wrote them). Committed SHA-256 is
of the file in this folder: LF line endings, the lab path replaced by `<lab>`, a byte-order mark dropped, nothing else
edited. Hash the Git blob, not a Windows checkout: `git cat-file blob HEAD:docs/evidence/release-0.2.16/<file> | sha256sum`.

| File | Producer | Raw SHA-256 (Windows output) | Committed SHA-256 |
|---|---|---|---|
| `KingmakerMountedCombat-0.2.16-release-diagnostic.zip.manifest.json` | `scripts/Package.ps1 -ArtifactQualifier release` at `bfc33a1b` (clean worktree, local alias branch `codex/mounted-combat-stable-0216-native`), written beside the mod ZIP | `476a347bea3735f8d9d63d76bb6d6cd32267f27f4ad1325570b11142de9970ed` | `5ec974f323d144e24b450fd91d894b9dc92d953632e080ad687169977246abc4` |
| `validate-mod-frozen.txt` | `scripts/Validate-Package.ps1` (this checkout at `bfc33a1b`, which refuses backslash member names) on the frozen mod ZIP `61d477f1…` | `71f3718b66653aff63f024b1380cd78bcb8ce42b2b64985a283ec4a6101eefe0` | `9949307229fa99882b1463b244689ce5e8da02f912be458da53cff6e45d9fe1d` |
| `python-extract-check.txt` | Python `zipfile` on the frozen mod ZIP: the raw member names must be exactly `KingmakerMountedCombat/Info.json` and `KingmakerMountedCombat/KingmakerMountedCombat.dll`; `extractall` then lists each extracted file with the first 16 hex digits of its SHA-256 | `4b32197d9ec4b03444082272aaf37cbfe2abd8248e897f9d8ca998a3d2995e56` | `c96c91512016c5c44849c69a9519629a6ab76002411c677c259f6159ed57a4c3` |
| `smoke-stable0216-smoke-1-runtime-game-result.json` | the game side of guarded run `stable0216-smoke-1` (`scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1 -Scenario mod-load-smoke`, the #76 launcher) | `9cad6d01db206b64d4e97bbb1c4e1ef76114928bc05c9a922f521e5703406fb3` | `30c4aea71d8ff6c17624eec8395d22ce32d03e4e0bdc74f4d8a11eda640e2d32` |
| `smoke-stable0216-smoke-1-runtime-result.json` | the launcher's verdict for that run | `d2522dfc8e7d69234871241b3bf0be6a38f43f03bf3ecdcbf2fab51f92b2ad05` | `2302346894d5ae72ff71370b3db440cc038bbf4b747e3bb830614c7e3201c225` |
| `smoke-stable0216-smoke-1-orchestration.json` | the launcher's orchestration record for that run | `8422ce8a13afe9fe6beb56fef099dcc29b44ce60ea89f1503b05478acdf9e916` | `a3873ad5863353a6674b9a7889377893508955c7c13a3965a866442f57ea5f39` |
| `smoke-stable0216-smoke-1-startup-smoke-quarantined-write.json` | the launcher's record of the one verified ZFavoredClass listing rewrite it accepted (#76 policy) | `5cc28ba8da23489cb2f41484f087dac1cf0eb365a1ba1d4e26dccd1b0a371465` | `ed70353a70d9ae5a086b159fddecb39d855feda0cb3e5acc0377f16291e5ba22` |
| `smoke-stable0216-smoke-1-transaction-state.json` | the run's durable transaction state (phase `restored`) | `7f08b5d5e263e42acdf4f9691dff24c48c10158a0145bdb0791c4765550fee5c` | `956bc6b5e67190b586cf80f8795782ee56da504215d4c07f4e8f09f98f02df2a` |

**Startup smoke `stable0216-smoke-1`.** PASS on both sides. Game side: Kingmaker 2.1.7b, UMM 0.33.0, Harmony12 1.2.0.1, mod
`KingmakerMountedCombat` 0.2.16 with DLL `f84fbff1…52ef9` (MVID `0b308d03…`), no errors. Launcher verdict PASS with no
errors: ZFavoredClass rewrote its own `loaded_blueprints.txt` during startup, as for the alphas; the #76 launcher verified
the quarantined bytes, the restored original and the pre-run digests, recorded the rewrite and accepted it. Mods digest
`d3ba94b1…` and save inventory digest `6a8a8ad1…` were identical before and after. No lab lock was left. Startup only: no
save, area, unit or combat was exercised; gameplay acceptance is the owner's playtest of 0.2.16-alpha.9, the same game code.

Validator: mod 12/0. No observer ships with 0.2.16 (as for 0.2.15).
