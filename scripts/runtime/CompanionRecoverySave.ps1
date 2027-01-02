# Companion recovery over a restart (loaded by BearBoarCold.ps1, whose guarded write, custody and load it uses).
#  recovery-<animal>-deadsave: the companion lies finally dead in the save. recovery-<animal>-wellsave: a rest brought it back first.
#  recovery-horse-newsave: the living Horse of a Cavalier whom the game has just retrained to a Gendarme.
#  recovery-horse-<redead|rewell>save: the same retraining, of the rider whom the deadsave or wellsave of the same number holds.
#  cav08-recovery-cold-<animal>-<dead|well|new|redead|rewell>save-0N[b-d]: a fresh process loads that Manual, takes the party to the field and rests, rides, walks the
#  owner alone, has a hostile kill the companion in a fight there, rests and rides again (RuntimeAutomationHost.CompanionRecovery.cs, RecoveryColdSteps).
# The save may be older than the build that loads it: a player's save with a dead Horse was written before the repair. Every other route here still
# needs one build on both sides.
. (Join-Path $PSScriptRoot 'Assert-CompanionRecovery.ps1')
$script:KmcRecoveryProfile = 'recovery'
$script:KmcRecoveryUnits = @{ horse = '4016c7db400ab721ff125aef9e65e202'; ridingdog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431' }
function Get-KmcRecoveryUnit([string]$RunId) { return $script:KmcRecoveryUnits[$(if ($RunId -clike '*-ridingdog-*') { 'ridingdog' } else { 'horse' })] }

# The pair as the save and the end of a loading run write it down once more, at that very moment and by another reader: the same two, alive or dead with the same
# hit points as the look at everybody in it, each other's own, and on foot, with nothing left of a ride.
function Assert-KmcRecoverySnapshot($State, $Lives, [string]$What) {
    if ($State -isnot [pscustomobject]) { throw "$What does not show the pair." }
    foreach ($two in @('rider','rider'), @('mount','riderMount')) { $one = Get-KmcPlanField $State $two[0]; $look = Get-RecoveryLife $Lives $two[1] $What; if ($one -isnot [pscustomobject]) { throw "$What does not show the $($two[0])." }
        foreach ($field in 'id','blueprint','name','customName','level','hp','conscious','dead','inGame','inState') { if (-not $one.PSObject.Properties[$field] -or -not $look.PSObject.Properties[$field]) { throw "$What does not say the $field of the $($two[0])." }; if ([string]$one.$field -cne [string]$look.$field) { throw "$What has the $($two[0]) with $field $($one.$field), and the look at everybody has $($look.$field)." } } }
    if ([string](Get-KmcPlanField $State 'petOfRider') -cne [string]$State.mount.id -or [string](Get-KmcPlanField $State 'masterOfMount') -cne [string]$State.rider.id) { throw "$What does not have the two as each other's own." }
    if ($State.mounted -ne $false -or $State.activePair -ne $false -or $State.inCombat -ne $false -or @('pairId','pairState','pairGeneration','pairRider','pairMount' | Where-Object { $null -ne (Get-KmcPlanField $State $_) }).Count) { throw "$What still has a mounted pair, or a fight." }
    # Both have to be there to be seen; only a dead animal may have lost its view, and then the look at it says so too. Without both views nothing says what is left.
    $left = Get-KmcPlanField $State 'residue'; $up = (Get-RecoveryLife $Lives 'riderMount' $What); $seen = $up.view -eq $true -and (Get-RecoveryLife $Lives 'rider' $What).view -eq $true
    if ($left -isnot [pscustomobject] -or $left.views -ne $seen -or (-not $seen -and $up.finallyDead -ne $true)) { throw "$What does not have both in view: $(if ($left -is [pscustomobject]) { $left.views } else { 'it says nothing' })." }
    $level = Get-RecoveryLife $Lives 'rider' $What; Assert-RecoveryGranted (Get-KmcPlanField $State 'granted') ([string]$State.rider.id) ([string]$State.mount.id) 'Cavalier' ([int]$level.level) $What ([string]$up.blueprint) ([string]$script:RecoveryBond[[string]$up.blueprint])
    if ((Get-KmcPlanField $left 'held') -eq $true) { throw "$What still owes the last pair a cleanup." }
    if ($seen -and ($left.poses -ne 0 -or $left.carried -ne $false -or $left.points -ne 0 -or $left.owned -ne 0)) { throw "$What still has something of a ride." }
}
# The save step: the named animal, on foot, lying finally dead or up again after a rest of the same plan.
function Assert-KmcRecoverySaved($Request, $Result, $Run) {
    $id = [string]$Request.runId; $life = Get-RecoveryLife $Result.lives 'riderMount' 'The save'
    if ([string]$life.blueprint -cne (Get-KmcRecoveryUnit $id) -or [string]$life.id -cne [string]$Run.units.riderMount.id -or [string]$Result.atSave.mount.blueprint -cne [string]$life.blueprint) { throw 'The saved companion is not the animal this run is named for.' }
    if ($Result.atSave.mounted -ne $false) { throw 'Somebody rode while the recovery save was written.' }
    foreach ($moment in 'atSave','committed') { Assert-KmcRecoverySnapshot (Get-KmcPlanField $Result $moment) $Result.lives "The save ($moment)" }
    if ($Result.atSave.frame -gt $life.frame -or $life.frame -gt $Result.committed.frame) { throw 'The looks of the save are out of order.' }
    # What the loading run is bound by is the pair of the request.
    $bound = Get-KmcPlanField $Result 'saved'; foreach ($two in @('riderId',$Result.atSave.rider.id), @('mountId',$Result.atSave.mount.id), @('riderSize',$Result.atSave.rider.size), @('mountSize',$Result.atSave.mount.size), @('gameSeconds',$Result.atSave.gameSeconds), @('mounted',$false), @('pairId',$null)) { if ([string](Get-KmcPlanField $bound $two[0]) -cne [string]$two[1]) { throw "The save is bound by the $($two[0]) $(Get-KmcPlanField $bound $two[0]), and the pair in it has $($two[1])." } }
    # The save holds everybody's own mind, not the still one the plan gave them: what the plan took is back in the frame of the write, and taken again after it.
    $minds = Get-KmcPlanField $Result 'minds'; $held = Get-KmcPlanField $Result 'mindsAfter'; if ($minds -isnot [pscustomobject] -or $held -isnot [pscustomobject]) { throw 'The save does not say whose mind it holds.' }
    foreach ($unit in 'rider','riderMount') { $own = Get-KmcPlanField $minds $unit; if ($null -eq $own -or $own.own -ne $true) { throw "The save does not have the own mind of $unit." } }
    if ((@($minds.PSObject.Properties.Name | Sort-Object) -join ',') -cne (@($held.PSObject.Properties.Name | Sort-Object) -join ',')) { throw 'The plan did not hold the same minds after the save.' }
    foreach ($one in $minds.PSObject.Properties) {
        $seen = Get-KmcPlanField $Result.lives $one.Name; $then = Get-KmcPlanField $held $one.Name
        if ($one.Value.own -isnot [bool] -or $one.Value.now -ne $one.Value.own -or $null -eq $seen -or (Get-KmcPlanField $seen 'ai') -ne $one.Value.own) { throw "The save was written with a mind of $($one.Name) that is not its own." }
        if ($then.own -ne $one.Value.own -or $then.now -ne $false) { throw "The plan did not take the mind of $($one.Name) again after the save." }
    }
    if ($id -clike '*-deadsave-*') {
        Assert-RecoveryLying $life 'The saved companion'
        # From its death to the save it lay dead without a break, by the record of the lives and by every look on the way.
        $log = Get-RecoveryLog $Run; $fell = @($log | Where-Object { [string]$_.k -ceq 'life' -and [string](Get-KmcPlanField $_ 'unit') -ceq 'riderMount' -and [string]$_.state -ceq 'Dead' }); if ($fell.Count -ne 1) { throw "The saved companion died $($fell.Count) times." }
        Assert-RecoveryStayed $Run 'riderMount' $fell[0].n ([int]::MaxValue) 'the save'
    }
    elseif ($id -cmatch '-(new|redead|rewell)save-') {
        Assert-RecoveryAlive $Run $life 'riderMount' 'The saved companion'; $made = @($Run.steps | Where-Object { [string]$_.do -ceq 'retrain' })
        if ($made.Count -ne 1 -or [string]@($made[0].result.mount)[1] -cne [string]$life.id) { throw 'The saved companion is not the one a retraining of the plan granted.' }
    }
    else {
        Assert-RecoveryAlive $Run $life 'riderMount' 'The saved companion'
        $camps = @($Run.steps | Where-Object { [string]$_.do -ceq 'camp' } | ForEach-Object { [string]$_.id }); $log = Get-RecoveryLog $Run
        if (@(Select-RecoveryRows $log 'resurrected' 'riderMount' | Where-Object { $camps -ccontains [string]$_.step -and (Get-KmcPlanField $_ 'recovery') }).Count -ne 1) { throw 'No rest of the plan brought the saved companion back.' }
    }
}
# A plan that begins from another's save: its first look, before anything was done, is of that save's rider and that save's companion, alive or finally dead
# as it was written, with the rank, the level and the experience they had.
function Assert-KmcRecoveryInputPair($Request, $Run, $From) {
    if ([string]$Request.cavalierCold.producerRunId -cne (Get-KmcRecoveryInput ([string]$Request.runId))) { throw 'The plan did not begin from the save it is named for.' }
    $save = @($From.steps | Where-Object { [string]$_.do -ceq 'save' }); if ($save.Count -ne 1) { throw 'The earlier run wrote no one save.' }
    $was = $save[0].result; $then = Get-RecoveryBefore $(if (Get-KmcPlanField $Run 'plan') { $Run } else { [pscustomobject]@{ plan = (ConvertFrom-Json -InputObject ([string]$Request.cavalierPlan.text)); steps = $Run.steps; units = $Run.units; life = $Run.life } }) 'gendarme'
    if ([string]$then.units.rider.id -cne [string]$was.saved.riderId -or [string]$then.units.riderMount.id -cne [string]$was.saved.mountId) { throw 'The plan began with another pair than the save holds.' }
    # The pair, and the other companion that the same save carries.
    Assert-KmcRecoveryMarks $was.lives $then
    foreach ($unit in 'rider','riderMount','ownerMount') {
        $one = Get-RecoveryLife $was.lives $unit 'The earlier save'; $look = Get-RecoverySeen $then 'loaded' $unit
        Assert-RecoverySameAnimal $one $look "$unit over the load"
        foreach ($field in 'id','life','finallyDead','level','experience','hp','damage') { if ([string](Get-KmcPlanField $one $field) -cne [string](Get-KmcPlanField $look $field)) { throw "$unit was saved with $field $(Get-KmcPlanField $one $field) and loaded with $(Get-KmcPlanField $look $field)." } }
    }
    $old = @(Get-KmcPlanField $From.actors.rider 'ranks'); $new = @(Get-KmcPlanField $Run.actors.rider 'ranks'); if ($old.Count -lt 1 -or $null -eq $old[-1] -or $new.Count -ne 1 -or $null -eq $new[0]) { throw 'The rank before the save or after its load is not recorded.' }
    Assert-RecoverySameRank $old[-1] $new[0] 'The load'; Assert-RecoveryRank $then $new[0] 'rider' ([string]$was.saved.mountId) 'The loaded rider'; Assert-RecoverySameRank $new[0] (Get-KmcPlanRow $Run 'gendarme').result.rankBefore 'The time before the retraining'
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
    $does = [ordered]@{ settings = 'policy'; loaded = 'observe'; still = 'observe'; away = 'travel'; camp = 'camp'; woke = 'observe'; up = 'mount'; off = 'dismount'; follow = 'walk'; dies = 'strike'; lying = 'observe'; 'camp-again' = 'camp'; 'woke-again' = 'observe'; 'up-again' = 'mount'; 'off-again' = 'dismount'; end = 'observe' }
    $plan = @(foreach ($id in $does.Keys) { $s = [ordered]@{ id = $id; do = $does[$id] }; if ($id -ceq 'settings') { $s.death = 'permanent' }; if ($s.do -ceq 'camp') { $s.at = 'field' }; if ($s.do -ceq 'travel') { $s.to = 'field' }; if ($id -ceq 'dies') { $s.target = 'riderMount'; $s.kills = $true }; [pscustomobject]$s })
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
        foreach ($name in 'restoration','restorationAfter') { if (-not (Test-KmcPlanInteger $b.$name.nativeLoadFailures) -or $b.$name.nativeLoadFailures -ne 0 -or $b.$name.loadInFlight -ne $false) { throw "The product recorded a failed or unfinished load ($name)." } }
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
        foreach ($one in $log) {
            if ($one.n -le $camp -and ([string]$one.k -cin 'resurrected','try' -or ($wasDead -and [string]$one.k -ceq 'life' -and [string]$one.unit -ceq 'riderMount' -and [string]$one.state -cne 'Dead'))) { throw "$($one.unit) was brought back in $($one.step), before any rest." } }
        # The looks of the load, of the journey and of the camp's own start say the same.
        if ($wasDead) { Assert-RecoveryStayed $run 'riderMount' 0 $camp 'any rest' }
        # What the owner's rank made of the animal, as it was loaded.
        $rank = (Get-KmcPlanRow $run 'loaded').result.rank; Assert-RecoveryRank $run $rank 'rider' ([string]$pick.mountId) 'The load'; Assert-RecoveryGrades (Get-RecoverySeen $run 'loaded' 'rider') (Get-RecoverySeen $run 'loaded' 'riderMount') 'The loaded pair'; Assert-RecoverySettled $rank (Get-RecoverySeen $run 'loaded' 'riderMount') 'The loaded companion'
        # And so it stays: seconds later, on the way, in each rest, dead or alive, in every look of the run at everybody.
        foreach ($row in $run.steps) { foreach ($field in 'life','before','evening','after','later','ready') { $look = Get-KmcPlanField $row.result $field; if ($look -isnot [pscustomobject] -or $null -eq (Get-KmcPlanField $look 'riderMount')) { continue }
            $its = Get-RecoveryLife $look 'riderMount' $row.id; Assert-RecoveryGrades (Get-RecoveryLife $look 'rider' $row.id) $its "The pair in $($row.id) ($field)"; Assert-RecoverySettled $rank $its "The companion in $($row.id) ($field)" } }
    }
    Step 'the first rest' {
        if ($wasDead) { Assert-RecoveryBack $run 'camp' 'riderMount' } else { Assert-RecoveryNobodyBack $run 'camp' }
        $was = Get-RecoverySeen $run 'loaded' 'riderMount'; $is = Get-RecoverySeen $run 'woke' 'riderMount'
        # A companion that was well in the save rests while healthy: whole and free of conditions at the load, on the way, as the camp begins, through it and after it.
        if (-not $wasDead) { foreach ($row in $run.steps) { if ([string]$row.id -ceq 'up') { break }; foreach ($name in 'life','before','evening','after','later') { $look = Get-KmcPlanField $row.result $name; if ($look -isnot [pscustomobject]) { continue }; $its = Get-RecoveryLife $look 'riderMount' "$($row.id) ($name)"
            if ($its.conscious -ne $true -or $its.damage -ne 0 -or $its.hp -ne $its.maxHp -or $its.maxHp -ne $was.maxHp -or @($its.conditions).Count) { throw "The healthy companion has $($its.hp) of $($its.maxHp) hit points and the conditions '$(@($its.conditions) -join ', ')' in $($row.id) ($name)." } } } }
        Assert-RecoveryAlive $run $is 'riderMount' 'The companion after the first rest'; Assert-RecoverySameAnimal $was $is 'The companion after the first rest'
    }
    # Two ground orders on foot. The game sends no companion after its owner: ordered alone, the owner leaves it behind, with no order of its own. Ordered together, both go.
    Step 'it goes with its owner' {
        $f = (Get-KmcPlanRow $run 'follow').result; $both = Get-KmcPlanField $f 'together'
        if ((Get-KmcPlanField $f 'reselected') -ne $true) { throw 'The selection was not returned after the walk.' }; if ($both -isnot [pscustomobject]) { throw 'The pair was not ordered together.' }
        $at = $null
        foreach ($walk in @(@($f, 'rider', 'alone'), @($both, 'rider,riderMount', 'together'))) {
            $one = $walk[0]; $was = @(Get-KmcPlanField $one 'before'); $is = @(Get-KmcPlanField $one 'after'); $orders = @(Get-KmcPlanField $one 'orders')
            if ((@(Get-KmcPlanField $one 'selected') -join ',') -cne $walk[1] -or $was.Count -ne 3 -or $is.Count -ne 3) { throw "The walk $($walk[2]) was not ordered to $($walk[1])." }
            foreach ($end in $was, $is) {
                foreach ($k in 0,1) { if ($end[$k] -isnot [array] -or $end[$k].Count -ne 3 -or @($end[$k] | Where-Object { -not (Test-RecoveryNumber $_) }).Count) { throw "The walk $($walk[2]) does not say where both stood." } }
                $gap = [Math]::Sqrt([Math]::Pow($end[0][0] - $end[1][0], 2) + [Math]::Pow($end[0][2] - $end[1][2], 2))
                if (-not (Test-RecoveryNumber $end[2]) -or [Math]::Abs($gap - $end[2]) -gt 0.011) { throw "The walk $($walk[2]) says that they stood $($end[2]) m apart, and their places are $([Math]::Round($gap, 2)) m apart." }
            }
            # Where they were sent, and how far from it each ends. One alone gets the very place. Of several the game puts the foremost level with the click and everybody in
            # his place of the formation: in the played walks the owner ended 0.9 m from the click and the companion 2 m. Four metres leave room for that, and are less than half the way.
            $to = Get-KmcPlanField $one 'goal'; if ($to -isnot [array] -or $to.Count -ne 3 -or @($to | Where-Object { -not (Test-RecoveryNumber $_) }).Count) { throw "The walk $($walk[2]) does not say where it was to go." }
            $off = @(foreach ($place in $was[0], $is[0], $is[1]) { [Math]::Sqrt([Math]::Pow($place[0] - $to[0], 2) + [Math]::Pow($place[2] - $to[2], 2)) })
            $missed = "The walk $($walk[2]) was to a place $([Math]::Round($off[0], 1)) m from the owner; the owner ended $([Math]::Round($off[1], 1)) m from it and the companion $([Math]::Round($off[2], 1)) m."
            $way = @(foreach ($k in 0,1) { [Math]::Sqrt([Math]::Pow([double]$is[$k][0] - [double]$was[$k][0], 2) + [Math]::Pow([double]$is[$k][2] - [double]$was[$k][2], 2)) })
            $said = "The owner went $([Math]::Round($way[0], 1)) m and the companion $([Math]::Round($way[1], 1)) m, and they stand $($is[2]) m apart $($walk[2]) (its own orders: $($orders -join ', '))."
            if ($walk[2] -ceq 'alone') { if ($f.ai -ne $true -or $way[0] -lt 7 -or $way[1] -gt 0.5 -or $orders.Count) { throw $said } }
            elseif ($way[0] -lt 3 -or $way[1] -lt 3 -or [double]$is[2] -gt 6 -or $orders -cnotcontains 'UnitMoveTo') { throw $said }
            if ($off[0] -lt 6.9 -or $off[1] -gt $(if ($walk[2] -ceq 'alone') { 0.5 } else { 4 }) -or ($walk[2] -cne 'alone' -and $off[2] -gt 4)) { throw $missed }
            # The second walk begins where the first one ended.
            if ($null -ne $at) { foreach ($k in 0,1) { if ([Math]::Abs([double]$was[$k][0] - [double]$at[$k][0]) + [Math]::Abs([double]$was[$k][2] - [double]$at[$k][2]) -gt 0.5) { throw 'The two walks do not belong together.' } } }; $at = $is
        }
    }
    Step 'the second death' {
        Assert-RecoveryDeath $run 'dies' 'riderMount' ''; $r = (Get-KmcPlanRow $run 'dies').result; $deal = Get-KmcPlanField $r 'deal'
        if ($r.foe.hostile -ne $true -or @($r.fight).Count -ne 4 -or @($r.fight | Where-Object { $_ -ne $true }).Count) { throw 'The second death was not in a fight with a hostile.' }
        $foe = [string](Get-KmcPlanField $r.foe 'id'); if (-not $foe -or @($run.units.PSObject.Properties | Where-Object { [string]$_.Value.id -ceq $foe }).Count) { throw "The hostile of the second death is $(if ($foe) { "one of the party ($foe)" } else { 'nobody' })." }
        if ($null -eq $deal -or [string]$deal.by -cne [string]$r.foe.id -or [string]$deal.to -cne [string]$pick.mountId -or $deal.from -lt 1 -or $deal.damage -lt $deal.from -or $deal.left -ne $deal.from - $deal.damage) { throw 'The second death is not the hostile''s own damage.' }
        # And it is this damage that killed: up in the last look before it with what it took from, past the game's threshold (its constitution below zero) after it,
        # and in the first look after it and in death with exactly what it left. The game may settle the life state only later than the hit points. Damage that only
        # felled it, or a death by something later, is another story.
        $was = Get-RecoveryLife (Get-KmcPlanField $r 'ready') 'riderMount' 'The look before the blow'; $hit = Get-RecoveryLife $r.hurt 'riderMount' 'The wound'; $dead = $r.killed
        foreach ($one in $was, $hit, $dead) { if ([string]$one.id -cne [string]$pick.mountId) { throw 'The second death shows another animal than the companion.' } }; if ($was.frame -gt $hit.frame -or $hit.frame -gt $dead.frame) { throw 'The looks of the second death are out of order.' }
        if ($was.conscious -ne $true -or $was.dead -ne $false -or $was.finallyDead -ne $false -or $was.hp -ne $deal.from -or $dead.constitution -lt 1 -or $deal.left -gt -$dead.constitution) { throw "The hostile's damage took the companion from $($deal.from) to $($deal.left) hit points: with a constitution of $($dead.constitution) it did not kill it." }
        if ($hit.hp -ne $deal.left) { throw "The hostile's damage left $($deal.left) hit points, and the look after it finds $($hit.hp)." }
        if ($dead.hp -ne $deal.left) { throw "The companion lies with $($dead.hp) hit points, the hostile's damage left $($deal.left)." }
        if ((Get-KmcPlanField $r 'mindsReturned') -ne $true) { throw 'The pair did not have its own mind again after the second death.' }
        # The word of the step, and what every look outside that fight says: everybody has the mind that the loaded game gave, before the fight, after it and to the end.
        foreach ($row in $run.steps) { if ([string]$row.do -ceq 'strike') { continue }; foreach ($name in 'life','before','evening','after','later') { $look = Get-KmcPlanField $row.result $name; if ($look -isnot [pscustomobject]) { continue }
            foreach ($unit in $run.party) { $own = Get-KmcPlanField (Get-RecoverySeen $run 'loaded' $unit) 'ai'; $now = Get-KmcPlanField (Get-RecoveryLife $look $unit "$($row.id) ($name)") 'ai'
                if ($own -isnot [bool]) { throw "Nobody says what mind $unit had in the loaded game." }; if ($now -isnot [bool] -or $now -ne $own) { throw "The mind of $unit is $now in $($row.id) ($name), and was $own in the loaded game." } } } }
        if ($r.removed -ne $true -or -not (Test-KmcPlanInteger $r.peace)) { throw 'The fight of the second death was not over.' }
        # Dead for good while the fight still stood: the game's own word, its confirmation and the look after it come before the peace, and that before the step's end.
        $fell = @((Get-RecoveryLog $run) | Where-Object { [string]$_.step -ceq 'dies' -and [string]$_.k -cin 'life','finally' }); $end = Get-RecoveryLife $r.left 'riderMount' 'The end of the second death'
        if (@($fell | Where-Object { $_.f -lt $was.frame -or $_.f -gt $dead.frame }).Count -or $dead.frame -gt $end.frame -or $end.frame -gt $r.peace -or $r.peace -gt (Get-KmcPlanRow $run 'dies').done.f) { throw 'The fight of the second death was over before the companion was dead for good.' }
        Assert-RecoveryLying (Get-RecoverySeen $run 'lying' 'riderMount') 'The companion after the fight'; if ((Get-RecoverySeen $run 'lying' 'riderMount').frame -le $r.peace) { throw 'The look after the fight is not of after it.' }
    }
    Step 'the second rest' {
        Assert-RecoveryBack $run 'camp-again' 'riderMount'
        Assert-RecoverySameAnimal (Get-RecoverySeen $run 'loaded' 'riderMount') (Get-RecoverySeen $run 'woke-again' 'riderMount') 'The companion after the second rest'
        Assert-RecoveryAlive $run (Get-RecoverySeen $run 'end' 'riderMount') 'riderMount' 'The companion at the end'
        $rank = (Get-KmcPlanRow $run 'end').result.rank; Assert-RecoveryRank $run $rank 'rider' ([string]$pick.mountId) 'The end'; Assert-RecoveryGrades (Get-RecoverySeen $run 'end' 'rider') (Get-RecoverySeen $run 'end' 'riderMount') 'The pair at the end'; Assert-RecoverySameRank (Get-KmcPlanRow $run 'loaded').result.rank $rank 'The time in the loaded game'; Assert-RecoverySettled $rank (Get-RecoverySeen $run 'end' 'riderMount') 'The companion at the end'
        foreach ($unit in 'riderMount','ownerMount') { Assert-RecoverySameAnimal (Get-RecoverySeen $run 'loaded' $unit) (Get-RecoverySeen $run 'end' $unit) "$unit at the end" }
    }
    Step 'ridden after each rest' {
        $pairs = @(foreach ($name in 'up','up-again') { $r = (Get-KmcPlanRow $run $name).result; Assert-KmcPlanMountRecord $r.pair ([string]$pick.riderId) ([string]$pick.mountId); if ($r.held -ne $true) { throw "The ride of $name did not last." }; [string]$r.pair.id })
        if ($pairs[0] -ceq $pairs[1]) { throw 'The second ride is the pair that died.' }
        foreach ($name in 'off','off-again') { $down = (Get-KmcPlanRow $run $name).result; if ($down.dismounted -ne $true) { throw "Nobody got off in $name." }
            # The mod lets the pair go by itself, in a moment: at most the one pair was left in the first frame in which nobody rode, and a second later nothing.
            $gone = Get-KmcPlanField $down 'letGo'; if ($gone -isnot [pscustomobject] -or @('owned','frames','off','free','settled' | Where-Object { -not (Test-KmcPlanInteger (Get-KmcPlanField $gone $_)) }).Count -or -not (Test-RecoveryNumber (Get-KmcPlanField $gone 'seconds'))) { throw "Nothing says when the pair of $name was let go." }
            $own = Get-KmcPlanRow $run $name; if ($gone.off -lt $own.f -or $gone.free -lt $gone.off -or $gone.settled -lt $gone.off -or $gone.free -gt $own.done.f -or $gone.settled -gt $own.done.f -or $gone.frames -ne $gone.free - $gone.off) { throw "The times of $name contradict each other: off $($gone.off), free $($gone.free), settled $($gone.settled), $($gone.frames) frames, in a step from $($own.f) to $($own.done.f)." }
            if ($gone.owned -notin 0, 1 -or $gone.frames -lt $gone.owned -or ($gone.owned -eq 0 -and $gone.frames -ne 0) -or $gone.seconds -lt 0 -or $gone.seconds -gt 1) { throw "The pair of $name was not let go at once: $($gone.owned) left, $($gone.frames) frames, $($gone.seconds) s." } }
    }
    Step 'the end as the run wrote it down' {
        $last = Get-KmcPlanField (Get-KmcPlanField $b 'final') 'state'; $row = Get-KmcPlanRow $run 'end'; Assert-KmcRecoverySnapshot $last $row.result.life 'The end of the run'
        if ($last.frame -lt (Get-RecoverySeen $run 'end' 'riderMount').frame -or $last.inCombat -ne $false) { throw 'The end of the run is not of after its last look, or was in a fight.' }
    }
    Step 'every look of the run agrees with every other' { Assert-RecoveryWhole $run }
    if ($failures.Count) { throw ('Recovery load evidence failed ' + $failures.Count + ' check(s): ' + ($failures -join ' || ')) }
    return $passed.ToArray()
}
# The mark by which a rest brings a companion back. Over a load an animal keeps the number that it has. A save from before the repair has none on any of Mounted
# Combat's own animals, and each of those gets exactly one; a save in which one of them has it is no such save. For every run that loads a recovery save.
function Assert-KmcRecoveryMarks($Lives, $Run) {
    $own = '4016c7db400ab721ff125aef9e65e202','b7a14f25d3c94e0d8e6f1a2c5d90e431'; $older = -not @('riderMount','ownerMount' | Where-Object { $one = Get-KmcPlanField $Lives $_; [string](Get-KmcPlanField $one 'blueprint') -cin $own -and (Get-KmcPlanField $one 'resurrectOnRest') -ne 0 }).Count
    foreach ($unit in 'riderMount','ownerMount') {
        $at = Get-RecoveryLife $Lives $unit 'The save'; $is = Get-RecoverySeen $Run 'loaded' $unit
        $due = $(if ($older -and [string]$at.blueprint -cin $own) { 1 } else { $at.resurrectOnRest }); if ($is.resurrectOnRest -ne $due) { throw "The loaded $unit has the mark $($is.resurrectOnRest) times, not ${due}: it was saved with $($at.resurrectOnRest)." }
    }
}
# Against the record of the save itself: the loaded companion is the saved one, with all it is, has and wears, and as dead or alive.
function Assert-KmcRecoveryCold($Request, $Cold, $ProducerFixture) {
    $saved = $ProducerFixture.plan.steps[-1]; $pick = $Request.bearBoarCold
    if ([string]$saved.do -cne 'save' -or [string]$saved.result.saved.riderId -cne [string]$pick.riderId -or [string]$saved.result.saved.mountId -cne [string]$pick.mountId -or
        [string]$saved.result.saved.manual.sha256 -cne [string]$Request.cavalierCold.manual.sha256) { throw 'The recovery load was not told the pair and Manual its save run recorded.' }
    $run = Get-KmcRecoveryColdRun $Request $Cold
    # The rank as the writer last had it: after its retraining, or after the levels its rider gained. A writer of an older build recorded none.
    $made = @($ProducerFixture.plan.steps | Where-Object { [string]$_.do -ceq 'retrain' }); $actors = Get-KmcPlanField $ProducerFixture.plan 'actors'; $ranks = @(if ($actors) { Get-KmcPlanField (Get-KmcPlanField $actors 'rider') 'ranks' }) | Where-Object { $null -ne $_ }
    $old = $(if ($made.Count) { Get-KmcPlanField $made[-1].result 'rankAfter' } elseif ($ranks) { @($ranks)[-1] }); $new = (Get-KmcPlanRow $run 'loaded').result.rank
    if ($made.Count -and $null -eq $old) { throw 'The writer does not say what rank its retraining gave.' }
    if ($null -ne $old) { Assert-RecoverySameRank $old $new 'The load' }
    Assert-KmcRecoveryMarks $saved.result.lives $run
    foreach ($unit in 'riderMount','ownerMount') {
        $at = Get-RecoveryLife $saved.result.lives $unit 'The save'; $is = Get-RecoverySeen $run 'loaded' $unit
        Assert-RecoverySameAnimal $at $is "The loaded $unit"
    }
    # And everybody in the save: as alive, as hurt and with the same mind.
    foreach ($unit in $run.party) { $at = Get-RecoveryLife $saved.result.lives $unit 'The save'; $is = Get-RecoverySeen $run 'loaded' $unit
        foreach ($field in 'id','life','conscious','dead','finallyDead','hp','damage','ai') { if ([string]$at.$field -cne [string]$is.$field) { throw "The loaded $unit has $field $($is.$field), saved was $($at.$field)." } }
    }
}
