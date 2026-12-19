# Focused gate of Sprint 08C (C08C-1): the Cavalier qualification ledger and its rules (scripts/cavalier/CavalierVerdict.ps1).
#   no parameter        the gate: the contract's shape, the tracked ledger, a complete synthetic set with deliberate corruptions, mixed
#                       results, and the real Sprint 04 runs where the lab has them.
#   -Ledger <path>      reads one ledger against the lab and prints its verdict. Exit 0: valid, HOLD or not. Exit 2: it claims too much.
#   -DescribeRun <id>   prints what the ledger must say about one run, with its hashes, to be put into its case.
# It reads the lab and writes only below its own temporary folder. Nothing here starts the game, the launcher or a budget.
[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release', [string]$Ledger, [string]$DescribeRun, [string]$LabRoot)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (-not $LabRoot) { $LabRoot = [IO.Path]::GetFullPath((Join-Path $repo '..\..')) }
. (Join-Path $PSScriptRoot 'cavalier\CavalierVerdict.ps1')

if ($DescribeRun) {
    $attempt = Get-KmcVerdictAttempt $LabRoot $DescribeRun
    if ($attempt.result -ceq 'FAIL') { $attempt.cause = 'TO BE FILLED IN' }
    Write-Output ($attempt | ConvertTo-Json -Depth 5); exit 0
}
if ($Ledger) {
    $verdict = Get-KmcVerdict (Read-KmcVerdictJson ([IO.Path]::GetFullPath($Ledger))) $LabRoot $repo
    foreach ($row in $verdict.rows) { Write-Output ('{0,-4} {1,-8} {2} of {3} points' -f $row.row, $row.status, $row.passed, $row.of) }
    foreach ($text in $verdict.refusals) { Write-Output ('REFUSED  ' + $text) }
    foreach ($text in $verdict.gaps) { Write-Output ('OPEN     ' + $text) }
    Write-Output ('VERDICT ' + $verdict.label + $(if ($verdict.refusals.Count -ne 0) { ' (the ledger claims what its evidence does not carry)' }))
    if ($verdict.refusals.Count -ne 0) { exit 2 }
    exit 0
}

$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Find-Text($List, [string]$Pattern) { return @($List | Where-Object { $_ -cmatch $Pattern }).Count -ne 0 }

# ---- 1. The contract: no row, path, order, mode or control can leave it unnoticed.
$contract = @(Get-KmcVerdictContract)
$shape = (@($contract | Group-Object row | ForEach-Object { $_.Name + ':' + $_.Count + '/' + @($_.Group | Where-Object { $_.control }).Count }) -join ' ')
Check ($shape -ceq 'Q01:7/2 Q02:6/1 Q03:6/2 Q04:10/4 Q05:6/2 Q06:8/3 Q07:10/3 Q08:6/2 Q09:6/3 Q10:9/4 Q11:8/1 Q12:6/1 C12:12/0') ('the contract has its points and negative controls: ' + $shape)
Check (@($contract | Group-Object id | Where-Object { $_.Count -ne 1 }).Count -eq 0) 'every point has one name'
$orders = @('Sword','Lion','Cockatrice','Shroud','Paw','Flame')
Check (@(foreach ($path in @('base','Gendarme')) { foreach ($order in $orders) { if (@($contract | Where-Object { $_.row -ceq 'C12' -and $_.path -ceq $path -and $_.order -ceq $order }).Count -ne 1) { $path + $order } } }).Count -eq 0) 'all twelve pairs of path and order must be played'
Check (@(foreach ($pair in @(@('Q05','Sword'),@('Q06','Lion'),@('Q07','Cockatrice'),@('Q08','Shroud'),@('Q09','Paw'),@('Q10','Flame'))) { foreach ($path in @('base','Gendarme')) { if (@($contract | Where-Object { $_.row -ceq $pair[0] -and $_.path -ceq $path -and $_.order -ceq $pair[1] -and -not $_.control }).Count -eq 0) { $pair[0] + $path } } }).Count -eq 0) 'Q05 to Q10 ask for their order on both paths'
Check (@(foreach ($row in @('Q03','Q04','Q05','Q06','Q07','Q08','Q09','Q10','Q11')) { foreach ($mode in @('RT','TB')) { if (@($contract | Where-Object { $_.row -ceq $row -and $_.mode -ceq $mode }).Count -eq 0) { $row + $mode } } }).Count -eq 0) 'Q03 to Q11 ask for real time and turn-based combat'

# ---- 2. The tracked ledger says what is true today.
$trackedPath = Join-Path $repo 'docs\missions\cavalier\SPRINT-08C-LEDGER.json'
$tracked = Read-KmcVerdictJson $trackedPath; $now = Get-KmcVerdict $tracked $LabRoot $repo
foreach ($text in $now.refusals) { Write-Output ('    tracked ledger refused: ' + $text) }
Check ($now.refusals.Count -eq 0) 'the tracked ledger claims nothing its evidence does not carry'
Check ($now.recommendation -ceq [string]$tracked.recommendation) ('the tracked ledger gives the computed recommendation: ' + $now.recommendation)

# ---- 3. A complete set, made here. VALIDATOR TEST ONLY: no game ran, and every file says so.
$temp = Join-Path ([IO.Path]::GetTempPath()) ('kmc-verdict-' + [Guid]::NewGuid().ToString('N')); $lab = Join-Path $temp 'lab'; $source = Join-Path $temp 'source'
$utf8 = New-Object Text.UTF8Encoding($false)
function Write-Text([string]$Path, [string]$Text) { [void][IO.Directory]::CreateDirectory((Split-Path -Parent $Path)); [IO.File]::WriteAllText($Path, $Text, $utf8) }
function Write-Json([string]$Path, $Value) { Write-Text $Path ($Value | ConvertTo-Json -Depth 12) }
function Invoke-SourceGit([string[]]$Arguments) {
    $result = Invoke-KmcVerdictGit $source (@('-c','user.name=validator test','-c','user.email=validator@example.invalid','-c','commit.gpgsign=false','-c','core.autocrlf=false') + $Arguments)
    if ($result.code -ne 0) { throw ('The synthetic source failed: git ' + ($Arguments -join ' ')) }
    return $result.lines
}
function Get-RunPath([string]$Run, [string]$Leaf) { return (Join-Path $lab ('runtime-evidence\' + $Run + '\' + $Leaf)) }
function Get-ReceiptPath([string]$Run) { return (Join-Path $lab ('runtime-state\run-transactions\' + $Run + '.json')) }
$note = 'VALIDATOR TEST ONLY, no game ran'; $a64 = 'a' * 64; $b64 = 'b' * 64; $c64 = 'c' * 64

# One run in the shape the launcher leaves behind.
function New-SyntheticRun([string]$Selection, [string]$Run, [string]$Status, [string]$Started) {
    $isPlan = $Selection -clike 'plan/*'; $token = Get-KmcVerdictTextSha256 $Run; $errors = @(if ($Status -cne 'PASS') { 'a synthetic failure' })
    $head = [ordered]@{ synthetic = $note; schemaVersion = 1; runId = $Run; scenario = $(if ($isPlan) { 'cavalier-plan' } else { $Selection }); commit = $script:commit; dllSha256 = $a64; dllMvid = 'synthetic-mvid'; transactionToken = $token }
    $request = [ordered]@{}; foreach ($key in $head.Keys) { $request[$key] = $head[$key] }
    if ($isPlan) { $request.cavalierPlan = [ordered]@{ name = $Selection.Substring(5); sha256 = (Get-KmcVerdictTextSha256 $Selection) } }
    Write-Json (Get-RunPath $Run 'runtime-request.json') $request
    Write-Json (Get-RunPath $Run 'runtime-game-result.json') ($head + [ordered]@{ status = $Status; errors = $errors })
    Write-Json (Get-RunPath $Run 'runtime-result.json') ($head + [ordered]@{ status = $Status; modsRestored = $true; saveProtectionPassed = $true; gameResultSha256 = (Get-KmcVerdictSha256 (Get-RunPath $Run 'runtime-game-result.json')); errors = $errors })
    Write-Json (Get-RunPath $Run 'orchestration.json') ([ordered]@{ synthetic = $note; runId = $Run; status = $Status; stage = 'restored'; startedAtUtc = $Started })
    Write-Json (Get-RunPath $Run 'isolated-campaign-root.json') ([ordered]@{ synthetic = $note; runId = $Run; unexpectedLeaves = @() })
    Write-Json (Get-RunPath $Run 'cavalier-profile-settled.json') ([ordered]@{ synthetic = $note; runId = $Run; profileRestoredAndVerified = $true })
    Write-Json (Get-ReceiptPath $Run) ([ordered]@{ synthetic = $note; runId = $Run; token = $token; phase = 'restored'; modsDigestBefore = $b64; saveInventoryDigestBefore = $c64; restoredModsDigest = $b64; restoredSaveInventoryDigest = $c64
        modsRestored = $true; saveProtectionPassed = $true; baselineImmutable = $true; workingRestored = $true; saveWriteAllowlistPassed = $true; restorationErrors = @() })
}
function Get-KmcVerdictTextSha256([string]$Text) { $sha = [Security.Cryptography.SHA256]::Create(); try { return [BitConverter]::ToString($sha.ComputeHash($utf8.GetBytes($Text))).Replace('-', '').ToLowerInvariant() } finally { $sha.Dispose() } }
function Get-RunName([string]$Selection) { return ('synthetic-' + $Selection.Replace('/', '-') + '-01') }

$undo = New-Object Collections.Generic.List[object]
function Save-Before([string]$Path) { $undo.Add(@($Path, $(if (Test-Path -LiteralPath $Path) { [IO.File]::ReadAllBytes($Path) } else { $null }))) }
function Edit-Json([string]$Path, [scriptblock]$Change) { Save-Before $Path; $value = Read-KmcVerdictJson $Path; & $Change $value | Out-Null; Write-Json $Path $value }
# The ledger's own hashes follow the changed files, so that only the content is left to give it away.
function Set-Sealed($Book, [string]$Run) {
    foreach ($case in $Book.cases) { foreach ($attempt in @($case.attempts)) { if ($attempt.runId -ceq $Run) { $fresh = Get-KmcVerdictAttempt $lab $Run; $attempt.files = $fresh.files; $attempt.transactionSha256 = $fresh.transactionSha256 } } }
}
function Edit-Run($Book, [string]$Run, [string]$Leaf, [scriptblock]$Change) {
    Edit-Json (Get-RunPath $Run $Leaf) $Change
    if ($Leaf -ceq 'runtime-game-result.json') { $hash = Get-KmcVerdictSha256 (Get-RunPath $Run $Leaf); Edit-Json (Get-RunPath $Run 'runtime-result.json') { param($j) $j.gameResultSha256 = $hash } }
    Set-Sealed $Book $Run
}
function Edit-Receipt($Book, [string]$Run, [scriptblock]$Change) { Edit-Json (Get-ReceiptPath $Run) $Change; Set-Sealed $Book $Run }
function Get-Case($Book, [string]$Selection) { return @($Book.cases | Where-Object { $_.selection -ceq $Selection })[0] }
function Set-Unrun($Book, [string]$Selection) { $case = Get-Case $Book $Selection; $case.status = 'NOT RUN'; $case.attempts = @(); $case.next = 'Run it.'; Remove-Run (Get-RunName $Selection) }
function Remove-Run([string]$Run) { foreach ($path in @(@(if (Test-Path -LiteralPath (Get-RunPath $Run '')) { Get-ChildItem -LiteralPath (Get-RunPath $Run '') -File | ForEach-Object { $_.FullName } }) + (Get-ReceiptPath $Run))) { if (Test-Path -LiteralPath $path) { Save-Before $path; [IO.File]::Delete($path) } } }
function Undo-All { for ($i = $undo.Count - 1; $i -ge 0; $i--) { if ($null -eq $undo[$i][1]) { if (Test-Path -LiteralPath $undo[$i][0]) { [IO.File]::Delete($undo[$i][0]) } } else { [IO.File]::WriteAllBytes($undo[$i][0], $undo[$i][1]) } }; $undo.Clear() }
function Get-Book { return ($script:text | ConvertFrom-Json) }
# The author still claims a release; the verdict must be HOLD, for the expected reason.
function Refuse([string]$Name, [string]$Pattern, [scriptblock]$Change) {
    $book = Get-Book; & $Change $book | Out-Null
    $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -Contract $full; Undo-All
    $said = @($verdict.refusals) + @($verdict.gaps)
    Check ($verdict.recommendation -ceq 'HOLD' -and (Find-Text $said $Pattern) -and (Find-Text $verdict.refusals 'but its evidence gives "HOLD"')) ('refused: ' + $Name)
    if (-not (Find-Text $said $Pattern)) { foreach ($line in ($said | Select-Object -First 4)) { Write-Output ('        said: ' + $line) } }
}

try {
    # The contract's points that nothing can show yet get a stand-in, or no set could ever be complete.
    $full = @(Get-KmcVerdictContract); foreach ($point in $full) { if ($point.selections.Count -eq 0) { $point.selections = @('plan/synthetic-gap') } }
    $selections = @(Get-KmcVerdictSelections $full); $planNames = @($selections | Where-Object { $_ -clike 'plan/*' })
    Write-Text (Join-Path $source $KmcVerdictSwitchFile) 'switch = false'
    Write-Json (Join-Path $source 'scripts\runtime\cavalier-plans\manifest.json') ([ordered]@{ schema = 1; plans = @($planNames | ForEach-Object { [ordered]@{ name = $_.Substring(5); sha256 = (Get-KmcVerdictTextSha256 $_); runs = @((Get-RunName $_), ((Get-RunName $_) -replace '01$', '02')) } }) })
    [void](Invoke-SourceGit @('init','--quiet')); [void](Invoke-SourceGit @('add','-A')); [void](Invoke-SourceGit @('commit','--quiet','-m','reviewed')); $reviewed = (Invoke-SourceGit @('rev-parse','HEAD'))
    Write-Text (Join-Path $source $KmcVerdictSwitchFile) 'switch = true'; [void](Invoke-SourceGit @('commit','--quiet','-am','switch')); $script:commit = (Invoke-SourceGit @('rev-parse','HEAD'))
    $tree = (Invoke-SourceGit @('rev-parse','HEAD^{tree}')); $foreign = (Invoke-SourceGit @('commit-tree',$tree,'-m','unrelated'))

    Write-Text (Join-Path $lab 'artifacts\synthetic.zip') $note; $packageHash = Get-KmcVerdictSha256 (Join-Path $lab 'artifacts\synthetic.zip')
    Write-Json (Join-Path $lab 'artifacts\synthetic.zip.manifest.json') ([ordered]@{ synthetic = $note; generatedAtUtc = '2026-12-19T10:00:00.0000000Z'; commit = $script:commit; worktreeClean = $true; qualificationEligible = $true; packagePath = 'X:\elsewhere\synthetic.zip'; packageSha256 = $packageHash; dllSha256 = $a64; dllMvid = 'synthetic-mvid' })
    Write-Text (Join-Path $lab 'logs\gate.log') ((@($KmcVerdictGates | ForEach-Object { 'PASS FOCUSED ' + $_ + ' (1.0s)' }) + @(('TIER CANDIDATE PASS=30 FAIL=0 (' + $note + ')'), ('DLL=' + $a64.ToUpperInvariant() + ' SIZE=1'), ('GATE-EXIT=0 ELAPSED-MIN=1 HEAD=' + $script:commit))) -join "`r`n")
    $entries = @(); $minute = 0
    $cases = foreach ($selection in $selections) {
        $run = Get-RunName $selection; $minute++; $started = ([DateTimeOffset]'2026-12-19T11:00:00Z').AddMinutes($minute).ToString('o')
        if ($selection -clike 'manual/*') {
            $record = 'play/' + $run + '.json'
            Write-Json (Join-Path $lab $record) ([ordered]@{ synthetic = $note; schema = 'kmc-cavalier-play-1'; step = $selection.Substring(7); player = 'nobody'; dllSha256 = $a64; packageSha256 = $packageHash; mods = @('KingmakerMountedCombat'); mode = 'real time'; save = 'a copy'; startedAtUtc = $started
                expected = 'synthetic'; seen = 'synthetic'; result = 'PASS'; restored = $true; savesBefore = $c64; savesAfter = $c64 })
            $attempt = [ordered]@{ runId = $run; result = 'PASS'; cause = $null; record = $record; recordSha256 = (Get-KmcVerdictSha256 (Join-Path $lab $record)) }
        } else {
            New-SyntheticRun $selection $run 'PASS' $started; $attempt = Get-KmcVerdictAttempt $lab $run
            $entries += [ordered]@{ kind = 'native'; selection = ($selection + '/launch/' + $run); launch = $true; status = 'completed' }
        }
        [ordered]@{ selection = $selection; status = 'PASS'; attempts = @($attempt); blocked = $null; next = $null }
    }
    Write-Json (Join-Path $lab 'runtime-state\workflow-budgets\synthetic-budget.json') ([ordered]@{ synthetic = $note; entries = $entries })
    $script:text = [ordered]@{ schema = 'kmc-cavalier-verdict-1'; purpose = 'validator-test'; recommendation = 'CONSIDER FOR RELEASE'
        candidate = [ordered]@{ state = 'frozen'; reviewedCommit = $reviewed; commit = $script:commit; tree = $tree; dllSha256 = $a64; dllMvid = 'synthetic-mvid'; packageManifest = 'artifacts/synthetic.zip.manifest.json'; packageManifestSha256 = (Get-KmcVerdictSha256 (Join-Path $lab 'artifacts\synthetic.zip.manifest.json')); packageSha256 = $packageHash }
        regression = [ordered]@{ log = 'logs/gate.log'; logSha256 = (Get-KmcVerdictSha256 (Join-Path $lab 'logs\gate.log')) }; budgets = @('synthetic-budget'); cases = @($cases); uncovered = @(); earlier = @()
        reviews = @($KmcVerdictChildren | ForEach-Object { [ordered]@{ child = $_; verdict = 'accepted'; commit = $reviewed; rounds = '1'; next = $null } }); issues = @([ordered]@{ id = 'S1'; level = 'known'; status = 'open'; text = 'a known limit' }) } | ConvertTo-Json -Depth 12

    $complete = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -Contract $full
    foreach ($line in (@($complete.refusals) + @($complete.gaps) | Select-Object -First 6)) { Write-Output ('    complete set: ' + $line) }
    Check ($complete.label -ceq 'VALIDATOR TEST ONLY: CONSIDER FOR RELEASE' -and @($complete.rows | Where-Object { $_.status -cne 'PASS' }).Count -eq 0) ('the complete synthetic set passes, labeled as a validator test only (' + $selections.Count + ' cases, ' + $full.Count + ' points)')
    $posed = Get-KmcVerdict (Get-Book) $lab $source
    Check ($posed.recommendation -ceq 'HOLD' -and (Find-Text $posed.refusals 'never exchanged') -and (Find-Text $posed.refusals 'it is a synthetic sample')) 'the same set is refused as a qualification ledger'
    $book = Get-Book; $book.purpose = 'qualification'; $posed = Get-KmcVerdict $book $lab $source
    Check ($posed.recommendation -ceq 'HOLD' -and (Find-Text $posed.refusals 'it is a synthetic sample')) 'relabeled as a qualification, it is refused for its synthetic runs'
    $threw = $false; try { [void](Get-KmcVerdict $book $lab $source -Contract $full) } catch { $threw = $true }
    Check $threw 'a qualification cannot bring its own contract'

    # ---- 4. Deliberate corruptions of that set. Where a file changes, the ledger's hashes follow it unless the case is the hash itself.
    $one = 'plan/mighty-l11'; $run = Get-RunName $one
    Refuse 'zero cases' 'holds no cases' { param($b) $b.cases = @() }
    Refuse 'a case left out' 'exactly one case plan/flame-l5' { param($b) $b.cases = @($b.cases | Where-Object { $_.selection -cne 'plan/flame-l5' }) }
    Refuse 'a case twice' 'exactly one case plan/mighty-l11' { param($b) $b.cases = @($b.cases) + @(Get-Case $b $one) }
    Refuse 'an unknown case' 'knows no selection "plan/other"' { param($b) (Get-Case $b $one).selection = 'plan/other' }
    Refuse 'a pass without an attempt' 'declared PASS, but the evidence gives NOT RUN' { param($b) (Get-Case $b $one).attempts = @(); Remove-Run $run }
    Refuse 'an omitted path' '^Q09\.base \(base Paw, real time' { param($b) Set-Unrun $b 'plan/paw-base' }
    Refuse 'an omitted order' '^C12\.base\.Shroud \(base Shroud' { param($b) Set-Unrun $b 'plan/shroud-l15' }
    Refuse 'an omitted mode' '^Q10\.turns \(base Flame, turn-based' { param($b) Set-Unrun $b 'plan/flame-turns' }
    Refuse 'a missing negative control' '^Q04\.cancel \(negative control, real time' { param($b) Set-Unrun $b 'cavalier-strike-stop' }
    Refuse 'an open case without its next step' 'needs its next step' { param($b) Set-Unrun $b $one; (Get-Case $b $one).next = '' }
    Refuse 'a blocked case without a cause' 'needs its cause and reason' { param($b) Set-Unrun $b $one; $case = Get-Case $b $one; $case.status = 'BLOCKED'; $case.blocked = [pscustomobject]@{ cause = 'bad luck'; reason = 'none' } }
    Refuse 'a status that is none' '"OK" is no status' { param($b) (Get-Case $b $one).status = 'OK' }
    Refuse 'a changed evidence file' 'runtime-game-result\.json is not the one the ledger hashed' { param($b) Edit-Json (Get-RunPath $run 'runtime-game-result.json') { param($j) $j.errors = @('late') } }
    Refuse 'an extra evidence file' 'does not list its file late\.json' { param($b) Save-Before (Get-RunPath $run 'late.json'); Write-Text (Get-RunPath $run 'late.json') '{}' }
    Refuse 'a missing evidence file' 'orchestration\.json is gone' { param($b) Save-Before (Get-RunPath $run 'orchestration.json'); [IO.File]::Delete((Get-RunPath $run 'orchestration.json')) }
    Refuse 'a missing evidence folder' 'names no run|evidence folder is missing|has no request' { param($b) Remove-Run $run }
    Refuse 'an older build''s pass' 'of another build than the candidate' { param($b) foreach ($leaf in @('runtime-request.json','runtime-game-result.json','runtime-result.json')) { Edit-Run $b $run $leaf { param($j) $j.commit = $reviewed; $j.dllSha256 = $b64 } } }
    Refuse 'an older build behind a new request' 'runtime-game-result\.json is of another build' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.dllSha256 = $b64 } }
    Refuse 'foreign evidence' 'belongs to another run' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.runId = 'synthetic-other-01' } }
    Refuse 'a game record of another request' 'not of the request beside it' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.transactionToken = $b64 } }
    Refuse 'stale evidence' 'started before the package was built' { param($b) Edit-Run $b $run 'orchestration.json' { param($j) $j.startedAtUtc = '2026-12-19T09:59:59.0000000Z' } }
    Refuse 'another plan text' 'plan text is not the candidate' { param($b) Edit-Run $b $run 'runtime-request.json' { param($j) $j.cavalierPlan.sha256 = $b64 } }
    Refuse 'another plan' 'did not play plan/mighty-l11' { param($b) Edit-Run $b $run 'runtime-request.json' { param($j) $j.cavalierPlan.name = 'supreme-l20' } }
    Refuse 'a run the plan list does not declare' 'does not declare this run' { param($b) New-SyntheticRun $one 'synthetic-undeclared-01' 'PASS' '2026-12-19T15:00:00Z'; foreach ($f in @(Get-ChildItem -LiteralPath (Get-RunPath 'synthetic-undeclared-01' '') -File)) { $undo.Add(@($f.FullName, $null)) }; $undo.Add(@((Get-ReceiptPath 'synthetic-undeclared-01'), $null)); (Get-Case $b $one).attempts = @((Get-Case $b $one).attempts) + @(Get-KmcVerdictAttempt $lab 'synthetic-undeclared-01') }
    Refuse 'another scenario' 'did not run cavalier-removal' { param($b) foreach ($leaf in @('runtime-request.json','runtime-game-result.json','runtime-result.json')) { Edit-Run $b (Get-RunName 'cavalier-removal') $leaf { param($j) $j.scenario = 'cavalier-public-cold' } } }
    Refuse 'a failure called a pass' 'the launcher recorded FAIL, not PASS' { param($b) Edit-Run $b $run 'runtime-result.json' { param($j) $j.status = 'FAIL' } }
    Refuse 'a pass over a failed game record' 'its records hold a failure' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.status = 'FAIL' } }
    Refuse 'a verdict over another game record' 'judged another game record' { param($b) Edit-Json (Get-RunPath $run 'runtime-result.json') { param($j) $j.gameResultSha256 = $b64 }; Set-Sealed $b $run }
    Refuse 'one run for two cases' 'one run is listed twice' { param($b) (Get-Case $b 'plan/supreme-l20').attempts = @((Get-Case $b $one).attempts) }
    Refuse 'a pending restoration' 'its restoration is not complete' { param($b) Edit-Receipt $b $run { param($j) $j.phase = 'launched' } }
    Refuse 'restored saves that differ' 'differ from those before the run' { param($b) Edit-Receipt $b $run { param($j) $j.restoredSaveInventoryDigest = $b64 } }
    Refuse 'no restoration receipt' 'has no restoration receipt' { param($b) Save-Before (Get-ReceiptPath $run); [IO.File]::Delete((Get-ReceiptPath $run)); Set-Sealed $b $run }
    Refuse 'the receipt of another run' 'receipt belongs to another run' { param($b) Edit-Receipt $b $run { param($j) $j.token = $b64 } }
    Refuse 'a profile not put back' 'not recorded as put back' { param($b) Edit-Run $b $run 'cavalier-profile-settled.json' { param($j) $j.profileRestoredAndVerified = $false } }
    Refuse 'another run''s restoration still pending' 'Restoration of synthetic-stranger-01 is pending' { param($b) $path = Get-ReceiptPath 'synthetic-stranger-01'; Save-Before $path; Write-Json $path ([ordered]@{ runId = 'synthetic-stranger-01'; phase = 'launched' }) }
    Refuse 'a live transaction' 'holds a live transaction' { param($b) $path = Join-Path $lab 'runtime-state\active-transaction.lock'; Save-Before $path; Write-Text $path 'x' }
    Refuse 'a failed attempt that nobody listed' 'Run synthetic-plan-mighty-l11-02 used the candidate and is not listed' { param($b) New-SyntheticRun $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T15:00:00Z'; foreach ($f in @(Get-ChildItem -LiteralPath (Get-RunPath 'synthetic-plan-mighty-l11-02' '') -File)) { $undo.Add(@($f.FullName, $null)) }; $undo.Add(@((Get-ReceiptPath 'synthetic-plan-mighty-l11-02'), $null)) }
    Refuse 'a launch that left no evidence' 'Launch synthetic-lost-01 of budget synthetic-budget \(failed\) is not listed' { param($b) Edit-Json (Join-Path $lab 'runtime-state\workflow-budgets\synthetic-budget.json') { param($j) $j.entries = @($j.entries) + @([pscustomobject]@{ kind = 'native'; selection = 'plan/x/launch/synthetic-lost-01'; launch = $true; status = 'failed' }) } }
    Refuse 'no budget named' 'names no workflow budget' { param($b) $b.budgets = @() }
    Refuse 'a play step on another build' 'played on another build' { param($b) $at = (Get-Case $b 'manual/M1').attempts[0]; Edit-Json (Join-Path $lab $at.record) { param($j) $j.dllSha256 = $b64 }; $at.recordSha256 = Get-KmcVerdictSha256 (Join-Path $lab $at.record) }
    Refuse 'a play step whose saves changed' 'saves and mods are not recorded as put back' { param($b) $at = (Get-Case $b 'manual/M3').attempts[0]; Edit-Json (Join-Path $lab $at.record) { param($j) $j.savesAfter = $b64 }; $at.recordSha256 = Get-KmcVerdictSha256 (Join-Path $lab $at.record) }
    Refuse 'a play record outside the lab' 'play record is missing' { param($b) (Get-Case $b 'manual/M2').attempts[0].record = '..\record.json' }
    Refuse 'another source tree' 'source tree is not the one' { param($b) $b.candidate.tree = $reviewed }
    Refuse 'a candidate that is not the reviewed source' 'not the reviewed source with the public switch' { param($b) $b.candidate.reviewedCommit = $foreign }
    Refuse 'a changed package' 'has other bytes' { param($b) $path = Join-Path $lab 'artifacts\synthetic.zip'; Save-Before $path; Write-Text $path 'other' }
    Refuse 'a package from a dirty tree' 'not built clean from the candidate' { param($b) $path = Join-Path $lab 'artifacts\synthetic.zip.manifest.json'; Edit-Json $path { param($j) $j.worktreeClean = $false }; $b.candidate.packageManifestSha256 = Get-KmcVerdictSha256 $path }
    Refuse 'no frozen candidate' 'attempt without a sound candidate' { param($b) $b.candidate = [pscustomobject]@{ state = 'not frozen' } }
    Refuse 'a gate log of another commit' 'not a passed Candidate gate' { param($b) $path = Join-Path $lab 'logs\gate.log'; Save-Before $path; Write-Text $path ([IO.File]::ReadAllText($path).Replace($script:commit, $reviewed)); $b.regression.logSha256 = Get-KmcVerdictSha256 $path }
    Refuse 'a gate that left out the 240 level records' 'did not include Test-CavalierCatalog\.ps1' { param($b) $path = Join-Path $lab 'logs\gate.log'; Save-Before $path; Write-Text $path ([IO.File]::ReadAllText($path).Replace('PASS FOCUSED Test-CavalierCatalog.ps1', 'SKIP')); $b.regression.logSha256 = Get-KmcVerdictSha256 $path }
    Refuse 'no gate' 'Candidate gate on the candidate is not recorded' { param($b) $b.regression.log = $null }
    Refuse 'a child without a review' 'Child 06B is not accepted' { param($b) @($b.reviews | Where-Object { $_.child -ceq '06B' })[0].verdict = 'open' }
    Refuse 'a child left out' 'exactly one review entry for 04C' { param($b) $b.reviews = @($b.reviews | Where-Object { $_.child -cne '04C' }) }
    Refuse 'a review of source that is not inside' 'reviewed commit is not in the candidate' { param($b) $b.reviews[0].commit = $foreign }
    Refuse 'an open blocking issue' 'Open blocking issue S1' { param($b) $b.issues[0].level = 'blocking' }

    # ---- 5. Mixed results: each state by its own evidence, HOLD, and the gap with its next step.
    $book = Get-Book; $book.recommendation = 'HOLD'; $second = 'synthetic-plan-supreme-l20-02'
    New-SyntheticRun 'plan/supreme-l20' $second 'FAIL' '2026-12-19T16:00:00Z'; foreach ($f in @(Get-ChildItem -LiteralPath (Get-RunPath $second '') -File)) { $undo.Add(@($f.FullName, $null)) }; $undo.Add(@((Get-ReceiptPath $second), $null))
    $case = Get-Case $book 'plan/supreme-l20'; $failed = Get-KmcVerdictAttempt $lab $second; $failed.cause = 'a synthetic failure'; $case.attempts = @($case.attempts) + @($failed); $case.status = 'FAIL'; $case.next = 'Correct it, then run the next declared run ID.'
    Set-Unrun $book 'plan/charge-tb'; $case = Get-Case $book 'plan/charge-tb'; $case.status = 'BLOCKED'; $case.blocked = [pscustomobject]@{ cause = 'technical'; reason = 'The plan is not written.' }; $case.next = 'Write the plan.'
    Set-Unrun $book 'plan/marks-l12'; (Get-Case $book 'plan/marks-l12').next = 'Run it on the candidate.'
    $mixed = Get-KmcVerdict $book $lab $source -ValidatorTest -Contract $full
    $states = @{}; foreach ($row in $mixed.rows) { $states[$row.row] = $row.status }
    foreach ($line in $mixed.refusals) { Write-Output ('    mixed set: ' + $line) }
    Check ($mixed.refusals.Count -eq 0 -and $mixed.label -ceq 'VALIDATOR TEST ONLY: HOLD') 'mixed results make a valid ledger and HOLD'
    Check ($mixed.cases['plan/mighty-l11'] -ceq 'PASS' -and $mixed.cases['plan/supreme-l20'] -ceq 'FAIL' -and $mixed.cases['plan/charge-tb'] -ceq 'BLOCKED' -and $mixed.cases['plan/marks-l12'] -ceq 'NOT RUN') 'PASS, FAIL, BLOCKED and NOT RUN stay apart per case; the last attempt decides'
    Check ($states['Q01'] -ceq 'PASS' -and $states['Q05'] -ceq 'FAIL' -and $states['Q04'] -ceq 'BLOCKED' -and $states['Q03'] -ceq 'NOT RUN') 'and per Q row'
    Check (Find-Text $mixed.gaps '^Q04\.rider \(turn-based, the rider first in initiative\): BLOCKED\. The plan is not written\. Next: Write the plan\.$') 'a gap names the point, its mode, its state, the cause and the next step'
    Check (Find-Text $mixed.gaps '^C12\.base\.Sword \(base Sword, played once\): FAIL') 'a pass beside it does not hide a failure'
    foreach ($attempt in (Get-Case $book 'plan/supreme-l20').attempts) { $attempt.cause = $null }
    $quiet = Get-KmcVerdict $book $lab $source -ValidatorTest -Contract $full; Undo-All
    Check (Find-Text $quiet.refusals 'a failed attempt needs its cause') 'a listed failure without its cause is refused'
    $again = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -Contract $full
    Check ($again.label -ceq $complete.label) 'every corruption was undone: the complete set passes again'

    # ---- 6. The same rules on real evidence: the Sprint 04 milestone, read only. It is an older build, so it can never qualify this class.
    $real = 'b6febe99821c49188c86e33c4e39487bd2088577'; $package = Join-Path $LabRoot 'artifacts\KingmakerMountedCombat-0.2.22-cav04-combined-b6febe99-diagnostic.zip.manifest.json'
    if ((Test-Path -LiteralPath $package) -and (Invoke-KmcVerdictGit $repo @('cat-file','-e',($real + '^{commit}'))).code -eq 0 -and @('mighty-l11-02','mighty-l11-01' | Where-Object { -not (Test-Path -LiteralPath (Join-Path $LabRoot ('runtime-evidence\cav04-plan-' + $_))) }).Count -eq 0) {
        $manifest = Read-KmcVerdictJson $package
        $candidate = [pscustomobject]@{ commit = $real; reviewed = $real; dllSha256 = [string]$manifest.dllSha256; dllMvid = [string]$manifest.dllMvid; packageSha256 = [string]$manifest.packageSha256; packagedAt = (ConvertTo-KmcVerdictTime $manifest.generatedAtUtc)
            plans = @(((Invoke-KmcVerdictGit $repo @('show',($real + ':scripts/runtime/cavalier-plans/manifest.json'))).lines -join "`n" | ConvertFrom-Json).plans) }
        $good = Test-KmcVerdictRun (Get-KmcVerdictAttempt $LabRoot 'cav04-plan-mighty-l11-02') 'plan/mighty-l11' $candidate $LabRoot $false
        foreach ($line in (@($good.wrong) + @($good.pending))) { Write-Output ('    real pass: ' + $line) }
        Check ($good.wrong.Count -eq 0 -and $good.pending.Count -eq 0) 'real evidence: the restored pass of cav04-plan-mighty-l11-02 is bound to its own build'
        $old = Get-KmcVerdictAttempt $LabRoot 'cav04-plan-mighty-l11-01'; $old.result = 'PASS'; $bad = Test-KmcVerdictRun $old 'plan/mighty-l11' $candidate $LabRoot $false
        Check ((Find-Text $bad.wrong 'another build than the candidate') -and (Find-Text $bad.wrong 'recorded FAIL, not PASS')) 'real evidence: the failed run of the build before it is refused as its pass'
        $swap = Test-KmcVerdictRun (Get-KmcVerdictAttempt $LabRoot 'cav04-plan-mighty-l11-02') 'plan/supreme-l20' $candidate $LabRoot $false
        Check (Find-Text $swap.wrong 'did not play plan/supreme-l20') 'real evidence: a pass counts for its own plan only'
    } else { Write-Output '    UNASSESSED the Sprint 04 evidence is not on this machine; its three checks did not run' }
} finally { if (Test-Path -LiteralPath $temp) { Get-ChildItem -LiteralPath $temp -Recurse -Force -File | ForEach-Object { $_.IsReadOnly = $false }; Remove-Item -LiteralPath $temp -Recurse -Force } }
Write-Output ('  CAVALIER VERDICT PASS=' + $script:pass + ' FAIL=' + $script:fail + '; rules and synthetic records only, no native qualification')
if ($script:fail -ne 0) { exit 1 }
