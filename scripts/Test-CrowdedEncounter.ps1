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
    $x = 1.60
    $f = 10
    $held = $false
    $idle = $false
    function Sample($Kind, $Extra=@{}) {
        $w = @{ valid=$true; f=$f; mode=$(if ($Case -ceq 'retry') { 'RT' } else { 'TB' }); scene='fixed'; angle=$Angle; display='verified'
            fixture='minimal'; pf2=($Case -ceq 'retry'); operator='local'; source='hardware'; edge=$null; press="$Angle-$Foot" }
        $row = @{ n=$list.Count+1; f=$f; kind=$Kind; tick=$true; sim=$false; eventCount=$events.Count
            turn=2; actor='r'; owner='r'; victim='t'; rider=@($x,1,0); horse=@($x,0,0); target=@(0,0,0)
            victimKey='other'; shifted=$true; inRange=$true; directSight=$true; standard=$paid; horseStandard=0; mountSent=0
            gate='OutsideNativeDistance'; firstMinimum=2; firstAdapter='enabled'; strikeGate='Admitted'; movement=@(0,0,0,$step)
            standardSlot=$order; onFootTarget='t'; order=$(if ($Foot) { 0 } else { $order }); carrier=$carrier
            slot=$move; live=($move -ne 0); idle=$idle; witness=$w; intents=$sent; sent=$sent; auto=0
            highlight='t'; hover='t'; stored='t'; held=$held; handler=9; object=11; point=@(0,0,0)
            handlerType='Kingmaker.Controllers.Clicks.Handlers.ClickUnitHandler'; threatRider=$ready; threatHorse=$true; left=$left }
        foreach ($key in $Extra.Keys) { $row[$key]=$Extra[$key] }
        if ($Extra.ContainsKey("edge")) { $row.witness.edge = $Extra.edge }
        $list.Add($row)
    }
    function Boundary($Kind,$Id,$Goal,$Result) {
        Sample $Kind @{ move=$Id; command=$Id; destination=@($Goal,0,0); by='h'; executor='h'
            owned=$true; finished=($Kind -ceq 'end'); result=$Result; inRange=$false }
    }
    Sample armed
    Sample enter
    if (!$departure) {
        Sample prediction @{ exact=$true; by='r'; to='t' }
        $held=$true
        Sample leave @{ edge='down' }
        $f++
        Sample enter
        Sample native @{ ignored=$false; by='r'; to='t' }
        Sample paired @{ ignored=$false }
        Sample ignore @{ ignored=$false }
        Sample dispatch @{ simulate=$false; button=0; to='t' }
        Sample handler @{ simulate=$false; to='t' }
        $sent=1
        $order=14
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
            $x=2.15
            $ready=($Case -ceq 'inside')
            if ($Case -ceq 'step') { $step=.55 }
            Sample crossing
            if ($Case -ceq 'exit') {
                $left=0
                Sample request @{ by='t'; to='r'; request=1; accepted=$true; before=1; after=0; veto='-' }
                $events=@(
                    @{n=1;step='move'; k='aoo'; unit='foe'; to='rider'; left=1}
                    @{n=2;step='move'; k='command'; unit='foe'; to='rider'; type='UnitAttackOfOpportunity'; phase='start'; command=23}
                    @{n=3;step='move'; k='weapon'; by='foe'; attack=14; weapon='Gore'}
                    @{n=4;step='move'; k='roll'; by='foe'; to='rider'; id=15; attack=14; result='Miss'}
                    @{n=5;step='move'; k='attack'; by='foe'; to='rider'; order=23; id=14; roll=15; weapon='Gore'; opportunity=$true; standing=@{foe=@(2,0,0,0,0,0)}}
                    @{n=6;step='move'; k='command'; unit='foe'; to='rider'; type='UnitAttackOfOpportunity'; phase='act'; command=23; result='Success'}
                    @{n=7;step='move'; k='command'; unit='foe'; to='rider'; type='UnitAttackOfOpportunity'; phase='end'; command=23; result='Success'}
                )
            }
            $carrier=$move=0
            if ($Case -ceq 'exit') {
                Sample paying @{ command=14; by='r' }
                $paid=6
                $events+=@(
                    @{n=8; f=$f; step='move'; turn=@(1,'rider',0); k='command'; unit='rider'; phase='start'; command=14}
                    @{n=9; f=$f; step='move'; k='attack'; id=31; order=14; by='rider'; to='other'; opportunity=$false; charge=$false}
                    @{n=10; f=$f; step='move'; k='command'; unit='rider'; command=14; phase='act'; action='Standard'
                        result='Success'; paid=@(6,0,0); to='other'}
                )
                Sample paid @{ command=14; by='r' }
            }
            $order=0
        }
    } else {
        Sample paying @{ command=14; by='r' }
        $paid=6
        $events=@(
            @{n=1; t=1; f=11; k='command'; unit='rider'; phase='start'; command=14; type='MountedPairAttackCommand'}
            @{n=2; f=$f; k='attack'; id=31; order=14; by='rider'; to='foe'; opportunity=$false; charge=$false}
            @{n=3; t=2; attackAge=0; type='MountedPairAttackCommand'; f=$f; k='command'; unit='rider'; command=14; phase='act'; action='Standard'; result='Success'; paid=@(6,0,0); to='foe'}
        )
        Sample paid @{ command=14; by='r' }
        $order=0
    }
    $idle=$true
    Sample leave
    foreach ($i in 1,2) { $f++; Sample enter; Sample leave }
    @{rows=$list.ToArray(); complete=$true; firstEvent=0; recovery=($Case -ceq 'retry'); rider='r'; mount='h'; foe='t'; riderKey='rider'; horseKey='horse'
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
$t.rows=@($t.rows | Where-Object { $_.kind -cnotin 'handler','handled','paying','paid' })
$n=0
foreach ($s in $t.rows) {
    $s.n=++$n; $s.eventCount=0; $s.sent=$s.intents=$s.order=$s.standardSlot=$s.standard=0
    if ($s.kind -ceq 'dispatched') { $s.accepted=$false }
}
if ((Get-KmcEncounterPress $t).outcome -cne 'wrong-target') { throw 'Lost blocked dispatch' }
foreach ($debt in 0,6) {
    $t=New-Encounter
    $t.events=@()
    $t.rows=@($t.rows | Where-Object { $_.kind -cnotin 'dispatch','handler','handled','dispatched','paying','paid' })
    $n=0
    foreach ($s in $t.rows) {
        $s.n=++$n; $s.eventCount=0; $s.sent=$s.intents=$s.order=$s.standardSlot=0; $s.standard=$debt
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
Reject-Encounter retry { $r[16].kind='lost'; $r[16].move=0 } 'overlapping'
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
Reject-Encounter exit { $r[3].by='r' } 'Foreign or unbound'
Reject-Encounter exit { $r[3].after=1 } 'Foreign or unbound'
Reject-Encounter exit { $r[2].slot=9 } 'Foreign departure'
Reject-Encounter exit { $r[-1].left=1 } 'replenishment'
Reject-Encounter step { $r[2].movement[3]=0 } 'crossing'
Reject-Encounter exit { $t.events[4].opportunity=$false } 'ambiguous reaction'
Reject-Encounter retry { $r[-1].horseStandard=6 } 'recovery debit'
Reject-Encounter retry { $r[-1].movement[1]=2 } 'recovery debit'
Reject-Encounter retry { $r[-1].witness.pf2=$false } 'fixture'
Reject-Encounter inside { foreach ($s in $r) { $s.horse[0]=1.6 } } 'missing departure'
Reject-Encounter press { $t.events[2].paid[0]=1 } 'Standard price'
Reject-Encounter press { $r[-1].mountSent=2 } 'secondary dispatch'
Reject-Encounter exit { $t.events[8].to='foe' } 'ordinary rider rule'
Reject-Encounter retry { foreach ($s in $r) { $s.shifted=$false } } 'recovery gates'
