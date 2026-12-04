# Release 0.2.16-alpha.7 evidence

Raw SHA-256 is of the original output bytes as written on Windows (CRLF where the producer wrote them). Committed SHA-256 is
of the file in this folder: LF line endings, the lab path replaced by `<lab>`, a byte-order mark dropped, nothing else
edited. Hash the Git blob, not a Windows checkout: `git cat-file blob HEAD:docs/evidence/release-0.2.16-alpha.7/<file> | sha256sum`.

| File | Producer | Raw SHA-256 (Windows output) | Committed SHA-256 |
|---|---|---|---|
| `KingmakerMountedCombat-0.2.16-alpha.7-release-diagnostic.zip.manifest.json` | `scripts/Package.ps1 -ArtifactQualifier release` at `d175735e` (clean worktree), written beside the mod ZIP | `4607c872790fa298ff5c1bc4309533ed4517ed360ec7a51f6c7bf5120ee973c3` | `277fdd5cce776cf40031dbc6c29d51d80acab5ac2391d641beb3ccc557bafb25` |
| `KmcRemovalObserver-0.1.0-observer.8-release-diagnostic.zip.manifest.json` | the 0.2.16-alpha.2 packaging run at `7a9861a5`, reused unchanged (the observer source is unchanged since then) | `539dfa99ae93db2dfaa4d9e26b854d4bf47fa63d780c53e2f6f77502aeec0940` | `da0a77aa00e0bb7c6a26a3ddbaf7f0c092317b52bb388376a6a270bc9ba096bd` |
| `validate-mod-frozen.txt` | `scripts/Validate-Package.ps1` (this checkout at `d175735e`) on the frozen mod ZIP `0c02e1c3…` | `03d33b1482ea86acd07d296720d798dd76ad67f256df12f0876754ac5ce54154` | `44061a70ecc0fd840132ff8f77f9a63227ff88c2b09d95a0408e462c9db361af` |
| `validate-observer-frozen.txt` | `scripts/Validate-ObserverPackage.ps1` on the frozen observer ZIP `2c0fe382…` | `c2f3081d00c329af5ce368619576f42a0f7ce63176d08861947d3e1d86a19138` | `150abb82730c486f203daf8b994bbb6bb9ae84cdcc7cd2a6c32b38760701cbdb` |

The observer manifest and validator output are byte-identical to those recorded for 0.2.16-alpha.2
(`docs/evidence/release-0.2.16-alpha.2/INDEX.md`). Validators: mod 12/0, observer 8/0. Offline evidence only.
