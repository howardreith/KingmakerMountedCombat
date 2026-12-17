# Save-02 · protected-state incident · 16 December 2026

## Verified restoration · 16 December 2026

**DATA restored.** The incident below is historical. Independent local review accepted recovery patch `cf267785e1889cd0e3f58179e33ccfeab8c85cdb` and supervised wrapper `862a377f8f899fdde531aca0e2f870f9d46182ef` on the separate local branch `codex/kmc-cav-save02-recovery`. Neither change is in the Charge draft. The transaction script stayed byte-identical. Two isolated harness attempts exposed PowerShell 5 AST and JSON wrapping differences. The corrected isolated sequence passed 29 checks in 7.7 s. It used private copies, simulated inventories and an in-memory registry sink. The initial live state matched all pins. The original lock, receipts, settings images, authorization evidence and logs were preserved privately.

| Windows PowerShell 5 stage | UTC on 16 December | Result |
| --- | --- | --- |
| Transaction WhatIf | 21:49:39–21:49:52 | PASS, same original lock, transaction, inventories and settings |
| Transaction confirmation | 21:50:01–21:50:13 | PASS, original lock closed, only the two transaction restoration times changed |
| Profile WhatIf after transaction | 21:50:32–21:50:44 | PASS, exact four approved pins, unchanged settings and rewritten state |
| Profile confirmation | 21:50:53–21:51:07 | PASS, repeated admission under a fresh profile lock |

The original combined transaction `60327035c69be0c059acd8b5bc5a479d5aa561ddfefc4c5962ec5ba195c27aa6` became `39677371bdc4f729302a3c1f9dc49f03b2cf9f6b436235d38533a9d4b6a5c4cc`. The recovery receipt `64798cde74f4d434d89d909a4128209604c69e51c777999df45d929c2f495c3b` reports PASS in `after-transaction-recovery` mode with native FAIL and zero admitted cache changes. Both windows stayed reserved across the handoff. An independent new read verified the original UMM bytes, all 66 preferences, 1,057 Mods files, 95 protected saves and 316 profile entries. No process, lock or authorization remained. No display adjustment. The [index](SPRINT-02B-EVIDENCE.json) records the four log hashes separately. The raw PASS and final FAIL at row 277 are unchanged. This Manual is permanently ineligible and Cold-02 is unused.

## Original incident

**Hold DATA.** Keep Kingmaker closed and both protected windows reserved until verified settlement. The compiled source for [draft #98](https://github.com/howardreith/KingmakerMountedCombat/pull/98) was `e3fa19c8512e22ce9678c4642cb9fb7df6396758`. Ledger row 276 passed the full WhatIf. Row 277 (`cav02-strike-save-02`) finished with a raw PASS and a final FAIL. Its isolated Manual cannot feed Cold-02. Recovery cannot change that verdict.

## Observations at the stop

The display checks and launch receipt matched a remote 1920×1200 physical, 1536×960 logical session. The subsequent read-only observation found a local 1920×1080 physical, 1280×720 logical session. The time and cause of this transition are unknown. No display setting was changed by the harness operator.

The launcher owner was PID 61904. Kingmaker PID 39740 exited. The combined state reports `restored` for Mods and saves. The outer orchestration reports `restoration-blocked` and the final result has `saveProtectionPassed=false`. The profile cache receipt has no admitted changes and its exact-restoration flag is false. No profile settlement marker exists. A separate fresh inventory matched the original profile digest across 316 entries, including caches. The settings remain separate.

All 66 registry entry names and kinds matched. The only changes were the resolution height DWord (1200 → 1080) and the two Unity session Binary entries (count and ID). The UMM comparison passed the native startup check. Normalizing LastUpdateCheck in memory left the original and live parsed XML equal. The preference validator refused the current image even with the original receipt and post-transaction mode. The matched receipt is ineligible for console admission and the single display delta is outside its paired rule. The historical L11 exception remains confined to its own run.

## Pre-recovery SHA-256 pins

| Artifact | Digest |
| --- | --- |
| Original transaction lock | `654d1748464a738c6fdc33a932b99bb200cbeddb7cc28d1ba02bc43bca9cbf93` |
| Combined transaction before any recovery | `60327035c69be0c059acd8b5bc5a479d5aa561ddfefc4c5962ec5ba195c27aa6` |
| Profile snapshot | `6393668a5e9d9e3361c51e4652021c738dd3a4fe7a7b61157485a8c52bedea96` |
| Current Params.xml | `40ae47ae0bed1c112c679a7b7f4cb1bab281199fda43cf89d922fa2b36184268` |
| Current PlayerPrefs JSON (repository text hash) | `01cb25d5ce1670f645cc75d3abcc71e3519953c8a60f05a7fd4467d18a3ffdcc` |
| Display receipt | `bf95fe0a33ff763e8045150af1fd90729ae0b0d5020e079d8f7d6d00a929d84a` |
| Original Params.xml and backup | `d5985a921f303a92cad04b3be03e31977e11886f96ecc5e2ab6d12af3a489e2a` |
| Original PlayerPrefs JSON | `819224c99986016f06aeebb837c3f1ef5b3af4bc3124c7f73de7119e0adefe05` |
| Current and original Mods | `d3ba94b1426495638984aef7f1cb09b523088af5cc6abb336206b5a23d00befb` |
| Current and original protected saves | `6a8a8ad183999ba1a62a3a6494026ad6c4a72654524ab8f390b918240aaeda29` |
| Current and original profile files | `ed82b992ca0e3fdecb8aff3e683b1518ab4f9e3b20476201d7ab3201fecbb676` |
| Request | `08f22c34e9c9830e4381cac9c45b9cecd7971dec25393997380bdfc23deebdbb` |
| Orchestration | `1cf998f9458c1964053d79dcb9df1e58b6cd018d9ab65e7103a906cca5d9c358` |
| Raw game result | `012fc598bc27ca7a767fddefca3a4a1fe139d76f7e49f1cf39ca8da57900801b` |
| Final result | `2bdfdda4a430e3944c6d91ba3d89711a5b71e388ea8e4a6dcb0b8177f1b1845f` |
| Isolated inventory | `5718b6b567aeb98ae096beefd6890b157e7a5303c1280c042b9823fe34c10389` |
| Cache receipt | `aeb310fb029141881b339f4030b35af9e9a69d29ac4ff7c1603bd38924f73a9f` |
| Retained Unity log | `21aaa4537ea4eb7f24780162f73cff7d2b97e2d065116c0ffdf515fed829349e` |
| Unusable checkpoint | `86ecd1effb37a46e2b30930fde50dd2b0a50e64c3c5420b1ef60014dc2a56f06` |

Private evidence includes byte copies of the original lock and transaction for comparison. Leave them in the lab. The [index](SPRINT-02B-EVIDENCE.json) binds candidate, MVID, request, reader, full WhatIf and launcher to row 277. The one load used an isolated copy of the immutable foundation, and one new Manual was observed. No human save was used.

## Decision required at the hold

Independent review confirmed that transaction recovery alone could close the lock while settings remain unsettled. Direct stale-lock profile recovery is prohibited for this scenario. The unmodified post-transaction reader rejects the display delta. Leave the original lock untouched until there is authority for a complete, independently reviewed procedure.

An authorized procedure would have to pin the named run, exact inputs above, display mode, owner and game absence, token links and both full preference images. Recheck the exact original lock and transaction before any transaction phase. Require the repository transaction WhatIf, then confirmation, then verify the resulting transaction separately because the script rewrites its receipt. Require the profile WhatIf and confirmation in post-transaction mode with the original snapshot, current settings and display pins above. Verify settings, all inventories, recovery receipt, process absence and authorization and lock clearance independently. Stop on any changed input or refusal. No manual settings edit, display adjustment, lock removal or change to ordinary admission.
