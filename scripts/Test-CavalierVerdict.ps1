# Focused gate of Sprint 08C (C08C-1): the Cavalier qualification ledger and its rules (scripts/cavalier/CavalierVerdict.ps1).
#   no parameter        the gate, first of four parts that can run at the same time: the contract against the charter and the plans, the tracked
#                       ledger and its page, a complete synthetic set, the corruptions of its claims, evidence, refusals, candidate, gate log, reviews,
#                       issues and history, and mixed results. Test-CavalierVerdictRefusals.ps1 corrupts the launches and restoration of the same set, and
#                       Test-CavalierVerdictEvidence.ps1 replays real evidence, real incidents and a real gate log. Test-CavalierVerdictWalk.ps1
#                       walks through a whole honest candidate and takes one thing away at each place.
#   -Ledger <path>      reads one ledger against the lab and prints its verdict. Exit 0: valid, HOLD or not. Exit 2: it claims too much.
#   -DescribeRun <id>   prints what the ledger must say about one run, with its launch and hashes, to be put into its case. The cause of a failure is left
#                       empty: the ledger is refused until somebody has written it.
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
    Write-Output ($attempt | ConvertTo-Json -Depth 5); exit 0
}
if ($Ledger) {
    try { $verdict = Get-KmcVerdict (Read-KmcVerdictJson ([IO.Path]::GetFullPath($Ledger))) $LabRoot $repo } finally { Clear-KmcVerdictSources }
    foreach ($row in $verdict.rows) { Write-Output ('{0,-4} {1,-8} {2} of {3} points' -f $row.row, $row.status, $row.passed, $row.of) }
    foreach ($text in $verdict.refusals) { Write-Output ('REFUSED  ' + $text) }
    foreach ($text in $verdict.gaps) { Write-Output ('OPEN     ' + $text) }
    foreach ($text in $verdict.checked) { Write-Output ('ASKED    ' + $text) }; foreach ($text in $verdict.beyond) { Write-Output ('NOT SAID ' + $text) }
    Write-Output ('VERDICT ' + $verdict.label + $(if ($verdict.refusals.Count -ne 0) { ' (the ledger claims what its evidence does not carry)' }))
    if ($verdict.refusals.Count -ne 0) { exit 2 }
    exit 0
}

. (Join-Path $PSScriptRoot 'cavalier\CavalierVerdictFixture.ps1')

function Check-PaidPair($Change, [bool]$Expected, [string]$Name) {
    $writer = @{runId='cav08-plan-mark-save-01'; result='PASS'; producer='cav02-foundation-horse-01'; inventory='a'*64; started=1; ended=10; lionManual='paid/88'}
    $writer.shown = @('save','case Q11.mark each rider pays for a distinct Challenge on the one persistent enemy',
        'case Q02.twenty a mounted level 20 rider saves with the same animal')
    $cold = @{runId='cav08-mark-cold-01'; result='PASS'; producer=$writer.runId; inventory=$writer.inventory; started=11; lionManual=$writer.lionManual}
    $held = @{'plan/mark-save'=@($writer); 'mark/reload'=@($cold)}
    & $Change
    Check ((Test-KmcPaidVerdictPair $held) -eq $Expected) "Paid combat pairing $Name"
}
Check-PaidPair {} $true 'same campaign, custody and later load'
Check-PaidPair { $writer.shown = @('save') } $false 'refuses unproved payment and pair'
Check-PaidPair { $held['plan/mark-save'] += $writer.Clone() } $false 'refuses ambiguous writers'
Check-PaidPair { $writer.result='FAIL' } $false 'rejects failed producer'
Check-PaidPair { $cold.started=10 } $false 'rejects overlap'
Check-PaidPair { $cold.inventory='b'*64 } $false 'rejects changed loader inventory'
Check-PaidPair { $cold.lionManual='other/88' } $false 'rejects crossed Manual'
Check-PaidPair { $cold.runId='cav08-lion-cold-01' } $false 'rejects control'
Check-PaidPair { $held['plan/mark-save'] += @{runId='cav08-plan-mark-save-02'; result='PASS'; started=30} } $false 'rejects newer unmatched writer'
# The pair that paid at peace has its own plan, ids and proofs. Neither pair can stand in for the other.
function Check-QuietPair($Change, [bool]$Expected, [string]$Name) {
    $writer = @{runId='cav08-plan-peace-mark-01'; result='PASS'; producer='cav02-foundation-horse-01'; inventory='a'*64; started=1; ended=10; lionManual='quiet/88'}
    $writer.shown = @('save','case Q11.mark each rider pays one use for a Challenge before any fight',
        'case Q11.mark the save at peace keeps both marks, their spent uses and the mounted pair')
    $cold = @{runId='cav08-peace-cold-01'; result='PASS'; producer=$writer.runId; inventory=$writer.inventory; started=11; lionManual=$writer.lionManual}
    $held = @{'plan/peace-mark'=@($writer); 'peace/reload'=@($cold)}
    & $Change
    Check ((Test-KmcPaidVerdictPair $held -Quiet) -eq $Expected) "Pairing of marks paid at peace $Name"
}
Check-QuietPair {} $true 'same campaign, custody and later load'
Check-QuietPair { $writer.shown = @('save','case Q11.mark each rider pays for a distinct Challenge on the one persistent enemy','case Q02.twenty a mounted level 20 rider saves with the same animal') } $false 'refuses the proofs of the fight'
Check-QuietPair { $cold.runId='cav08-mark-cold-01' } $false 'refuses the reload of the fight'
Check-QuietPair { $cold.runId='cav08-peace-cold-02' } $false 'refuses the other writer''s load'
Check-QuietPair { $cold.runId='cav08-peace-cold-03' } $false 'refuses an unlisted load'
Check-QuietPair { $writer.result='FAIL' } $false 'refuses a failed writer'
Check-QuietPair { $cold.lionManual='other/88' } $false 'refuses another Manual'
Check-QuietPair { $held['plan/mark-save']=$held['plan/peace-mark']; $held['plan/peace-mark']=@() } $false 'refuses the writer under the other plan'

function Check-TransferPair($Change, [bool]$Expected, [string]$Name) {
    $writer = @{runId='cav08-plan-own-save-15'; result='PASS'; producer='cav02-foundation-horse-01'; inventory='a'*64; started=1; ended=10}
    $minimal = @{runId='cav08-plan-own-save-16'; result='PASS'; producer='cav08-minimal-horse-02'; inventory='c'*64; started=20; ended=30}
    $cold = @{runId='cav08-transfer-cold-01'; result='PASS'; producer=$writer.runId; inventory=$writer.inventory; started=11}
    $held = @{'plan/own-save'=@($writer,$minimal); 'transfer/reload'=@($cold)}
    & $Change
    Check ((Test-KmcTransferVerdictPair $held) -eq $Expected) "Mounted transfer pairing $Name"
}
Check-TransferPair {} $true 'latest mod-present save, inventory and later load'
Check-TransferPair { $writer.runId='cav08-plan-own-save-17'; $cold.runId='cav08-transfer-cold-02'; $cold.producer=$writer.runId } $true 'second declared pair'
Check-TransferPair { $cold.runId='cav08-transfer-cold-02' } $false 'refuses the other writer''s load'
Check-TransferPair { $cold.producer='cav08-plan-own-save-17' } $false 'refuses another source'
Check-TransferPair { $cold.runId='cav08-own-cold-29' } $false 'refuses an ordinary load'
Check-TransferPair { $cold.runId='cav08-transfer-cold-03' } $false 'refuses an unlisted load'
Check-TransferPair { $writer.result='FAIL' } $false 'refuses a failed writer'
Check-TransferPair { $cold.result='FAIL' } $false 'refuses a failed load'
Check-TransferPair { $cold.started=10 } $false 'refuses an overlap'
Check-TransferPair { $writer.ended=$null } $false 'refuses a writer without an end'
Check-TransferPair { $cold.inventory='b'*64 } $false 'refuses changed mods'
Check-TransferPair { $writer.inventory=$cold.inventory='' } $false 'refuses missing inventories'
Check-TransferPair { $held['plan/own-save']=@($minimal) } $false 'refuses the minimal writer alone'
Check-TransferPair { $held['plan/own-save'] += @{runId='cav08-plan-own-save-17'; result='PASS'; started=40; ended=50; inventory='a'*64} } $true 'stands beside a newer passing writer'
Check-TransferPair { $held['plan/own-save'] += @{runId='cav08-plan-own-save-17'; result='PASS'; started=40; ended=50; inventory='b'*64} } $false 'refuses a newer writer on other mods'
Check-TransferPair { $held['plan/own-save'] += $writer } $false 'refuses a writer listed twice'
Check-TransferPair { $held['plan/own-save'] += @{runId='cav08-plan-own-save-17'; result='FAIL'; started=40; ended=50; inventory='a'*64} } $false 'refuses a newer failed writer'

# The Lion control uses the OWN launcher but can never fill an OWN observation.
function Check-LionControls($Change, [int]$Wrong, [int]$Missing, [string]$Name) {
    $writer = @{runId='cav08-plan-lion-keep-07'; result='PASS'; producer='cav02-foundation-horse-01'; inventory='a'*64; started=1; ended=10; lionManual='full/88'}
    $load = @{runId='cav08-lion-cold-07'; result='PASS'; producer=$writer.runId; inventory=$writer.inventory; started=11; lionManual=$writer.lionManual}
    $minimal = @{runId='cav08-plan-lion-keep-06'; result='PASS'; producer='cav08-minimal-horse-02'; inventory='b'*64; started=20; ended=30; lionManual='minimal/88'}
    $cold = @{runId='cav08-lion-cold-06'; result='PASS'; producer=$minimal.runId; inventory=$minimal.inventory; started=31; lionManual=$minimal.lionManual}
    $held = @{'plan/lion-keep'=@($writer,$minimal); 'lion/reload'=@($load,$cold)}
    $bad = New-Object Collections.Generic.List[string]
    $open = New-Object Collections.Generic.List[string]
    & $Change
    Test-KmcVerdictLionControls $held $bad $open
    Check ($bad.Count -eq $Wrong -and $open.Count -eq $Missing) "Supplementary Lion control $Name"
}
Check-LionControls {} 0 0 'mod-present then minimal'
foreach ($fresh in @(@('08','09'),@('10','11'))) {
    Check-LionControls {
        $minimal.runId='cav08-plan-lion-keep-' + $fresh[0]; $cold.runId='cav08-lion-cold-' + $fresh[0]; $cold.producer=$minimal.runId
        $writer.runId='cav08-plan-lion-keep-' + $fresh[1]; $load.runId='cav08-lion-cold-' + $fresh[1]; $load.producer=$writer.runId
    } 0 0 ("R5 profiles " + ($fresh -join '/'))
}
Check-LionControls { $writer.started=40; $writer.ended=50; $load.started=51 } 0 0 'minimal then mod-present'
Check-LionControls { $load.started=40 } 0 0 'interleaved profiles, consumers in reverse order'
Check-LionControls { $held.Clear() } 0 2 'entirely omitted'
Check-LionControls { $held['plan/lion-keep']=@($minimal); $held['lion/reload']=@($cold) } 0 1 'minimal only'
Check-LionControls { $held['plan/lion-keep']=@($writer); $held['lion/reload']=@($load) } 0 1 'mod-present only'
Check-LionControls { $load.result='FAIL' } 0 1 'minimal cannot mask a failed mod-present load'
Check-LionControls { $writer.started=40; $writer.ended=50; $load.started=51; $cold.result='FAIL' } 0 1 'mod-present cannot mask a failed minimal load'
Check-LionControls {
    $held['plan/lion-keep'] += @{runId='cav08-plan-lion-keep-05'; result='FAIL'; started=15}
} 0 1 'success in the other profile cannot hide the newer failed writer'
Check-LionControls {
    $new=$writer.Clone(); $new.runId='cav08-plan-lion-keep-05'; $new.started=15; $new.ended=18
    $held['plan/lion-keep'] += $new
} 0 1 'a superseding unmatched save before a successful pair in the other profile'
Check-LionControls {
    $new=$minimal.Clone(); $new.runId='cav08-plan-lion-keep-04'; $new.started=40; $new.ended=50
    $held['plan/lion-keep'] += $new
} 0 1 'later unmatched minimal producer'
Check-LionControls {
    $old=$writer.Clone(); $old.runId='cav08-plan-lion-keep-03'; $old.started=-5; $old.ended=-1
    $late=$load.Clone(); $late.runId='cav08-lion-cold-03'; $late.producer=$old.runId; $late.started=18
    $held['plan/lion-keep'] += $old; $held['lion/reload'] += $late
} 0 1 'later stale consumer of a superseded save'
Check-LionControls { $writer.runId='cav08-plan-lion-keep-05'; $load.producer=$writer.runId } 1 1 'crossed suffix'
Check-LionControls { $minimal.producer=$writer.producer } 1 0 'wrong minimal donor foundation'
function Check-Comparison($Change, [int]$Wrong, [int]$Missing, [string]$Name) {
    $writer = @{runId='cav08-mammoth-save-01'; result='PASS'; producer=''; inventory='a'*64; started=1; ended=10}
    $load = @{runId='cav08-mammoth-cold-01'; result='PASS'; producer=$writer.runId; inventory=$writer.inventory; started=11}
    $held = @{'cavalier-mammoth-save'=@($writer); 'cavalier-mammoth-cold'=@($load)
        'plan/own-save'=@(@{runId='cav08-plan-own-save-11'; result='PASS'; inventory=$writer.inventory; started=12})}
    $bad = New-Object Collections.Generic.List[string]; $open = New-Object Collections.Generic.List[string]
    & $Change
    Test-KmcVerdictControls $held $bad $open -Comparison
    Check ($bad.Count -eq $Wrong -and $open.Count -eq $Missing) "Supplementary Mammoth control $Name"
}
Check-Comparison {} 0 0 'complete'
foreach ($fresh in '03','04') {
    Check-Comparison {
        $writer.runId='cav08-mammoth-save-' + $fresh; $load.runId='cav08-mammoth-cold-' + $fresh; $load.producer=$writer.runId
    } 0 0 "R5 matched $fresh"
}
Check-Comparison { $held.Clear() } 0 1 'entirely omitted'
Check-Comparison { $writer.result='FAIL' } 1 1 'failed writer'
Check-Comparison { $load.started=10 } 1 0 'simultaneous'
Check-Comparison { $held['plan/own-save'][0].inventory='b'*64 } 0 1 'mismatched roster'
Check-Comparison { $load.producer='cav08-public-create-01' } 1 0 'PUB source'
Check-LionControls { $held['lion/reload']=@($load) } 0 1 'missing minimal reload'
Check-LionControls { $held['plan/lion-keep']=@($minimal) } 1 1 'missing mod-present writer'
Check-LionControls { $writer.result='FAIL' } 1 1 'failed writer'
Check-LionControls { $writer.producer='cav08-minimal-horse-02' } 1 0 'minimal foundation'
Check-LionControls { $load.producer='cav08-plan-lion-keep-02' } 1 0 'other producer'
Check-LionControls { $load.inventory='b'*64 } 1 0 'different profile'
Check-LionControls { $cold.inventory=$load.inventory } 1 0 'minimal load with mod-present inventory'
Check-LionControls { $load.lionManual=$cold.lionManual } 1 0 'wrong archive from the other profile'
Check-LionControls { $cold.lionManual=$null; $minimal.lionManual=$null } 1 0 'both archive receipts missing'
Check-LionControls { $load.started=$writer.ended } 1 0 'no strict ordering'
Check-LionControls { $load.runId='cav08-own-cold-07' } 1 0 'ordinary ownership observation'
Check-LionControls { $held['lion/reload']+=$load } 1 0 'duplicate'

# ---- 1. The contract against the charter: every point quotes its row, and nothing of a row's setup or pass signal is left unquoted.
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
# The names themselves come from elsewhere: the plans' own case lists, actors and modes, and the steps of the Tactician and Banner readers. A case that
# was renamed or taken out of its plan fails here.
$astray = @(foreach ($point in $points) { foreach ($way in @($point.shown)) { $parts = @($way); $selection = [string]$parts[0]
    if ($selection -clike 'plan/*') {
        $name = $selection.Substring(5); $commit = [string](Read-KmcVerdict $contract ('plans.' + $name))
        if (-not $commit) { $point.id + ' (no source of ' + $name + ')' } else { $unfit = Test-KmcVerdictPlan $point $way (Get-PlanText $name | ConvertFrom-Json); if ($unfit) { $point.id + ' (' + $unfit + ')' } }
        foreach ($step in @($parts | Select-Object -Skip 1 | Where-Object { $_ -cnotlike 'case *' })) { if ($step -cnotin @('identity','hires','steps','arithmetic')) { $point.id + ' (' + $step + ')' } }
    } elseif ($selection -cmatch '^cavalier-(tactician|banner)-') {
        $steps = [IO.File]::ReadAllText((Join-Path $PSScriptRoot ('runtime\Cavalier' + $(if ($Matches[1] -ceq 'banner') { 'Banner' } else { 'Tactician' }) + '.ps1')))
        foreach ($step in @($parts | Select-Object -Skip 1)) { if (-not $steps.Contains("Step '" + $step + "'")) { $point.id + ' (' + $step + ')' } }
    } } })
Check ($astray.Count -eq 0) ('every plan case and reader step the contract names is in that plan or reader itself' + $(if ($astray.Count) { ': not ' + ($astray -join ', ') }))
$point = @($points | Where-Object { $_.id -ceq 'Q10.expire' })[0]; $plan = Get-PlanText 'flame-kills' | ConvertFrom-Json; $plan.cases = @($plan.cases | ForEach-Object { $_ -creplace 'runs out', 'ends' })
Check ((Test-KmcVerdictPlan $point @($point.shown)[0] $plan) -cmatch 'has no such case') 'a renamed case of a plan is noticed'
$footPoint = @($points | Where-Object { $_.id -ceq 'Q12.unmounted' })[0]
$priorMarks = Get-PlanText 'marks-l12' | ConvertFrom-Json
$priorMarks.cases = @($priorMarks.cases | Where-Object { $_ -cnotlike 'Q12 *' })
Check ((Test-KmcVerdictPlan $footPoint @($footPoint.shown)[0] $priorMarks) -cmatch 'has no such case') 'the old Q03 attack comparison alone has no proof of an unpaired fighter'
$plan = Get-PlanText 'flame-kills' | ConvertFrom-Json; $plan.actors.rider.order = 'Sword'; foreach ($name in @($plan.actors.PSObject.Properties | ForEach-Object { $_.Name })) { $plan.actors.$name.order = 'Sword' }
Check ((Test-KmcVerdictPlan $point @($point.shown)[0] $plan) -cmatch 'has no base Flame') 'and so is another order on its actors'
# Before integration check the joined source for scenario gates still absent from this records tree.
$absent = @(foreach ($gate in $contract.gates) {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $gate))) {
        $object = [string](Read-KmcVerdict $contract 'plans.own-save') + ':scripts/' + $gate
        if ((Get-KmcVerdictFact $repo @('cat-file','-t',$object)).lines -cnotcontains 'blob') { $gate }
    }
})
Check ($absent.Count -eq 0) ('the required gates are real scripts' + $(if ($absent.Count) { ': not ' + ($absent -join ', ') }))

# ---- 2. The tracked ledger says what is true today, and its page shows the same.
$tracked = Read-KmcVerdictJson (Join-Path $repo 'docs\missions\cavalier\SPRINT-08C-LEDGER.json'); $now = Get-KmcVerdict $tracked $LabRoot $repo
foreach ($text in $now.refusals) { Write-Output ('    tracked ledger refused: ' + $text) }
Check ($now.refusals.Count -eq 0) 'the tracked ledger claims nothing its evidence does not carry'
Check ($now.recommendation -ceq [string]$tracked.recommendation) ('the tracked ledger gives the computed recommendation: ' + $now.recommendation)
$page = [IO.File]::ReadAllText((Join-Path $repo 'docs\missions\cavalier\SPRINT-08C-VERDICT.md'))
$differs = @(foreach ($row in $now.rows) { if ($page -cnotmatch ('(?m)^\| ' + $row.row + '\b[^|]*\| ' + [regex]::Escape($row.status) + ' \| ' + $row.passed + ' of ' + $row.of + ' \|')) { $row.row + ' ' + $row.status + ' ' + $row.passed + ' of ' + $row.of } })
Check ($differs.Count -eq 0) ('the page shows the computed status of every row' + $(if ($differs.Count) { ': not ' + ($differs -join ', ') }))

$matrixPath = Join-Path $repo 'docs\missions\cavalier\SPRINT-08C-MATRIX.md'; $matrixText = [IO.File]::ReadAllText($matrixPath)
$absent = @(foreach ($point in $points) { if (-not $matrixText.Contains('**' + $point.id + '**') -or -not $matrixText.Contains([string]$point.what)) { $point.id }; foreach ($way in @($point.shown)) { foreach ($name in @(@($way) | Select-Object -Skip 1)) { if (-not $matrixText.Contains([string]$name)) { $point.id } } } })
Check ($absent.Count -eq 0 -and @($KmcVerdictFiles | Where-Object { -not $matrixText.Contains([string]$_[0]) -or -not $matrixText.Contains([string]$_[2]) -or -not $matrixText.Contains([string]$_[3]) }).Count -eq 0) ('the matrix as a document has every point, every assertion and every record of the contract' + $(if ($absent.Count) { ': not ' + (@($absent | Sort-Object -Unique) -join ', ') }))

# ---- 3. The complete set.
try {
    . $NewSet
    $complete = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -ContractPath $full
    foreach ($line in (@($complete.refusals) + @($complete.gaps) | Select-Object -First 6)) { Write-Output ('    complete set: ' + $line) }
    Check ($complete.label -ceq ('VALIDATOR TEST ONLY: ' + $KmcVerdictComplete) -and @($complete.rows | Where-Object { $_.status -cne 'PASS' }).Count -eq 0) ('the complete synthetic set passes, labeled as a validator test only (' + $selections.Count + ' cases, ' + $points.Count + ' points)')
    $posed = Get-KmcVerdict (Get-Book) $lab $source
    Check ($posed.recommendation -ceq 'HOLD' -and (Find-Text $posed.refusals 'never exchanged') -and (Find-Text $posed.refusals 'it is a synthetic sample')) 'the same set is refused as a qualification ledger'
    $book = Get-Book; $book.purpose = 'qualification'; $posed = Get-KmcVerdict $book $lab $source
    Check ($posed.recommendation -ceq 'HOLD' -and (Find-Text $posed.refusals 'it is a synthetic sample')) 'relabeled as a qualification, it is refused for its synthetic runs'
    Check (Find-Text $posed.refusals '^manual/M1, play-synthetic-m1: no guarded manual session exists') 'and nothing a person played counts while the contract names no guarded session'
    $threw = $false; try { [void](Get-KmcVerdict $book $lab $source -ContractPath $full) } catch { $threw = $true }
    Check $threw 'a qualification cannot bring its own contract'

    $one = 'plan/mighty-l11'; $run = Get-RunName $one
    foreach ($pair in @(@('plan/lion-keep','lion/reload','Lion'),@('cavalier-mammoth-save','cavalier-mammoth-cold','Mammoth'))) {
        $book = Get-Book
        if ($pair[2] -ceq 'Lion') {
            foreach ($id in 'cav08-lion-cold-06','cav08-plan-lion-keep-06') { Remove-Run $id; Remove-Launch $id }
        }
        Set-Unrun $book $pair[1]; Set-Unrun $book $pair[0]
        $partial = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
        Check ($partial.label -cne $complete.label -and ($partial.gaps -join '|') -match ($pair[2]+' cold retention')) ('An omitted ' + $pair[2] + ' pair cannot complete the milestone')
    }
    foreach ($profile in 'minimal','mod-present') {
        $book = Get-Book; $book.recommendation = 'HOLD'
        $suffix = if ($profile -ceq 'minimal') { '06' } else { '07' }
        foreach ($selection in 'plan/lion-keep','lion/reload') {
            $case = Get-Case $book $selection
            $id = @($case.attempts | Where-Object { $_.runId.EndsWith($suffix) })[0].runId
            $case.attempts = @($case.attempts | Where-Object runId -cne $id)
            Remove-Run $id; Remove-Launch $id
        }
        $partial = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
        Check (!$partial.refusals.Count -and $partial.recommendation -ceq 'HOLD' -and
            @($partial.rows | Where-Object status -cne 'PASS').Count -eq 0 -and
            (Find-Text $partial.gaps ("Lion cold retention .*" + $profile))) "Missing $profile Lion pair holds the verdict without scoring a point"
    }
    foreach ($id in 'cav08-plan-lion-keep-06','cav08-lion-cold-07') {
        Refuse "$id with the wrong archived save" 'Lion custody refused' {
            param($b) Edit-Run $b $id 'isolated-campaign-root.json' { param($j) $j.savedGames[-1].sha256 = $b64 }
        }
        Refuse "$id with another staged package" 'it staged another package' {
            param($b) Edit-Receipt $b $id { param($j) $j.packageSha256 = $b64 } 'transactions'
        }
    }
    Refuse 'Lion writer lacks its retained foundation' 'Lion custody refused' {
        param($b) Edit-Run $b 'cav08-plan-lion-keep-06' 'isolated-campaign-root.json' { param($j) $j.savedGames = @($j.savedGames[-1]) }
    }
    Refuse 'Lion writer and request agree on the wrong foundation' 'Lion custody refused' {
        param($b)
        Edit-Run $b 'cav08-plan-lion-keep-07' 'isolated-campaign-root.json' { param($j) $j.savedGames[0].sha256 = $b64 }
        Edit-Run $b 'cav08-plan-lion-keep-07' 'runtime-request.json' { param($j) $j.cavalierCold.manual.sha256 = $b64 }
    }
    Refuse 'Lion consumer carries a second leaf' 'Lion custody refused' {
        param($b) Edit-Run $b 'cav08-lion-cold-06' 'isolated-campaign-root.json' { param($j) $j.savedGames += $j.savedGames[0] }
    }
    # ---- 4. Deliberate corruptions of that set. Where a file changes, the ledger's hashes follow it unless the case is the hash itself.
    Refuse 'zero cases' 'holds no cases' { param($b) $b.cases = @() }
    Refuse 'a case left out' 'exactly one case plan/flame-l5' { param($b) $b.cases = @($b.cases | Where-Object { $_.selection -cne 'plan/flame-l5' }) }
    Refuse 'a case twice' 'exactly one case plan/mighty-l11' { param($b) $b.cases = @($b.cases) + @(Get-Case $b $one) }
    Refuse 'an unknown case' 'knows no selection "plan/other"' { param($b) (Get-Case $b $one).selection = 'plan/other' }
    Refuse 'a pass without an attempt' 'declared PASS, but the evidence gives NOT RUN' { param($b) (Get-Case $b $one).attempts = @(); Remove-Run $run; Remove-Launch $run }
    Refuse 'cold run without its producer' 'missing prior qualified producer' { param($b) Set-Unrun $b 'plan/own-save' }
    foreach ($consumer in 'cavalier-public-cold','cavalier-removal','cavalier-removal-absent') {
        Refuse ("$consumer using a different save") 'missing prior qualified cavalier-' {
            param($b)
            $id = Get-RunName $consumer
            Edit-Run $b $id 'runtime-request.json' { param($j) $j.cavalierCold.producerRunId += '-elsewhere' }
            Edit-Run $b $id 'cavalier-display-start.json' { param($j) $j.requestHash = Get-KmcVerdictSha256 (Get-RunPath $id 'runtime-request.json') }
            Edit-Run $b $id 'orchestration.json' { param($j) $j.cavalierDisplayReceiptSha256 = Get-KmcVerdictSha256 (Get-RunPath $id 'cavalier-display-start.json') }
        }
    }
    Refuse 'public producer replaced after failure' 'missing prior qualified cavalier-public-create' {
        param($b)
        $sel = 'cavalier-public-create'
        $case = Get-Case $b $sel
        $case.attempts += Add-Run $b $sel 'synthetic-cavalier-public-create-02' 'PASS' '2026-12-19T14:00:00Z' @()
        Edit-Budget { param($j) (Get-Entry $j (Get-RunName $sel)).status = 'failed' }
    }
    Refuse 'an admission closed before restoration' 'restoration outside admission' {
        param($b) Edit-Budget { param($j) $admission = Get-Entry $j (Get-RunName 'cavalier-public-create'); $admission.endedUtc = ([DateTimeOffset]$admission.startedUtc).AddSeconds(34).ToString('o') }
    }
    Refuse 'an admission closed before both completions' 'completion outside admission' {
        param($b) Edit-Budget { param($j) $admission = Get-Entry $j (Get-RunName 'cavalier-public-create'); $admission.endedUtc = ([DateTimeOffset]$admission.startedUtc).AddSeconds(49).ToString('o') }
    }
    Refuse 'the outer transaction restored before its staging' 'restoration outside admission or out of order' {
        param($b) Edit-Receipt $b (Get-RunName 'cavalier-removal') { param($j) $j.restoredAtUtc = ([DateTimeOffset]$j.preparedAtUtc).AddSeconds(3).ToString('o') }
    }
    $book = Get-Book; $book.recommendation = 'HOLD'
    $case = Get-Case $book 'cavalier-own-cold'; $case.attempts = @($case.attempts | Where-Object runId -cne 'cav08-own-cold-30')
    Remove-Run 'cav08-own-cold-30'; Remove-Launch 'cav08-own-cold-30'
    $half = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($half.label -ceq 'VALIDATOR TEST ONLY: HOLD' -and (Find-Text $half.gaps 'both real-time and turn-based cold passes')) 'one cold mode cannot stand for both'
    foreach ($bad in 'string','number','array') {
        Refuse "profile settlement as a $bad" 'not recorded as put back' {
            param($b)
            Edit-Run $b 'cav08-own-cold-29' 'cavalier-profile-settled.json' {
                param($j)
                if ($bad -eq 'array') { $j.profileRestoredAndVerified = @($true) }
                elseif ($bad -eq 'number') { $j.profileRestoredAndVerified = 1 }
                else { $j.profileRestoredAndVerified = 'true' }
            }
        }
    }
    Refuse 'numeric save protection' 'not recorded as put back' {
        param($b) Edit-Run $b 'cav08-own-cold-05' 'runtime-result.json' { param($j) $j.saveProtectionPassed=1 }
    }
    Refuse 'singleton array for transaction restoration' 'restoration is not complete' {
        param($b) Edit-Receipt $b 'cav08-own-cold-30' { param($j) $j.modsRestored=@($true) }
    }
    foreach ($fault in 'disabled','absent','identical','changed','injected','capture','crossed','binary') {
        $caseId = if ($fault -cin 'injected','crossed') { 'cav08-own-cold-05' } else { 'cav08-own-cold-29' }
        $reason = if ($fault -eq 'capture') { 'inside the game' } elseif ($fault -eq 'injected') { 'missing prior qualified producer' } else { 'OWN loader inventory refused' }
        Refuse "OWN resealed loader $fault" $reason {
            param($b)
            Edit-Run $b $caseId 'runtime-loader-inventory.json' {
                param($j)
                $o = $j.observations
                switch ($fault) {
                    'capture' { $o.capturedInNativeProcess=@($true) }
                    'disabled' { $o.modEntries[1].enabled=$false }
                    'absent' { $o.loadedAssemblies=@($o.loadedAssemblies[0]) }
                    'identical' { $o.modEntries=@($o.modEntries[0]); $o.loadedAssemblies=@($o.loadedAssemblies[0]) }
                    'changed' { $o.loadedAssemblies[1].mvid='00000000-0000-0000-0000-000000000000' }
                    'binary' { $o.loadedAssemblies[0].sha256='b' * 64 }
                    'injected' { $o.loadedAssemblies+=[pscustomobject]@{ name='Injected';fullName='Injected, Version=1';sha256='c' * 64;mvid='synthetic-extra';dynamic=$false;location='X:\extra' } }
                    'crossed' { $o.modEntries += [pscustomobject]@{ id='CallOfTheWild';enabled=$true;active=$true } }
                }
            }
            $resealed = Get-KmcVerdictSha256 (Get-RunPath $caseId 'runtime-loader-inventory.json')
            Edit-Run $b $caseId 'runtime-artifacts.json' { param($j) $j.artifacts[0].sha256=$resealed }
            if ($caseId -ceq 'cav08-own-cold-05') { Edit-Run $b $caseId 'base-game-isolation-result.json' { param($j) $j.runtimeLoaderInventorySha256=$resealed } }
        }
    }
    Refuse 'a missing minimal turn-based control' 'both real-time and turn-based cold passes' {
        param($b)
        $case = Get-Case $b 'cavalier-own-cold'
        $case.attempts = @($case.attempts | Where-Object runId -cne 'cav08-own-cold-06')
        Remove-Run 'cav08-own-cold-06'; Remove-Launch 'cav08-own-cold-06'
    }
    Refuse 'minimal OWN with a retained dependency' 'minimal OWN cannot retain dependencies' {
        param($b)
        Edit-Run $b 'cav08-own-cold-05' 'base-game-isolation-result.json' { param($j) $j | Add-Member -NotePropertyName retainedDependencies -NotePropertyValue @('another mod') }
    }
    Refuse 'minimal OWN with an ambiguous restoration flag' 'does not prove the minimal installation' {
        param($b)
        Edit-Run $b 'cav08-plan-own-save-03' 'base-game-isolation-result.json' { param($j) $j.modsRestored='true' }
    }
    Refuse 'OWN sourced from the other profile' 'missing prior qualified producer' {
        param($b)
        $id='cav08-own-cold-06'
        Edit-Run $b $id 'runtime-request.json' { param($j) $j.cavalierCold.producerRunId='cav08-plan-own-save-15' }
        Edit-Run $b $id 'cavalier-display-start.json' { param($j) $j.requestHash=Get-KmcVerdictSha256 (Get-RunPath $id 'runtime-request.json') }
        Edit-Run $b $id 'orchestration.json' { param($j) $j.cavalierDisplayReceiptSha256=Get-KmcVerdictSha256 (Get-RunPath $id 'cavalier-display-start.json') }
    }
    Refuse 'a failed real-time repeat before a successful turn-based load' 'both real-time and turn-based cold passes' {
        param($b)
        $case = Get-Case $b 'cavalier-own-cold'
        $first = [DateTimeOffset](@((Read-Own $budgetPath).entries | Where-Object { $_.selection -clike '*/launch/cav08-own-cold-29' })[0].startedUtc)
        $bad = Add-Run $b 'cavalier-own-cold' 'cav08-own-cold-02' 'FAIL' ($first.AddSeconds(60).ToString('o')) @()
        $case.attempts += $bad
    }
    function Add-FreezeControls($Book) {
        $n=0
        foreach ($end in '04','05','07','08','09','10') {
            $sel = if ($end -cin '04','05') { 'plan/own-save' } else { 'cavalier-own-cold' }
            $id = if ($sel -ceq 'plan/own-save') { "cav08-plan-own-save-$end" } else { "cav08-own-cold-$end" }
            $case=Get-Case $Book $sel
            $case.attempts += Add-Run $Book $sel $id 'PASS' ("2026-12-19T15:0${n}:00Z") $wanted[$sel]
            $n++
        }
    }
    $book=Get-Book
    Add-FreezeControls $book
    $freezeVerdict=Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full
    Undo-All
    Check ($freezeVerdict.recommendation -ceq $KmcVerdictComplete -and !$freezeVerdict.refusals.Count) 'the exact four frozen ownership controls from the two newest saves'
    if ($freezeVerdict.refusals.Count) { Write-Output $freezeVerdict.refusals }
    $book=Get-Book
    $minute=0
    foreach ($id in 'plan-own-save-10','own-cold-20','own-cold-19','plan-own-save-11','own-cold-22','own-cold-21',
        'plan-own-save-12','own-cold-24','own-cold-23','plan-own-save-13','own-cold-26','own-cold-25') {
        $sel = if ($id -clike 'plan-*') { 'plan/own-save' } else { 'cavalier-own-cold' }
        $case = Get-Case $book $sel
        $case.attempts += Add-Run $book $sel ('cav08-'+$id) 'PASS' (([DateTimeOffset]'2026-12-19T15:00:00Z').AddMinutes($minute++).ToString('o')) $wanted[$sel]
    }
    $fresh = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full
    Undo-All
    Check ($fresh.recommendation -ceq $KmcVerdictComplete -and !$fresh.refusals.Count) 'both fresh cold modes from each own writer on its declared profile'
    if ($fresh.refusals.Count) { Write-Output $fresh.refusals }
    # Fresh attempts and the reserved retries are independent schedules. Historical
    # controls remain present so the latest writer in each profile must win.
    foreach ($schedule in @(
        @('plan-own-save-14','own-cold-27','own-cold-28','plan-own-save-15','own-cold-29','own-cold-30',
          'plan-lion-keep-08','lion-cold-08','plan-lion-keep-09','lion-cold-09','mammoth-save-03','mammoth-cold-03'),
        @('plan-own-save-17','own-cold-34','own-cold-33','plan-own-save-16','own-cold-32','own-cold-31',
          'plan-lion-keep-11','lion-cold-11','plan-lion-keep-10','lion-cold-10','mammoth-save-04','mammoth-cold-04')
    )) {
        $book=Get-Book
        $minute=0
        foreach ($id in $schedule) {
            $sel = switch -Wildcard ($id) {
                'plan-own-save-*' { 'plan/own-save' }
                'own-cold-*' { 'cavalier-own-cold' }
                'plan-lion-keep-*' { 'plan/lion-keep' }
                'lion-cold-*' { 'lion/reload' }
                'mammoth-save-*' { 'cavalier-mammoth-save' }
                'mammoth-cold-*' { 'cavalier-mammoth-cold' }
            }
            $native = if ($sel -ceq 'lion/reload') { 'cavalier-own-cold' } else { $sel }
            $case = Get-Case $book $sel
            # The set already holds the first mod-present writer and its two loads: the transfer needs them.
            if (@($case.attempts | Where-Object runId -ceq ('cav08-'+$id)).Count) { continue }
            $case.attempts += Add-Run $book $native ('cav08-'+$id) 'PASS' (([DateTimeOffset]'2026-12-19T15:00:00Z').AddMinutes($minute++).ToString('o')) $wanted[$sel]
        }
        $r5 = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full
        Undo-All
        Check ($r5.recommendation -ceq $KmcVerdictComplete -and !$r5.refusals.Count) ("both OWN modes, both Lion profiles and matched Mammoth from " + $schedule[0])
        if ($r5.refusals.Count) { Write-Output $r5.refusals }
    }
    function Remove-SkillProof($Book, [string]$From) {
        if ($From -ceq 'manual') {
            $at = (Get-Case $Book 'manual/M1').attempts[0]
            Edit-Json (Join-Path $lab $at.record) { param($j) $j.observations = @($j.observations | Where-Object { $_.name -cne 'the skills of both' }) }
            $at.recordSha256 = Get-KmcVerdictSha256 (Join-Path $lab $at.record)
        } else {
            Edit-Run $Book (Get-RunName 'cavalier-public-create') 'runtime-game-result.json' {
                param($j)
                $j.cavalierIsolatedCold.shown = @($j.cavalierIsolatedCold.shown | Where-Object { $_.name -cne 'the exact class skills on both sheets' })
            }
        }
    }
    foreach ($from in 'manual','public') {
        $book = Get-Book
        Remove-SkillProof $book $from
        $result = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full
        Undo-All
        Check ($result.recommendation -ceq $KmcVerdictComplete -and !$result.refusals.Count) "the other skill observation stands without $from proof"
    }
    Refuse 'neither skill observation' '^Q01\.skills .*did not assert "the exact class skills on both sheets"' {
        param($b)
        Remove-SkillProof $b 'manual'
        Remove-SkillProof $b 'public'
    }
    foreach ($tied in 'plan/own-save','cavalier-own-cold') {
        foreach ($prepend in $false,$true) {
            Refuse "$tied simultaneous pass and failure (failure first $prepend)" 'ambiguous launch chronology' {
                param($b)
                Add-FreezeControls $b
                $case = Get-Case $b $tied
                $bad = if ($tied -ceq 'plan/own-save') {
                    Add-Run $b $tied 'cav08-plan-own-save-02' 'FAIL' '2026-12-19T15:00:00Z' @()
                } else {
                    Add-Run $b $tied 'cav08-own-cold-02' 'FAIL' '2026-12-19T15:02:00Z' @()
                }
                if ($prepend) { $case.attempts = @($bad) + @($case.attempts) } else { $case.attempts += $bad }
            }
        }
    }
    Refuse 'freeze crossing the two profiles' 'missing prior qualified producer' {
        param($b)
        Add-FreezeControls $b
        $id='cav08-own-cold-10'
        Edit-Run $b $id 'runtime-request.json' { param($j) $j.cavalierCold.producerRunId='cav08-plan-own-save-04' }
        Edit-Run $b $id 'cavalier-display-start.json' { param($j) $j.requestHash=Get-KmcVerdictSha256 (Get-RunPath $id 'runtime-request.json') }
        Edit-Run $b $id 'orchestration.json' { param($j) $j.cavalierDisplayReceiptSha256=Get-KmcVerdictSha256 (Get-RunPath $id 'cavalier-display-start.json') }
    }
    Refuse 'a later failed save before using the old pair of passes' 'OWN producer has no current pass' {
        param($b)
        $case = Get-Case $b 'plan/own-save'
        $case.attempts += Add-Run $b 'plan/own-save' 'cav08-plan-own-save-02' 'FAIL' '2026-12-19T14:00:00Z' @()
        $case.status = 'FAIL'; $case.next = 'Examine the second write.'
    }
    Refuse 'a producer still running during cold admission' 'missing prior qualified producer' {
        param($b)
        Edit-Budget { param($j) @($j.entries | Where-Object { $_.selection -clike '*/launch/cav08-plan-own-save-15' })[0].endedUtc = '2026-12-19T13:30:00Z' }
    }
    Refuse 'an omitted path' '^Q09\.base \(base Paw, real time' { param($b) Set-Unrun $b 'plan/paw-base' }
    Refuse 'an omitted order' '^C12\.base\.Lion \(base Lion' { param($b) foreach ($way in @(@($points | Where-Object { $_.id -ceq 'C12.base.Lion' })[0].shown)) { Set-Unrun $b ([string]@($way)[0]) } }
    Refuse 'an omitted mode' '^Q10\.turns \(base Flame, turn-based' { param($b) Set-Unrun $b 'plan/flame-turns' }
    Refuse 'a missing negative control' '^Q04\.cancel \(negative control, real time' { param($b) Set-Unrun $b 'cavalier-strike-stop' }
    Refuse 'an open case without its next step' 'needs its next step' { param($b) Set-Unrun $b $one; (Get-Case $b $one).next = '' }
    Refuse 'a blocked case without a cause' 'needs its cause and reason' { param($b) Set-Unrun $b $one; $case = Get-Case $b $one; $case.status = 'BLOCKED'; $case.blocked = [pscustomobject]@{ cause = 'bad luck'; reason = 'none' } }
    Refuse 'a status that is none' '"OK" is no status' { param($b) (Get-Case $b $one).status = 'OK' }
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
    Refuse 'no package branch' 'no matching candidate branch' { param($b) $path = Join-Path $lab $b.candidate.packageManifest; Edit-Json $path { param($j) $j.PSObject.Properties.Remove('branch') }; $b.candidate.packageManifestSha256 = Get-KmcVerdictSha256 $path }
    Refuse 'an observer built on another branch' 'observer package has no matching candidate branch' { param($b) $path = Join-Path $lab $b.candidate.observer.packageManifest; Edit-Json $path { param($j) $j.branch = 'main' }; $b.candidate.observer.packageManifestSha256 = Get-KmcVerdictSha256 $path }
    Refuse 'no frozen candidate' 'attempt without a sound candidate' { param($b) $b.candidate = [pscustomobject]@{ state = 'not frozen' } }
    # The gate.
    function Set-Gate($Book, [string]$Text) { Save-Before $gateLog; Write-Text $gateLog $Text; $Book.regression.logSha256 = Get-KmcVerdictSha256 $gateLog }
    Refuse 'a non-Kingmaker target' 'lacks a required build, built-in check or Kingmaker target' { param($b) Set-Gate $b $gateText.Replace('assembly Kingmaker','assembly Wrath') }
    Refuse 'a missing Candidate built-in' 'lacks a required build, built-in check or Kingmaker target' { param($b) Set-Gate $b $gateText.Replace('Test-PairedActivationContracts.ps1','Another.ps1') }
    function Add-Supplement($Book, [string]$Head) {
        $short = 'FOCUSED Test-CavalierCatalog.ps1, '
        Set-Gate $Book (($gateText.Replace($short, '') -creplace '(?m)^PASS FOCUSED Test-CavalierCatalog\.ps1 \(1\.0s\)\r\n', '').Replace('PASS=' + $gateSteps.Count, 'PASS=' + ($gateSteps.Count - 1)))
        $picked = 'Fast: build, FAST components, FAST Validate-Source.ps1, FOCUSED Test-CavalierCatalog.ps1'
        $key = 'synthetic-budget:additional'
        Edit-Budget {
            param($j)
            @($j.entries | Where-Object { $_.entryId -ceq $gateId })[0].selection = $gateSelection.Replace($short, '')
            $j.entries += [pscustomobject]@{ entryId = $key; kind = 'tier'; selection = $picked; launch = $false; status = 'completed'; startedUtc = '2026-12-19T09:41:00Z'; endedUtc = '2026-12-19T09:43:00Z' }
        }
        $path = Join-Path $lab 'logs/extra.log'; Save-Before $path
        $lines = @('Workflow budget: admitted tier "' + $picked + '" as ' + $key + '; budget synthetic-budget')
        $lines += @($picked.Substring(6) -split ', ' | ForEach-Object { 'PASS ' + $_ + ' (1.0s)' })
        $lines += @(('Workflow budget: completed ' + $key + '; budget synthetic-budget'), 'TIER FAST PASS=4 FAIL=0 (2.0 min)', ('DLL=' + $script:dll.ToUpperInvariant() + ' SIZE=1'), ('GATE-EXIT=0 ELAPSED-MIN=2 HEAD=' + $Head))
        Write-Text $path ($lines -join "`r`n")
        $Book.regression | Add-Member -NotePropertyName supplements -NotePropertyValue @([pscustomobject]@{ log = 'logs/extra.log'; logSha256 = Get-KmcVerdictSha256 $path })
    }
    $book = Get-Book; Add-Supplement $book $script:commit
    $separate = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($separate.label -ceq ('VALIDATOR TEST ONLY: ' + $KmcVerdictComplete)) ('a separate bound focused gate covers the missing step ' + ($separate.refusals -join ','))
    Refuse 'a supplement from another commit' 'supplementary log is not a passed' { param($b) Add-Supplement $b $reviewed }
    Refuse 'a duplicate supplementary log' 'Duplicate gate admission' { param($b) Add-Supplement $b $script:commit; $b.regression.supplements *= 2 }
    Refuse 'a missing OWN resolution' 'it needs the acceptance of OWN' { param($b) $issue = @($b.issues | Where-Object id -ceq 'K08')[0]; $issue.resolution = @($issue.resolution | Where-Object subject -cne 'OWN') }
    Refuse 'a gate log of another commit' 'not a passed Candidate gate of this commit' { param($b) Set-Gate $b $gateText.Replace($script:commit, $reviewed) }
    Refuse 'two invocations in one log' 'not one whole invocation' { param($b) Set-Gate $b ($gateText + "`r`n" + $gateText) }
    Refuse 'a gate whose missing step stands in an older log before it' 'not one whole invocation' { param($b) Set-Gate $b ('PASS FOCUSED Test-CavalierCatalog.ps1 (1.0s)' + "`r`n" + $gateText.Replace($gateId, 'synthetic-budget:older') + "`r`n" + ($gateText -creplace 'PASS FOCUSED Test-CavalierCatalog\.ps1 \(1\.0s\)\r\n', '')) }
    Refuse 'a selected step that did not pass' 'does not show every selected step passed' { param($b) Set-Gate $b ($gateText -creplace '(?m)^PASS FOCUSED Test-CavalierCatalog\.ps1 \(1\.0s\)\r\n', '') }
    Refuse 'a gate its budget does not know' 'no completed entry in its workflow budget' { param($b) Edit-Budget { param($j) $j.entries = @($j.entries | Where-Object { $_.entryId -cne $gateId }) } }
    Refuse 'a gate that left out the 240 level records' 'did not include Test-CavalierCatalog\.ps1' { param($b) $short = 'FOCUSED Test-CavalierCatalog.ps1, '; Set-Gate $b (($gateText.Replace($short, '') -creplace '(?m)^PASS FOCUSED Test-CavalierCatalog\.ps1 \(1\.0s\)\r\n', '').Replace('PASS=' + $gateSteps.Count, 'PASS=' + ($gateSteps.Count - 1))); Edit-Budget { param($j) @($j.entries | Where-Object { $_.entryId -ceq $gateId })[0].selection = $gateSelection.Replace($short, '') } }
    Refuse 'no gate' 'Candidate gate on the candidate is not recorded' { param($b) $b.regression.log = $null }
    # Reviews and issues.
    function Set-Reviewed($Book, [switch]$KeepEvents) {
        $file = Join-Path $reviewFolder 'review.md'
        if (-not $KeepEvents) {
            Save-Before (Join-Path $reviewFolder 'events.jsonl')
            Write-ReviewEvents $reviewFolder ([IO.File]::ReadAllText($file))
        }
        $hash = Get-KmcVerdictSha256 $file
        foreach ($row in $Book.reviews) { $row.reviewSha256 = $hash }
        foreach ($row in $Book.issues) { foreach ($part in @($row.resolution)) { $part.reviewSha256 = $hash } }
    }
    foreach ($word in 'VERDICT 08B (BATCH 1): ACCEPT','VERDICT 08B (public scenarios only): ACCEPT',
        "VERDICT 08B: ACCEPT`nScope: BATCH 1 ONLY", "VERDICT 08B: ACCEPT`n- **Final verdict: CHANGES REQUIRED**",
        "VERDICT 08B: ACCEPT`nVERDICT: CHANGES REQUIRED", "VERDICT 08B: ACCEPT`n**Final verdict: CHANGES REQUIRED**",
        '> VERDICT 08B: ACCEPT', "VERDICT 08B: ACCEPT`nVERDICT 08B: CHANGES REQUIRED", 'VERDICT 08B: ACCEPT PROVIDED THAT') {
        Refuse "partial or quoted review $word" 'Child 08B: its receipt does not accept 08B' {
            param($b)
            $path = Join-Path $reviewFolder 'review.md'; Save-Before $path
            Write-Text $path ([IO.File]::ReadAllText($path).Replace('**VERDICT 08B: ACCEPT**', $word))
            Set-Reviewed $b
        }
    }
    Refuse 'a last child cannot approve the entire source' 'No reviewer accepted the combined source' {
        param($b) $b.reviews = @($b.reviews | Where-Object { $_.child -cne 'COMBINED' })
    }
    Refuse 'two receipts disagree about the same combined head' 'contradictory decisions for COMBINED' {
        param($b)
        $child = @($b.reviews | Where-Object child -ceq '08B')[0]
        $child.receipt = 'reviews/separate'
        $folder = Join-Path $lab $child.receipt
        $report = "## VERDICT`nVERDICT 08B: ACCEPT`nVERDICT COMBINED: CHANGES REQUIRED"
        Write-Text (Join-Path $folder 'review.md') $report
        Write-ReviewEvents $folder $report
        [IO.File]::Copy((Join-Path $reviewFolder 'run.json'), (Join-Path $folder 'run.json'))
        $child.reviewSha256 = Get-KmcVerdictSha256 (Join-Path $folder 'review.md')
    }
    Refuse 'a whole-source rejection next to a child acceptance' 'receipt does not accept COMBINED' {
        param($b) $path = Join-Path $reviewFolder 'review.md'; Save-Before $path
        Write-Text $path ([IO.File]::ReadAllText($path).Replace('VERDICT COMBINED: ACCEPT','VERDICT COMBINED: CHANGES REQUIRED'))
        Set-Reviewed $b
    }
    Refuse 'a negative decision on the exact final source' 'Explicit rejection on the reviewed source for OWN' {
        param($b) $path = Join-Path $reviewFolder 'review.md'; Save-Before $path
        Write-Text $path ([IO.File]::ReadAllText($path).Replace('VERDICT OWN: ACCEPT','VERDICT OWN: HOLD'))
        Set-Reviewed $b
    }
    Refuse 'two manifest rows for Info.json hide a missing DLL row' 'does not hold the files its manifest lists' {
        param($b) $path = Join-Path $lab $b.candidate.packageManifest
        Edit-Json $path { param($j) $j.entries[1] = $j.entries[0] }
        $b.candidate.packageManifestSha256 = Get-KmcVerdictSha256 $path
    }
    Refuse 'duplicate paths inside the archive' 'does not hold the files its manifest lists' {
        param($b) $path = Join-Path $lab 'artifacts\synthetic.zip'; Save-Before $path
        $zip = [IO.Compression.ZipFile]::Open($path, [IO.Compression.ZipArchiveMode]::Update)
        try { [void]$zip.CreateEntry('KingmakerMountedCombat/Info.json') } finally { $zip.Dispose() }
        $b.candidate.packageSha256 = Get-KmcVerdictSha256 $path
        $manifestPath = Join-Path $lab $b.candidate.packageManifest
        Edit-Json $manifestPath { param($j) $j.packageSha256 = $b.candidate.packageSha256 }
        $b.candidate.packageManifestSha256 = Get-KmcVerdictSha256 $manifestPath
    }
    foreach ($flag in 'worktreeClean','qualificationEligible') {
        Refuse ("an observer with $flag false") 'observer package was not built clean' {
            param($b) $path = Join-Path $lab $b.candidate.observer.packageManifest
            Edit-Json $path { param($j) $j.$flag = $false }
            $b.candidate.observer.packageManifestSha256 = Get-KmcVerdictSha256 $path
        }
    }
    foreach ($pin in $contract.acceptedHistory) {
        Check ((Test-KmcVerdictReceipt $pin $pin.subject $LabRoot) -ceq '') ('exact historical report and final message of ' + $pin.subject)
        Check (-not (Test-KmcVerdictHistoricalReceipt $pin 'COMBINED')) ('the report of ' + $pin.subject + ' cannot decide COMBINED')
    }
    Check (-not (Test-KmcVerdictDisposition "<pre>`n## VERDICT`nVERDICT COMBINED: ACCEPT`n</pre>" 'COMBINED')) 'an HTML quote is no verdict'
    Check (Test-KmcVerdictDisposition "## VERDICT`nVERDICT 07A: ACCEPT`nVERDICT 07B: CHANGES REQUIRED" '07A') 'separate decisions retain their scope'
    foreach ($field in 'candidate','snapshotHead','snapshotDirtyEntries','exit','resultPresent','wrapped') {
        Refuse "a non-scalar reviewer record for $field" 'receipt has ambiguous fields' {
            param($b)
            $path = Join-Path $reviewFolder 'run.json'
            if ($field -ceq 'wrapped') {
                Save-Before $path
                Write-Text $path ('[' + [IO.File]::ReadAllText($path) + ']')
            } else { Edit-Json $path { param($j) $j.$field = @($j.$field) } }
            $sha = Get-KmcVerdictSha256 $path
            foreach ($row in $b.reviews) { $row.runSha256 = $sha }
            foreach ($row in $b.issues) { foreach ($part in @($row.resolution)) { $part.runSha256 = $sha } }
        }
    }
    foreach ($malformed in '{"type":"Item.Completed","item":{"type":"agent_message","text":"HOLD"}}',
        '{"type":"item.completed","item":{"type":["agent_message"],"text":"HOLD"}}',
        '{"type":"item.completed","item":{"type":"Agent_Message","text":"HOLD"}}') {
        Refuse "a malformed final event $malformed" 'differs from the final reviewer message' {
            param($b)
            $path = Join-Path $reviewFolder 'events.jsonl'; Save-Before $path
            $lines = [IO.File]::ReadAllLines($path)
            Write-Text $path ((@($lines[0,1]) + $malformed + @($lines[2,3])) -join "`n")
        }
    }
    foreach ($fault in 'commentary','duplicate','copied','dangling','wrapped','absent','late') {
        Refuse "an ambiguous final answer ($fault)" 'differs from the final reviewer message' {
            param($b)
            $path = Join-Path $reviewFolder 'events.jsonl'; Save-Before $path
            $lines = [IO.File]::ReadAllLines($path)
            $item = ($lines[2] | ConvertFrom-Json).item
            $final = @{ type='item.completed'; item=@{ type='agent_message'; text=$item.text; phase='final_answer' } }
            $copied = @{ type='item.completed'; item=@{ type='agent_message'; text=$item.text; phase='commentary' } }
            $hold = @{ type='item.completed'; item=@{ type='agent_message'; text='HOLD'; phase='final_answer' } }
            $between = @(switch ($fault) {
                'commentary' { $copied }
                'duplicate' { $hold; $final }
                'copied' { $hold; $copied }
                'dangling' { $final; $hold.type='item.updated'; $hold }
                'wrapped' { $final.item.phase=@('final_answer'); $final }
                'absent' { $final.item.Remove('phase'); $final }
                'late' { $final; @{type='item.started'; item=@{type='command_execution'}} }
            })
            $serialized = @($between | ForEach-Object { ConvertTo-Json -InputObject $_ -Compress -Depth 5 })
            Write-Text $path ((@($lines[0,1]) + $serialized + $lines[3]) -join "`n")
        }
    }
    Refuse 'a thread change inside a completed turn' 'differs from the final reviewer message' {
        param($b) $path = Join-Path $reviewFolder 'events.jsonl'; Save-Before $path
        $lines = [IO.File]::ReadAllLines($path)
        Write-Text $path ((@($lines[0,1,2]) + '{"type":"thread.started"}' + $lines[3]) -join "`n")
    }
    Refuse 'an earlier message outside the completed turn' 'differs from the final reviewer message' {
        param($b) $path = Join-Path $reviewFolder 'events.jsonl'; Save-Before $path
        $lines = [IO.File]::ReadAllLines($path)
        Write-Text $path ($lines[2,0,3] -join "`n")
    }
    Refuse 'acceptance copied over a different final response' 'differs from the final reviewer message' {
        param($b) $path = Join-Path $reviewFolder 'events.jsonl'; Save-Before $path
        Write-ReviewEvents $reviewFolder ([IO.File]::ReadAllText((Join-Path $reviewFolder 'review.md')).Replace('VERDICT 08B: ACCEPT','VERDICT 08B: CHANGES REQUIRED'))
        Set-Reviewed $b -KeepEvents
    }
    Refuse 'no batch on a launch' 'lacks a valid batch ID' {
        param($b) Edit-Budget { param($j) $j.entries[0].PSObject.Properties.Remove('batchId') }
    }
    Refuse 'an invented selection suffix which could split a batch count' 'noncanonical Cavalier selection' {
        param($b) Edit-Budget { param($j)
            $entry = @($j.entries | Where-Object { $_.selection -like 'cavalier-isolated-paladin/*' })[0]
            $entry.batchKey = 'cavalier-isolated-paladin/other'
            $entry.selection = $entry.selection.Replace('/-/','/other/')
        }
    }
    Refuse 'six distinct selections in one batch' 'More than five selections' {
        param($b) Edit-Budget { param($j) foreach ($entry in $j.entries | Where-Object launch) { $entry.batchId = 'synthetic-budget:six' } }
    }
    Refuse 'three attempts in one batch including the success' 'More than two attempts' {
        param($b)
        $case = Get-Case $b 'cavalier-isolated-paladin'
        foreach ($n in 1,2) {
            $extra = Add-Run $b 'cavalier-isolated-paladin' ('three-' + $n) 'PASS' "2026-12-19T15:0${n}:00Z" $wanted['cavalier-isolated-paladin']
            $case.attempts = @($case.attempts) + @($extra)
        }
        Edit-Budget { param($j) foreach ($entry in $j.entries | Where-Object { $_.selection -like 'cavalier-isolated-paladin/*' }) { $entry.batchId = 'synthetic-budget:three' } }
    }
    Refuse 'a child without a review' 'Child 06B is not accepted' { param($b) @($b.reviews | Where-Object { $_.child -ceq '06B' })[0].verdict = 'open' }
    Refuse 'a child left out' 'exactly one review entry for 04C' { param($b) $b.reviews = @($b.reviews | Where-Object { $_.child -cne '04C' }) }
    Refuse 'an acceptance of another commit than the reviewer had' 'Child 08B: its receipt is of another commit' { param($b) @($b.reviews | Where-Object { $_.child -ceq '08B' })[0].commit = $script:commit }
    Refuse 'an acceptance its reviewer did not give' 'Child 05B: its receipt does not accept 05B' { param($b) $path = Join-Path $reviewFolder 'review.md'; Save-Before $path; Write-Text $path ([IO.File]::ReadAllText($path).Replace('VERDICT 05B: ACCEPT', 'VERDICT 05B: CHANGES REQUIRED')); Set-Reviewed $b }
    Refuse 'an acceptance without its receipt' 'Child 01A: its receipt is missing' { param($b) $b.reviews[0].reviewSha256 = $b64 }
    Refuse 'an issue dropped from the ledger' 'Issue K02 is missing from the ledger or has another weight' { param($b) $b.issues = @($b.issues | Where-Object { $_.id -cne 'K02' }) }
    Refuse 'a blocking issue made a known one' 'Issue K01 is missing from the ledger or has another weight' { param($b) $b.issues[0].level = 'known' }
    Refuse 'an acceptance of a part only' 'Child 08B: its receipt does not accept 08B' { param($b) $path = Join-Path $reviewFolder 'review.md'; Save-Before $path; Write-Text $path ([IO.File]::ReadAllText($path).Replace('VERDICT 08B: ACCEPT', 'VERDICT 08B BATCH 1: ACCEPT')); Set-Reviewed $b }
    Refuse 'the merge of another child as an acceptance' 'Child 08B: a merge is no acceptance of it' { param($b) $row = @($b.reviews | Where-Object { $_.child -ceq '08B' })[0]; $row | Add-Member -NotePropertyName merge -NotePropertyValue $script:commit }
    Refuse 'a blocking issue closed without the acceptance it needs' 'Issue K01 is not closed: it needs the acceptance of PLANS 05' { param($b) $b.issues[0].resolution = @() }
    Refuse 'the acceptance of one plan set as that of another' 'Issue K08 is not closed: it needs the acceptance of PLANS 06' { param($b) @($b.issues | Where-Object { $_.id -ceq 'K08' })[0].resolution = $b.issues[0].resolution }
    Refuse 'a rejecting review as the resolution of an issue' 'Issue K08 is not closed: BREADTH: its receipt does not accept BREADTH' { param($b) $path = Join-Path $reviewFolder 'review.md'; Save-Before $path; Write-Text $path ([IO.File]::ReadAllText($path).Replace('VERDICT BREADTH: ACCEPT', 'VERDICT BREADTH: CHANGES REQUIRED')); Set-Reviewed $b }
    Refuse 'a known issue closed although the contract sets no condition' 'Issue K03 is not closed: the contract sets no condition' { param($b) @($b.issues | Where-Object { $_.id -ceq 'K03' })[0].status = 'closed' }
    # The owner's merges, which only the real history has: each speaks for its own child.
    $row = @($tracked.reviews | Where-Object { $_.child -ceq '03B' })[0]
    Check ((Test-KmcVerdictReview $row '03B' $contract $LabRoot $repo) -ceq '' -and (Test-KmcVerdictReview $row '03A' $contract $LabRoot $repo) -cmatch 'not the one the contract names' -and (Test-KmcVerdictReview $row '08B' $contract $LabRoot $repo) -cmatch 'a merge is no acceptance') 'the real merge of 03B accepts 03B, and neither 03A nor 08B'
    $small = [pscustomobject]@{ commit = $script:commit; dllLength = 16777215 }; $large = [pscustomobject]@{ commit = $script:commit; dllLength = 16777216 }
    Check ((Test-KmcVerdictClosure $null $contract.issues.K02 $small $lab $source) -ceq '' -and (Test-KmcVerdictClosure $null $contract.issues.K02 $large $lab $source) -cmatch '16777216 bytes' -and (Test-KmcVerdictClosure $null $contract.issues.K02 $null $lab $source) -cmatch 'no candidate') 'the size issue closes by the packaged DLL alone'
    Refuse 'an open blocking issue' 'Open blocking issue K01' { param($b) $b.issues[0].status = 'open' }

    # What a pass shows: the named assertion in that run, never the run's own PASS.
    Refuse 'a passed run whose reader did not assert the control' '^Q04\.miss \(negative control.*did not assert "case C04A-2 a miss' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown = @($j.cavalierIsolatedCold.shown | Where-Object { $_.name -cnotlike '*a miss attempts*' }) } }
    Refuse 'a passed run with a failed assertion inside' 'own reader refuses its evidence: The stand-in assertion failed' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown[0].held = $false } }
    Refuse 'a passed run without an executed step' 'own reader refuses its evidence: The stand-in plan holds no executed step' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.steps = @() } }
    Refuse 'a passed run that asserted nothing' 'own reader refuses its evidence: its reader asserted nothing' { param($b) Edit-Run $b $run 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown = @() } }
    Refuse 'a passed scenario without the observation' '^Q01\.switch \(Gendarme Paw.*did not assert "the order changed and changed back"' { param($b) Edit-Run $b (Get-RunName 'cavalier-public-create') 'runtime-game-result.json' { param($j) $j.cavalierIsolatedCold.shown = @($j.cavalierIsolatedCold.shown | Where-Object { $_.name -cne 'the order changed and changed back' }) } }
    Refuse 'a played step without the observation' '^Q01\.hire .*did not assert "the other one hired"' { param($b) $at = (Get-Case $b 'manual/M1').attempts[0]; Edit-Json (Join-Path $lab $at.record) { param($j) $j.observations = @($j.observations | Where-Object { $_.name -cne 'the other one hired' }) }; $at.recordSha256 = Get-KmcVerdictSha256 (Join-Path $lab $at.record) }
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
    # A refusal leaves nothing, whatever the file that is left is called. A launch of its own, refused by the ledger, with one trace under its ID.
    $hollow = 'synthetic-cavalier-removal-absent-02'
    function Add-Hollow($Book, [string]$Path) {
        Save-Before $budgetPath; $budget = Read-Own $budgetPath; $budget.entries = @($budget.entries) + @([pscustomobject]@{ entryId = 'synthetic-budget:hollow'; kind = 'native'; selection = 'cavalier-removal-absent/-/launch/' + $hollow; launch = $true; batchId = 'synthetic-budget:other'; batchKey = 'cavalier-removal-absent/-'; status = 'failed'; startedUtc = '2026-12-19T10:20:00Z'; endedUtc = '2026-12-19T10:20:20Z' }); Write-Json $budgetPath $budget
        if ($Path) { $file = Join-Path $lab $Path; Save-Before $file; Write-Json $file ([ordered]@{ synthetic = $note; runId = $hollow }) }
        $case = Get-Case $Book 'cavalier-removal-absent'; $case.attempts = @([pscustomobject]@{ runId = $hollow; entry = 'synthetic-budget:hollow'; result = 'FAIL'; refused = $true; cause = 'called a refusal' }) + @($case.attempts)
    }
    $book = Get-Book; Add-Hollow $book ''; $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($verdict.label -ceq $complete.label) 'a refusal that left nothing at all stands beside a later pass'
    foreach ($leaf in @('observer-request.json','base-game-isolation-admission.json','base-game-isolation-result.json','profile-cache-changes.json','a-file-nobody-knows.txt')) { Refuse ('a refusal with ' + $leaf + ' left behind') 'it left evidence, so it was not refused before its transaction' { param($b) Add-Hollow $b ('runtime-evidence\' + $hollow + '\' + $leaf) } }
    foreach ($place in @('run-transactions','transactions','save-transactions')) { Refuse ('a refusal with a receipt in ' + $place) 'it opened a transaction, so it was not refused before one' { param($b) Add-Hollow $b ('runtime-state\' + $place + '\' + $hollow + '.json') } }
    foreach ($place in @('runtime-staging\','runtime-staging\persistence-','runtime-backups\','runtime-backups\profile-')) { Refuse ('a refusal with a folder ' + $place + '<run>') 'it left evidence, so it was not refused before its transaction' { param($b) Add-Hollow $b ($place + $hollow + '\x.json') } }
    # An occupied run ID: the older run owns every file, or the refusal does not hold.
    function Add-Occupied($Book, [scriptblock]$Change) { $again = Add-Earlier $Book $one 'synthetic-plan-mighty-l11-00'; $case = Get-Case $Book $one; $case.attempts = @($again) + @($case.attempts); & $Change | Out-Null }
    $book = Get-Book; Add-Occupied $book { }; $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($verdict.label -ceq $complete.label) 'a refusal under the ID of an older run stands where every file is that run''s'
    $extra = 'runtime-evidence\synthetic-plan-mighty-l11-00\base-game-isolation-admission.json'; $past = [DateTime]::SpecifyKind([DateTime]'2026-12-18T12:00:10', 'Utc')
    foreach ($row in @(@('written in the refused launch', @{ runId = 'synthetic-plan-mighty-l11-00' }, $past.AddHours(22).AddMinutes(10)), @('of another transaction', @{ runId = 'synthetic-plan-mighty-l11-00'; transactionToken = $c64 }, $past), @('of another run', @{ runId = 'synthetic-stranger-01' }, $past))) {
        Refuse ('an occupied run ID with a file ' + $row[0]) 'it left evidence, so it was not refused before its transaction: base-game-isolation-admission' { param($b) Add-Occupied $b { $file = Join-Path $lab $extra; Save-Before $file; Write-Json $file $row[1]; [IO.File]::SetLastWriteTimeUtc($file, $row[2]) } }
    }

    # An older package with the candidate's own DLL is history: listed or not, without credit, and settled.
    $same = 'synthetic-older-01'
    foreach ($listed in @($true, $false)) { $book = Get-Book; $old = Add-Older $book 'plan/lion-call' $same; if ($listed) { $book.earlier = @(New-History $old 'plan/lion-call' $script:dll) }; $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
        Check ($verdict.label -ceq $complete.label) ('a settled run of an older package with the same DLL is history, ' + $(if ($listed) { 'listed' } else { 'and needs no listing' })) }
    Refuse 'the same run in place of the candidate''s own' 'it started before the package was built' { param($b) $old = Add-Older $b 'plan/lion-call' $same; (Get-Case $b 'plan/lion-call').attempts = @($old) }
    Refuse 'the same run without its settlement' ('Restoration of ' + $same + ' is pending') { param($b) $null = Add-Older $b 'plan/lion-call' $same; [IO.File]::Delete((Get-RunPath $same 'cavalier-profile-settled.json')) }
    Refuse 'the same run with the candidate''s package' ('Run ' + $same + ' is not listed') { param($b) $null = Add-Older $b 'plan/lion-call' $same; Edit-Json (Get-ReceiptPath $same 'transactions') { param($j) $j.packageSha256 = $script:packageHash } }
    Refuse 'the same run without a launch of its own' ('Run ' + $same + ' is not listed') { param($b) $null = Add-Older $b 'plan/lion-call' $same; Edit-Budget { param($j) $j.entries = @($j.entries | Where-Object { -not $_.selection.EndsWith($same) }) } }
    # Run IDs that begin like a folder's prefix, each with its four folders.
    foreach ($id in @('profile-synthetic-paladin-01','persistence-synthetic-paladin-01')) {
        $book = Get-Book; $old = Add-Older $book 'cavalier-isolated-paladin' $id; foreach ($place in @('runtime-backups','runtime-staging')) { $folder = Join-Path $lab ($place + '\' + $id); [void][IO.Directory]::CreateDirectory($folder) }
        $verdict = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; $found = @(Get-KmcVerdictInventory $lab | Where-Object { $_.run -clike '*synthetic-paladin-01' } | ForEach-Object { $_.run } | Sort-Object -Unique); Undo-All
        Check ($verdict.label -ceq $complete.label -and $found.Count -eq 1 -and $found[0] -ceq $id) ('the four folders of ' + $id + ' are all its own')
    }

    # ---- 5. Mixed results: each state by its own evidence, HOLD, and the gap with its next step.
    $book = Get-Book; $book.recommendation = 'HOLD'
    $failed = Add-Run $book 'plan/supreme-l20' 'synthetic-plan-supreme-l20-02' 'FAIL' '2026-12-19T16:00:00Z' @(); $case = Get-Case $book 'plan/supreme-l20'; $case.attempts = @($case.attempts) + @($failed); $case.status = 'FAIL'; $case.next = 'Correct it, then run the next declared run ID.'
    Set-Unrun $book 'cavalier-strike-low'; $case = Get-Case $book 'cavalier-strike-low'; $case.status = 'BLOCKED'; $case.blocked = [pscustomobject]@{ cause = 'technical'; reason = 'Its run IDs are not declared.' }; $case.next = 'Declare them.'
    Set-Unrun $book 'plan/marks-l12'; (Get-Case $book 'plan/marks-l12').next = 'Run it on the candidate.'
    # Honest failures before a pass, none of which takes it away: refused before its transaction, failed by the last reader, recovered.
    Edit-Budget { param($j) $j.entries = @($j.entries) + @([pscustomobject]@{ entryId = 'synthetic-budget:refused'; kind = 'native'; selection = 'cavalier-plan/mighty-l11/launch/' + $run; launch = $true; batchId = 'synthetic-budget:other'; batchKey = 'cavalier-plan/mighty-l11'; status = 'failed'; startedUtc = '2026-12-19T10:20:00Z'; endedUtc = '2026-12-19T10:20:20Z' }) }
    $late = Add-Run $book $one 'synthetic-plan-mighty-l11-02' 'PASS' '2026-12-19T10:30:00Z' @(); Edit-Budget { param($j) (Get-Entry $j 'synthetic-plan-mighty-l11-02').status = 'failed' }; $late.result = 'FAIL'; $late.cause = 'its last reader refused it'
    $blocked = Add-Run $book 'plan/sword-l20' 'synthetic-plan-sword-l20-02' 'FAIL' '2026-12-19T10:40:00Z' @(); Add-Recovery $blocked.runId '2026-12-19T10:44:00Z'
    $blocked.files = (Get-KmcVerdictAttempt $lab $blocked.runId).files
    # Stopped after staging and before any game, and a removal whose game ended before its observer wrote anything.
    foreach ($row in @(@('plan/lion-call','2026-12-19T10:46:00Z'),@('plan/lion-shield','2026-12-19T10:48:00Z'),@('cavalier-removal-absent','2026-12-19T10:50:00Z'))) {
        $name = (Get-RunName $row[0]) -replace '01$', '02'; $case = Get-Case $book $row[0]; $attempt = $(if ($row[0] -ceq 'cavalier-removal-absent') { Add-Run $book $row[0] $name 'FAIL' $row[1] @() } elseif ($row[0] -ceq 'plan/lion-shield') { Add-Unattributed $book $row[0] $name $row[1] } else { Add-Unstarted $book $row[0] $name $row[1] }); $case.attempts = @($attempt) + @($case.attempts)
    }
    # And one more: a run ID of an older build, used again by a launch that was refused because its folder was there. The old run stays history, the
    # refusal is an attempt of its own, and the retry has a fresh ID.
    $reused = Add-Earlier $book $one 'synthetic-plan-mighty-l11-00'
    $case = Get-Case $book $one; $case.attempts = @($reused, [pscustomobject]@{ runId = $run; entry = 'synthetic-budget:refused'; result = 'FAIL'; refused = $true; cause = 'the Steam check refused it' }, $late) + @($case.attempts); $case = Get-Case $book 'plan/sword-l20'; $case.attempts = @($blocked) + @($case.attempts)
    $mixed = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full
    $states = @{}; foreach ($row in $mixed.rows) { $states[$row.row] = $row.status }
    foreach ($line in @($mixed.refusals) + @($mixed.gaps | Where-Object { $_ -clike 'Restoration*' })) { Write-Output ('    mixed set: ' + $line) }
    Check ($mixed.refusals.Count -eq 0 -and $mixed.label -ceq 'VALIDATOR TEST ONLY: HOLD') 'mixed results make a valid ledger and HOLD'
    Check ($mixed.cases[$one] -ceq 'PASS' -and $mixed.cases['plan/sword-l20'] -ceq 'PASS' -and -not (Find-Text $mixed.gaps '^Restoration')) 'a refused launch, a refusal under an older run''s ID, a late reader''s failure and a recovered failure each have their record, and a later pass stands'
    Check (-not (Test-Path -LiteralPath (Get-RunPath 'synthetic-plan-lion-call-02' 'orchestration.json')) -and $mixed.cases['plan/lion-call'] -ceq 'PASS') 'so does a launch that staged its package and started no game'
    Check ((Test-Path -LiteralPath (Get-RunPath 'synthetic-plan-lion-shield-02' 'cavalier-display-start.json')) -and $mixed.cases['plan/lion-shield'] -ceq 'PASS') 'so does a start that Steam refused, with its display receipt written and no process found'
    Check (-not (Test-Path -LiteralPath (Get-RunPath 'synthetic-cavalier-removal-absent-02' 'observer-result.json')) -and $mixed.cases['cavalier-removal-absent'] -ceq 'PASS') 'so does a removal whose game ended before its observer wrote anything'
    Check ($mixed.cases['plan/supreme-l20'] -ceq 'FAIL' -and $mixed.cases['cavalier-strike-low'] -ceq 'BLOCKED' -and $mixed.cases['plan/marks-l12'] -ceq 'NOT RUN') 'PASS, FAIL, BLOCKED and NOT RUN stay apart per case; the last attempt decides'
    Check ($states['Q01'] -ceq 'PASS' -and $states['Q05'] -ceq 'FAIL' -and $states['Q04'] -ceq 'BLOCKED' -and $states['Q03'] -ceq 'NOT RUN') 'and per Q row'
    Check (Find-Text $mixed.gaps '^Q04\.two \(negative control, base, real time, at level 2 the charge has nothing of the Cavalier''s\): BLOCKED\. Its run IDs are not declared\. Next: Declare them\.$') 'a gap names the point, its mode, its state, the cause and the next step'
    Check (Find-Text $mixed.gaps '^C12\.base\.Sword \(base Sword, played once\): FAIL') 'a pass beside it does not hide a failure'
    foreach ($attempt in (Get-Case $book 'plan/supreme-l20').attempts) { $attempt.cause = $null }
    $quiet = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check (Find-Text $quiet.refusals 'a failed attempt needs its cause') 'a listed failure without its cause is refused'
    # A launch that failed under its lock before any transaction is an honest failure that nothing settles: a valid ledger, and HOLD.
    $book = Get-Book; $book.recommendation = 'HOLD'; $late = Add-Unstarted $book $one 'synthetic-plan-mighty-l11-02' '2026-12-19T10:30:00Z' -Before; $case = Get-Case $book $one; $case.attempts = @($late) + @($case.attempts)
    $open = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($open.refusals.Count -eq 0 -and $open.label -ceq 'VALIDATOR TEST ONLY: HOLD' -and $open.cases[$one] -ceq 'PASS' -and @($open.gaps).Count -eq 1 -and (Find-Text $open.gaps '^Restoration of synthetic-plan-mighty-l11-02: its restoration receipts are missing')) 'a launch that failed before its transactions is listed as a failure, and it alone keeps the verdict at HOLD'
    # A failure as -DescribeRun prints it, without its cause or with a note that one is to come, and a text of that kind anywhere else.
    foreach ($row in @(@($null,'a failed attempt needs its cause'),@('TO BE FILLED IN','still holds a text that is to be written'),@('TBD','still holds a text that is to be written'))) {
        Refuse ('a failure beside a later pass with the cause "' + $row[0] + '"') $row[1] { param($b) $late = Add-Run $b $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T10:30:00Z' @(); $printed = & (Join-Path $PSScriptRoot 'Test-CavalierVerdict.ps1') -DescribeRun $late.runId -LabRoot $lab | Out-String | ConvertFrom-Json; if ($null -ne $row[0]) { $printed.cause = $row[0] }; $case = Get-Case $b $one; $case.attempts = @($printed) + @($case.attempts) }
    }
    Refuse 'a next step still to be written' 'still holds a text that is to be written' { param($b) $b.issues[0].text = 'TODO: describe it' }
    # A finished explanation may use such a word. The game has placeholder groups and the plans had TODO lists.
    $book = Get-Book; $late = Add-Run $book $one 'synthetic-plan-mighty-l11-02' 'FAIL' '2026-12-19T10:30:00Z' @(); $late.cause = 'the actor retained its native placeholder group after returning to play, and nobody had to fill in a save slot'; $case = Get-Case $book $one; $case.attempts = @($late) + @($case.attempts)
    $told = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($told.label -ceq $complete.label) 'a finished explanation with the word placeholder in it is a cause like any other'
    foreach ($unwritten in @('TO BE FILLED IN','to fill in','- TBD','TODO: ask','placeholder','???','the cause is TBD')) { Check (Test-KmcVerdictUnwritten $unwritten) ('"' + $unwritten + '" is still to be written') }
    # A run ID as the launcher takes it, also a short or an odd one.
    $auto = '20261219T1459590000000Z-cavalier-isolated-paladin'
    $addAuto = {
        param($b)
        $attempt = Add-Run $b 'cavalier-isolated-paladin' $auto 'PASS' '2026-12-19T15:00:00Z' $wanted['cavalier-isolated-paladin']
        $case = Get-Case $b 'cavalier-isolated-paladin'; $case.attempts = @($case.attempts) + @($attempt)
        Edit-Budget { param($j) $j.entries[-1].selection = 'cavalier-isolated-paladin/-/launch/auto' }
    }
    $book = Get-Book; & $addAuto $book
    $brief = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check ($brief.label -ceq $complete.label) 'a timestamped Paladin launch binds to its automatic admission'
    Refuse 'automatic name generated after the run' 'unresolved automatic run' {
        param($b) $auto = '20261219T1500210000000Z-cavalier-isolated-paladin'
        & $addAuto $b
    }
    Refuse 'two timestamped results in an automatic launch interval' 'unresolved automatic run' {
        param($b) & $addAuto $b
        $extra = Add-Run $b 'cavalier-isolated-paladin' '20261219T1459591000000Z-cavalier-isolated-paladin' 'PASS' '2026-12-19T15:00:00Z' $wanted['cavalier-isolated-paladin']
    }
    foreach ($id in @('p1','_p1','-p.1')) {
        $book = Get-Book; $short = Add-Run $book 'cavalier-isolated-paladin' $id 'PASS' '2026-12-19T15:00:00Z' $wanted['cavalier-isolated-paladin']; $case = Get-Case $book 'cavalier-isolated-paladin'; $case.attempts = @($case.attempts) + @($short)
        $brief = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
        Check ($brief.label -ceq $complete.label) ('a Paladin run called ' + $id + ' counts like any other')
    }
    Refuse 'another run''s evidence under such an ID' 'runtime-request.json belongs to another run' { param($b) $short = Add-Run $b 'cavalier-isolated-paladin' '_p1' 'PASS' '2026-12-19T15:00:00Z' $wanted['cavalier-isolated-paladin']; Edit-Json (Get-RunPath '_p1' 'runtime-request.json') { param($j) $j.runId = 'p2' }; $short.files = (Get-KmcVerdictAttempt $lab '_p1').files; $case = Get-Case $b 'cavalier-isolated-paladin'; $case.attempts = @($case.attempts) + @($short) }
    foreach ($name in @('.','..','p.','a/b','')) { Check ($name -cnotmatch $KmcVerdictRunId) ('"' + $name + '" is no run ID that can name a folder') }
    # An equivalent setup is as good: the older campaign by the owner's own save instead of the lab's.
    $book = Get-Book; $book.recommendation = 'HOLD'; Set-Unrun $book 'cavalier-public-pre'; $other = Get-KmcVerdict $book $lab $source -ValidatorTest -ContractPath $full; Undo-All
    Check (@($other.points | Where-Object { $_.id -ceq 'Q11.older' })[0].status -ceq 'PASS') 'a point is shown by any one of its ways'
    $again = Get-KmcVerdict (Get-Book) $lab $source -ValidatorTest -ContractPath $full
    Check ($again.label -ceq $complete.label) 'every corruption was undone: the complete set passes again'

} finally { Clear-KmcVerdictSources; if (Test-Path -LiteralPath $temp) { Get-ChildItem -LiteralPath $temp -Recurse -Force -File | ForEach-Object { $_.IsReadOnly = $false }; Remove-Item -LiteralPath $temp -Recurse -Force } }
Write-Output ('  CAVALIER VERDICT PASS=' + $script:pass + ' FAIL=' + $script:fail + '; rules, synthetic records and replayed older evidence only, no native qualification')
if ($script:fail -ne 0) { exit 1 }
