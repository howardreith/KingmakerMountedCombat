# PR-2 supplemental ledger excerpt (operator records, not controller output)

Scoped, read-only excerpt of `analysis-cache/mounted-alpha2-melee-pose-20261124/decomposition/TRANSITION-LEDGER.jsonl`, the
append-only, hash-chained operator ledger the owner asked for (each entry carries the SHA-256 of the previous line in
`prev_sha256`). The lines below are copied byte for byte; each is followed by its own SHA-256. Generated 2026-11-30T12:40:38+00:00.

```json
{"authority": "owner instruction 2026-11-26e", "budget": "210 minutes unchanged, no new minutes", "caps": {"PR-1": 15, "PR-2": 3, "PR-3": 5, "PR-4": 8, "PR-5": "9 after round-7 settlement", "PR-6": 2}, "exceptions": "one owner resume of PR-4's R4-F3 no-progress stop within cap 8; one ordinary resume to settle Bite round 7; one owner resume of an R4-F2 no-progress stop after settlement, cap 9", "file": "owner-continuations/owner-continuation-2026-11-26e-continuation.md", "kind": "owner_instruction", "prev_sha256": "6bc4aaa433798efb37014d888d7ae61d4e99be42aee3f96a80b2e03c7e6d122d", "program_ceilings": "42 child / 49 lifetime (including 7 on PR #64)", "seq": 100, "sha256": "e16e9b72bfe4588e59c6b0f3f628b0528a3d1c48e744b4dced67da5252b0354b", "utc": "2026-11-27T01:47:39+00:00"}
```

SHA-256 `79073cb9b25e833343d64310a17aa4dd32ae4fe6abdee84bd97ad85ad073eebc`

```json
{"authority": "owner instruction 2026-11-26e section 7 (PR-2 starts on PR-1 accepted source; existing three-review allocation)", "base": "PR-1 source H aa15e1f2277364ed9dc2c2c322462fa4a9166322 (target branch codex/mmr-attack-orders, whose head is archive A f7edd298)", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "github_pr": 70, "kind": "enrollment", "local_focused": "16 of 16 children, harness 245/0, lifecycle 99/0", "max_rounds": 3, "pr": "PR-2", "prev_sha256": "16a65518abc3990cb754ffb2d3c9118f9a735f8d7462b9d3126d95b97ac08591", "reconciliation": "prepared commits e6b75f29, 6d531c00, 356a0f08 cherry-picked onto H as aeaf42df, 9cbd4b2f, 46e573d1; conflicts at shared insertion points resolved by union; reconciliation commit 003dc9bd; prepared branch preserved as codex/mmr-tb-approach-prepared-on-95c26e59", "seq": 109, "utc": "2026-11-27T02:38:23+00:00"}
```

SHA-256 `927503323769665d762e3826d7fb39b35b22aa3bdd8cb14a56028213b94611f5`

```json
{"budget": "budget mounted-alpha2-melee-pose-20261124: spent 174.38 of 210 min (read after the PR-2 gate)", "candidate": "003dc9bdd5beca6bdb84da6316810e0aece25efa", "child_rounds": "0 of 3 used", "kind": "pre_review_check", "pr": "PR-2", "prev_sha256": "927503323769665d762e3826d7fb39b35b22aa3bdd8cb14a56028213b94611f5", "program_rounds": "before this round: 32 executed child reviews of 42 (31 controller-recorded + PR-5 round 7 unsettled, counted once), 39 executed lifetime of 49; after it 33 / 40", "round": 1, "seq": 110, "utc": "2026-11-27T02:40:02+00:00"}
```

SHA-256 `3fd9a8a4e6c17fafd54b2f8909a42c9282fb2c1164c36fead208853c2cf094eb`

```json
{"correction": "seq 110 stated the budget as 174.38 minutes spent without a fresh read; the read at 2026-11-27T02:42Z shows: budget mounted-alpha2-melee-pose-20261124: spent 174.3 of 210 min; remaining 35.7 min; entries 248 (running 0, interrupted 0, unreconciled 0)", "corrects_seq": 110, "kind": "correction", "pr": "PR-2", "prev_sha256": "3fd9a8a4e6c17fafd54b2f8909a42c9282fb2c1164c36fead208853c2cf094eb", "seq": 111, "utc": "2026-11-27T02:40:14+00:00"}
```

SHA-256 `b52ea848d0134acd1d7011d129c8e0ed35d9871881084625860b354472fd2e87`

```json
{"accepted_source": {"PR-1": "H aa15e1f2 A f7edd298", "PR-3": "H 8bfe701d A 54311f1d"}, "authority": "owner instruction 2026-11-26f", "budget": "210 -> 270", "execution_allowances": {"PR-1": 15, "PR-2": 3, "PR-3": 5, "PR-4": 10, "PR-5": 10, "PR-6": 2}, "file": "owner-continuations/owner-continuation-2026-11-26f-continuation.md", "file_sha256": "dddeea571f7e09ab1026929b3565b5195db75f6a3e04828fd7273b5c7e186a8a", "kind": "owner_instruction", "pr4": "supported resume of the 8/8 cap stop to completed-round cap 10", "pr5": "transport activation invalidates round 7; completed-round cap 9, execution ceiling 10; one conditional R4-F2 no-progress resume", "prev_sha256": "4cb4c278ca4abcdd063e16c18437d65c63b399e1152bf0ecdacaac2ce6ebae60", "product_ceilings": "45 child / 52 lifetime executions; plus at most 2 infrastructure reviews (combined 54)", "seq": 119, "utc": "2026-11-27T04:52:35+00:00"}
```

SHA-256 `9092246a73e2b3a3eaa3f003d7cf4048a11143cc38273201db147cda5158bda5`

```json
{"authority": "owner instruction 2026-11-26f section 3", "before": "spent 180.6 of 210 min; remaining 29.4 min; entries 267", "budget_id": "mounted-alpha2-melee-pose-20261124", "from_minutes": 210, "kind": "budget_adjustment", "mechanism": "WorkflowBudget.ps1 Update-KmcWorkflowBudgetRecord (locked), allowanceAdjustments entry appended", "prev_sha256": "9092246a73e2b3a3eaa3f003d7cf4048a11143cc38273201db147cda5158bda5", "result": "budget mounted-alpha2-melee-pose-20261124: spent 180.6 of 270 min; remaining 89.4 min; entries 267 (running 0, interrupted 0, unreconciled 0)", "seq": 120, "to_minutes": 270, "utc": "2026-11-27T04:52:35+00:00"}
```

SHA-256 `55b58e38294a4d42524eb50c4dc832c2c86072f7b6685b5b2a706bf406bb11c3`

```json
{"candidate": "003dc9bdd5beca6bdb84da6316810e0aece25efa", "controller_status": "ACTIVE (1 of 3)", "decision": "changes_required", "kind": "review_result", "new_blocking": ["R1-F1", "R1-F2", "R1-F3", "R1-F4", "R1-F5", "R1-F6", "R1-F7", "R1-F8", "R1-F9", "R1-F10", "R1-F11"], "note": "appended late (after the closing report of 26e); original order preserved", "optional": ["R1-F12"], "pr": "PR-2", "prev_sha256": "e101c5e30103fc5620a6fdee4d8c6c9573d7cf440e447a5e809e79a25e06dc79", "round": 1, "seq": 123, "utc": "2026-11-27T05:27:20+00:00"}
```

SHA-256 `a8ab80946741e66e790fa5179fb455980b8546adf10d03fdfd8a4dfa1b265079`

```json
{"authority": "owner instruction 2026-11-26f section 6 (Accounting)", "balances_at_reconciliation": "PR-2 1 of 3 executions; product child 35 of 45, lifetime 42 of 52; infrastructure 1 of 2; combined 43 of 54", "finding": "R1-F11", "fix": "docs/missions/mmr-split/PR-2-ledger-excerpt.md (byte-for-byte lines with SHA-256) and docs/missions/mmr-split/PR-2-submission-checklist.md are committed in the next candidate; the PR-2 mission file is not edited (the controller pins its snapshot)", "kind": "reconciliation", "omission": "the record was not committed into the candidate (no PR-2 ledger excerpt existed), so the reviewer could not verify it", "original_record": "seq 110 (kind pre_review_check, utc 2026-11-27T02:40:02Z) written before the round-1 review request; its budget figure corrected by seq 111 (2026-11-27T02:40:14Z, read 174.3 of 210 min); the round-1 report file was written 2026-11-27T02:40:01Z and the review returned 02:57:34Z", "pr": "PR-2", "prev_sha256": "a8ab80946741e66e790fa5179fb455980b8546adf10d03fdfd8a4dfa1b265079", "seq": 124, "utc": "2026-11-27T05:27:20+00:00"}
```

SHA-256 `a85fd4998dfb7a1da2d27e355e8059a145b396ba909f4551e338d28a8848d959`

```json
{"authority": "owner instruction 2026-11-26f sections 2 and 6 (PR-2 allowance 3 reviewer executions)", "blocking_evidence": "R1-F1..R1-F11 each with production change and evidence (attack-path harness through actual click admission, allocation and strike; components; installed IL sequences); R1-F12 optional, fixed", "budget": "budget mounted-alpha2-melee-pose-20261124: spent 199.64 of 270 min; remaining 70.37 min; entries 293 (running 0, interrupted 0, unreconciled 0)", "candidate": "the records commit that regenerates docs/missions/mmr-split/PR-2-ledger-excerpt.md with this entry (source commit f86c50e4)", "child_usage": "PR-2: 1 of 3 executions used before this round (round 1, recorded); 2 of 3 after it", "executed_reviews": "before this round: product child 35 of 45, lifetime 42 of 52; infrastructure 1 of 2 (combined 43 of 54); after it: child 36 of 45, lifetime 43 of 52, combined 44 of 54", "kind": "pre_review_check", "pr": "PR-2", "prev_sha256": "e486a3a4a52c1872baa0c98bf3ef78b341d13e5d0fa0c942bb075c7b77709d0e", "recorded_results": "PR-1 15 (accepted), PR-2 1, PR-3 4 (accepted), PR-4 8, PR-5 6 (plus round 7 executed, unsettled)", "round": 2, "seq": 126, "utc": "2026-11-27T05:28:45+00:00"}
```

SHA-256 `fd0e94f0ba538fce4b90c221d26c88fbc78c119f09e28b8c16707f3a8e076d6a`

```json
{"candidate": "b26bc6012ca525603b9ce136ecd7d84fa68a5f34", "controller_status": "ACTIVE (2 of 3)", "decision": "changes_required", "executions": "PR-2 2 of 3; product child 36 of 45; lifetime 43 of 52", "kind": "review_result", "new_blocking": ["R2-F1", "R2-F2", "R2-F3"], "pr": "PR-2", "prev_sha256": "0c497d52ff9e2bf775aa2bb0ac935c38a2a07dafc04219989042a29e063e2fbc", "rejected": ["R1-F2", "R1-F3", "R1-F4", "R1-F6", "R1-F7", "R1-F9", "R1-F10"], "round": 2, "seq": 128, "utc": "2026-11-27T05:56:32+00:00", "verified": ["R1-F1", "R1-F5", "R1-F8", "R1-F11", "R1-F12"]}
```

SHA-256 `19daec9db87f65faf4d956692d3b2e4c2bb5b8693c83911b20cc2f60144be64e`

```json
{"authority": "owner instruction 2026-11-26f sections 2 and 6 (PR-2 allowance 3 reviewer executions; this is the third and last)", "blocking_evidence": "R1-F2, R1-F3, R1-F4, R1-F6, R1-F7, R1-F9, R1-F10, R2-F1, R2-F2, R2-F3 each with production change and harness/component evidence (attack-path harness 302/0, components 1545/0, lifecycle 99/0, approach contract 13/0)", "budget": "budget mounted-alpha2-melee-pose-20261124: spent 218.54 of 270 min; remaining 51.45 min; entries 316 (running 0, interrupted 0, unreconciled 0)", "candidate": "the records commit that regenerates docs/missions/mmr-split/PR-2-ledger-excerpt.md with this entry (source commit 429aa687)", "child_usage": "PR-2: 2 of 3 executions before this round; 3 of 3 after it", "executed_reviews": "before this round: product child 36 of 45, lifetime 43 of 52; infrastructure 2 of 2 (combined 45 of 54); after it: child 37 of 45, lifetime 44 of 52, combined 46 of 54", "kind": "pre_review_check", "pr": "PR-2", "prev_sha256": "a717971a037b22f4a86b8a9b6532634cf62beb607f1bbc3903ed9d235c0de866", "recorded_results": "PR-1 15 (accepted), PR-2 2, PR-3 4 (accepted), PR-4 8, PR-5 6 (plus round 7 executed, unsettled)", "round": 3, "seq": 130, "utc": "2026-11-27T06:13:21+00:00"}
```

SHA-256 `5a9127faa3c3dc06354a647fc43c46c5931c1f3b3ca8bd0ecdc53747dbef4787`

```json
{"candidate": "a7d2ce0fd46ea32fdf4f7477c932b761ccb69857", "controller_status": "BLOCKED: no progress (R1-F10, R1-F6, R1-F7, R1-F9 open for 3 consecutive reviews), also at the execution allowance 3 of 3", "decision": "changes_required", "disposition": "stop preserved per owner instruction 2026-11-26f section 2 (no exception for PR-2); not resumed, no replacement enrollment", "executions": "PR-2 3 of 3; product child 37 of 45; lifetime 44 of 52; combined 46 of 54", "kind": "child_stop", "open_blocking": ["R1-F6", "R1-F7", "R1-F9", "R1-F10", "R2-F3"], "optional": ["R3-F1"], "pr": "PR-2", "prev_sha256": "5a9127faa3c3dc06354a647fc43c46c5931c1f3b3ca8bd0ecdc53747dbef4787", "round": 3, "seq": 131, "utc": "2026-11-27T06:35:48+00:00", "verified_this_round": ["R1-F2", "R1-F3", "R1-F4", "R2-F1", "R2-F2"]}
```

SHA-256 `0f366ba8fc2dee098724f77110c50fd8cd67a67877fe9e11a1ed3b017d752278`

```json
{"correction": "the excerpt text called seq 127 the round-2 result with 9 blocking findings; the round-2 result left 10 blocking findings open (7 rejected: R1-F2, R1-F3, R1-F4, R1-F6, R1-F7, R1-F9, R1-F10; 3 new: R2-F1, R2-F2, R2-F3), as seq 127 itself records. The excerpt is not regenerated: PR-2 is stopped and its branch is left at a7d2ce0f.", "corrects": "docs/missions/mmr-split/PR-2-ledger-excerpt.md reconciliation text generated with seq 130", "finding": "R3-F1 (optional)", "kind": "correction", "pr": "PR-2", "prev_sha256": "7f98b6a096bd1dc87eabf7ad3391262e53098bdfc98fd32e0eea198171d4353a", "seq": 134, "utc": "2026-11-27T06:59:20+00:00"}
```

SHA-256 `290ffae10c28df68ff0bd8b7f8b15333df547ee858cd756e617b64df6bc19cce`

```json
{"accepted_source": {"PR-1": "H aa15e1f2 A f7edd298", "PR-3": "H 8bfe701d A 54311f1d"}, "authority": "owner instruction 2026-11-27a", "budget": "270 -> 300", "execution_allowances": {"PR-1": 15, "PR-2": 5, "PR-3": 5, "PR-4": 11, "PR-5": 10, "PR-6": 2}, "file": "owner-continuations/owner-continuation-2026-11-27a-continuation.md", "file_sha256": "ef66406f4cbe61c2179541e1cc13a6cab59ac8b0f7c13d006d5bb93ac0df3e2d", "infrastructure": "supported cancellation of devproc-claude-gh-transport-literal-escapes-20261126235651-28f5 only; continue branch claude/gh-transport-literal-escapes and PR #8 unenrolled with standalone validation; reviews 3 and 4", "kind": "owner_instruction", "pr5": "after acceptance: separate immutable install, activate on Bite only, invalidate round 7 via supported route, fresh round 8 (execution 8, completed result 7); one conditional R4-F2 no-progress resume within cap 9 / ceiling 10", "prev_sha256": "17ee49b1cd28a6853713f18560952f92734ed652f50870ed5884e2e1b45e60a3", "product_ceilings": "48 child / 55 lifetime executions (incl. PR #64's 7); infrastructure 4 total (2 spent); combined 59", "resumptions": "PR-2 no-progress stop and exhausted cap -> completed-round cap 5; PR-4 no-progress stop on R5-F1 at 9 -> cap 11", "seq": 136, "utc": "2026-11-27T13:14:58+00:00"}
```

SHA-256 `0b6c25ca98dee0b5ba9c981ef55a74ab5183cfcf13780d9116e708320bb1096e`

```json
{"authority": "owner instruction 2026-11-27a section 3", "before": "spent 221.5 of 270 min; remaining 48.5 min; entries 323", "budget_id": "mounted-alpha2-melee-pose-20261124", "from_minutes": 270, "kind": "budget_adjustment", "mechanism": "WorkflowBudget.ps1 Update-KmcWorkflowBudgetRecord (locked), allowanceAdjustments entry appended", "prev_sha256": "0b6c25ca98dee0b5ba9c981ef55a74ab5183cfcf13780d9116e708320bb1096e", "result": "budget mounted-alpha2-melee-pose-20261124: spent 221.5 of 300 min; remaining 78.5 min; entries 323 (running 0, interrupted 0, unreconciled 0)", "seq": 137, "to_minutes": 300, "utc": "2026-11-27T13:14:58+00:00"}
```

SHA-256 `0e91ae108f446f18755ccf47040e18cfe644094d28a88921001e86e58d09cddc`

```json
{"authority": "owner instruction 2026-11-27a section 2 (Correct the PR-2 stop record once)", "correction": "PR-2 round 2 (seq 128) rejected carried findings R1-F2, R1-F3, R1-F4, R1-F6, R1-F7, R1-F9, R1-F10 for the second consecutive round and so invoked the supplemental mission stop (PR-2-tb-approach.md section 4.1 rule, line 110: a carried finding rejected in two consecutive rounds stops the child for an owner decision). Round 3 (seq 130-131) proceeded under the remaining numerical cap of the 26f allowance without a separate owner override of that stop. Round 3's findings, evidence and spending are retained; it is not invalidated or rerun, and it is not described as authorized by the cap alone.", "corrects": "seq 129-131 framing of round 3 as authorized by the 26f execution allowance", "kind": "correction", "pr": "PR-2", "prev_sha256": "0e91ae108f446f18755ccf47040e18cfe644094d28a88921001e86e58d09cddc", "seq": 138, "utc": "2026-11-27T13:14:58+00:00"}
```

SHA-256 `df82fdc5f36970275325edb307ebf7aa6ee58c22b692701b0634db6de219ecdf`

```json
{"authority": "owner instruction 2026-11-27a section 2 (Prospective stopping policy)", "change": "From this authorization onward the operator-maintained rule requiring an owner stop after two consecutive rejections of a carried finding is superseded for the existing remediation enrollments (PR-2, PR-4, PR-5). The controller's own no-progress stops, review caps and all blocking findings are preserved; no automatic resumption of a future controller stop. Frozen mission snapshots are not edited; the rule's earlier effect stands.", "kind": "owner_policy_change", "prev_sha256": "df82fdc5f36970275325edb307ebf7aa6ee58c22b692701b0634db6de219ecdf", "seq": 139, "utc": "2026-11-27T13:14:58+00:00"}
```

SHA-256 `6a2dbf5a9d3b59eb7a6a8291dae78638303c40ac404203c39ca0c2b12c02d02b`

```json
{"after": "ACTIVE, 3 of 5", "authority": "owner instruction 2026-11-27a section 2", "before": "BLOCKED (no progress: R1-F10, R1-F6, R1-F7, R1-F9 open for 3 consecutive reviews), 3 of 3", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "kind": "resume", "operation": "agent_review.py resume --max-rounds 5", "pr": "PR-2", "prev_sha256": "0838a29ee4472d92c51884f8a4ee0e4e48f4ae667639f8eed5b175bc14076a69", "records": "owner-continuations/pre-resume-pr2-27a-status.json, resume-pr2-27a-output.txt", "seq": 150, "utc": "2026-11-27T14:44:42+00:00"}
```

SHA-256 `675f33e25a4562f0608861d51f51a006b1218440729d52d846160f9cd20940fa`

```json
{"authority": "owner instruction 2026-11-27b", "budget": "300 -> 360", "ceilings": "51 child / 58 lifetime / 6 infrastructure; 64 combined", "execution_allowances": {"PR-1": 15, "PR-2": 5, "PR-3": 5, "PR-4": 14, "PR-5": "completed-round cap 9, execution ceiling 10", "PR-6": 2, "transport": 6}, "file": "owner-continuations/owner-continuation-2026-11-27b-continuation.md", "file_sha256": "d98eab757e164fe411777b8f2061932ecea5d45450d4bdfaadbef63d06492a34", "kind": "owner_instruction", "pr4": "supported resume of the 11/11 cap stop to 14, then a separate resume --amend-mission replacing the file-command repair protocol with a confirmed in-game action", "prev_sha256": "38b301b052e4ca39f4e2a5a7d49c572e87f517257068eb5d584aa9c677768160", "seq": 152, "transport": "bounded completion of the Link failure family, complete unit gate, reviews 5 (and 6)", "utc": "2026-11-27T15:07:42+00:00"}
```

SHA-256 `21400c4fbb6084167dc0dc747e52bc76471d1f3fe59e6846f272012d8e6f90da`

```json
{"authority": "owner instruction 2026-11-27b section 2", "before": "spent 264.6 of 300; remaining 35.4; entries 349", "budget_id": "mounted-alpha2-melee-pose-20261124", "from_minutes": 300, "kind": "budget_adjustment", "mechanism": "WorkflowBudget.ps1 Update-KmcWorkflowBudgetRecord (locked), allowanceAdjustments entry appended", "note": "the adjustment authorizingText reads I authorize increasing the existing shared validation allowance from 300 to 360 minutes (a paraphrase); the verbatim owner text is: Increase the existing shared validation allowance from 300 to 360 minutes using the locked allowance-adjustment mechanism and this authorization (the record cites the instruction file and its sha256)", "prev_sha256": "21400c4fbb6084167dc0dc747e52bc76471d1f3fe59e6846f272012d8e6f90da", "result": "spent 264.6 of 360 min; remaining 95.4 min; entries 349 (running 0, interrupted 0, unreconciled 0)", "seq": 153, "to_minutes": 360, "utc": "2026-11-27T15:07:42+00:00"}
```

SHA-256 `8f0a12e31176bc70e4f0a9d03755a89609eb22143cf67bda5cf20aedb5125844`

```json
{"authority": "owner instruction 2026-11-27b section 3", "correction": "The 27a report said a PR-2 round-4 submission leaving any of R1-F6, R1-F7, R1-F9, R1-F10 open would be stopped again by the controller. That was wrong: seq 150 is a supported resume from a no-progress stop (ACTIVE, 3 of 5), and the pinned controller _resume_updates resets every finding rounds_open to 0 after a no-progress resume (owner reviewed the disagreement; counting restarts). Findings, history and spent reviews are not erased. Pinned state read 2026-11-27: status ACTIVE, rounds_completed final 3, limits max_review_rounds_per_checkpoint 5, rounds_open 0 for R1-F6, R1-F7, R1-F9, R1-F10, R2-F3 and R3-F1 (all still open). No discrepancy with the documented transition.", "corrects": "decomposition/FINAL-HANDOFF-2026-11-27a.md, PR-2 section and decision 3 (and the matching 27a summary)", "kind": "correction", "prev_sha256": "8f0a12e31176bc70e4f0a9d03755a89609eb22143cf67bda5cf20aedb5125844", "seq": 154, "utc": "2026-11-27T15:07:42+00:00"}
```

SHA-256 `81b505561a4a3eb5d7d21c9d70af8a83e9239726822526638f59bd837ebd3ef5`

```json
{"authority": "owner instructions 2026-11-27a section 6 and 2026-11-27b section 3", "budget": "spent 265.84 of 360 min; remaining 94.17 min", "candidate": "the records commit that regenerates docs/missions/mmr-split/PR-2-ledger-excerpt.md with this entry (source commit 49e8cef0)", "checks": "components 1545/0, lifecycle contract 99/0, approach native contract 17/0", "child_usage": "PR-2 3 of 5 before; 4 of 5 after", "counterexamples": "R1-F10 production pairing both arrangements and adoption after the horse acted; R1-F6 1/60 s and 0.1 s ticks inside/beyond; R1-F7 standalone read and handler-less dispatch then a same-target request; R1-F9 live wrapper weapon/reach changed (moving and in-range); R2-F3 101.25-degree arrival with a 25 mm opening and a closed control", "executions": "product child 40 -> 41 of 51; lifetime 47 -> 48 of 58; infrastructure 4 of 6; combined 51 -> 52 of 64", "kind": "pre_review_check", "pr": "PR-2", "prev_sha256": "81b505561a4a3eb5d7d21c9d70af8a83e9239726822526638f59bd837ebd3ef5", "production_path": "attack-path harness on spliced production members (322/0); simulated engine boundary: facade TurnController/agent/pathing", "round": 4, "seq": 155, "utc": "2026-11-27T15:24:43+00:00"}
```

SHA-256 `d0db221a16fed8055a09d0d9183fa64e0feaabdeaf383876c283bcb6264c577c`

```json
{"candidate": "8f64faf52e69c6ac55c03a750f22a894137083c9", "controller_status": "ACTIVE (4 of 5)", "decision": "changes_required", "executions": "PR-2 4 of 5; product child 41 of 51; lifetime 48 of 58; infrastructure 5 of 6; combined 53 of 64", "kind": "review_result", "new_blocking": ["R4-F1", "R4-F2", "R4-F3"], "pr": "PR-2", "prev_sha256": "a4c1e9d27825f14a323c3131f54256713815c8fb800949654ed7d6a438db6ec3", "rejected": ["R1-F6", "R1-F7", "R1-F10"], "round": 4, "seq": 160, "utc": "2026-11-27T15:42:31+00:00", "verified": ["R1-F9", "R2-F3", "R3-F1"]}
```

SHA-256 `c1a82cfa2782bff9a179739104da629e6f18b499b459e3f259855ddd5909c604`

```json
{"authority": "owner instructions 2026-11-27a section 6 and 2026-11-27b section 3 (the last allowed PR-2 execution)", "budget": "spent 287.6 of 360 min", "candidate": "the records commit that regenerates docs/missions/mmr-split/PR-2-ledger-excerpt.md with this entry", "checks": "harness 325/0, components 1545/0, lifecycle contract 99/0, approach native contract 19/0", "child_usage": "PR-2 4 of 5 before; 5 of 5 after", "counterexamples": "R1-F6 restricted single move at 1/60 s and 0.1 s incl. the 0.12 m opening and an unaffordable new target with a prior order; R4-F1 cancel before the first tick then an affordable ground move; R1-F7 throwing dispatch (transpiler executed under installed Harmony 1.2); R4-F2 unscoped read and scoped direct input; R4-F3 heading-independent farther flank; R1-F10 both roster orders through production SuppressPairedCandidate", "executions": "product child 41 -> 42 of 51; lifetime 48 -> 49 of 58; infrastructure 5 of 6; combined 53 -> 54 of 64", "kind": "pre_review_check", "pr": "PR-2", "prev_sha256": "c1a82cfa2782bff9a179739104da629e6f18b499b459e3f259855ddd5909c604", "round": 5, "seq": 161, "utc": "2026-11-27T15:50:39+00:00"}
```

SHA-256 `c4790df7597eeb27fb35fa5481793741cc4ed3c8d7f58427a4aa13ed4fc9ee1f`

```json
{"candidate": "e1a24af85890f10ae4e738e09de7ad333c62db31", "controller_status": "BLOCKED: review-round cap reached for final (5/5)", "decision": "changes_required", "disposition": "cap stop preserved (allowance 5 exhausted; no further resume authorized)", "executions": "PR-2 5 of 5; product child 42 of 51; lifetime 49 of 58; infrastructure 6 of 6; combined 55 of 64", "kind": "child_stop", "open_blocking": ["R1-F6", "R5-F1", "R5-F2", "R5-F3"], "pr": "PR-2", "prev_sha256": "dcea2a73404a06c285c6d4c5ed4d60fa9642f897a6f6c37ec9bd651d36ac6698", "round": 5, "seq": 164, "utc": "2026-11-27T16:07:51+00:00", "verified_this_round": ["R1-F10", "R1-F7", "R4-F1", "R4-F2", "R4-F3"]}
```

SHA-256 `747ead57126b56f43a494a33edf69b33539cde4269d60ddfba5384a41a213dac`

```json
{"authority": "owner instruction 2026-11-27c (new authority beyond 27b)", "budget": "360 -> 390", "ceilings": "55 child / 62 lifetime (incl. PR #64 seven) / 8 infrastructure; 70 combined", "execution_allowances": {"PR-1": 15, "PR-2": 7, "PR-3": 5, "PR-4": 16, "PR-5": "completed-round cap 9, execution ceiling 10", "PR-6": 2, "transport": 8}, "file": "owner-continuations/owner-continuation-2026-11-27c-continuation.md", "file_sha256": "4f0719e8d3c8f37a229d11a5842c9568afbf483bf80fe1cc93494b9da6d40348", "kind": "owner_instruction", "prev_sha256": "51cd5492cddfec905c2fd89e9585e548073b3b4a216bcbdd2d729b29b32ef174", "resumes_authorized": ["PR-4 no-progress stop 14/14 -> cap 16", "PR-2 cap stop 5/5 -> cap 7"], "seq": 173, "tracked_record": "docs/missions/mmr-split/owner-authorization-2026-11-27c.md on the PR-2 and PR-4 branches", "utc": "2026-11-27T17:47:25+00:00"}
```

SHA-256 `9271b94f526c92eb26ba1aad032df758b5532517efade3aebb230bca63eefd6f`

```json
{"after": "ACTIVE, 5 of 7; open findings unchanged; rounds_open still 2,1,1,1 (a cap-only resume does NOT reset the consecutive-open streak: a round-6 candidate leaving R1-F6 open would reach 3 and be stopped for no progress)", "authority": "owner instruction 2026-11-27c section 2", "before": "BLOCKED review-round cap 5 of 5, open R1-F6 R5-F1 R5-F2 R5-F3 with rounds_open 2,1,1,1; no lock, no developer, no pending publications", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "kind": "resume", "operation": "agent_review.py resume --max-rounds 7 --reason ... (a first invocation without --reason was refused by argparse before any state change: resume-pr2-27c-argparse-refused.txt)", "pr": "PR-2", "prev_sha256": "021917c45a93dd2e366fa58e6c2b398f990dfa7fbe6b54b573f52383ca7c15e4", "records": "owner-continuations/pre-resume-pr2-27c-status.json, resume-pr2-27c-output.txt, post-resume-pr2-27c-status.json", "seq": 175, "utc": "2026-11-27T17:48:31+00:00"}
```

SHA-256 `56e31907813dfbde8458dedb04c4976336dc331ccccea6c91bbde6f8873a5680`

```json
{"authority": "owner instruction 2026-11-27d (follows 27c)", "budget": "390 -> 450", "file": "owner-continuations/owner-continuation-2026-11-27d-continuation.md", "file_sha256": "eac6a0b8efe28d477e86f0f8fe639a726735b1ac7399aee097a52515274903ac", "frozen": "PR-1 aa15e1f2/f7edd298, PR-3 8bfe701d/54311f1d, PR-4 d615d1d5/78c9bae4, PR-5 1253836a/dc5ef19d, transport 55ce73c", "kind": "owner_instruction", "prev_sha256": "9bbb9a0abcffabdf8d4a1a2048aa01639e0da8dcde9cc06dacbe2ed6c0015f28", "review_allocations": "unchanged: PR-2 cap 7 (5 spent), PR-6 cap 2; ceilings 55 child / 62 lifetime / 8 infrastructure / 70 combined", "seq": 196, "tracked_record": "docs/missions/mmr-split/owner-authorization-2026-11-27d.md on the PR-2 branch", "utc": "2026-11-27T20:26:55+00:00"}
```

SHA-256 `2de3bf4c38736abdb1cb847997f2aeb5f384ef8523be4515aafc336a81325691`

```json
{"after": "spent 368.14 of 450; remaining 81.85; entries 439", "authority": "owner instruction 2026-11-27d section 2", "before": "spent 368.14 of 390; remaining 21.85; entries 439", "budget_id": "mounted-alpha2-melee-pose-20261124", "from_minutes": 390, "kind": "budget_adjustment", "mechanism": "WorkflowBudget.ps1 Update-KmcWorkflowBudgetRecord (locked)", "prev_sha256": "bc3ebcea391b2909b9ebd541c307e7b9ec5a101f2b7be6e9b30b67d433424b16", "seq": 198, "to_minutes": 450, "utc": "2026-11-27T20:27:10+00:00"}
```

SHA-256 `02efe26d0261a8c972b0bc376281a348394b1ab0b804b8778fbba624403bc3e9`

```json
{"authority": "owner instruction 2026-11-27d sections 3-4 (cap 7; 5 spent)", "budget": "spent ~373.1 of 450 min", "candidate": "the records commit adding owner-authorization-2026-11-27d.md and the regenerated PR-2 excerpt (source commits b748099d, 2ab72b8d, d8be2f26)", "checks": "attack-path harness 343/0, components 1545/0, approach native contract 26/0, lifecycle contract 99/0, presentation 239/0, Validate-Source 153/0 (built DLL sha256 01ec974f..., MVID afa472f2...)", "executions": "product child 49 -> 50 of 55; lifetime 56 -> 57 of 62; combined 64 -> 65 of 70", "implementation": "a delegated in-session developer agent implemented the corrections under this session; R1-F6: provisional replacement request with its own carrier, decided at that carrier first TickDelegated from the actual DeltaTime (installed scheduler order TimeController < DefaultPointerController < UnitMoveController < UnitActionController verified from IL); commit retires the previous order once through the normal path; refusal zeroes the tick before any debit and preserves the previous order, carrier and spending; TwoActions workaround removed", "kind": "pre_review_check", "open_counters_before": "R1-F6 2, R5-F1 1, R5-F2 1, R5-F3 1 (all four claimed fixed)", "pr": "PR-2", "prev_sha256": "d52875b053bd08a2a7c50da356381ac52e6fa971c5669fbc926217ecb9a37f5c", "round": 6, "seq": 200, "utc": "2026-11-27T21:10:33+00:00"}
```

SHA-256 `9e2070b2a47fc48dffc523f9e298c7f8c4cada0527bdc01f5587d6484f452636`

```json
{"candidate": "41a785095fedfc7490f85540fa7e182b5c461342", "consequence": "PR-6 cannot start: PR-2 is not accepted", "controller_status": "BLOCKED: no progress: R1-F6 open for 3 consecutive reviews (6 of 7 rounds)", "decision": "changes_required", "disposition": "genuine new controller stop preserved (owner instruction 2026-11-27d section 7); no resume authority for a no-progress stop; counters untouched", "executions": "PR-2 6 of 7; product child 50 of 55; lifetime 57 of 62; infrastructure 8 of 8; combined 65 of 70", "kind": "child_stop", "new_blocking": ["R6-F1 P1 manual target and Hold changed before commit", "R6-F2 P1 first-tick travel measured from the saved path origin", "R6-F3 P1 commit omits live rider entitlement and loses click-time target state", "R6-F4 P2 carrier revalidation treats the route-search ceiling as executable", "R6-F5 P2 continuing the earlier target leaves the newer proposal active", "R6-F6 P2 committed attack never owns its provisional carrier", "R6-F7 P2 failed installation/commit can leave the first-tick gate active"], "pr": "PR-2", "prev_sha256": "9e2070b2a47fc48dffc523f9e298c7f8c4cada0527bdc01f5587d6484f452636", "rejected": ["R1-F6 (P1: the paired scheduler cannot drive the provisional carrier to its first tick; NativeActorEligibleForCommand omits it; a fresh Preparing turn has no rider command; the harness set Acting and called TickDelegated directly)", "R5-F3 (generation read from a start counter; prior acceptance supplied in an unverified turn state)"], "result": "state rounds/r06/result-1.json sha256 40c1ff72e599ca326418c102ef24f43c2e82b6b6e3cad36a837c128fd2074149 (unedited)", "round": 6, "seq": 201, "utc": "2026-11-27T21:26:04+00:00", "verified": ["R5-F1", "R5-F2"]}
```

SHA-256 `fbf0de36a2e7b8038f0153933ec190a297705e1f05fee5ce1e307dcabeadefaa`

```json
{"authority": "owner instruction 2026-11-27e (follows FINAL-HANDOFF-2026-11-27d)", "budget": "450 unchanged (no new allowance)", "ceilings": "57 child / 64 lifetime / 8 infrastructure / 72 combined", "deliverable": "complete five-child integrated private alpha; a four-child alpha does not satisfy it", "file": "owner-continuations/owner-continuation-2026-11-27e-continuation.md", "file_sha256": "766dc61caa5aadd023f940459cf3cd58ff1fa9804f3f5d1512f9125e5290a84c", "kind": "owner_instruction", "pr2": "lift the round-6 no-progress stop (R1-F6) on kmc-codex-mmr-tb-approach-20261126213805-50cc; total cap 9", "prev_sha256": "6c0a0bda9715116bc7635917d68bdf28d03efc9e3089f26dde28ced128a05e7e", "seq": 203, "utc": "2026-11-27T21:39:48+00:00"}
```

SHA-256 `bffc226afbb5defa86a33aee56b1937226e2e586a877510133c2ddb789d0bc4e`

```json
{"after": "ACTIVE, develop, 6 of 9; findings preserved; the controller reset rounds_open to 0 (its documented no-progress-resume bookkeeping)", "authority": "owner instruction 2026-11-27e section 2", "before": "BLOCKED no progress (R1-F6 open 3 consecutive reviews), 6 of 7, open R1-F6 R5-F3 R6-F1..R6-F7", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "kind": "resume", "operation": "agent_review.py resume --max-rounds 9 --reason ... (foreground)", "pr": "PR-2", "prev_sha256": "bffc226afbb5defa86a33aee56b1937226e2e586a877510133c2ddb789d0bc4e", "records": "owner-continuations/pre-resume-pr2-27e-status.json, resume-pr2-27e-output.txt, post-resume-pr2-27e-status.json", "seq": 204, "utc": "2026-11-27T21:40:02+00:00"}
```

SHA-256 `9a8322faeffbe68a0dc6a8c91bf76033966eb8b4eeced1fc5303accd393c90e2`

```json
{"authority": "owner instruction 2026-11-27e sections 3-4 (cap 9)", "budget": "spent ~377.5 of 450 min", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source commit 8cec6a37, rider-side provisional order)", "checks": "attack-path harness 375/0, approach native contract 31/0, components 1545/0, lifecycle 99/0, presentation 239/0, Validate-Source 153/0", "executions": "product child 50 -> 51 of 57; lifetime 57 -> 58 of 64; combined 65 -> 66 of 72", "implementation": "delegated in-session developer agents; lead bounded inspection by this session of BeginProvisionalOrder, BindFirstTickCarrier, DecideFirstTickProposal, CommitProvisionalOrder (installation refusal before install, decision rechecks turn/addressability/exact command and carrier possession/newer work/target under click facts/rider entitlement/plan, live carrier path, success read from the accepted generation)", "kind": "pre_review_check", "open_counters_before": "all 0 after the no-progress resume", "pr": "PR-2", "prev_sha256": "9a8322faeffbe68a0dc6a8c91bf76033966eb8b4eeced1fc5303accd393c90e2", "round": 7, "seq": 205, "utc": "2026-11-27T22:24:08+00:00"}
```

SHA-256 `4473dc60e0d92d4a0978e49427da73fc71c1e6813ec66f6b5183125b99488727`

```json
{"candidate": "ee0c104e2403660e39757398bd2bd2edb2b4e752", "controller_status": "ACTIVE 7 of 9", "decision": "changes_required", "executions": "product child 51 of 57; lifetime 58 of 64; combined 66 of 72", "kind": "review_result", "new_blocking": ["R7-F1 movement-mode change around carrier installation bypasses the decision", "R7-F2 live wrapper plan checked after the provisional commit", "R7-F3 pending attack misses newer competing commands", "R7-F4 commit omits the mount live movement eligibility", "R7-F5 provisional installation cancels pending door recovery"], "pr": "PR-2", "prev_sha256": "4473dc60e0d92d4a0978e49427da73fc71c1e6813ec66f6b5183125b99488727", "rejected": ["R5-F3", "R6-F1", "R6-F2", "R6-F7"], "result": "state rounds/r07/result-1.json sha256 163db0cfbaef799ddfb306cc7205c0549cc699dab80aa6a7ea5106e9029e28b5 (unedited)", "round": 7, "seq": 206, "utc": "2026-11-27T22:45:29+00:00", "verified": ["R1-F6", "R6-F3", "R6-F4", "R6-F5", "R6-F6"]}
```

SHA-256 `1a077941351e393780cffdb88e14142e51f1e67bccfce79b181910a6e60a6123`

```json
{"authority": "owner instruction 2026-11-27e (cap 9)", "budget": "spent ~380 of 450 min", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source commit 42f363ba)", "checks": "harness 391/0, approach native contract 33/0, components 1545/0, lifecycle 99/0, presentation 239/0, Validate-Source 153/0", "executions": "product child 51 -> 52 of 57; lifetime 58 -> 59 of 64; combined 66 -> 67 of 72", "kind": "pre_review_check", "lead_inspection": "MountedAgentSteering (agent.Path, m_NextPointIndex 0x04001193, m_NextWaypoint 0x04001196 with token and type checks) and EvaluateFirstTickDecision (mode read from PairedMountGrantedMetres at the debit; restricted mode judged on the agent cursor segment with path identity; ordinary mode requires the remaining route within the current grant; other modes refuse; live wrapper plan before commit)", "pr": "PR-2", "prev_sha256": "1a077941351e393780cffdb88e14142e51f1e67bccfce79b181910a6e60a6123", "round": 8, "seq": 207, "utc": "2026-11-27T23:01:26+00:00"}
```

SHA-256 `5df232c6e1454c29d40a8f956a2e45bb0ed85b5e363574ab14c610eb7d045bec`

```json
{"candidate": "ed2aa893092a8b158f97cccd2f64c2d9f99593d3", "controller_status": "ACTIVE 8 of 9 (one review left)", "decision": "changes_required", "executions": "product child 52 of 57; lifetime 59 of 64; combined 67 of 72", "kind": "review_result", "new_blocking": ["R8-F1 ordinary first-debit check accepts stale carrier geometry", "R8-F2 ordinary carrier arbitration misses competing rider work and rejects compatible mount work", "R8-F3 carrier issued after refusal loses Hold and retained-order protection", "R8-F4 cleanup can interrupt an ordinary strike after a legal carrier release", "R8-F5 gate and debit can read different movement modes", "R8-F6 restricted stop equates nominal allowance with physical displacement"], "optional": ["R8-F7 boundary note mentions two stopping mechanisms"], "pr": "PR-2", "prev_sha256": "5df232c6e1454c29d40a8f956a2e45bb0ed85b5e363574ab14c610eb7d045bec", "rejected": ["R5-F3 (retarget inserted before the frame drive)", "R6-F7 (failed replacement still retires the previous order)"], "result": "state rounds/r08/result-1.json sha256 9d5d4a94072ecf91d4715dcc3cfa7c74d507f3f2456de0ba5b58917c7fc40b7e (unedited)", "round": 8, "seq": 208, "utc": "2026-11-27T23:24:59+00:00", "verified": ["R6-F1", "R6-F2", "R7-F1", "R7-F2", "R7-F3", "R7-F4", "R7-F5"]}
```

SHA-256 `1ba134a783f7b4ede1d007c2790339e767a3b17fbf76619065968c74c6e7b5d8`

```json
{"authority": "owner instruction 2026-11-27e (cap 9; the last authorized PR-2 review)", "budget": "spent ~383.3 of 450 min", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source commit 0af84237)", "checks": "harness 409/0, approach native contract 39/0 (installed mover facts asserted), components 1545/0, lifecycle 99/0, presentation 239/0, Validate-Source 153/0", "executions": "product child 52 -> 53 of 57; lifetime 59 -> 60 of 64; combined 67 -> 68 of 72", "kind": "pre_review_check", "lead_inspection": "three-phase CommitAcceptedProvisional (staging of fallible reads and native effect, KMC-only transfer with MountedStateSnapshot restore, contained deferred effects with retry); MountedStateSnapshot owners are KMC objects (intent, retained ledger, automatic-run ledger, two manual-target ownership records) whose fields are values, references or backing fields plus one list restored by contents; no engine state captured", "pr": "PR-2", "prev_sha256": "1ba134a783f7b4ede1d007c2790339e767a3b17fbf76619065968c74c6e7b5d8", "round": 9, "seq": 209, "utc": "2026-11-27T23:47:15+00:00"}
```

SHA-256 `9814f426821580b9fc96b0e621b4c4183508b522c624d36a9d07bd15f3248748`

```json
{"candidate": "f2870983cfb909e2b59da58e38e859b948b5786a", "consequence": "PR-6 not enrolled; integrated alpha not produced", "controller_status": "BLOCKED: no progress: R6-F7 open for 3 consecutive reviews; review cap 9 of 9 reached", "decision": "changes_required", "disposition": "genuine new controller stop preserved (owner instruction 2026-11-27e: the instruction lifted only the round-six stop); no resume; counters untouched", "executions": "PR-2 9 of 9; product child 53 of 57; lifetime 60 of 64; infrastructure 8 of 8; combined 68 of 72", "kind": "child_stop", "new_blocking": ["R9-F1 deferred target write can overwrite newer player input after commit", "R9-F2 ordinary stationary strike bypasses the rider remaining-Standard check", "R9-F3 speed override can enlarge the five-foot-step grant", "R9-F4 click admission and first debit price the same route at different speeds", "R9-F5 speed-getter failure escapes before the proposal can refuse"], "pr": "PR-2", "prev_sha256": "9814f426821580b9fc96b0e621b4c4183508b522c624d36a9d07bd15f3248748", "rejected": ["R6-F7 (partial native cleanup can be abandoned after Interrupt stamps the result; the rollback fault fires before any retirement mutation)", "R8-F1 (ordinary revalidation omits RouteInsideDiscAdmits on incoming segments)", "R8-F6 (fixed one-degree cutoff instead of the installed deltaTime x m_AngularSpeed steering rule)"], "result": "state rounds/r09/result-1.json sha256 e6673cecf1759d7e541d72f299611f9f83c23cca3ebae37d177237e9a13f15c4 (unedited)", "round": 9, "seq": 210, "utc": "2026-11-28T00:05:13+00:00", "verified": ["R5-F3", "R8-F2", "R8-F3", "R8-F4", "R8-F5", "R8-F7"]}
```

SHA-256 `7e461f6214e7ce33e006f401533bc14c462c44b46603663870982ab7f286f153`

```json
{"authority": "owner instruction 2026-11-27f (follows FINAL-HANDOFF-2026-11-27e)", "budget": "450 unchanged", "ceilings": "60 child / 67 lifetime / 8 infrastructure / 75 combined", "file": "owner-continuations/owner-continuation-2026-11-27f-continuation.md", "file_sha256": "0806a75b3cb932b8757b5be2893accfdaf459daa2a06d1608c918e789937e8b1", "kind": "owner_instruction", "pr2": "lift the round-9 no-progress and cap stop on kmc-codex-mmr-tb-approach-20261126213805-50cc; total cap 12", "prev_sha256": "8c449eb8d1169be985c2911bcd0af6bbc33ac8c419db42513f781dcede465887", "seq": 212, "utc": "2026-11-28T00:18:33+00:00"}
```

SHA-256 `5a96708e957e426d87f71a402693ad8cb20e5bc9aa45a56cb95834420a9c236a`

```json
{"after": "ACTIVE, develop, 9 of 12; findings preserved (R6-F7 R8-F1 R8-F6 R9-F1..R9-F5); the controller reset rounds_open to 0 (documented no-progress-resume bookkeeping)", "authority": "owner instruction 2026-11-27f section 2", "before": "BLOCKED no progress (R6-F7 open 3 consecutive reviews) and cap 9 of 9", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "kind": "resume", "operation": "agent_review.py resume --max-rounds 12 --reason ... (foreground)", "pr": "PR-2", "prev_sha256": "5a96708e957e426d87f71a402693ad8cb20e5bc9aa45a56cb95834420a9c236a", "records": "owner-continuations/pre-resume-pr2-27f-status.json, resume-pr2-27f-output.txt, post-resume-pr2-27f-status.json", "seq": 213, "utc": "2026-11-28T00:19:03+00:00"}
```

SHA-256 `9c1ce5bf66be84ca7e4a36ca3153c53533aeb0471bca6239e6bdf5089f230801`

```json
{"authority": "owner instruction 2026-11-27f (cap 12)", "budget": "spent ~385.9 of 450 min", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source commit cf2c34b3)", "checks": "harness 429/0, approach native contract 46/0, components 1545/0, lifecycle 99/0, presentation 239/0, Validate-Source 153/0", "executions": "product child 53 -> 54 of 60; lifetime 60 -> 61 of 67; combined 68 -> 69 of 75", "kind": "pre_review_check", "lead_inspection": "cleanup obligations tracked on the request (interrupt once per command/carrier, slot removal, motion stop only without a successor); EvaluateFirstTickNative applies the installed turn-based steering rule at the returned delta separately from the harness stand-in mover; in-disc route validation on the live remaining subpath (0.2 mm BoundaryMarginMetres disclosed for review)", "pr": "PR-2", "prev_sha256": "9c1ce5bf66be84ca7e4a36ca3153c53533aeb0471bca6239e6bdf5089f230801", "round": 10, "seq": 214, "utc": "2026-11-28T00:42:08+00:00"}
```

SHA-256 `602db7f0d5c7bef1480009effe16f28e2d3e6b0d8bf32395a46295cf822accc2`

```json
{"candidate": "6c7b7052e77c60444debda00963984636e443c07", "controller_status": "ACTIVE 10 of 12", "decision": "changes_required", "executions": "product child 54 of 60; lifetime 61 of 67; combined 69 of 75", "kind": "review_result", "new_blocking": ["R10-F1 waypoint skip tested before shortening the frame", "R10-F2 ordinary admission treats maximum travel as route progress on a decisive final tick", "R10-F3 successful first debit leaves later child startup without an entitlement check", "R10-F4 retiring B before retry abandons A pending target clear"], "optional": ["R10-F5 steering diagnostic omits the last-segment angular increase"], "pr": "PR-2", "prev_sha256": "602db7f0d5c7bef1480009effe16f28e2d3e6b0d8bf32395a46295cf822accc2", "rejected": ["R6-F7 (motion cleanup depends on where interruption failed; retry ignores queue-promoted successors)", "R8-F1 (0.2 mm reduced radius skips the 49.9 mm grazing leg)", "R9-F3 (step counter uses MaxSpeed for native spending and physical travel)"], "result": "state rounds/r10/result-1.json sha256 d42c18fb48a1bd8a5fec94676da6a606fe20374cf94d10e8cff2f807c6ede61b (unedited)", "round": 10, "seq": 215, "utc": "2026-11-28T00:58:48+00:00", "verified": ["R8-F6", "R9-F1", "R9-F2", "R9-F4", "R9-F5"]}
```

SHA-256 `9c35954cd7c3bdf5d7ef699b5076c017d84f426396baa790b5326fa216a5f3df`

```json
{"authority": "owner instruction 2026-11-27f (cap 12)", "budget": "spent ~388 of 450 min", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source commit ba8f78c5, implemented by a fresh in-session developer agent after the previous one reached its context limit)", "checks": "harness 448/0, approach native contract 49/0, components 1545/0, lifecycle 99/0, presentation 239/0, Validate-Source 153/0", "executions": "product child 54 -> 55 of 60; lifetime 61 -> 62 of 67; combined 69 -> 70 of 75", "kind": "pre_review_check", "lead_inspection": "SettleCarrierCleanup/SettleCarrierMotion (one resumable cleanup path; interrupt only while the carrier holds the Move slot and is unfinished; motion stop only without a Move-slot or steering successor, including a queue-promoted Standard); request dropped only when every step settles", "pr": "PR-2", "prev_sha256": "9c35954cd7c3bdf5d7ef699b5076c017d84f426396baa790b5326fa216a5f3df", "round": 11, "seq": 216, "utc": "2026-11-28T01:31:39+00:00"}
```

SHA-256 `802c4b05e97b4a361c0e93a0840599d60ba612dd7e2450f11272df2472388a9f`

```json
{"candidate": "eec1aabf9a2372d342508d0e434bccf4567b6816", "controller_status": "ACTIVE 11 of 12 (one review left)", "decision": "changes_required", "executions": "product child 55 of 60; lifetime 62 of 67; combined 70 of 75", "kind": "review_result", "new_blocking": ["R11-F1 restored partial step replenishes physical distance", "R11-F2 turning step declared exhausted while distance remains", "R11-F3 first-debit sight follows the old segment after lateral displacement", "R11-F4 blind shortened stop hides a reachable strike at the next waypoint", "R11-F5 NearTheEnd lengthens an approved tick", "R11-F6 deferred carrier first child without entitlement check", "R11-F7 carrier cleanup has no retry owner after the first debit commits", "R11-F8 deferred target cleanup can lose its mount", "R11-F9 failed nominal-speed read acted on after commit", "R11-F10 short ordinary clicks lose compatible-work deferral"], "pr": "PR-2", "prev_sha256": "802c4b05e97b4a361c0e93a0840599d60ba612dd7e2450f11272df2472388a9f", "rejected": ["R6-F7 (path release inferred from command completion in the harness)", "R10-F2 (click-frame classification; two-tick steering case)"], "result": "state rounds/r11/result-1.json sha256 5a583ca71e84eabd9301ab36ce9ad13942fdc507e03ec77e294b58925e94bfc4 (unedited)", "round": 11, "seq": 217, "utc": "2026-11-28T01:49:27+00:00", "verified": ["R8-F1", "R9-F3", "R10-F1", "R10-F3", "R10-F4", "R10-F5"]}
```

SHA-256 `634d79b18abd1be193d69660c443aa86185f6ef66e6604b3cd4c99df37a3c822`

```json
{"authority": "owner instruction 2026-11-27f (cap 12; the last authorized PR-2 review)", "budget": "spent ~391.8 of 450 min", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source commit b795585e)", "checks": "harness 473/0, approach native contract 52/0, components 1545/0, lifecycle 99/0, presentation 239/0, Validate-Source 153/0", "executions": "product child 55 -> 56 of 60; lifetime 62 -> 63 of 67; combined 70 -> 71 of 75", "kind": "pre_review_check", "lead_inspection": "MountedMovementPersistenceRows (R11-F1): unchanged 7-field save row; MetresStepped carries max(native counter, physical travel); restore sets both ledgers from it; never a larger remainder; older rows compatible", "pr": "PR-2", "prev_sha256": "634d79b18abd1be193d69660c443aa86185f6ef66e6604b3cd4c99df37a3c822", "round": 12, "seq": 218, "utc": "2026-11-28T02:19:01+00:00"}
```

SHA-256 `72ef6b36c1216cdb97c6b4d3a81e1af9a50c0618d5b095d8a0e85ff0dbabcd34`

```json
{"candidate": "694aea89a8541ca0e1c1fd64c9395dd5caa94a53", "consequence": "PR-6 not enrolled; integrated alpha not produced", "controller_status": "BLOCKED: no progress: R10-F2, R6-F7 open for 3 consecutive reviews; review cap 12 of 12 reached", "decision": "changes_required", "disposition": "genuine new controller stop preserved (owner instruction 2026-11-27f lifted only the round-nine stop); no resume; counters untouched", "executions": "PR-2 12 of 12; product child 56 of 60; lifetime 63 of 67; infrastructure 8 of 8; combined 71 of 75", "kind": "child_stop", "new": ["R12-F1 P1 genuinely final step debit treated as ordinary route progress", "R12-F2 P2 larger ordinary grant can hide a legal shortened first tick", "R12-F3 P1 short ordinary approaches bypass the full arrival-route check", "R12-F4 P1 disable and unload can strand newly retained cleanup", "R12-F5 P2 failed speed reread removes provisional protection", "R12-F6 P2 forecast reports exhaustion with movement time left"], "pr": "PR-2", "prev_sha256": "72ef6b36c1216cdb97c6b4d3a81e1af9a50c0618d5b095d8a0e85ff0dbabcd34", "rejected": ["R10-F2 (first debit commits on an assumed duration for later frames)", "R11-F1 (saved step collapses two commitments into one value)", "R11-F3 (displacement threshold can hide a live arrival chord)", "R11-F8 (assignment observation can end before a detached mount clear settles)", "R6-F7 (fixture installs the successor path after testing cleanup)"], "result": "state rounds/r12/result-1.json sha256 7101d5b12a8ee2ab285177ccfe3df50d1194630bb5599e8d1b5f47faf7fa2468 (unedited)", "round": 12, "seq": 219, "utc": "2026-11-28T02:36:00+00:00", "verified": ["R11-F2", "R11-F4", "R11-F5", "R11-F6", "R11-F7", "R11-F9", "R11-F10"]}
```

SHA-256 `5b1e27e21dd14ab615b499f9724d5d7111119769655cf4af587372d5b76dda62`

```json
{"authority": "owner instruction 2026-11-27g (follows FINAL-HANDOFF-2026-11-27f)", "budget": "450 unchanged", "ceilings": "63 child / 70 lifetime / 8 infrastructure / 78 combined", "file": "owner-continuations/owner-continuation-2026-11-27g-continuation.md", "file_sha256": "fdb32097971a23122bb7f0591bba76756c04cde27fc72a20fb4936ee46043f84", "kind": "owner_instruction", "persistence": "versioned compatible extension authorized (section 6)", "pr2": "lift the round-12 no-progress and cap stop on kmc-codex-mmr-tb-approach-20261126213805-50cc (candidate 694aea89); total cap 15; narrow mission amendment: ordinary movement follows verified native semantics (section 3)", "prev_sha256": "604bcdd0c94659429f02c5926eee0f1026ef143c1914d1db85409d31deaf18f9", "seq": 222, "utc": "2026-11-28T03:10:55+00:00"}
```

SHA-256 `1ca4be7248f85e9ba90ea9b9baedf477901a5cbe524c94e1a008902a06244db1`

```json
{"after": "ACTIVE, develop, 12 of 15; findings preserved; documented no-progress-resume bookkeeping", "authority": "owner instruction 2026-11-27g section 2", "before": "BLOCKED no progress (R10-F2, R6-F7 open 3 consecutive reviews) and cap 12 of 12 on 694aea89", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "kind": "resume", "operation": "agent_review.py resume --max-rounds 15 --reason ... (foreground)", "pr": "PR-2", "prev_sha256": "1ca4be7248f85e9ba90ea9b9baedf477901a5cbe524c94e1a008902a06244db1", "records": "owner-continuations/pre-resume-pr2-27g-status.json, resume-pr2-27g-output.txt", "seq": 223, "utc": "2026-11-28T03:11:53+00:00"}
```

SHA-256 `5f3902d76d50a433607446b38d2f5ca479f751e6b31e19064e1bd6be91d35352`

```json
{"authority": "owner instruction 2026-11-27g section 3", "displayed": "status --instructions --part 1 and --part 2 read in-session", "kind": "mission_amendment", "operation": "agent_review.py resume --amend-mission owner-continuation-2026-11-27g-continuation.md (separate from the cap resume; foreground; no guidance route)", "pr": "PR-2", "prev_sha256": "5f3902d76d50a433607446b38d2f5ca479f751e6b31e19064e1bd6be91d35352", "records": "owner-continuations/amend-pr2-27g-output.txt", "report_citation": "prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825", "result": "OWNER AMENDMENT revision 1, sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825 (message sha256 fdb32097...)", "seq": 224, "utc": "2026-11-28T03:11:53+00:00"}
```

SHA-256 `6bc26a8e3213bafca180d969af2a75324238e7a5df6244005ab5964976d66660`

```json
{"authority": "owner instruction 2026-11-27g (cap 15; OWNER AMENDMENT revision 1)", "budget": "spent ~395.1 of 450 min", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source commit 044841ba, by a fresh in-session developer agent)", "checks": "harness 487/0, approach native contract 58/0, lifecycle 100/0, presentation 239/0, persistence 103/0 and 56/0, components 1545/0, Validate-Source 153/0", "executions": "product child 56 -> 57 of 63; lifetime 63 -> 64 of 70; combined 71 -> 72 of 78", "kind": "pre_review_check", "lead_inspection": "boundary-note section 11.1 native baseline (IL of Assembly-CSharp sha256 3B6450FF..., MVID 07fa1e4d...); HandleModDisable drains outstanding cleanup and refuses before any unpatching, drains again after its own cleanup", "pr": "PR-2", "prev_sha256": "6bc26a8e3213bafca180d969af2a75324238e7a5df6244005ab5964976d66660", "report_citation": "prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825", "round": 13, "seq": 225, "utc": "2026-11-28T03:50:55+00:00"}
```

SHA-256 `e6d2b19c672a434445c98394a7f6a0b3580f7263ab8e8f6c855688b620eabfb7`

```json
{"candidate": "0d53c323397c134c867321f9ce2e29f8c679a90c", "controller_status": "ACTIVE 13 of 15", "decision": "changes_required", "executions": "product child 57 of 63; lifetime 64 of 70; combined 72 of 78", "kind": "review_result", "new_blocking": ["R13-F1 missing schema-4 travel row can enlarge the restored step", "R13-F2 current archive diagnostics still require schema 3", "R13-F3 ordinary turn-based order can issue another carrier after losing its route", "R13-F4 native exhaustion trace stops before the waiting/termination state", "R13-F5 NearTheEnd bypasses both step limits after the first debit"], "pr": "PR-2", "prev_sha256": "e6d2b19c672a434445c98394a7f6a0b3580f7263ab8e8f6c855688b620eabfb7", "rebuttals_accepted": ["R10-F2 (amendment sections 3-4)", "R12-F6 (amendment section 4)"], "rejected": ["R11-F1", "R11-F3", "R11-F8", "R12-F1", "R12-F3", "R12-F4", "R12-F2 (rebuttal rejected: shortened current-tick alternatives retained by the amendment)"], "result": "state rounds/r13/result-1.json sha256 b672826fd053db75bc78db43ee3519b99d653cebc5107592afda518f3d360030 (unedited)", "round": 13, "seq": 226, "utc": "2026-11-28T04:13:53+00:00", "verified": ["R12-F5", "R6-F7"]}
```

SHA-256 `9a6f11ee7d92d87f786b90b08a50fca2c29a03784ff36b80f770498eae55cf16`

```json
{"authority": "owner instruction 2026-11-27g (cap 15; OWNER AMENDMENT revision 1)", "budget": "spent ~399 of 450 min", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source commits 8f753d80 partial + 77fba930 completion, two fresh in-session developer agents)", "checks": "harness 498/0, approach native contract 66/0, lifecycle 103/0, components 1545/0, persistence 56 and 106/0, Validate-Source 153/0", "executions": "product child 57 -> 58 of 63; lifetime 64 -> 65 of 70; combined 72 -> 73 of 78", "kind": "pre_review_check", "lead_inspection": "route-loss disposition in MountedPairAttackCommand (accepted route-bound turn-based order ends with native force-finish, no Repath); CompositionRoot SetEnabled drain before readiness and UpdateCore drain while disabled, outside save/load/area/restoration fences; integration note: PR-4 extracted SetEnabled into ServiceLifecycleSequence, so composition must carry this drain into that sequence", "pr": "PR-2", "prev_sha256": "9a6f11ee7d92d87f786b90b08a50fca2c29a03784ff36b80f770498eae55cf16", "report_citation": "prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825", "round": 14, "seq": 227, "utc": "2026-11-28T04:54:19+00:00"}
```

SHA-256 `57b9409cadd6e159b1446a86d25030575fead41435732811c050dfa169c770a0`

```json
{"candidate": "d6b31befe989ce9a5909339ee8c3ab05e689edc1", "controller_status": "ACTIVE 14 of 15 (one review left)", "decision": "changes_required", "executions": "product child 58 of 63; lifetime 65 of 70; combined 73 of 78", "kind": "review_result", "new_blocking": ["R14-F1 projected samples can leave a displaced live arrival chord unchecked", "R14-F2 second speed read can remove provisional protection from a final step", "R14-F3 multi-frame step click dropped behind an older compatible Swift", "R14-F4 read fault on first application of deferred effects can lose the retry owner", "R14-F5 unload can drain pair cleanup during an owned load"], "pr": "PR-2", "prev_sha256": "57b9409cadd6e159b1446a86d25030575fead41435732811c050dfa169c770a0", "rejected": ["R11-F1", "R11-F8", "R12-F2", "R12-F4", "R13-F1", "R13-F2", "R13-F3", "R13-F5"], "result": "state rounds/r14/result-1.json sha256 3faa0af932f720f352538469bbad9429c0d0bb743eb686206f9a35f1a1eed002 (unedited)", "round": 14, "seq": 228, "utc": "2026-11-28T05:17:11+00:00", "verified": ["R11-F3", "R12-F1", "R12-F3", "R13-F4"]}
```

SHA-256 `9e99c2044cb3f860137e79cdfb7a87bd2d5be8b1297e0ae1163c89a1299804b2`

```json
{"authority": "owner instruction 2026-11-27g (cap 15, the last authorized PR-2 review; OWNER AMENDMENT revision 1)", "budget": "spent ~403.4 of 450 min", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source 0bcb235a, note fbfbe266; fresh in-session developer agent with three parallel helpers)", "checks": "harness 532/0, components 1545/0, approach native contract 72/0, lifecycle 106/0, focused selection 16 children pass, persistence 56 and 106/0, reader tests (removal 49 and 69, combat 41+103+199, migration 59) 0 failures, Validate-Source 153/0; discrimination run with R13-F5/R14-F3/R13-F3 disabled failed exactly those cases", "executions": "product child 58 -> 59 of 63; lifetime 65 -> 66 of 70; combined 73 -> 74 of 78", "kind": "pre_review_check", "lead_inspection": "MountedServiceTeardownSequence (BeginDisable drains outside save/load fences then refuses during a load; RetryWhileDisabled only while disabled and outside every fence; Unload refuses on LoadInFlight first); InterruptOwnedCommand keeps the cleanup owner via try/finally", "pr": "PR-2", "prev_sha256": "9e99c2044cb3f860137e79cdfb7a87bd2d5be8b1297e0ae1163c89a1299804b2", "report_citation": "prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825", "round": 15, "seq": 229, "utc": "2026-11-28T05:47:10+00:00"}
```

SHA-256 `f1d0eaaaee165b1ce282d7020190ae111ad51fef301530c937baf448196a81c7`

```json
{"candidate": "df13acf9daad4647cbed8ad9c7ca5d8235aa5cae", "consequence": "PR-6 not enrolled; integrated alpha not produced", "controller_status": "BLOCKED: no progress: R12-F4, R13-F2, R13-F3, R13-F5 open for 3 consecutive reviews; review cap 15 of 15 reached", "decision": "changes_required", "disposition": "genuine new controller stop preserved (owner instruction 2026-11-27g lifted only the round-12 stop); no resume; counters untouched", "executions": "PR-2 15 of 15; product child 59 of 63; lifetime 66 of 70; infrastructure 8 of 8; combined 74 of 78", "kind": "child_stop", "new": ["R15-F1 P1 the adapter shortens a final step after committing its replacement order", "R15-F2 P2 the final segment plane can cancel a lawful tick on an interior segment", "R15-F3 P1 a final ordinary tick bypasses the common arrival-path check"], "pr": "PR-2", "prev_sha256": "f1d0eaaaee165b1ce282d7020190ae111ad51fef301530c937baf448196a81c7", "rejected": ["R12-F4 (production dismount can interrupt the successor teardown claims to preserve)", "R13-F2 (current-format evidence readers reject the selected schema-4 writer)", "R13-F3 (a native-accepted order can re-path after its live carrier loses movement)", "R13-F5 (skipping intermediate waypoints can still overspend the physical step balance)"], "result": "state rounds/r15/result-1.json sha256 5a15e974cd051dc8e707ef66a460ffa3f75dc1e00f09ae4ab54722c831508f45 (unedited)", "round": 15, "seq": 230, "utc": "2026-11-28T06:10:40+00:00", "verified": ["R11-F1", "R11-F8", "R12-F2", "R13-F1", "R14-F1", "R14-F2", "R14-F3", "R14-F4", "R14-F5"]}
```

SHA-256 `36c54c2764bbe14b05f5e2635fb15969378fb49e0e944141f901b43ccacc9cd5`

```json
{"authority": "owner instruction 2026-11-28a (follows FINAL-HANDOFF-2026-11-27g)", "budget": "450 -> 480 (shared, same budget id)", "ceilings": "66 child / 73 lifetime / 8 infrastructure / 81 combined", "file": "owner-continuations/owner-continuation-2026-11-28a-continuation.md", "file_sha256": "4bf2995dc4124d63e479725d1cea77e0b0601cec4c86535bef559f39c713f442", "kind": "owner_instruction", "pr2": "supported resume of the round-15 no-progress stop (R12-F4, R13-F2, R13-F3, R13-F5) on kmc-codex-mmr-tb-approach-20261126213805-50cc (candidate df13acf9); total cap 18; OWNER AMENDMENT 1 stays authoritative, not replaced", "prev_sha256": "4bada79ea34139306cd57f5e3e36deeaa6298b2e144e5d3b37877254da6cd83d", "seq": 232, "utc": "2026-11-28T09:03:06+00:00"}
```

SHA-256 `f2663f6bdaecf2316e262465c134fea8c10aa501013fb234dce670c366a82565`

```json
{"after": "ACTIVE, develop, 15 of 18; findings preserved (7 open); amendment revision 1 selected and intact; documented no-progress-resume bookkeeping", "authority": "owner instruction 2026-11-28a section 2", "before": "BLOCKED no progress (R12-F4, R13-F2, R13-F3, R13-F5 open 3 consecutive reviews) and cap 15 of 15 on df13acf9", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "kind": "resume", "operation": "agent_review.py resume --max-rounds 18 --reason ... (foreground)", "pr": "PR-2", "prev_sha256": "f2663f6bdaecf2316e262465c134fea8c10aa501013fb234dce670c366a82565", "records": "owner-continuations/pre-resume-pr2-28a-status.json, resume-pr2-28a-output.txt, post-resume-pr2-28a-status.json", "seq": 233, "utc": "2026-11-28T09:03:43+00:00"}
```

SHA-256 `12d321113eb33624cd3dc94d278bba02ec5b4724cd8b6177b43ee3ffc669ad3f`

```json
{"after": "spent 405.08 of 480; remaining 74.92", "authority": "owner instruction 2026-11-28a section 2", "budget": "mounted-alpha2-melee-pose-20261124", "entries": 693, "from_minutes": 450, "kind": "budget_adjustment", "mechanism": "Update-KmcWorkflowBudgetRecord (locked) with allowanceAdjustments entry", "prev_sha256": "12d321113eb33624cd3dc94d278bba02ec5b4724cd8b6177b43ee3ffc669ad3f", "seq": 234, "spent_before": 405.08, "to_minutes": 480, "utc": "2026-11-28T09:03:43+00:00"}
```

SHA-256 `4d41cbc1bea5e9d6335b33a007a86a6b72bc99964b38391a6c980cb816b90327`

```json
{"authority": "owner instruction 2026-11-28a section 1", "checkpoints": {"PR-1 #65": "H aa15e1f2277364ed9dc2c2c322462fa4a9166322 A f7edd29830a8b89567b6d82a1e5db671ee4b2d2a (A^=H)", "PR-3 #68": "H 8bfe701d448325b1d50c6f4ff2619946a8174eb9 A 54311f1d0fd293028decc148c57a4b9f63e79760 (via 58d19560)", "PR-4 #66": "H d615d1d5ceb650ed13ca4cb918d2214dd6e087a8 A 78c9bae45b1fcbf18cdc36ea1db04c4046671ab7 (via 4dc4f62a)", "PR-5 #67": "H 1253836aeb8a926b17ec99e7f34bdf024cc8d188 A dc5ef19d93f4b2cd39fd700e71691bb3d7519533 (A^=H)"}, "kind": "checkpoint_verification", "pr2_work": "three local worktrees from 6410d150 (owner-authorization commit on df13acf9): pr2-r16-move (R13-F5, R15-F1..F3), pr2-r16-own (R13-F3, R12-F4), pr2-r16-schema (R13-F2); local only, merged into codex/mmr-tb-approach before one submission", "prev_sha256": "4d41cbc1bea5e9d6335b33a007a86a6b72bc99964b38391a6c980cb816b90327", "result": "all four accepted checkpoints resolve to full commits; each archive A descends from its reviewed source H through records-only archive commits (git diff H..A -- src empty) and is the head of its PR branch on origin", "seq": 235, "utc": "2026-11-28T09:09:31+00:00"}
```

SHA-256 `0ddc704e576a73c0eec69fd140a4ce2ce70668ba49d361fffbdf0c58320647db`

```json
{"authority": "owner instruction 2026-11-28a (cap 18; OWNER AMENDMENT revision 1 unchanged)", "budget": "spent 419.68 of 480 min before the gate", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source: movement 98bd8a80+a2b4ed2b, schema readers 3f8290eb+b7380a1d, ownership 66079b32+27b4d913, marker fix 83d3fa93; records 6410d150, b83f7e12, 93309a33)", "checks": "merged harness 554 PASS lines/0 FAIL (22 round-16 cases); per stream: movement harness 546/0, native contract 74/0, Validate-Source 153/0, Release build OK; ownership harness 525/0, lifecycle 108/0, components 1545/0, Validate-Source 153/0; schema child 89/0 (67 refusals), Shield readers 220/0, schema-2 resave 41/0, persistence 41/0, combat 103+199/0, schema-1 103/0, owned schema-1 56/0, repeated world 220/0; lifecycle composition probe 23/0", "executions": "product child 59 -> 60 of 66; lifetime 66 -> 67 of 73; combined 74 -> 75 of 81", "kind": "pre_review_check", "lead_inspection": "executable-tick wiring in TickDelegated before Decide and SimulateTick/StepExecutableDuration; RestoreMovementAuthority successor scoping and ownership predicate (led to the ground-order classification follow-up); counter-final step route parity requested and added", "pr": "PR-2", "preexisting": "owned schema-2 input 40/1 (same at base 6410d150); capital arrival 162/3 (frozen native evidence absent); owned two-pair reader 1429/52, all Chunk7RealtimeEvidence.ps1:108 Default-off Charge (reader, fixture and suite unchanged); six-pair suites need a missing frozen file", "prev_sha256": "0ddc704e576a73c0eec69fd140a4ce2ce70668ba49d361fffbdf0c58320647db", "records_note": "cherry-pick left conflict markers in the harness template at 66079b32 (lead tooling error, relative path resolved outside the worktree); fixed forward in 83d3fa93; stray empty file in the main checkout deleted", "seq": 236, "utc": "2026-11-28T09:46:02+00:00"}
```

SHA-256 `6cb337a2efb40c1a41a648a2621c64e0b35b22ffad45a14e787ff33b9ee1ba1c`

```json
{"budget": "spent 421.67 of 480 min", "candidate": "bb537828958c10888fb120ce5b5497c4ec5d64fe", "dll_mvid": "3435f3df-dd7d-4c6f-a23e-a3146d282173", "dll_sha256": "2a026d7d853193a02c4985c17e51ce8c7db15dba63eb33cdb258e3e50d9d86b6", "failed_attempts": "gate-focused-bb537828958c-...-20261128T094614276448Z.log and -20261128T094631169730Z.log: build step failed (Restore-UmmBuildReference: Get-FileHash not recognized; the PowerShell 7 module path inherited by Windows PowerShell 5.1); environment, not source; preserved", "kind": "gate", "pr": "PR-2", "prev_sha256": "6cb337a2efb40c1a41a648a2621c64e0b35b22ffad45a14e787ff33b9ee1ba1c", "receipt": "gate-focused-bb537828958c-d43d449b6c4-a2f4999e993-20261128T094856298403Z.log (sha256 031f80f1ccee9eaa579b355c0de0a755a117b49a3920c5b56252a64ec9faf3ae), launched with the machine-default PSModulePath", "result": "pass, 114.3 s; components 1545/0, Validate-Source 153/0, focused 17 of 17: approach contract 74/0, orders 4/0, lifecycle 108/0, attack-path harness TOTAL 539/0, presentation 239/0, current-writer readers 89/0 (67 refusals), Shield 114/0 and rollback 68/0, Archery 54/0, Ranger 183/0, replay subscriber 29/0, frozen source 23/0, UMM 0.31.1 and 0.33.0 bindings 25/0 each", "seq": 237, "utc": "2026-11-28T09:49:26+00:00"}
```

SHA-256 `596dd770d31ff2cafe22e86feaf023339ded38d036476f9272471c44178c8fe5`

```json
{"candidate": "bb537828958c10888fb120ce5b5497c4ec5d64fe", "controller_status": "ACTIVE 16 of 18", "decision": "changes_required", "executions": "PR-2 16 of 18; product child 60 of 66; lifetime 67 of 73; combined 75 of 81", "kind": "review_result", "new_blocking": ["R16-F1 P1 steering successor in the Standard slot interrupted at teardown", "R16-F2 P1 full-route cost check hides an affordable immediate strike", "R16-F3 P2 step-duration search skips a lawful interval above zero", "R16-F4 P1 metres-to-time reconstruction can change waypoint selection", "R16-F5 P2 world evidence capability advertises writer 3 for a schema-4 Manual"], "pr": "PR-2", "prev_sha256": "596dd770d31ff2cafe22e86feaf023339ded38d036476f9272471c44178c8fe5", "records": "decomposition/pr2/controller-review-r16.json, round16-review-comment.md", "rejected": ["R13-F2 rider-fall leaf, small-fixture/stock-Mammoth Manual and progression write readers still require schema 3", "R13-F3 path delivered, used and lost between rider observations"], "review": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7237746146", "seq": 238, "utc": "2026-11-28T10:13:25+00:00", "verified": ["R12-F4", "R13-F5", "R15-F1", "R15-F2", "R15-F3"]}
```

SHA-256 `57a6ecb3c3c1de7adeeb6a5970b8524b7e4ff79c4477488b43d0ddbf66f4e1cb`

```json
{"authority": "owner instruction 2026-11-28a (cap 18; OWNER AMENDMENT revision 1 unchanged)", "budget": "spent 429.89 of 480 min before the gate", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source: ownership 2e3fb906; movement b505a8df, e48956ed; schema a64c7348, 9a7aa4b4, the leaf-case commit; note 15518df8)", "checks": "merged harness TOTAL 547/0; movement harness 559 PASS lines/0, native contract 76/0, Validate-Source 153/0, Release build OK; ownership harness 542/0, lifecycle 109/0, components 1545/0; schema gate child 125/0 (89 refusals), Finalize6 readers 76/0, small fixture 78/0 (lead re-run after refactor 78/0), progression 101/0, bootstrap 151/0, Manual-derived 118/0, ordinary archive 19/0, world evidence 437/0 (lead re-run)", "executions": "product child 60 -> 61 of 66; lifetime 67 -> 68 of 73; combined 75 -> 76 of 81", "kind": "pre_review_check", "lead_inspection": "non-final branch order (route geometry, immediate strike, then destination cost); single steering read per tick passed to the decision (requested follow-up); TickDelegated ledger hook survives the merge; progression/fixture/third-Horse leaf cases requested and added", "pr": "PR-2", "prev_sha256": "57a6ecb3c3c1de7adeeb6a5970b8524b7e4ff79c4477488b43d0ddbf66f4e1cb", "seq": 239, "utc": "2026-11-28T10:30:38+00:00"}
```

SHA-256 `e67736d338e603e8d7cb3d2db058118d782fe581aa9aa66c86087436d7ef24d5`

```json
{"budget": "spent 431.57 of 480 min", "candidate": "12441f6a2d547564568a5a54580c4df1ac761d48", "dll_mvid": "4e8f7aed-9a43-4b6a-b286-6a98ad5d24e5", "dll_sha256": "f2baab610903be8f63b4a9342685c2a3c5f28a0bb823577e5d942fdcd3b163dd", "kind": "gate", "pr": "PR-2", "prev_sha256": "e67736d338e603e8d7cb3d2db058118d782fe581aa9aa66c86087436d7ef24d5", "receipt": "gate-focused-12441f6a2d54-d43d449b6c4-a2f4999e993-20261128T103227338988Z.log (sha256 95a5615850b1b425a45cf269fb9adf49ec53b4c433dd2b07e0e87d810074a53a)", "result": "pass, 102.1 s; components 1545/0, Validate-Source 153/0, focused 17 of 17: approach contract 76/0, orders 4/0, lifecycle 109/0, harness TOTAL 547/0, presentation 239/0, current-writer readers 125/0 (89 refusals), Shield 114/0 and rollback 68/0, Archery 54/0, Ranger 183/0, replay subscriber 29/0, frozen source 23/0, UMM 0.31.1/0.33.0 25/0 each", "seq": 240, "utc": "2026-11-28T10:32:44+00:00"}
```

SHA-256 `71084f5574e9a4989b902a2caf25a61315a1839e5ace1105bd909e9e242de349`

```json
{"candidate": "12441f6a2d547564568a5a54580c4df1ac761d48", "controller_status": "ACTIVE 17 of 18 (one review left)", "decision": "changes_required", "executions": "PR-2 17 of 18; product child 61 of 66; lifetime 68 of 73; combined 76 of 81", "kind": "review_result", "new_blocking": ["R17-F1 P1 issued approach reissued when its first movement tick is denied", "R17-F2 P2 first-tick search skips legal stops past an interior waypoint", "R17-F3 P2 ordinary acquisition accepts contradictory observed and archived writer versions", "R17-F4 P2 UPG-01 treats a normalized snapshot as proof of the resave writer"], "pr": "PR-2", "prev_sha256": "71084f5574e9a4989b902a2caf25a61315a1839e5ace1105bd909e9e242de349", "records": "decomposition/pr2/controller-review-r17.json, round17-review-comment.md", "rejected": ["R13-F2 normalized-graph readers (bootstrap, assisted cold, Manual seed, Manual-derived, owned pairs) and the same-candidate Finalize2 path still require 3", "R16-F1 promoted Standard successor entering reach before teardown", "R16-F3 final backoff consumes a narrow verified interval"], "review": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7238203156", "seq": 241, "utc": "2026-11-28T10:56:01+00:00", "verified": ["R13-F3", "R16-F2", "R16-F4", "R16-F5"]}
```

SHA-256 `a6045417fae569d148c11afb5f0f705a43721fa21e4281567dee78bc3ac156d9`

```json
{"authority": "owner instruction 2026-11-28a (cap 18, the last authorized PR-2 review; OWNER AMENDMENT revision 1 unchanged)", "budget": "spent 441.29 of 480 min before the gate", "budget_overrun_note": "the schema developer used about 8.7 metered minutes against about 6 asked", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source: ownership a385fc75; movement d9866721, 143d4319; schema 329d2ca2; note section 16)", "checks": "ownership harness 549/0, lifecycle 110/0, components 1545/0, Validate-Source 153/0; movement harness 565 PASS lines/0, native contract 77/0, Release build OK; schema gate child 139/0 (97 refusals), ordinary archive 23/0, Finalize2 readers (-SkipRetainedBridge) 77/0, bootstrap 151/0, Manual seed 70/0, Manual-derived 118/0, persistence save fixtures 687/0; lead re-run owned two-pair reader 1429/52 (all 52 the unchanged Chunk7RealtimeEvidence.ps1:108 Charge check, identical to round 16)", "executions": "product child 61 -> 62 of 66; lifetime 68 -> 69 of 73; combined 76 -> 77 of 81", "kind": "pre_review_check", "lead_inspection": "delivery fact cannot end an approach while a request is outstanding (WantsToMove stays true); minimum-displacement floor requested to end creeping steps (65 mm case: 2 frames); section 15.3 overstatement corrected in section 16", "pr": "PR-2", "prev_sha256": "a6045417fae569d148c11afb5f0f705a43721fa21e4281567dee78bc3ac156d9", "seq": 242, "utc": "2026-11-28T11:11:59+00:00"}
```

SHA-256 `a0abcaac5184579780eb65e2e6478583f4b0eda493f2e1d5900ec232513848b3`

```json
{"budget": "spent 443.14 of 480 min", "candidate": "1703bd5303cab7c0fa1a805e88fe93652c95b466", "dll_mvid": "fedf3331-0efd-4ba6-a819-98bddd6141a3", "dll_sha256": "7e8ace922fa5683163d6ae269858d390c0bd4fd9368f0c78d5306efdc8f8e0a0", "kind": "gate", "pr": "PR-2", "prev_sha256": "a0abcaac5184579780eb65e2e6478583f4b0eda493f2e1d5900ec232513848b3", "receipt": "gate-focused-1703bd5303ca-d43d449b6c4-a2f4999e993-20261128T111358124778Z.log (sha256 254bb899ff77e57cce365998c532189fe16fdac12d49195ca5d8a74b64af8739)", "result": "pass, 111.8 s; components 1545/0, Validate-Source 153/0, focused 19 of 19: approach contract 77/0, orders 4/0, lifecycle 110/0, harness TOTAL 552/0, presentation 239/0, current-writer readers 139/0 (97 refusals), ordinary archive 23/0, Finalize2 readers 77/0, Shield 114/0 and rollback 68/0, Archery 54/0, Ranger 183/0, replay subscriber 29/0, frozen source 23/0, UMM bindings 25/0 each", "seq": 243, "utc": "2026-11-28T11:14:16+00:00"}
```

SHA-256 `e6699c79a81183a73cb5f53c8370ccad83180383462360d88550da6dd6e72bee`

```json
{"budget": "spent 443.14 of 480 min", "candidate": "1703bd5303cab7c0fa1a805e88fe93652c95b466", "controller_status": "BLOCKED: no progress: R13-F2 open for 3 consecutive reviews; review cap 18 of 18 reached", "decision": "changes_required", "disposition": "genuine new controller stop preserved (owner instruction 2026-11-28a section 8: not a blanket waiver); no resume; counters untouched; PR-2 not finalized; PR-6 not enrolled; local PR-6 trial merge aborted", "executions": "PR-2 18 of 18; product child 62 of 66; lifetime 69 of 73; infrastructure 8 of 8; combined 77 of 81", "kind": "child_stop", "open": ["R13-F2 P1 evidence gap: bootstrap positive uses hook metadata the current producer cannot emit", "R17-F1 P1 evidence gap: a first-tick denial in the paired movement prefix bypasses the delivery observation", "R18-F1 P2 step bisection discards a legal interval above the minimum displacement", "R18-F2 P1 delivery ledger can assign a predecessor path to a new carrier", "R18-F3 P2 Finalize2 certifies schema-4 resaves from labels on opaque files", "R18-F4 P2 UPG-01 compares member and snapshot by version alone", "R18-F5 P2 same-process persistence observations can disagree on the writer version"], "pr": "PR-2", "prev_sha256": "e6699c79a81183a73cb5f53c8370ccad83180383462360d88550da6dd6e72bee", "review": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7238675042", "seq": 244, "utc": "2026-11-28T11:38:14+00:00", "verified": ["R16-F1", "R16-F3", "R17-F2", "R17-F3", "R17-F4"]}
```

SHA-256 `a3e6737fd2e846573a9eb394b3eedf2a74c4f099f32fe4ee875522897503a014`

```json
{"authority": "owner instruction 2026-11-28b (follows FINAL-HANDOFF-2026-11-28a)", "budget": "480 -> 540 (shared, same budget id)", "ceilings": "69 child / 76 lifetime / 8 infrastructure / 84 combined", "file": "owner-continuations/owner-continuation-2026-11-28b-continuation.md", "file_sha256": "6256ad14a1bc7a5ddabc374f6d2466f110a911a95a7ecc59e136bd409eddae43", "kind": "owner_instruction", "pr2": "supported resume of the round-18 no-progress stop (R13-F2) on kmc-codex-mmr-tb-approach-20261126213805-50cc (candidate 1703bd53); total cap 21; all seven findings (R13-F2, R17-F1, R18-F1..F5) stay in PR-2; OWNER AMENDMENT 1 unchanged", "prev_sha256": "e1c10d4ca45726cdf5c6f393c9da87b4be6177e1911170c10ef856375e635c37", "seq": 246, "utc": "2026-11-28T13:13:32+00:00"}
```

SHA-256 `c281320c2013bab7af0ce6acbc97d81114a6d1b9f5ae54ae4a7e4323ecea500f`

```json
{"after": "ACTIVE, develop, 18 of 21; findings preserved (7 open); amendment revision 1 unchanged; documented no-progress-resume bookkeeping", "authority": "owner instruction 2026-11-28b section 2", "before": "BLOCKED no progress (R13-F2 open 3 consecutive reviews) and cap 18 of 18 on 1703bd53", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "kind": "resume", "operation": "agent_review.py resume --max-rounds 21 --reason ... (foreground)", "pr": "PR-2", "prev_sha256": "c281320c2013bab7af0ce6acbc97d81114a6d1b9f5ae54ae4a7e4323ecea500f", "records": "owner-continuations/pre-resume-pr2-28b-status.json, resume-pr2-28b-output.txt, post-resume-pr2-28b-status.json", "seq": 247, "utc": "2026-11-28T13:13:55+00:00"}
```

SHA-256 `e7cd347e2d4440b69cafcab66141b94eb57ceb3726581b06a4649bc69dbf20f4`

```json
{"after": "spent 443.14 of 540; remaining 96.85", "authority": "owner instruction 2026-11-28b section 2", "budget": "mounted-alpha2-melee-pose-20261124", "entries": 823, "from_minutes": 480, "kind": "budget_adjustment", "mechanism": "Update-KmcWorkflowBudgetRecord (locked) with allowanceAdjustments entry", "prev_sha256": "e7cd347e2d4440b69cafcab66141b94eb57ceb3726581b06a4649bc69dbf20f4", "seq": 248, "spent_before": 443.14, "to_minutes": 540, "utc": "2026-11-28T13:13:55+00:00"}
```

SHA-256 `ab4766d68e81175fb2c91a6ca98618a36447d6301f3f327e15c963d35481b47a`

```json
{"authority": "owner instruction 2026-11-28b section 1", "checkpoints": {"PR-1 #65": "H aa15e1f2277364ed9dc2c2c322462fa4a9166322 A f7edd29830a8b89567b6d82a1e5db671ee4b2d2a", "PR-3 #68": "H 8bfe701d448325b1d50c6f4ff2619946a8174eb9 A 54311f1d0fd293028decc148c57a4b9f63e79760", "PR-4 #66": "H d615d1d5ceb650ed13ca4cb918d2214dd6e087a8 A 78c9bae45b1fcbf18cdc36ea1db04c4046671ab7", "PR-5 #67": "H 1253836aeb8a926b17ec99e7f34bdf024cc8d188 A dc5ef19d93f4b2cd39fd700e71691bb3d7519533"}, "kind": "checkpoint_verification", "prev_sha256": "ab4766d68e81175fb2c91a6ca98618a36447d6301f3f327e15c963d35481b47a", "result": "all four resolve to full commits; each A descends from H with an empty src diff and is the head of its PR branch on origin after fetch; transport repair and its Bite-only activation unchanged", "seq": 249, "utc": "2026-11-28T13:14:25+00:00"}
```

SHA-256 `1713d0d5d81cf2eafc445ca6e977f84df89847834009b371b643c45193751ebd`

```json
{"authority": "owner instruction 2026-11-28b (cap 21; OWNER AMENDMENT revision 1 unchanged)", "budget": "spent 458.72 of 540 min before the gate", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source: step search 94c1fdcc; observations 1c0e133d; archive 2152412f; carrier 5b29eb5f (rename only, does not build alone), cb389ced, bd065855; merges b003c18d, ef501dbe, 9111922f, cd1bd115; note section 17 647f145e)", "checks": "step-search harness 568/0, native contract 77/0, Release build OK; observations child 51/0, bootstrap 151/0, Manual seed 70/0, Manual-derived 118/0, current-writer readers 139/0, assisted cold composed 232/0; archive UPG-01 member child 22/0, Finalize2 readers (-SkipRetainedBridge) 88/0, persistence save fixtures 687/0; carrier harness 576/0, native contract 84/0, lifecycle 111/0, validated Release build OK; lead re-run owned two-pair reader on cd1bd115 1429/52 (same failure set as round 18, all the unchanged Chunk7RealtimeEvidence.ps1:108 Charge check)", "executions": "product child 62 -> 63 of 69; lifetime 69 -> 70 of 76; combined 77 -> 78 of 84", "kind": "pre_review_check", "lead_inspection": "R17-F1 route confirmed reachable from installed CanMoveInTurnBased IL (CompleteMovement clears the delivered path before TickDelegated): corrected as a production defect; lead requested the route-bound forced-path follow-up (FollowPrecomputedPath has no PathTo; attribution by the scoped TickApproaching command); gate-list conflict resolved keeping both new children; old-name nested fixture copies left as loaded-and-patched (disclosed)", "pr": "PR-2", "prev_sha256": "1713d0d5d81cf2eafc445ca6e977f84df89847834009b371b643c45193751ebd", "seq": 250, "utc": "2026-11-28T14:03:03+00:00"}
```

SHA-256 `86276ca223cdb8ea2eb02af8d74b3ae95c53b52fc388c91dcfb8503b52168518`

```json
{"budget": "budget mounted-alpha2-melee-pose-20261124: spent 461.57 of 540 min; remaining 78.43 min; entries 886 (running 0, interrupted 0, unreconciled 0)", "candidate": "078d28ee76d5cb2b2411ee4a613771c8e59c321f", "dll_mvid": "56df16b1-0977-49fb-b17a-0097862500cf", "dll_sha256": "a1e0a4fd6bdafa53ec4c3cbd62bdf2e6331cb7dbf49929c99c597337be7977c1", "kind": "gate", "log_sha256": "e4e4eef528a07df039c80e78c45f1c4b2c8f3c16bbf18f799460fae33f5a3624", "pr": "PR-2", "prev_sha256": "86276ca223cdb8ea2eb02af8d74b3ae95c53b52fc388c91dcfb8503b52168518", "receipt": "gate-focused-078d28ee76d5-d43d449b6c4-a2f4999e993-20261128T140605318909Z.log", "result": "pass, 171.8 s, worktree unchanged, 21 of 21 children: components 1545/0, Validate-Source 153/0, approach contract 84/0, orders 4/0, lifecycle 111/0, harness 562/0, presentation 239/0, current-writer readers 139/0, producer observations 51/0, ordinary archive 23/0, Finalize2 readers 88/0, UPG-01 member 22/0, Shield 114/0, rollback 68/0, Archery 54/0, Ranger 183/0, replay subscriber 29/0, frozen source 23/0, UMM 0.31.1 and 0.33.0 bindings 25/0 each", "seq": 251, "utc": "2026-11-28T14:06:42+00:00"}
```

SHA-256 `c18b47b15556a26e713f60b2b8bb987ec0443dcb581447ad1634b1616d64ccd5`

```json
{"candidate": "078d28ee76d5cb2b2411ee4a613771c8e59c321f", "controller_status": "ACTIVE, 19 of 21", "decision": "changes_required", "envelope_sha256": "61dc927c04da9874d6be7699f40a33e8c033dc340ecb49d80161036a530c957f", "executions": "PR-2 19 of 21; product child 63 of 69; lifetime 70 of 76; combined 78 of 84", "kind": "review_result", "new": ["R19-F1 P2 later step can charge a tick with no representable legal displacement", "R19-F2 P1 provisional replacement can re-path after native ends its first approach", "R19-F3 P2 shared resave reader accepts a BOM encoding the product rejects", "R19-F4 P2 UPG-01 rejects a valid toolbar row of another player character", "R19-F5 P2 a throwing approach leaves its command in the static observer"], "pr": "PR-2", "prev_sha256": "c18b47b15556a26e713f60b2b8bb987ec0443dcb581447ad1634b1616d64ccd5", "records": "decomposition/pr2/controller-review-r19.json, round19-review-comment.md, controller-review-r19-refused-commit-citation.json (pre-review refusal: a commit citation carried an inline note; no review spent); owner-continuations/post-r19-pr2-28b-status.json", "rejected": ["R13-F2 (Manual-derived source copies still carry the impossible hook; synthetic product hook tokens and fixture MVID)", "R18-F2 (route-bound first-tick decision and displacement acquisition still decide before the carrier own first request)"], "risk": "R18-F2 open in rounds 18 and 19: a third consecutive open review would be a no-progress stop", "round": 19, "seq": 252, "utc": "2026-11-28T14:30:21+00:00", "verified": ["R17-F1", "R18-F1", "R18-F3", "R18-F4", "R18-F5"]}
```

SHA-256 `c4f51aa2bab9a12b78222e8608b5aded4fae0ac833fd50dd7a7d12bd94f06653`

```json
{"authority": "owner instruction 2026-11-28b (cap 21; OWNER AMENDMENT revision 1 unchanged)", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source: archive 2adc4165; step search 429cd84b; observations 98fea7e5; carrier a3e634eb; merges ceb03197, 7fd68be5, ec176517, faa4b9a7; note section 18)", "checks": "archive UPG-01 member child 30/0, Finalize2 readers 92/0, current-writer readers 139/0; step-search harness 580/0, native contract 84/0, Release build OK; observations child 57/0, Manual seed 70/0, Manual-derived 118/0; carrier harness 581/0, native contract 84/0, lifecycle 112/0, validated Release build OK; lead re-run of the corrected-fixture consumers on ec176517: Cumulative evidence 87/0, Cumulative DTO 28/0, Medium acquisition 31/24/0, Medium continuation 14/0, Manual-derived source 30/0", "executions": "product child 63 -> 64 of 69; lifetime 70 -> 71 of 76; combined 78 -> 79 of 84", "kind": "pre_review_check", "lead_inspection": "byte read matches NativeMountedSaveStorage.Read (strict UTF-8, BOM forms refused); deferral leaves the proposal Pending with no debit and native denial clears the predecessor path; displacement acquisition removed (forced paths attributed since round 19); R19-F1 positive control end cause to be read from the gate log", "pr": "PR-2", "prev_sha256": "c4f51aa2bab9a12b78222e8608b5aded4fae0ac833fd50dd7a7d12bd94f06653", "risk": "R18-F2 open in rounds 18 and 19: a third consecutive open review is a no-progress stop", "seq": 253, "utc": "2026-11-28T14:44:51+00:00"}
```

SHA-256 `785fa14de8f9a154f6521d66f094322aec8dd56def485f57e6bda2c12d45d180`

```json
{"budget": "budget mounted-alpha2-melee-pose-20261124: spent 471.68 of 540 min; remaining 68.32 min; entries 909 (running 0, interrupted 0, unreconciled 0)", "candidate": "0c2f003ac8d479c44d136795b9a95ab9687f11fb", "dll_mvid": "c6638f82-3c9e-4908-8ee7-23df98f16629", "dll_sha256": "e7563fd8f8baac333f19de68098b564d4088b4b6ff394344b329522f97c53235", "kind": "gate", "log_sha256": "4c7da0d2cb89f67220d66853498a03e5815eba196946bdea7294664fb8379d2a", "note": "R19-F1 positive control end recorded in the gate log: ended Cancelled in the moving frame, native force-finish disposition 0, no strike", "pr": "PR-2", "prev_sha256": "785fa14de8f9a154f6521d66f094322aec8dd56def485f57e6bda2c12d45d180", "receipt": "gate-focused-0c2f003ac8d4-d43d449b6c4-a2f4999e993-20261128T144738669016Z.log", "result": "pass, 158.8 s, worktree unchanged, 21 of 21 children: components 1545/0, Validate-Source 153/0, approach contract 84/0, orders 4/0, lifecycle 112/0, harness 569/0, presentation 239/0, current-writer readers 139/0, producer observations 57/0, ordinary archive 23/0, Finalize2 readers 92/0, UPG-01 member 30/0, Shield 114/0, rollback 68/0, Archery 54/0, Ranger 183/0, replay subscriber 29/0, frozen source 23/0, UMM bindings 25/0 each", "seq": 254, "utc": "2026-11-28T14:47:57+00:00"}
```

SHA-256 `2f1b51d5244c8d46fee85e3d1b8bf97e1505f8a3535f0af4f3ae1ae6cf4f0c4f`

```json
{"candidate": "0c2f003ac8d479c44d136795b9a95ab9687f11fb", "controller_status": "ACTIVE, 20 of 21", "decision": "changes_required", "envelope_sha256": "1cbfa0db2f7ddccd99ee80a0d942fd52994288801f58ff2e7630d83309c2c97e", "executions": "PR-2 20 of 21; product child 64 of 69; lifetime 71 of 76; combined 79 of 84", "kind": "review_result", "new": ["R20-F1 P2 an affordable destination bypasses the step displacement check", "R20-F2 P2 evidence gap: Manual-derived source copies report normalized 3 beside the schema-4 DLL", "R20-F3 P2 agreeing source copies can give two product hooks one token", "R20-F4 P3 optional: section 18.4 cites the round-19 MVID"], "note": "round 21 is the last authorized PR-2 review", "pr": "PR-2", "prev_sha256": "2f1b51d5244c8d46fee85e3d1b8bf97e1505f8a3535f0af4f3ae1ae6cf4f0c4f", "records": "decomposition/pr2/controller-review-r20.json, round20-review-comment.md", "rejected": ["R19-F5 (a caught inner approach failure stays eligible as forced-path issuer until the outer postfix)"], "round": 20, "seq": 255, "utc": "2026-11-28T15:08:55+00:00", "verified": ["R13-F2", "R18-F2", "R19-F1", "R19-F2", "R19-F3", "R19-F4"]}
```

SHA-256 `793ffa318b972bcf102a29c4f00bd7fd803fb81ce314335c4466e6251631b501`

```json
{"authority": "owner instruction 2026-11-28b (cap 21, the last authorized PR-2 review; OWNER AMENDMENT revision 1 unchanged)", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source: carrier 63751856; step search fc42c179, 528f3475; observations 7cb7331a; merges dada29a8, 159ce72f, d1af0ac9; R20-F4 records correction 362b1fe3; note section 19)", "checks": "carrier harness 586/0, native contract 84/0, lifecycle 113/0, validated build OK; step-search harness 587/0 then 572 connected/0 with the asserted end cause, native contract 84/0, build OK; observations child 66/0, Manual seed 70/0, Manual-derived 118/0, Cumulative evidence 87/0, Medium acquisition 55/0, Medium continuation 14/0, Manual-derived source 30/0", "executions": "product child 64 -> 65 of 69; lifetime 71 -> 72 of 76; combined 79 -> 80 of 84", "kind": "pre_review_check", "lead_inspection": "installed ForcedPath(List<Vector3>) constructor stores the list unchanged, so the call-site copy equals the carrier route element-wise; the unexplained Cancelled end of the moving X=256 m cases traced to the fixture target translation triggering the product target-drift repath (validated approach expired), now asserted and disclosed", "pr": "PR-2", "prev_sha256": "793ffa318b972bcf102a29c4f00bd7fd803fb81ce314335c4466e6251631b501", "seq": 256, "utc": "2026-11-28T15:17:09+00:00"}
```

SHA-256 `96d9e728b2a089a2650c500eac8c41e782bb2f19f7be518873d4200c7b7ab358`

```json
{"budget": "budget mounted-alpha2-melee-pose-20261124: spent 480.27 of 540 min; remaining 59.73 min; entries 934 (running 0, interrupted 0, unreconciled 0)", "candidate": "ba5fbed674b26a98f66c21d52ea3670cdc79314c", "dll_mvid": "dd4aea93-59eb-4e9b-a869-e317c3d0bd9a", "dll_sha256": "cb1c8596a724909963efc6f789f032bff89cf6a569af617092e8e4a3edfa99e2", "kind": "gate", "log_sha256": "d72ea15e2b0cb3d3f1ce218d500e9d39432f06d17412e74f2a2cce22f445b0a1", "pr": "PR-2", "prev_sha256": "96d9e728b2a089a2650c500eac8c41e782bb2f19f7be518873d4200c7b7ab358", "receipt": "gate-focused-ba5fbed674b2-d43d449b6c4-a2f4999e993-20261128T151945883820Z.log", "result": "pass, 146.2 s, worktree unchanged, 21 of 21 children: components 1545/0, Validate-Source 153/0, approach contract 84/0, orders 4/0, lifecycle 113/0, harness 574/0, presentation 239/0, current-writer readers 139/0, producer observations 66/0, ordinary archive 23/0, Finalize2 readers 92/0, UPG-01 member 30/0, Shield 114/0, rollback 68/0, Archery 54/0, Ranger 183/0, replay subscriber 29/0, frozen source 23/0, UMM bindings 25/0 each", "seq": 257, "utc": "2026-11-28T15:19:57+00:00"}
```

SHA-256 `cdf26e8cb8bc6554105b599d4f8a107ef7ee94f8ee790219e42076d742a56dff`

```json
{"candidate": "ba5fbed674b26a98f66c21d52ea3670cdc79314c", "controller_status": "BLOCKED: no progress: R19-F5 open for 3 consecutive reviews; review cap 21 of 21 reached", "decision": "changes_required", "disposition": "genuine new controller stop preserved (owner instruction 2026-11-28b section 9 lifted only the round-18 stop; no cap extension); no resume; counters untouched; PR-2 not finalized; PR-6 not enrolled", "envelope_sha256": "46b9569105039a1f9a2671dae91ecf0dac49e6f62ac333e9faabe51115f20b71", "executions": "PR-2 21 of 21; product child 65 of 69; lifetime 72 of 76; infrastructure 8 of 8; combined 80 of 84", "kind": "child_stop", "new": ["R21-F1 P2 Manual-derived hook record can contradict its module identity (save-hook rows not compared; uniformly swapped current tokens accepted; inconsistent earlier-writer completion token)", "R21-F2 P2 Manual seed reader accepts a normalized-version crossing its consumer rejects", "R21-F3 P3 optional: section 19.3 cites the round-20 module"], "pr": "PR-2", "prev_sha256": "cdf26e8cb8bc6554105b599d4f8a107ef7ee94f8ee790219e42076d742a56dff", "records": "decomposition/pr2/controller-review-r21.json, round21-review-comment.md; owner-continuations/post-r21-pr2-28b-status.json", "rejected": ["R19-F5 (identical routes: the surviving outer carrier loses its delivery because ForcedPathIssuer attributes nothing)", "R20-F1 (the unsupported-steering branch keeps the affordable-end exemption)"], "round": 21, "seq": 258, "utc": "2026-11-28T15:37:25+00:00", "verified": ["R20-F2", "R20-F3", "R20-F4"]}
```

SHA-256 `e8fe495435d47cd6e40a4cd5e84ffdbc8903b28e86238f22cb0ba52003787623`

```json
{"authority": "owner instruction 2026-11-28c (follows FINAL-HANDOFF-2026-11-28b)", "budget": "540 unchanged (no adjustment); spent 480.27", "ceilings": "71 child / 78 lifetime / 8 infrastructure / 86 combined", "file": "owner-continuations/owner-continuation-2026-11-28c-continuation.md", "file_sha256": "432b0066aeb0d67158946a5dfd79a1d7a38911ed576eadcbdffa9b4c5f7d6062", "kind": "owner_instruction", "pr2": "supported resume of the round-21 no-progress stop (R19-F5) on kmc-codex-mmr-tb-approach-20261126213805-50cc (candidate ba5fbed6); total cap 23; blockers R19-F5, R20-F1, R21-F1, R21-F2 plus optional R21-F3 in one pass; OWNER AMENDMENT 1 unchanged", "prev_sha256": "753e5a0098951cbd6157f1e696c161a4947a5e509a56b3548e763a93f50fd12f", "seq": 260, "utc": "2026-11-28T16:41:52+00:00"}
```

SHA-256 `516de5abfd22d00411232a69c8e80692e0c4bb2be511d93e57c9c29e9a42c069`

```json
{"after": "ACTIVE, develop, 21 of 23; findings preserved; amendment revision 1 unchanged; documented no-progress-resume bookkeeping", "authority": "owner instruction 2026-11-28c section 2", "before": "BLOCKED no progress (R19-F5 open 3 consecutive reviews) and cap 21 of 21 on ba5fbed6", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "kind": "resume", "operation": "agent_review.py resume --max-rounds 23 --reason ... (foreground)", "pr": "PR-2", "prev_sha256": "516de5abfd22d00411232a69c8e80692e0c4bb2be511d93e57c9c29e9a42c069", "records": "owner-continuations/pre-resume-pr2-28c-status.json, resume-pr2-28c-output.txt, post-resume-pr2-28c-status.json", "seq": 261, "tracked_record": "docs/missions/mmr-split/owner-authorization-2026-11-28c.md (f89e8a3a)", "utc": "2026-11-28T16:42:12+00:00"}
```

SHA-256 `e427d5d7703258ab77e312ac6fa675fd31dc4addd0e06b2f91c5979cd3995e8a`

```json
{"authority": "owner instruction 2026-11-28c section 1", "budget": "540 unchanged; spent 480.27 at setup", "kind": "checkpoint_verification", "prev_sha256": "e427d5d7703258ab77e312ac6fa675fd31dc4addd0e06b2f91c5979cd3995e8a", "result": " ok:aa15e1f2 ok:8bfe701d ok:d615d1d5 ok:1253836a (each A descends from its full H with an empty src diff and is its branch head on origin after fetch); transport repair and Bite-only activation unchanged", "seq": 262, "utc": "2026-11-28T16:42:13+00:00"}
```

SHA-256 `14b515b380f31a8c583c657c45e64906b7b6ff15b1f71134a03863e656e467a0`

```json
{"authority": "owner instruction 2026-11-28c (cap 23; OWNER AMENDMENT revision 1 unchanged)", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source: step ff6a14f6; carrier 27629000, ba3641cd; observations 2d371a5c, 1db455ba; merges 0bdefa12, 162e1178 (harness conflict resolved: renamed facade field plus SteeringUnreadable), 7ccb7c61; R21-F3 7a79efb4; note section 20)", "checks": "step harness 593/0, native contract 84/0, build OK; carrier harness 592/0, native contract 87/0 (transpile applied to the real installed TickApproaching through Harmony12 with only the live detour skipped), lifecycle 113/0, validated build OK; observations producer child 87/0, Manual seed 70/0, Manual-derived 118/0, Cumulative 87/0, Medium acquisition 55/0, Medium continuation 14/0, Manual-derived source 30/0; lead: combined harness on 162e1178 581/0, ordinary save descriptor reader 87/0; Test-Chunk7SixthHireNativeReader cannot run here (frozen runtime evidence absent), not counted as passing", "executions": "product child 65 -> 66 of 71; lifetime 72 -> 73 of 78; combined 80 -> 81 of 86", "kind": "pre_review_check", "lead_inspection": "identical-route attribute-nothing outcome and the unsupported-steering affordable-end exemption removed; requested the real-method transpile proof and fail-closed current-build hook bindings; every required case asserts the expected behavior", "pr": "PR-2", "prev_sha256": "14b515b380f31a8c583c657c45e64906b7b6ff15b1f71134a03863e656e467a0", "seq": 263, "utc": "2026-11-28T16:59:03+00:00"}
```

SHA-256 `8d33b8de08f538a7f922f48d3c5c9e3a5213be405c650a124801959b11d465a9`

```json
{"budget": "budget mounted-alpha2-melee-pose-20261124: spent 492.67 of 540 min; remaining 47.33 min; entries 968 (running 0, interrupted 0, unreconciled 0)", "candidate": "2a04729502e0fc74e45ab5ebf45c95bc539ca70a", "dll_mvid": "669bf9e9-2938-410b-8420-107198db7374", "dll_sha256": "cc044296f9492f20e71974443e35f2e262bf48c94a7a5a6d051e211f889025b6", "kind": "gate", "log_sha256": "94a72f10cf34893670f1cb51be3a77fc6978dc5affb7c9bc54ab8705344e72f3", "pr": "PR-2", "prev_sha256": "8d33b8de08f538a7f922f48d3c5c9e3a5213be405c650a124801959b11d465a9", "receipt": "gate-focused-2a04729502e0-d43d449b6c4-a2f4999e993-20261128T170220514449Z.log", "result": "pass, 185.5 s, worktree unchanged, 21 of 21 children: components 1545/0, Validate-Source 153/0, approach contract 87/0, orders 4/0, lifecycle 113/0, harness 581/0, presentation 239/0, current-writer readers 139/0, producer observations 87/0, ordinary archive 23/0, Finalize2 readers 92/0, UPG-01 member 30/0, Shield 114/0, rollback 68/0, Archery 54/0, Ranger 183/0, replay subscriber 29/0, frozen source 23/0, UMM bindings 25/0 each", "seq": 264, "utc": "2026-11-28T17:02:34+00:00"}
```

SHA-256 `af871fb6cfc9fd22bdc1d554c273b12b8a1d41d4a8e52dfe5cee40344f0824be`

```json
{"candidate": "2a04729502e0fc74e45ab5ebf45c95bc539ca70a", "comment": "issuecomment-7243019277", "controller_status": "ACTIVE, 22 of 23", "decision": "changes_required", "envelope_sha256": "f4d75147f311655f7c2b4a56f2e2627779be25044ad828a73f2ab203cde671eb", "executions": "PR-2 22 of 23; product child 66 of 71; lifetime 73 of 78; combined 81 of 86", "kind": "review_result", "new": ["R22-F1 P2 nested forced call loses the outer carrier delivery", "R22-F2 P2 zero angular speed hides executable aligned steps (first debit and per-candidate)", "R22-F3 P2 Manual-derived accepts incomplete source save hooks", "R22-F4 P2 consistent schema values can contradict the producing DLL writer", "R22-F5 P2 Manual readers ignore the selected validated package DLL", "R22-F6 P2 cached digest keyed by path/length/time", "R22-F7 P3 optional: refusal count in section 20.3"], "note": "round 23 is the last authorized PR-2 review", "pr": "PR-2", "prev_sha256": "af871fb6cfc9fd22bdc1d554c273b12b8a1d41d4a8e52dfe5cee40344f0824be", "round": 22, "seq": 265, "utc": "2026-11-28T17:27:14+00:00", "verified": ["R19-F5", "R20-F1", "R21-F1", "R21-F2", "R21-F3"]}
```

SHA-256 `6558a032fdaa0dae3c0331735b414351a9a47fec1eaecf3dc8a9c3de40b4b84d`

```json
{"authority": "owner instruction 2026-11-28c (cap 23, the last authorized PR-2 review)", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source: carrier 91e03a2f; step 38c4109d; readers 96a6c3dd; merges ff511830, 5cc83bf8, a38c54c5; R22-F7 37be3f8b; note section 21)", "checks": "carrier harness 598/0, native 87/0, lifecycle 113/0, build OK; step harness 600/0, native 87/0, build OK; readers producer child 102/0, Manual seed 70/0, Manual-derived 118/0, ordinary save descriptor 87/0, Medium acquisition 55/0, Manual-derived source 30/0; lead combined harness on 5cc83bf8 587/0", "executions": "product child 66 -> 67 of 71; lifetime 73 -> 74 of 78; combined 81 -> 82 of 86", "kind": "pre_review_check", "note": "readers developer exceeded its metered target (about 7.5 min)", "pr": "PR-2", "prev_sha256": "6558a032fdaa0dae3c0331735b414351a9a47fec1eaecf3dc8a9c3de40b4b84d", "seq": 266, "utc": "2026-11-28T17:46:29+00:00"}
```

SHA-256 `dfc060dd7881df8e0f5ea4666b17e6351355927acb91e8fcc13e3b877f76f6ea`

```json
{"budget": "budget mounted-alpha2-melee-pose-20261124: spent 509.02 of 540 min; remaining 30.98 min; entries 995 (running 0, interrupted 0, unreconciled 0)", "candidate": "ebd4913d249e7eb035614a06a751fe6bd5739668", "dll_mvid": "d02ec0c3-8831-48e6-92d2-1f0b3555dd05", "dll_sha256": "9a2c846697819543840e8cb0c93bbdad43f885505ca3dce259963ba3c72f7902", "kind": "gate", "log_sha256": "0695acc4f75975be80c47db6706dd2c965847fd8dc65b5b0437744aa3e48e74d", "pr": "PR-2", "prev_sha256": "dfc060dd7881df8e0f5ea4666b17e6351355927acb91e8fcc13e3b877f76f6ea", "receipt": "gate-focused-ebd4913d249e-d43d449b6c4-a2f4999e993-20261128T174907063687Z.log", "result": "pass, 155.9 s, worktree unchanged, 21 of 21 children", "seq": 267, "utc": "2026-11-28T17:49:18+00:00"}
```

SHA-256 `f8c608c961e994a54691a35cf483e48f6aae6cd82eeddd7821fe8706c283186c`

```json
{"candidate": "ebd4913d249e7eb035614a06a751fe6bd5739668", "comment": "issuecomment-7243503452", "controller_status": "BLOCKED: review-round cap reached for final (23/23); findings preserved for an owner-authorized extension", "decision": "changes_required", "disposition": "genuine new controller stop preserved (owner instruction 2026-11-28c section 10: no extension of an exhausted allowance); no resume; counters untouched; PR-2 not finalized; PR-6 not enrolled", "envelope_sha256": "9ca719ef915d17a851cfbfa4828907dbe196b8c3ba99aeca188ea7827a9af863", "executions": "PR-2 23 of 23; product child 67 of 71; lifetime 74 of 78; infrastructure 8 of 8; combined 82 of 86", "kind": "child_stop", "new": ["R23-F1 P2 component equality rejects an exactly collinear diagonal step", "R23-F2 P2 an older completion clears a newer pending request", "R23-F3 P2 Manual-derived outputs from an assisted source skip their own DLL check"], "pr": "PR-2", "prev_sha256": "f8c608c961e994a54691a35cf483e48f6aae6cd82eeddd7821fe8706c283186c", "rejected": ["R22-F1 (evidence gap: the exception control lacks a prior pending PathTo)", "R22-F2 (downward scan uses settlement alone; an aligned middle waypoint is discarded)", "R22-F5 (result validators and source qualification still call the readers without the package artifact)"], "round": 23, "seq": 268, "utc": "2026-11-28T18:04:56+00:00", "verified": ["R22-F3", "R22-F4", "R22-F6", "R22-F7"]}
```

SHA-256 `ccba64dd99491e4f9eb191018a9e746d17c118797ea713e9df9972dcc9634139`

```json
{"authority": "owner instruction 2026-11-28d (follows FINAL-HANDOFF-2026-11-28c)", "budget": "540 -> 585 (shared, same budget id)", "ceilings": "73 child / 80 lifetime / 8 infrastructure / 88 combined", "file": "owner-continuations/owner-continuation-2026-11-28d-continuation.md", "file_sha256": "f0f72b6f98cb9426fa6e1d5f86ed50fa5334e56de091a4b5dd0fe1e29cd2f894", "kind": "owner_instruction", "pr2": "supported resume of the round-23 cap stop on kmc-codex-mmr-tb-approach-20261126213805-50cc (candidate ebd4913d); total cap 25; six findings R22-F1, R22-F2, R22-F5, R23-F1, R23-F2, R23-F3 in one coordinated correction; one narrow resume of a round-24 no-progress stop caused solely by R22-F1/F2/F5, within cap 25", "prev_sha256": "8350f366d03146ea4e2b5bd097a81ed75165e6305fa94d432e1d0e5681cf230b", "seq": 270, "utc": "2026-11-28T20:32:10+00:00"}
```

SHA-256 `b295d3f3b7057c63c48bbb1e906d49c5cb313566000f066dadb582360aed1c26`

```json
{"after": "ACTIVE, develop, 23 of 25; findings preserved", "authority": "owner instruction 2026-11-28d section 2", "before": "BLOCKED review-round cap 23 of 23 on ebd4913d", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "kind": "resume", "operation": "agent_review.py resume --max-rounds 25 --reason ... (foreground)", "pr": "PR-2", "prev_sha256": "b295d3f3b7057c63c48bbb1e906d49c5cb313566000f066dadb582360aed1c26", "records": "owner-continuations/pre-resume-pr2-28d-status.json, resume-pr2-28d-output.txt, post-resume-pr2-28d-status.json", "seq": 271, "utc": "2026-11-28T20:32:32+00:00"}
```

SHA-256 `5d85e856dd78ec7bec8bdc843986a980d3e216137f7e6edd4260578d1c8ad062`

```json
{"after": "spent 509.08 of 585; remaining 75.92", "authority": "owner instruction 2026-11-28d section 2", "budget": "mounted-alpha2-melee-pose-20261124", "entries": 996, "from_minutes": 540, "kind": "budget_adjustment", "mechanism": "Update-KmcWorkflowBudgetRecord (locked) with allowanceAdjustments entry", "prev_sha256": "5d85e856dd78ec7bec8bdc843986a980d3e216137f7e6edd4260578d1c8ad062", "seq": 272, "spent_before": 509.08, "to_minutes": 585, "utc": "2026-11-28T20:32:33+00:00"}
```

SHA-256 `28698410289c30cdba9cfd2976dfbb16c62b2ce8ecf542ef63e541f29dc3f339`

```json
{"authority": "owner instruction 2026-11-28d section 1", "kind": "checkpoint_verification", "prev_sha256": "28698410289c30cdba9cfd2976dfbb16c62b2ce8ecf542ef63e541f29dc3f339", "result": " ok:aa15e1f2 ok:8bfe701d ok:d615d1d5 ok:1253836a (each A descends from its full H with an empty src diff and is its branch head on origin after fetch); transport repair and Bite-only activation unchanged", "seq": 273, "utc": "2026-11-28T20:32:33+00:00"}
```

SHA-256 `0e234da9c94b96341e4876731561e817982c55ba8842c062def23266555f6b84`

```json
{"authority": "owner instruction 2026-11-28d (cap 25)", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source: carrier 7c13738f; readers 52e88b97, c0d4465f; step 64032095; merges e3b7706a, 462b41a4, 934534ab (harness conflict resolved); note section 22)", "checks": "carrier harness 604/0, native 87/0, lifecycle 114/0, build OK; step harness 608/0, native 91/0, build OK; readers producer child 142/0, Manual seed 70/0, Manual-derived 118/0, ordinary save descriptor 87/0, Medium acquisition 55/0, Manual-derived source 30/0, acquired-Manual source 30/0, cumulative source 41/0, Cumulative evidence 87/0, Medium continuation 14/0; lead combined harness on 934534ab 595/0", "executions": "product child 67 -> 68 of 73; lifetime 74 -> 75 of 80; combined 82 -> 83 of 88", "failing_disclosed": "three Manual wiring suites ($f2Upgrade, reproduced on base ebd4913d readers); Test-Chunk7OwnedPairsSource 4 failures (reproduced on base; from PR-2 round-16 3f8290eb; open); sixth-hire and owner-seed source suites unavailable", "kind": "pre_review_check", "owner_decision": "R22-F2: owner chose to match the installed engine (AskUserQuestion during round 24): model corrected to the installed TickMovement rule; required case 1 shown unreachable in both installed configurations", "pr": "PR-2", "prev_sha256": "0e234da9c94b96341e4876731561e817982c55ba8842c062def23266555f6b84", "seq": 274, "utc": "2026-11-29T01:00:37+00:00"}
```

SHA-256 `22f30cb0b47e0d0af07bff4a2ab297240947aa9ad33da712f0985ba15525655b`

```json
{"budget": "budget mounted-alpha2-melee-pose-20261124: spent 531.32 of 585 min; remaining 53.68 min; entries 1046 (running 0, interrupted 0, unreconciled 0)", "candidate": "c3c68e1d7a84c62f9461cfde0806103f60124f73", "dll_mvid": "60b3b134-3e02-4d51-8084-f8d18545deff", "dll_sha256": "a88856776c94fd8928825b5450c7e1cc618625171917df85bd7eef06ae898a3d", "kind": "gate", "log_sha256": "f60123e5975818dd04c149b52be736a60fe443dcce36d1b9abe2af4a84d68dca", "pr": "PR-2", "prev_sha256": "22f30cb0b47e0d0af07bff4a2ab297240947aa9ad33da712f0985ba15525655b", "receipt": "gate-focused-c3c68e1d7a84-d43d449b6c4-a2f4999e993-20261129T010415077441Z.log", "result": "pass, 216.4 s, worktree unchanged, 21 of 21 children", "seq": 275, "utc": "2026-11-29T01:04:26+00:00"}
```

SHA-256 `d9c92ab533d3818dbbc62f401647d28bd198c1c9ecde15f1d3ef4db9d1502113`

```json
{"authorization": "qualifies for the narrow one-time resume (owner instruction 2026-11-28d section 2): a round-24 no-progress stop caused solely by carried finding R22-F5", "candidate": "c3c68e1d7a84c62f9461cfde0806103f60124f73", "comment": "issuecomment-7249161312", "controller_status": "BLOCKED: no progress: R22-F5 open for 3 consecutive reviews (24 of 25)", "decision": "changes_required", "envelope_sha256": "ada10ed9be09251f39095cc8fc723830802b344e324f842084ce083202bf2616", "executions": "PR-2 24 of 25; product child 68 of 73; lifetime 75 of 80; combined 83 of 88", "kind": "child_stop", "new": ["R24-F1 P1 steering branch omits the installed 0.0001 divisor floor (overstated travel near an interior waypoint)", "R24-F2 P2 a path stopped inside its completion callback loses its delivery", "R24-F3 P2 an exceptional completion leaves its capture attached", "R24-F4 P2 a current record selects historical validation by reporting writer 3", "R24-F5 P2 evidence gap: owned-pair fixture omits nativeSchema"], "pr": "PR-2", "prev_sha256": "d9c92ab533d3818dbbc62f401647d28bd198c1c9ecde15f1d3ef4db9d1502113", "rejected": ["R22-F5 (capital-cold, owned-progression and inherited schema-1 callers drop the artifact)"], "review_attempts": "attempt 1 rejected by the controller (R22-F2 assessment fix_verified incompatible with disposition rebutted); attempt 3 accepted", "round": 24, "seq": 276, "utc": "2026-11-29T02:02:26+00:00", "verified": ["R22-F1", "R22-F2 (rebuttal_accepted)", "R23-F1", "R23-F2", "R23-F3"]}
```

SHA-256 `7273f160ac125351fa2d1a30438524f2fb51a68520dbf37d08ec7d1d09f2e00b`

```json
{"after": "ACTIVE, 24 of 25 (cap unchanged)", "authority": "owner instruction 2026-11-28d section 2, narrow no-progress authorization (used once)", "before": "BLOCKED no progress (R22-F5 open 3 consecutive reviews), 24 of 25 on c3c68e1d", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "kind": "resume", "operation": "agent_review.py resume --max-rounds 25 --reason ... (foreground)", "pr": "PR-2", "prev_sha256": "7273f160ac125351fa2d1a30438524f2fb51a68520dbf37d08ec7d1d09f2e00b", "records": "owner-continuations/pre-resume-pr2-28d-r24-status.json, resume-pr2-28d-r24-output.txt, post-resume-pr2-28d-r24-status.json", "seq": 277, "utc": "2026-11-29T02:02:33+00:00"}
```

SHA-256 `7f924df5bb93cbc6d71e98cf9bebee6b4b231dc200b1d1a3e62d3575df4d8ad2`

```json
{"authority": "owner instruction 2026-11-28d (cap 25, the last authorized PR-2 review)", "candidate": "the records commit regenerating PR-2-ledger-excerpt.md with this entry (source: step f5c7d07e; carrier d9dcc9a0; readers ab08c14b; merges cf29f654, 65357ef2, 7db1a418; note section 23)", "checks": "step harness 612/0, native 92/0, build OK; carrier harness 614/0, native 92/0, lifecycle 115/0, build OK; readers producer child 168/0, owned-pairs source 337/0, Manual seed 70/0, Manual-derived 118/0, owned progression 31/0, owned schema-1 14/0, owned schema-2 40/1 (documented $f2Consumer baseline), Cumulative 87/0, Medium continuation 14/0, Medium acquisition 55/0, ordinary save descriptor 87/0; lead combined harness on 65357ef2 601/0", "executions": "product child 68 -> 69 of 73; lifetime 75 -> 76 of 80; combined 83 -> 84 of 88", "kind": "pre_review_check", "pr": "PR-2", "prev_sha256": "7f924df5bb93cbc6d71e98cf9bebee6b4b231dc200b1d1a3e62d3575df4d8ad2", "seq": 278, "utc": "2026-11-29T02:19:43+00:00"}
```

SHA-256 `bb7b7eda2353b370cd1593a9c7c0efbd8416a2a4c75787dd86dd5651504615b3`

```json
{"budget": "budget mounted-alpha2-melee-pose-20261124: spent 544.5 of 585 min; remaining 40.5 min; entries 1076 (running 0, interrupted 0, unreconciled 0)", "candidate": "d0aaae5a4cb469c4fa3308596fe8d3f2f7707cfd", "dll_mvid": "a19fc011-09a8-4679-8640-028c0d27c578", "dll_sha256": "86083eb9c89476b0e360712df8ba037924cce7fbc32bdfa241044c84a9c506fb", "kind": "gate", "log_sha256": "399dc2824f856455e69217551a1de9edf476fe99fe9148951742a1511cac4387", "pr": "PR-2", "prev_sha256": "bb7b7eda2353b370cd1593a9c7c0efbd8416a2a4c75787dd86dd5651504615b3", "receipt": "gate-focused-d0aaae5a4cb4-d43d449b6c4-a2f4999e993-20261129T022334312350Z.log", "result": "pass, 229.2 s, worktree unchanged, 21 of 21 children", "seq": 279, "utc": "2026-11-29T02:23:48+00:00"}
```

SHA-256 `54efeff06e08c26553f2dd418fb2319d1e845cc7a203c7de83b391862e62b623`

```json
{"candidate": "d0aaae5a4cb469c4fa3308596fe8d3f2f7707cfd", "comment": "issuecomment-7249604754", "controller_status": "BLOCKED: review-round cap reached for final (25/25); findings preserved for an owner-authorized extension", "decision": "changes_required", "disposition": "genuine new controller stop preserved (owner instruction 2026-11-28d section 11: no extension beyond 25; the narrow no-progress resume was already used); counters untouched; PR-2 not finalized; PR-6 not enrolled", "envelope_sha256": "fe6bd4206237949045d7240e8723b7437c3c95243c5904e2c74a3e4164e201b9", "executions": "PR-2 25 of 25; product child 69 of 73; lifetime 76 of 80; infrastructure 8 of 8; combined 84 of 88", "kind": "child_stop", "new": ["R25-F1 P2 an exception after path installation loses the carrier delivery", "R25-F2 P2 a pooled path keeps its former movement agent alive (strong agent reference in the installation table)", "R25-F3 P2 historical producer validation accepts a writer inconsistent with that producer", "R25-F4 P2 the owner-field Manual verifier cannot supply the provenance its reader requires", "R25-F5 P2 the Small Manual wiring check rejects the corrected launcher"], "pr": "PR-2", "prev_sha256": "54efeff06e08c26553f2dd418fb2319d1e845cc7a203c7de83b391862e62b623", "rejected": ["R24-F5 (evidence gap: no reviewable run receipt for Test-Chunk7OwnedPairsSource)"], "round": 25, "seq": 280, "utc": "2026-11-29T02:43:48+00:00", "verified": ["R22-F5", "R24-F1", "R24-F2", "R24-F3", "R24-F4"]}
```

SHA-256 `20b22dfe73b2663f610bb2d2d49cf50bf074f45402ded3511147103361882f7e`

```json
{"authority": "owner instruction 2026-11-28d", "budget": "544.56 of 585 min", "executions": "product child 69 of 73; lifetime 76 of 80; infrastructure 8 of 8; combined 84 of 88", "file": "FINAL-HANDOFF-2026-11-28d.md", "file_sha256": "0a96337f7cc4a48b6fb7f28008cb1a495868afa1ecc63b438501b786f33cc8e2", "kind": "final_report", "milestone": "integrated private alpha NOT produced (incomplete)", "open": ["R24-F5", "R25-F1", "R25-F2", "R25-F3", "R25-F4", "R25-F5"], "pr6": "local groundwork codex/mmr-integration-5-r25 (not pushed, not enrolled; integrated harness 607/0)", "prev_sha256": "20b22dfe73b2663f610bb2d2d49cf50bf074f45402ded3511147103361882f7e", "seq": 281, "stop": "PR-2 BLOCKED: review-round cap reached for final (25/25)", "utc": "2026-11-29T02:44:34+00:00"}
```

SHA-256 `6f5f2034dab67ef42350137dfdc64f8dcfc3bdf819f3fbce427595755cb18d64`

```json
{"authority": "Owner instruction 2026-11-29 and review-route selection", "budget": "585 minutes, existing shared budget", "file": "owner-continuations/owner-continuation-2026-11-29-continuation.md", "file_sha256": "88009312cb9aa81f125f898634f6c3eb5301bb116957fc5560b844e5b83e531c", "kind": "owner_instruction", "pr2": "Extend the existing PR-2 cap to 40 at the round-25 stop, self-review each correction before submission, stop and consult the owner if substantive review progress stalls, and use the original Claude session for formal review.", "prev_sha256": "6f5f2034dab67ef42350137dfdc64f8dcfc3bdf819f3fbce427595755cb18d64", "seq": 282, "tracked_commit": "ec80dd3f", "utc": "2026-11-29T16:48:14+00:00"}
```

SHA-256 `7e86241baad8681d9b283ccea5b5ddaa17ef0c3ad818fa22219ad4ab5f72f237`

```json
{"authority": "owner instruction 2026-11-29, operator ledger seq 282", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "from": "BLOCKED at 25/25", "kind": "resume", "pr": "PR-2", "prev_sha256": "7e86241baad8681d9b283ccea5b5ddaa17ef0c3ad818fa22219ad4ab5f72f237", "seq": 283, "sha256_after": "5b996546624274a565c3e2bd32c5293d6dc9f9b86d004cd636fd6b75e071e550", "sha256_before": "5a26bf5ce8e5b64f6e629ec756a8d66295219617981e15293e76ef6242cf736a", "to": "ACTIVE at 25/40", "utc": "2026-11-29T16:52:40+00:00", "workflow": "Newly installed workflow activated; no results invalidated, original foreground Claude binding preserved"}
```

SHA-256 `6927bc8e0dbd3a6e220b36a24e9e6f6b3d09d5161ddebad95c2eb7df94e6b6b6`

```json
{"authority": "Owner 2026-11-29, PR-2 25 of 40; review from original Claude session only, self-review before review and check in if substantive progress stalls.", "budget": "35.70 minutes of 585 remaining before controller gate", "candidate": "records commit following source", "checks": "Carrier connected harness 606/0 (621 total including linked controls), Small Manual wiring 23/0, owned source 337/0 and receipt, historical writer controls passed, generated standalone matching and wrong package precheck passed, and git diff checks passed. Native contract update and combined focused receipt still to run.", "kind": "pre_review_check", "pr": "PR-2", "prev_sha256": "6927bc8e0dbd3a6e220b36a24e9e6f6b3d09d5161ddebad95c2eb7df94e6b6b6", "round": 26, "seq": 284, "source": "f0b86e8e291d79b4aa18ba0df704eee90124473d", "utc": "2026-11-29T17:12:29+00:00"}
```

SHA-256 `ceed4d551e921a611733f4acc6349871f8ed572392859a57b6c36190fe01d80f`

```json
{"candidate": "4e5bd652bdba8b68b3b3de17e6f9a72f5fa79b6c", "correction_source": "86f4b8b0e6969afbc27cf9f603cf7cdd707bc492", "disposition": "Local self-review completed. Guarded push, controller receipt and review await the original Claude session selected by the owner. No formal review spent.", "file": "pr2/round26-local-self-review.json", "file_sha256": "82eb74c5a83097f7aff5f3cc958d3a274fe9217b55e73eaa5a255cf927fc76e2", "kind": "developer_self_review", "pr": "PR-2", "prev_sha256": "ceed4d551e921a611733f4acc6349871f8ed572392859a57b6c36190fe01d80f", "review_limit": "25 used of 40", "round": 26, "seq": 285, "shared_budget": "28.33 minutes remaining", "utc": "2026-11-29T17:26:25+00:00"}
```

SHA-256 `7231cd4b008914f2516e4ad9ac8f3f7203949f4c4635af0f1d342dfb02392f8c`

```json
{"activation_receipt_sha256": "d8a99c8774b66ac46a24bbecbbc0b6fa1c56ab9c9bc8c9f5a80969bd1ac789f9", "candidate": "4e5bd652bdba8b68b3b3de17e6f9a72f5fa79b6c", "controller_fingerprint": "21c6bd7a75cd0eb24e86b56c0458b28b8e32ef28228b7d5d418fb7cd9056eca3", "controller_source": "9de0e8f1637eb6941639ae515fa1e8a47b2e790e", "disposition": "Owner directed continuation after merge of development-process PRs #16 and #17. The exact gated PR #17 source was installed side by side and activated for this enrollment. Both claims identified the same physical state directory and there was no active review. Transfer kept 25/40 used, the existing draft and all findings. The incoming Codex thread displayed both parts of amendment 1.", "enrollment": "kmc-codex-mmr-tb-approach-20261126213805-50cc", "kind": "foreground_transfer", "pr": "PR-2", "prev_sha256": "7231cd4b008914f2516e4ad9ac8f3f7203949f4c4635af0f1d342dfb02392f8c", "round": 26, "seq": 286, "transfer_id": "870fe2cd029f41dbaebe078469eceb4a", "transfer_receipt_sha256": "5e33f908eaa523193554c307cabaea8cbeee5c10d018fc0a310ed5e83d6354be", "utc": "2026-11-30T02:47:55+00:00"}
```

SHA-256 `ffd38e920897c7c9998ea4c88faba4daf99809cc820403a85600d35ed20ec30a`

```json
{"budget": "22.72 of 585 minutes remaining, 562.29 spent, 1103 entries, no open or unreconciled runs", "candidate": "4e5bd652bdba8b68b3b3de17e6f9a72f5fa79b6c", "dll_mvid": "a0cc8391-d642-4108-a3cd-3c20868dc1b8", "dll_sha256": "8d374d1308965d93f448a9c78e3038cbad8005e396bdb9541710c3055eca52d5", "kind": "gate", "log": "gate-focused-4e5bd652bdba-d43d449b6c4-a2f4999e993-20261130T025228169527Z.log", "log_sha256": "a947a4b45b43503c57f72745661fd9d7ab4ec5edc6654e82c7a95c697b51e999", "native_proof": false, "pr": "PR-2", "prev_sha256": "ffd38e920897c7c9998ea4c88faba4daf99809cc820403a85600d35ed20ec30a", "receipt": "gate-focused-4e5bd652bdba-d43d449b6c4-a2f4999e993-20261130T025228169527Z.json", "receipt_sha256": "5f3aedc2baa969337e64556b1ddfd3a576d20c6d98bf4172bec5b4541b4a6988", "result": "pass, 338.3 seconds, unchanged worktree, Fast 4/0 and 23 of 23 focused children", "round": 26, "seq": 287, "utc": "2026-11-30T02:53:39+00:00"}
```

SHA-256 `3e2cda360df05f831c90336c8ca4d2be04087291adff81a105aab126913f504e`

```json
{"candidate": "4e5bd652bdba8b68b3b3de17e6f9a72f5fa79b6c", "comment": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7267760162", "controller_status": "ACTIVE", "decision": "changes_required", "envelope_sha256": "dd14d8464eec9c7969ee18dd6967e7e4f72cb98e545bcbaeab0955b774e0f506", "executions": "PR-2 26 of 40, product child 70 of 73, lifetime 77 of 80, infrastructure 8 of 8, combined 85 of 88", "findings": ["R26-F1 P1 Arrival checks discard elevation that determines rider line of sight", "R26-F2 P2 Remaining-route cost omits short turns at the live cursor", "R26-F3 P1 In-process fixture intake requires historical producers to have written schema 4", "R26-F4 P2 Existing archive regressions still construct or require the previous writer"], "kind": "review", "pending": ["R26-F1", "R26-F2", "R26-F3", "R26-F4"], "pr": "PR-2", "prev_sha256": "3e2cda360df05f831c90336c8ca4d2be04087291adff81a105aab126913f504e", "reason": "resumed: Owner authorization 2026-11-29 increases the PR-2 cap from 25 to 40 and requires developer self-review and a check-in if substantive progress stalls; formal review stays with the enrolled Claude session.", "rejected": [], "round": 26, "selected_amendment": 1, "seq": 288, "utc": "2026-11-30T03:17:50+00:00", "verified": ["R24-F5", "R25-F1", "R25-F2", "R25-F3", "R25-F4", "R25-F5"]}
```

SHA-256 `d00a62e460fe626fd5707519a5e180393932d8f7c5336f521f8bb8386be544e7`

```json
{"authorized_minutes": 605, "budget_id": "mounted-alpha2-melee-pose-20261124", "kind": "budget_adjustment", "owner_text": "Take as much time as you need", "pr": "PR-2", "prev_sha256": "d00a62e460fe626fd5707519a5e180393932d8f7c5336f521f8bb8386be544e7", "prior_minutes": 585, "remaining_minutes": 42.72, "round": 27, "scope": "Round-27 focused validation, PR-2 finalization and PR-6 integration and packaging", "seq": 289, "spent_minutes": 562.29, "utc": "2026-11-30T03:19:30+00:00"}
```

SHA-256 `13885df32c2e0169e65db2ad3d0a8de6cb3a833c4d6a71f5208d52e04363d563`

```json
{"budget": "40.43 min of 605 remaining before the required gate", "candidate": "records commit following source", "checks": "Installed approach contract 96/0, connected harness 612/0 (627/0 including linked controls), actual source intake 57/0, archive bound 7/0, owned schema-1 187/0, actual refusal 71/0, six-pair archive adapter 22/0, six-pair orchestration 82/0.", "file": "pr2/round27-local-self-review.json", "file_sha256": "571c3da91ddb53f53dbe681f69f58139d97df4c4b1e77854f528b1f3119da76f", "kind": "pre_review_check", "pr": "PR-2", "prev_sha256": "13885df32c2e0169e65db2ad3d0a8de6cb3a833c4d6a71f5208d52e04363d563", "round": 27, "seq": 290, "source": "afdc461c9011d35913e82bed04942046cd68c4f0", "utc": "2026-11-30T03:39:40+00:00"}
```

SHA-256 `1dc22d18676e00b7f0b412daade00ac5b76d6a6c709807febb199c588768fe5d`

```json
{"budget": "budget mounted-alpha2-melee-pose-20261124: spent 570.15 of 605 min; remaining 34.85 min; entries 1117 (running 0, interrupted 0, unreconciled 0)", "candidate": "715c6c5f614f9ba0a8216a7d744b7f3571b46bed", "dll_mvid": "1128a9e3-88fc-4f7b-bad7-9fac3d0dd006", "dll_sha256": "5957e99c658ff42053c5b7705207054d7d44804dfda511f57a0a17f78fa7e6eb", "kind": "gate", "log": "gate-focused-715c6c5f614f-d43d449b6c4-a2f4999e993-20261130T034646529813Z.log", "log_sha256": "2044302c65176c0a439ed957575508f6bc32753f45e8130b216fae1204eff983", "native_proof": false, "pr": "PR-2", "prev_sha256": "1dc22d18676e00b7f0b412daade00ac5b76d6a6c709807febb199c588768fe5d", "receipt": "gate-focused-715c6c5f614f-d43d449b6c4-a2f4999e993-20261130T034646529813Z.json", "receipt_sha256": "10858487ad9f3152d2647d00c4b29d39f06c31fa30b823e84061df6532a8400f", "result": "pass, 336.0 seconds, unchanged worktree, Fast 4/0 and 29 of 29 focused children", "round": 27, "seq": 291, "utc": "2026-11-30T03:47:14+00:00"}
```

SHA-256 `b204686e19f98f78a34ce8c4437821c658e8cbf6fc7c061572f76b47ff3d996f`

```json
{"candidate": "715c6c5f614f9ba0a8216a7d744b7f3571b46bed", "comment": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7268486044", "controller_status": "ACTIVE", "decision": "changes_required", "envelope_sha256": "0d234a63108153478fa5890f4b957dabc7e61d1dd4b5d20170186d91d1bf0d29", "executions": "PR-2 27 of 40, product child 71 of 73, lifetime 78 of 80, infrastructure 8 of 8, combined 86 of 88", "findings": ["R26-F3 P1 Manticore intake requires a field its Manual producer omits", "R27-F1 P1 Ordinary click and route checks use navmesh elevation for rider sight", "R27-F2 P1 Step bounding discards the waypoint native movement uses for its final snap", "R27-F3 P2 A changed final leg can retain the planned arrival-disc heading", "R27-F4 P2 Post-run readers compare historical wire data directly with migrated state"], "kind": "review", "pending": ["R26-F3", "R27-F1", "R27-F2", "R27-F3", "R27-F4"], "pr": "PR-2", "prev_sha256": "b204686e19f98f78a34ce8c4437821c658e8cbf6fc7c061572f76b47ff3d996f", "reason": "resumed: Owner authorization 2026-11-29 increases the PR-2 cap from 25 to 40 and requires developer self-review and a check-in if substantive progress stalls; formal review stays with the enrolled Claude session.", "rejected": ["R26-F3"], "round": 27, "selected_amendment": 1, "seq": 292, "utc": "2026-11-30T04:07:34+00:00", "verified": ["R26-F1", "R26-F2", "R26-F4"]}
```

SHA-256 `b0f4f3dac4e3e15164fc6567918ac2f30f414b828ba9e15ccb5f2088d3427748`

```json
{"authority": "Owner authorized one additional PR #70 review while preserving both PR-6 integration reviews", "authorizing_text": "Authorize one additional PR #70 review", "kind": "owner_instruction", "pr": "PR-2", "pr2_cap": 40, "pr6_reserved": 2, "prev_sha256": "b0f4f3dac4e3e15164fc6567918ac2f30f414b828ba9e15ccb5f2088d3427748", "program_ceilings": {"child": 74, "combined": 89, "infrastructure": 8, "lifetime": 81}, "round": 28, "seq": 293, "used": {"child": 71, "combined": 86, "infrastructure": 8, "lifetime": 78, "pr2": 27}, "utc": "2026-11-30T04:08:20+00:00"}
```

SHA-256 `23b7df98e93ac8728c6d091330ce2012e1c7dbff4bb127dbe56893ea3c1df169`

```json
{"authorized_minutes": 625, "budget_id": "mounted-alpha2-melee-pose-20261124", "kind": "budget_adjustment", "owner_text": "Take as much time as you need", "pr": "PR-2", "prev_sha256": "23b7df98e93ac8728c6d091330ce2012e1c7dbff4bb127dbe56893ea3c1df169", "prior_minutes": 605, "remaining_minutes": 49.82, "round": 28, "scope": "Metered round-28 self-review and guarded gate, preserving time for PR-6 integration, offline packaging and gates", "seq": 294, "spent_minutes": 575.18, "utc": "2026-11-30T04:24:02+00:00"}
```

SHA-256 `7ba28930f94032f479ca7bd6303f96c220d2fd95e1a98bfbbb04f83f17447865`

```json
{"budget": "43.58 min of 625 before guarded Fast gate", "candidate": "records commit following source", "checks": "Installed approach 98/0; connected 622/0 and linked 637/0; actual source 60/0; repeated post-run 33/0; Manticore full fixture 83/0 and exact post-run selection 13/0.", "file": "pr2/round28-local-self-review.json", "file_sha256": "c607654215b8f57fbcac68e6d35869feb35f5a965338715f944af20773043196", "kind": "pre_review_check", "pr": "PR-2", "prev_sha256": "7ba28930f94032f479ca7bd6303f96c220d2fd95e1a98bfbbb04f83f17447865", "round": 28, "seq": 295, "source": "5ae1b056cb5c116da39c8ec5c3e89f947fc2bedf", "utc": "2026-11-30T04:26:13+00:00"}
```

SHA-256 `0e220b6390502fdb2285c5222b54aa1bbaa80d64c80791e73e4e651aff60528e`

```json
{"budget": "37.93 of 625 minutes remaining", "candidate": "294f5ca563674d6e2d95bb1176819d9487031285", "dll_mvid": "59a169b4-a730-47b8-abff-47a0c60ab590", "dll_sha256": "eef786b215c28636d02d2f88a644bce83a372ab4be324f1ed9bb10f29e8896c2", "kind": "gate", "log": "gate-focused-294f5ca56367-d43d449b6c4-a2f4999e993-20261130T043237386081Z.log", "log_sha256": "90a40195609eb6686d92465bab3958ccab91293c596d093b4ebccae736c3d565", "native_proof": false, "pr": "PR-2", "prev_sha256": "0e220b6390502fdb2285c5222b54aa1bbaa80d64c80791e73e4e651aff60528e", "receipt": "gate-focused-294f5ca56367-d43d449b6c4-a2f4999e993-20261130T043237386081Z.json", "receipt_sha256": "a394a1543056e6f9b11717e3bb26a2b4f82e4ba0115331d01021f79463960976", "result": "pass, 339.6 seconds, unchanged worktree, Fast 4/0 and 31 of 31 focused children", "round": 28, "seq": 296, "utc": "2026-11-30T04:32:59+00:00"}
```

SHA-256 `5a074163857bf7388c478027451effb591a95c2006f0c042418e744381f428cf`

```json
{"candidate": "294f5ca563674d6e2d95bb1176819d9487031285", "comment": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7269130878", "controller_status": "ACTIVE", "decision": "changes_required", "envelope_sha256": "817f151540b72b3280d3c59726f43db5aa314e0db4750de812745b10d1ff161c", "executions": "PR-2 28 of 40, product child 72 of 74, lifetime 79 of 81, infrastructure 8 of 8, combined 87 of 89", "findings": ["R27-F4 P2 Checkpoint cold loads still compare a historical archive directly with its restoration", "R28-F1 P1 The common first-debit route check drops the cached steering waypoint", "R28-F2 P1 A projected navigation start can admit a zero-metre approach from the wrong height", "R28-F3 P2 An unchanged truncated path can reuse the wrong source heading or segment", "R28-F4 P2 Combat cold observation requires the input archive to use the consumer’s writer", "R28-F5 P2 The installed operands for waypoint-plane completion remain unverified"], "kind": "review", "pending": ["R27-F4", "R28-F1", "R28-F2", "R28-F3", "R28-F4", "R28-F5"], "pr": "PR-2", "prev_sha256": "5a074163857bf7388c478027451effb591a95c2006f0c042418e744381f428cf", "reason": "resumed: Owner authorization 2026-11-29 increases the PR-2 cap from 25 to 40 and requires developer self-review and a check-in if substantive progress stalls; formal review stays with the enrolled Claude session.", "rejected": ["R27-F4"], "round": 28, "selected_amendment": 1, "seq": 297, "utc": "2026-11-30T04:51:03+00:00", "verified": ["R26-F3", "R27-F1", "R27-F2", "R27-F3"]}
```

SHA-256 `62afe3df08e179ecc871f627d4c14b2ec4b88d828ead244ba8dbd030be6ed2ce`

```json
{"candidate": "294f5ca563674d6e2d95bb1176819d9487031285", "controller_status": "ACTIVE", "decision": "Await owner direction before another correction and formal review", "kind": "operator_check_in", "pr": "PR-2", "pr6_integration_started": false, "pr6_reviews_reserved": 2, "prev_sha256": "62afe3df08e179ecc871f627d4c14b2ec4b88d828ead244ba8dbd030be6ed2ce", "reason": "The last three reviews left four, five and six blocking findings despite verifying prior corrections. The only additional PR-2 formal execution authorized by the owner has been used. No round-29 work or submission has begun.", "review_comment": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7269130878", "round": 28, "seq": 298, "utc": "2026-11-30T04:51:53+00:00", "validation_minutes_remaining": 37.93}
```

SHA-256 `5b6d6632208e72520c42996c7ee5bc65882d5acd9197614dbc43ff2ea48a97a8`

```json
{"arithmetic": "72+12+2=86; 79+12+2=93; 8 unchanged; 93+8=101. Spent figures match seq 297. No resume; status ACTIVE and no stop.", "authority": "Owner authorized combined audit and responsible use of the remaining PR-2 allocation", "file": "owner-continuations/owner-continuation-2026-11-30-combined-audit.md", "file_sha256": "1c52096f6c1748acba6052cab932c114fcaa0162b7c95b458240956d6d810601", "kind": "owner_instruction", "pr": "PR-2", "pr2_cap": 40, "pr6_reserved": 2, "prev_sha256": "5b6d6632208e72520c42996c7ee5bc65882d5acd9197614dbc43ff2ea48a97a8", "program_ceilings": {"child": 86, "combined": 101, "infrastructure": 8, "lifetime": 93}, "round": 29, "seq": 299, "used": {"child": 72, "combined": 87, "infrastructure": 8, "lifetime": 79, "pr2": 28}, "utc": "2026-11-30T12:16:35+00:00"}
```

SHA-256 `6c9e172cb09d40da610a5104408a96ea59d8f68241d201fc8416d2fb1f5b9824`

```json
{"authorized_minutes": 645, "budget_id": "mounted-alpha2-melee-pose-20261124", "file": "../owner-continuations/owner-continuation-2026-11-30-combined-audit.md", "kind": "budget_adjustment", "pr": "PR-2", "prev_sha256": "6c9e172cb09d40da610a5104408a96ea59d8f68241d201fc8416d2fb1f5b9824", "prior_minutes": 625, "remaining_minutes": 53.15, "round": 29, "scope": "Owner follow-up section 6: final focused combined audit, required guarded gate, integration composition, packaging and both reserved review gates.", "seq": 300, "spent_minutes": 591.85, "utc": "2026-11-30T12:33:51+00:00"}
```

SHA-256 `0020c676a755938d1d2f3102ca92da8375d24242df775d7999d77537f328f5b6`

```json
{"candidate": "records commit following source", "checks": "Installed approach 99/0; connected 634/0 and linked 649/0; selected current-writer reader 152/0; actual C# intake 63/0; guarded source and copy 344/0; controlled area reader 73/0.", "file": "pr2/round29-local-self-review.json", "file_sha256": "a1f7dec462ae39c6bb06849296a4207893622435952f9e65693115630e605098", "kind": "pre_review_check", "pr": "PR-2", "prev_sha256": "0020c676a755938d1d2f3102ca92da8375d24242df775d7999d77537f328f5b6", "round": 29, "seq": 301, "source": "e82e248ec3550f495d54d3d1e4973fd932bc9b28", "utc": "2026-11-30T12:39:56+00:00"}
```

SHA-256 `d55d430f6a29e10eb8112e17d2f530b3807d2cc25cc257cccd732d5da59d8dcb`

```json
{"budget": "43.37 of 645 minutes remaining", "candidate": "cee5da15a33129f24458d403ba3f88bd61e11fa1", "dll_mvid": "2c25aba1-6d4b-4475-b6f0-c72dfe9dfad7", "dll_sha256": "c1d2bbee88f93bddfff297c1d4bd65118b10f23c49fb44485857b4f56d378de7", "kind": "gate", "log": "gate-focused-cee5da15a331-d43d449b6c4-a2f4999e993-20261130T124810646840Z.log", "log_sha256": "3f92d2c657db53ac7642e5f2fd15d5e9ca9d936a9080ac1083b73a111c2af8df", "native_proof": false, "pr": "PR-2", "prev_sha256": "d55d430f6a29e10eb8112e17d2f530b3807d2cc25cc257cccd732d5da59d8dcb", "receipt": "gate-focused-cee5da15a331-d43d449b6c4-a2f4999e993-20261130T124810646840Z.json", "receipt_sha256": "5f8f6e743e2444549934770fc8a583a8a29054bd9ebc8f9e5b5234ad94e620d9", "result": "pass, 439.2 seconds, unchanged worktree, Fast 4/0 and 32 of 32 focused children", "round": 29, "seq": 302, "utc": "2026-11-30T12:48:25+00:00"}
```

SHA-256 `1278e499002e001821ff89931c433581d8bd5b900fe4a1b796dc5604cca89b0c`

```json
{"candidate": "cee5da15a33129f24458d403ba3f88bd61e11fa1", "comment": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7279489282", "controller_status": "ACTIVE", "decision": "changes_required", "envelope_sha256": "859eb49e15ee3019fb254af7e9f840c9d782e26e8cd0dd85c6b7ac557d2062ed", "executions": "PR-2 29 of 40, product child 73 of 86, lifetime 80 of 93, infrastructure 8 of 8, combined 88 of 101", "findings": ["R29-F1 P1 Final-leg validation can skip the native settlement point and overprice the snap", "R29-F2 P2 An unchanged truncated diagonal still tests sight at source-chord positions", "R29-F3 P2 Click admission and first debit price the same delivered route differently", "R29-F4 P1 Positive-distance sight on overlapping surfaces has no matching movement observation", "R29-F5 P2 Two Quick-save fault controls pass in an earlier validator"], "kind": "review", "pending": ["R29-F1", "R29-F2", "R29-F3", "R29-F4", "R29-F5"], "pr": "PR-2", "prev_sha256": "1278e499002e001821ff89931c433581d8bd5b900fe4a1b796dc5604cca89b0c", "reason": "resumed: Owner authorization 2026-11-29 increases the PR-2 cap from 25 to 40 and requires developer self-review and a check-in if substantive progress stalls; formal review stays with the enrolled Claude session.", "rejected": [], "round": 29, "selected_amendment": 1, "seq": 303, "utc": "2026-11-30T13:12:02+00:00", "verified": ["R27-F4", "R28-F1", "R28-F2", "R28-F3", "R28-F4", "R28-F5"]}
```

SHA-256 `f026a010b837db7306210582d3628b247ceedbf5ab0e4323360bc0ac803d476b`

```json
{"checks": "Release build and source 153/0, installed approach 100/0, lifecycle 114/0, connected path 644/0, selected current-writer readers 152/0.", "file": "pr2/round30-local-self-review.json", "file_sha256": "bf7299667dc06625c428dc1e0d19dcad348041b26540a7324ee01a8e0451208b", "kind": "pre_review_check", "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "f026a010b837db7306210582d3628b247ceedbf5ab0e4323360bc0ac803d476b", "round": 30, "seq": 304, "source": "269d3e7c253c106bb32e20ac527ece09178b0130", "utc": "2026-11-30T13:28:50+00:00"}
```

SHA-256 `3b236a9032337cce2541b00f5cb12564a340694423fb37d315e10f646dd4e9f7`

```json
{"budget_id": "mounted-alpha2-melee-pose-20261124", "candidate": "5f977afdc2469332f3b50d2f75aa3e49cf5a8a98", "dll_mvid": "5f475749-f0cd-46f7-a146-3c007ada2e9d", "dll_sha256": "761f3c3134e9f727752cd6362b2e56218c9035a5e4422f3457384d9970c11131", "kind": "gate", "log": "gate-focused-5f977afdc246-d43d449b6c4-a2f4999e993-20261130T134111620507Z.log", "log_sha256": "f3ac8f89c80693b069824dd7b23956245c29e2b1d9c7815896c8aa419b448d15", "native_proof": false, "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "3b236a9032337cce2541b00f5cb12564a340694423fb37d315e10f646dd4e9f7", "receipt": "gate-focused-5f977afdc246-d43d449b6c4-a2f4999e993-20261130T134111620507Z.json", "receipt_sha256": "78c8bf427ec965e9debd2b98f02147a7c4d36758a380bd17ad17d524ab6b3a80", "result": "pass, 684.7 seconds, unchanged, Fast 4/0 and 32 of 32 focused children", "round": 30, "seq": 305, "utc": "2026-11-30T13:41:20+00:00"}
```

SHA-256 `dd97d49906399fd0ba6240255af0cbae9081a803be08c55f4cbaf0930c21027d`

```json
{"candidate": "5f977afdc2469332f3b50d2f75aa3e49cf5a8a98", "comment": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7280643108", "controller_status": "ACTIVE", "decision": "changes_required", "envelope_sha256": "94b712c13dae0a26233dae60688bd759ee3b61e6e2e31eb200c7ecf8382c8047", "executions": "PR-2 30 of 40, product child 74 of 86, lifetime 81 of 93, infrastructure 8 of 8, combined 89 of 101", "findings": ["R29-F1 P2 Final-leg rounding can still put a straight snap on the wrong side of the grant", "R30-F1 P1 First-segment sight can exclude both a legal final snap and a walkable incline", "R30-F2 P2 The source-arc cutoff can discard an affordable grid centre before pricing it", "R30-F3 P2 A tolerated penultimate-waypoint change drops established arrival samples", "R30-F4 P2 The connected mover can start on a different waypoint from the installed mover"], "kind": "review", "pending": ["R29-F1", "R30-F1", "R30-F2", "R30-F3", "R30-F4"], "pr": "PR-2", "prev_sha256": "dd97d49906399fd0ba6240255af0cbae9081a803be08c55f4cbaf0930c21027d", "reason": "resumed: Owner authorization 2026-11-29 increases the PR-2 cap from 25 to 40 and requires developer self-review and a check-in if substantive progress stalls; formal review stays with the enrolled Claude session.", "rejected": ["R29-F1"], "round": 30, "selected_amendment": 1, "seq": 306, "utc": "2026-11-30T13:58:48+00:00", "verified": ["R29-F2", "R29-F3", "R29-F4", "R29-F5"]}
```

SHA-256 `c37af9860fd48bdfd3a12d8d4772abb9968b14c0581abbb1744d824775be347a`

```json
{"candidate": "5f977afdc2469332f3b50d2f75aa3e49cf5a8a98", "controller_status": "ACTIVE", "decision": "Stop voluntarily and check in before round 31 under the owner convergence instruction.", "file": "pr2/round30-operator-check-in.md", "file_sha256": "69370b4a7eb24619c7543001951c550ee3aebfceeb50c946840a9eb049d41f3e", "kind": "operator_check_in", "pending": ["R29-F1", "R30-F1", "R30-F2", "R30-F3", "R30-F4"], "pr": "PR-2", "pr6_integration_started": false, "pr6_reviews_reserved": 2, "prev_sha256": "c37af9860fd48bdfd3a12d8d4772abb9968b14c0581abbb1744d824775be347a", "reason": "Four preceding fixes verified with one rejected, and five movement blockers remain. The established single-tick ground query does not establish the later incoming position on an incline. The exact cost, changed-tail samples and native initial cursor still require closure.", "review_comment": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7280643108", "round": 30, "seq": 307, "utc": "2026-11-30T13:59:52+00:00", "validation_minutes_remaining": 29.53}
```

SHA-256 `365cf9844695edfd678179c1e0c63db59b132be5f972bb7c95341d679a2e34f1`

```json
{"amendment_revision": 2, "amendment_sha256": "05ee06021506b628287a0bb2ce239c61bc79287f29a11bae861fbb44f63358f1", "authorization": "Narrow prospective terrain estimate for ordinary movement, exact imminent stops and existing remaining grant, geometry, cursor and sampling corrections.", "candidate": "5f977afdc2469332f3b50d2f75aa3e49cf5a8a98", "file": "owner-continuations/owner-continuation-2026-11-30-terrain-planning.md", "file_sha256": "f10c481a919c6bbe6e1bb43c2d2f00eb59bb57b0af595ca39bed1c597cd8b5e3", "kind": "owner_instruction", "pr": "PR-2", "pr2_cap": 40, "pr6_reserved": 2, "prev_sha256": "365cf9844695edfd678179c1e0c63db59b132be5f972bb7c95341d679a2e34f1", "round": 31, "seq": 308, "utc": "2026-11-30T14:59:52+00:00"}
```

SHA-256 `e65f0e5474d47c7a17f6635e33d67af4d78c5fe232aa6613e8dcc20747ae4b02`

```json
{"authorized_minutes": 665, "budget_id": "mounted-alpha2-melee-pose-20261124", "file": "../owner-continuations/owner-continuation-2026-11-30-terrain-planning.md", "kind": "budget_adjustment", "pr": "PR-2", "prev_sha256": "e65f0e5474d47c7a17f6635e33d67af4d78c5fe232aa6613e8dcc20747ae4b02", "prior_minutes": 645, "round": 31, "scope": "Owner section 7. One guarded Fast on the corrected movement candidate, plus accepted-source PR-6 composition checks, private-alpha packaging and its reserved gate. Recent PR-2 gate took 684.7 seconds, leaving less than the forecast integration requirement at the current allowance.", "seq": 309, "summary": {"AllowanceMinutes": 665.0, "BudgetId": "mounted-alpha2-melee-pose-20261124", "Entries": 1172, "Exhausted": false, "InterruptedEntries": 0, "RemainingMinutes": 49.1, "RemainingSeconds": 2946, "RunningEntries": 0, "SpentMinutes": 615.9, "UnreconciledEntries": 0}, "utc": "2026-11-30T15:13:57+00:00"}
```

SHA-256 `cdcef26e238963fd76d5576d68ac87ccf4fa08f6ea470fa4fcb382200f9fc74a`

```json
{"checks": "Source 153/0, installed approach 101/0, lifecycle 114/0, and final connected harness 659/0. Release build passed. Known persistence tests remain selected by the guarded gate.", "file": "pr2/round31-local-self-review.json", "file_sha256": "7c8670732e0ec4ca3c2a03fa11fb4a0a04f4ce6c97f22123bc8aebffab22ec9f", "kind": "pre_review_check", "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "cdcef26e238963fd76d5576d68ac87ccf4fa08f6ea470fa4fcb382200f9fc74a", "round": 31, "seq": 310, "source": "a1e2dc7d6b1ac4e94820f9e136c3a1b385339d89", "utc": "2026-11-30T15:16:33+00:00"}
```

SHA-256 `9efb306cd5457c814d49e641b0064ef76a0b78e3fb80e06c7770bc0d7c91cc2c`

## Round 31 decision and round 32 developer checkpoint

```json
{"budget_id": "mounted-alpha2-melee-pose-20261124", "candidate": "6f5904168d9e2c86bc929d5bafb049f81214c15a", "dll_mvid": "b716f91b-1255-4788-bccf-5af05f441b02", "dll_sha256": "b44c4a2f845530c7cb57b914ad19045dd9caf9b6b9ff7f15e1ce90fa7ad15b6a", "kind": "gate", "log": "gate-focused-6f5904168d9e-d43d449b6c4-a2f4999e993-20261130T152652156989Z.log", "log_sha256": "a79a458f062148ec8576e04cd735dfd0c9a354fbbcbafd3f6c9bfebd2d0feab6", "native_proof": false, "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "9efb306cd5457c814d49e641b0064ef76a0b78e3fb80e06c7770bc0d7c91cc2c", "receipt": "gate-focused-6f5904168d9e-d43d449b6c4-a2f4999e993-20261130T152652156989Z.json", "receipt_sha256": "14aaa5561c6726a629125befaff63843c81f6912968c35a031087a92eccdd979", "result": "pass, 600.8 seconds, unchanged, Fast 4/0 and 32 of 32 focused children", "round": 31, "seq": 311, "utc": "2026-11-30T15:27:02+00:00"}
```

SHA-256 `560a243c090820c14de54f9002cbfb216c19cf9de3d94b4a4799d3e9b7ac8b5a`

```json
{"candidate": "6f5904168d9e2c86bc929d5bafb049f81214c15a", "comment": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7283513300", "controller_status": "ACTIVE", "decision": "changes_required", "envelope_sha256": "5be1fbdb30f28e14885715faca494433da4ae4b6a3ac868faecbbb8485b8d7dc", "executions": "PR-2 31 of 40, product child 75 of 86, lifetime 82 of 93, infrastructure 8 of 8, combined 90 of 101", "findings": ["R30-F1 P1 Restricted discovery can still miss a reachable upper-floor snap", "R31-F1 P1 Truncating before a snapped start can reverse the completion plane", "R31-F2 P1 A provisional direct route can suppress a proven flank", "R31-F3 P1 The first-debit terrain flag conflates elevation uncertainty and failed arrival geometry", "R31-F4 P1 A fresh same-target request can retire the old order before qualification", "R31-F5 P2 An ordinary terrain candidate inherits the restricted tick's idle-mount rule", "R31-F6 P2 Coincident future waypoints are tested at the mount's current pose"], "kind": "review", "pending": ["R30-F1", "R31-F1", "R31-F2", "R31-F3", "R31-F4", "R31-F5", "R31-F6"], "pr": "PR-2", "prev_sha256": "560a243c090820c14de54f9002cbfb216c19cf9de3d94b4a4799d3e9b7ac8b5a", "reason": "resumed: Owner authorized the narrow future ordinary terrain sight boundary in section 2 after round 30. Same foreground enrollment and cap.", "rejected": ["R30-F1"], "round": 31, "selected_amendment": 2, "seq": 312, "utc": "2026-11-30T15:45:10+00:00", "verified": ["R29-F1", "R30-F2", "R30-F3", "R30-F4"]}
```

SHA-256 `040ddf6c98de4921bd9468bd0e1b3dcca49f2b42cdece279a1856e2e8403cb98`

```json
{"amendment_revision": 2, "candidate": "6f5904168d9e2c86bc929d5bafb049f81214c15a", "controller_status": "ACTIVE", "decision": "Voluntary check-in before a further formal review under the owner convergence instruction.", "file": "pr2/round31-operator-check-in.md", "file_sha256": "dc68fc93706c667439a09c1d6ff4c7187880feca907f90ce69127d1fbeaf280b", "kind": "operator_check_in", "pending": ["R30-F1", "R31-F1", "R31-F2", "R31-F3", "R31-F4", "R31-F5", "R31-F6"], "pr": "PR-2", "pr6_integration_started": false, "pr6_reviews_reserved": 2, "prev_sha256": "040ddf6c98de4921bd9468bd0e1b3dcca49f2b42cdece279a1856e2e8403cb98", "reason": "Four previous fixes verified, but the revised imminent-stop boundary remains unresolved and the blocking count increased from five to seven. Native displacement and prior order protection have five P1 findings across route selection and ownership.", "review_comment": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7283513300", "round": 31, "seq": 313, "utc": "2026-11-30T15:46:00+00:00", "validation_minutes_remaining": 37.42}
```

SHA-256 `99df7f7b1bd54da5f5eb2772e92f7e8a534ce286fe53a729b92700e4a2083486`

```json
{"amendment_revision": 2, "candidate": "6f5904168d9e2c86bc929d5bafb049f81214c15a", "controller_status": "ACTIVE", "decision": "Owner closed the voluntary check-in and authorized a coherent correction and subsequent ready submissions under both existing amendments.", "file": "owner-continuations/owner-continuation-2026-11-30-round31-check-in.md", "file_sha256": "fbdd9a1d62775b5aaa675aee9730e598a6732e730672eef17a731ab9859ff15e", "kind": "owner_continuation", "pr": "PR-2", "pr6_reviews_reserved": 2, "prev_sha256": "99df7f7b1bd54da5f5eb2772e92f7e8a534ce286fe53a729b92700e4a2083486", "review_cap": 40, "reviews_used": 31, "round": 31, "seq": 314, "utc": "2026-11-30T18:03:43+00:00"}
```

SHA-256 `d3d4f3beef9b107f739c64ed2eb2ede2b8744a2cd23eee0e4f852a9c066a0d92`

```json
{"checks": "All seven connected dispositions checked. Exact baseline 665/12, corrected checkpoint 677/0. Gate follows on exact candidate.", "file": "pr2/round32-local-self-review.json", "file_sha256": "735fb6d39d46650f21305fb2ad711fd23cd33d7fb22b6df5f816dbb2402ecf4a", "kind": "pre_review_check", "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "d3d4f3beef9b107f739c64ed2eb2ede2b8744a2cd23eee0e4f852a9c066a0d92", "round": 32, "seq": 315, "source": "4bed0acd5db46d47e32486fe27c458b272b4b5f0", "utc": "2026-11-30T18:17:18+00:00"}
```

SHA-256 `55b5ce39e482daccc16d7b4ee6589c0e5eacbf200c9292f6773b569145aa2829`

## Round 32 decision and round 33 developer checkpoint

```json
{"budget_id": "mounted-alpha2-melee-pose-20261124", "candidate": "d8253d4d1d5bfb7bff72f3974c124350db9c0b3a", "dll_mvid": "fa0a5925-b364-4107-a6e7-f19cddf04dfb", "dll_sha256": "7d290384afbd89945ae6d11cfc80a191d4094a5e2ce7acb8ceef95fecdc1ba9c", "kind": "gate", "log": "gate-focused-d8253d4d1d5b-d43d449b6c4-a2f4999e993-20261130T182712257275Z.log", "log_sha256": "066f638c9026a916f27bb3e5c08acfa14db0c044c1425b0aab828298ecd1312a", "native_proof": false, "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "55b5ce39e482daccc16d7b4ee6589c0e5eacbf200c9292f6773b569145aa2829", "receipt": "gate-focused-d8253d4d1d5b-d43d449b6c4-a2f4999e993-20261130T182712257275Z.json", "receipt_sha256": "c8b51b38169e69f6b62fc51293ff988e93115af3627e4d605e775758080ff99d", "result": "pass, 571.7 seconds, unchanged, Fast 4/0 and 32 of 32 focused children", "round": 32, "seq": 316, "utc": "2026-11-30T18:27:49+00:00"}
```

SHA-256 `83ac70c7df19ec46bded789bb7a8bdaa9785cd63856be5c57af9ead0123e03f7`

```json
{"candidate": "d8253d4d1d5bfb7bff72f3974c124350db9c0b3a", "comment": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7288315212", "controller_status": "BLOCKED", "decision": "changes_required", "envelope_sha256": "dac34c08e1dffa77c700e3da06eeba852409749017e0214092c510017122f6d9", "executions": "PR-2 32 of 40, product child 76 of 86, lifetime 83 of 93, infrastructure 8 of 8, combined 91 of 101", "findings": ["R30-F1 P1 The terrain precheck can discard an established upper-floor stop", "R32-F1 P1 An oblique carrier plane can snap a turning mount early", "R32-F2 P1 Restricted route selection can prefer an unreachable opening over an executable stop", "R32-F3 P1 Ordinary discovery keeps a blind endpoint beyond a usable lower-floor opening", "R32-F4 P2 A stale exact-stop flag overrides a newly proven ordinary route", "R32-F5 P1 A restricted terrain carrier can lose correspondence with its qualified route"], "kind": "child_stop", "pending": ["R30-F1", "R32-F1", "R32-F2", "R32-F3", "R32-F4", "R32-F5"], "pr": "PR-2", "prev_sha256": "83ac70c7df19ec46bded789bb7a8bdaa9785cd63856be5c57af9ead0123e03f7", "reason": "no progress: R30-F1 open for 3 consecutive reviews", "rejected": ["R30-F1"], "round": 32, "selected_amendment": 2, "seq": 317, "utc": "2026-11-30T18:46:06+00:00", "verified": ["R31-F1", "R31-F2", "R31-F3", "R31-F4", "R31-F5", "R31-F6"]}
```

SHA-256 `85362c4fb5c83e370011e783bbc52ece846f13c4d5ca808285325231af761e31`

```json
{"amendment_revision": 2, "amendment_sha256": "05ee06021506b628287a0bb2ce239c61bc79287f29a11bae861fbb44f63358f1", "candidate": "d8253d4d1d5bfb7bff72f3974c124350db9c0b3a", "controller_status": "ACTIVE", "file": "owner-continuations/owner-continuation-2026-11-30-round32-resume.md", "file_sha256": "cde8bc827844d92017bfceaa71910d2320123efdab8d469022ad9e3593ed3c06", "kind": "owner_authorized_resume", "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "85362c4fb5c83e370011e783bbc52ece846f13c4d5ca808285325231af761e31", "prior_reason": "no progress: R30-F1 open for 3 consecutive reviews", "reason": "Owner explicitly authorized foreground resume of round-32 no-progress stop on d8253d4d under amendment revision 2 and the unchanged 40-review cap.", "resume_evidence": "pr2/round33-resume-command.json", "resume_sha256": "53efdcb922fc8f2883e6c663484945611d437c28d265b6cd62acd91b16298fa8", "review_cap": 40, "reviews_used": 32, "round": 32, "seq": 318, "utc": "2026-12-01T04:15:19+00:00"}
```

SHA-256 `d7802a63f502b2a4fc66a062b8d35ca938f5e2b43fcf6c19860731864a11fde2`

```json
{"authorized_minutes": 685, "budget_id": "mounted-alpha2-melee-pose-20261124", "file": "../owner-continuations/owner-continuation-2026-11-30-round32-resume.md", "kind": "budget_adjustment", "pr": "PR-2", "prev_sha256": "d7802a63f502b2a4fc66a062b8d35ca938f5e2b43fcf6c19860731864a11fde2", "prior_minutes": 665, "round": 33, "scope": "Owner round-32 resume sections 5 and 6 retain the established 20-minute allowance authority. Recent PR-2 gate took 571.7 seconds. Its repeat on the changed source plus 20–25 minutes for accepted-source PR-6 composition checks, package identity and its reserved gate exceeds the 27.1-minute remaining allowance.", "seq": 319, "summary": {"AllowanceMinutes": 685.0, "BudgetId": "mounted-alpha2-melee-pose-20261124", "Entries": 1187, "Exhausted": false, "InterruptedEntries": 0, "RemainingMinutes": 47.02, "RemainingSeconds": 2821, "RunningEntries": 0, "SpentMinutes": 637.99, "UnreconciledEntries": 0}, "utc": "2026-12-01T04:24:18+00:00"}
```

SHA-256 `810cc7b784c8a50bb1ffc1ef7e43dea10b84dd27c25d05d3fa0902058e4d28a1`

```json
{"checks": "Same fixture on baseline 680/8. Corrected 688/0. Six findings plus matched controls and live delivery checks.", "file": "pr2/round33-local-self-review.json", "file_sha256": "41fa5e8fd0752c28d59f6553bec066dc793c5fdd09ccb4e45e47a01d496e08d4", "kind": "pre_review_check", "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "810cc7b784c8a50bb1ffc1ef7e43dea10b84dd27c25d05d3fa0902058e4d28a1", "round": 33, "seq": 320, "source": "a8d306e574c0fe26c4ba45fc8ce3cb2a7a14f860", "utc": "2026-12-01T04:28:16+00:00"}
```

SHA-256 `df7961d2ab5924287df07d61209d837246398dd4cdd207f5b6585b7178fd2751`

## Round 33 decision and round 34 developer checkpoint

```json
{"budget_id": "mounted-alpha2-melee-pose-20261124", "candidate": "50575bc6a80e52cef05c1c00ade9a2cab5be447c", "duration_s": 63.9, "formal_review_used": false, "kind": "gate", "log": "gate-focused-50575bc6a80e-d43d449b6c4-a2f4999e993-20261201T042931721243Z.log", "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "df7961d2ab5924287df07d61209d837246398dd4cdd207f5b6585b7178fd2751", "result": "failed unchanged Fast source validation at the existing helper termination-propagation guard", "round": 33, "seq": 321, "utc": "2026-12-01T04:30:17+00:00"}
```

SHA-256 `b45cb79b8e9dc9aec02e95fad8cb1f230dfd508be528e7e9173a3d23f97713f1`

```json
{"budget_id": "mounted-alpha2-melee-pose-20261124", "candidate": "70d644f5f76ac563732eddc5a481b12d339acdf3", "duration_s": 436.7, "formal_review_used": false, "kind": "gate", "log": "gate-focused-70d644f5f76a-d43d449b6c4-a2f4999e993-20261201T043810978234Z.log", "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "b45cb79b8e9dc9aec02e95fad8cb1f230dfd508be528e7e9173a3d23f97713f1", "result": "failed unchanged focused run on direct call-count assertion after introducing shared route qualifier", "round": 33, "seq": 322, "utc": "2026-12-01T04:38:55+00:00"}
```

SHA-256 `7bcee5d4854dc74ca5d0561f70d140e756fa63b5f2b5ed8926ef4c6dfd588408`

```json
{"budget_id": "mounted-alpha2-melee-pose-20261124", "candidate": "417a328c7c76a9dadfac735975acc267d7d51bc0", "dll_mvid": "9573cd4f-aafa-427d-b03c-74e976e402b7", "dll_sha256": "36fbcd9d35a3d1f176104ca874d8f51dba09981f09311568f1f93d5bb8536197", "kind": "gate", "log": "gate-focused-417a328c7c76-d43d449b6c4-a2f4999e993-20261201T045104098693Z.log", "log_sha256": "646de391b2b25d9659fcbef4299ff7c7f09ddf610202b57eab1c9eee61a3debc", "native_proof": false, "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "7bcee5d4854dc74ca5d0561f70d140e756fa63b5f2b5ed8926ef4c6dfd588408", "receipt": "gate-focused-417a328c7c76-d43d449b6c4-a2f4999e993-20261201T045104098693Z.json", "receipt_sha256": "88dd01a5558818fc59d6350db294945a08790cc7dd0e213e8f74375593bca119", "result": "pass, 673.9 seconds, unchanged, Fast 4/0 and 32 of 32 focused children", "round": 33, "seq": 323, "utc": "2026-12-01T04:51:13+00:00"}
```

SHA-256 `18d645a4e87de4cc4cef5fd87b4ec133f76a8cad84f4ecc0790a11ccbd912042`

```json
{"candidate": "417a328c7c76a9dadfac735975acc267d7d51bc0", "comment": "https://github.com/howardreith/KingmakerMountedCombat/pull/70#issuecomment-7301461727", "controller_status": "ACTIVE", "decision": "changes_required", "envelope_sha256": "7a496ec1b9017ee098d5e8cf62bcb99d1e86e3f85e1d7b6dc206a125ff8ec8f9", "executions": "PR-2 33 of 40, product child 77 of 86, lifetime 84 of 93, infrastructure 8 of 8, combined 92 of 101", "findings": ["R32-F1 P1 The delivered terminal plane can still snap a turning mount early", "R32-F2 P1 One preferred arrival radius still hides an executable restricted stop", "R32-F3 P1 Lower-floor discovery assumes the mount travels straight toward the endpoint", "R33-F1 P1 A blind provisional direct route masks an ordinary provisional flank", "R33-F2 P1 The alternative screen uses steering state that replacement changes", "R33-F3 P1 A queued replacement bypasses current-origin route revalidation", "R33-F4 P2 The replacement tests omit native zero-tick cleanup and strike delivery"], "kind": "review", "pending": ["R32-F1", "R32-F2", "R32-F3", "R33-F1", "R33-F2", "R33-F3", "R33-F4"], "pr": "PR-2", "prev_sha256": "18d645a4e87de4cc4cef5fd87b4ec133f76a8cad84f4ecc0790a11ccbd912042", "reason": "resumed: Owner explicitly authorized foreground resume of round-32 no-progress stop on d8253d4d under amendment revision 2 and the unchanged 40-review cap.", "rejected": ["R32-F1", "R32-F2", "R32-F3"], "round": 33, "selected_amendment": 2, "seq": 324, "utc": "2026-12-01T05:08:51+00:00", "verified": ["R30-F1", "R32-F4", "R32-F5"]}
```

SHA-256 `372c1ee9a6bf644c4ddcbd4cf4826cafccb3750def7925c7f573d967d6b2a0b1`

```json
{"authorized_minutes": 705, "budget_id": "mounted-alpha2-melee-pose-20261124", "file": "../owner-continuations/owner-continuation-2026-11-30-round32-resume.md", "kind": "budget_adjustment", "pr": "PR-2", "prev_sha256": "372c1ee9a6bf644c4ddcbd4cf4826cafccb3750def7925c7f573d967d6b2a0b1", "prior_minutes": 685, "round": 34, "scope": "The authorized program continuation requires one guarded gate on the materially changed round-34 candidate (last pass 673.9 s) and reserves 20–25 minutes for accepted-source PR-6 composition checks, packaging and its required gate. The balance is below their combined estimate.", "seq": 325, "summary": {"AllowanceMinutes": 705.0, "BudgetId": "mounted-alpha2-melee-pose-20261124", "Entries": 1204, "Exhausted": false, "InterruptedEntries": 0, "RemainingMinutes": 46.45, "RemainingSeconds": 2787, "RunningEntries": 0, "SpentMinutes": 658.54, "UnreconciledEntries": 0}, "utc": "2026-12-01T05:21:30+00:00"}
```

SHA-256 `ce8b367b370037025e26e2cd1ec04cf390d78fbb87a9f745e7c85022259fe817`

```json
{"checks": "Matched reviewed baseline 692/9. Corrected connected 701/0. Installed 102/0 preflight. Genuine native execution still pending.", "file": "pr2/round34-local-self-review.json", "file_sha256": "ee06f71b565e79f9850560be2a7867828b94b33375c54fc02d10d06d7d9ae61b", "kind": "pre_review_check", "pr": "PR-2", "pr6_reserved": 2, "prev_sha256": "ce8b367b370037025e26e2cd1ec04cf390d78fbb87a9f745e7c85022259fe817", "round": 34, "seq": 326, "source": "63089317bd460f5d67c06da137f8348ae92d6a59", "utc": "2026-12-01T05:24:54+00:00"}
```

SHA-256 `a6a9153020c3d27ca716f08200d0145ec5239e9edd178b752c2b55eb56f60be9`
