[CmdletBinding()] param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')

# Synthetic reader cases for the Sprint 03A Tactician runs. Only the live game produces qualification evidence.
$checks = 0
function Check([bool]$Condition, [string]$Detail) { if (-not $Condition) { throw "FAIL $Detail" }; $script:checks++; Write-Host "PASS $Detail" }
function Copy-Evidence($Value) { ConvertFrom-Json (ConvertTo-Json -InputObject $Value -Depth 40) }

$std = 'f7b00160924a01a3b4abe63e91a3b2d4'; $swiftParent = '69cd01dcac2541e62de735eb8ae366b0'
$G = '0123456789abcdef0123456789abcdef'
$src = [ordered]@{ producerRunId='cav02-foundation-horse-01';ownerId='rider';petId='horse';mainId='main'
    manual=@{sha256='eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'} }
function New-Request([string]$Scenario, [string]$Run) { [ordered]@{runId=$Run;scenario=$Scenario;commit=('a' * 40);dllSha256=('b' * 64);cavalierCold=$src} }
$ordinary = [ordered]@{id='main';blueprint=('a'*32);characterLevel=1;classes=@('fighter:1');featureCount=1;features=@('armour');featureIdentities=@('aa|1||armour');cavalierLevel=0;hasPet=$false}
function New-Fixture([string]$Run, $Tactician) {
    [ordered]@{runId=$Run;candidate=('a' * 40);dll=('b' * 64);sourceRun='cav02-foundation-horse-01';sourceSha256=$src.manual.sha256
        rider='rider';horse='horse';control='main';initialChallenge=[ordered]@{feature=$true;featureCount=1;abilities=1;resourceMax=1;resourceLeft=1;marks=0}
        controlIdentityBefore=$ordinary;controlIdentityAfter=$ordinary;controlBefore=[ordered]@{feature=$false;featureCount=0;abilities=0;resourceMax=0;resourceLeft=0;marks=0}
        levels=@();weaponObserverErrors=@();petLevels=@();stage=13
        cleanup=[ordered]@{targetRemoved=$null;groupRemoved=$null;factionRemoved=$null;peerMemoryRemoved=$null;memoryRemoved=$null;brainReleased=$null
            sleeplessReleased=$null;aiRestored=$null;pairAiRestored=$null;pauseRestored=$true;errors=@()}
        tactician=$Tactician}
}
function Unit([string]$Id, [string[]]$Feats, [object[]]$Shares, [int]$Pool = 0) {
    [ordered]@{id=$Id;cavalier=0;character=1;tactician=$false;greater=$false;master=$false;pool=$Pool;poolMax=$Pool;picks=@();feats=@($Feats);shares=@($Shares)
        visible=@();standard=0;swift=0;conscious=$true;position=@(0,0,0)}
}
function Share([string]$Caster, [double]$Remaining, [bool]$Carries) { [ordered]@{feat=$G;caster=$Caster;buff=('d'*32);remaining=$Remaining;carries=$Carries;carried=$(if ($Carries) { 7 } else { 0 })} }
function Range([string]$Id, [bool]$In, [string]$Refusal) { [ordered]@{id=$Id;distance=3.0;corpulence=0.5;inRange=$In;los=$true;refusal=$Refusal} }
function World([double]$Remaining) {
    @((Unit 'rider' @("$G/901") @(Share 'hireA' $Remaining $true)), (Unit 'horse' @("$G/902") @(Share 'hireA' $Remaining $true)),
      (Unit 'hireA' @("$G/111") @() 0), (Unit 'hireAHorse' @("$G/903") @(Share 'hireA' $Remaining $true)),
      (Unit 'hireB' @("$G/222") @(Share 'hireA' $Remaining $false) 1), (Unit 'hireBHorse' @() @()))
}
function Hire([string]$Id) {
    $h = Unit $Id @("$G/111") @() 1
    $h.cavalier=1; $h.tactician=$true; $h.picks=@("1:$G"); $h.visible=@("${std}:shown","$('e'*32):castable")
    $h
}
$beforeShare = @((Unit 'rider' @() @()), (Unit 'horse' @() @()), (Unit 'hireA' @("$G/111") @() 1), (Unit 'hireAHorse' @() @()), (Unit 'hireB' @("$G/222") @() 1), (Unit 'hireBHorse' @() @()))
$hireB = Hire 'hireB'; $hireB.feats = @("$G/222")
$second = World 11.0
foreach ($u in $second) {
    if ($u.id -cin @('rider','horse','hireAHorse')) { $u.shares = @($u.shares) + @(Share 'hireB' 17.9 $false) }
    if ($u.id -ceq 'hireA') { $u.shares = @(Share 'hireB' 17.9 $false) }
}
$final = @($beforeShare | ForEach-Object { $c = [ordered]@{}; foreach ($k in $_.Keys) { $c[$k] = $_[$k] }; $c })
$older = Unit 'rider' @() @(); $older.cavalier = 1
$shareT = [ordered]@{
    olderCheckpoint=$older;hire0=@(Hire 'hireA');hire1=@($hireB);withdrawnExact=$true;feat="$G/TacticianOutflank"
    beforeShare=$beforeShare
    range=@((Range 'rider' $true 'None'),(Range 'horse' $true 'None'),(Range 'hireAHorse' $true 'None'),(Range 'hireB' $true 'None'),(Range 'hireBHorse' $false 'OutOfRange'))
    cast=[ordered]@{available=$true;visible=$true;before=(Unit 'hireA' @("$G/111") @() 1);commandAction='Standard';acted=$true;finished=$true;after=(Unit 'hireA' @("$G/111") @() 0);frame=500;world=(World 17.9)}
    afterMovement=(World 17.4)
    rangeAfterMovement=@((Range 'rider' $true 'None'),(Range 'horse' $false 'OutOfRange'),(Range 'hireAHorse' $true 'None'),(Range 'hireB' $true 'None'),(Range 'hireBHorse' $true 'None'))
    pause=[ordered]@{before=(World 17.0);after=(World 17.0)}
    refused=[ordered]@{available=$false;visible=$true;before=(Unit 'hireA' @("$G/111") @() 0);commandAction='Standard';acted=$false;finished=$true;after=(Unit 'hireA' @("$G/111") @() 0);world=(World 16.5)}
    second=[ordered]@{available=$true;visible=$true;before=(Unit 'hireB' @("$G/222") @() 1);commandAction='Standard';acted=$true;finished=$true;after=(Unit 'hireB' @("$G/222") @() 0);world=$second}
    expiries=@([ordered]@{frame=900;gameSeconds=120.0;world=@()},[ordered]@{frame=950;gameSeconds=126.0;world=@()})
    final=$final
}
$shareReq = New-Request 'cavalier-tactician-share' 'cav03-tactician-share-01'
$shareCold = Copy-Evidence ([ordered]@{owner=@{id='rider'};combatFixture=(New-Fixture 'cav03-tactician-share-01' $shareT)})

$P = @('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa1','aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa2','aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa3')
$levels = foreach ($L in 1..20) {
    $r = Unit 'hireA' @() @() (1 + [Math]::Floor($L / 5))
    $r.cavalier = $L; $r.character = $L; $r.tactician = $true; $r.greater = $L -ge 9; $r.master = $L -ge 17
    $picks = @("1:$($P[0])"); if ($L -ge 9) { $picks += "9:$($P[1])" }; if ($L -ge 17) { $picks += "17:$($P[2])" }
    $r.picks = $picks
    $visible = @(if ($L -lt 9) { "${std}:shown" } else { "${std}:hidden"; "${swiftParent}:shown" })
    $n = 0; foreach ($pick in $picks) { $n++; $visible += ("{0}:castable" -f ('f' * 31 + $n)) }
    $r.visible = $visible
    $r
}
$recipient = Unit 'rider' @("$($P[2])/77") @([ordered]@{feat=$P[2];caster='hireA';buff=('d'*32);remaining=77.9;carries=$true;carried=9})
$swiftT = [ordered]@{olderCheckpoint=$older;hire0=@($levels);withdrawnExact=$true
    cast=[ordered]@{available=$true;visible=$true;before=(Unit 'hireA' @() @() 5);commandAction='Swift';acted=$true;finished=$true;after=(Unit 'hireA' @() @() 4);recipient=$recipient}}
$swiftReq = New-Request 'cavalier-tactician-swift' 'cav03-tactician-swift-01'
$swiftCold = Copy-Evidence ([ordered]@{owner=@{id='rider'};combatFixture=(New-Fixture 'cav03-tactician-swift-01' $swiftT)})

# Valid synthetic evidence passes, every check reported.
$sharePassed = Assert-KmcCavalierTacticianEvidence $shareReq $shareCold -PassThru
Check ($sharePassed.Count -eq 19) "valid share evidence passes all $($sharePassed.Count) independent checks"
$swiftPassed = Assert-KmcCavalierTacticianEvidence $swiftReq $swiftCold -PassThru
Check ($swiftPassed.Count -eq 34) "valid swift evidence passes all $($swiftPassed.Count) independent checks"
foreach ($name in @('swift pool 4->5','swift pool 9->10','swift pool 14->15','swift pool 19->20','swift form 8->9')) {
    Check ($swiftPassed -ccontains $name) "the swift reader reports $name on its own"
}
$swiftReq.runId = 'cav03-tactician-swift-02'; $swiftCold.combatFixture.runId = 'cav03-tactician-swift-02'
Check ($null -eq (Assert-KmcCavalierTacticianEvidence $swiftReq $swiftCold)) 'the second declared swift run passes and the reader writes nothing to the pipeline'
$swiftReq.runId = 'cav03-tactician-swift-01'; $swiftCold.combatFixture.runId = 'cav03-tactician-swift-01'

function Refuse($Request, $Cold, [scriptblock]$Mutate, [string[]]$Steps, [string]$Name) {
    $copy = Copy-Evidence $Cold
    & $Mutate $copy.combatFixture.tactician $copy.combatFixture
    $message = $null
    try { Assert-KmcCavalierTacticianEvidence $Request $copy } catch { $message = $_.Exception.Message }
    $named = $null -ne $message -and @($Steps | Where-Object { !$message.Contains("$($_):") }).Count -eq 0
    Check $named "refuses $Name (reported by $($Steps -join ', '))"
}
function Unit-Of($World, [string]$Id) { @($World | Where-Object { $_.id -ceq $Id })[0] }

# The required mutations.
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'horse').shares = @() } @('share recipients') 'wrong recipient set'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'hireBHorse').shares = @([pscustomobject]@{feat=$G;caster='hireA';buff='d';remaining=17.9;carries=$true;carried=1}); (Unit-Of $t.range 'hireBHorse').refusal = 'None' } @('share recipients') 'a recipient beyond range'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'rider').shares[0].remaining = 30.0 } @('share duration') 'remaining out of bounds'
Refuse $shareReq $shareCold { param($t) $t.cast.after.pool = 1 } @('share cast action') 'pool not decremented'
Refuse $shareReq $shareCold { param($t) $t.refused.acted = $true } @('share refused') 'a refused cast that acted'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'hireB').shares[0].carries = $true } @('share permanent owner') 'the permanent owner carrying'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.final 'rider').shares = @([pscustomobject]@{feat=$G;caster='hireA';buff='d';remaining=1.0;carries=$true;carried=1}) } @('share final') 'a leaked share in final'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[8].picks = @($t.hire0[8].picks[0]); $t.hire0[8].visible = @($t.hire0[8].visible | Select-Object -First 3) } @('swift level 9') 'a missing pick at 9'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[8].visible = @("${std}:shown") + @($t.hire0[8].visible | Select-Object -Skip 1) } @('swift level 9','swift form 8->9') 'both forms shown at 9'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[4].poolMax = 1 } @('swift level 5','swift pool 4->5') 'the wrong pool at 5'

# Further refusals: identity, foundation, cleanup, each observation.
Refuse $shareReq $shareCold { param($t) $t.withdrawnExact = $false } @('withdrawn exact') 'an inexact withdrawal'
Refuse $shareReq $shareCold { param($t) $t.olderCheckpoint.tactician = $true; $t.olderCheckpoint.picks = @("1:$G") } @('older checkpoint') 'a retroactive Tactician on the older checkpoint'
Refuse $shareReq $shareCold { param($t,$f) $f | Add-Member foe ([pscustomobject]@{id='target'}) } @('no combat') 'a foe in a Tactician run'
Refuse $shareReq $shareCold { param($t,$f) $f.sourceSha256 = ('0' * 64) } @('identity') 'another foundation Manual'
Refuse $shareReq $shareCold { param($t,$f) $f.controlIdentityAfter.cavalierLevel = 1 } @('control identity') 'a changed control'
Refuse $shareReq $shareCold { param($t,$f) $f.cleanup.errors = @('pause') } @('cleanup') 'a cleanup fault'
Refuse $shareReq $shareCold { param($t) $t.hire1[0].picks = @("1:$('9' * 32)") } @('share pick') 'a second hire with another pick'
Refuse $shareReq $shareCold { param($t) $t.cast.commandAction = 'Swift' } @('share cast action') 'an L1 cast that is not a standard action'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'rider').feats = @() } @('share new holders') 'a new recipient without the feat'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'hireB').feats = @("$G/333") } @('share permanent owner') 'a replaced permanent feat'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.afterMovement 'horse').shares = @() } @('share movement') 'movement that removes a recipient'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.rangeAfterMovement 'hireBHorse').inRange = $false } @('share movement') 'no entrant crossing the boundary'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.pause.after 'rider').shares[0].remaining = 16.0 } @('share pause') 'time passing while paused'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.refused.world 'rider').shares = @() } @('share refused') 'a refused cast that changed recipients'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.second.world 'rider').feats = @("$G/901","$G/904") } @('share second source') 'two facts of the feat from two sources'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.second.world 'rider').shares[1].carries = $true } @('share second source') 'two carrying sources'
Refuse $shareReq $shareCold { param($t) $t.expiries[1].gameSeconds = 100.0 } @('share expiries') 'unordered expiries'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.final 'horse').feats = @("$G/902") } @('share final') 'a temporary feat kept'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.final 'hireA').feats = @("$G/112") } @('share final') 'a hire whose own feat was replaced'
Refuse $swiftReq $swiftCold { param($t) $t.hire0 = @($t.hire0 | Select-Object -First 19) } @('swift records','swift cast','swift recipient') 'a missing level record'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[16].master = $false } @('swift level 17') 'no Master Tactician at 17'
Refuse $swiftReq $swiftCold { param($t) $t.cast.before.pool = 4; $t.cast.after.pool = 3 } @('swift cast') 'a swift cast without five uses'
Refuse $swiftReq $swiftCold { param($t) $t.cast.commandAction = 'Standard' } @('swift cast') 'an L20 cast that is not swift'
Refuse $swiftReq $swiftCold { param($t) $t.cast.recipient.shares[0].remaining = 18.0 } @('swift recipient') 'a three-round share at 20'

# Independence: an action, an effect and a cleanup failure are all reported together.
Refuse $shareReq $shareCold { param($t,$f) $t.cast.after.pool = 1; (Unit-Of $t.final 'rider').shares = @([pscustomobject]@{feat=$G;caster='hireA';buff='d';remaining=1.0;carries=$true;carried=1}); $f.cleanup.pauseRestored = $false } @('share cast action','share final','cleanup') 'three independent failures at once'

# Run IDs and scenarios: only the declared runs, never another selection's.
$badReq = New-Request 'cavalier-tactician-share' 'cav03-tactician-share-03'
$copy = Copy-Evidence $shareCold; $copy.combatFixture.runId = 'cav03-tactician-share-03'
$m = $null; try { Assert-KmcCavalierTacticianEvidence $badReq $copy } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('identity:')) 'refuses an undeclared share run'
$m = $null; try { Assert-KmcCavalierTacticianEvidence (New-Request 'cavalier-challenge-types' 'cav02-challenge-types-01') $shareCold } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('scenario:')) 'refuses a non-Tactician scenario'

# Control owners: the foundation owner and every hire, distinct.
Check (((Get-KmcTacticianControlOwners $shareReq $shareCold) -join ',') -ceq 'rider,hireA,hireB') 'share control owners are the owner and both hires'
Check (((Get-KmcTacticianControlOwners $swiftReq $swiftCold) -join ',') -ceq 'rider,hireA') 'swift control owners are the owner and the hire'

# Registration: the display plan, the request reader and the dispatch keep Tactician out of the Challenge fixture reader.
foreach ($pair in @(@('cav03-tactician-share-01','cavalier-tactician-share'),@('cav03-tactician-share-02','cavalier-tactician-share'),
        @('cav03-tactician-swift-01','cavalier-tactician-swift'),@('cav03-tactician-swift-02','cavalier-tactician-swift'),@('cav03-tactician-swift-03',''))) {
    Check ((Get-KmcCavalierPlannedScenario $pair[0]) -ceq $pair[1]) "display plan maps $($pair[0]) to '$($pair[1])'"
}
foreach ($rel in @('runtime/Test-RuntimeGameResult.ps1','runtime/Test-RuntimeResult.ps1')) {
    $lines = [IO.File]::ReadAllLines((Join-Path $PSScriptRoot $rel))
    $challenge = @($lines | Where-Object { $_.Contains('{ Assert-KmcCavalierCombatFixtureEvidence $request') })
    $tactician = @($lines | Where-Object { $_.Contains("-cin @('cavalier-tactician-share','cavalier-tactician-swift')) { Assert-KmcCavalierTacticianEvidence `$request") })
    Check ($challenge.Count -eq 1 -and !$challenge[0].Contains('cavalier-tactician') -and $tactician.Count -eq 1) "$rel dispatches Tactician to its own reader only"
}
$launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1'))
Check ($launcher.Contains("'cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-strike-low'") -and
    !$launcher.Contains("'cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-share'")) 'the launcher registers both Tactician scenarios once beside the typed Challenge'

if ($checks -eq 0) { throw 'No Tactician reader check ran.' }
Write-Host "PASS Cavalier Tactician reader checks $checks"
