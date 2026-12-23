# Synthetic event streams only. No game inputs or action resources are touched.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/CrowdedEncounter.ps1')

function New-Encounter([string]$Case='press', [string]$Angle='A', [switch]$Foot) {
    $list = [Collections.Generic.List[object]]::new()
    $events = @()
    $departure = $Case -cin 'rest','inside','step','spent','exit'
    $left = if ($Case -ceq 'spent') { 0 } else { 1 }
    $ready = $true
    $step = $order = $carrier = $move = $sent = $paid = 0
    $gen=2
    $selected=$null
    $intents=$ordinary=0
    $x = 1.60
    $f = 10
    $held = $false
    $idle = $false
    function Sample($Kind, $Extra=@{}) {
        $w = @{ valid=$true; f=$f; mode=$(if ($Case -ceq 'retry') { 'RT' } else { 'TB' }); scene='fixed'; angle=$Angle; display='verified'
            fixture='minimal'; pf2=($Case -ceq 'retry'); operator='local'; source='hardware'; edge=$null; press="$Angle-$Foot" }
        $row = @{ n=$list.Count+1; f=$f; kind=$Kind; tick=$true; sim=$false; eventCount=$events.Count
            generation=$gen; selected=$selected; proposals=0; admissions=0; pointerDispatch=17; frame=$f
            override=$false; proof=0; proofFrame=0; proofTarget=$null; proofTurn=0; dispatch=0; route=$null
            provoked=0; forced=0; commandsEmpty=$idle; reactionsEmpty=$true; horseSlot=0; ready=$true; remembers=$true
            slotActor='h'; stepActor='h'; stepSelected=($Case -ceq 'step'); stepLimit=1.524
            timeMoved=$ordinary+$step; stepTime=$step; exactMovement=($move -ne 0)
            turn=2; actor='r'; owner=$(if ($order) { 'r' }); victim=$(if ($order) { if ($departure) { 'pursued' } else { 't' } })
            rider=@($x,1,0); horse=@($x,0,0); target=@(0,0,0)
            victimKey=$(if ($order) { if ($departure) { 'other' } else { 'foe' } })
            shifted=$true; firstInRange=$true; directSight=$true; standard=$paid; horseStandard=0; mountSent=0
            gate='OutsideNativeDistance'; firstMinimum=2; firstAdapter='enabled'; strikeGate='Admitted'; movement=@(0,$ordinary,0,$step)
            standardSlot=$order; onFootTarget='t'; order=$(if ($Foot) { 0 } else { $order }); carrier=$carrier
            slot=$move; live=($move -ne 0); idle=$idle; witness=$w; intents=$intents; sent=$sent; auto=0
            highlight='t'; hover='t'; stored='t'; held=$held; handler=9; object=11; point=@(0,0,0)
            handlerType='Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler'; threatRider=$ready; threatHorse=$true; left=$left }
        foreach ($key in $Extra.Keys) { $row[$key]=$Extra[$key] }
        if ($Extra.ContainsKey("edge")) { $row.witness.edge = $Extra.edge }
        $list.Add($row)
    }
    function Boundary($Kind,$Id,$Goal,$Result) {
        Sample $Kind @{ move=$Id; command=$Id; destination=@($Goal,0,0); by='h'; executor='h'
            owned=$true; finished=($Kind -ceq 'end'); result=$Result; stoppedInRange=$false }
    }
    Sample armed
    Sample enter
    if (!$departure) {
        Sample prediction @{ exact=$true; by='r'; to='t' }
        $held=$true
        Sample leave @{ edge='down' }
        $f++
        Sample enter
        Sample native @{ context=2; selection=42; ignored=$false; by='r'; to='t' }
        Sample paired @{ ignored=$false }
        Sample ignore @{ ignored=$false }
        Sample dispatch @{ simulate=$false; muteEvents=$false; button=0; to='t' }
        Sample handler @{ simulate=$false; muteEvents=$false; to='t' }
        if (!$Foot -and $Case -ceq 'press') {
            $gen++
            $selected='t'
            $intents=1
            Sample intent @{ phase='begin'; by='r'; to='t'; reason=$null }
        }
        $sent=1
        $order=14
        if ($selected) { Sample intent @{ phase='dispatch'; by='r'; to='t'; reason=$null } }
        Sample handled @{ accepted=$true }
        Sample dispatched @{ accepted=$true }
        $held=$false
        Sample leave @{ edge='up' }
        $f++
        Sample enter
    }
    if ($Case -ceq 'retry') {
        $carrier=15
        Boundary run 15 2.1 None
        $move=15
        Boundary ran 15 2.1 None
        $move=0
        Boundary end 15 2.1 Fail
        $carrier=16
        Boundary run 16 2.6 None
        $move=16
        Boundary ran 16 2.6 None
        $x=2.5
        Sample leave
        $f++
        Sample enter
        $move=0
        Boundary end 16 2.6 Success
        $carrier=0
    }
    if ($departure) {
        if ($Case -cne 'rest') {
            $order=14
            $carrier=$move=15
            Boundary ran 15 2.15 None
            $x=2.15
            $ready=($Case -ceq 'inside')
            if ($Case -ceq 'step') { $step=.55 } else { $ordinary=1 }
            Sample crossing
            if ($Case -ceq 'exit') {
                Sample request-start @{ by='t'; to='r'; request=1 }
                $events=@(@{n=1;f=$f;step='move'; k='aoo'; unit='foe'; to='rider'; left=1})
                $left=0
                Sample request @{ by='t'; to='r'; request=1; accepted=$true; before=1; after=0; veto='-' }
                $events+=@(
                    @{n=2;step='move'; k='command'; unit='foe'; to='rider'; type='UnitAttackOfOpportunity'; phase='start'; command=23}
                    @{n=3;step='move'; k='weapon'; by='foe'; attack=14; weapon='Gore'}
                    @{n=4;step='move'; k='roll'; by='foe'; to='rider'; id=15; attack=14; result='Miss'}
                    @{n=5;step='move'; k='attack'; by='foe'; to='rider'; order=23; id=14; roll=15; weapon='Gore'; opportunity=$true; standing=@{foe=@(2,0,0,0,0,0)}}
                    @{n=6;step='move'; k='command'; unit='foe'; to='rider'; type='UnitAttackOfOpportunity'; phase='act'; command=23; result='Success'}
                    @{n=7;step='move'; k='command'; unit='foe'; to='rider'; type='UnitAttackOfOpportunity'; phase='end'; command=23; result='Success'}
                )
            }
            $move=0
            Boundary end 15 2.15 Success
            $carrier=0
            if ($Case -ceq 'exit') {
                $events+=@(
                    @{n=8; f=$f; step='move'; turn=@(1,'rider',0); k='command'; unit='rider'; phase='start'; command=14}
                    @{n=9; f=$f; step='move'; k='attack'; id=31; order=14; by='rider'; to='other'; opportunity=$false; charge=$false}
                    @{n=10; f=$f; step='move'; k='command'; unit='rider'; command=14; phase='act'; action='Standard'
                        result='Success'; paid=@(6,0,0); to='other'}
                )
                Sample paying @{ command=14; by='r' }
                $paid=6
                Sample paid @{ command=14; by='r' }
            }
            $order=0
        }
    } else {
        $events=@(
            @{n=1; t=1; f=11; k='command'; unit='rider'; phase='start'; command=14; type='MountedPairAttackCommand'}
            @{n=2; f=$f; k='attack'; id=31; order=14; by='rider'; to='foe'; opportunity=$false; charge=$false}
            @{n=3; t=2; attackAge=0; type='MountedPairAttackCommand'; f=$f; k='command'; unit='rider'; command=14; phase='act'; action='Standard'; result='Success'; paid=@(6,0,0); to='foe'}
        )
        Sample paying @{ command=14; by='r' }
        $paid=6
        Sample paid @{ command=14; by='r' }
        $order=0
        if ($selected) {
            Sample intent @{ phase='terminal'; by='r'; to='t'; reason='native actor resources exhausted' }
            $selected=$null
            $gen++
        }
    }
    $idle=$true
    Sample leave
    foreach ($i in 1,2) { $f++; Sample enter; Sample leave }
    @{rows=$list.ToArray(); complete=$true; firstEvent=0; recovery=($Case -ceq 'retry'); rider='r'; mount='h'; foe='t'; riderKey='rider'; horseKey='horse'
      requestCoverage=$departure; roster=@(@{id='t';key='foe'},@{id='pursued';key='other'},@{id='r';key='rider'},@{id='h';key='horse'})
      foeKey='foe'; error=$null; events=$events; mounted=(!$Foot); reaction=$departure} | ConvertTo-Json -Depth 12 | ConvertFrom-Json
}

function Reject-Encounter($Case, $Change, $Expected) {
    $t=New-Encounter $Case
    $r=$t.rows
    & $Change
    try {
        if ($Case -ceq 'retry') { [void](Get-KmcEncounterRecovery $t) }
        elseif ($Case -ceq 'press') { [void](Get-KmcEncounterPress $t) }
        else { [void](Get-KmcEncounterDeparture $t move $Case) }
    } catch {
        if ($_.Exception.Message -notmatch $Expected) { throw }
        Write-Output "PASS reject $Case $Expected"
        return
    }
    throw "Accepted $Case $Change"
}

$t=New-Encounter
if ((Get-KmcEncounterPress $t).outcome -cne 'paid') { throw 'No paid press' }
foreach ($s in $t.rows) { $s.stored='other'; if ($s.kind -cin 'handler','dispatch') { $s.to='other' } }
if ((Get-KmcEncounterPress $t).outcome -cne 'wrong-target') { throw 'Not distinguished' }
# The paired guard can refuse stored B before the handler runs.
$t.events=@()
$t.rows=@($t.rows | Where-Object { $_.kind -cnotin 'handler','handled','paying','paid','intent' })
$n=0
foreach ($s in $t.rows) {
    $s.n=++$n; $s.eventCount=0; $s.selected=$null; $s.generation=2; $s.sent=$s.intents=$s.order=$s.standardSlot=$s.standard=0
    if ($s.kind -ceq 'dispatched') { $s.accepted=$false }
}
if ((Get-KmcEncounterPress $t).outcome -cne 'wrong-target') { throw 'Lost blocked dispatch' }
foreach ($debt in 0,6) {
    $t=New-Encounter
    $t.events=@()
    $t.rows=@($t.rows | Where-Object { $_.kind -cnotin 'dispatch','handler','handled','dispatched','paying','paid','intent' })
    $n=0
    foreach ($s in $t.rows) {
        $s.n=++$n; $s.eventCount=0; $s.selected=$null; $s.generation=2; $s.sent=$s.intents=$s.order=$s.standardSlot=0; $s.standard=$debt
        if ($s.kind -cin 'paired','ignore') { $s.ignored=$true }
    }
    $expected = if ($debt) { 'spent' } else { 'rejected' }
    if ((Get-KmcEncounterPress $t).outcome -cne $expected) { throw 'Wrong refusal' }
}
$controls = foreach ($angle in 'A','B') {
    @{ scene='fixed'; angle=$angle; rider='r'; foe='t'; foeKey='foe'; result=@{ inputKind='assigned'; turnBased=$true; ignored=$false
        preview=@{highlighted='t'; target='t'; executor='r'; events=1; conflict=$false}
        assignedTarget='t'; routed='t'; intentStarts=1 } }
}
$two=@((New-Encounter press A),(New-Encounter press B))
$foot=@((New-Encounter press A -Foot),(New-Encounter press B -Foot))
[void](Assert-KmcEncounterComparison $two $controls $foot)
foreach ($obs in $two[1],$foot[1]) {
    $obs.foeKey='other'
    $obs.events[1].to=$obs.events[2].to='other'
    foreach ($s in $obs.rows) { if ($s.victimKey) { $s.victimKey='other' } }
}
$controls[1].foeKey='other'
try {
    [void](Assert-KmcEncounterComparison $two $controls $foot)
    throw 'Compared different opponents'
} catch {
    if ($_.Exception.Message -notmatch 'mismatched observation') { throw }
}
Write-Output 'PASS reject different opponents between angles'
Write-Output 'PASS paid, wrong target, spent, rejected, two angles and foot/assigned controls'
Reject-Encounter press { $r[8].simulate=$true } 'Substituted'
Reject-Encounter press { $r[3].witness.source='assigned' } 'physical edge'
Reject-Encounter press { $r[9].handler=12 } 'Substituted'
Reject-Encounter press { $r[-1].idle=$false } 'quiet frames'
Reject-Encounter press { $r[5].sim=$true } 'simulated'
Reject-Encounter press { $r[4].witness.valid=$false } 'fixture'
Reject-Encounter press { $r[2].exact=$false } 'prediction'

$proof = Get-KmcEncounterRecovery (New-Encounter retry)
if ($proof.attempts.Count -ne 2 -or $proof.attempts[0].travel -ne 0 -or $proof.attempts[1].travel -lt .8) { throw 'Retry' }
Write-Output 'PASS stationary failure then separate successful move'
Reject-Encounter retry { $r[17].owned=$false } 'Foreign carrier'
Reject-Encounter retry { $r[16].kind='run' } 'overlapping'
Reject-Encounter retry { $r[16].kind='lost'; $r[16].move=0 } 'Lost admitted slot'
Reject-Encounter retry { $r[-2].horse[0]=3 } 'Unowned travel'
Reject-Encounter retry { $r[15].horse[0]=1.8 } 'Partial failure'
Reject-Encounter retry { $r[-2].standard=7 } 'debit'
Reject-Encounter retry { $t.events[2].command=17 } 'paid rider act'
Reject-Encounter retry { $t.events += $t.events[1].PSObject.Copy(); $t.events[3].n=4
    foreach ($s in $r) { if ($s.eventCount) { $s.eventCount=4 } } } 'duplicate attack'
foreach ($case in 'rest','inside','step','spent','exit') {
    $result=Get-KmcEncounterDeparture (New-Encounter $case) move $case
    if (($null -ne $result.answer) -ne ($case -ceq 'exit')) { throw 'Departure' }
    Write-Output "PASS $case"
}
Reject-Encounter exit { $r[5].by='r' } 'Foreign or unbound'
Reject-Encounter exit { $r[5].after=1 } 'Foreign or unbound'
Reject-Encounter exit { $r[2].slot=9 } 'Foreign departure'
Reject-Encounter exit { $r[-1].left=1 } 'replenishment'
Reject-Encounter step { $r[3].movement[3]=0 } 'crossing'
Reject-Encounter exit { $t.events[4].opportunity=$false } 'ambiguous reaction'
Reject-Encounter retry { $r[-1].horseStandard=6 } 'recovery debit'
Reject-Encounter retry { $r[-1].movement[1]=2 } 'recovery debit'
Reject-Encounter retry { $r[-1].witness.pf2=$false } 'fixture'
Reject-Encounter inside { foreach ($s in $r) { $s.horse[0]=1.6 } } 'missing departure'
Reject-Encounter press { $t.events[2].paid[0]=1 } 'Standard price'
Reject-Encounter press { $r[-1].mountSent=2 } 'secondary dispatch'
Reject-Encounter exit { $t.events[8].to='foe' } 'ordinary rider rule'
Reject-Encounter retry { foreach ($s in $r) { $s.shifted=$false } } 'recovery gates'

# One fresh press after legal spending. The controller fixture exercises both
# target choices. Here only the current observation is in scope.
function New-SpentEncounter {
    $trace=New-Encounter
    $trace.events=@()
    $trace.rows=@($trace.rows | Where-Object {
        $_.kind -cnotin 'paying','paid' -and !($_.kind -ceq 'intent' -and $_.phase -ceq 'dispatch')
    })
    $n=0
    foreach ($s in $trace.rows) {
        $s.n=++$n
        $s.standard=6
        $s.movement[1]=2.056137
        $s.sent=$s.eventCount=$s.order=$s.standardSlot=0
        $s.owner=$s.victim=$s.victimKey=$s.gate=$s.strikeGate=$null
    }
    $trace
}

function Assert-PressOutcome($Trace, $Expected, [bool]$Paid=$false, [bool]$Qualified=$false) {
    $readout=Get-KmcEncounterPress $Trace
    if ($readout.outcome -cne $Expected -or $readout.riderPaid -ne $Paid -or $readout.qualified -ne $Qualified) {
        throw "Expected $Expected with paid=$Paid, qualified=$Qualified. Got $($readout | ConvertTo-Json -Depth 4 -Compress)"
    }
    Write-Output "PASS $Expected, rider paid=$Paid, qualified=$Qualified"
}

Assert-PressOutcome (New-Encounter) paid $true $true
$t=New-SpentEncounter
Assert-PressOutcome $t accepted-undispatched $false $true
$seen=Get-KmcEncounterPress $t
if (!$seen.accepted -or !$seen.settled -or $seen.generation -ne 3 -or $seen.reason -cne 'native actor resources exhausted' -or
    $seen.order -or $seen.riderRules.Count -or $seen.followUps.Count) { throw 'P1 facts' }
foreach ($variant in 'cause','actor','target','generation','counter','slot','unknown','stale') {
    $t=New-SpentEncounter
    $begin,$end=@($t.rows | Where-Object kind -eq 'intent')
    switch ($variant) {
        cause { $end.reason=$null }
        actor { $begin.by='h' }
        target { $end.to='another' }
        generation { $end.generation++ }
        counter { $t.rows[-1].sent++ }
        slot { $end.horseSlot=99 }
        unknown { $end.reason='unknown' }
        stale { $begin.generation=$end.generation=2 }
    }
    Assert-PressOutcome $t accepted-unresolved
}
$t=New-SpentEncounter
($t.rows | Where-Object kind -eq 'intent')[-1].reason='stock dispatch rejected'
Assert-PressOutcome $t admission-failed $false $true
$t=New-SpentEncounter
$t.rows[-1].proposals=1
Assert-PressOutcome $t automatic-proposal
$t=New-SpentEncounter
($t.rows | Where-Object kind -eq 'intent')[0].phase='continue'
Assert-PressOutcome $t continuation
$t=New-SpentEncounter
$t.rows=@($t.rows | Where-Object { $_.kind -cne 'intent' -or $_.phase -cne 'terminal' })
$n=0
foreach ($s in $t.rows) {
    $s.n=++$n
    if ($s.idle) { $s.idle=$false; $s.selected='t'; $s.generation=3 }
}
Assert-PressOutcome $t pending
$t=New-SpentEncounter
$t.rows[-1].movement[1]=3
Assert-PressOutcome $t payment-discrepancy

# Horse dispatch alone, and a distinct horse follow-up to the paid rider.
function New-HorseEncounter([switch]$Only) {
    $z=if ($Only) { New-SpentEncounter } else { New-Encounter }
    $stop=@($z.rows | Where-Object kind -eq 'intent')[-1]
    $sent=$stop.PSObject.Copy()
    $sent.phase='dispatch'; $sent.by='h'; $sent.reason=$null
    $sent.mountSent=1; $sent.order=$sent.horseSlot=26; $sent.owner='h'; $sent.victim='t'; $sent.victimKey='foe'
    $before=$sent.PSObject.Copy()
    $before.kind='paying'
    $before | Add-Member NoteProperty command 26
    $after=$before.PSObject.Copy()
    $after.kind='paid'; $after.horseStandard=6
    $n=$z.events.Count
    $z.events+=@(
        @{n=$n+1; f=$stop.f; k='command'; unit='horse'; phase='start'; command=26; turn=@(1,'horse',0)}
        @{n=$n+2; f=$stop.f; k='attack'; id=52; order=26; by='horse'; to='foe'; opportunity=$false; charge=$false}
        @{n=$n+3; f=$stop.f; k='command'; unit='horse'; phase='act'; action='Standard'; command=26
            result='Success'; paid=@(6,$stop.movement[1],0); to='foe'}
    )
    $before.eventCount=$after.eventCount=$z.events.Count
    $tail=@($z.rows | Where-Object { $_.n -ge $stop.n })
    foreach ($s in $tail) { $s.mountSent=1; $s.eventCount=$z.events.Count; $s.horseStandard=6 }
    $z.rows=@($z.rows | Where-Object { $_.n -lt $stop.n }) + @($sent,$before,$after) + $tail
    $n=0
    foreach ($s in $z.rows) { $s.n=++$n }
    $z
}
Assert-PressOutcome (New-HorseEncounter -Only) horse-only $false $true
Assert-PressOutcome (New-HorseEncounter) paid $true $true
$t=New-HorseEncounter
$t.events[-1].command=14
# The horse's mismatched command leaves the independently paid rider intact.
Assert-PressOutcome $t payment-discrepancy $true

# A targeting or payment discrepancy must retain the independently paid rule.
$t=New-Encounter
$t.rows[5].ignored=$true
$t.rows[5].to='pursued'
Assert-PressOutcome $t release-mismatch $true
$t=New-Encounter
$t.rows[5].selection=0
$t.rows[5].to=$null
Assert-PressOutcome $t no-release-selection $true
$t=New-Encounter
$t.rows[5].ignored=$true
Assert-PressOutcome $t unproven-override $true
foreach ($s in $t.rows[6..8]) {
    $s.admissions=1
    $s.override=$true
    $s.proof=11
    $s.proofFrame=$s.f
    $s.proofTarget='t'
    $s.proofTurn=2
    $s.dispatch=17
    $s.route=@(@(1.60,0,0),@(2,0,0))
}
Assert-PressOutcome $t paid $true $true
# AdmitInRange produces a present, empty route. A missing proof is different.
foreach ($s in $t.rows[6..8]) { $s.route=@() }
Assert-PressOutcome $t paid $true $true
$t.rows[6].route=$null
Assert-PressOutcome $t unproven-override $true
$t.rows[6].route=@()
$t.rows[8].pointerDispatch++
Assert-PressOutcome $t unproven-override $true
foreach ($kind in 'prediction','clear') {
    $t=New-Encounter
    $new=$t.rows[2].PSObject.Copy()
    $new.kind=$kind; $new.f=$t.rows[4].f; $new.to='pursued'; $new.held=$true
    $t.rows=@($t.rows[0..4])+@($new)+@($t.rows[5..($t.rows.Count-1)])
    $n=0
    foreach ($s in $t.rows) { $s.n=++$n }
    $outcome=if ($kind -ceq 'clear') { 'prediction-cleared' } else { 'prediction-changed' }
    Assert-PressOutcome $t $outcome $true
}
$t=New-Encounter
$t.events[2].paid[1]=3
foreach ($s in $t.rows) { if ($s.eventCount) { $s.movement[0]=3 } }
Assert-PressOutcome $t payment-discrepancy $true
$t=New-Encounter
foreach ($s in $t.rows) { if ($s.eventCount) { $s.horseStandard=6 } }
Assert-PressOutcome $t payment-discrepancy $true
$t=New-Encounter
$t.rows[-1].horse[0]+=1
Assert-PressOutcome $t ownership-unresolved $true
foreach ($i in 2,3) {
    $t=New-Encounter
    $t.rows[-1].movement[$i]=.3
    Assert-PressOutcome $t payment-discrepancy $true
}
Reject-Encounter press { $r[8].muteEvents=$true } 'mute flag'
Reject-Encounter press { ($r | Where-Object kind -eq 'paying').eventCount=0 } 'cooldown command'
Reject-Encounter press { ($r | Where-Object kind -eq 'paid').frame++ } 'cooldown command'

# Recovery timing. Stop state cannot overwrite initial weapon eligibility.
$t=New-Encounter retry
foreach ($s in $t.rows) { if ($s.kind -ceq 'run') { break }; $s.gate=$null }
if ((Get-KmcEncounterRecovery $t).attempts.Count -ne 2) { throw 'First gate at Run' }
Write-Output 'PASS first gate at Run'
Reject-Encounter retry { $r[19].live=$false; $r[19].slot=0; $r[19].horse[0]=$r[19].rider[0]=1.60 } 'Lost admitted slot'
Reject-Encounter retry { $r[15].live=$false; $r[15].slot=0 } 'Immediate rejection'
Reject-Encounter retry { $r[21].finished=$false } 'finished carrier'
Reject-Encounter retry {
    $t.rows=@($r[0..13])+@($r[17..($r.Count-1)])
    $n=0
    foreach ($s in $t.rows) { $s.n=++$n }
} 'single carrier'

# Distinct actors and an actual pre-debit opportunity event are the exit control.
Reject-Encounter inside { $r[3].horse[0]=$r[3].rider[0]=1.6 } 'live travel'
Reject-Encounter inside {
    $r[3].live=$false; $r[3].slot=0
} 'Lost live movement slot'
Reject-Encounter step {
    foreach ($s in $r[3..($r.Count-1)]) { $s.horse[0]=$s.rider[0]=7.20; $s.movement[3]=5.60 }
} 'step limit|remaining distance'
Reject-Encounter step { $r[2].stepSelected=$false } 'step selection'
Reject-Encounter step { foreach ($s in $r[4..($r.Count-1)]) { $s.movement[3]=5.60 } } 'step limit'
Reject-Encounter step { $r[4].timeMoved=2 } 'Ordinary travel'
Reject-Encounter step { $r[0].timeMoved=1 } 'eligibility'
Reject-Encounter step { foreach ($s in $r) { $s.movement[3]+=1.1 } } 'step limit|remaining distance'
Reject-Encounter exit { foreach ($s in $r) { if ($s.order) { $s.victim='t' } } } 'roster'
Reject-Encounter exit { $r[5].eventCount=0 } 'pre-debit'
Reject-Encounter exit { $r[4].eventCount=1 } 'pre-debit'
Reject-Encounter exit { $r[4].request=2 } 'Foreign or unbound'
Reject-Encounter exit { $t.events[0].f++ } 'pre-debit'
Reject-Encounter exit { $t.roster[1].key='foe' } 'roster'
Reject-Encounter inside { $t.requestCoverage=$false } 'instrumentation'
Reject-Encounter inside { $r[-1].commandsEmpty=$false } 'Unsettled'
Reject-Encounter inside { $r[-1].reactionsEmpty=$false } 'Unsettled'
Reject-Encounter inside { $r[-1].provoked=1 } 'Unsettled'
Reject-Encounter inside { $r[-1].forced=1 } 'Unsettled'
Reject-Encounter inside { $r[0].ready=$false } 'threat baseline'
Reject-Encounter inside { $r[0].remembers=$false } 'threat baseline'

# A native veto and a silent negative are different observations.
$t=New-Encounter step
$cross=$t.rows[3]
$open=$cross.PSObject.Copy()
$open.kind='request-start'
foreach ($property in @{by='t';to='r';request=1}.GetEnumerator()) {
    $open | Add-Member NoteProperty $property.Key $property.Value
}
$closed=$open.PSObject.Copy()
$closed.kind='request'
foreach ($property in @{accepted=$false;before=1;after=1;veto='mounted-combat-guard'}.GetEnumerator()) {
    $closed | Add-Member NoteProperty $property.Key $property.Value
}
$t.rows=@($t.rows[0..3])+@($open,$closed)+@($t.rows[4..($t.rows.Count-1)])
$n=0
foreach ($s in $t.rows) { $s.n=++$n }
if ((Get-KmcEncounterDeparture $t move step).refusal -cne 'mounted-combat-guard') { throw 'Lost veto owner' }
Write-Output 'PASS attributed step veto'
