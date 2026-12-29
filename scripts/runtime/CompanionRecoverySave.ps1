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
        if (@($Run.steps | Where-Object { [string]$_.do -ceq 'camp' -and @($_.result.resurrected | Where-Object { [string]$_.unit -ceq 'riderMount' }).Count -eq 1 }).Count -lt 1) { throw 'No rest of the plan brought the saved companion back.' }
    }
}
# The writer as it stands on disk, whichever build it was: the plan text it ran is the one reviewed now, and its save step holds.
function Assert-KmcRecoveryWriter($Request, $Game) {
    $tracked = Get-KmcCavalierPlanSelection ([string]$Request.runId)
    foreach ($field in 'name','sha256','text') { if ([string]$Request.cavalierPlan.$field -cne [string]$tracked[$field]) { throw "The writer of the recovery save ran another plan ($field)." } }
    $f = $Game.cavalierIsolatedCold.combatFixture; $p = $f.plan
    if ([string]$p.identity.sha256 -cne [string]$tracked['sha256'] -or [string]$f.candidate -cne [string]$Request.commit -or [string]$f.dll -cne [string]$Request.dllSha256) { throw 'The writer of the recovery save does not name its plan and build.' }
    $run = [pscustomobject]@{ plan = (ConvertFrom-Json -InputObject ([string]$Request.cavalierPlan.text)); steps = @($p.steps); events = @($p.events); units = $p.units }
    if ($run.steps.Count -ne @($run.plan.steps).Count) { throw 'The writer of the recovery save did not finish its plan.' }
    Assert-KmcBearBoarSaveStep $Request $f $run
}
# The one ledger of the lab that holds the writer's launch: this batch's, or the earlier one it was made in. More than one is refused.
function Get-KmcRecoveryLedger([string]$LabRoot, $BudgetRecord, [string]$ProducerRunId) {
    $holds = { param($Record) @(@(Get-KmcPlanField $Record 'entries') | Where-Object { $null -ne $_ -and [string](Get-KmcPlanField $_ 'selection') -clike "cavalier-plan/*/launch/$ProducerRunId" }).Count -gt 0 }
    if ($null -ne $BudgetRecord -and (& $holds $BudgetRecord)) { return $BudgetRecord }
    $found = @(foreach ($file in Get-ChildItem -LiteralPath (Join-Path $LabRoot 'runtime-state/workflow-budgets') -Filter '*.json' -File -ErrorAction SilentlyContinue) {
        $text = [IO.File]::ReadAllText($file.FullName); if (-not $text.Contains($ProducerRunId)) { continue }
        $record = ConvertFrom-Json -InputObject $text; if (& $holds $record) { $record } })
    if ($found.Count -ne 1) { throw "The writer of the recovery save stands in $($found.Count) ledgers, not one." }
    return $found[0]
}

# The loading run's own record.
function Get-KmcRecoveryColdRun($Request, $Cold) {
    $b = $Cold.bearBoarCold; $src = $Request.cavalierCold; $pick = $Request.bearBoarCold; $animal = Get-KmcRecoveryUnit ([string]$Request.runId)
    $ids = [ordered]@{ rider = $pick.riderId; riderMount = $pick.mountId; owner = $src.ownerId; ownerMount = $src.petId; main = $src.mainId }; $units = [ordered]@{}
    foreach ($name in $ids.Keys) { $units[$name] = [pscustomobject]@{ id = [string]$ids[$name]; blueprint = $(if ($name -ceq 'riderMount') { $animal } else { $null }) } }
    return [pscustomobject]@{ plan = [pscustomobject]@{ steps = @($b.steps) }; steps = @($b.steps); events = @(); units = [pscustomobject]$units; party = @($ids.Keys) }
}
function Assert-KmcRecoveryColdEvidence($Request, $Cold) {
    $b = Get-KmcPlanField $Cold 'bearBoarCold'; $pick = $Request.bearBoarCold; if ($null -eq $b) { throw 'The recovery load left no record.' }
    $failures = New-Object 'System.Collections.Generic.List[string]'; $passed = New-Object 'System.Collections.Generic.List[string]'
    function Step([string]$Name, [scriptblock]$Body) { try { $null = & $Body; $passed.Add($Name) } catch { $failures.Add($Name + ': ' + $_.Exception.Message) } }
    $wasDead = [string]$Request.runId -clike '*-deadsave-*'; $run = Get-KmcRecoveryColdRun $Request $Cold
    Step 'identity' {
        if ([string]$b.producer -cne [string]$Request.cavalierCold.producerRunId -or [string]$b.riderId -cne [string]$pick.riderId -or [string]$b.mountId -cne [string]$pick.mountId -or [string]$b.profileId -cne $script:KmcRecoveryProfile) { throw 'The run does not echo its request.' }
        if ($b.finished -ne $true -or $b.admitted -ne $true -or $b.loads -ne 1 -or $b.writes -ne 0) { throw 'The run is not one admitted load without a write, or did not reach its end.' }
        $want = 'settings,loaded,still,away,camp,woke,up,off,dies,lying,camp-again,woke-again,up-again,off-again,end'
        if ((@($run.steps | ForEach-Object { [string]$_.id }) -join ',') -cne $want) { throw 'The run did not take its declared steps in order.' }
        $frame = 0; foreach ($row in $run.steps) { if ($row.f -lt $frame) { throw 'The steps are out of order.' }; $frame = $row.f }
        foreach ($name in 'restoration','restorationAfter') { if ([int]$b.$name.nativeLoadFailures -ne 0 -or $b.$name.loadInFlight -ne $false) { throw "The product recorded a failed or unfinished load ($name)." } }
        Assert-RecoveryPolicy $run 'settings' $true $false; if ($b.recovery.policy.restored -ne $true) { throw 'The death settings were not returned.' }
    }
    Step 'a load revives nobody' {
        foreach ($look in 'loaded','still') {
            $life = Get-RecoverySeen $run $look 'riderMount'
            if ([string]$life.blueprint -cne (Get-KmcRecoveryUnit ([string]$Request.runId))) { throw 'The loaded companion is another animal.' }
            if ($wasDead) { Assert-RecoveryLying $life "The companion ($look)" } else { Assert-RecoveryAlive $run $life 'riderMount' "The companion ($look)" }
        }
    }
    Step 'the first rest' {
        if ($wasDead) { Assert-RecoveryBack $run 'camp' 'riderMount' 'still' }
        else { [void](Assert-RecoveryRest $run 'camp' @()); if (@((Get-KmcPlanRow $run 'camp').result.resurrected).Count) { throw 'A rest of the living revived somebody.' } }
        $was = Get-RecoverySeen $run 'loaded' 'riderMount'; $is = Get-RecoverySeen $run 'woke' 'riderMount'
        Assert-RecoveryAlive $run $is 'riderMount' 'The companion after the first rest'; Assert-RecoverySameAnimal $was $is 'The companion after the first rest'
    }
    Step 'the second death' { $dead = (Get-KmcPlanRow $run 'dies').result.killed; Assert-RecoveryLying $dead 'The companion'; if ([string]$dead.id -cne [string]$pick.mountId) { throw 'Another animal died.' } }
    Step 'the second rest' {
        Assert-RecoveryBack $run 'camp-again' 'riderMount' 'lying'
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
