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
function Share([string]$Caster, [double]$Remaining, [bool]$Carries, [string]$Feat = $G) { [ordered]@{feat=$Feat;caster=$Caster;buff=('d'*32);remaining=$Remaining;carries=$Carries;carried=$(if ($Carries) { 7 } else { 0 })} }
# A range row: an ally, conscious, not blind, the caster visible, in line of sight; only the caster flag, native range and refusal vary.
function Row([string]$Id, [bool]$In, [string]$Refusal, [bool]$IsCaster = $false) {
    [ordered]@{id=$Id;isCaster=$IsCaster;ally=$true;conscious=$true;blind=$false;casterHidden=$false;distance=3.0;corpulence=0.5;inRange=$In;los=$true;refusal=$Refusal}
}
# The every-unit share list the driver records: only units holding a share.
function EveryOf($World) { ,@($World | Where-Object { @($_.shares).Count -gt 0 } | ForEach-Object { [ordered]@{id=$_.id;shares=@($_.shares)} }) }
function World([double]$Remaining) {
    @((Unit 'rider' @("$G/901") @(Share 'hireA' $Remaining $true)), (Unit 'horse' @("$G/902") @(Share 'hireA' $Remaining $true)),
      (Unit 'hireA' @("$G/111") @() 0), (Unit 'hireAHorse' @("$G/903") @(Share 'hireA' $Remaining $true)),
      (Unit 'hireB' @("$G/222") @(Share 'hireA' $Remaining $false) 1), (Unit 'hireBHorse' @() @()), (Unit 'main' @() @()))
}
function Clean { @((Unit 'rider' @() @()), (Unit 'horse' @() @()), (Unit 'hireA' @("$G/111") @() 1), (Unit 'hireAHorse' @() @()), (Unit 'hireB' @("$G/222") @() 1), (Unit 'hireBHorse' @() @()), (Unit 'main' @() @())) }
function Hire([string]$Id, [string]$Feat) {
    $h = Unit $Id @($Feat) @() 1
    $h.cavalier=1; $h.tactician=$true; $h.picks=@("1:$G"); $h.visible=@("${std}:shown","$('e'*32):castable")
    $h
}
# After the second cast (B at 3 m): B reaches the owner, hire A, A's Horse and its own Horse (moved in); the owner's Horse left.
function SecondWorld {
    $w = World 11.0
    foreach ($u in $w) {
        if ($u.id -cin @('rider','hireAHorse')) { $u.shares = @($u.shares) + @(Share 'hireB' 17.9 $false) }
        if ($u.id -ceq 'hireA') { $u.shares = @(Share 'hireB' 17.9 $false) }
        if ($u.id -ceq 'hireBHorse') { $u.shares = @(Share 'hireB' 17.9 $true); $u.feats = @("$G/905") }
    }
    $w
}
# The first expiry: A's shares gone, B's shares stay and each untrained recipient's fact moved to B's holder.
$firstExpiry = Clean
foreach ($u in $firstExpiry) {
    if ($u.id -ceq 'rider') { $u.shares = @(Share 'hireB' 5.0 $true); $u.feats = @("$G/906") }
    if ($u.id -ceq 'hireA') { $u.shares = @(Share 'hireB' 5.0 $false) }
    if ($u.id -ceq 'hireAHorse') { $u.shares = @(Share 'hireB' 5.0 $true); $u.feats = @("$G/907") }
    if ($u.id -ceq 'hireBHorse') { $u.shares = @(Share 'hireB' 5.0 $true); $u.feats = @("$G/905") }
}
$older = Unit 'rider' @() @(); $older.cavalier = 1
$castWorld = World 17.9
$shareT = [ordered]@{
    olderCheckpoint=$older;hire0=@(Hire 'hireA' "$G/111");hire1=@(Hire 'hireB' "$G/222");withdrawnExact=$true;autoLevelRestored=$true;feat="$G/TacticianOutflank"
    beforeShare=(Clean)
    range=@((Row 'rider' $true 'None'),(Row 'horse' $true 'None'),(Row 'hireA' $true 'Self' $true),(Row 'hireAHorse' $true 'None'),(Row 'hireB' $true 'None'),(Row 'hireBHorse' $false 'OutOfRange'),(Row 'main' $false 'OutOfRange'))
    cast=[ordered]@{available=$true;visible=$true;before=(Unit 'hireA' @("$G/111") @() 1);everyBefore=@();gameSecondsBefore=40.0;commandAction='Standard';acted=$true;finished=$true;result='Success'
        gameSecondsAfter=41.0;after=(Unit 'hireA' @("$G/111") @() 0);everyAfter=(EveryOf $castWorld);frame=500;world=$castWorld}
    afterMovement=(World 17.4);everyAfterMovement=(EveryOf (World 17.4))
    rangeAfterMovement=@((Row 'rider' $true 'None'),(Row 'horse' $false 'OutOfRange'),(Row 'hireA' $true 'Self' $true),(Row 'hireAHorse' $true 'None'),(Row 'hireB' $true 'None'),(Row 'hireBHorse' $true 'None'),(Row 'main' $false 'OutOfRange'))
    pause=[ordered]@{before=(World 17.0);after=(World 17.0);held=$true;gameSecondsBefore=50.0;gameSecondsAfter=50.0}
    refused=[ordered]@{available=$false;visible=$true;before=(Unit 'hireA' @("$G/111") @() 0);everyBefore=(EveryOf (World 16.5));gameSecondsBefore=51.0;commandAction='Standard'
        acted=$true;finished=$true;result='Fail';gameSecondsAfter=51.0;after=(Unit 'hireA' @("$G/111") @() 0);everyAfter=(EveryOf (World 16.4));world=(World 16.4)}
    second=[ordered]@{range=@((Row 'rider' $true 'None'),(Row 'horse' $false 'OutOfRange'),(Row 'hireA' $true 'None'),(Row 'hireAHorse' $true 'None'),(Row 'hireB' $true 'Self' $true),(Row 'hireBHorse' $true 'None'),(Row 'main' $false 'OutOfRange'))
        available=$true;visible=$true;before=(Unit 'hireB' @("$G/222") @() 1);everyBefore=(EveryOf (World 11.5));commandAction='Standard';acted=$true;finished=$true;result='Success'
        after=(Unit 'hireB' @("$G/222") @() 0);everyAfter=(EveryOf (SecondWorld));world=(SecondWorld)}
    expiries=@([ordered]@{frame=900;gameSeconds=120.0;world=$firstExpiry},[ordered]@{frame=950;gameSeconds=126.0;world=(Clean)})
    final=(Clean);everyFinal=@();aiRestored=$true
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
function SwiftWorld([double]$Remaining) {
    @((Unit 'rider' @("$($P[2])/77") @(Share 'hireA' $Remaining $true $P[2])), (Unit 'horse' @("$($P[2])/78") @(Share 'hireA' $Remaining $true $P[2])),
      (Unit 'hireA' @("$($P[0])/1","$($P[1])/2","$($P[2])/3") @() 4), (Unit 'hireAHorse' @("$($P[2])/79") @(Share 'hireA' $Remaining $true $P[2])), (Unit 'main' @() @()))
}
$swiftCastWorld = SwiftWorld 77.9
$swiftFinal = @((Unit 'rider' @() @()), (Unit 'horse' @() @()), (Unit 'hireA' @("$($P[0])/1","$($P[1])/2","$($P[2])/3") @() 4), (Unit 'hireAHorse' @() @()), (Unit 'main' @() @()))
$swiftT = [ordered]@{olderCheckpoint=$older;hire0=@($levels);withdrawnExact=$true;autoLevelRestored=$true;rest=[ordered]@{poolBefore=1;poolAfter=5}
    range=@((Row 'rider' $true 'None'),(Row 'horse' $true 'None'),(Row 'hireA' $true 'Self' $true),(Row 'hireAHorse' $true 'None'),(Row 'main' $false 'OutOfRange'))
    cast=[ordered]@{available=$true;visible=$true;before=(Unit 'hireA' @() @() 5);everyBefore=@();commandAction='Swift';acted=$true;finished=$true;result='Success'
        after=(Unit 'hireA' @() @() 4);everyAfter=(EveryOf $swiftCastWorld);recipient=$swiftCastWorld[0];world=$swiftCastWorld}
    expiries=@([ordered]@{frame=1200;gameSeconds=300.0;world=$swiftFinal});final=$swiftFinal;everyFinal=@();aiRestored=$true;beforeShare=$swiftFinal}
$swiftReq = New-Request 'cavalier-tactician-swift' 'cav03-tactician-swift-01'
$swiftCold = Copy-Evidence ([ordered]@{owner=@{id='rider'};combatFixture=(New-Fixture 'cav03-tactician-swift-01' $swiftT)})

# Valid synthetic evidence passes, every check reported.
$sharePassed = Assert-KmcCavalierTacticianEvidence $shareReq $shareCold -PassThru
Check ($sharePassed.Count -eq 25) "valid share evidence passes all $($sharePassed.Count) independent checks"
$swiftPassed = Assert-KmcCavalierTacticianEvidence $swiftReq $swiftCold -PassThru
Check ($swiftPassed.Count -eq 39) "valid swift evidence passes all $($swiftPassed.Count) independent checks"
foreach ($name in @('swift pool 4->5','swift pool 9->10','swift pool 14->15','swift pool 19->20','swift form 8->9','swift rest (pool before 1)')) {
    Check ($swiftPassed -ccontains $name) "the swift reader reports $name on its own"
}
$swiftReq.runId = 'cav03-tactician-swift-02'; $swiftCold.combatFixture.runId = 'cav03-tactician-swift-02'
Check ($null -eq (Assert-KmcCavalierTacticianEvidence $swiftReq $swiftCold)) 'the second declared swift run passes and the reader writes nothing to the pipeline'
$swiftReq.runId = 'cav03-tactician-swift-01'; $swiftCold.combatFixture.runId = 'cav03-tactician-swift-01'
$interrupted = Copy-Evidence $shareCold
$interrupted.combatFixture.tactician.refused.finished = $false; $interrupted.combatFixture.tactician.refused.result = 'None'
$interrupted.combatFixture.tactician.refused | Add-Member interruptedUnfinished $true
$interruptedFailed = $false; try { $null = Assert-KmcCavalierTacticianEvidence $shareReq $interrupted } catch { $interruptedFailed = $_.Exception.Message -like '*share refused*' }
Check $interruptedFailed 'a refused cast that never finished and had to be interrupted is inconclusive and fails (review R5)'

function Refuse($Request, $Cold, [scriptblock]$Mutate, [string[]]$Steps, [string]$Name) {
    $copy = Copy-Evidence $Cold
    & $Mutate $copy.combatFixture.tactician $copy.combatFixture
    $message = $null
    try { Assert-KmcCavalierTacticianEvidence $Request $copy } catch { $message = $_.Exception.Message }
    $named = $null -ne $message -and @($Steps | Where-Object { !$message.Contains("$($_):") }).Count -eq 0
    Check $named "refuses $Name (reported by $($Steps -join ', '))"
}
function Unit-Of($World, [string]$Id) { @($World | Where-Object { $_.id -ceq $Id })[0] }
$leak = [pscustomobject]@{feat=$G;caster='hireA';buff='d';remaining=1.0;carries=$true;carried=1}

# Recipients, re-derived from the native range facts.
Refuse $shareReq $shareCold { param($t) $t.cast.everyAfter = @($t.cast.everyAfter | Where-Object { $_.id -cne 'horse' }) } @('share recipients') 'wrong recipient set'
Refuse $shareReq $shareCold { param($t) $t.cast.everyAfter = @($t.cast.everyAfter | Where-Object { $_.id -cne 'hireAHorse' }) } @('share recipients') 'a recipient set missing a derived-eligible pet'
Refuse $shareReq $shareCold { param($t) $t.cast.everyAfter = @($t.cast.everyAfter) + @([pscustomobject]@{id='hireBHorse';shares=@($leak)}) } @('share recipients') 'a recipient outside range'
Refuse $shareReq $shareCold { param($t) $t.cast.everyAfter = @($t.cast.everyAfter) + @([pscustomobject]@{id='stranger';shares=@($leak)}) } @('share recipients') 'a recipient outside the observed units'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.range 'hireBHorse').refusal = 'None' } @('share product refusal') 'a product admission beyond native range'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.range 'rider').refusal = 'OutOfRange' } @('share product refusal') 'a unit refused by the product but derived eligible'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.range 'horse').blind = $true } @('share product refusal','share recipients') 'a blind recipient'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.everyAfter 'rider').shares[0].remaining = 30.0 } @('share duration') 'remaining out of bounds'
Refuse $shareReq $shareCold { param($t) $t.cast.after.pool = 1 } @('share cast action') 'pool not decremented'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'hireB').shares[0].carries = $true } @('share permanent owner') 'the permanent owner carrying'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.final 'rider').shares = @($leak) } @('share final') 'a leaked share in final'
Refuse $shareReq $shareCold { param($t) $t.everyFinal = @([pscustomobject]@{id='stranger';shares=@($leak)}) } @('share final') 'a leaked share elsewhere in the area'
# The refused cast.
Refuse $shareReq $shareCold { param($t) $t.refused.everyAfter = @($t.refused.everyAfter) + @([pscustomobject]@{id='main';shares=@($leak)}) } @('share refused') 'a refused cast that created a share'
Refuse $shareReq $shareCold { param($t) $t.refused.available = $true } @('share refused') 'a refused cast that was available'
Refuse $shareReq $shareCold { param($t) $t.refused.result = 'Success' } @('share refused') 'a refused cast that succeeded'
Refuse $shareReq $shareCold { param($t) $t.refused.finished = $false } @('share refused') 'an unfinished refused cast left running'
Refuse $shareReq $shareCold { param($t) $t.refused.after.pool = 1 } @('share refused') 'a refused cast that changed the pool'
Refuse $shareReq $shareCold { param($t) $t.refused.everyAfter = @($t.refused.everyAfter | Where-Object { $_.id -cne 'rider' }) } @('share refused') 'a refused cast that removed a share'
# The second source.
Refuse $shareReq $shareCold { param($t) $r = Unit-Of $t.second.everyAfter 'rider'; $r.shares = @($r.shares | Where-Object { $_.caster -cne 'hireA' }) } @('share second keeps first') "B's cast removing A's share"
Refuse $shareReq $shareCold { param($t) $t.second.everyAfter = @($t.second.everyAfter | Where-Object { $_.id -cne 'hireBHorse' }) } @('share second recipients') "B's recipients missing an eligible unit"
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.second.everyAfter 'hireA').shares[0].remaining = 40.0 } @('share second recipients') "B's share out of bounds"
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.second.range 'hireA').refusal = 'Ally' } @('share second refusal') "B's product refusal differing from the derivation"
Refuse $shareReq $shareCold { param($t) $t.second.after.pool = 1 } @('share second action') 'a second cast without spending'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.second.world 'rider').feats = @("$G/901","$G/904") } @('share second world') 'two facts of the feat from two sources'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.second.world 'rider').shares[1].carries = $true } @('share second world') 'two carrying sources'
# Expiries and the final state.
Refuse $shareReq $shareCold { param($t) $t.expiries = @($t.expiries[1]) } @('share expiries') 'only one expiry entry'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.expiries[0].world 'rider').feats = @() } @('share expiries') 'the carried fact lost at the first expiry'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.expiries[0].world 'hireAHorse').shares = @() } @('share expiries') "B's share ending with A's"
Refuse $shareReq $shareCold { param($t) $t.expiries[1].gameSeconds = 120.0 } @('share expiries') 'expiries not strictly ordered'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.final 'horse').feats = @("$G/902") } @('share final') 'a temporary feat kept'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.final 'hireA').feats = @("$G/112") } @('share final') 'a hire whose own feat was replaced'
# Pause, movement and restoration.
Refuse $shareReq $shareCold { param($t) $t.pause.gameSecondsAfter = 50.5 } @('share pause') 'a pause with game time passing'
Refuse $shareReq $shareCold { param($t) $t.pause.held = $false } @('share pause') 'a pause that was not held'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.pause.after 'rider').shares[0].remaining = 16.0 } @('share pause') 'remaining time changing while paused'
Refuse $shareReq $shareCold { param($t) $t.everyAfterMovement = @($t.everyAfterMovement | Where-Object { $_.id -cne 'horse' }) } @('share movement') 'movement that removes a recipient'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.rangeAfterMovement 'hireBHorse').inRange = $false } @('share movement') 'no entrant crossing the boundary'
Refuse $shareReq $shareCold { param($t) $t.aiRestored = $false } @('restored') 'AI not restored'
Refuse $shareReq $shareCold { param($t) $t.autoLevelRestored = $false } @('restored') 'auto-level not restored'
# Identity, foundation and the hires.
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
# Swift.
Refuse $swiftReq $swiftCold { param($t) $t.hire0[8].picks = @($t.hire0[8].picks[0]); $t.hire0[8].visible = @($t.hire0[8].visible | Select-Object -First 3) } @('swift level 9') 'a missing pick at 9'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[8].visible = @("${std}:shown") + @($t.hire0[8].visible | Select-Object -Skip 1) } @('swift level 9','swift form 8->9') 'both forms shown at 9'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[4].poolMax = 1 } @('swift level 5','swift pool 4->5') 'the wrong pool at 5'
Refuse $swiftReq $swiftCold { param($t) $g = $t.hire0[19].picks[2].Split(':')[1]; foreach ($u in @($t.final)) { if ($u.id -ceq 'horse') { $u.feats = @("$g/9") } } } @('swift final') 'a temporary recipient (the Horse) that kept the feat'
Refuse $swiftReq $swiftCold { param($t) $t.hire0 = @($t.hire0 | Select-Object -First 19) } @('swift records','swift cast','swift recipient') 'a missing level record'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[16].master = $false } @('swift level 17') 'no Master Tactician at 17'
Refuse $swiftReq $swiftCold { param($t) $t.rest.poolAfter = 4 } @('swift rest (pool before 1)') 'a rest that left four uses'
Refuse $swiftReq $swiftCold { param($t) $t.PSObject.Properties.Remove('rest') } @('swift rest (pool before ?)') 'a missing rest record'
Refuse $swiftReq $swiftCold { param($t) $t.cast.before.pool = 4; $t.cast.after.pool = 3 } @('swift cast') 'a swift cast without five uses'
Refuse $swiftReq $swiftCold { param($t) $t.cast.commandAction = 'Standard' } @('swift cast') 'an L20 cast that is not swift'
Refuse $swiftReq $swiftCold { param($t) $t.cast.recipient.shares[0].remaining = 18.0 } @('swift recipient') 'a three-round share at 20'
Refuse $swiftReq $swiftCold { param($t) $t.cast.everyAfter = @($t.cast.everyAfter | Where-Object { $_.id -cne 'hireAHorse' }) } @('swift recipients') 'a swift recipient set missing the pet'
Refuse $swiftReq $swiftCold { param($t) (Unit-Of $t.range 'main').refusal = 'None' } @('swift product refusal') 'a swift product admission beyond range'
Refuse $swiftReq $swiftCold { param($t) (Unit-Of $t.final 'rider').feats = @("$($P[2])/77") } @('swift final') 'the untrained recipient keeping the feat'
Refuse $swiftReq $swiftCold { param($t) $t.everyFinal = @([pscustomobject]@{id='rider';shares=@($leak)}) } @('swift final') 'a swift share left in the area'
Refuse $swiftReq $swiftCold { param($t) $t.aiRestored = $false } @('restored') 'swift AI not restored'

# Independence: an action, an effect and a cleanup failure are all reported together.
Refuse $shareReq $shareCold { param($t,$f) $t.cast.after.pool = 1; (Unit-Of $t.final 'rider').shares = @($leak); $f.cleanup.pauseRestored = $false } @('share cast action','share final','cleanup') 'three independent failures at once'

# Run IDs and scenarios: only the declared runs, never another selection's.
$badReq = New-Request 'cavalier-tactician-share' 'cav03-tactician-share-05'
$copy = Copy-Evidence $shareCold; $copy.combatFixture.runId = 'cav03-tactician-share-05'
$m = $null; try { Assert-KmcCavalierTacticianEvidence $badReq $copy } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('identity:')) 'refuses an undeclared share run'
$m = $null; try { Assert-KmcCavalierTacticianEvidence (New-Request 'cavalier-challenge-types' 'cav02-challenge-types-01') $shareCold } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('scenario:')) 'refuses a non-Tactician scenario'

# Control owners: the foundation owner and every hire, distinct.
Check (((Get-KmcTacticianControlOwners $shareReq $shareCold) -join ',') -ceq 'rider,hireA,hireB') 'share control owners are the owner and both hires'
Check (((Get-KmcTacticianControlOwners $swiftReq $swiftCold) -join ',') -ceq 'rider,hireA') 'swift control owners are the owner and the hire'

# Registration: the display plan, the request reader and the dispatch keep Tactician out of the Challenge fixture reader.
foreach ($pair in @(@('cav03-tactician-share-01','cavalier-tactician-share'),@('cav03-tactician-share-02','cavalier-tactician-share'),@('cav03-tactician-share-03','cavalier-tactician-share'),@('cav03-tactician-share-04','cavalier-tactician-share'),@('cav03-tactician-share-05',''),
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
Check ($launcher.Contains("'cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-banner-aura','cavalier-banner-charge','cavalier-strike-low'") -and
    !$launcher.Contains("'cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-share'")) 'the launcher registers both Tactician scenarios once beside the typed Challenge'

if ($checks -eq 0) { throw 'No Tactician reader check ran.' }
Write-Host "PASS Cavalier Tactician reader checks $checks"
