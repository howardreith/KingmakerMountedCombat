# Companion recovery over a restart (loaded by BearBoarCold.ps1, whose guarded write, custody and load it uses).
#  recovery-<animal>-deadsave: the companion lies finally dead in the save. recovery-<animal>-wellsave: a rest brought it back first.
#  cav08-recovery-cold-<animal>-<dead|well>save-0N[b-d]: a fresh process loads that Manual, takes the party to the field and rests, rides, lets the
#  companion die there, rests and rides again (RuntimeAutomationHost.CompanionRecovery.cs, RecoveryColdSteps).
# The save may be older than the build that loads it: a player's save with a dead Horse was written before the repair. Every other route here still
# needs one build on both sides.
. (Join-Path $PSScriptRoot 'Assert-CompanionRecovery.ps1')
$script:KmcRecoveryProfile = 'recovery'
$script:KmcRecoveryUnits = @{ horse = '4016c7db400ab721ff125aef9e65e202'; ridingdog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431' }
function Get-KmcRecoveryUnit([string]$RunId) { return $script:KmcRecoveryUnits[$(if ($RunId -clike '*-ridingdog-*') { 'ridingdog' } else { 'horse' })] }

# The save step: the named animal, on foot, lying finally dead or up again after a rest of the same plan.
function Assert-KmcRecoverySaved($Request, $Result, $Run) {
    $id = [string]$Request.runId; $life = Get-RecoveryLife $Result.lives 'riderMount' 'The save'
    if ([string]$life.blueprint -cne (Get-KmcRecoveryUnit $id) -or [string]$life.id -cne [string]$Run.units.riderMount.id -or [string]$Result.atSave.mount.blueprint -cne [string]$life.blueprint) { throw 'The saved companion is not the animal this run is named for.' }
    if ($Result.atSave.mounted -ne $false) { throw 'Somebody rode while the recovery save was written.' }
    if ($id -clike '*-deadsave-*') { Assert-RecoveryLying $life 'The saved companion' }
    else {
        Assert-RecoveryAlive $Run $life 'riderMount' 'The saved companion'
        $camps = @($Run.steps | Where-Object { [string]$_.do -ceq 'camp' } | ForEach-Object { [string]$_.id }); $log = Get-RecoveryLog $Run
        if (@(Select-RecoveryRows $log 'resurrected' 'riderMount' | Where-Object { $camps -ccontains [string]$_.step -and (Get-KmcPlanField $_ 'recovery') }).Count -ne 1) { throw 'No rest of the plan brought the saved companion back.' }
    }
}
# The writer as it stands on disk, whichever build it was: the whole reader of a plan run, its identities, foundation, dice, orders, ending and own cases
# included. Only one thing may be older than this checkout: the list of all plans, which grows. The plan itself is the one reviewed now.
function Assert-KmcRecoveryWriter($Request, $Game) { Assert-KmcCavalierPlanEvidence $Request $Game.cavalierIsolatedCold -Game $Game -EarlierManifest }
# The one ledger of the lab that holds the writer's launch: this batch's, or the earlier one it was made in. Every ledger is asked, so a second one is seen
# whichever is current; one that cannot be read, or is not what its name says, settles nothing.
function Get-KmcRecoveryLedger([string]$LabRoot, [string]$ProducerRunId) {
    $folder = Join-Path $LabRoot 'runtime-state/workflow-budgets'; $found = @()
    foreach ($file in @(Get-ChildItem -LiteralPath $folder -Filter '*.json' -File -ErrorAction Stop)) {
        try { $text = [IO.File]::ReadAllText($file.FullName) } catch { throw "The ledger $($file.Name) cannot be read: the launch of the recovery save's writer is not settled." }
        if (-not $text.Contains($ProducerRunId)) { continue }
        try { $record = ConvertFrom-Json -InputObject $text } catch { throw "The ledger $($file.Name) names the writer of the recovery save and cannot be read." }
        $entries = @(@(Get-KmcPlanField $record 'entries') | Where-Object { $null -ne $_ -and [string](Get-KmcPlanField $_ 'selection') -clike "cavalier-plan/*/launch/$ProducerRunId" })
        if ($entries.Count -eq 0) { continue }
        if ((Get-KmcPlanField $record 'schemaVersion') -ne 1 -or [string](Get-KmcPlanField $record 'budgetId') -cne $file.BaseName) { throw "The ledger $($file.Name) is not the budget it is named for." }
        foreach ($entry in $entries) { $found += [pscustomobject]@{ record = $record; entry = $entry } }
    }
    if ($found.Count -ne 1) { throw "The writer of the recovery save stands in $($found.Count) ledger entries, not one." }
    if ([string](Get-KmcPlanField $found[0].entry 'kind') -cne 'native' -or (Get-KmcPlanField $found[0].entry 'launch') -ne $true -or [string](Get-KmcPlanField $found[0].entry 'status') -cne 'completed') { throw 'The writer of the recovery save has no completed launch.' }
    return $found[0].record
}

# The loading run's own record.
function Get-KmcRecoveryColdRun($Request, $Cold) {
    $b = $Cold.bearBoarCold; $src = $Request.cavalierCold; $pick = $Request.bearBoarCold; $animal = Get-KmcRecoveryUnit ([string]$Request.runId)
    $ids = [ordered]@{ rider = $pick.riderId; riderMount = $pick.mountId; owner = $src.ownerId; ownerMount = $src.petId; main = $src.mainId }; $units = [ordered]@{}
    foreach ($name in $ids.Keys) { $units[$name] = [pscustomobject]@{ id = [string]$ids[$name]; blueprint = $(if ($name -ceq 'riderMount') { $animal } else { $null }) } }
    # What the loading run is built to do (RecoveryColdSteps), written here apart from it.
    $does = [ordered]@{ settings = 'policy'; loaded = 'observe'; still = 'observe'; away = 'travel'; camp = 'camp'; woke = 'observe'; up = 'mount'; off = 'dismount'; dies = 'inject'; lying = 'observe'; 'camp-again' = 'camp'; 'woke-again' = 'observe'; 'up-again' = 'mount'; 'off-again' = 'dismount'; end = 'observe' }
    $plan = @(foreach ($id in $does.Keys) { $s = [ordered]@{ id = $id; do = $does[$id] }; if ($id -ceq 'settings') { $s.death = 'permanent' }; if ($s.do -ceq 'camp') { $s.at = 'field' }; if ($id -ceq 'dies') { $s.unit = 'riderMount'; $s.damage = 900; $s.kills = $true }; [pscustomobject]$s })
    return [pscustomobject]@{ plan = [pscustomobject]@{ steps = $plan }; steps = @($b.steps); events = @(); loading = $true; life = (Get-KmcPlanField $b 'life'); units = [pscustomobject]$units; party = @($ids.Keys)
        loadedDead = $(if ([string]$Request.runId -clike '*-deadsave-*') { @('riderMount') } else { @() }) }
}
function Assert-KmcRecoveryColdEvidence($Request, $Cold) {
    $b = Get-KmcPlanField $Cold 'bearBoarCold'; $pick = $Request.bearBoarCold; if ($null -eq $b) { throw 'The recovery load left no record.' }
    $failures = New-Object 'System.Collections.Generic.List[string]'; $passed = New-Object 'System.Collections.Generic.List[string]'
    function Step([string]$Name, [scriptblock]$Body) { try { $null = & $Body; $passed.Add($Name) } catch { $failures.Add($Name + ': ' + $_.Exception.Message) } }
    $wasDead = [string]$Request.runId -clike '*-deadsave-*'; $run = Get-KmcRecoveryColdRun $Request $Cold
    Step 'identity' {
        if ([string]$b.producer -cne [string]$Request.cavalierCold.producerRunId -or [string]$b.riderId -cne [string]$pick.riderId -or [string]$b.mountId -cne [string]$pick.mountId -or [string]$b.profileId -cne $script:KmcRecoveryProfile) { throw 'The run does not echo its request.' }
        if ($b.finished -ne $true -or $b.admitted -ne $true -or $b.loads -ne 1 -or $b.writes -ne 0) { throw 'The run is not one admitted load without a write, or did not reach its end.' }
        if ((@($run.steps | ForEach-Object { [string]$_.id + ':' + [string]$_.do }) -join ',') -cne (@($run.plan.steps | ForEach-Object { $_.id + ':' + $_.do }) -join ',')) { throw 'The run did not take its declared steps in order.' }
        $frame = 0; foreach ($row in $run.steps) { $end = Get-KmcPlanField (Get-KmcPlanField $row 'done') 'f'; if ($row.f -lt $frame -or -not (Test-KmcPlanInteger $end) -or $end -lt $row.f) { throw 'The steps are out of order.' }; $frame = $end }
        foreach ($name in 'restoration','restorationAfter') { if ([int]$b.$name.nativeLoadFailures -ne 0 -or $b.$name.loadInFlight -ne $false) { throw "The product recorded a failed or unfinished load ($name)." } }
        Assert-RecoveryPolicy $run 'settings' $true $false; if ($b.recovery.policy.restored -ne $true) { throw 'The death settings were not returned.' }
        if ($b.recovery.released -ne $true -or $b.life.released -ne $true -or $null -ne (Get-KmcPlanField $b 'custodyLost')) { throw 'The watch over the lives was not taken back, or the run lost its custody.' }
    }
    Step 'a load revives nobody' {
        foreach ($look in 'loaded','still') {
            $life = Get-RecoverySeen $run $look 'riderMount'
            if ([string]$life.blueprint -cne (Get-KmcRecoveryUnit ([string]$Request.runId))) { throw 'The loaded companion is another animal.' }
            if ($wasDead) { Assert-RecoveryLying $life "The companion ($look)" } else { Assert-RecoveryAlive $run $life 'riderMount' "The companion ($look)" }
        }
        # Kept from before the load: also what happened while it was loading, travelling, or between two looks.
        $log = Get-RecoveryLog $run; $camp = [int](Get-KmcPlanRow $run 'camp').result.from
        foreach ($one in $log) { if ($one.n -le $camp -and ([string]$one.k -cin 'resurrected','try' -or ($wasDead -and [string]$one.k -ceq 'life' -and [string]$one.unit -ceq 'riderMount' -and [string]$one.state -cne 'Dead'))) { throw "$($one.unit) was brought back in $($one.step), before any rest." } }
    }
    Step 'the first rest' {
        if ($wasDead) { Assert-RecoveryBack $run 'camp' 'riderMount' } else { Assert-RecoveryNobodyBack $run 'camp' }
        $was = Get-RecoverySeen $run 'loaded' 'riderMount'; $is = Get-RecoverySeen $run 'woke' 'riderMount'
        Assert-RecoveryAlive $run $is 'riderMount' 'The companion after the first rest'; Assert-RecoverySameAnimal $was $is 'The companion after the first rest'
    }
    Step 'the second death' { Assert-RecoveryDeath $run 'dies' 'riderMount' '' }
    Step 'the second rest' {
        Assert-RecoveryBack $run 'camp-again' 'riderMount'
        Assert-RecoverySameAnimal (Get-RecoverySeen $run 'loaded' 'riderMount') (Get-RecoverySeen $run 'woke-again' 'riderMount') 'The companion after the second rest'
        Assert-RecoveryAlive $run (Get-RecoverySeen $run 'end' 'riderMount') 'riderMount' 'The companion at the end'
    }
    Step 'ridden after each rest' {
        $pairs = @(foreach ($name in 'up','up-again') { $r = (Get-KmcPlanRow $run $name).result; Assert-KmcPlanMountRecord $r.pair ([string]$pick.riderId) ([string]$pick.mountId); if ($r.held -ne $true) { throw "The ride of $name did not last." }; [string]$r.pair.id })
        if ($pairs[0] -ceq $pairs[1]) { throw 'The second ride is the pair that died.' }
        foreach ($name in 'off','off-again') { if ((Get-KmcPlanRow $run $name).result.dismounted -ne $true) { throw "Nobody got off in $name." } }
    }
    if ($failures.Count) { throw ('Recovery load evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    return $passed.ToArray()
}
# Against the record of the save itself: the loaded companion is the saved one, with all it is, has and wears, and as dead or alive.
function Assert-KmcRecoveryCold($Request, $Cold, $ProducerFixture) {
    $saved = $ProducerFixture.plan.steps[-1]; $pick = $Request.bearBoarCold
    if ([string]$saved.do -cne 'save' -or [string]$saved.result.saved.riderId -cne [string]$pick.riderId -or [string]$saved.result.saved.mountId -cne [string]$pick.mountId -or
        [string]$saved.result.saved.manual.sha256 -cne [string]$Request.cavalierCold.manual.sha256) { throw 'The recovery load was not told the pair and Manual its save run recorded.' }
    $run = Get-KmcRecoveryColdRun $Request $Cold
    foreach ($unit in 'riderMount','ownerMount') {
        $at = Get-RecoveryLife $saved.result.lives $unit 'The save'; $is = Get-RecoverySeen $run 'loaded' $unit
        Assert-RecoverySameAnimal $at $is "The loaded $unit"
        foreach ($field in 'life','dead','finallyDead','damage') { if ([string]$at.$field -cne [string]$is.$field) { throw "The loaded $unit has $field $($is.$field), saved was $($at.$field)." } }
    }
}
