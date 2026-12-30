# The ledger of evidence for barding (docs/missions/barding/EVIDENCE.json): what carries each acceptance criterion of Sprints 01 to 06, and the decision that rests on it; and the same,
# apart from it, for the drawn armor of Sprints 07 and 08, which can never hold up the rest. The reader
# refuses a criterion that is missing or named twice, a claim without a run or a test, a run that did not pass, a run of a commit this tree does not contain, and a run whose product
# has changed since without saying so. An older run may still carry a criterion if the ledger says what changed since and why the run does not depend on it (still). READY needs every
# mandatory criterion carried, no older run without that word, and the whole-game runs made of this very product; a missing run can only end in HOLD.
# What must be there is written here and not in the ledger that is judged: which criteria may do without the game, which one may not apply, and which plans the whole rests on. For READY every
# run that carries something is named by what it left behind: the SHA-256 of its result and of the mod's own file it played, for a plan that saves also of the run that loaded the save.
$KmcBardingCriteria = @(foreach ($s in @('01A',4), @('02A',4), @('02B',4), @('03A',4), @('03B',4), @('04A',4), @('04B',4), @('04C',4), @('05A',4), @('05B',4), @('06A',4)) { foreach ($n in 1..$s[1]) { "BD$($s[0])$n" } })
$KmcBardingDrawnCriteria = @(foreach ($s in '07A','07B','08A','08B','08C','08D') { foreach ($n in 1..4) { "BD$s$n" } })
# The runs that play the whole with the finished build; no word can stand in for them.
$KmcBardingWhole = 'barding-life','barding-wearers','barding-cost','barding-trips','bearboar-bear-saveplay'
$KmcBardingOffline = 'BD01A1','BD02A2','BD02B4','BD04B4'; $KmcBardingElsewhere = @('BD04B2')
$KmcBardingNeeds = @{ BD06A1 = 'barding-life','bearboar-bear-saveplay','barding-sites','bearboar-bear-savegifts'; BD06A2 = @('barding-wearers'); BD06A3 = 'barding-cost','barding-trips' }
# $Observer says 'same' if the test host and the plan of a run are what they were at its commit, and its readers what they were when they last accepted it (reread, or the run itself).
# $Commit says of a commit: '' unknown to this tree, 'same' if the product is what it was, 'changed' if not. $File says whether a file is there.
function Read-KmcBardingLedger($Ledger, [scriptblock]$Commit, [scriptblock]$File, [scriptblock]$Observer) {
    if ((@($Ledger.criteria | ForEach-Object { [string]$_.id }) -join ',') -cne ($KmcBardingCriteria -join ',') -or (@($Ledger.drawn.criteria | ForEach-Object { [string]$_.id }) -join ',') -cne ($KmcBardingDrawnCriteria -join ',')) { throw 'The ledger does not name every criterion once, in order.' }
    $runs = @{}; foreach ($run in @($Ledger.runs)) {
        $n = [string]$run.name; if (-not $n -or $runs.ContainsKey($n)) { throw "The run '$n' is named twice, or not at all." }; $runs[$n] = $run
        if ([string]$run.commit -cnotmatch '^[0-9a-f]{40}$' -or [string]$run.machine -cnotin 'DATA','OLD LAPTOP' -or [string]$run.result -cnotin 'pass','fail','not judged' -or $run.restored -isnot [bool]) { throw "The run $n does not say its commit, machine, result and restoration." }
        $is = & $Commit ([string]$run.commit); if (-not $is) { throw "The run $n is of a commit this tree does not contain." }
        if (($is -ceq 'changed') -ne ($run.stale -eq $true)) { throw "The product has $(if ($is -ceq 'changed') { 'changed' } else { 'not changed' }) since the run $n, and the ledger says otherwise." }
        $still = [string](Get-KmcPlanField $run 'still'); if ($still -and ($run.stale -ne $true -or $still.Length -lt 40)) { throw "The run $n says why it still counts and is not an older run, or gives no reason." }
    }
    $open = @(); $none = @(); foreach ($row in @($Ledger.criteria) + @($Ledger.drawn.criteria)) {
        $id = [string]$row.id; $state = [string]$row.state; if ($state -cnotin 'carried','partly','not run','does not apply') { throw "$id has the state '$state'." }
        foreach ($test in @($row.tests | Where-Object { $_ })) { if ([string]$test -cnotmatch '^Test-[A-Za-z]+\.ps1$' -or -not (& $File "scripts/$test")) { throw "${id}: there is no $test." } }
        $good = 0; foreach ($n in @($row.runs | Where-Object { $_ })) { if (-not $runs.ContainsKey([string]$n)) { throw "${id}: the run $n is not in the ledger." }; if ($runs[[string]$n].result -ceq 'pass' -and $runs[[string]$n].restored) { $good++ } elseif ($state -ceq 'carried') { throw "$id rests on the run $n, which did not pass or was not restored." } }
        if ($state -ceq 'does not apply' -and $KmcBardingElsewhere -cnotcontains $id) { throw "$id applies to every barding." }
        if ($row.native -isnot [bool] -or ($state -ceq 'carried' -and -not $row.native -and $KmcBardingOffline -cnotcontains $id)) { throw "$id cannot do without the game." }
        if ($state -ceq 'carried' -and $KmcBardingNeeds.ContainsKey($id)) { foreach ($plan in $KmcBardingNeeds[$id]) { if (-not @($row.runs | Where-Object { $_ -and [string](Get-KmcPlanField $runs[[string]$_] 'plan') -ceq $plan }).Count) { throw "$id does not name a run of $plan." } } }
        if ($state -ceq 'carried' -and [string]$Ledger.decision -ceq 'READY') { foreach ($n in @($row.runs | Where-Object { $_ })) { $run = $runs[[string]$n]
            foreach ($field in @('evidence','dll') + @(if ([string](Get-KmcPlanField $run 'plan') -clike 'bearboar-*-save*') { 'load' })) { if ([string](Get-KmcPlanField $run $field) -cnotmatch '^[0-9a-f]{64}$') { throw "$id rests on the run $n, which does not say its $field." } } } }
        if ($state -ceq 'carried' -and $row.native -eq $true -and -not $good) { throw "$id asks for the game and names no run of it that passed." }
        if ($state -ceq 'carried' -and -not $good -and -not @($row.tests | Where-Object { $_ }).Count) { throw "$id is said to be carried by nothing." }
        if ($state -cne 'carried' -and -not [string]$row.gap) { throw "$id is not carried and does not say what is missing." }
        if ($state -cin 'partly','not run' -or @($row.runs | Where-Object { $_ -and $runs[[string]$_].stale -eq $true -and -not (Get-KmcPlanField $runs[[string]$_] 'still') }).Count) { if ($id -cin $KmcBardingCriteria) { $open += $id } else { $none += $id } }
    }
    if ([string]$Ledger.decision -cnotin 'READY','HOLD' -or [string]$Ledger.drawn.decision -cnotin 'READY','HOLD') { throw 'The ledger comes to no decision.' }
    foreach ($whole in $KmcBardingWhole) { if ([string]$Ledger.decision -ceq 'READY' -and -not @($runs.Values | Where-Object { [string](Get-KmcPlanField $_ 'plan') -ceq $whole -and $_.result -ceq 'pass' -and $_.restored -and $_.stale -ne $true -and (& $Observer ([string]$_.commit) $whole ([string](Get-KmcPlanField $_ 'reread'))) -ceq 'same' }).Count) { throw "READY without a passed run of $whole with this very product." } }
    if ([string]$Ledger.decision -ceq 'READY' -and $open.Count) { throw "READY with open criteria: $($open -join ', ')." }
    if ([string]$Ledger.drawn.decision -ceq 'READY' -and $none.Count) { throw "The drawn armor READY with open criteria: $($none -join ', ')." }
    return [pscustomobject]@{ open = $open; drawn = $none }
}
function Assert-KmcBardingLedger([string]$Repo) {
    $ledger = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText((Join-Path $Repo 'docs/missions/barding/EVIDENCE.json'))); $seen = @{}
    $commit = { param($id) if (-not $seen.ContainsKey($id)) {
            & git -C $Repo merge-base --is-ancestor $id HEAD 2>$null; if ($LASTEXITCODE -ne 0) { $seen[$id] = '' }
            # Diagnostics is the test host inside the mod: it decides nothing in a player's game.
            else { & git -C $Repo diff --quiet $id -- src ':(exclude)src/KingmakerMountedCombat/Diagnostics' 2>$null; $seen[$id] = $(if ($LASTEXITCODE -eq 0) { 'same' } else { 'changed' }) } }; return $seen[$id] }.GetNewClosure()
    $observer = { param($id, $plan, $reread) if (-not $reread) { $reread = $id }; & git -C $Repo merge-base --is-ancestor $reread HEAD 2>$null; if ($LASTEXITCODE -ne 0) { return 'changed' }
        & git -C $Repo diff --quiet $id -- src/KingmakerMountedCombat/Diagnostics "scripts/runtime/cavalier-plans/$plan.json" 2>$null; if ($LASTEXITCODE -ne 0) { return 'changed' }
        & git -C $Repo diff --quiet $reread -- "scripts/runtime/cavalier-plans/$plan.assert.ps1" 'scripts/runtime/*.ps1' ':(exclude)scripts/runtime/BardingLedger.ps1' ':(exclude)scripts/runtime/BardingModel.ps1' 2>$null; return $(if ($LASTEXITCODE -eq 0) { 'same' } else { 'changed' }) }.GetNewClosure()
    $left = Read-KmcBardingLedger $ledger $commit { param($path) Test-Path -LiteralPath (Join-Path $Repo $path) } $observer
    Write-Output "    equipment $($ledger.decision); open: $(if (@($left.open).Count) { @($left.open) -join ', ' } else { 'nothing' })"; Write-Output "    drawn armor $($ledger.drawn.decision); open: $(if (@($left.drawn).Count) { @($left.drawn) -join ', ' } else { 'nothing' })"
}
# The reader itself on a small sound ledger and on ones with a planted fault.
function Test-KmcBardingLedgerFaults {
    $a = 'a' * 40; $b = 'b' * 40; $h = '1' * 64; $whole = @($KmcBardingWhole) + 'barding-sites','bearboar-bear-savegifts'
    $sound = @{ decision = 'READY'; runs = @(@{ name = 'one'; plan = 'barding-shop'; commit = $a; machine = 'DATA'; result = 'pass'; restored = $true; stale = $false; evidence = $h; dll = $h }) + @($whole | ForEach-Object { @{ name = "$_-01"; plan = $_; commit = $a; machine = 'DATA'; result = 'pass'; restored = $true; stale = $false; evidence = $h; dll = $h; load = $h } }); criteria = @($KmcBardingCriteria | ForEach-Object { @{ id = $_; state = 'carried'; native = $true; runs = @(@('one') + @($KmcBardingNeeds[$_] | Where-Object { $_ } | ForEach-Object { "$_-01" })); tests = @('Test-One.ps1'); gap = '' } }); drawn = @{ decision = 'READY'; criteria = @($KmcBardingDrawnCriteria | ForEach-Object { @{ id = $_; state = 'carried'; native = $true; runs = @('one'); tests = @('Test-One.ps1'); gap = '' } }) } }
    $commit = { param($id) switch ($id) { $a { 'same' } $b { 'changed' } default { '' } } }.GetNewClosure(); $file = { param($path) $path -cin 'scripts/Test-One.ps1','scripts/../README.md' }; $seen = @{ is = 'same' }; $observer = { $seen.is }.GetNewClosure()
    foreach ($case in @(
        @('a sound ledger', '', { }), @('a criterion left out', 'every criterion', { $l.criteria = @($l.criteria | Select-Object -Skip 1) }), @('a criterion twice', 'every criterion', { $l.criteria = @($l.criteria) + $l.criteria[0] }),
        @('a run that failed', 'did not pass', { $l.runs[0].result = 'fail' }), @('a run that restored nothing', 'not restored', { $l.runs[0].restored = $false }), @('a run nobody judged', 'did not pass', { $l.runs[0].result = 'not judged' }),
        @('a run of a strange commit', 'does not contain', { $l.runs[0].commit = 'c' * 40 }), @('an old run that passes for a new one', 'has changed', { $l.runs[0].commit = 'b' * 40 }), @('a new run called old', 'has not changed', { $l.runs[0].stale = $true }),
        @('READY on an old run that says why it still counts', '', { $l.runs[0].commit = 'b' * 40; $l.runs[0].stale = $true; Add-Member -InputObject $l.runs[0] still ('nothing but the drawing changed since, ' * 2) }), @('an old run that says nothing much', 'gives no reason', { $l.runs[0].commit = 'b' * 40; $l.runs[0].stale = $true; Add-Member -InputObject $l.runs[0] still 'fine' }),
        @('READY without the whole played', 'without a passed run of barding-life', { $l.runs = @($l.runs | Where-Object { $_.plan -cne 'barding-life' }); $l.criteria[40].state = 'partly'; $l.criteria[40].runs = @(); $l.criteria[40].gap = 'x' }), @('READY with the whole played before', 'without a passed run of barding-wearers', { $r = @($l.runs | Where-Object { $_.plan -ceq 'barding-wearers' })[0]; $r.commit = 'b' * 40; $r.stale = $true; Add-Member -InputObject $r still ('nothing but the drawing changed since, ' * 2) }),
        @('READY on an old run', 'READY with open', { $l.runs[0].commit = 'b' * 40; $l.runs[0].stale = $true }), @('a claim without a run', 'names no run', { $l.criteria[3].runs = @() }), @('a claim with nothing at all', 'carried by nothing', { $l.criteria[0].runs = @(); $l.criteria[0].tests = @(); $l.criteria[0].native = $false }),
        @('a claim of the game that calls itself offline', 'cannot do without the game', { $l.criteria[3].native = $false }), @('a document for a test', 'there is no', { $l.criteria[3].tests = @('../README.md') }), @('a criterion that is waved away', 'applies to every barding', { $l.criteria[3].state = 'does not apply'; $l.criteria[3].gap = 'not for us' }),
        @('the whole rests on one run', 'does not name a run of barding-life', { $l.criteria[40].runs = @('one') }), @('a run that left nothing behind', 'does not say its evidence', { $l.runs[0].PSObject.Properties.Remove('evidence') }), @('a run of an unknown build', 'does not say its dll', { $l.runs[0].dll = 'mine' }),
        @('a save that nobody loaded', 'does not say its load', { @($l.runs | Where-Object { $_.plan -ceq 'bearboar-bear-saveplay' })[0].PSObject.Properties.Remove('load') }), @('READY by a test host that has changed', 'without a passed run of barding-life', { $seen.is = 'changed' }),
        @('a test that is not there', 'there is no', { $l.criteria[5].tests = @('Test-Other.ps1') }), @('a run that is not in the ledger', 'is not in the ledger', { $l.criteria[5].runs = @('two') }), @('a gap that nobody names', 'what is missing', { $l.criteria[7].state = 'not run' }),
        @('a look left out', 'every criterion', { $l.drawn.criteria = @($l.drawn.criteria | Select-Object -Skip 1) }), @('drawn READY with a missing look', 'The drawn armor READY', { $l.drawn.criteria[2].state = 'partly'; $l.drawn.criteria[2].gap = 'x' }),
        @('a missing look, and the rest READY', '', { $l.drawn.criteria[2].state = 'not run'; $l.drawn.criteria[2].gap = 'x'; $l.drawn.decision = 'HOLD' }), @('drawn READY on an old run', 'The drawn armor READY', { $l.runs += (ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $l.runs[0])); $l.runs[-1].name = 'old'; $l.runs[-1].commit = 'b' * 40; $l.runs[-1].stale = $true; $l.drawn.criteria[2].runs = @('old') }),
        @('READY with a missing run', 'READY with open', { $l.criteria[7].state = 'not run'; $l.criteria[7].gap = 'x' }), @('a machine nobody knows', 'its commit, machine', { $l.runs[0].machine = 'my PC' }), @('no decision', 'no decision', { $l.decision = 'MAYBE' }))) {
        $l = ConvertFrom-Json -InputObject (ConvertTo-Json -Depth 8 -InputObject $sound); $seen.is = 'same'; & $case[2]; $said = $null; try { [void](Read-KmcBardingLedger $l $commit $file $observer) } catch { $said = $_.Exception.Message }
        if (($null -eq $said) -ne (-not $case[1]) -or ($case[1] -and $said -cnotlike "*$($case[1])*")) { throw "FAIL the ledger, $($case[0]): $(if ($null -eq $said) { 'accepted' } else { $said })" }; Pass "the ledger: $($case[0])"
    }
}
