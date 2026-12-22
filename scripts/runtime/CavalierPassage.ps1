# Three dedicated read-only OWN consumers. The usual full RT verification
# (including every spent pool, expiry, grant source and the producer) still runs.
function Assert-KmcPassageSide($State, $Baseline, $Pair, $Request, $Party, [bool]$Arrived) {
    $source = $Request.cavalierCold
    $area = if ($Arrived) { 'fd1b6fa9f788ca24e86bd922a10da080' } else { $source.manual.area }
    if ($State -isnot [pscustomobject] -or $State.area -isnot [string] -or $State.area -cne $area -or
        $State.game -isnot [string] -or !$State.game -or $State.game -cne $source.manual.gameId -or
        $State.main -isnot [string] -or !$State.main -or $State.main -cne $source.mainId -or
        $State.roster -isnot [array] -or $State.roster.Count -ne 7 -or
        $State.units -isnot [array] -or $State.units.Count -ne 2) { throw 'The mounted world differs.' }
    foreach ($key in 'frame','loads','writes','snapshots','suspensions','resumes','failedPairs','riderView','mountView','agent') {
        if (!(Test-KmcPlanInteger $State.$key)) { throw "Missing passage integer $key." }
    }
    if ($State.frame -lt $Party.final.frame -or $State.loads -ne 1 -or $State.writes -ne 0 -or $State.snapshots -ne 0 -or
        $State.failedPairs -ne 0 -or $State.suspensions -ne [int]$Arrived -or $State.resumes -ne [int]$Arrived -or
        0 -in $State.riderView,$State.mountView,$State.agent -or $State.riderView -eq $State.mountView) { throw 'Wrong mounted boundary or native counters.' }
    foreach ($actor in $State.units) {
        if ($actor.id -isnot [string] -or $actor.blueprint -isnot [string] -or !(Test-KmcPlanInteger $actor.level) -or
            !(Test-KmcPlanInteger $actor.hp) -or $actor.ai -isnot [bool]) { throw 'Malformed mounted actor.' }
        foreach ($list in 'features','picks','origins','pools','toggles','buffs','loans') {
            if ($actor.$list -isnot [array]) { throw "Malformed mounted $list." }
        }
        foreach ($pool in $actor.pools) {
            if ($pool -isnot [array] -or $pool.Count -ne 2 -or $pool[0] -isnot [string] -or !(Test-KmcPlanInteger $pool[1])) { throw 'Malformed mounted pool.' }
        }
    }
    [void](Get-KmcOwnNumber $State.gameSeconds 'passage time')
    Assert-KmcOwnLines @($Party.final.units | Where-Object { $_.id -cne $Party.hostile } | ForEach-Object { $_.id }) $State.roster 'Changed party roster'
    [void](Assert-KmcOwnPair $State 'the mounted passage' $Pair -Seated)
    foreach ($key in 'riderAt','mountAt') {
        if ($State.pairs[0].$key -isnot [array] -or $State.pairs[0].$key.Count -ne 3) { throw 'Missing mounted position.' }
    }
    Assert-KmcOwnSame $Baseline $State (Get-KmcOwnUntil $Party) 'the mounted passage' -Whole
}

function Assert-KmcCavalierPassage($Request, $Cold) {
    $kind = Get-KmcCavalierPassage $Request.runId
    $p = $Cold.party
    foreach ($key in 'transfer','interruption','recovery') {
        if (($null -ne $p.PSObject.Properties[$key]) -ne ($kind -ceq $key)) { throw "Missing or foreign mounted observation $key." }
    }
    if (!$kind) { return }
    $row = $p.$kind
    $source = $Request.cavalierCold
    if ($Request.scenario -cne 'cavalier-own-cold' -or !(Test-KmcOwnPair $Request.runId $source.producerRunId) -or
        (Test-KmcOwnTurns $Request.runId) -or (Test-KmcOwnMinimal $Request.runId) -or
        $source.manual.area -cne 'c49315fe499f0e5468af6f19242499a2' -or $row -isnot [pscustomobject] -or
        $row.producer -isnot [string] -or $row.producer -cne $source.producerRunId -or
        $row.manual -isnot [string] -or $row.manual -cnotmatch '^[0-9a-f]{64}\z' -or $row.manual -cne $source.manual.sha256 -or
        !(Test-KmcPlanInteger $row.pid) -or $row.pid -le 0 -or !(Test-KmcPlanInteger $row.frames) -or $row.frames -lt 1) {
        throw 'Wrong mounted observation source, process or frame count.'
    }
    $pair = $p.final.pairs[0]
    [void](Assert-KmcOwnPair $p.final 'the last RT observation' $pair -Seated)
    $rider = Get-KmcOwnUnit $p.final $pair.rider 'the last RT rider'
    $pet = Get-KmcOwnUnit $p.final $pair.mount 'the last RT pet'
    if ($rider.level -ne 15 -or $rider.features -cnotcontains 'CavalierOrderLionProgression:9f37dea49684ec447b506bb8cff9749b:1' -or
        $pet.blueprint -cne 'AnimalCompanionUnitHorse:4016c7db400ab721ff125aef9e65e202') { throw 'Wrong mounted Lion or horse.' }
    $baseline = [pscustomobject]@{ units = @($rider,$pet); gameSeconds = $p.final.gameSeconds }
    $transfer = $kind -ceq 'transfer'
    Assert-KmcPassageSide $row.before $baseline $pair $Request $p $false
    Assert-KmcPassageSide $row.after $row.before $pair $Request $p $transfer
    if ($row.after.frame - $row.before.frame -lt $row.frames -or $row.before.riderView -ne $row.after.riderView -or
        $row.before.mountView -ne $row.after.mountView -or ($row.before.agent -ne $row.after.agent) -ne $transfer) {
        throw 'The mounted timeline, native views or movement ownership differ.'
    }
    $fields = @('producer','manual','pid','frames','before','after')
    if ($transfer) {
        $fields += 'entry','autoSave','dispatches','loadingFrames','stableFrames'
        if ($row.entry -isnot [string] -or $row.entry -cne '104849f5f7ea36748aeeb036551047a9' -or
            $row.autoSave -isnot [string] -or $row.autoSave -cne 'None' -or
            !(Test-KmcPlanInteger $row.dispatches) -or $row.dispatches -ne 1 -or
            !(Test-KmcPlanInteger $row.loadingFrames) -or $row.loadingFrames -lt 1 -or
            !(Test-KmcPlanInteger $row.stableFrames) -or $row.stableFrames -ne 30 -or
            $row.frames -lt $row.loadingFrames + $row.stableFrames) { throw 'Missing native no-save hub transition.' }
    } else {
        $fields += 'unwound','cancelled','completed'
        $stop = $kind -ceq 'interruption'
        if ($row.unwound -isnot [bool] -or !$row.unwound -or $row.cancelled -isnot [bool] -or $row.cancelled -ne $stop -or
            $row.completed -isnot [bool] -or $row.completed -eq $stop -or $row.frames -ne $(if ($stop) { 1 } else { 30 })) {
            throw 'No controlled cancellation or completed recovery observation.'
        }
        if (!$stop) {
            $fields += 'interruptedRun'
            if ($row.interruptedRun -isnot [string] -or $row.interruptedRun -cne $Request.runId.Replace('-recover-', '-interrupt-')) {
                throw 'Wrong interruption predecessor.'
            }
        }
    }
    Assert-KmcOwnLines $fields @(Get-KmcPlanNames $row) 'Unexpected passage fields'
}

# Call only after the two independent final verdicts, verified rollback and
# chronology checks. No assertion here can establish those external facts.
function Assert-KmcCavalierRecoveryPair($FirstRequest, $FirstCold, $NextRequest, $NextCold) {
    if ((Get-KmcCavalierPassage $FirstRequest.runId) -cne 'interruption' -or (Get-KmcCavalierPassage $NextRequest.runId) -cne 'recovery') {
        throw 'Expected an interruption and its cold recovery.'
    }
    Assert-KmcCavalierPassage $FirstRequest $FirstCold
    Assert-KmcCavalierPassage $NextRequest $NextCold
    $stop = $FirstCold.party.interruption
    $next = $NextCold.party.recovery
    foreach ($key in 'commit','dllMvid','dllSha256','branch') {
        if ($FirstRequest.$key -isnot [string] -or !$FirstRequest.$key -or $NextRequest.$key -isnot [string] -or
            $FirstRequest.$key -cne $NextRequest.$key) { throw "Recovery changed $key." }
    }
    if ($stop.pid -eq $next.pid -or $FirstRequest.runId -cne $next.interruptedRun -or
        $FirstRequest.transactionToken -isnot [string] -or !$FirstRequest.transactionToken -or
        $NextRequest.transactionToken -isnot [string] -or !$NextRequest.transactionToken -or
        $FirstRequest.transactionToken -eq $NextRequest.transactionToken -or
        $FirstCold.isolation.root -isnot [string] -or !$FirstCold.isolation.root -or
        $NextCold.isolation.root -isnot [string] -or !$NextCold.isolation.root -or
        $FirstCold.isolation.root -eq $NextCold.isolation.root -or
        $stop.manual -cne $next.manual -or $stop.producer -cne $next.producer -or
        $stop.after.game -cne $next.before.game -or $stop.after.main -cne $next.before.main) {
        throw 'Recovery must use a fresh process, transaction and copy of the exact interrupted source.'
    }
    [void](Assert-KmcOwnPair $next.before 'the recovered pair' $stop.after.pairs[0] -Seated)
    Assert-KmcOwnLines $stop.after.roster $next.before.roster 'Changed recovered roster'
    Assert-KmcOwnLasting $stop.after $next.before (Get-KmcOwnUntil $FirstCold.party) 'the recovered pair' -Whole
}
