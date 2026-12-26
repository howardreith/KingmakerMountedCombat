# Cavalier owner session preparation · 22 December 2026

**HOLD.** [M1, M2 and M3](SPRINT-08C-PLAY-SHEET.md) await the owner. The worksheet and the offline checks are ready.
There is no supported Kingmaker launch for these steps yet. No human campaign, game process, Steam client, cloud setting, registry,
installed mod or protected save was used for this rehearsal. No owner save was needed even to construct the test cases.

## How to use the preparation

Run the worksheet from the repository root. It prints JSON to the console. Leave off `-Step` for all three.

```powershell
.\scripts\New-CavalierOwnerWorksheet.ps1 -Step M3
```

The [observation contract](../../../scripts/cavalier/cavalier-verdict-contract.json) supplies the prompts and route names.
`ownerOnly` marks seven points for which the contract has no other route. Two more prompts let the owner compare skills
and older campaign state with the separate automated observations. All answers start blank and pending. This worksheet has
its own schema. It cannot be used as a play record.

Developers can exercise the file checks with a focused Windows PowerShell invocation under the selected validation allowance.

```powershell
powershell.exe -NoProfile -NonInteractive -File .\scripts\Test-CavalierOwnerSession.ps1
```

[The test](../../../scripts/Test-CavalierOwnerSession.ps1) accepts no inputs. It creates independent disposable labs under
`obj\cavalier-owner\<random id>` and prints the locations and SHA-256 of the successful session record.
The [read-only checks](../../../scripts/cavalier/CavalierOwnerSession.ps1) verify disjoint roots, the save and Areas paths,
an ordinary Manual copy, Auto slot changes and full tree inventories. They grant no permission to access any real path.

- A test lab contains only generated ZIPs with a single `rehearsal.json` entry, stub installation files, a marker for offline
  cloud evidence and empty directories. The [controller](../../../scripts/cavalier/OwnerSessionRehearsal.ps1) claims the lab
  with an exclusive new lock file, moves the stub installation to backup, verifies it and moves the mock installation into place.
- The writer and reader are [fixed PowerShell children](../../../scripts/cavalier/Invoke-OwnerRehearsalWorker.ps1).
  The controller holds all protected test files with exclusive sharing during each child. The children verify that direct
  read and write opens receive sharing violations. They enumerate only their own input folders. A file hold alone cannot prevent
  listing the parent directory, and this test makes no claim about process isolation on Windows.
- The protected and writable sets have **the same campaign ID and three matching Auto file names**. A fourth, even older
  Auto in the writable folder belongs to another campaign. Four writes replace slots 3, 1, 2, then 3 again. The reader compares
  the actual displaced ZIPs and final inventory against every transition. The writer creates a new Manual. After its process
  exits, the controller makes an ordinary copy in a fresh root. The second process opens only that copy and reads its header.
- The controller quarantines the mock installation, puts back the original and compares the inventories again.
  It checks roots, nested and empty directories, paths, file lengths, last-write times, attributes and SHA-256.
  The independent readback links `session.json` to the lock, requests, observed files, tool and mock candidate hashes,
  process identities, Manual and restoration records. Only successful verification moves `active.lock` to `settled.lock`.
- A fresh test lab injects an extra empty directory into the protected tree during settlement. The controller retains the
  lock and failure evidence and refuses a new claim on that lab. The test also interrupts preparation, exercises rollback,
  rejects missing or online cloud evidence and detects same-size file changes even with the old timestamp.
  These locks are local to the disposable labs. They have no control over ordinary game starts.

## Why the game remains blocked

Local contract inspection used the installed Kingmaker 2.1.7b `Assembly-CSharp.dll`, SHA-256
`3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb`, MVID `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`.
The inspection was limited to startup, save and cloud contracts. No game code or assets are included here.

| Boundary | Finding |
| --- | --- |
| Startup | `GameStarter.StartGameCoroutine` (`0x06000D4B`), state machine `MoveNext` (`0x0600A352`), calls `SaveManager.UpdateSaveListAsync` (`0x0600800E`) at `IL_03B3`. It checks the list again at `IL_06FF` before opening the main menu. |
| Enumeration | The async method assigns the internal path directly from the persistent data root and initializes Steam replication (`0x0600804B`) before the worker enumerates directories and archives. A patch on the path getter alone misses this assignment. |
| Existing guards | [IsolatedCampaignIsolation](../../../src/KingmakerMountedCombat/Diagnostics/IsolatedCampaignIsolation.cs) waits for the earlier enumeration to finish. [NativePersistenceIsolation](../../../src/KingmakerMountedCombat/Integration/NativePersistenceIsolation.cs) redirects the getter (`0x0600800C`), async enumeration, save preparation (`0x06008025`) and Areas (`0x06007F83`) and guards cloud access once bound. The create scenario forces one slot and has a closed write list. |
| Rotation | `GetNextAutoslot` (`0x06008018`) diverts `OnlyOneSave` to Ironman. Otherwise, once the configured Auto slots for that GameId are full, it selects the oldest `SystemSaveTime` among them. Ordinary before-exit and after-entry requests require autosaves enabled. `SaveRoutine` (`0x06008029`) checks save permission and normally checks autosave enablement. |

The [launcher](../../../scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1) uses one already-running Steam client and App 640820.
[Base-game isolation](../../../scripts/runtime/BaseGameIsolation.ps1) controls the mod roster. It does not establish a separate
Windows user profile. No repository-supported alternate profile or isolated game-copy start was found. A late menu redirect,
a differently named save or a second game folder cannot establish that protected saves were unreachable from startup.

## Before human play

1. Qualify a disposable, disconnected environment in which neither Kingmaker nor Steam can list or open any owner save,
   including from startup or on a missing mod. Keep the existing Steam state unchanged. Require current-session offline
   evidence, no synchronization through verified cleanup and a stop for unexpected account, cloud or other prompts.
2. Independently review a dedicated owner mode in the guarded launcher. Preserve package, source, display, lock,
   WhatIf, profile, protected-save, timeout, recovery and exact restoration checks. Bind redirection and cloud guards
   before the first enumeration above. Observe the real paths, enumeration, stash and permission checks throughout
   startup, gameplay and exit. Prove an absent or failed guard cannot expose the owner's profile. Never terminate a human session.
3. Prepare and cold-qualify the disposable fixtures in the play sheet. Keep each master immutable outside writable roots.
   Record provenance, archive validation, version and hashes. Exercise full ordinary Auto slots, an area transition,
   Manual creation and a separate-process load in Kingmaker. Verify every protected surface and prove a failed restoration
   blocks reuse before any ordinary start. Keep the failed evidence.
4. Bind the actual launch and restoration evidence to the owner's notes. M3 must bind both processes and the exact
   Manual transferred between them. Review that evidence path before naming any manual scenario in the contract.
   `manualSession` remains null. No synthetic result supplies an owner observation.

## Focused evidence

Source `46b042e42da3162b29340d437658897da465eb71` in `worktrees\kmc-cav-08-r5-isolation`. The selected meter ran the
command above for `owner5` on the clean commit. **39 offline checks passed in 20.55 seconds.** The actual play reader
refused the synthetic record for each step. No native qualification, build, package, deployment or human acceptance.

- Meter log `analysis-cache/cavalier-weekend-20261218/codex-lead/finish-r5/test-owner5-20261222T034952778Z-42180.log`,
  SHA-256 `71b8ecbc7d4183dddae38ffca28f3aca946dac5104cf5820d3299aa7e8160143`.
- Successful trial `obj\cavalier-owner\1c7edfe12c464644ae1864fb28dc7819`, `session.json` SHA-256
  `48fa8f94aecd79a9fbd66c72fff951075e43de2f0d221502f0adf994bcc4acb6`. Processes 19160 and 62640.
  Both protected snapshots hash to `f507161ddb6bd9721f201fe233f77923f8acebdc423a7234d23ad95741ffcbbc`.
- Failed-cleanup control `93b3b6776de840f89b0e237ee81852dd` and interrupted preparation `01572f238999459fa8bbcfcd9ee9643e`
  are retained under the same parent.
- The first run (`owner1`, 12.30 seconds) refused a discrepancy in the NTFS directory timestamps immediately after fixture
  creation. Its evidence remains under `3df515328aa548d29cea65c8c0de32d2`. The fixture now enumerates its newly created
  directories before the initial snapshot. All timestamp checks remain in force. Intermediate checks passed 29 in 18.44 seconds,
  37 in 17.25 seconds and 39 in 18.17 seconds. Total metered time across five runs was 86.71 seconds.
