# The two paid sources belong to the same durable encounter. The calm OWN
# and Lion records never take this branch, even if a record claims combat.
function Assert-KmcPaidFields($Row, [string[]]$Names, [string]$Type) {
    if ($Row -isnot [pscustomobject]) { throw 'Missing paid encounter record.' }
    foreach ($name in $Names) {
        $x = $Row.$name
        if (($Type -eq 'id' -and ($x -isnot [string] -or [string]::IsNullOrWhiteSpace($x))) -or
            ($Type -eq 'int' -and !(Test-KmcPlanInteger $x)) -or ($Type -eq 'bool' -and $x -isnot [bool])) {
            throw "Malformed paid encounter field $name."
        }
    }
}

function Assert-KmcPaidState($S, $Manual, [string]$Producer, [string]$Foe, [switch]$Loaded, [switch]$Ended, [switch]$Quiet) {
    Assert-KmcPaidFields $S @('inCombat','peaceful','alive','inFight') bool
    Assert-KmcPaidFields $S @('campaign','area','hostile','blueprint','group','faction') id
    Assert-KmcPaidFields $S @('rawMarks','markCount','frame') int
    # Quiet: the Challenges stand, and nobody fights yet.
    $active = !$Ended
    $fight = $active -and !$Quiet
    $marks = 2 * [int]$active
    $clock = Get-KmcOwnNumber $S.gameSeconds 'paid encounter clock'
    if ($S.frame -le 0 -or $clock -le 0 -or [double]::IsNaN($clock) -or [double]::IsInfinity($clock) -or
        $S.campaign -cne $Manual.gameId -or $S.area -cne $Manual.area -or $S.hostile -cne $Foe -or
        $S.blueprint -cne 'e7aa96d15a45238438ae4cfb476f6bb9' -or $S.group -cne ("KMC.RuntimeHostile." + $Producer) -or
        $S.faction -cnotmatch '^[a-f0-9]{32}\z' -or $S.peaceful -ne [bool]$Quiet -or $S.inCombat -ne $fight -or
        $S.alive -ne $active -or $S.inFight -ne $fight -or $S.markCount -ne $marks -or $S.rawMarks -ne $marks -or
        $S.holders -isnot [array] -or $S.holders.Count -ne 2 -or $S.units -isnot [array]) { throw 'Paid encounter or fight identity changed.' }
    $ids = @($Foe)
    foreach ($i in 0,1) {
        $h = $S.holders[$i]
        Assert-KmcPaidFields $h @('id','pet','master') id
        Assert-KmcPaidFields $h @('level','petLevel','rank','ownedPets') int
        Assert-KmcPaidFields $h @('petBlueprint') id
        Assert-KmcPaidFields $h @('combat','bound','canReplace') bool
        Assert-KmcPaidFields $h.pool @('marks','resourceMax','resourceLeft','featureCount','abilities') int
        Assert-KmcPaidFields $h.pool @('feature') bool
        $ids += $h.id,$h.pet
        $maximum = @(7,2)[$i]
        if ($h.level -ne @(20,5)[$i] -or $h.petLevel -ne @(16,5)[$i] -or $h.rank -ne $h.level -or
            $h.petBlueprint -cne '4016c7db400ab721ff125aef9e65e202' -or $h.ownedPets -ne 1 -or $h.master -cne $h.id -or
            (Get-KmcOwnUnit $S $h.id 'caster').pet -cne $h.pet -or (Get-KmcOwnUnit $S $h.pet 'animal').master -cne $h.id -or
            !$h.pool.feature -or $h.pool.featureCount -ne 1 -or $h.pool.abilities -ne 1 -or
            $h.pool.resourceMax -ne $maximum -or $h.pool.resourceLeft -ne $maximum - 1 -or
            $h.pool.marks -ne $marks -or $h.combat -ne $fight -or $h.bound -ne $active) { throw 'Wrong paid Challenge, animal or uses.' }
        if ($active) {
            Assert-KmcPaidFields $h @('source','ability','cast','refusal') id
            Assert-KmcPaidFields $h @('continuation') int
            Assert-KmcPaidFields $h @('restored') bool
            if ($h.cast -cnotmatch '^[a-f0-9]{32}\z' -or $h.cast -ceq ('0'*32) -or $h.continuation -ne 0 -or
                $h.restored -ne [bool]$Loaded -or $h.source -cne '70ed298ac35cf7ea1aab9a0f9a3d4816' -or $h.ability -cne 'baafaf605cf7ae6d09d4f054690406c5' -or
                $h.refusal -cne 'MarkAlreadyActive' -or $h.canReplace) { throw 'Wrong Challenge source or replacement admitted.' }
        } elseif ($null -ne $h.source -or $null -ne $h.cast -or $null -ne $h.ability -or $null -ne $h.continuation -or $null -ne $h.restored) {
            throw "Expired Challenge retained its source ($($h.source) $($h.cast) $($h.ability) $($h.continuation) $($h.restored))."
        }
        if ($Loaded) {
            $e = $h.effects
            Assert-KmcPaidFields $e @('control','weapon') id
            foreach ($name in 'errors','damage','marked','unmarked') { if ($e.$name -isnot [array]) { throw 'Missing native mark effect observation.' } }
            if ($e.errors.Count -or $e.marked.Count -or $e.damage.Count -ne [int]$active -or $e.unmarked.Count -ne [int]$active -or
                ($active -and (!(Test-KmcPlanInteger $e.damage[0]) -or $e.damage[0] -ne $h.level -or
                    !(Test-KmcPlanInteger $e.unmarked[0]) -or $e.unmarked[0] -ne -2))) { throw 'The native rule terms do not match the paid source.' }
        }
    }
    if (@($ids | Sort-Object -Unique).Count -ne 5 -or ($active -and $S.holders[0].cast -ceq $S.holders[1].cast) -or
        $S.pairs[0].rider -cne $S.holders[0].id -or $S.pairs[0].mount -cne $S.holders[0].pet) { throw 'A second source or riding pair was substituted.' }
    [void](Assert-KmcOwnPair $S 'the paid combat pair' $S.pairs[0] -Seated)
}

function Assert-KmcSamePaid($A,$B,[switch]$Ended) {
    foreach ($key in 'campaign','area','hostile','group','faction','blueprint') { if ($A.$key -cne $B.$key) { throw "Changed paid fight $key." } }
    [void](Assert-KmcOwnPair $B 'the same level 20 pair' $A.pairs[0] -Seated)
    foreach ($i in 0,1) {
        $a1 = $A.holders[$i]; $b1 = $B.holders[$i]
        foreach ($key in 'id','pet','master','level','petLevel') { if ($a1.$key -cne $b1.$key) { throw "A different holder or companion ($key)." } }
        if (!$Ended -and $a1.cast -cne $b1.cast) { throw 'The native mark was replaced.' }
    }
}

function Assert-KmcPaidCommand($Run, [string]$Step, [string]$Who, [switch]$Quiet) {
    $ability = 'CavalierChallengeAbility:baafaf605cf7ae6d09d4f054690406c5'
    $mark = 'CavalierChallengeBuff:70ed298ac35cf7ea1aab9a0f9a3d4816'
    $r = (Get-KmcPlanRow $Run $Step).result
    Assert-KmcPaidFields $r @('acted') bool
    # The mounted rider clicks the target. The second Cavalier gives the
    # native order on foot, without the mounted ability handler.
    if (($Who -ceq 'rider' -and ($Step -cne 'paid-rider' -or (Get-KmcPlanField $r 'clicked') -isnot [bool] -or !$r.clicked)) -or
        ($Who -ceq 'second' -and ($Step -cne 'paid-second' -or $null -ne $r.PSObject.Properties['clicked'])) -or
        $Who -cnotin 'rider','second') { throw "$Step wrong delivery route." }
    Assert-KmcPaidFields $r @('ability','result','action') id
    if (!(Test-KmcPlanInteger $r.command) -or $r.command -le 0 -or !$r.acted -or
        $r.action -cne 'Swift' -or $r.ability -cne $ability -or $r.result -cne 'Success') { throw "$Step missing paid command." }
    $commands = @(Get-KmcPlanEvents $Run $Step 'command' | Where-Object {
        $_.command -eq $r.command -or ($_.unit -ceq $Who -and $_.ability -ceq $ability)
    } | Sort-Object n)
    if ($commands.Count -ne 3 -or ($commands.phase -join '/') -cne 'start/act/end') { throw "$Step missing single paid command." }
    foreach ($c in $commands) {
        Assert-KmcPaidFields $c @('command','n') int
        Assert-KmcPaidFields $c @('unit','type','action','ability','to','result') id
        Assert-KmcPaidFields $c @('free') bool
        if ($c.command -ne $r.command -or $c.unit -cne $Who -or $c.type -cne 'UnitUseAbility' -or
            $c.ability -cne $ability -or $c.action -cne 'Swift' -or $c.to -cne 't-kept' -or $c.free -or
            ($c.phase -cne 'start' -and $c.result -cne 'Success')) { throw "$Step crossed or free paid command." }
    }
    $act = $commands[1]
    # The game charges actions only to a unit in a fight. At peace the use alone is paid.
    if ($act.paid -isnot [array] -or $act.paid.Count -ne 3) { throw "$Step missing Swift debit." }
    if ($Quiet) { foreach ($x in $act.paid) { if ((Get-KmcOwnNumber $x 'action at peace') -ne 0) { throw "$Step paid an action at peace." } } }
    else {
        if ((Get-KmcOwnNumber $act.paid[2] 'Swift debit') -le 0) { throw "$Step missing Swift debit." }
        Assert-KmcPlanCost $Run $Step $Who 2
    }
    $added = @(Get-KmcPlanEvents $Run $Step 'buff+' | Where-Object { $_.buff -clike 'CavalierChallengeBuff:*' })
    if ($added.Count -ne 1 -or $added[0].buff -cne $mark -or $added[0].caster -cne $Who -or
        $added[0].unit -cne 't-kept' -or $added[0].source -cne $ability -or $null -ne $added[0].seconds -or
        !(Test-KmcPlanInteger $added[0].n) -or $added[0].n -le $commands[0].n) { throw "$Step missing Challenge delivery." }
}

function Assert-KmcPaidWriter($Request, $Fixture, $Plan, $Run, $Result) {
    $quiet = Test-KmcQuietMark $Request.runId
    if ($Request.scenario -cne 'cavalier-plan' -or !(Test-KmcMarkWriter $Request.runId) -or $Run.plan.name -cne $(if ($quiet) { 'peace-mark' } else { 'mark-save' }) -or
        ($null -ne $Plan.PSObject.Properties['peace']) -ne $quiet -or $Result.permission -isnot [bool] -or !$Result.permission -or
        $Fixture.foe.id -cne $Run.units.'t-kept'.id -or $Fixture.foe.blueprint -cne $Result.atSave.blueprint) { throw 'No admitted paid encounter writer.' }
    foreach ($s in $Result.atSave,$Result.committed) {
        Assert-KmcPaidState $s $Request.cavalierCold.manual $Request.runId $Fixture.foe.id -Quiet:$quiet
        if ($s.holders[0].id -cne $Run.units.rider.id -or $s.holders[1].id -cne $Run.units.second.id -or
            $s.holders[0].pet -cne $Run.units.riderMount.id -or $s.holders[1].pet -cne $Run.units.secondMount.id) { throw 'The paid plan used other actors.' }
    }
    Assert-KmcSamePaid $Result.atSave $Result.committed
    if ($quiet) { Assert-KmcPartyPeace $Plan.peace }
}

function Assert-KmcPaidCold($Request, $Cold) {
    $c = $Request.cavalierCold; $p = $Cold.party; $quiet = Test-KmcQuietMark $Request.runId
    if ($Request.scenario -cne 'cavalier-own-cold' -or !(Test-KmcMarkReload $Request.runId) -or
        !(Test-KmcOwnPair $Request.runId $c.producerRunId) -or $p.hostile -cne $c.chargeTargetId -or
        @('peace','released','joined' | Where-Object { ($null -ne $p.PSObject.Properties[$_]) -ne $quiet }).Count) { throw 'Unbound paid reload.' }
    $saved = Get-KmcOwnNumber $p.savedGameSeconds 'saved combat time'
    $first = Get-KmcOwnNumber $p.first.gameSeconds 'first combat time'
    if ($first -lt $saved - 0.001 -or $first -gt $saved + 2 -or $p.closed -isnot [array] -or $p.closed.Count -ne 2 -or
        !(Test-KmcPlanInteger $p.deathFrame) -or $p.dead -isnot [bool] -or !$p.dead) { throw 'Missing clock or expiry evidence.' }
    foreach ($name in @('settled','later') + @(if ($quiet) { 'joined' }) + 'final') {
        $s = $p.$name
        Assert-KmcPaidState $s $c.manual $c.producerRunId $p.hostile -Loaded -Ended:($name -eq 'final') -Quiet:($quiet -and $name -cin 'settled','later')
        Assert-KmcSamePaid $p.settled $s -Ended:($name -eq 'final')
        foreach ($h in $s.holders) { if ($h.effects.control -cne $c.mainId) { throw 'Wrong unmarked control.' } }
    }
    if ($p.settled.gameSeconds -lt $first -or $p.later.gameSeconds -lt $p.settled.gameSeconds + 2.999 -or
        $p.final.gameSeconds -lt $p.later.gameSeconds -or $p.later.frame -le $p.settled.frame -or
        $p.deathFrame -lt $p.later.frame -or $p.final.frame -lt $p.deathFrame + 10) { throw 'No stable live and expired combat intervals.' }
    if ($quiet) {
        # Held from before the load, released once, and only then did the game start the fight.
        Assert-KmcPartyPeace $p.peace
        if (!(Test-KmcPlanInteger $p.released) -or $p.released -lt $p.later.frame -or $p.joined.frame -le $p.released -or
            $p.joined.gameSeconds -lt $p.later.gameSeconds -or $p.deathFrame -lt $p.joined.frame -or $p.final.gameSeconds -lt $p.joined.gameSeconds) {
            throw 'The fight did not follow the release of the loaded peace.'
        }
    }
    foreach ($h in $p.settled.holders) {
        $ends = @($p.closed | Where-Object { $_.id -ceq $h.id })
        if ($ends.Count -ne 1 -or $ends[0].target -cne $p.hostile -or $ends[0].reason -cnotin 'TargetDead','TargetUnconscious','CombatEnded' -or
            !(Test-KmcPlanInteger $ends[0].frame) -or $ends[0].frame -lt $p.deathFrame -or $ends[0].frame -gt $p.final.frame) {
            throw 'Each paid source must close once after the disposable foe falls.'
        }
    }
}

function Assert-KmcPaidLineage($Request,$Cold,$Producer,$Witness) {
    Assert-KmcPaidCold $Request $Cold
    $c = $Request.cavalierCold; $p = $Cold.party
    $step = @($Producer.plan.steps | Where-Object { $_.do -ceq 'save' })
    if ($step.Count -ne 1 -or $Producer.runId -cne $c.producerRunId -or $Producer.foe.id -cne $p.hostile -or
        $c.manual.sha256 -cnotmatch '^[a-f0-9]{64}\z' -or $c.manual.sha256 -cne $Producer.checkpoint.manual.sha256 -or
        $null -eq $Witness -or $Witness.writerProcess -eq $Witness.readerProcess) { throw 'Missing or crossed mark checkpoint.' }
    Assert-KmcOwnLoader $Witness.writer $Request $Producer.runId 'cavalier-plan' $Witness.writerProcess $false
    Assert-KmcOwnLoader $Witness.reader $Request $Request.runId $Request.scenario $Witness.readerProcess $false
    $at = $step[0].result.atSave; $done = $step[0].result.committed
    foreach ($s in $at,$done) {
        Assert-KmcPaidState $s $c.manual $c.producerRunId $p.hostile -Quiet:(Test-KmcQuietMark $Request.runId)
        Assert-KmcSamePaid $s $p.settled
    }
    if ($p.savedGameSeconds -lt $at.gameSeconds - 0.001 -or $p.savedGameSeconds -gt $done.gameSeconds + 0.001) { throw 'No matching combat save clock.' }
}
