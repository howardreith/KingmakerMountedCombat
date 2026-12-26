# Second part of the gate of Sprint 08C (C08C-1), beside Test-CavalierVerdict.ps1 and Test-CavalierVerdictEvidence.ps1: the same complete synthetic set with its
# launches, restoration, played steps and observer corrupted, one at a time. Where a file changes, the ledger's hashes follow it unless the case is the
# hash itself, so that only the content is left to give it away. It writes below its own temporary folder and starts no game, launcher or budget.
[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$LabRoot)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $LabRoot) { $LabRoot = [IO.Path]::GetFullPath((Join-Path $repo '..\..')) }
. (Join-Path $PSScriptRoot 'cavalier\CavalierVerdict.ps1')
. (Join-Path $PSScriptRoot 'cavalier\CavalierVerdictFixture.ps1')
try {
    . $NewSet
    $complete = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -ContractPath $full
    Check ($complete.label -ceq ('VALIDATOR TEST ONLY: ' + $KmcVerdictComplete)) 'the complete synthetic set passes before it is corrupted'
    $one = 'plan/mighty-l11'; $run = Get-RunName $one
    # The launch and its outcome.
    Refuse 'a PASS result file after which the last reader failed' 'the launcher ended it as failed, not as passed' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).status = 'failed' } }
    Refuse 'a launch that still runs' 'its launch is still "running"' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).status = 'running' } }
    Refuse 'a pass without a launch in any budget' 'no workflow budget holds its launch' { param($b) Edit-Budget { param($j) $j.entries = @() } }
    Refuse 'the launch of another selection' 'its launch is of plan/supreme-l20' { param($b) Edit-Budget { param($j) $e = Get-Entry $j $run; $e.selection = 'cavalier-plan/supreme-l20/launch/' + $run; $e.batchKey = 'cavalier-plan/supreme-l20' } }
    Refuse 'a launch from before the package' 'started before the package was built' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).startedUtc = '2026-12-19T09:59:59Z' } }
    Refuse 'evidence from another launch' 'evidence is not of this launch' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).endedUtc = (Get-Entry $j $run).startedUtc } }
    Refuse 'one run for two cases' 'one launch is listed twice' { param($b) (Get-Case $b 'plan/supreme-l20').attempts = @((Get-Case $b $one).attempts) }
    Refuse 'a failed attempt that nobody listed' 'Launch synthetic-plan-mighty-l11-02 of budget synthetic-budget \(failed\) is not listed' { param($b) [void](Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T15:00:00Z' @()) }
    Refuse 'the same attempt hidden behind the name of a played session' 'Launch synthetic-plan-mighty-l11-02 of budget synthetic-budget \(failed\) is not listed' { param($b) [void](Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T15:00:00Z' @()); (Get-Case $b 'manual/M1').attempts[0].session = 'synthetic-plan-mighty-l11-02' }
    Refuse 'a launch that left no evidence' 'Launch synthetic-lost-01 of budget synthetic-budget \(failed\) is not listed' { param($b) Edit-Budget { param($j) $j.entries = @($j.entries) + @([pscustomobject]@{ entryId = 'synthetic-budget:lost'; kind = 'native'; selection = 'cavalier-plan/mighty-l11/launch/synthetic-lost-01'; launch = $true; batchId = 'synthetic-budget:other'; batchKey = 'cavalier-plan/mighty-l11'; status = 'failed'; startedUtc = '2026-12-19T15:00:00Z'; endedUtc = '2026-12-19T15:01:00Z' }) } }
    Refuse 'a refusal claimed for a launch that had opened its transaction' 'it opened a transaction, so it was not refused before one' { param($b) $late = Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T15:00:00Z' @(); (Get-Case $b $one).attempts = @([pscustomobject]@{ runId = $late.runId; entry = $late.entry; result = 'FAIL'; refused = $true; cause = 'called a refusal' }) + @((Get-Case $b $one).attempts) }
    Refuse 'a refusal that hides under an older run''s ID' 'Launch synthetic-plan-mighty-l11-00 of budget synthetic-budget \(failed\) is not listed' { param($b) [void](Add-Earlier $b $one 'synthetic-plan-mighty-l11-00') }
    Refuse 'the evidence of an older run claimed for that launch' 'its evidence is not of this launch' { param($b) $late = Add-Earlier $b $one 'synthetic-plan-mighty-l11-00'; $old = $b.earlier[0]; $b.earlier = @(); $claim = Get-KmcVerdictAttempt $lab 'synthetic-plan-mighty-l11-00'; $claim.entry = $late.entry; $claim.cause = 'called a failure of the new launch'; $claim.result = 'FAIL'; (Get-Case $b $one).attempts = @($claim) + @((Get-Case $b $one).attempts) }
    # Restoration, whatever the verdict was.
    Refuse 'a pending restoration' 'its restoration is not complete' { param($b) Edit-Receipt $b $run { param($j) $j.phase = 'launched' } }
    Refuse 'equal digests beside an unresolved restoration error' 'its restoration is not complete' { param($b) Edit-Receipt $b $run { param($j) $j.restorationErrors = @('a synthetic error') } }
    Refuse 'restored saves that differ' 'differ from those before the run' { param($b) Edit-Receipt $b $run { param($j) $j.restoredSaveInventoryDigest = $b64 } }
    Refuse 'a Mods folder not put back' 'does not show the Mods folder put back' { param($b) Edit-Receipt $b $run { param($j) $j.restoredDigest = $c64 } 'transactions' }
    Refuse 'two self-consistent restorations of different Mods trees' 'does not show the Mods folder put back' { param($b) Edit-Receipt $b $run { param($j) $j.beforeDigest = $c64; $j.restoredDigest = $c64 } 'transactions' }
    Refuse 'a request for another alias' 'request is not of the candidate branch' { param($b) Edit-Run $b $run 'runtime-request.json' { param($j) $j.branch = 'codex/mounted-combat-cavalier-sprint08-deadbeef' } }
    Refuse 'no restoration receipt' 'its restoration receipts are missing' { param($b) Save-Before (Get-ReceiptPath $run); [IO.File]::Delete((Get-ReceiptPath $run)); Set-Sealed $b $run }
    Refuse 'a failed attempt without either receipt before a passing one' 'Restoration of synthetic-plan-mighty-l11-02: its restoration receipts are missing' { param($b) $late = Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T10:30:00Z' @(); Edit-Json (Get-RunPath $late.runId 'orchestration.json') { param($j) $j.stage = 'restoration-blocked' }; foreach ($kind in @('run-transactions','transactions')) { [IO.File]::Delete((Get-ReceiptPath $late.runId $kind)) }; $fresh = Get-KmcVerdictAttempt $lab $late.runId; foreach ($name in @('files','transactionSha256','stagingSha256')) { $late.$name = $fresh.$name }; (Get-Case $b $one).attempts = @($late) + @((Get-Case $b $one).attempts) }
    Refuse 'a settlement marker that is gone' 'not recorded as put back, and no recovery' { param($b) $path = Get-RunPath $run 'cavalier-profile-settled.json'; Save-Before $path; [IO.File]::Delete($path); Set-Sealed $b $run }
    Refuse 'the display receipt and the settlement gone together' 'its display receipt is missing, or is not the one of its orchestration, request and snapshot' { param($b) foreach ($leaf in @('cavalier-display-start.json','cavalier-profile-settled.json')) { $path = Get-RunPath $run $leaf; Save-Before $path; [IO.File]::Delete($path) }; Set-Sealed $b $run }
    # Evidence without its receipts stays open, whatever else says that nothing was touched. The observer's request and the isolation's admission are
    # written only with a package staged.
    $early = 'synthetic-plan-mighty-l11-02'; $missing = 'Restoration of ' + $early + ': its restoration receipts are missing'
    function Add-Doubtful($Book, [scriptblock]$Change, [switch]$Before) { $late = Add-Unstarted $Book $one $early '2026-12-19T10:30:00Z' -Before:$Before; & $Change | Out-Null; $fresh = Get-KmcVerdictAttempt $lab $early; $fresh.cause = $late.cause; $fresh.entry = $late.entry; (Get-Case $Book $one).attempts = @($fresh) + @((Get-Case $Book $one).attempts) }
    Refuse 'a launch that failed before its transactions' $missing { param($b) Add-Doubtful $b { } -Before }
    foreach ($leaf in @('observer-request.json','base-game-isolation-admission.json')) {
        Refuse ('a removal of which only its records and ' + $leaf + ' are left') 'Restoration of synthetic-cavalier-removal-absent-02: its restoration receipts are missing' { param($b) $gone = 'synthetic-cavalier-removal-absent-02'; $late = Add-Unstarted $b 'cavalier-removal-absent' $gone '2026-12-19T10:30:00Z' -Before; $path = Get-RunPath $gone $leaf; if (-not (Test-Path -LiteralPath $path)) { Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note; runId = $gone }) }; $late.files = (Get-KmcVerdictAttempt $lab $gone).files; (Get-Case $b 'cavalier-removal-absent').attempts = @($late) + @((Get-Case $b 'cavalier-removal-absent').attempts) }
    }
    Refuse 'a folder with nothing but one stray file' $missing { param($b) Add-Doubtful $b { foreach ($file in @(Get-ChildItem -LiteralPath (Get-RunPath $early '') -File)) { [IO.File]::Delete($file.FullName) }; $path = Get-RunPath $early 'observer-request.json'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note }) } -Before }
    # A launch that staged its package and started no game: both receipts, of its own transaction, and its launcher's word.
    $unsettled = 'Restoration of ' + $early + ': its profile, saves or mods are not recorded as put back'
    foreach ($kind in @('run-transactions','transactions')) { Refuse ('a launch without a game that lacks its receipt in ' + $kind) ('Restoration of ' + $early + ': its (restoration receipts are missing|staging receipt does not show)') { param($b) Add-Doubtful $b { [IO.File]::Delete((Get-ReceiptPath $early $kind)) } } }
    foreach ($kind in @('run-transactions','transactions')) { Refuse ('one with a foreign token in ' + $kind) $unsettled { param($b) Add-Doubtful $b { Edit-Json (Get-ReceiptPath $early $kind) { param($j) $j.token = $b64 } } } }
    Refuse 'one whose result has no token' $unsettled { param($b) Add-Doubtful $b { Edit-Json (Get-RunPath $early 'runtime-result.json') { param($j) $j.transactionToken = $null } } }
    Refuse 'one after which a game was started' $unsettled { param($b) Add-Doubtful $b { Edit-Json (Get-RunPath $early 'launcher-failure.json') { param($j) $j.launchIssued = $true } } }
    Refuse 'one without the launcher''s failure record' $unsettled { param($b) Add-Doubtful $b { [IO.File]::Delete((Get-RunPath $early 'launcher-failure.json')) } }
    Refuse 'one whose Mods were not found unchanged' $unsettled { param($b) Add-Doubtful $b { Edit-Json (Get-RunPath $early 'runtime-result.json') { param($j) $j.modsRestored = $false } } }
    Refuse 'one whose saves were not found unchanged' $unsettled { param($b) Add-Doubtful $b { Edit-Json (Get-RunPath $early 'runtime-result.json') { param($j) $j.saveProtectionPassed = $false } } }
    Refuse 'one whose profile is not settled' $unsettled { param($b) Add-Doubtful $b { [IO.File]::Delete((Get-RunPath $early 'cavalier-profile-settled.json')) } }
    Refuse 'one with neither settlement, snapshot nor cache receipt' $unsettled { param($b) Add-Doubtful $b { foreach ($path in @((Get-RunPath $early 'cavalier-profile-settled.json'), (Get-SnapshotPath $early), (Get-RunPath $early 'profile-cache-changes.json'))) { if (Test-Path -LiteralPath $path) { [IO.File]::Delete($path) } } } }
    # What was staged is compared without a request too.
    foreach ($row in @(@('plan/mighty-l11','it staged another package than'),@('cavalier-removal-absent','it staged another observer package than'))) {
        $bare = (Get-RunName $row[0]) -replace '01$', '02'; $selection = $row[0]
        function Add-Bare($Book, [bool]$Foreign) { $late = Add-Unstarted $Book $selection $bare '2026-12-19T10:30:00Z'; [IO.File]::Delete((Get-RunPath $bare 'runtime-request.json')); if ($Foreign) { Edit-Json (Get-ReceiptPath $bare 'transactions') { param($j) $j.packageSha256 = $b64 } }; $fresh = Get-KmcVerdictAttempt $lab $bare; $fresh.cause = $late.cause; $case = Get-Case $Book $selection; $case.attempts = @($fresh) + @($case.attempts) }
        $book = Get-Book; Add-Bare $book $false; $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
        Check ($verdict.label -ceq $complete.label) ('a staged launch of ' + $selection + ' without a game and without its request is an honest failure')
        Refuse ('the same of ' + $selection + ' with a foreign package') $row[1] { param($b) Add-Bare $b $true }
    }
    # A receipt beside the two of a Cavalier run, under a pass and under a recovered failure.
    foreach ($place in @('save-transactions','other-transactions')) { Refuse ('a pass with a pending receipt in ' + $place) ('it has a receipt in ' + $place + ' that this run never owns') { param($b) $path = Get-ReceiptPath $run $place; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note; runId = $run; token = (Get-Text $run); phase = 'prepared' }) } }
    function Add-Recovered($Book) { $late = Add-Run $Book $one $early 'FAIL' '2026-12-19T10:30:00Z' @(); Add-Recovery $early '2026-12-19T10:34:00Z'; $late.files = (Get-KmcVerdictAttempt $lab $early).files; (Get-Case $Book $one).attempts = @($late) + @((Get-Case $Book $one).attempts) }
    $book = Get-Book; Add-Recovered $book; $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($verdict.label -ceq $complete.label) 'a recovered failure stands beside a later pass'
    Refuse 'a recovered failure with a pending receipt in save-transactions' ('Restoration of ' + $early + ': it has a receipt in save-transactions') { param($b) Add-Recovered $b; $path = Get-ReceiptPath $early 'save-transactions'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note; runId = $early; token = (Get-Text $early); phase = 'prepared' }) }
    # The owner record of a staged profile, and nothing else of its launch: the candidate's is open whatever its time, another build's is not asked after.
    function Add-Owner([string]$Dll, [string]$Time) { $path = Join-Path $lab 'runtime-staging\persistence-synthetic-stranger-04\owner.json'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note; runId = 'synthetic-stranger-04'; transactionToken = $b64; packageSha256 = $script:packageHash; dllSha256 = $Dll }); $folder = Split-Path -Parent $path; [IO.Directory]::SetCreationTimeUtc($folder, [DateTimeOffset]::Parse($Time).UtcDateTime); [IO.Directory]::SetLastWriteTimeUtc($folder, [DateTimeOffset]::Parse($Time).UtcDateTime) }
    foreach ($time in @('2026-12-19T15:00:00Z','2026-12-18T12:00:00Z')) { Refuse ('a staging owner of the candidate alone, of ' + $time.Substring(0, 10)) 'Run synthetic-stranger-04 is not listed' { param($b) Add-Owner $script:dll $time } }
    Refuse 'a staging owner of another build alone, from after the package' 'Restoration of synthetic-stranger-04 is pending: its restoration receipts are missing' { param($b) Add-Owner $b64 '2026-12-19T15:00:00Z' }
    $book = Get-Book; Add-Owner $b64 '2026-12-18T12:00:00Z'; $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($verdict.label -ceq $complete.label) 'the staging of an older build from before the package is history'
    # The same folder under a listed run is compared with that run.
    Refuse 'the staging owner of another run under a listed one' 'the owner record of its staging is of another run, transaction, scenario or build' { param($b) $path = Get-OwnerPath $run; Save-Before $path; Write-Text $path ([IO.File]::ReadAllText((Get-OwnerPath (Get-RunName 'plan/lion-call')))) }
    Refuse 'a listed run without its staging owner' 'the owner record of its staging is missing or of another package' { param($b) $path = Get-OwnerPath $run; Save-Before $path; [IO.File]::Delete($path) }
    # Windows knows one file where a rule may see two names.
    foreach ($who in @('a pass','a recovered failure')) { Refuse ('a pending receipt in capitals under ' + $who) 'which spells its run ID in another way' { param($b) $id = $run; if ($who -ceq 'a recovered failure') { Add-Recovered $b; $id = $early }; $path = Get-ReceiptPath $id.ToUpperInvariant() 'save-transactions'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note; runId = $id; token = (Get-Text $id); phase = 'prepared' }) } }
    Refuse 'a recovery in capitals under a pass' 'is spelled in another way than the launcher writes it' { param($b) $path = Get-RunPath $run 'PROFILE-RECOVERY.json'; Save-Before $path; Write-Json $path (New-Recovery $run '2026-12-19T15:00:00Z'); Set-Sealed $b $run }
    # A failure keeps its game record and its request.
    function Add-Failed($Book, [scriptblock]$Change) { $late = Add-Run $Book $one $early 'FAIL' '2026-12-19T10:30:00Z' @(); & $Change | Out-Null; $late.files = (Get-KmcVerdictAttempt $lab $early).files; (Get-Case $Book $one).attempts = @($late) + @((Get-Case $Book $one).attempts) }
    Refuse 'unexplained change after an ordinary failed run' 'unverified native cache' { param($b) Add-Failed $b { Edit-Json (Get-RunPath $early 'profile-cache-changes.json') { param($j) $j.profileBytesRestoredExactly=$false; $j.acceptedNativeCacheChanges=@('unexplained') } } }
    Refuse 'no cache evidence after an ordinary failed run' 'unverified native cache' { param($b) Add-Failed $b { [IO.File]::Delete((Get-RunPath $early 'profile-cache-changes.json')) } }
    Refuse 'null profile evidence on a pass' 'unverified native cache' { param($b) $path=Get-RunPath $run 'profile-cache-changes.json'; Save-Before $path; Write-Text $path 'null'; Set-Sealed $b $run }
    Refuse 'a failure with another game record and no request' 'the launcher judged another game record' { param($b) Add-Failed $b { Edit-Json (Get-RunPath $early 'runtime-game-result.json') { param($j) $j.processId = 8 }; [IO.File]::Delete((Get-RunPath $early 'runtime-request.json')) } }
    Refuse 'a failure whose request alone is gone' 'its request is missing beside records that follow it' { param($b) Add-Failed $b { [IO.File]::Delete((Get-RunPath $early 'runtime-request.json')) } }
    # The display proof.
    Refuse 'a pass without its display receipt and the hash of it' 'its game started without a display proof' { param($b) $path = Get-RunPath $run 'cavalier-display-start.json'; Save-Before $path; [IO.File]::Delete($path); Edit-Run $b $run 'orchestration.json' { param($j) $j.PSObject.Properties.Remove('cavalierDisplayReceiptSha256') } }
    foreach ($field in @('requestHash','snapshotHash')) { Refuse ('a display receipt with another ' + $field) 'is not the one of its orchestration, request and snapshot' { param($b) Edit-Json (Get-RunPath $run 'cavalier-display-start.json') { param($j) $j.$field = $b64 }; $hash = Get-KmcVerdictSha256 (Get-RunPath $run 'cavalier-display-start.json'); Edit-Run $b $run 'orchestration.json' { param($j) $j.cavalierDisplayReceiptSha256 = $hash } } }
    Refuse 'a display receipt that its orchestration does not name, although the game had a process' 'is not the one of its orchestration, request and snapshot' { param($b) Edit-Run $b $run 'orchestration.json' { param($j) $j.PSObject.Properties.Remove('cavalierDisplayReceiptSha256') } }
    # Records that are all this run's own and say that something went wrong.
    function Edit-Loader($Book, [string]$Id, [scriptblock]$Change) { Edit-Json (Get-RunPath $Id 'runtime-loader-inventory.json') $Change; $hash = Get-KmcVerdictSha256 (Get-RunPath $Id 'runtime-loader-inventory.json'); Edit-Run $Book $Id 'runtime-artifacts.json' { param($j) $j.artifacts[0].sha256 = $hash } }
    $ranger = Get-RunName 'cavalier-strike-ranger'
    foreach ($row in @(@('that failed', { param($j) $j.status = 'FAIL'; $j.errors = @('an assembly could not be read') }), @('with an error', { param($j) $j.errors = @('an assembly could not be read') }), @('without its errors', { param($j) $j.PSObject.Properties.Remove('errors') }), @('from outside the game', { param($j) $j.observations.capturedInNativeProcess = $false }))) { Refuse ('a loader inventory ' + $row[0] + ', with its hash in the list of files') 'runtime-loader-inventory.json does not say that it was taken whole' { param($b) Edit-Loader $b $ranger $row[1] } }
    $book = Get-Book; Edit-Loader $book $ranger { param($j) $j.observations.modEntries = @('KingmakerMountedCombat','CallOfTheWild') }; $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($verdict.label -ceq $complete.label) 'the same inventory, whole and with other mods, stands'
    Refuse 'a pass whose launcher recorded a failure' 'its launcher recorded a failure' { param($b) Edit-Run $b $run 'orchestration.json' { param($j) $j | Add-Member -NotePropertyName launcherErrors -NotePropertyValue @('late') } }
    Refuse 'a profile that came back neither whole nor with a list' 'says neither that every byte is back nor what changed' { param($b) Edit-Run $b $run 'profile-cache-changes.json' { param($j) $j.profileBytesRestoredExactly = $false } }
    Refuse 'a profile with an unexplained change' 'unverified native cache' { param($b) Edit-Run $b $run 'profile-cache-changes.json' { param($j) $j.profileBytesRestoredExactly = $false; $j.acceptedNativeCacheChanges = @('unexplained') } }
    Refuse 'a profile with an exact claim and a change' 'unverified native cache' { param($b) Edit-Run $b $run 'profile-cache-changes.json' { param($j) $j.acceptedNativeCacheChanges = @('unexplained') } }
    Refuse 'a profile with a scalar change list' 'unverified native cache' { param($b) Edit-Run $b $run 'profile-cache-changes.json' { param($j) $j.acceptedNativeCacheChanges = $null } }
    Refuse 'a recovery with an unexplained change' 'unverified native cache' { param($b) Add-Recovered $b; Edit-Run $b $early 'profile-recovery.json' { param($j) $j | Add-Member -NotePropertyName acceptedNativeCacheChanges -NotePropertyValue @('unexplained') -Force } }
    # The native receipt normalizes a missing hash to the empty string.
    $priorCache = [pscustomobject]@{ path='achievements.dat'; kind='file'; length=12288; sha256=('a'*64) }
    $snapCache = [pscustomobject]@{ profile='test'; inventory=[pscustomobject]@{entries=@($priorCache)} }
    $cacheRow = [pscustomobject]@{ path='achievements.dat'; length=12288; change='rewritten'; beforeSha256=('a'*64); afterSha256=('b'*64) }
    $proof = [pscustomobject]@{ profileRoot='test'; policy='native-achievement-cache-settled-size'; profileBytesRestoredExactly=$false; acceptedNativeCacheChanges=@($cacheRow) }
    Check ((Test-KmcVerdictCache $proof $snapCache) -and (Test-KmcVerdictCache $proof $snapCache -Recovery)) 'same-length achievement rewrite tied to snapshot'
    $cacheRow.beforeSha256=('e'*64)
    Check (!(Test-KmcVerdictCache $proof $snapCache)) 'reject a stale achievement hash'
    $cacheRow.beforeSha256=''; $cacheRow.change='created'
    Check (!(Test-KmcVerdictCache $proof $snapCache)) 'cannot create an existing achievement'
    $cacheRow.path='achievements.dat#1'
    Check (Test-KmcVerdictCache $proof $snapCache) 'new settled native leaf'
    $proof.acceptedNativeCacheChanges=@($cacheRow,$cacheRow)
    Check (!(Test-KmcVerdictCache $proof $snapCache)) 'reject duplicate native changes'
    $proof.acceptedNativeCacheChanges=@($cacheRow); $cacheRow.length=0
    Check (!(Test-KmcVerdictCache $proof $snapCache)) 'do not infer empty-cache timing'
    $cacheRow.path='Unity/11111111-1111-1111-1111-111111111111/Analytics/ArchivedEvents/42.f/a'; $cacheRow.length=20
    Check (Test-KmcVerdictCache $proof $snapCache) 'new analytics leaf with a content digest'
    $cacheRow.path='SaveGames/achievements.dat'; $cacheRow.length=12288
    Check (!(Test-KmcVerdictCache $proof $snapCache)) 'refuse an achievement outside the profile root'
    Refuse 'a pass staged in another way' 'its staging receipt is of another way of staging' { param($b) Edit-Receipt $b $run { param($j) $j.stagingMode = 'base-game-only-kmc' } 'transactions' }
    Refuse 'a combined receipt of another scenario' 'its combined receipt is of another scenario' { param($b) Edit-Receipt $b $run { param($j) $j.startupSmokeScenario = 'mod-load-smoke' } }
    $sight = Get-RunName 'cavalier-removal-absent'
    Refuse 'an observer that failed, with its hash in the record' 'observer-result.json is not a pass of this run' { param($b) Edit-Json (Get-RunPath $sight 'observer-result.json') { param($j) $j.status = 'FAIL' }; $hash = Get-KmcVerdictSha256 (Get-RunPath $sight 'observer-result.json'); Edit-Run $b $sight 'runtime-game-result.json' { param($j) $j.observerResultSha256 = $hash } }
    # The profile is the same before every run, so a snapshot is known by its run and transaction. The Paladin has no display receipt that names it.
    foreach ($row in @(@('cavalier-isolated-paladin','the snapshot of another Paladin run'),@('plan/mighty-l11','the snapshot of another plan run'))) { Refuse $row[1] 'its profile snapshot is of another run or transaction' { param($b) $id = Get-RunName $row[0]; $path = Get-SnapshotPath $id; $null = Add-Run $b $row[0] ($id -replace '01$', '02') 'PASS' '2026-12-18T12:00:00Z' @(); Save-Before $path; Write-Text $path ([IO.File]::ReadAllText((Get-SnapshotPath ($id -replace '01$', '02')))) } }
    # A recovery is of a failure that did not settle. Everything else of the pass stays as it is.
    function Add-Contradiction($Book, [bool]$Settled) { $path = Get-RunPath $run 'profile-recovery.json'; Save-Before $path; Write-Json $path (New-Recovery $run '2026-12-19T15:00:00Z'); if (-not $Settled) { $path = Get-RunPath $run 'cavalier-profile-settled.json'; Save-Before $path; [IO.File]::Delete($path) }; Set-Sealed $Book $run }
    Refuse 'a pass with a recovery in place of its settlement' 'a run that passed has no recovery of its profile' { param($b) Add-Contradiction $b $false }
    Refuse 'a pass with both' 'it has a settlement and a recovery, and one excludes the other' { param($b) Add-Contradiction $b $true }
    # Nothing speaks for a run by not being there.
    Refuse 'a pass whose orchestration names no display and that never settled' 'not recorded as put back, and no recovery' { param($b) foreach ($leaf in @('cavalier-display-start.json','cavalier-profile-settled.json')) { $path = Get-RunPath $run $leaf; Save-Before $path; [IO.File]::Delete($path) }; Edit-Run $b $run 'orchestration.json' { param($j) $j.PSObject.Properties.Remove('cavalierDisplayReceiptSha256') } }
    foreach ($leaf in @('runtime-result.json','runtime-game-result.json')) { Refuse ('a pass whose ' + $leaf + ' leaves its errors out') 'or do not say that they hold none' { param($b) Edit-Run $b $run $leaf { param($j) $j.PSObject.Properties.Remove('errors') } } }
    Refuse 'a receipt that leaves its restoration errors out' 'its restoration is not complete' { param($b) Edit-Receipt $b $run { param($j) $j.PSObject.Properties.Remove('restorationErrors') } }
    Refuse 'records that all leave the transaction out' 'its records do not name its transaction' { param($b) foreach ($leaf in @('runtime-request.json','runtime-game-result.json','runtime-result.json')) { Edit-Run $b $run $leaf { param($j) $j.PSObject.Properties.Remove('transactionToken') } }; foreach ($kind in @('run-transactions','transactions')) { Edit-Receipt $b $run { param($j) $j.PSObject.Properties.Remove('token') } $kind } }
    Refuse 'a receipt without its time' 'its evidence is not of this launch' { param($b) Edit-Receipt $b $run { param($j) $j.PSObject.Properties.Remove('preparedAtUtc') } 'transactions' }
    Refuse 'a launch without its end' 'its evidence is not of this launch' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).PSObject.Properties.Remove('endedUtc') } }
    Refuse 'a launch entry that cannot be read' 'of budget synthetic-budget \(unreadable\) is not listed' { param($b) Edit-Budget { param($j) $j.entries = @($j.entries) + @([pscustomobject]@{ entryId = 'synthetic-budget:odd'; kind = 'native'; launch = $true; status = 'failed' }) } }
    function Add-Entry($More) { Edit-Budget { param($j) $j.entries = @($j.entries) + @([pscustomobject]$More) } }
    $whatif = @{ entryId = 'synthetic-budget:whatif'; kind = 'native'; selection = 'cavalier-plan/mighty-l11/whatif/synthetic-lost-01'; launch = $false; batchKey = $null; batchId = $null; status = 'completed'; startedUtc = '2026-12-19T15:00:00Z'; endedUtc = '2026-12-19T15:01:00Z' }
    $book = Get-Book; Add-Entry $whatif; $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($verdict.label -ceq $complete.label) 'a WhatIf starts nothing and needs no listing'
    foreach ($row in @(@('selection','cavalier-plan/mighty-l11/launch/synthetic-lost-01'),@('batchKey','cavalier-plan/mighty-l11'),@('batchId','synthetic-budget:one'),@('kind','launch'))) { Refuse ('a budget entry that calls itself no launch, but not by its ' + $row[0]) 'of budget synthetic-budget \(unreadable\) is not listed' { param($b) $more = $whatif.Clone(); $more[$row[0]] = $row[1]; Add-Entry $more } }
    Refuse 'an empty budget entry beside good ones' 'of budget synthetic-budget \(unreadable\) is not listed' { param($b) Edit-Budget { param($j) $j.entries = @($j.entries) + @($null) } }
    $book = Get-Book; $path = Join-Path $lab 'runtime-state\workflow-budgets\synthetic-other.json'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note; entries = @() }); $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($verdict.label -ceq $complete.label) 'a budget with an empty list of entries hides nothing'
    Refuse 'a budget without entries' 'of budget synthetic-other \(unreadable\) is not listed' { param($b) $path = Join-Path $lab 'runtime-state\workflow-budgets\synthetic-other.json'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note }) }
    Refuse 'a folder from after the package that names no build' 'Run synthetic-stranger-02 is not listed, and its records do not show' { param($b) $path = Get-RunPath 'synthetic-stranger-02' 'observer-request.json'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note }); [IO.File]::SetLastWriteTimeUtc($path, [DateTime]::SpecifyKind([DateTime]'2026-12-19T15:00:00', 'Utc')) }
    Refuse 'a staging receipt alone of a run nobody listed' 'Restoration of synthetic-stranger-03 is pending' { param($b) $path = Get-ReceiptPath 'synthetic-stranger-03' 'transactions'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note }) }
    Refuse 'a failed launch of another build' 'runtime-result.json is of another build' { param($b) Add-Doubtful $b { Edit-Json (Get-RunPath $early 'runtime-result.json') { param($j) $j.dllSha256 = $b64 } } -Before }
    Refuse 'the evidence of another launch' 'its evidence is not of this launch' { param($b) Add-Doubtful $b { Edit-Json (Get-RunPath $early 'runtime-result.json') { param($j) $j.startedAtUtc = '2026-12-19T10:00:30Z' } } -Before }
    Refuse 'a failed launch called a refusal' 'it left evidence, so it was not refused' { param($b) $late = Add-Unstarted $b $one $early '2026-12-19T10:30:00Z' -Before; (Get-Case $b $one).attempts = @([pscustomobject]@{ runId = $early; entry = $late.entry; result = 'FAIL'; refused = $true; cause = 'called a refusal' }) + @((Get-Case $b $one).attempts) }
    Refuse 'a failed launch that nobody listed' ('Launch ' + $early + ' of budget synthetic-budget \(failed\) is not listed') { param($b) [void](Add-Unstarted $b $one $early '2026-12-19T10:30:00Z' -Before) }
    Refuse 'a recovery beside the run''s own settlement' 'no recovery of this run is' { param($b) $late = Add-Run $b $one $early 'FAIL' '2026-12-19T10:30:00Z' @(); Add-Recovery $early '2026-12-19T10:34:00Z'; Write-Json (Get-RunPath $early 'cavalier-profile-settled.json') ([ordered]@{ synthetic = $note; runId = $early; profileRestoredAndVerified = $true }); $late.files = (Get-KmcVerdictAttempt $lab $early).files; (Get-Case $b $one).attempts = @($late) + @((Get-Case $b $one).attempts) }
    Refuse 'the receipt of another run' 'receipt belongs to another run' { param($b) Edit-Receipt $b $run { param($j) $j.token = $b64 } }
    Refuse 'a profile not put back' 'not recorded as put back, and no recovery' { param($b) Edit-Run $b $run 'cavalier-profile-settled.json' { param($j) $j.profileRestoredAndVerified = $false } }
    Refuse 'a failed attempt without settlement before a passing one' 'Restoration of synthetic-plan-mighty-l11-02: its profile' { param($b) $late = Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T10:30:00Z' @(); Edit-Json (Get-RunPath $late.runId 'orchestration.json') { param($j) $j.stage = 'restoration-blocked' }; $late.files = (Get-KmcVerdictAttempt $lab $late.runId).files; (Get-Case $b $one).attempts = @($late) + @((Get-Case $b $one).attempts) }
    Refuse 'another run''s restoration still pending' 'Restoration of synthetic-stranger-01 is pending' { param($b) $path = Get-ReceiptPath 'synthetic-stranger-01'; Save-Before $path; Write-Json $path ([ordered]@{ runId = 'synthetic-stranger-01'; phase = 'launched' }) }
    Refuse 'a live transaction' 'holds a live transaction' { param($b) $path = Join-Path $lab 'runtime-state\active-transaction.lock'; Save-Before $path; Write-Text $path 'x' }
    # What a person played.
    Refuse 'a play step on another build' 'played on another build' { param($b) $at = (Get-Case $b 'manual/M1').attempts[0]; Edit-Json (Join-Path $lab $at.record) { param($j) $j.dllSha256 = $b64 }; $at.recordSha256 = Get-KmcVerdictSha256 (Join-Path $lab $at.record) }
    Refuse 'a play step without a guarded session' 'names no guarded session' { param($b) (Get-Case $b 'manual/M3').attempts[0].guard = $null }
    Refuse 'a play step whose session did not put the saves back' 'differ from those before the run' { param($b) Edit-Receipt $b (Get-RunName 'manual/M3') { param($j) $j.restoredSaveInventoryDigest = $b64 } }
    Refuse 'a play record outside the lab' 'play record is missing' { param($b) (Get-Case $b 'manual/M2').attempts[0].record = '..\record.json' }
    # The start without the mod, seen by the removal observer alone.
    $seen = Get-RunName 'cavalier-removal-absent'
    Refuse 'another observer result behind the composed record' 'was not composed from the observer''s two files beside it' { param($b) Edit-Run $b $seen 'observer-result.json' { param($j) $j.kmcAssemblyLoaded = $true } }
    Refuse 'an observer that saw the mod loaded, with the record''s hash made to follow' 'own reader refuses its evidence: The stand-in observer reader refuses the observer' { param($b) Edit-Json (Get-RunPath $seen 'observer-result.json') { param($j) $j.kmcAssemblyLoaded = $true }; $hash = Get-KmcVerdictSha256 (Get-RunPath $seen 'observer-result.json'); Edit-Run $b $seen 'runtime-game-result.json' { param($j) $j.observerResultSha256 = $hash } }
    Refuse 'a record that says more than the observer' 'own reader refuses its evidence: the observer''s files give another record' { param($b) Edit-Run $b $seen 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.steps = @('one','two','three') } }
    Refuse 'a removal without its observer' 'a pass needs its observer-result\.json' { param($b) $path = Get-RunPath $seen 'observer-result.json'; Save-Before $path; [IO.File]::Delete($path); Set-Sealed $b $seen }
    $ended = 'synthetic-cavalier-removal-absent-02'
    Refuse 'a removal without a record that its launcher does not call a failure' 'it has no composed record, and its launcher recorded no failure' { param($b) $late = Add-Run $b 'cavalier-removal-absent' $ended 'FAIL' '2026-12-19T10:30:00Z' @(); Edit-Json (Get-RunPath $ended 'runtime-result.json') { param($j) $j.errors = @() }; $late.files = (Get-KmcVerdictAttempt $lab $ended).files; (Get-Case $b 'cavalier-removal-absent').attempts = @($late) + @((Get-Case $b 'cavalier-removal-absent').attempts) }
    Refuse 'a removal whose judged record is gone' 'the game record its launcher judged is gone' { param($b) $late = Add-Run $b 'cavalier-removal-absent' $ended 'FAIL' '2026-12-19T10:30:00Z' @(); Edit-Json (Get-RunPath $ended 'runtime-result.json') { param($j) $j.gameResultSha256 = $b64 }; $late.files = (Get-KmcVerdictAttempt $lab $ended).files; (Get-Case $b 'cavalier-removal-absent').attempts = @($late) + @((Get-Case $b 'cavalier-removal-absent').attempts) }
    Refuse 'a removal that ended early, claimed as the pass' 'a pass needs its observer-result\.json' { param($b) $late = Add-Run $b 'cavalier-removal-absent' $ended 'FAIL' '2026-12-19T15:00:00Z' @(); $late.result = 'PASS'; $case = Get-Case $b 'cavalier-removal-absent'; $case.attempts = @($case.attempts) + @($late) }
    Refuse 'a stray file of the observer in an ordinary run' 'holds a file of the removal observer, which did not watch this run' { param($b) $path = Get-RunPath $run 'observer-result.json'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note }); Set-Sealed $b $run }
    Refuse 'the same with another process in the game record' 'holds a file of the removal observer' { param($b) $path = Get-RunPath $run 'observer-result.json'; Save-Before $path; Write-Json $path ([ordered]@{ synthetic = $note }); Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.processId = 8 } }
    Refuse 'another process in an ordinary game record' 'own reader refuses its evidence: The stand-in reader of the game record' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.processId = 8 } }
    $again = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -ContractPath $full
    Check ($again.label -ceq $complete.label) 'every corruption was undone: the complete set passes again'
} finally { Clear-KmcVerdictSources; if (Test-Path -LiteralPath $temp) { Get-ChildItem -LiteralPath $temp -Recurse -Force -File | ForEach-Object { $_.IsReadOnly = $false }; Remove-Item -LiteralPath $temp -Recurse -Force } }
Write-Output ('  CAVALIER VERDICT REFUSALS PASS=' + $script:pass + ' FAIL=' + $script:fail + '; rules and synthetic records only, no native qualification')
if ($script:fail -ne 0) { exit 1 }
