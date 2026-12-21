[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/CrowdedTrajectory.ps1')

# Serialize the producer's actual end record with controlled lifecycle inputs.
$paths = [xml](Get-Content -Raw (Join-Path $PSScriptRoot '../LocalGamePaths.props'))
$json = Join-Path $paths.Project.PropertyGroup.KingmakerInstallDir 'Kingmaker_Data/Managed/Newtonsoft.Json.dll'
[void][Reflection.Assembly]::LoadFrom($json)
$type = Add-Type -Path (Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/CrowdedMoveEnd.cs') -ReferencedAssemblies $json -PassThru
function New-CrowdedEnd([string]$Status='Success', [bool]$InRange=$false) {
    $end = $type::Capture(15,$true,$Status,$InRange)
    ConvertFrom-Json -InputObject $end.ToString()
}
if ($null -ne $type::Capture(15,$false,'Success',$false)) { throw 'Unfinished carrier recorded a result' }
# Synthetic geometry only. Keep the order, ownership, timing and frame
# transitions independent so one good sample cannot rescue unrelated travel.
function New-CrowdedTrace {
    function Sample([int]$Frame, [double]$X, [int]$Move, [string]$Gate, [bool]$Release) {
        [pscustomobject]@{ frame=$Frame; horse=@($X,0,0); target=@(0,0,0); move=$Move; slot=$Move; live=($Move -gt 0)
            rider=@(2.17,0,0); pairRadius=3.2288; end=$(if ($Frame -ge 13) { New-CrowdedEnd })
            destination=@(2.1,0,0); order=14; exact=$true; gate=$Gate; release=$Release }
    }
    [pscustomobject]@{
        dispatchFrame=10
        bodies=@(.5,.9,.5)
        attack=[pscustomobject]@{ order=14; f=14; by='rider'; to='t-near'
            standing=[pscustomobject]@{rider=@(2.17,0); riderMount=@(2.0,0); 't-near'=@(0,0)} }
        beforeClick=[pscustomobject]@{ horse=@(1.6,0,0); target=@(0,0,0); rider=@(1.77,0,0); eye=@(1.77,1,0); visible=$true }
        weaponGate=[pscustomobject]@{ horse=@(1.6,0,0); target=@(0,0,0); rider=@(1.77,0,0); eye=@(1.77,1,0)
            order=14; adapter='enabled'; directSight=$true; minimum=1.9144; radius=3.2288; weapon=1.8288; inRange=$true
            shifted=$true; point=@(5.15764,0,0); state='OutsideNativeDistance' }
        samples=@(
            Sample 10 1.60 0 Unavailable $false
            Sample 11 1.60 15 OutsideNativeDistance $false
            Sample 12 1.75 15 OutsideNativeDistance $false
            Sample 13 2.00 0 Admitted $false
            Sample 14 2.00 0 Admitted $true
        )
    }
}

function Test-CrowdedRetreat($Trace) {
    Assert-KmcCrowdedGate $Trace OutsideNativeDistance
    Assert-KmcCrowdedTrajectory $Trace $Trace.attack retreat 't-near'
}
function Reject-CrowdedTrace([string]$Reason, [scriptblock]$Change) {
    $trace = New-CrowdedTrace
    & $Change $trace
    try { Test-CrowdedRetreat $trace }
    catch {
        if ($_.Exception.Message -notlike "*$Reason*") { throw }
        Write-Output "PASS refused $Reason"
        return
    }
    throw "Reader accepted $Reason"
}
Test-CrowdedRetreat (New-CrowdedTrace)
$late = New-CrowdedTrace
$late.samples = @(10..105 | ForEach-Object { $s=$late.samples[0].PSObject.Copy(); $s.frame=$_; $s }) + $late.samples[1..4]
foreach ($s in $late.samples[96..99]) { $s.frame+=95 }
$late.attack.f=109
Assert-KmcCrowdedGate $late OutsideNativeDistance
Assert-KmcCrowdedTrajectory $late $late.attack retreat 't-near'
$rest = New-CrowdedTrace
$rest.weaponGate.state = 'Admitted'
$rest.weaponGate.shifted = $false
$rest.beforeClick.rider = $rest.weaponGate.rider = @(2.1,0,0)
$rest.beforeClick.eye = $rest.weaponGate.eye = @(2.1,1,0)
$rest.weaponGate.point = @(0,0,0)
foreach($s in $rest.samples){$s.horse=@(1.6,0,0);$s.move=0;$s.slot=0;$s.live=$false;$s.gate='Admitted';$s.destination=$null;$s.end=$null;$s.rider=@(2.10,0,0)}
$rest.attack.standing.riderMount=@(1.6,0)
$rest.attack.standing.rider=@(2.1,0)
Assert-KmcCrowdedGate $rest Admitted
Assert-KmcCrowdedTrajectory $rest $rest.attack rest 't-near'
$approach = New-CrowdedTrace
foreach($s in $approach.samples){$s.horse[0]=4.0-$s.horse[0]; $s.destination=@(0,0,0)}
$approach.beforeClick.horse=@(2.4,0,0)
Assert-KmcCrowdedTrajectory $approach $approach.attack approach 't-near'
Write-Output 'PASS retreat, late transition, admitted stationary control and approach'
foreach ($slot in 0,15) {
    $done = New-CrowdedTrace
    $done.samples[3].move=15
    $done.samples[3].slot=$slot
    Test-CrowdedRetreat $done
    Write-Output "PASS finished carrier with slot $slot"
}
$stop = New-CrowdedTrace
$stop.samples[3].end = $stop.samples[4].end = New-CrowdedEnd Interrupt $true
Test-CrowdedRetreat $stop
Reject-CrowdedTrace 'unexpected mounted move end' { param($t) $t.samples[3].end=$null }
Reject-CrowdedTrace 'unexpected mounted move end' { param($t) $t.samples[3].end.id=77 }
Reject-CrowdedTrace 'unexpected mounted move end' { param($t) $t.samples[3].end=New-CrowdedEnd Fail }
Reject-CrowdedTrace 'unexpected mounted move end' { param($t) $t.samples[3].end=New-CrowdedEnd Interrupt }
Reject-CrowdedTrace 'Foreign finished' { param($t) $t.samples[3].slot=77 }
Reject-CrowdedTrace 'Outside release radius' { param($t) $t.samples[3].horse[0]=$t.samples[4].horse[0]=4.0 }
Reject-CrowdedTrace 'Outside release radius' { param($t) $t.samples[4].pairRadius=5.0 }
Reject-CrowdedTrace 'Strike standing' { param($t) $t.attack.standing.riderMount[0]=4.0 }
Reject-CrowdedTrace 'Strike standing' { param($t) $t.attack.standing.rider[0]=2.6 }
Reject-CrowdedTrace 'Strike standing' { param($t) $t.attack.standing.'t-near'[1]=2.6 }
Reject-CrowdedTrace 'Unbound strike' { param($t) $t.attack.to='t-decoy' }
Reject-CrowdedTrace 'UNQUALIFIED' { param($t) $t.weaponGate.directSight=$false }
Reject-CrowdedTrace 'First retreat goal' { param($t) $t.samples[1].destination=@(-2.42,0,0) }
Reject-CrowdedTrace 'First retreat displacement' { param($t)
    $t.samples[2].horse[0]=1.50; $t.samples[3].horse[0]=1.61; $t.samples[4].horse[0]=1.61 }
Reject-CrowdedTrace 'Foreign crowded order' { param($t) $t.samples[2].order=19 }
Reject-CrowdedTrace 'Foreign crowded order' { param($t) $t.samples[2].exact=$false }
Reject-CrowdedTrace 'unexpected mounted move' { param($t) $t.samples[2].move=19; $t.samples[2].slot=19 }
Reject-CrowdedTrace 'unexpected mounted move' { param($t) $t.samples[2].live=$false }
Reject-CrowdedTrace 'target moved' { param($t) $t.samples[2].target[0]=0.2 }
Reject-CrowdedTrace 'target moved' { param($t) $t | Add-Member NoteProperty targetMoved $true }
Reject-CrowdedTrace 'Missing first destination' { param($t) $t.samples[1].move=0; $t.samples[1].live=$false; $t.samples[1].slot=0 }
Reject-CrowdedTrace 'lacks its live move' { param($t) $t.samples[2].move=0; $t.samples[2].live=$false; $t.samples[2].slot=0 }
Reject-CrowdedTrace 'Missing strike release' { param($t) $t.samples[-1].release=$false }
Reject-CrowdedTrace 'Invalid strike release' { param($t) $t.samples[1].release=$true }
Reject-CrowdedTrace 'UNQUALIFIED' { param($t) $t.weaponGate=$null }
Reject-CrowdedTrace 'UNQUALIFIED' { param($t) $t.weaponGate.state='Admitted' }
Reject-CrowdedTrace 'UNQUALIFIED' { param($t) $t.weaponGate.shifted=$false }
Reject-CrowdedTrace 'UNQUALIFIED' { param($t) $t.weaponGate.inRange=$false }
Reject-CrowdedTrace 'UNQUALIFIED' { param($t) $t.weaponGate.rider[1]=1.2 }
Reject-CrowdedTrace 'UNQUALIFIED' { param($t) $t.beforeClick.visible=$false }
foreach ($reason in 'exempt','disabled','unreadable') {
    Reject-CrowdedTrace 'UNQUALIFIED' { param($t) $t.weaponGate.adapter=$reason }
}
Reject-CrowdedTrace 'Foreign live Move slot' { param($t) $t.samples[2].slot=72 }
Reject-CrowdedTrace 'Foreign live Move slot' { param($t) $t.samples[3].slot=31; $t.samples[3].live=$true }
Reject-CrowdedTrace 'Travel after move ended' { param($t) $t.samples[4].horse[0]=2.15 }
Reject-CrowdedTrace 'First retreat displacement' { param($t) $t.samples[2].horse=@(1.59,0,0.20) }
Reject-CrowdedTrace 'First retreat displacement' { param($t) $t.samples[2].horse[0]=1.56 }
Reject-CrowdedTrace 'UNQUALIFIED' { param($t) $t.weaponGate.point=$t.weaponGate.rider }
Reject-CrowdedTrace 'UNQUALIFIED' { param($t) $t.weaponGate.point=@(-2.0,0,0) }
Reject-CrowdedTrace 'UNQUALIFIED' { param($t) $t.weaponGate.order=42 }
$flat = New-CrowdedTrace
$flat.weaponGate.state = $flat.samples[1].gate = 'Admitted'
try { Assert-KmcCrowdedGate $flat Admitted; throw 'Reader accepted impossible flat admission' }
catch { if ($_.Exception.Message -notlike 'UNQUALIFIED*') { throw } }
# Same non-exempt shift, but elevation brings the effective point inside mechanics distance.
$flat.beforeClick.rider = $flat.weaponGate.rider = @(1.1265,1.1266,0)
$flat.beforeClick.eye = $flat.weaponGate.eye = @(1.1265,2.1266,0)
$flat.weaponGate.minimum=2.1144
$flat.weaponGate.radius=3.4288
$flat.weaponGate.point=@(3.9562,3.9566,0)
Assert-KmcCrowdedGate $flat Admitted
Write-Output 'PASS flat contradiction refused and elevated stationary admission recognized'

$click = [pscustomobject]@{ turnBased=$true; ignored=$false; assignedTarget='one'; routed='one'
    preview=@{highlighted='one';target='one';executor='rider';events=1;conflict=$false}; movementBefore=@(0,0,0,0)
    samples=@(@{movement=@(0,0,0,0);debt=@(6,0,0,0)}) }
Assert-KmcOrdinaryClick $click $true rest rider
foreach ($bad in 'debt','step','highlight','prediction','missing','ignored','routed','missing-route','foreign','absent','conflict','bool-id','array-id') {
    $c = ConvertFrom-Json -InputObject (ConvertTo-Json -Depth 6 $click)
    switch ($bad) {
        debt { $c.samples[0].debt[3]=6 }
        step { $c.samples[0].movement[3]=.25 }
        highlight { $c.preview.highlighted='two' }
        prediction { $c.preview.target='two' }
        missing { $c.preview.target=$null }
        ignored { $c.ignored=$null }
        routed { $c.routed='two' }
        missing-route { $c.routed=$null }
        foreign { $c.preview.executor='horse' }
        absent { $c.preview.events=0 }
        conflict { $c.preview.conflict=$true }
        bool-id { $c.preview.executor=$true }
        array-id { $c.preview.target=@() }
    }
    try { Assert-KmcOrdinaryClick $c $true rest rider }
    catch { if ($_.Exception.Message -notmatch 'Unexpected Move|UNQUALIFIED|Foreign routed') { throw }; continue }
    throw "Accepted contradictory $bad"
}
Write-Output 'PASS assigned TB prediction, movement and step contradictions refused'
