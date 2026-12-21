# Fourth part of the gate of Sprint 08C (C08C-1), beside Test-CavalierVerdict.ps1, Test-CavalierVerdictRefusals.ps1 and Test-CavalierVerdictEvidence.ps1: one walk
# through a whole honest candidate, and then the same with one thing lost at each place. The candidate has every run of the contract passed, a launch
# refused before it touched anything, a failed run with its repeat, a recovered one, WhatIfs, two runs of an older package with the same DLL, and the
# real runs that the tracked ledger lists, copied from the lab. The ledger is written after the loss, from what is left, so no hash gives it away.
#
# It prints the walk as a table: WALK | where | what is lost | answer | why. Most losses must give HOLD, each for the reason that this loss has, and not
# for any other. A few may stay COMPLETE, and each of those has its reason here.
#
# Then every record of the table in CavalierVerdict.ps1 ($KmcVerdictFiles), for each kind of run that is credited: lost, and exchanged for the same file
# of another run of that kind. KIND | selection | file | lost | exchanged. It writes below its own temporary folder and starts no game, launcher or budget.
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
    $book = Get-Book
    $passed = Get-RunName 'plan/mighty-l11'; $failed = 'synthetic-plan-supreme-l20-02'; $recovered = 'synthetic-plan-sword-l20-02'; $refused = 'synthetic-plan-lion-call-02'; $older = 'synthetic-older-01'; $unlisted = 'synthetic-older-02'
    $late = Add-Run $book 'plan/supreme-l20' $failed 'FAIL' '2026-12-19T10:30:00Z' @(); $case = Get-Case $book 'plan/supreme-l20'; $case.attempts = @($late) + @($case.attempts)
    $late = Add-Run $book 'plan/sword-l20' $recovered 'FAIL' '2026-12-19T10:40:00Z' @(); Add-Recovery $recovered '2026-12-19T10:44:00Z'; $late.files = (Get-KmcVerdictAttempt $lab $recovered).files; $case = Get-Case $book 'plan/sword-l20'; $case.attempts = @($late) + @($case.attempts)
    $book.earlier = @(New-History (Add-Older $book 'plan/lion-call' $older) 'plan/lion-call' $script:dll); $null = Add-Older $book 'plan/lion-call' $unlisted
    $case = Get-Case $book 'plan/lion-call'; $case.attempts = @([pscustomobject]@{ runId = $refused; entry = 'synthetic-budget:refused'; result = 'FAIL'; refused = $true; cause = 'the Steam check refused it' }) + @($case.attempts)
    Edit-Budget { param($j) $j.entries = @($j.entries) + @(
        [pscustomobject]@{ entryId = 'synthetic-budget:refused'; kind = 'native'; selection = 'cavalier-plan/lion-call/launch/' + $refused; launch = $true; batchId = 'synthetic-budget:other'; batchKey = 'cavalier-plan/lion-call'; status = 'failed'; startedUtc = '2026-12-19T10:20:00Z'; endedUtc = '2026-12-19T10:20:20Z' }
        [pscustomobject]@{ entryId = 'synthetic-budget:whatif'; kind = 'native'; selection = 'cavalier-plan/lion-call/whatif/' + $refused; launch = $false; batchKey = $null; batchId = $null; status = 'completed'; startedUtc = '2026-12-19T10:15:00Z'; endedUtc = '2026-12-19T10:16:00Z' }) }

    # The real runs, with their budget entries and WhatIfs, and every time as it is in the lab. Of their staging only the owner record is copied.
    function Copy-Real([string]$Path) { $from = Join-Path $LabRoot $Path; if (-not (Test-Path -LiteralPath $from)) { return }; $to = Join-Path $lab $Path; [void][IO.Directory]::CreateDirectory((Split-Path -Parent $to))
        if (Test-Path -LiteralPath $from -PathType Leaf) { [IO.File]::Copy($from, $to, $true); (Get-Item -LiteralPath $to).IsReadOnly = $false; [IO.File]::SetLastWriteTimeUtc($to, [IO.File]::GetLastWriteTimeUtc($from)) } else { [void][IO.Directory]::CreateDirectory($to) } }
    $real = @((Read-Own (Join-Path $repo 'docs\missions\cavalier\SPRINT-08C-LEDGER.json')).earlier | Where-Object { Test-Path -LiteralPath (Join-Path $LabRoot ('runtime-state\run-transactions\' + $_.runId + '.json')) } | ForEach-Object { [string]$_.runId }); $walked = @($real | Where-Object { $_ -ceq 'cav05-plan-sword-l20-01' })
    foreach ($run in $real) {
        foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $LabRoot ('runtime-evidence\' + $run)) -Recurse -File)) { Copy-Real $file.FullName.Substring($LabRoot.TrimEnd('\').Length + 1) }
        foreach ($path in @(('runtime-state\run-transactions\' + $run + '.json'), ('runtime-state\transactions\' + $run + '.json'), ('runtime-backups\profile-' + $run + '\snapshot.json'), ('runtime-staging\persistence-' + $run + '\owner.json'), ('runtime-backups\' + $run), ('runtime-staging\' + $run))) { Copy-Real $path }
        foreach ($path in @(('runtime-backups\profile-' + $run), ('runtime-staging\persistence-' + $run), ('runtime-backups\' + $run), ('runtime-staging\' + $run))) { $to = Join-Path $lab $path; if (Test-Path -LiteralPath $to) { $from = Get-Item -LiteralPath (Join-Path $LabRoot $path); [IO.Directory]::SetCreationTimeUtc($to, $from.CreationTimeUtc); [IO.Directory]::SetLastWriteTimeUtc($to, $from.LastWriteTimeUtc) } }
    }
    $drafts = 0; foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $LabRoot 'runtime-state\workflow-budgets') -Filter 'cavalier-sprint*.json' -File)) {
        $value = Read-Own $file.FullName; $value.entries = @($value.entries | Where-Object { $_.kind -ceq 'native' -and ([string]$_.selection -split '/')[-1] -cin $real }); $drafts += @($value.entries | Where-Object { -not $_.launch }).Count; if ($value.entries.Count -ne 0) { Write-Json (Join-Path $lab ('runtime-state\workflow-budgets\' + $file.Name)) $value }
    }
    # From here on this is the state that every loss starts from and goes back to.
    $script:text = ConvertTo-Json -InputObject $book -Depth 12; $undo.Clear()
    $whole = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -ContractPath $full; $said = @($whole.refusals) + @($whole.gaps); foreach ($line in ($said | Select-Object -First 6)) { Write-Output ('        said: ' + $line) }
    Check ($whole.label -ceq ('VALIDATOR TEST ONLY: ' + $KmcVerdictComplete)) ('the whole honest candidate is complete: ' + @($whole.cases.Keys).Count + ' cases, one refused, one failed and one recovered launch, two runs of an older package, ' + $real.Count + ' real runs with ' + $drafts + ' WhatIfs')
    Check ($whole.checked.Count -ne 0 -and $whole.beyond.Count -ne 0 -and -not (Find-Text @($whole.label) 'RELEASE|RECOMMEND|ACCEPT')) 'its best answer says what was asked and what it does not say, and recommends nothing'

    # Preserve every historical record beside its admission. A later launch with its files
    # removed cannot be distinguished from an unlisted run on the synthetic candidate.
    if ($said.Count) { throw ('The walk did not begin from a clean fixture: ' + ($said -join ' | ')) }
    $script:losses = 0; $script:astray = New-Object Collections.Generic.List[string]
    Write-Output '    WALK | where | what is lost | answer | why'
    # What has to be said about a loss, by what it is. A passing run says it in its own words, the others by what they still owe.
    $owes = 'are not recorded as put back|its restoration receipts are missing'
    $expected = @{ 'runtime-request.json' = 'runtime-request\.json|its request is missing|its display receipt is missing, or is not the one of its orchestration, request'; 'runtime-game-result.json' = 'runtime-game-result\.json|the game record its launcher judged is gone'
        'runtime-result.json' = 'runtime-result\.json|cannot be checked|' + $owes; 'orchestration.json' = 'orchestration\.json|' + $owes; 'cavalier-profile-settled.json' = $owes; 'cavalier-display-start.json' = 'its display receipt is missing'
        'profile-recovery.json' = $owes; 'profile-cache-changes.json' = 'a pass needs its profile-cache-changes\.json'; 'isolated-campaign-root.json' = 'a pass needs its isolated-campaign-root\.json'; 'startup-smoke-quarantined-write.json' = 'a pass needs its startup-smoke-quarantined-write\.json'
        'runtime-artifacts.json' = 'a pass needs its runtime-artifacts\.json'; 'runtime-loader-inventory.json' = 'a pass needs its runtime-loader-inventory\.json'; 'base-game-isolation-admission.json' = 'a pass needs its base-game-isolation-admission\.json'; 'base-game-isolation-result.json' = 'a pass needs its base-game-isolation-result\.json'
        'combined receipt' = 'its restoration receipts are missing'; 'staging receipt' = 'its staging receipt does not show|belongs to its case, not to history|do not show that it was of another build'; 'profile snapshot' = 'is not the one of its orchestration, request and snapshot|own snapshot and settings'
        'staging owner record' = 'the owner record of its staging is missing'; 'evidence folder, whole' = 'its evidence is not of this launch|belongs to its case, not to history|the owner record of its staging is of another run'; 'budget entry' = 'no workflow budget holds its launch|belongs to its case, not to history|do not show that it was of another build|has no completed entry in its workflow budget'
        'its line in the ledger' = 'of budget synthetic-budget \(failed\) is not listed'; 'the file' = 'its play record is missing'; 'package' = 'The package itself is missing'; 'package manifest' = 'The package manifest is missing'; 'observer package' = 'The observer package itself is missing'; 'log' = 'The gate log is missing'
        'review text' = 'its receipt is missing'; 'run record' = 'its receipt is missing'; 'the whole budget' = 'no workflow budget holds its launch'; 'one review' = 'does not have exactly one review entry for 01A'; 'one issue' = 'Issue K01 is missing'; 'one case' = 'does not have exactly one case'; 'its own loader inventory, for that of another run' = 'runtime-loader-inventory\.json is not of this run and its process' }
    # One loss. The answer must be HOLD, for its own reason, unless the row gives the reason why nothing rests on it.
    function Lose([string]$Where, [string]$What, [scriptblock]$Change, [string]$Harmless = '') {
        $state = Get-Book; & $Change $state | Out-Null; $found = Get-KmcVerdict $state $lab $source -ValidatorTest -ContractPath $full; Undo-All; $script:losses++
        $answer = $(if ($found.recommendation -ceq 'HOLD') { 'HOLD' } else { 'COMPLETE' }); $why = [string](@($found.refusals) + @($found.gaps) | Where-Object { $_ -cmatch [string]$expected[$What] } | Select-Object -First 1)
        $sound = $(if ($Harmless) { $answer -ceq 'COMPLETE' } else { $answer -ceq 'HOLD' -and $expected.ContainsKey($What) -and $why }); if (-not $why -and -not $Harmless) { $why = 'NOT ITS OWN REASON: ' + [string](@($found.refusals) + @($found.gaps) | Select-Object -First 1) }
        if ($answer -ceq 'HOLD' -and -not $why) { $why = 'UNEXPECTED HOLD: ' + [string](@($found.refusals) + @($found.gaps) | Select-Object -First 1) }
        Write-Output ('    WALK | ' + $Where + ' | ' + $What + ' | ' + $answer + ' | ' + $(if ($answer -ceq 'HOLD') { $(if ($why.Length -gt 170) { $why.Substring(0, 170) + '...' } else { $why }) } else { $Harmless }))
        if (-not $sound) { $script:astray.Add($Where + ', ' + $What) }
    }
    function Remove-One([string]$Path) { Save-Before $Path; [IO.File]::Delete($Path); $folder = Split-Path -Parent $Path; if (@(Get-ChildItem -LiteralPath $folder -Force).Count -eq 0 -and (Split-Path -Leaf $folder) -clike '*-*-*') { [IO.Directory]::Delete($folder) } }
    function Remove-Entry([string]$Like) { foreach ($file in @(Get-ChildItem -LiteralPath (Split-Path -Parent $budgetPath) -Filter '*.json')) { $value = Read-Own $file.FullName; $kept = @($value.entries | Where-Object { [string]$_.selection -cnotlike $Like }); if ($kept.Count -ne @($value.entries).Count) { Save-Before $file.FullName; $value.entries = $kept; Write-Json $file.FullName $value } } }
    # Everything one run has, one after the other.
    function Lose-Each([string]$Where, [string]$Run, $Harmless) {
        foreach ($leaf in @(Get-ChildItem -LiteralPath (Get-RunPath $Run '') -File | ForEach-Object { $_.Name })) { Lose $Where $leaf { param($b) Remove-One (Get-RunPath $Run $leaf); Set-Sealed $b $Run } ([string]$Harmless[$leaf]) }
        foreach ($row in @(@('combined receipt', (Get-ReceiptPath $Run)), @('staging receipt', (Get-ReceiptPath $Run 'transactions')), @('profile snapshot', (Get-SnapshotPath $Run)), @('staging owner record', (Get-OwnerPath $Run)))) { Lose $Where $row[0] { param($b) Remove-One $row[1]; Set-Sealed $b $Run } ([string]$Harmless[$row[0]]) }
        Lose $Where 'evidence folder, whole' { param($b) foreach ($file in @(Get-ChildItem -LiteralPath (Get-RunPath $Run '') -Recurse -File)) { Save-Before $file.FullName; [IO.File]::Delete($file.FullName) }; Set-Sealed $b $Run }
        Lose $Where 'budget entry' { param($b) Remove-Entry ('*/launch/' + $Run) } ([string]$Harmless['budget entry'])
    }
    $still = 'the failure stays listed by its launch, result and cause'; $earns = 'it earns nothing, and its result and receipts tell its build and its end'
    Lose-Each 'the passing run' $passed @{}
    # The minimal installation has two files more; the rest of its folder is in the table of kinds below. Its loader inventory is exchanged as well.
    $bare = Get-RunName 'cavalier-public-base'; foreach ($leaf in @('base-game-isolation-admission.json','base-game-isolation-result.json')) { Lose 'the minimal installation' $leaf { param($b) Remove-One (Get-RunPath $bare $leaf); Set-Sealed $b $bare } }
    Lose 'the minimal installation' 'its own loader inventory, for that of another run' { param($b) $other = (Get-RunName 'cavalier-public-base') -replace '01$', '02'; $null = Add-Run $b 'cavalier-public-base' $other 'PASS' '2026-12-18T12:00:00Z' @(); $path = Get-RunPath $bare 'runtime-loader-inventory.json'; Save-Before $path; [IO.File]::Copy((Get-RunPath $other 'runtime-loader-inventory.json'), $path, $true); Set-Sealed $b $bare }
    # A settled failure or historical run still owes its original cache proof.
    $expected['profile-cache-changes.json'] = 'its settlement has unverified native cache changes'
    $side = @('isolated-campaign-root.json','runtime-artifacts.json','runtime-loader-inventory.json','startup-smoke-quarantined-write.json'); $lost = @{ 'launcher-failure.json' = $still }; foreach ($leaf in $side) { $lost[$leaf] = 'a failure earns nothing that this file would have to show' }
    Lose-Each 'the failed run' $failed $lost
    $lost['profile-cache-changes.json'] = 'independent recovery proves restoration for this interrupted transaction'
    $lost['runtime-result.json'] = 'a launcher that crashed leaves none either, and the recovery itself shows that everything is back'; Lose-Each 'the recovered run' $recovered $lost
    $history = @{ 'runtime-game-result.json' = $earns; 'staging owner record' = $earns }; foreach ($leaf in $side) { $history[$leaf] = $earns }
    Lose-Each 'the older package, listed' $older $history
    foreach ($run in $walked) {
        $history['budget entry'] = 'its own records name another build, and it is settled'
        Lose-Each ('the real run ' + $run) $run $history
    }
    if ($walked.Count -eq 0) { Write-Output '    UNASSESSED the real runs are not on this machine; their rows are left out' }
    Lose 'the older package, not listed' 'staging receipt' { param($b) Remove-One (Get-ReceiptPath $unlisted 'transactions') }
    Lose 'the older package, not listed' 'budget entry' { param($b) Remove-Entry ('*/launch/' + $unlisted) }
    Lose 'the refused launch' 'budget entry' { param($b) Remove-Entry ('*/launch/' + $refused) }
    Lose 'one WhatIf' 'budget entry' { param($b) Remove-Entry ('*/whatif/' + $refused) } 'a WhatIf starts nothing'
    foreach ($row in @(@('the refused launch','plan/lion-call'),@('the failed run','plan/supreme-l20'),@('the recovered run','plan/sword-l20'))) { Lose $row[0] 'its line in the ledger' { param($b) $case = Get-Case $b $row[1]; $case.attempts = @($case.attempts | Select-Object -Skip 1) } }
    Lose 'the older package, listed' 'its line in the ledger' { param($b) $b.earlier = @() } 'its launch, staging receipt and settlement show by themselves that it is older'
    Lose 'the play record' 'the file' { param($b) Remove-One (Join-Path $lab (Get-Case $b 'manual/M1').attempts[0].record) }
    foreach ($row in @(@('the candidate','package','artifacts\synthetic.zip'),@('the candidate','package manifest','artifacts\synthetic.zip.manifest.json'),@('the candidate','observer package','artifacts\synthetic-observer.zip'),@('the gate','log','logs\gate.log'),@('the reviews','review text','reviews\all\review.md'),@('the reviews','run record','reviews\all\run.json'))) { Lose $row[0] $row[1] { param($b) Remove-One (Join-Path $lab $row[2]) } }
    Lose 'the gate' 'budget entry' { param($b) Edit-Budget { param($j) $j.entries = @($j.entries | Where-Object { $_.entryId -cne $gateId }) } }
    Lose 'the lab' 'the whole budget' { param($b) Remove-One $budgetPath }
    Lose 'the ledger' 'one review' { param($b) $b.reviews = @($b.reviews | Select-Object -Skip 1) }
    Lose 'the ledger' 'one issue' { param($b) $b.issues = @($b.issues | Select-Object -Skip 1) }
    Lose 'the ledger' 'one case' { param($b) $b.cases = @($b.cases | Select-Object -Skip 1) }
    Check ($script:astray.Count -eq 0) ('the walk: ' + $script:losses + ' losses, each answered as its row says' + $(if ($script:astray.Count) { ': not ' + ($script:astray -join '; ') }))

    # Every credited kind of run with every record it leaves, also those outside its folder, judged alone: whole, then each lost, then each from another run
    # of the same kind. The profile's digest is the same in all of them, as in the lab.
    $candidate = Read-KmcVerdictCandidate (Get-Book) $lab $source (New-Object Collections.Generic.List[string]) (New-Object Collections.Generic.List[string]); $off = New-Object Collections.Generic.List[string]; $tried = 0
    Write-Output '    KIND | selection | file | lost | exchanged'
    foreach ($kind in @('plan/mighty-l11','cavalier-public-create','cavalier-public-base','cavalier-public-cold','cavalier-public-pre','cavalier-removal','cavalier-removal-absent','cavalier-isolated-paladin','cavalier-strike-low')) {
        $one = Get-RunName $kind; $two = $one -replace '01$', '02'; $null = Add-Run (Get-Book) $kind $two 'PASS' '2026-12-19T15:30:00Z' $wanted[$kind]; $launches = @(Read-KmcVerdictLaunches $lab)
        $judge = { $claim = Get-KmcVerdictAttempt $lab $one $launches; $claim.result = 'PASS'; $claim.entry = 'synthetic-budget:' + $one; $found = Test-KmcVerdictRun $claim $kind $candidate $lab $true $launches; @($found.wrong) + @($found.pending) }
        $said = @(& $judge); $needs = @(Get-KmcVerdictNeeds $kind $true); $there = @(Get-ChildItem -LiteralPath (Get-RunPath $one '') -File | ForEach-Object { $_.Name })
        if (@($said).Count -ne 0 -or (@($needs | Sort-Object) -join '|') -cne (@($there | Sort-Object) -join '|')) { $off.Add($kind + ' whole: ' + ($said -join '; ')) }
        $beside = @{ 'combined receipt' = { param($r) Get-ReceiptPath $r }; 'staging receipt' = { param($r) Get-ReceiptPath $r 'transactions' }; 'profile snapshot' = { param($r) Get-SnapshotPath $r }; 'staging owner record' = { param($r) Get-OwnerPath $r } }
        foreach ($leaf in @($needs) + @($KmcVerdictFiles | Where-Object { $_[1] -ceq 'beside' } | ForEach-Object { $_[0] })) {
            $path = $(if ($beside.ContainsKey($leaf)) { & $beside[$leaf] $one } else { Get-RunPath $one $leaf }); $was = [IO.File]::ReadAllBytes($path); $tried++
            [IO.File]::Delete($path); $lost = @(& $judge | Where-Object { $_ -cmatch $(if ($beside.ContainsKey($leaf)) { @{ 'combined receipt' = 'its restoration receipts are missing'; 'staging receipt' = 'its staging receipt does not show'; 'profile snapshot' = 'is not of this run and its snapshot'; 'staging owner record' = 'the owner record of its staging is missing' }[$leaf] } else { '^a pass needs its ' + [regex]::Escape($leaf) + '$' }) })
            [IO.File]::WriteAllBytes($path, [IO.File]::ReadAllBytes($(if ($beside.ContainsKey($leaf)) { & $beside[$leaf] $two } else { Get-RunPath $two $leaf }))); $said = @(& $judge); [IO.File]::WriteAllBytes($path, $was)
            # The exchanged file itself is named, or the file that holds its hash or its identity.
            $about = @{ 'runtime-game-result.json' = 'the launcher judged another game record|runtime-game-result\.json belongs to another run'; 'cavalier-display-start.json' = 'its display receipt is missing, or is not the one'; 'cavalier-profile-settled.json' = 'are not recorded as put back'; 'observer-request.json' = 'observer request is of another run'; 'observer-result.json' = 'observer-result\.json is not a pass of this run'
                'combined receipt' = 'its restoration receipt belongs to another run'; 'staging receipt' = 'its restoration receipt belongs to another run'; 'profile snapshot' = 'its profile snapshot is of another run or transaction'; 'staging owner record' = 'the owner record of its staging is of another run' }[$leaf]
            $other = @($said | Where-Object { $_ -cmatch $(if ($about) { $about } else { [regex]::Escape($leaf) }) })
            Write-Output ('    KIND | ' + $kind + ' | ' + $leaf + ' | ' + [string]($lost | Select-Object -First 1) + ' | ' + [string]($other | Select-Object -First 1))
            if ($lost.Count -eq 0 -or $other.Count -eq 0) { $off.Add($kind + ', ' + $leaf) }
        }
        Undo-All
    }
    Check ($off.Count -eq 0) ('nine kinds of run leave exactly the files of the table, and each of their ' + $tried + ' records is refused when it is lost or of another run' + $(if ($off.Count) { ': not ' + ($off -join '; ') }))
    $again = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -ContractPath $full
    Check ($again.label -ceq $whole.label) 'every loss was made good: the honest candidate is complete again'
} finally { Clear-KmcVerdictSources; if (Test-Path -LiteralPath $temp) { Get-ChildItem -LiteralPath $temp -Recurse -Force -File | ForEach-Object { $_.IsReadOnly = $false }; Remove-Item -LiteralPath $temp -Recurse -Force } }
Write-Output ('  CAVALIER VERDICT WALK PASS=' + $script:pass + ' FAIL=' + $script:fail + '; rules, synthetic records and copies of real ones, no native qualification')
if ($script:fail -ne 0) { exit 1 }
