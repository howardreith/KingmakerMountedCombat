# Focused gate of Sprint 08C (C08C-1): the Cavalier qualification ledger and its rules (scripts/cavalier/CavalierVerdict.ps1).
#   no parameter        the gate: the contract against the charter, the tracked ledger and its page, a complete synthetic set with deliberate
#                       corruptions, mixed results, and real evidence, real incidents and a real gate log where the lab has them.
#   -Ledger <path>      reads one ledger against the lab and prints its verdict. Exit 0: valid, HOLD or not. Exit 2: it claims too much.
#   -DescribeRun <id>   prints what the ledger must say about one run, with its launch and hashes, to be put into its case.
# It reads the lab and writes below its own temporary folder, beside one checkout of a candidate's source below the lab's analysis-cache while that
# source's readers are asked. Nothing here starts the game, the launcher or a budget.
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
    try { $verdict = Get-KmcVerdict (Read-KmcVerdictJson ([IO.Path]::GetFullPath($Ledger))) $LabRoot $repo } finally { Clear-KmcVerdictSources }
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
function Get-Text([string]$Text) { return (Get-KmcVerdictHash ([Text.Encoding]::UTF8.GetBytes($Text))) }

# ---- 1. The contract against the charter: every point quotes its row, and nothing of a row's setup or pass signal is left unquoted.
$contract = Get-KmcVerdictContract; $points = @($contract.points)
$charter = [IO.File]::ReadAllText((Join-Path $repo ([string]$contract.charter))); $matrix = @{}
foreach ($line in ($charter -split "`r?`n")) { if ($line -cmatch '^\| (Q[0-9]{2}) \| (.+) \| (.+) \|$') { $matrix[$Matches[1]] = @($Matches[2], $Matches[3]) } }
Check ($matrix.Count -eq 12 -and @($matrix.Keys | Where-Object { $row = $_; @($points | Where-Object { $_.id -clike ($row + '.*') }).Count -eq 0 }).Count -eq 0) ('the charter''s twelve rows all have points: ' + $points.Count + ', ' + @($points | Where-Object { $_.control }).Count + ' of them negative controls')
$strange = @(foreach ($point in $points) { $row = ([string]$point.id -split '\.')[0]; if ($row -ceq 'C12') { if (-not $charter.Contains([string]$point.signal)) { $point.id } } elseif (-not $matrix[$row][0].Contains([string]$point.setup) -or -not $matrix[$row][1].Contains([string]$point.signal)) { $point.id } })
Check ($strange.Count -eq 0) ('every point quotes its row''s own setup and pass signal' + $(if ($strange.Count) { ': not ' + ($strange -join ', ') }))
$unquoted = @(foreach ($row in @($matrix.Keys | Sort-Object)) { foreach ($side in 0, 1) {
    $text = $matrix[$row][$side]; $open = New-Object bool[] $text.Length
    foreach ($point in @($points | Where-Object { $_.id -clike ($row + '.*') })) { $quote = $(if ($side -eq 0) { [string]$point.setup } else { [string]$point.signal }); for ($at = $text.IndexOf($quote, [StringComparison]::Ordinal); $at -ge 0; $at = $text.IndexOf($quote, $at + 1, [StringComparison]::Ordinal)) { for ($i = $at; $i -lt $at + $quote.Length; $i++) { $open[$i] = $true } } }
    $left = -join @(for ($i = 0; $i -lt $text.Length; $i++) { if (-not $open[$i]) { $text[$i] } else { '~' } }); if ($left -cmatch '[A-Za-z0-9]') { $row + ': ' + ($left -creplace '~+', ' ') }
} })
Check ($unquoted.Count -eq 0) ('nothing of a row is left without a point' + $(if ($unquoted.Count) { ': ' + ($unquoted -join '; ') }))
Check (@($points | Group-Object id | Where-Object { $_.Count -ne 1 }).Count -eq 0) 'every point has one name'
$orders = @('Sword','Lion','Cockatrice','Shroud','Paw','Flame')
Check (@(foreach ($path in @('base','Gendarme')) { foreach ($order in $orders) { if (@($points | Where-Object { $_.id -ceq ('C12.' + $path + '.' + $order) -and $_.path -ceq $path -and $_.order -ceq $order }).Count -ne 1) { $path + $order } } }).Count -eq 0) 'all twelve pairs of path and order must be played'
Check (@(foreach ($pair in @(@('Q05','Sword'),@('Q06','Lion'),@('Q07','Cockatrice'),@('Q08','Shroud'),@('Q09','Paw'),@('Q10','Flame'))) { foreach ($path in @('base','Gendarme')) { if (@($points | Where-Object { $_.id -clike ($pair[0] + '.*') -and $_.path -ceq $path -and $_.order -ceq $pair[1] }).Count -eq 0) { $pair[0] + $path } } }).Count -eq 0) 'Q05 to Q10 ask for their order on both paths'
Check (@(foreach ($row in @('Q03','Q04','Q05','Q06','Q07','Q08','Q09','Q10')) { foreach ($mode in @('RT','TB')) { if (@($points | Where-Object { $_.id -clike ($row + '.*') -and $_.mode -ceq $mode }).Count -eq 0) { $row + $mode } } }).Count -eq 0) 'the combat rows Q03 to Q10 ask for both combat modes'
$named = @{}; foreach ($row in @($contract.observations)) { $named[[string]$row.selection + '|' + [string]$row.name] = $true }
$bare = @(foreach ($point in $points) { foreach ($way in @($point.shown)) { $parts = @($way); if ($parts.Count -lt 2) { $point.id }; $own = [string]$parts[0] -cmatch '^(plan/|manual/|cavalier-tactician-|cavalier-banner-)'; foreach ($name in @($parts | Select-Object -Skip 1)) { if (-not $own -and -not $named.ContainsKey([string]$parts[0] + '|' + $name)) { $point.id } } } })
Check ($bare.Count -eq 0) ('every way to show a point names an assertion or an observation' + $(if ($bare.Count) { ': not ' + ($bare -join ', ') }))
# Two gates come with the scenarios of 08B; every other one is a script of this tree.
$absent = @($contract.gates | Where-Object { -not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $_)) -and $_ -cnotin @('Test-CavalierPlan.ps1','Test-CavalierPublic.ps1') })
Check ($absent.Count -eq 0) ('the required gates are real scripts' + $(if ($absent.Count) { ': not ' + ($absent -join ', ') }))

# ---- 2. The tracked ledger says what is true today, and its page shows the same.
$tracked = Read-KmcVerdictJson (Join-Path $repo 'docs\missions\cavalier\SPRINT-08C-LEDGER.json'); $now = Get-KmcVerdict $tracked $LabRoot $repo
foreach ($text in $now.refusals) { Write-Output ('    tracked ledger refused: ' + $text) }
Check ($now.refusals.Count -eq 0) 'the tracked ledger claims nothing its evidence does not carry'
Check ($now.recommendation -ceq [string]$tracked.recommendation) ('the tracked ledger gives the computed recommendation: ' + $now.recommendation)
$page = [IO.File]::ReadAllText((Join-Path $repo 'docs\missions\cavalier\SPRINT-08C-VERDICT.md'))
$differs = @(foreach ($row in $now.rows) { if ($page -cnotmatch ('(?m)^\| ' + $row.row + '\b[^|]*\| ' + [regex]::Escape($row.status) + ' \| ' + $row.passed + ' of ' + $row.of + ' \|')) { $row.row + ' ' + $row.status + ' ' + $row.passed + ' of ' + $row.of } })
Check ($differs.Count -eq 0) ('the page shows the computed status of every row' + $(if ($differs.Count) { ': not ' + ($differs -join ', ') }))

# ---- 3. A complete set, made here. VALIDATOR TEST ONLY: no game ran, and every file says so.
$temp = Join-Path ([IO.Path]::GetTempPath()) ('kmc-verdict-' + [Guid]::NewGuid().ToString('N')); $lab = Join-Path $temp 'lab'; $source = Join-Path $temp 'source'
$utf8 = New-Object Text.UTF8Encoding($false); $note = 'VALIDATOR TEST ONLY, no game ran'; $b64 = 'b' * 64; $c64 = 'c' * 64
function Write-Text([string]$Path, [string]$Text) { [void][IO.Directory]::CreateDirectory((Split-Path -Parent $Path)); [IO.File]::WriteAllText($Path, $Text, $utf8) }
function Write-Json([string]$Path, $Value) { Write-Text $Path (ConvertTo-Json -InputObject $Value -Depth 12) }
function Invoke-SourceGit([string[]]$Arguments) {
    $result = Invoke-KmcVerdictGit $source (@('-c','user.name=validator test','-c','user.email=validator@example.invalid','-c','commit.gpgsign=false','-c','core.autocrlf=false') + $Arguments)
    if ($result.code -ne 0) { throw ('The synthetic source failed: git ' + ($Arguments -join ' ')) }
    return $result.lines
}
function New-SourceCommit([string]$Message) { [void](Invoke-SourceGit @('add','-A')); [void](Invoke-SourceGit @('commit','--quiet','-m',$Message)); return [string](Invoke-SourceGit @('rev-parse','HEAD')) }
function New-Package([string]$Name, [string]$Commit, [byte[]]$Dll) {
    Add-Type -AssemblyName System.IO.Compression; Add-Type -AssemblyName System.IO.Compression.FileSystem
    $path = Join-Path $lab ('artifacts\' + $Name + '.zip'); [void][IO.Directory]::CreateDirectory((Split-Path -Parent $path)); $files = [ordered]@{ 'KingmakerMountedCombat/Info.json' = $utf8.GetBytes('{"note":"' + $note + '"}'); $KmcVerdictDllEntry = $Dll }
    if (Test-Path -LiteralPath $path) { [IO.File]::Delete($path) }
    $zip = [IO.Compression.ZipFile]::Open($path, [IO.Compression.ZipArchiveMode]::Create)
    try { foreach ($key in $files.Keys) { $stream = $zip.CreateEntry($key).Open(); try { $stream.Write($files[$key], 0, $files[$key].Length) } finally { $stream.Dispose() } } } finally { $zip.Dispose() }
    Write-Json ($path + '.manifest.json') ([ordered]@{ synthetic = $note; generatedAtUtc = '2026-12-19T10:00:00.0000000Z'; commit = $Commit; worktreeClean = $true; qualificationEligible = $true; packagePath = 'X:\elsewhere\' + $Name + '.zip'; packageSha256 = (Get-KmcVerdictSha256 $path)
        dllSha256 = (Get-KmcVerdictHash $Dll); dllMvid = 'synthetic-mvid'; entries = @($files.Keys | ForEach-Object { [ordered]@{ path = $_; sha256 = (Get-KmcVerdictHash $files[$_]) } }) })
    return [ordered]@{ packageManifest = 'artifacts/' + $Name + '.zip.manifest.json'; packageManifestSha256 = (Get-KmcVerdictSha256 ($path + '.manifest.json')); packageSha256 = (Get-KmcVerdictSha256 $path) }
}
function Get-RunPath([string]$Run, [string]$Leaf) { return (Join-Path $lab ('runtime-evidence\' + $Run + '\' + $Leaf)) }
function Get-ReceiptPath([string]$Run, [string]$Kind = 'run-transactions') { return (Join-Path $lab ('runtime-state\' + $Kind + '\' + $Run + '.json')) }
function Get-RunName([string]$Selection) { return ('synthetic-' + $Selection.Replace('/', '-') + '-01') }
$budgetPath = Join-Path $lab 'runtime-state\workflow-budgets\synthetic-budget.json'; $script:entries = New-Object Collections.Generic.List[object]
function Write-Budget { Write-Json $budgetPath ([ordered]@{ synthetic = $note; budgetId = 'synthetic-budget'; entries = $script:entries.ToArray() }) }
function Add-Launch([string]$Selection, [string]$Run, [string]$Status, [DateTimeOffset]$Started, [string]$Id = '') {
    $id = $(if ($Id) { $Id } else { 'synthetic-budget:' + $Run }); $key = $(if ($Selection -clike 'plan/*') { 'cavalier-plan/' + $Selection.Substring(5) } else { $Selection + '/-' })
    $script:entries.Add([ordered]@{ entryId = $id; kind = 'native'; selection = $key + '/launch/' + $Run; launch = $true; status = $Status; startedUtc = $Started.AddSeconds(-30).ToString('o'); endedUtc = $Started.AddSeconds(25).ToString('o') }); return $id
}
# One run in the shape the launcher leaves behind. What its stand-in reader will assert is in "shown", by name.
function New-SyntheticRun([string]$Selection, [string]$Run, [string]$Status, [string]$When, $Names) {
    $isPlan = $Selection -clike 'plan/*'; $token = Get-Text $Run; $errors = @(if ($Status -cne 'PASS') { 'a synthetic failure' }); $started = [DateTimeOffset]$When; $scenario = $(if ($isPlan) { 'cavalier-plan' } else { $Selection })
    $head = [ordered]@{ synthetic = $note; schemaVersion = 1; runId = $Run; scenario = $scenario; commit = $script:commit; dllSha256 = $script:dll; dllMvid = 'synthetic-mvid'; transactionToken = $token }
    $request = [ordered]@{}; foreach ($key in $head.Keys) { $request[$key] = $head[$key] }
    if ($isPlan) { $request.cavalierPlan = [ordered]@{ name = $Selection.Substring(5); sha256 = (Get-Text $Selection) } }
    Write-Json (Get-RunPath $Run 'runtime-request.json') $request
    Write-Json (Get-RunPath $Run 'runtime-game-result.json') ($head + [ordered]@{ status = $Status; errors = $errors; processId = 7; cavalierIsolatedCold = [ordered]@{ steps = @('one','two'); shown = @($Names | ForEach-Object { [ordered]@{ name = [string]$_; held = $true } }) } })
    Write-Json (Get-RunPath $Run 'runtime-result.json') ($head + [ordered]@{ status = $Status; startedAtUtc = $started.ToString('o'); modsRestored = $true; saveProtectionPassed = $true; gameResultSha256 = (Get-KmcVerdictSha256 (Get-RunPath $Run 'runtime-game-result.json')); errors = $errors })
    Write-Json (Get-RunPath $Run 'orchestration.json') ([ordered]@{ synthetic = $note; runId = $Run; scenario = $scenario; status = $Status; stage = 'restored'; startedAtUtc = $started.ToString('o'); combinedTransactionState = 'X:\lab\runtime-state\run-transactions\' + $Run + '.json'; kingmakerProcessId = 7; completedAtUtc = $started.AddSeconds(20).ToString('o') })
    Write-Json (Get-RunPath $Run 'cavalier-display-start.json') ([ordered]@{ synthetic = $note; runId = $Run })
    Write-Json (Get-RunPath $Run 'cavalier-profile-settled.json') ([ordered]@{ synthetic = $note; runId = $Run; profileRestoredAndVerified = $true })
    $observer = $Selection -ceq 'cavalier-removal-absent'; if ($observer) { foreach ($leaf in @('observer-request.json','observer-result.json')) { Write-Json (Get-RunPath $Run $leaf) ([ordered]@{ synthetic = $note; runId = $Run }) } }
    Write-Json (Get-ReceiptPath $Run) ([ordered]@{ synthetic = $note; runId = $Run; token = $token; phase = 'restored'; preparedAtUtc = $started.AddSeconds(2).ToString('o'); restoredAtUtc = $started.AddSeconds(18).ToString('o'); modsDigestBefore = $b64; saveInventoryDigestBefore = $c64; restoredModsDigest = $b64; restoredSaveInventoryDigest = $c64
        modsRestored = $true; saveProtectionPassed = $true; baselineImmutable = $true; workingRestored = $true; saveWriteAllowlistPassed = $true; restorationErrors = @() })
    Write-Json (Get-ReceiptPath $Run 'transactions') ([ordered]@{ synthetic = $note; runId = $Run; token = $token; phase = 'restored'; preparedAtUtc = $started.AddSeconds(3).ToString('o'); packageSha256 = $(if ($observer) { $script:observerHash } else { $script:packageHash }); beforeDigest = $b64; restoredDigest = $b64 })
}

$undo = New-Object Collections.Generic.List[object]; $kept = $null
function Save-Before([string]$Path) { $undo.Add(@($Path, $(if (Test-Path -LiteralPath $Path) { [IO.File]::ReadAllBytes($Path) } else { $null }))) }
function Read-Own([string]$Path) { return ([IO.File]::ReadAllText($Path) | ConvertFrom-Json) }
function Edit-Json([string]$Path, [scriptblock]$Change) { Save-Before $Path; $value = Read-Own $Path; & $Change $value | Out-Null; Write-Json $Path $value }
# The ledger's own hashes follow the changed files, so that only the content is left to give it away.
function Set-Sealed($Book, [string]$Run) {
    foreach ($case in $Book.cases) { foreach ($attempt in @($case.attempts)) { $native = $(if ($case.selection -clike 'manual/*') { $attempt.guard } else { $attempt }); if ($native.runId -ceq $Run) { $fresh = Get-KmcVerdictAttempt $lab $Run; foreach ($name in @('files','transactionSha256','stagingSha256')) { $native.$name = $fresh.$name } } } }
}
function Edit-Run($Book, [string]$Run, [string]$Leaf, [scriptblock]$Change) {
    Edit-Json (Get-RunPath $Run $Leaf) $Change
    if ($Leaf -ceq 'runtime-game-result.json') { $hash = Get-KmcVerdictSha256 (Get-RunPath $Run $Leaf); Edit-Json (Get-RunPath $Run 'runtime-result.json') { param($j) $j.gameResultSha256 = $hash } }
    Set-Sealed $Book $Run
}
function Edit-Receipt($Book, [string]$Run, [scriptblock]$Change, [string]$Kind = 'run-transactions') { Edit-Json (Get-ReceiptPath $Run $Kind) $Change; Set-Sealed $Book $Run }
function Edit-Budget([scriptblock]$Change) { Edit-Json $budgetPath $Change }
function Get-Entry($Budget, [string]$Run) { return @($Budget.entries | Where-Object { $_.selection.EndsWith('/launch/' + $Run) })[0] }
function Get-Case($Book, [string]$Selection) { return @($Book.cases | Where-Object { $_.selection -ceq $Selection })[0] }
function Remove-Run([string]$Run) { foreach ($path in @(@(if (Test-Path -LiteralPath (Get-RunPath $Run '')) { Get-ChildItem -LiteralPath (Get-RunPath $Run '') -File | ForEach-Object { $_.FullName } }) + (Get-ReceiptPath $Run) + (Get-ReceiptPath $Run 'transactions'))) { if (Test-Path -LiteralPath $path) { Save-Before $path; [IO.File]::Delete($path) } } }
function Remove-Launch([string]$Run) { Edit-Budget { param($j) $j.entries = @($j.entries | Where-Object { -not $_.selection.EndsWith('/launch/' + $Run) }) } }
function Set-Unrun($Book, [string]$Selection) { $case = Get-Case $Book $Selection; $case.status = 'NOT RUN'; $case.attempts = @(); $case.next = 'Run it.'; Remove-Run (Get-RunName $Selection); Remove-Launch (Get-RunName $Selection) }
# A further run beside the set, with its launch; everything of it goes with the undo.
function Add-Run($Book, [string]$Selection, [string]$Run, [string]$Status, [string]$When, $Names) {
    Save-Before $budgetPath; $count = $script:entries.Count; $id = Add-Launch $Selection $Run $(if ($Status -ceq 'PASS') { 'completed' } else { 'failed' }) ([DateTimeOffset]$When); $budget = Read-Own $budgetPath; $budget.entries = @($budget.entries) + @($script:entries[$count]); $script:entries.RemoveAt($count); Write-Json $budgetPath $budget
    New-SyntheticRun $Selection $Run $Status $When $Names
    foreach ($file in @(Get-ChildItem -LiteralPath (Get-RunPath $Run '') -File)) { $undo.Add(@($file.FullName, $null)) }; foreach ($kind in @('run-transactions','transactions')) { $undo.Add(@((Get-ReceiptPath $Run $kind), $null)) }
    $attempt = Get-KmcVerdictAttempt $lab $Run; if ($Status -cne 'PASS') { $attempt.cause = 'a synthetic failure' }; return $attempt
}
function Undo-All { for ($i = $undo.Count - 1; $i -ge 0; $i--) { if ($null -eq $undo[$i][1]) { if (Test-Path -LiteralPath $undo[$i][0]) { [IO.File]::Delete($undo[$i][0]) } } else { [IO.File]::WriteAllBytes($undo[$i][0], $undo[$i][1]) } }; $undo.Clear() }
function Get-Book { return ($script:text | ConvertFrom-Json) }
# The author still claims a release; the verdict must be HOLD, for the expected reason.
function Refuse([string]$Name, [string]$Pattern, [scriptblock]$Change) {
    $book = Get-Book; & $Change $book | Out-Null
    $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    $said = @($verdict.refusals) + @($verdict.gaps)
    Check ($verdict.recommendation -ceq 'HOLD' -and (Find-Text $said $Pattern) -and (Find-Text $verdict.refusals 'but its evidence gives "HOLD"')) ('refused: ' + $Name)
    if (-not (Find-Text $said $Pattern)) { foreach ($line in ($said | Select-Object -First 4)) { Write-Output ('        said: ' + $line) } }
}

try {
    # The contract's points that nothing can show yet each get a stand-in of their own, and the play sheet a stand-in for the missing session.
    $stand = Read-Own $KmcVerdictContractPath; $stand.manualSession = 'synthetic-manual-session'
    foreach ($point in @($stand.points)) { if (@($point.shown).Count -eq 0) { $point.shown = @(, @(('plan/synthetic-' + ([string]$point.path + '-' + [string]$point.order).ToLowerInvariant().Replace('!', 'no')), ('case ' + $point.id + ' stand-in'))) } }
    foreach ($row in @($stand.observations)) { $row.checks = @([pscustomobject]@{ at = 'cavalierIsolatedCold.shown[name=' + $row.name + '].held'; is = $true }) }
    $full = Join-Path $lab 'contract.json'; Write-Json $full $stand; $selections = @(Get-KmcVerdictSelections $stand)
    $wanted = @{}; $builds = @{}; $modes = @{}
    foreach ($selection in $selections) { $wanted[$selection] = @(); $builds[$selection] = @(); $modes[$selection] = @($false) }
    foreach ($point in @($stand.points)) { foreach ($way in @($point.shown)) { $parts = @($way); $selection = [string]$parts[0]; $wanted[$selection] += @($parts | Select-Object -Skip 1 | Where-Object { $_ -cnotin $wanted[$selection] })
        $build = [ordered]@{ order = $(if ($point.order -ceq '-') { 'Sword' } elseif ($point.order -clike '!*') { 'Lion' } else { [string]$point.order }) }; if ($point.path -ceq 'Gendarme') { $build.archetype = 'Archetype.Gendarme' }; $builds[$selection] += $build; if ($point.mode -ceq 'TB') { $modes[$selection] = @($false, $true) } } }
    # The stand-in source: the switch, the plans of the stand-in runs, and readers of the same names that assert what a record holds by name.
    Write-Text (Join-Path $source $KmcVerdictSwitchFile) ("class Switch`n{`n" + ($KmcVerdictSwitchLine -f 'false') + "`n}`n")
    $plans = @($selections | Where-Object { $_ -clike 'plan/*' })
    foreach ($selection in $plans) { $actors = [ordered]@{}; $n = 0; foreach ($build in $builds[$selection]) { $n++; $actors['a' + $n] = $build }; $steps = @(foreach ($turns in $modes[$selection]) { [ordered]@{ do = 'mode'; turnBased = $turns } })
        Write-Json (Join-Path $source ('scripts\runtime\cavalier-plans\' + $selection.Substring(5) + '.json')) ([ordered]@{ synthetic = $note; name = $selection.Substring(5); actors = $actors; cases = @($wanted[$selection] | Where-Object { $_ -clike 'case *' } | ForEach-Object { $_.Substring(5) }); steps = $steps }) }
    Write-Json (Join-Path $source 'scripts\runtime\cavalier-plans\manifest.json') ([ordered]@{ schema = 1; plans = @($plans | ForEach-Object { [ordered]@{ name = $_.Substring(5); sha256 = (Get-Text $_); runs = @((Get-RunName $_), ((Get-RunName $_) -replace '01$', '02')) } }) })
    Write-Text (Join-Path $source 'scripts\runtime\RuntimeHarness.Common.ps1') ("# $note`nfunction Read-KmcJson([string]`$Path) { return ([IO.File]::ReadAllText(`$Path) | ConvertFrom-Json) }`n")
    Write-Text (Join-Path $source 'scripts\runtime\Test-RuntimeGameResult.ps1') ("# $note`nparam(`$GameResultPath,`$RequestPath,`$FingerprintPath,[int]`$ExpectedProcessId,`$NotBeforeUtc,[switch]`$RequirePass,`$PackagePath)`n`$game = [IO.File]::ReadAllText(`$GameResultPath) | ConvertFrom-Json`nif (`$game.status -cne 'PASS' -or `$game.processId -ne `$ExpectedProcessId) { throw 'The stand-in reader of the game record refuses it.' }`n")
    Write-Text (Join-Path $source 'scripts\runtime\Test-RuntimeResult.ps1') ("# $note`nparam(`$ResultPath,`$RequestPath,`$PackagePath)`nif (([IO.File]::ReadAllText(`$ResultPath) | ConvertFrom-Json).status -cne 'PASS') { throw 'The stand-in reader of the launcher record refuses it.' }`n")
    Write-Text (Join-Path $source 'scripts\runtime\CavalierCombatFixture.ps1') ("# $note`nfunction Assert-StandIn(`$Cold) { if (@(`$Cold.steps).Count -eq 0) { throw 'The stand-in plan holds no executed step.' }; `$bad = @(`$Cold.shown | Where-Object { `$_.held -ne `$true }); if (`$bad.Count) { throw ('The stand-in assertion failed: ' + `$bad[0].name) }; return ,@(`$Cold.shown | ForEach-Object { `$_.name }) }`n" +
        ((@('Assert-KmcCavalierPlanEvidence','Assert-KmcCavalierTacticianEvidence','Assert-KmcCavalierTacticianLifeEvidence') | ForEach-Object { 'function ' + $_ + '($Request, $Cold, [switch]$PassThru) { return (Assert-StandIn $Cold) }' }) -join "`n") + "`n")
    [void](Invoke-SourceGit @('init','--quiet')); $reviewed = New-SourceCommit 'reviewed'
    Write-Text (Join-Path $source $KmcVerdictSwitchFile) ("class Switch`n{`n" + ($KmcVerdictSwitchLine -f 'true') + "`n}`n"); $script:commit = New-SourceCommit 'switch'
    $tree = [string](Invoke-SourceGit @('rev-parse','HEAD^{tree}')); $foreign = [string](Invoke-SourceGit @('commit-tree',$tree,'-m','unrelated'))

    $dllBytes = $utf8.GetBytes($note); $script:dll = Get-KmcVerdictHash $dllBytes; $package = New-Package 'synthetic' $script:commit $dllBytes; $script:packageHash = $package.packageSha256
    $observer = New-Package 'synthetic-observer' $script:commit ($utf8.GetBytes('observer, ' + $note)); $script:observerHash = $observer.packageSha256
    $minute = 0
    $cases = foreach ($selection in $selections) {
        $run = Get-RunName $selection; $minute++; $when = ([DateTimeOffset]'2026-12-19T11:00:00Z').AddMinutes($minute); $manual = $selection -clike 'manual/*'; $native = $(if ($manual) { 'synthetic-manual-session' } else { $selection })
        [void](Add-Launch $native $run 'completed' $when); New-SyntheticRun $native $run 'PASS' $when.ToString('o') $wanted[$selection]; Write-Budget; $attempt = Get-KmcVerdictAttempt $lab $run
        if ($manual) {
            $record = 'play/' + $run + '.json'; $session = 'play-synthetic-' + $selection.Substring(7).ToLowerInvariant()
            Write-Json (Join-Path $lab $record) ([ordered]@{ synthetic = $note; schema = 'kmc-cavalier-play-2'; step = $selection.Substring(7); session = $session; guardRunId = $run; player = 'nobody'; dllSha256 = $script:dll; packageSha256 = $script:packageHash; mods = @('KingmakerMountedCombat'); mode = 'real time'; save = 'of the session''s own root'
                observations = @($wanted[$selection] | ForEach-Object { [ordered]@{ name = $_; expected = 'synthetic'; seen = 'synthetic'; result = 'PASS' } }) })
            $attempt = [ordered]@{ session = $session; result = 'PASS'; cause = $null; record = $record; recordSha256 = (Get-KmcVerdictSha256 (Join-Path $lab $record)); guard = $attempt }
        }
        [ordered]@{ selection = $selection; status = 'PASS'; attempts = @($attempt); blocked = $null; next = $null }
    }
    $gateSteps = @('build','FAST components','FAST Validate-Source.ps1') + @($stand.gates | ForEach-Object { 'FOCUSED ' + $_ }) + @('CANDIDATE Test-Harness.ps1'); $gateId = 'synthetic-budget:gate'; $gateSelection = 'Candidate: ' + ($gateSteps -join ', ')
    $script:entries.Add([ordered]@{ entryId = $gateId; kind = 'tier'; selection = $gateSelection; launch = $false; status = 'completed'; startedUtc = '2026-12-19T09:30:00Z'; endedUtc = '2026-12-19T09:40:00Z' }); Write-Budget
    $gateText = (@(('Workflow budget: admitted tier "' + $gateSelection + '" as ' + $gateId + '; budget synthetic-budget: ' + $note)) + @($gateSteps | ForEach-Object { '    PASS something of ' + $_; 'PASS ' + $_ + ' (1.0s)' }) + @(('Workflow budget: completed ' + $gateId + '; budget synthetic-budget'), ('TIER CANDIDATE PASS=' + $gateSteps.Count + ' FAIL=0 (1.0 min)'), ('DLL=' + $script:dll.ToUpperInvariant() + ' SIZE=1'), ('GATE-EXIT=0 ELAPSED-MIN=1 HEAD=' + $script:commit))) -join "`r`n"
    $gateLog = Join-Path $lab 'logs\gate.log'; Write-Text $gateLog $gateText
    $reviewFolder = Join-Path $lab 'reviews\all'; Write-Json (Join-Path $reviewFolder 'run.json') ([ordered]@{ synthetic = $note; candidate = $reviewed; snapshotHead = $reviewed; snapshotDirtyEntries = 0; resultPresent = $true }); Write-Text (Join-Path $reviewFolder 'review.md') ($note + "`n`n" + (@($stand.children | ForEach-Object { '**VERDICT ' + $_ + ': ACCEPT**' }) -join "`n"))
    $receipt = [ordered]@{ receipt = 'reviews/all'; reviewSha256 = (Get-KmcVerdictSha256 (Join-Path $reviewFolder 'review.md')); runSha256 = (Get-KmcVerdictSha256 (Join-Path $reviewFolder 'run.json')) }
    $script:text = [ordered]@{ schema = 'kmc-cavalier-verdict-2'; purpose = 'validator-test'; recommendation = 'CONSIDER FOR RELEASE'
        candidate = [ordered]@{ state = 'frozen'; reviewedCommit = $reviewed; commit = $script:commit; tree = $tree; dllSha256 = $script:dll; dllMvid = 'synthetic-mvid'; packageManifest = $package.packageManifest; packageManifestSha256 = $package.packageManifestSha256; packageSha256 = $package.packageSha256; observer = $observer }
        regression = [ordered]@{ log = 'logs/gate.log'; logSha256 = (Get-KmcVerdictSha256 $gateLog) }; cases = @($cases); uncovered = @(); earlier = @()
        reviews = @($stand.children | ForEach-Object { [ordered]@{ child = $_; verdict = 'accepted'; commit = $reviewed; receipt = $receipt.receipt; reviewSha256 = $receipt.reviewSha256; runSha256 = $receipt.runSha256; next = $null } })
        issues = @($stand.issues.PSObject.Properties | ForEach-Object { [ordered]@{ id = $_.Name; level = [string]$_.Value; status = $(if ($_.Value -ceq 'blocking') { 'closed' } else { 'open' }); text = 'a synthetic issue'; resolution = [ordered]@{ commit = $reviewed; record = 'reviews/all/review.md'; recordSha256 = $receipt.reviewSha256 } } }) } | ConvertTo-Json -Depth 12

    $complete = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -ContractPath $full
    foreach ($line in (@($complete.refusals) + @($complete.gaps) | Select-Object -First 6)) { Write-Output ('    complete set: ' + $line) }
    Check ($complete.label -ceq 'VALIDATOR TEST ONLY: CONSIDER FOR RELEASE' -and @($complete.rows | Where-Object { $_.status -cne 'PASS' }).Count -eq 0) ('the complete synthetic set passes, labeled as a validator test only (' + $selections.Count + ' cases, ' + $points.Count + ' points)')
    $posed = Get-KmcVerdict (Get-Book) $lab $source
    Check ($posed.recommendation -ceq 'HOLD' -and (Find-Text $posed.refusals 'never exchanged') -and (Find-Text $posed.refusals 'it is a synthetic sample')) 'the same set is refused as a qualification ledger'
    $book = Get-Book; $book.purpose = 'qualification'; $posed = Get-KmcVerdict $book $lab $source
    Check ($posed.recommendation -ceq 'HOLD' -and (Find-Text $posed.refusals 'it is a synthetic sample')) 'relabeled as a qualification, it is refused for its synthetic runs'
    Check (Find-Text $posed.refusals '^manual/M1, play-synthetic-m1: no guarded manual session exists') 'and nothing a person played counts while the contract names no guarded session'
    $threw = $false; try { [void](Get-KmcVerdict $book $lab $source -ContractPath $full) } catch { $threw = $true }
    Check $threw 'a qualification cannot bring its own contract'

    # ---- 4. Deliberate corruptions of that set. Where a file changes, the ledger's hashes follow it unless the case is the hash itself.
    $one = 'plan/mighty-l11'; $run = Get-RunName $one
    Refuse 'zero cases' 'holds no cases' { param($b) $b.cases = @() }
    Refuse 'a case left out' 'exactly one case plan/flame-l5' { param($b) $b.cases = @($b.cases | Where-Object { $_.selection -cne 'plan/flame-l5' }) }
    Refuse 'a case twice' 'exactly one case plan/mighty-l11' { param($b) $b.cases = @($b.cases) + @(Get-Case $b $one) }
    Refuse 'an unknown case' 'knows no selection "plan/other"' { param($b) (Get-Case $b $one).selection = 'plan/other' }
    Refuse 'a pass without an attempt' 'declared PASS, but the evidence gives NOT RUN' { param($b) (Get-Case $b $one).attempts = @(); Remove-Run $run; Remove-Launch $run }
    Refuse 'an omitted path' '^Q09\.base \(base Paw, real time' { param($b) Set-Unrun $b 'plan/paw-base' }
    Refuse 'an omitted order' '^C12\.base\.Lion \(base Lion' { param($b) foreach ($way in @(@($points | Where-Object { $_.id -ceq 'C12.base.Lion' })[0].shown)) { Set-Unrun $b ([string]@($way)[0]) } }
    Refuse 'an omitted mode' '^Q10\.turns \(base Flame, turn-based' { param($b) Set-Unrun $b 'plan/flame-turns' }
    Refuse 'a missing negative control' '^Q04\.cancel \(negative control, real time' { param($b) Set-Unrun $b 'cavalier-strike-stop' }
    Refuse 'an open case without its next step' 'needs its next step' { param($b) Set-Unrun $b $one; (Get-Case $b $one).next = '' }
    Refuse 'a blocked case without a cause' 'needs its cause and reason' { param($b) Set-Unrun $b $one; $case = Get-Case $b $one; $case.status = 'BLOCKED'; $case.blocked = [pscustomobject]@{ cause = 'bad luck'; reason = 'none' } }
    Refuse 'a status that is none' '"OK" is no status' { param($b) (Get-Case $b $one).status = 'OK' }
    # What a pass shows: the named assertion in that run, never the run's own PASS.
    Refuse 'a passed run whose reader did not assert the control' '^Q04\.miss \(negative control.*did not assert "case C04A-2 a miss' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown = @($j.cavalierIsolatedCold.shown | Where-Object { $_.name -cnotlike '*a miss attempts*' }) } }
    Refuse 'a passed run with a failed assertion inside' 'own reader refuses its evidence: The stand-in assertion failed' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown[0].held = $false } }
    Refuse 'a passed run without an executed step' 'own reader refuses its evidence: The stand-in plan holds no executed step' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.steps = @() } }
    Refuse 'a passed run that asserted nothing' 'own reader refuses its evidence: its reader asserted nothing' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown = @() } }
    Refuse 'a passed scenario without the observation' '^Q01\.switch \(Gendarme Paw.*did not assert "the order changed and changed back"' { param($b) Edit-Run $b (Get-RunName 'cavalier-public-create') 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown = @($j.cavalierIsolatedCold.shown | Where-Object { $_.name -cne 'the order changed and changed back' }) } }
    Refuse 'a played step without the observation' '^Q01\.skills .*did not assert "the skills of both"' { param($b) $at = (Get-Case $b 'manual/M1').attempts[0]; Edit-Json (Join-Path $lab $at.record) { param($j) $j.observations = @($j.observations | Where-Object { $_.name -cne 'the skills of both' }) }; $at.recordSha256 = Get-KmcVerdictSha256 (Join-Path $lab $at.record) }
    # The evidence itself.
    Refuse 'a changed evidence file' 'runtime-game-result\.json is not the one the ledger hashed' { param($b) Edit-Json (Get-RunPath $run 'runtime-game-result.json') { param($j) $j.errors = @('late') } }
    Refuse 'an extra evidence file' 'does not list its file late\.json' { param($b) Save-Before (Get-RunPath $run 'late.json'); Write-Text (Get-RunPath $run 'late.json') '{}' }
    Refuse 'a missing evidence file' 'orchestration\.json is gone' { param($b) Save-Before (Get-RunPath $run 'orchestration.json'); [IO.File]::Delete((Get-RunPath $run 'orchestration.json')) }
    Refuse 'a missing evidence folder' 'is gone|evidence folder is missing' { param($b) Remove-Run $run }
    Refuse 'an older build''s pass' 'of another build than the candidate' { param($b) foreach ($leaf in @('runtime-request.json','runtime-game-result.json','runtime-result.json')) { Edit-Run $b $run $leaf { param($j) $j.commit = $reviewed; $j.dllSha256 = $b64 } } }
    Refuse 'an older build behind a new request' 'runtime-game-result\.json is of another build' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.dllSha256 = $b64 } }
    Refuse 'foreign evidence' 'belongs to another run' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.runId = 'synthetic-other-01' } }
    Refuse 'a game record of another request' 'not of the request beside it' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.transactionToken = $b64 } }
    Refuse 'the orchestration record of another run' 'orchestration\.json is of another run' { param($b) Edit-Run $b $run 'orchestration.json' { param($j) $j.runId = 'synthetic-other-01' } }
    Refuse 'a later start on a foreign orchestration record' 'orchestration\.json is of another run' { param($b) Edit-Run $b $run 'orchestration.json' { param($j) $j.startedAtUtc = '2026-12-19T23:00:00.0000000Z' } }
    Refuse 'another plan text' 'plan text is not the candidate' { param($b) Edit-Run $b $run 'runtime-request.json' { param($j) $j.cavalierPlan.sha256 = $b64 } }
    Refuse 'another plan' 'did not play plan/mighty-l11' { param($b) Edit-Run $b $run 'runtime-request.json' { param($j) $j.cavalierPlan.name = 'supreme-l20' } }
    Refuse 'a run the plan list does not declare' 'does not declare this run' { param($b) (Get-Case $b $one).attempts = @((Get-Case $b $one).attempts) + @(Add-Run $b $one 'synthetic-undeclared-01' 'PASS' '2026-12-19T15:00:00Z' $wanted[$one]) }
    Refuse 'another scenario' 'did not run cavalier-removal' { param($b) foreach ($leaf in @('runtime-request.json','runtime-game-result.json','runtime-result.json','orchestration.json')) { Edit-Run $b (Get-RunName 'cavalier-removal') $leaf { param($j) $j.scenario = 'cavalier-public-cold' } } }
    Refuse 'a pass over a failed game record' 'its records hold a failure' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.status = 'FAIL' } }
    Refuse 'a verdict over another game record' 'judged another game record' { param($b) Edit-Json (Get-RunPath $run 'runtime-result.json') { param($j) $j.gameResultSha256 = $b64 }; Set-Sealed $b $run }
    # The launch and its outcome.
    Refuse 'a PASS result file after which the last reader failed' 'the launcher ended it as failed, not as passed' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).status = 'failed' } }
    Refuse 'a launch that still runs' 'its launch is still "running"' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).status = 'running' } }
    Refuse 'a pass without a launch in any budget' 'no workflow budget holds its launch' { param($b) Edit-Budget { param($j) $j.entries = @() } }
    Refuse 'the launch of another selection' 'its launch is of plan/supreme-l20' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).selection = 'cavalier-plan/supreme-l20/launch/' + $run } }
    Refuse 'a launch from before the package' 'started before the package was built' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).startedUtc = '2026-12-19T09:59:59Z' } }
    Refuse 'evidence from another launch' 'evidence is not of this launch' { param($b) Edit-Budget { param($j) (Get-Entry $j $run).endedUtc = (Get-Entry $j $run).startedUtc } }
    Refuse 'one run for two cases' 'one launch is listed twice' { param($b) (Get-Case $b 'plan/supreme-l20').attempts = @((Get-Case $b $one).attempts) }
    Refuse 'a failed attempt that nobody listed' 'Launch synthetic-plan-mighty-l11-02 of budget synthetic-budget \(failed\) is not listed' { param($b) [void](Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T15:00:00Z' @()) }
    Refuse 'the same attempt hidden behind the name of a played session' 'Launch synthetic-plan-mighty-l11-02 of budget synthetic-budget \(failed\) is not listed' { param($b) [void](Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T15:00:00Z' @()); (Get-Case $b 'manual/M1').attempts[0].session = 'synthetic-plan-mighty-l11-02' }
    Refuse 'a launch that left no evidence' 'Launch synthetic-lost-01 of budget synthetic-budget \(failed\) is not listed' { param($b) Edit-Budget { param($j) $j.entries = @($j.entries) + @([pscustomobject]@{ entryId = 'synthetic-budget:lost'; kind = 'native'; selection = 'cavalier-plan/mighty-l11/launch/synthetic-lost-01'; launch = $true; status = 'failed'; startedUtc = '2026-12-19T15:00:00Z'; endedUtc = '2026-12-19T15:01:00Z' }) } }
    Refuse 'a refusal claimed for a launch that had opened its transaction' 'it opened a transaction, so it was not refused before one' { param($b) $late = Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T15:00:00Z' @(); (Get-Case $b $one).attempts = @([pscustomobject]@{ runId = $late.runId; entry = $late.entry; result = 'FAIL'; refused = $true; cause = 'called a refusal' }) + @((Get-Case $b $one).attempts) }
    # Restoration, whatever the verdict was.
    Refuse 'a pending restoration' 'its restoration is not complete' { param($b) Edit-Receipt $b $run { param($j) $j.phase = 'launched' } }
    Refuse 'equal digests beside an unresolved restoration error' 'its restoration is not complete' { param($b) Edit-Receipt $b $run { param($j) $j.restorationErrors = @('a synthetic error') } }
    Refuse 'restored saves that differ' 'differ from those before the run' { param($b) Edit-Receipt $b $run { param($j) $j.restoredSaveInventoryDigest = $b64 } }
    Refuse 'a Mods folder not put back' 'does not show the Mods folder put back' { param($b) Edit-Receipt $b $run { param($j) $j.restoredDigest = $c64 } 'transactions' }
    Refuse 'no restoration receipt' 'has no restoration receipt' { param($b) Save-Before (Get-ReceiptPath $run); [IO.File]::Delete((Get-ReceiptPath $run)); Set-Sealed $b $run }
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
    # The candidate, its package and its source.
    Refuse 'another source tree' 'source tree is not the one' { param($b) $b.candidate.tree = $reviewed }
    Refuse 'a candidate that is not the reviewed source' 'not the reviewed source with the public switch' { param($b) $b.candidate.reviewedCommit = $foreign }
    [void](Invoke-SourceGit @('checkout','--quiet','--detach',$reviewed)); Write-Text (Join-Path $source $KmcVerdictSwitchFile) ("class Switch`n{`n" + ($KmcVerdictSwitchLine -f 'true') + "`n        internal static int Extra = 1;`n}`n"); $widened = New-SourceCommit 'switch and more'
    Refuse 'a second edit in the switch''s own file' 'not the reviewed source with the public switch and nothing else' { param($b) $b.candidate.commit = $widened; $b.candidate.tree = [string](Invoke-SourceGit @('rev-parse',($widened + '^{tree}'))) }
    Refuse 'a changed package' 'package itself is missing or has other bytes' { param($b) $path = Join-Path $lab 'artifacts\synthetic.zip'; Save-Before $path; Write-Text $path 'other' }
    Refuse 'a package that is no archive' 'is no archive' { param($b) $path = Join-Path $lab 'artifacts\synthetic.zip'; Save-Before $path; Write-Text $path $note; $hash = Get-KmcVerdictSha256 $path; $manifest = $path + '.manifest.json'; Edit-Json $manifest { param($j) $j.packageSha256 = $hash }; $b.candidate.packageSha256 = $hash; $b.candidate.packageManifestSha256 = Get-KmcVerdictSha256 $manifest }
    Refuse 'a package with another DLL than it says' 'does not hold the files its manifest lists' { param($b) $path = Join-Path $lab 'artifacts\synthetic.zip.manifest.json'; Edit-Json $path { param($j) $j.entries[1].sha256 = $b64 }; $b.candidate.packageManifestSha256 = Get-KmcVerdictSha256 $path }
    Refuse 'another staged package with the same DLL' 'staged another package than the candidate' { param($b) Edit-Receipt $b $run { param($j) $j.packageSha256 = $b64 } 'transactions' }
    Refuse 'the removal seen through another observer' 'staged another observer package' { param($b) Edit-Receipt $b (Get-RunName 'cavalier-removal-absent') { param($j) $j.packageSha256 = $script:packageHash } 'transactions' }
    Refuse 'a package from a dirty tree' 'not built clean from the candidate' { param($b) $path = Join-Path $lab 'artifacts\synthetic.zip.manifest.json'; Edit-Json $path { param($j) $j.worktreeClean = $false }; $b.candidate.packageManifestSha256 = Get-KmcVerdictSha256 $path }
    Refuse 'no frozen candidate' 'attempt without a sound candidate' { param($b) $b.candidate = [pscustomobject]@{ state = 'not frozen' } }
    # The gate.
    function Set-Gate($Book, [string]$Text) { Save-Before $gateLog; Write-Text $gateLog $Text; $Book.regression.logSha256 = Get-KmcVerdictSha256 $gateLog }
    Refuse 'a gate log of another commit' 'not a passed Candidate gate of this commit' { param($b) Set-Gate $b $gateText.Replace($script:commit, $reviewed) }
    Refuse 'two invocations in one log' 'not one whole invocation' { param($b) Set-Gate $b ($gateText + "`r`n" + $gateText) }
    Refuse 'a gate whose missing step stands in an older log before it' 'not one whole invocation' { param($b) Set-Gate $b ('PASS FOCUSED Test-CavalierCatalog.ps1 (1.0s)' + "`r`n" + $gateText.Replace($gateId, 'synthetic-budget:older') + "`r`n" + ($gateText -creplace 'PASS FOCUSED Test-CavalierCatalog\.ps1 \(1\.0s\)\r\n', '')) }
    Refuse 'a selected step that did not pass' 'does not show every selected step passed' { param($b) Set-Gate $b ($gateText -creplace '(?m)^PASS FOCUSED Test-CavalierCatalog\.ps1 \(1\.0s\)\r\n', '') }
    Refuse 'a gate its budget does not know' 'no completed entry in its workflow budget' { param($b) Edit-Budget { param($j) $j.entries = @($j.entries | Where-Object { $_.entryId -cne $gateId }) } }
    Refuse 'a gate that left out the 240 level records' 'did not include Test-CavalierCatalog\.ps1' { param($b) $short = 'FOCUSED Test-CavalierCatalog.ps1, '; Set-Gate $b (($gateText.Replace($short, '') -creplace '(?m)^PASS FOCUSED Test-CavalierCatalog\.ps1 \(1\.0s\)\r\n', '').Replace('PASS=' + $gateSteps.Count, 'PASS=' + ($gateSteps.Count - 1))); Edit-Budget { param($j) @($j.entries | Where-Object { $_.entryId -ceq $gateId })[0].selection = $gateSelection.Replace($short, '') } }
    Refuse 'no gate' 'Candidate gate on the candidate is not recorded' { param($b) $b.regression.log = $null }
    # Reviews and issues.
    Refuse 'a child without a review' 'Child 06B is not accepted' { param($b) @($b.reviews | Where-Object { $_.child -ceq '06B' })[0].verdict = 'open' }
    Refuse 'a child left out' 'exactly one review entry for 04C' { param($b) $b.reviews = @($b.reviews | Where-Object { $_.child -cne '04C' }) }
    Refuse 'an acceptance of another commit than the reviewer had' 'Child 08B: its receipt is of another commit' { param($b) @($b.reviews | Where-Object { $_.child -ceq '08B' })[0].commit = $script:commit }
    Refuse 'an acceptance its reviewer did not give' 'Child 05B: its receipt does not accept 05B' { param($b) $path = Join-Path $reviewFolder 'review.md'; Save-Before $path; Write-Text $path ([IO.File]::ReadAllText($path).Replace('VERDICT 05B: ACCEPT', 'VERDICT 05B: CHANGES REQUIRED')); $hash = Get-KmcVerdictSha256 $path; foreach ($row in $b.reviews) { $row.reviewSha256 = $hash }; foreach ($row in $b.issues) { $row.resolution.recordSha256 = $hash } }
    Refuse 'an acceptance without its receipt' 'Child 01A: its receipt is missing' { param($b) $b.reviews[0].reviewSha256 = $b64 }
    Refuse 'an issue dropped from the ledger' 'Issue K02 is missing from the ledger or has another weight' { param($b) $b.issues = @($b.issues | Where-Object { $_.id -cne 'K02' }) }
    Refuse 'a blocking issue made a known one' 'Issue K01 is missing from the ledger or has another weight' { param($b) $b.issues[0].level = 'known' }
    Refuse 'an issue closed without a record' 'Issue K01: closed without the commit and the record' { param($b) $b.issues[0].resolution = $null }
    Refuse 'an open blocking issue' 'Open blocking issue K01' { param($b) $b.issues[0].status = 'open' }

    # ---- 5. Mixed results: each state by its own evidence, HOLD, and the gap with its next step.
    $book = Get-Book; $book.recommendation = 'HOLD'
    $failed = Add-Run $book 'plan/supreme-l20' 'synthetic-plan-supreme-l20-02' 'FAIL' '2026-12-19T16:00:00Z' @(); $case = Get-Case $book 'plan/supreme-l20'; $case.attempts = @($case.attempts) + @($failed); $case.status = 'FAIL'; $case.next = 'Correct it, then run the next declared run ID.'
    Set-Unrun $book 'cavalier-strike-low'; $case = Get-Case $book 'cavalier-strike-low'; $case.status = 'BLOCKED'; $case.blocked = [pscustomobject]@{ cause = 'technical'; reason = 'Its run IDs are not declared.' }; $case.next = 'Declare them.'
    Set-Unrun $book 'plan/marks-l12'; (Get-Case $book 'plan/marks-l12').next = 'Run it on the candidate.'
    # Three honest failures before a pass, none of which takes it away: refused before its transaction, failed by the last reader, recovered.
    Edit-Budget { param($j) $j.entries = @($j.entries) + @([pscustomobject]@{ entryId = 'synthetic-budget:refused'; kind = 'native'; selection = 'cavalier-plan/mighty-l11/launch/' + $run; launch = $true; status = 'failed'; startedUtc = '2026-12-19T10:20:00Z'; endedUtc = '2026-12-19T10:20:20Z' }) }
    $late = Add-Run $book $one 'synthetic-plan-mighty-l11-02' 'PASS' '2026-12-19T10:30:00Z' @(); Edit-Budget { param($j) (Get-Entry $j 'synthetic-plan-mighty-l11-02').status = 'failed' }; $late.result = 'FAIL'; $late.cause = 'its last reader refused it'
    $blocked = Add-Run $book 'plan/sword-l20' 'synthetic-plan-sword-l20-02' 'FAIL' '2026-12-19T10:40:00Z' @(); Edit-Json (Get-RunPath $blocked.runId 'orchestration.json') { param($j) $j.stage = 'restoration-blocked' }; Edit-Json (Get-RunPath $blocked.runId 'runtime-result.json') { param($j) $j.saveProtectionPassed = $false }
    $recovery = Get-RunPath $blocked.runId 'profile-recovery.json'; Save-Before $recovery; Write-Json $recovery ([ordered]@{ synthetic = $note; runId = $blocked.runId; status = 'PASS'; mode = 'after-transaction-recovery'; recoveredAtUtc = '2026-12-19T12:00:00Z'; snapshotSha256 = $b64; paramsSha256 = $b64; prefsSha256 = $b64; nativeScenarioStatus = 'FAIL'; protectedSavesUnchanged = $true; foreignModsUnchanged = $true; gameAbsent = $true; lockReleased = $true })
    $blocked.files = (Get-KmcVerdictAttempt $lab $blocked.runId).files
    $case = Get-Case $book $one; $case.attempts = @([pscustomobject]@{ runId = $run; entry = 'synthetic-budget:refused'; result = 'FAIL'; refused = $true; cause = 'the Steam check refused it' }, $late) + @($case.attempts); $case = Get-Case $book 'plan/sword-l20'; $case.attempts = @($blocked) + @($case.attempts)
    $mixed = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full
    $states = @{}; foreach ($row in $mixed.rows) { $states[$row.row] = $row.status }
    foreach ($line in $mixed.refusals) { Write-Output ('    mixed set: ' + $line) }
    Check ($mixed.refusals.Count -eq 0 -and $mixed.label -ceq 'VALIDATOR TEST ONLY: HOLD') 'mixed results make a valid ledger and HOLD'
    Check ($mixed.cases[$one] -ceq 'PASS' -and $mixed.cases['plan/sword-l20'] -ceq 'PASS' -and -not (Find-Text $mixed.gaps '^Restoration')) 'a refused launch, a late reader''s failure and a recovered failure each have their record, and a later pass stands'
    Check ($mixed.cases['plan/supreme-l20'] -ceq 'FAIL' -and $mixed.cases['cavalier-strike-low'] -ceq 'BLOCKED' -and $mixed.cases['plan/marks-l12'] -ceq 'NOT RUN') 'PASS, FAIL, BLOCKED and NOT RUN stay apart per case; the last attempt decides'
    Check ($states['Q01'] -ceq 'PASS' -and $states['Q05'] -ceq 'FAIL' -and $states['Q04'] -ceq 'BLOCKED' -and $states['Q03'] -ceq 'NOT RUN') 'and per Q row'
    Check (Find-Text $mixed.gaps '^Q04\.two \(negative control, base, real time, at level 2 the charge has nothing of the Cavalier''s\): BLOCKED\. Its run IDs are not declared\. Next: Declare them\.$') 'a gap names the point, its mode, its state, the cause and the next step'
    Check (Find-Text $mixed.gaps '^C12\.base\.Sword \(base Sword, played once\): FAIL') 'a pass beside it does not hide a failure'
    foreach ($attempt in (Get-Case $book 'plan/supreme-l20').attempts) { $attempt.cause = $null }
    $quiet = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check (Find-Text $quiet.refusals 'a failed attempt needs its cause') 'a listed failure without its cause is refused'
    # An equivalent setup is as good: the older campaign by the owner's own save instead of the lab's.
    $book = Get-Book; $book.recommendation = 'HOLD'; Set-Unrun $book 'cavalier-public-pre'; $other = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check (@($other.points | Where-Object { $_.id -ceq 'Q11.older' })[0].status -ceq 'PASS') 'a point is shown by any one of its ways'
    $again = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -ContractPath $full
    Check ($again.label -ceq $complete.label) 'every corruption was undone: the complete set passes again'

    # ---- 6. Real evidence, read only and copied: the Sprint 04 milestone with its own frozen readers. An older build, so it can never qualify this class.
    $real = 'b6febe99821c49188c86e33c4e39487bd2088577'; $package = Join-Path $LabRoot 'artifacts\KingmakerMountedCombat-0.2.22-cav04-combined-b6febe99-diagnostic.zip.manifest.json'; $good = 'cav04-plan-mighty-l11-02'; $bad = 'cav04-plan-mighty-l11-01'
    if ((Test-Path -LiteralPath $package) -and (Invoke-KmcVerdictGit $repo @('cat-file','-e',($real + '^{commit}'))).code -eq 0 -and @($good, $bad | Where-Object { -not (Test-Path -LiteralPath (Join-Path $LabRoot ('runtime-evidence\' + $_))) }).Count -eq 0) {
        $manifest = Read-KmcVerdictJson $package; $launches = @(Read-KmcVerdictLaunches $LabRoot)
        $candidate = [pscustomobject]@{ commit = $real; reviewed = $real; dllSha256 = [string]$manifest.dllSha256; dllMvid = [string]$manifest.dllMvid; packageSha256 = [string]$manifest.packageSha256; packagePath = $package.Substring(0, $package.Length - 14); observerSha256 = $null; packagedAt = (ConvertTo-KmcVerdictTime $manifest.generatedAtUtc)
            plans = @(((Invoke-KmcVerdictGit $repo @('show',($real + ':scripts/runtime/cavalier-plans/manifest.json'))).lines -join "`n" | ConvertFrom-Json).plans) }
        $check = Test-KmcVerdictRun (Get-KmcVerdictAttempt $LabRoot $good) 'plan/mighty-l11' $candidate $LabRoot $false $launches
        foreach ($line in (@($check.wrong) + @($check.pending))) { Write-Output ('    real pass: ' + $line) }
        Check ($check.wrong.Count -eq 0 -and $check.pending.Count -eq 0) 'real evidence: the restored pass of cav04-plan-mighty-l11-02 is bound to its own build, launch, package and receipts'
        $old = Get-KmcVerdictAttempt $LabRoot $bad; $old.result = 'PASS'; $refused = Test-KmcVerdictRun $old 'plan/mighty-l11' $candidate $LabRoot $false $launches
        Check ((Find-Text $refused.wrong 'another build than the candidate') -and (Find-Text $refused.wrong 'ended it as failed, not as passed')) 'real evidence: the run whose last reader failed is refused as a pass, and as another build'
        Check ((Read-KmcVerdict (Read-KmcVerdictJson (Join-Path $LabRoot ('runtime-evidence\' + $bad + '\runtime-game-result.json'))) 'status') -ceq 'PASS') 'although its game record says PASS'
        Check (Find-Text (Test-KmcVerdictRun (Get-KmcVerdictAttempt $LabRoot $good) 'plan/supreme-l20' $candidate $LabRoot $false $launches).wrong 'did not play plan/supreme-l20') 'real evidence: a pass counts for its own plan only'
        # The same run in a lab of its own, for changes no reader of the real lab ever sees. Its paths follow, its hashes follow.
        $copy = Join-Path $temp 'real'; $from = $LabRoot.TrimEnd('\').Replace('\', '\\'); $to = $copy.Replace('\', '\\'); $folder = Join-Path $copy ('runtime-evidence\' + $good); $whole = @{}
        foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $LabRoot ('runtime-evidence\' + $good)) -File)) { $whole[$file.Name] = [IO.File]::ReadAllText($file.FullName).Replace($from, $to) }
        $producer = 'cav02-foundation-horse-01'; foreach ($file in @(Get-ChildItem -LiteralPath (Join-Path $LabRoot ('runtime-evidence\' + $producer)) -File -Filter '*.json')) { Write-Text (Join-Path $copy ('runtime-evidence\' + $producer + '\' + $file.Name)) ([IO.File]::ReadAllText($file.FullName)) }
        function Add-Copy([string]$Name, [scriptblock]$Change) {
            foreach ($leaf in $whole.Keys) { Write-Text (Join-Path $folder $leaf) $whole[$leaf] }
            $path = Join-Path $folder 'runtime-game-result.json'
            if ($null -ne $Change) { $value = Read-Own $path; & $Change $value $value.cavalierIsolatedCold.combatFixture.plan | Out-Null; Write-Text $path (ConvertTo-Json -InputObject $value -Depth 40) }
            $final = Join-Path $folder 'runtime-result.json'; $value = Read-Own $final; $value.gameResultSha256 = Get-KmcVerdictSha256 $path; Write-Text $final (ConvertTo-Json -InputObject $value -Depth 12)
            $ask = [pscustomobject]@{ runId = $good; key = 'copy ' + $Name }; Read-KmcVerdictAnswers @($ask) $candidate $copy $repo $KmcVerdictContractPath; return $script:KmcVerdictAnswers[$ask.key]
        }
        $ways = @($points | Where-Object { $_.id -cin @('Q04.eleven','Q04.miss','Q04.later') } | ForEach-Object { @(@($_.shown)[0]) | Select-Object -Skip 1 })
        $clean = Add-Copy 'unchanged' $null
        Check ($clean.accepted -eq $true -and $ways.Count -eq 5 -and @($ways | Where-Object { $_ -cnotin @($clean.passed) }).Count -eq 0) ('real readers accept the real sample and assert every case the contract names of it (' + @($clean.passed).Count + ' assertions)' + $(if ($clean.accepted -ne $true) { ': ' + $clean.failed[0] }))
        foreach ($row in @(@('the miss taken out of the executed steps', { param($j, $p) $p.steps = @($p.steps | Where-Object { $_.id -cnotlike '*miss*' }) }), @('no executed step at all', { param($j, $p) $p.steps = @() }), @('another actor', { param($j, $p) $p.units.rider.id = $p.units.main.id }), @('another order on the actor', { param($j, $p) $p.actors.rider.sheet.orders = @('Lion') }),
                @('another mode', { param($j, $p) $p.finish.mode.turnBased = $true }), @('another plan executed', { param($j, $p) $p.identity.name = 'supreme-l20' }), @('no assertion counted', { param($j, $p) $j.cavalierIsolatedCold.assertionPassCount = 0 }), @('another producer''s save', { param($j, $p) $j.cavalierIsolatedCold.combatFixture.sourceRun = 'cav02-foundation-horse-02' }))) {
            $answer = Add-Copy $row[0] $row[1]
            Check ($answer.accepted -ne $true -and @($answer.passed).Count -eq 0) ('real readers refuse it with ' + $row[0] + ': ' + ([string]@($answer.failed)[0] -replace '\s+', ' ').Substring(0, [Math]::Min(110, ([string]@($answer.failed)[0] -replace '\s+', ' ').Length)))
        }
        # The charge scenarios assert no names: the contract's observations on their real records.
        $strikes = @(@('cav02-strike-base-01','a delivered charge at level 3'),@('cav02-strike-low-01','a delivered charge at level 2'),@('cav02-strike-stop-01','a stopped charge'),@('cav02-strike-pounce-01','a Pounce after the charge strike'),@('cav02-strike-rider-02','the rider first in initiative'),@('cav02-strike-horse-01','the mount first in initiative'),@('cav02-strike-ranger-07','an ordinary rider'),@('cav03-tactician-life-02','life respec revoke'))
        $asks = @($strikes | Where-Object { Test-Path -LiteralPath (Join-Path $LabRoot ('runtime-evidence\' + $_[0])) } | ForEach-Object { [pscustomobject]@{ runId = $_[0]; key = 'real ' + $_[0] } }); Read-KmcVerdictAnswers $asks $candidate $LabRoot $repo $KmcVerdictContractPath
        $silent = @($strikes | Where-Object { $_[1] -cnotin @(Read-KmcVerdictList $script:KmcVerdictAnswers['real ' + $_[0]] 'passed') } | ForEach-Object { $_[0] })
        Check ($silent.Count -eq 0) ('real readers and the contract''s observations name what eight older runs showed' + $(if ($silent.Count) { ': not ' + ($silent -join ', ') }))
        # The gate log of that build, from the lab: whole, and not when another build's log stands before it.
        $log = Join-Path $LabRoot 'analysis-cache\cavalier-weekend-20261218\runs\gate-04-b6febe99-1.log'; $older = Join-Path $LabRoot 'analysis-cache\cavalier-weekend-20261218\runs\gate-04-eaef83a5-1.log'
        if ((Test-Path -LiteralPath $log) -and (Test-Path -LiteralPath $older)) {
            $gate = Read-KmcVerdictGate ([IO.File]::ReadAllText($log)) $candidate $LabRoot
            Check ($gate.wrong -ceq '' -and $gate.focused.Count -eq 20 -and 'Test-CavalierMighty.ps1' -cin $gate.focused -and 'Test-CavalierCatalog.ps1' -cnotin $gate.focused) ('a real gate log is one whole invocation with its own steps' + $(if ($gate.wrong) { ': it ' + $gate.wrong }))
            Check ((Read-KmcVerdictGate ([IO.File]::ReadAllText($older) + "`r`n" + [IO.File]::ReadAllText($log)) $candidate $LabRoot).wrong -ceq 'is not one whole invocation of the gate') 'and it is refused behind the log of the build before'
        } else { Write-Output '    UNASSESSED the Sprint 04 gate logs are not on this machine; two checks did not run' }
    } else { Write-Output '    UNASSESSED the Sprint 04 evidence is not on this machine; its checks did not run' }

    # ---- 7. Real incidents: three failed runs whose profile was recovered apart, and two old startup checks the contract names.
    $incidents = @('cav02-strike-save-02','cav02-strike-save-03','cav03-party-save-01'); $named = @($contract.resolved | ForEach-Object { [string]$_.runId })
    if (@($incidents + $named | Where-Object { -not (Test-Path -LiteralPath (Join-Path $LabRoot ('runtime-state\run-transactions\' + $_ + '.json'))) }).Count -eq 0) {
        $owing = Join-Path $temp 'incidents'
        foreach ($run in $incidents + $named) {
            foreach ($kind in @('run-transactions','transactions')) { Write-Text (Join-Path $owing ('runtime-state\' + $kind + '\' + $run + '.json')) ([IO.File]::ReadAllText((Join-Path $LabRoot ('runtime-state\' + $kind + '\' + $run + '.json')))) }
            foreach ($leaf in @('orchestration.json','runtime-result.json','cavalier-display-start.json','profile-recovery.json')) { $path = Join-Path $LabRoot ('runtime-evidence\' + $run + '\' + $leaf); if (Test-Path -LiteralPath $path) { Write-Text (Join-Path $owing ('runtime-evidence\' + $run + '\' + $leaf)) ([IO.File]::ReadAllText($path)) } }
        }
        Check (@($incidents | Where-Object { (Get-KmcVerdictDebt $owing $_).Count -ne 0 }).Count -eq 0) 'real incidents: a recovered profile settles the three failed runs'
        foreach ($run in $incidents) { [IO.File]::Delete((Join-Path $owing ('runtime-evidence\' + $run + '\profile-recovery.json'))) }
        Check (@($incidents | Where-Object { -not (Find-Text (Get-KmcVerdictDebt $owing $_) 'no recovery of this run is') }).Count -eq 0) 'real incidents: without that recovery each of them stays open, although its transaction says restored'
        $path = Join-Path $owing ('runtime-evidence\' + $incidents[0] + '\profile-recovery.json'); Write-Text $path ([IO.File]::ReadAllText((Join-Path $LabRoot ('runtime-evidence\' + $incidents[1] + '\profile-recovery.json'))))
        Check ((Get-KmcVerdictDebt $owing $incidents[0]).Count -ne 0) 'real incidents: the recovery of another run settles nothing'
        Check (@($named | Where-Object { (Get-KmcVerdictDebt $owing $_ $contract.resolved).Count -ne 0 -or (Get-KmcVerdictDebt $owing $_).Count -eq 0 }).Count -eq 0) ('old receipts without a settlement stand only by the contract''s own list: ' + ($named -join ', '))
        $path = Join-Path $owing ('runtime-state\run-transactions\' + $named[0] + '.json'); Write-Text $path ([IO.File]::ReadAllText($path) + "`n")
        Check ((Get-KmcVerdictDebt $owing $named[0] $contract.resolved).Count -ne 0) 'and only with their own bytes'
    } else { Write-Output '    UNASSESSED the incident receipts are not on this machine; five checks did not run' }
} finally { Clear-KmcVerdictSources; if (Test-Path -LiteralPath $temp) { Get-ChildItem -LiteralPath $temp -Recurse -Force -File | ForEach-Object { $_.IsReadOnly = $false }; Remove-Item -LiteralPath $temp -Recurse -Force } }
Write-Output ('  CAVALIER VERDICT PASS=' + $script:pass + ' FAIL=' + $script:fail + '; rules, synthetic records and replayed older evidence only, no native qualification')
if ($script:fail -ne 0) { exit 1 }
