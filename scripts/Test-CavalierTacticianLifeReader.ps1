[CmdletBinding()] param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')

# Synthetic reader cases for the Sprint 03A Tactician life run (cavalier-tactician-life). Only the live game produces
# qualification evidence; these cases prove that the reader derives its expectations from the recorded native facts and fails
# each broken fact by its own named check.
$checks = 0
function Check([bool]$Condition, [string]$Detail) { if (-not $Condition) { throw "FAIL $Detail" }; $script:checks++; Write-Host "PASS $Detail" }
function Copy-Evidence($Value) { ConvertFrom-Json (ConvertTo-Json -InputObject $Value -Depth 40) }

$CD = '992fd59da1783de49b135ad89142c6d7'; $X = 'd26eb8ab2aabd0e45a4d7eec0340bbce'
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
function Share([string]$Caster, [double]$Remaining, [bool]$Carries, [int]$Carried) { [ordered]@{feat=$CD;caster=$Caster;buff=('d'*32);remaining=$Remaining;carries=$Carries;carried=$(if ($Carries) { $Carried } else { 0 })} }
# One unit as the driver records it: its teamwork feats (guid/identity), the identities of its facts of the shared feat, shares and life.
function LUnit([string]$Id, [string[]]$Feats, [int[]]$FeatFacts, [object[]]$Shares, [string[]]$Picks = @(), [int]$Level = 0, [int]$Pool = 0, [bool]$Dead = $false) {
    [ordered]@{id=$Id;cavalier=$Level;character=[Math]::Max($Level,1);tactician=($Level -gt 0);greater=($Level -ge 9);master=$false;pool=$Pool;poolMax=$Pool;picks=@($Picks)
        feats=@($Feats);shares=@($Shares);visible=@();standard=0;swift=0;conscious=!$Dead;position=@(0,0,0);featFacts=@($FeatFacts);dead=$Dead;finallyDead=$false
        lifeState=$(if ($Dead) { 'Dead' } else { 'Conscious' })}
}
function EveryOf($World) { ,@($World | Where-Object { @($_.shares).Count -gt 0 } | ForEach-Object { [ordered]@{id=$_.id;shares=@($_.shares)} }) }
function Row([string]$Id, [bool]$In, [string]$Refusal, [bool]$IsCaster = $false) {
    [ordered]@{id=$Id;isCaster=$IsCaster;ally=$true;conscious=$true;blind=$false;casterHidden=$false;distance=3.0;corpulence=0.5;inRange=$In;los=$true;refusal=$Refusal}
}
$aOwn = @("$CD/111"); $bPick = @("1:$X")
# The world at a moment: whether the owner, A's Horse and B carry A's share, A's Horse dead, B's permanent pick taken.
function World([double]$Remaining, [bool]$Shared, [bool]$HorseDead, [bool]$BOwns) {
    $rider = if ($Shared) { LUnit 'rider' @("$CD/901") @(901) @(Share 'hireA' $Remaining $true 901) } else { LUnit 'rider' @() @() @() }
    $aHorse = if ($HorseDead) { LUnit 'hireAHorse' @() @() @() -Dead $true } elseif ($Shared) { LUnit 'hireAHorse' @("$CD/903") @(903) @(Share 'hireA' $Remaining $true 903) } else { LUnit 'hireAHorse' @() @() @() }
    $b = if ($BOwns) { LUnit 'hireB' @("$X/222","$CD/950") @(950) @(if ($Shared) { Share 'hireA' $Remaining $false 0 }) @("1:$X","9:$CD") 9 }
        elseif ($Shared) { LUnit 'hireB' @("$X/222","$CD/905") @(905) @(Share 'hireA' $Remaining $true 905) $bPick 8 }
        else { LUnit 'hireB' @("$X/222") @() @() $bPick 8 }
    @($rider, (LUnit 'horse' @() @() @()), (LUnit 'hireA' $aOwn @(111) @() @("1:$CD") 1 $(if ($Shared) { 0 } else { 1 })), $aHorse, $b, (LUnit 'hireBHorse' @() @() @()), (LUnit 'main' @() @() @()))
}
# One native measurement. The owner's partner is A at 1.2 m (inside 5 ft plus its footprint); B and A's Horse lie beyond 5 m plus theirs.
function Cmd([string]$Initiator, [int]$InitiatorSize, [string]$Target, [bool]$Shared, [bool]$BOwns) {
    $targetHas = $Target -ceq 'hireA' -or $Shared
    $facts = @(if ($Target -ceq 'hireA') { 111 } elseif ($Shared) { 901 })
    $partner = if ($Target -ceq 'rider') { [ordered]@{id='hireA';distance=1.2;corpulence=0.5;los=$true;dead=$false;untargetable=$false;enemy=$false;hasFact=$true;size=4} }
        else { [ordered]@{id='rider';distance=1.2;corpulence=0.5;los=$true;dead=$false;untargetable=$false;enemy=$false;hasFact=$Shared;size=4} }
    $near = @($partner, [ordered]@{id='hireB';distance=7.6;corpulence=0.5;los=$true;dead=$false;untargetable=$false;enemy=$false;hasFact=($Shared -or $BOwns);size=4},
        [ordered]@{id='hireAHorse';distance=7.4;corpulence=0.9;los=$true;dead=!$Shared -and $BOwns;untargetable=$false;enemy=$false;hasFact=$Shared;size=5})
    $bonus = if (!$targetHas -or !$partner.hasFact) { 0 } elseif ($InitiatorSize -gt 4) { 4 } else { 2 }
    $base = if ($Target -ceq 'rider') { 20 } else { 21 }
    $other = [ordered]@{bonus=1;fact=('c'*32);identity=55}
    $sources = @($other) + @(if ($targetHas) { [ordered]@{bonus=$bonus;fact=$CD;identity=$facts[0]} })
    [ordered]@{initiator=$Initiator;target=$Target;initiatorSize=$InitiatorSize;targetSize=4;targetHasFeat=$targetHas;targetFeatFacts=@($facts);soloTactics=$false
        near=$near;triggered=$true;result=($base + 1 + $bonus);additional=(1 + $bonus);flatFooted=$false;sources=$sources}
}
function Phase([string]$Name, [bool]$Shared, [bool]$BOwns) {
    [ordered]@{name=$Name;frame=1;gameSeconds=1.0;guard=@();rows=@((Cmd 'main' 4 'rider' $Shared $BOwns),(Cmd 'horse' 5 'rider' $Shared $BOwns),(Cmd 'main' 4 'hireA' $Shared $BOwns),(Cmd 'horse' 5 'hireA' $Shared $BOwns))}
}

$clean = World 0 $false $false $false
$cast = World 17.9 $true $false $false
$dead = World 16.0 $true $true $false
$levelled = World 12.0 $true $true $true
$final = World 0 $false $true $true
$older = LUnit 'rider' @() @() @(); $older.cavalier = 1
$hireA = LUnit 'hireA' $aOwn @(111) @() @("1:$CD") 1 1
$hireB = foreach ($L in 1..8) { $r = LUnit 'hireB' @("$X/222") @() @() $bPick $L 1; $r.character = $L; $r }
$lifeT = [ordered]@{
    olderCheckpoint=$older;feat="$CD/CoordinatedDefense"
    native=[ordered]@{component='Kingmaker.Designers.Mechanics.Facts.CoordinatedDefense';radius=5;partnerFact=$CD;prerequisites=@();shareStaysOnDeath=$false;trueDeath=$false}
    hire0=@($hireA);hire1=@($hireB);withdrawnExact=$true;autoLevelRestored=$true
    hires=[ordered]@{a='hireA';b='hireB';aHorse='hireAHorse';bHorse='hireBHorse'}
    leaseRestores=@($true,$true);aiRestored=$true
    layout=[ordered]@{originsTried=1;crowdedOrigins=0;bystanders=0;origin=@(0,0,0);distances=@(1.2,7.6,7.9)}
    beforeShare=$clean
    range=@((Row 'rider' $true 'None'),(Row 'horse' $false 'OutOfRange'),(Row 'hireA' $true 'Caster' $true),(Row 'hireAHorse' $true 'None'),(Row 'hireB' $true 'None'),(Row 'hireBHorse' $false 'OutOfRange'),(Row 'main' $false 'OutOfRange'))
    phases=@((Phase 'none' $false $false),(Phase 'share' $true $false),(Phase 'after' $false $true))
    cast=[ordered]@{available=$true;visible=$true;before=$hireA;everyBefore=@();gameSecondsBefore=40.0;commandAction='Standard';acted=$true;finished=$true;result='Success'
        gameSecondsAfter=41.0;after=(LUnit 'hireA' $aOwn @(111) @() @("1:$CD") 1 0);everyAfter=(EveryOf $cast);world=$cast}
    death=[ordered]@{unit='hireAHorse';path='UnitState.MarkedForDeath (ContextActionKillTarget)';before=(World 16.5 $true $false $false);everyBefore=(EveryOf (World 16.5 $true $false $false))
        gameSecondsBefore=42.0;frames=12;deadAtFrame=2;after=$dead;everyAfter=(EveryOf $dead);gameSecondsAfter=43.0}
    levelUp=[ordered]@{before=$dead[4];everyBefore=(EveryOf $dead);gameSecondsBefore=43.0;rows=@([ordered]@{level=9;classLevel=9});petLevels=@()
        after=$levelled[4];everyAfter=(EveryOf $levelled);gameSecondsAfter=44.0;world=$levelled}
    expiries=@([ordered]@{frame=900;gameSeconds=60.0;world=$final});final=$final;everyFinal=@()
}
$req = New-Request 'cavalier-tactician-life' 'cav03-tactician-life-01'
$cold = Copy-Evidence ([ordered]@{owner=@{id='rider'};combatFixture=(New-Fixture 'cav03-tactician-life-01' $lifeT)})

# Valid synthetic evidence passes, every check reported.
$passed = Assert-KmcCavalierTacticianLifeEvidence $req $cold -PassThru
Check ($passed.Count -eq 28) "valid life evidence passes all $($passed.Count) independent checks"
$req.runId = 'cav03-tactician-life-02'; $cold.combatFixture.runId = 'cav03-tactician-life-02'
Check ($null -eq (Assert-KmcCavalierTacticianLifeEvidence $req $cold)) 'the second declared life run passes and the reader writes nothing to the pipeline'
$req.runId = 'cav03-tactician-life-01'; $cold.combatFixture.runId = 'cav03-tactician-life-01'
# A StayOnDeath share would have to stay, with its one carried fact: the native flag decides, not the product.
$stay = Copy-Evidence $cold; $stay.combatFixture.tactician.native.shareStaysOnDeath = $true
$m = $null; try { Assert-KmcCavalierTacticianLifeEvidence $req $stay } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('life death buff rule:') -and $m.Contains('life death no leak:')) 'a recorded StayOnDeath share blueprint makes the removal at death a failure'

function Refuse([scriptblock]$Mutate, [string[]]$Steps, [string]$Name) {
    $copy = Copy-Evidence $cold
    & $Mutate $copy.combatFixture.tactician $copy.combatFixture
    $message = $null
    try { Assert-KmcCavalierTacticianLifeEvidence $req $copy } catch { $message = $_.Exception.Message }
    $named = $null -ne $message -and @($Steps | Where-Object { !$message.Contains("$($_):") }).Count -eq 0 -and
        ([regex]::Matches($message, 'check\(s\)')).Count -eq 1 -and $message.StartsWith("Tactician life evidence failed $($Steps.Count) check(s)")
    Check $named "refuses $Name (reported by exactly $($Steps -join ', '))"
}
function Unit-Of($World, [string]$Id) { @($World | Where-Object { $_.id -ceq $Id })[0] }
function Row-Of($T, [string]$Phase, [string]$Initiator, [string]$Target) { @((Phase-Of $T $Phase).rows | Where-Object { $_.initiator -ceq $Initiator -and $_.target -ceq $Target })[0] }
function Phase-Of($T, [string]$Name) { @($T.phases | Where-Object { $_.name -ceq $Name })[0] }
$leak = [pscustomobject]@{feat=$CD;caster='hireA';buff='d';remaining=1.0;carries=$false;carried=0}

# (1) The real teamwork effect, derived from the native component inputs.
Refuse { param($t) $r = Row-Of $t 'share' 'horse' 'rider'; @($r.sources | Where-Object { $_.fact -ceq $CD })[0].bonus = 2; $r.additional = 3; $r.result = 23 } @('life effect share') 'a +2 where the Large initiator is larger than both (native +4)'
Refuse { param($t) foreach ($r in @((Phase-Of $t 'share').rows | Where-Object { $_.target -ceq 'rider' })) { @($r.near | Where-Object { $_.id -ceq 'hireA' })[0].distance = 3.0 } } @('life adjacency','life effect share') 'a partner adjacent only under the metre reading (ambiguous radius)'
Refuse { param($t) foreach ($r in @((Phase-Of $t 'share').rows | Where-Object { $_.target -ceq 'rider' })) { @($r.near | Where-Object { $_.id -ceq 'hireA' })[0].los = $false } } @('life adjacency','life effect share') 'a bonus recorded through a partner without line of sight'
Refuse { param($t) $r = Row-Of $t 'after' 'main' 'rider'; $r.targetHasFeat = $true; $r.targetFeatFacts = @(901) } @('life effect after') 'the owner still holding the feat after the share ended'
Refuse { param($t) (Phase-Of $t 'none').guard = @('rider:abc:Some.Lasting.Handler'); (Phase-Of $t 'none').rows = @() } @('life effect none','life effect baseline') 'a measurement skipped by a lasting-effect handler'
Refuse { param($t) $r = Row-Of $t 'share' 'main' 'hireA'; $r.result = $r.result + 1 } @('life effect baseline') 'a defence that changed apart from its bonus sources'
Refuse { param($t) $t.native.radius = 10 } @('life feat') 'a native radius other than the dump''s 5'
Refuse { param($t) $t.native.prerequisites = @('PrerequisiteFeature') } @('life feat') 'a feat with a prerequisite at level 1'
# Recipients and the cast.
Refuse { param($t) $t.cast.everyAfter = @($t.cast.everyAfter | Where-Object { $_.id -cne 'hireB' }) } @('life recipients') 'a derived recipient (B) without the share'
Refuse { param($t) $t.cast.after.pool = 1 } @('life cast action') 'a cast that did not spend its use'
Refuse { param($t) foreach ($r in $t.hire1) { $r.picks = @("1:$CD") } } @('life hires','life level-up before','life level-up pick') 'a second hire already trained in the feat'
# (2) Death during the share.
Refuse { param($t) (Unit-Of $t.death.after 'hireAHorse').shares = @($leak) } @('life death buff rule') 'a share without StayOnDeath kept by the dead Horse'
Refuse { param($t) (Unit-Of $t.death.after 'hireAHorse').featFacts = @(903) } @('life death buff rule','life death no leak') 'a carried fact left on the dead Horse without its share'
Refuse { param($t) (Unit-Of $t.death.after 'hireAHorse').dead = $false; (Unit-Of $t.death.after 'hireAHorse').lifeState = 'Conscious' } @('life death native') 'a recipient that never died'
Refuse { param($t) $t.death.everyAfter = @($t.death.everyAfter | Where-Object { $_.id -cne 'rider' }) } @('life death no leak') "a death that ended another recipient's share"
Refuse { param($t) (Unit-Of $t.death.after 'hireA').feats = @("$CD/112") } @('life death caster') "the caster's own feat replaced at the death"
# (3) Level-up during the share.
Refuse { param($t) $t.levelUp.after.featFacts = @(905,950) } @('life level-up fact','life final') 'a level-up that duplicated the fact'
Refuse { param($t) $t.levelUp | Add-Member fault 'InvalidOperationException: The native controller refused CoordinatedDefense' } @('life level-up pick') 'a refused permanent pick'
Refuse { param($t) $t.levelUp.after.picks = @("1:$X","9:$X") } @('life level-up pick','life final') 'another feat at the level-9 selection'
Refuse { param($t) $t.levelUp.after.shares[0].carries = $true } @('life level-up share') 'a share still carrying beside the permanent pick'
Refuse { param($t) $t.levelUp.after.shares = @() } @('life level-up share') 'a share that ended before the level-up finished'
Refuse { param($t) $t.levelUp.before.shares = @() } @('life level-up before') 'a level-up without an active share'
Refuse { param($t) (Unit-Of $t.final 'hireB').featFacts = @(); (Unit-Of $t.final 'hireB').feats = @("$X/222") } @('life final') 'a permanent feat lost when the share ended'
Refuse { param($t) (Unit-Of $t.final 'rider').featFacts = @(901) } @('life final') 'the untrained owner keeping the temporary fact'
Refuse { param($t) $t.everyFinal = @([pscustomobject]@{id='rider';shares=@($leak)}) } @('life expiries') 'a share left in the area'
# Restoration and identity.
Refuse { param($t) $t.leaseRestores = @($true,$false) } @('restored') 'the death-time AI lease not restored'
Refuse { param($t,$f) $f.sourceSha256 = ('0' * 64) } @('identity') 'another foundation Manual'
Refuse { param($t,$f) $f.cleanup.errors = @('pause') } @('cleanup') 'a cleanup fault'
# Independence: an effect, a death and a level-up failure are reported together.
Refuse { param($t) $t.native.radius = 10; (Unit-Of $t.death.after 'hireA').feats = @("$CD/112"); $t.levelUp.rows = @() } @('life feat','life death caster','life level-up pick') 'three independent failures at once'

# Run IDs and scenarios: only the declared runs; each reader keeps to its own scenarios.
$m = $null; $copy = Copy-Evidence $cold; $copy.combatFixture.runId = 'cav03-tactician-life-03'
try { Assert-KmcCavalierTacticianLifeEvidence (New-Request 'cavalier-tactician-life' 'cav03-tactician-life-03') $copy } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('identity:')) 'refuses an undeclared life run'
$m = $null; try { Assert-KmcCavalierTacticianEvidence $req $cold } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('scenario:')) 'the share and swift reader refuses the life scenario'
Check (((Get-KmcTacticianControlOwners $req $cold) -join ',') -ceq 'rider,hireA,hireB') 'life control owners are the owner and both hires'
foreach ($pair in @(@('cav03-tactician-life-01','cavalier-tactician-life'),@('cav03-tactician-life-02','cavalier-tactician-life'),@('cav03-tactician-life-03',''))) {
    Check ((Get-KmcCavalierPlannedScenario $pair[0]) -ceq $pair[1]) "display plan maps $($pair[0]) to '$($pair[1])'"
}
Check (((Get-KmcSprint03StableAttempts) | Where-Object { $_ -clike 'cav03-tactician-life-*' }) -join ',' -ceq 'cav03-tactician-life-01,cav03-tactician-life-02') 'both life runs carry the stable-session protection'
foreach ($rel in @('runtime/Test-RuntimeGameResult.ps1','runtime/Test-RuntimeResult.ps1')) {
    $lines = [IO.File]::ReadAllLines((Join-Path $PSScriptRoot $rel))
    $life = @($lines | Where-Object { $_.Contains('Assert-KmcCavalierTacticianLifeEvidence') })
    Check ($life.Count -eq 1 -and $life[0].Contains("elseif (`$request.scenario -ceq 'cavalier-tactician-life')")) "$rel dispatches the life run to its own reader only"
}
$launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1'))
Check ($launcher.Contains("'cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life') -or (`$Scenario -ceq 'cavalier-strike-dual'") -and
    ([regex]::Matches($launcher, "'cavalier-tactician-swift','cavalier-tactician-life','cavalier-strike-low'")).Count -eq 13) 'the launcher authorizes the life hires and lists the life run wherever the Tactician runs are'
$protocol = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Diagnostics\RuntimeProtocol.cs'))
Check ($protocol.Contains('if (scenario == CavalierTacticianLifeScenario) return run == "cav03-tactician-life-01" || run == "cav03-tactician-life-02";') -and
    $protocol.Contains('scenario == CavalierTacticianSwiftScenario || scenario == CavalierTacticianLifeScenario;')) 'the protocol declares exactly the two life runs as a Tactician scenario'

if ($checks -eq 0) { throw 'No Tactician life reader check ran.' }
Write-Host "PASS Cavalier Tactician life reader checks $checks"
