[CmdletBinding()] param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')

# Synthetic reader cases for the Sprint 03B Banner run. Only the live game produces qualification evidence.
$checks = 0
function Check([bool]$Condition, [string]$Detail) { if (-not $Condition) { throw "FAIL $Detail" }; $script:checks++; Write-Host "PASS $Detail" }
function Copy-Evidence($Value) { ConvertFrom-Json (ConvertTo-Json -InputObject $Value -Depth 40) }

$src = [ordered]@{ producerRunId='cav02-foundation-horse-01';ownerId='rider';petId='horse';mainId='main'
    manual=@{sha256='eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba'} }
$request = [ordered]@{runId='cav03-banner-aura-01';scenario='cavalier-banner-aura';commit=('a' * 40);dllSha256=('b' * 64);cavalierCold=$src}
$ordinary = [ordered]@{id='main';blueprint=('a'*32);characterLevel=1;classes=@('fighter:1');featureCount=1;features=@('armour');featureIdentities=@('aa|1||armour');cavalierLevel=0;hasPet=$false}
$units = @('rider','horse','s5','s5Horse','s20','s20Horse','main')
$limit = 18.288
$corp = @{ rider=0.5; horse=0.9; s5=0.5; s5Horse=0.9; s20=0.5; s20Horse=0.9; main=0.5 }
# Per-unit native baselines: Will save and additional attack bonus without any Banner.
$will = @{ rider=2; horse=4; s5=1; s5Horse=4; s20=6; s20Horse=7; main=3 }
$attack = @{ rider=3; horse=5; s5=6; s5Horse=6; s20=21; s20Horse=12; main=2 }
# Existing morale on the Will save (S20's Horse holds +3: it absorbs part of the Banner, natively) and per-unit plain AoO bonuses.
$moraleWill = @{ s20Horse=@(3) }
$aooBonus = @{ horse=1 }

# Members of each source's area per phase (what the native area holds), and the active Banners per unit (hand-written from the
# scenario: blind owner in P4, sleeping S5 in P5, owner outside in P6out).
$base = @{ s5=@('rider','horse','s5','s5Horse'); s20=@('s20','s20Horse') }
$members = [ordered]@{ P1=$base; P2=@{ s5=@('rider','horse','s5','s5Horse','s20'); s20=@('rider','horse','s5','s5Horse','s20') }; P3=$base; P4=$base; P4restored=$base
    P5=$base; P5restored=$base; P6out=@{ s5=@('horse','s5','s5Horse'); s20=@('s20','s20Horse') }; P6back=$base; P7=$base }
function Active([string]$Phase, [string]$Unit) {
    if ($Unit -ceq 'main') { return 'none' }
    if ($Phase -ceq 'P2') { if ($Unit -ceq 's20Horse') { return 'none' }; return 'both' }
    if ($Unit -cin @('s20','s20Horse')) { return 's20' }
    if ($Phase -ceq 'P4' -and $Unit -ceq 'rider') { return 'none' }
    if ($Phase -ceq 'P5') { return 'none' }
    if ($Phase -ceq 'P6out' -and $Unit -ceq 'rider') { return 'none' }
    return 's5'
}
# The Banner tables at level 5 (S5) and 20 with Greater Banner (S20); both: the higher morale once.
$bonus = @{ none=@{fear=0;charm=0;compulsion=0;fearCompulsion=0;charge=0}; s5=@{fear=2;charm=0;compulsion=0;fearCompulsion=2;charge=1}
    s20=@{fear=5;charm=2;compulsion=2;fearCompulsion=5;charge=4}; both=@{fear=5;charm=2;compulsion=2;fearCompulsion=5;charge=4} }
$descriptor = @{ none=0; fear=32; charm=32768; compulsion=64; fearCompulsion=96 }

function Facts([string]$Id, [string]$Phase, [hashtable]$Members) {
    $level = if ($Id -ceq 's5') { 5 } elseif ($Id -ceq 's20') { 20 } elseif ($Id -ceq 'rider') { 1 } else { 0 }
    $effects = @(foreach ($s in @('s5','s20')) { if ($Members[$s] -ccontains $Id) {
        $instance = if ($Phase -ceq 'P6back' -and $Id -ceq 'rider' -and $s -ceq 's5') { 999 } else { 100 + [array]::IndexOf($units, $Id) + $(if ($s -ceq 's20') { 50 } else { 0 }) }
        [ordered]@{ caster=$s; area="area-$s"; instance=$instance } } })
    [ordered]@{ id=$Id; cavalier=$level; character=[Math]::Max($level,1); banner=($level -ge 5); greater=($level -ge 14); aura=($level -ge 5); lifeState='Conscious'
        conscious=!($Phase -ceq 'P5' -and $Id -ceq 's5'); sleeping=($Phase -ceq 'P5' -and $Id -ceq 's5'); prone=($Phase -ceq 'P5' -and $Id -ceq 's5'); unconscious=$false; invisible=$false
        blind=($Phase -ceq 'P4' -and $Id -ceq 'rider'); seeInvisibility=$false; effects=$effects; position=@(0,0,0) }
}
function RangeRow([string]$Source, [string]$Id, [string]$Phase, [hashtable]$Members) {
    $in = $Members[$Source] -ccontains $Id
    $distance = if ($Id -ceq $Source) { 0.0 } elseif ($Phase -ceq 'P1' -and $Source -ceq 's5' -and $Id -ceq 'rider') { $limit + $corp[$Id] - 1.0 }
        elseif ($Phase -ceq 'P1' -and $Source -ceq 's5' -and $Id -ceq 'horse') { $limit + $corp[$Id] - 0.3 } elseif ($in) { 5.0 } else { 40.0 }
    [ordered]@{ source=$Source; id=$Id; isSource=($Id -ceq $Source); ally=$true; distance=$distance; corpulence=$corp[$Id]; inRange=$in; los=$true
        blind=($Phase -ceq 'P4' -and $Id -ceq 'rider'); seeInvisibility=$false }
}
function MeasureRow([string]$Id, [string]$Phase) {
    $b = $bonus[(Active $Phase $Id)]
    $w = $will[$Id]; $a = $attack[$Id]
    $mw = @(if ($moraleWill.ContainsKey($Id)) { $moraleWill[$Id] })
    $m = if ($mw.Count) { $mw[0] } else { 0 }
    $o = if ($aooBonus.ContainsKey($Id)) { $aooBonus[$Id] } else { 0 }
    $saves = [ordered]@{}
    foreach ($k in @('none','fear','charm','compulsion','fearCompulsion')) {
        $value = if ($k -ceq 'none') { $w } else { $w + [Math]::Max($b[$k], $m) - $m }
        $saves[$k] = [ordered]@{ value=$value; descriptor=$descriptor[$k]; triggered=$true }
    }
    $side = [ordered]@{ will=$w; attack=0; hp=30; buffs=12 }
    [ordered]@{ id=$Id; will=$w; morale=[ordered]@{will=@($mw);attack=@()}; attackFloor=-1; effects=@(); before=$side; saves=$saves; target=$(if ($Id -ceq 'main') { 'rider' } else { 'main' }); weapon=('c'*32)
        attacks=[ordered]@{ nonCharge=[ordered]@{value=$a;computed=$true;result='Hit';charge=$false;opportunity=$false;weaponRuleTriggered=$false}
            charge=[ordered]@{value=($a + $b.charge);computed=$true;result='Hit';charge=$true;opportunity=$false;weaponRuleTriggered=$false}
            opportunityOnly=[ordered]@{value=($a + $o);computed=$true;result='Hit';charge=$false;opportunity=$true;weaponRuleTriggered=$false}
            opportunity=[ordered]@{value=($a + $o);computed=$true;result='Hit';charge=$true;opportunity=$true;weaponRuleTriggered=$false} }
        after=$side }
}
function Phase([string]$Name) {
    $m = $members[$Name]
    [ordered]@{ name=$Name; settle=[ordered]@{frames=25;realSeconds=0.5;gameSeconds=0.5;settled=$true}; frame=1000; gameSeconds=60.0
        sources=@((Facts 's5' $Name $m),(Facts 's20' $Name $m)); world=@($units | ForEach-Object { Facts $_ $Name $m })
        range=@(foreach ($s in @('s5','s20')) { foreach ($u in $units) { RangeRow $s $u $Name $m } }); units=@($units | ForEach-Object { MeasureRow $_ $Name })
        areas=@(foreach ($s in @('s5','s20')) { [ordered]@{ id="area-$s"; caster=$s; ended=$false; units=@(@($m[$s]) + @('npc-elsewhere')) } }) }
}
function Levels([string]$Id, [int]$Count) {
    @(1..$Count | ForEach-Object { [ordered]@{ id=$Id; cavalier=$_; character=$_; banner=($_ -ge 5); greater=($_ -ge 14); aura=($_ -ge 5); lifeState='Conscious'; effects=@() } })
}
$finalMembers = @{ s5=@('s5','s5Horse','s20','s20Horse'); s20=@('s5','s5Horse','s20','s20Horse') }
$banner = [ordered]@{
    injections=@([ordered]@{phase='P4';unit='rider';condition='Blindness';before=$false;during=$true;after=$false},
        [ordered]@{phase='P5';unit='s5';condition='Sleeping';before=$false;during=$true;after=$false})
    olderCheckpoint=[ordered]@{id='rider';cavalier=1;character=1;banner=$false;greater=$false;aura=$false}
    hire0=(Levels 's5' 5); hire1=(Levels 's20' 20); withdrawnExact=$true; autoLevelRestored=$true
    hires=[ordered]@{s5='s5';s20='s20';s5Horse='s5Horse';s20Horse='s20Horse'}; guard=[ordered]@{save=@();attack=@();sleep=@()}
    geometry=[ordered]@{fits=$true;boundsHeld=$true;humanoidBound=1.0;horseBound=1.5;hireCorpulence=@(0.5,0.5,0.9,0.9)}
    placement=[ordered]@{limit=$limit;origin=@(0,0,0);far=@(40,0,0);near=@(2,0,0)}
    phases=@($members.Keys | ForEach-Object { Phase $_ })
    final=[ordered]@{ settle=[ordered]@{frames=40;realSeconds=1.0;gameSeconds=1.0;settled=$true}; sources=@((Facts 's5' 'final' $finalMembers),(Facts 's20' 'final' $finalMembers))
        world=@($units | ForEach-Object { Facts $_ 'final' $finalMembers }); range=@(foreach ($s in @('s5','s20')) { foreach ($u in $units) { RangeRow $s $u 'final' $finalMembers } })
        party=@('main','rider','s5','s20') }
    injectionsReleased=$true; aiRestored=$true
}
$fixture = [ordered]@{runId='cav03-banner-aura-01';candidate=('a' * 40);dll=('b' * 64);sourceRun='cav02-foundation-horse-01';sourceSha256=$src.manual.sha256
    rider='rider';horse='horse';control='main';initialChallenge=[ordered]@{feature=$true;featureCount=1;abilities=1;resourceMax=1;resourceLeft=1;marks=0}
    controlIdentityBefore=$ordinary;controlIdentityAfter=$ordinary;controlBefore=[ordered]@{feature=$false;featureCount=0;abilities=0;resourceMax=0;resourceLeft=0;marks=0}
    levels=@();weaponObserverErrors=@();petLevels=@();stage=13
    cleanup=[ordered]@{targetRemoved=$null;groupRemoved=$null;factionRemoved=$null;peerMemoryRemoved=$null;memoryRemoved=$null;brainReleased=$null
        sleeplessReleased=$null;aiRestored=$null;pairAiRestored=$null;pauseRestored=$true;errors=@()}
    banner=$banner}
$valid = Copy-Evidence ([ordered]@{ combatFixture=$fixture; owner=[ordered]@{id='rider'} })
$req = Copy-Evidence $request

$passed = Assert-KmcCavalierBannerEvidence $req $valid -PassThru
Check ($passed.Count -ge 40) "valid synthetic Banner evidence passes every check ($($passed.Count))"
foreach ($name in @('banner 4->5','greater 13->14','P2 max morale','P3 restored once','P4 blind','P5 asleep','P6 re-entry','P7 once','final','membership P1','values P2')) {
    Check ($passed -ccontains $name) "the check '$name' ran on the valid evidence"
}

# Each targeted mutation must fail, and fail by the named check.
function Expect-Failure([string]$Check, [string]$Label, [scriptblock]$Mutate, $Request = $req) {
    $copy = Copy-Evidence $valid
    & $Mutate $copy.combatFixture.banner $copy
    $message = $null
    try { Assert-KmcCavalierBannerEvidence $Request $copy } catch { $message = $_.Exception.Message }
    $entries = if ($message) { @(($message -replace '^Banner evidence failed \d+ check\(s\): ', '') -split ' \|\| ') } else { @() }
    Check (@($entries | Where-Object { $_.StartsWith($Check + ': ', [StringComparison]::Ordinal) }).Count -eq 1) "$Label fails '$Check'"
}
function PhaseOf($B, [string]$Name) { @($B.phases | Where-Object { $_.name -ceq $Name })[0] }
function UnitOf($Rows, [string]$Id) { @($Rows | Where-Object { $_.id -ceq $Id })[0] }

Expect-Failure 'banner 4->5' 'a Banner at level 4' { param($b) $b.hire0[3].banner = $true; $b.hire0[3].aura = $true }
Expect-Failure 'greater 13->14' 'Greater Banner missing at 14' { param($b) $b.hire1[13].greater = $false }
Expect-Failure 'older checkpoint' 'a retroactive Banner on the foundation owner' { param($b) $b.olderCheckpoint.banner = $true }
Expect-Failure 'membership P1' 'a derived member without its effect' { param($b) (UnitOf (PhaseOf $b 'P1').world 'horse').effects = @() }
Expect-Failure 'P1 values' 'no fear bonus for a member in P1' { param($b) (UnitOf (PhaseOf $b 'P1').units 'rider').saves.fear.value = 2 }
Expect-Failure 'P1 values' 'no charge bonus in P1' { param($b) (UnitOf (PhaseOf $b 'P1').units 'horse').attacks.charge.value = 5 }
Expect-Failure 'values P1' 'a bonus on a charged attack of opportunity' { param($b) (UnitOf (PhaseOf $b 'P1').units 's5').attacks.opportunity.value = 7 }
Expect-Failure 'P2 max morale' 'two Banners summed' { param($b) (UnitOf (PhaseOf $b 'P2').units 'rider').saves.fear.value = 9 }
Expect-Failure 'P3 restored once' 'the stronger effect left behind' { param($b) $u = UnitOf (PhaseOf $b 'P3').world 'rider'; $u.effects = @($u.effects) + @([pscustomobject]@{caster='s20';area='area-s20';instance=5}) }
Expect-Failure 'P4 blind' 'a bonus while blind' { param($b) (UnitOf (PhaseOf $b 'P4').units 'rider').saves.fear.value = 4 }
Expect-Failure 'P5 asleep' 'a bonus from a sleeping source' { param($b) (UnitOf (PhaseOf $b 'P5').units 'horse').attacks.charge.value = 6 }
Expect-Failure 'P5 asleep' 'the Sleeping injection never removed' { param($b) $b.injections[1].after = $true }
Expect-Failure 'P6 re-entry' 're-entry keeps the old effect instance' { param($b) (UnitOf (PhaseOf $b 'P6back').world 'rider').effects[0].instance = 100 }
Expect-Failure 'P7 once' 'Greater Banner added to the fear bonus' { param($b) (UnitOf (PhaseOf $b 'P7').units 's20Horse').saves.fearCompulsion.value = 14 }
Expect-Failure 'final' 'the main character keeps a Banner effect' { param($b) (UnitOf $b.final.world 'main').effects = @([pscustomobject]@{caster='s5';area='area-s5';instance=1}) }
Expect-Failure 'withdrawn exact' 'the private publication left in place' { param($b) $b.withdrawnExact = $false }
Expect-Failure 'restored' 'the AI lease not restored' { param($b) $b.aiRestored = $false }
Expect-Failure 'guard' 'a blocking native handler' { param($b) $b.guard.save = @('rider:abc:SaveSuccessIfBonus') }
Expect-Failure 'side effects' 'a lasting change of the Will save' { param($b) (UnitOf (PhaseOf $b 'P2').units 'horse').after.will = 9 }
Expect-Failure 'unrelated' 'a bonus on a save without a descriptor' { param($b) $u = UnitOf (PhaseOf $b 'P1').units 'rider'; $u.saves.none.value = 4; foreach ($k in 'fear','charm','compulsion','fearCompulsion') { $u.saves.$k.value = [int]$u.saves.$k.value + 2 } }
Expect-Failure 'placement P1' 'the Horse well inside the boundary' { param($b) (@((PhaseOf $b 'P1').range | Where-Object { $_.source -ceq 's5' -and $_.id -ceq 'horse' }))[0].distance = 15.0 }
Expect-Failure 'main outside' 'the main character inside a Banner' { param($b) (@((PhaseOf $b 'P3').range | Where-Object { $_.source -ceq 's5' -and $_.id -ceq 'main' }))[0].inRange = $true }
Expect-Failure 'P7 once' 'unexplained pre-existing morale absorbing the bonus' { param($b) (UnitOf (PhaseOf $b 'P7').units 's20Horse').morale.will = @() }
Expect-Failure 'area range P1' 'the native area disagrees with the range helper' { param($b) $a = @((PhaseOf $b 'P1').areas | Where-Object { $_.caster -ceq 's5' })[0]; $a.units = @($a.units | Where-Object { $_ -cne 'horse' }) }
Expect-Failure 'guard' 'attack probes skipped by a guard handler' { param($b) $b.guard.attack = @('rider:abc:AddTargetBeforeAttackRollTrigger'); foreach ($p in $b.phases) { foreach ($u in $p.units) { $u.PSObject.Properties.Remove('attacks'); $u | Add-Member attackSkipped 'guard' } } }
Expect-Failure 'restored' 'release recorded while the condition remains' { param($b) $b.injections[0].after = $true }
Expect-Failure 'geometry' 'a placement that did not fit' { param($b) $b.geometry.fits = $false }
Expect-Failure 'values P3' 'a charge bonus at the difficulty floor' { param($b) $u = UnitOf (PhaseOf $b 'P3').units 'rider'; $u.attackFloor = 5 }
Expect-Failure 'P5 asleep' 'the source still prone after waking' { param($b) (UnitOf (PhaseOf $b 'P5restored').world 's5').prone = $true }
Expect-Failure 'main unchanged' 'the main character gains a fear bonus in one phase' { param($b) (UnitOf (PhaseOf $b 'P2').units 'main').saves.fear.value = 5 }
Expect-Failure 'phases' 'an unsettled phase' { param($b) (PhaseOf $b 'P6out').settle.settled = $false }
Expect-Failure 'hire levels' 'the S20 hire stopped at 19' { param($b) $b.hire1 = @($b.hire1[0..18]) }
Expect-Failure 'identity' 'an undeclared run' { param($b) } (Copy-Evidence ([ordered]@{runId='cav03-banner-aura-03';scenario='cavalier-banner-aura';commit=('a' * 40);dllSha256=('b' * 64);cavalierCold=$src}))

# Control owners: the foundation owner and both hires, distinct.
Check (((Get-KmcBannerControlOwners $req $valid) -join ',') -ceq 'rider,s5,s20') 'control owners are the owner and both hires'

# Registration: request reader, display plan, stable session, dispatch and launcher.
foreach ($pair in @(@('cav03-banner-aura-01','cavalier-banner-aura'),@('cav03-banner-aura-02','cavalier-banner-aura'),@('cav03-banner-aura-03',''))) {
    Check ((Get-KmcCavalierPlannedScenario $pair[0]) -ceq $pair[1]) "display plan maps $($pair[0]) to '$($pair[1])'"
}
Check ((@(Get-KmcSprint03StableAttempts) -ccontains 'cav03-banner-aura-01') -and (@(Get-KmcSprint03StableAttempts) -ccontains 'cav03-banner-aura-02')) 'both Banner runs carry the stable-session guard'
foreach ($rel in @('runtime/Test-RuntimeGameResult.ps1','runtime/Test-RuntimeResult.ps1')) {
    $lines = [IO.File]::ReadAllLines((Join-Path $PSScriptRoot $rel))
    $challenge = @($lines | Where-Object { $_.Contains('{ Assert-KmcCavalierCombatFixtureEvidence $request') })
    $own = @($lines | Where-Object { $_.Contains("-ceq 'cavalier-banner-aura') { Assert-KmcCavalierBannerEvidence `$request") })
    Check ($challenge.Count -eq 1 -and !$challenge[0].Contains('cavalier-banner') -and $own.Count -eq 1) "$rel dispatches Banner to its own reader only"
}
$gameResult = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeGameResult.ps1'))
Check ($gameResult.Contains("elseif (`$request.scenario -ceq 'cavalier-banner-aura') { Get-KmcBannerControlOwners `$request `$holder }")) 'the game result reads the Banner control owners'
$requestReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeRequest.ps1'))
Check ($requestReader.Contains("(`$request.scenario -ceq 'cavalier-banner-aura' -and `$request.runId -cnotin @('cav03-banner-aura-01','cav03-banner-aura-02'))")) 'the request reader admits exactly the two Banner runs'
$launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1'))
Check ($launcher.Contains("'cavalier-tactician-swift','cavalier-banner-aura','cavalier-strike-low'") -and
    !$launcher.Contains("'cavalier-banner-aura','cavalier-banner-aura'")) 'the launcher registers the Banner scenario once beside the Tactician scenarios'
$protocol = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Diagnostics\RuntimeProtocol.cs'))
Check ($protocol.Contains('if (scenario == CavalierBannerAuraScenario) return run == "cav03-banner-aura-01" || run == "cav03-banner-aura-02";')) 'the protocol declares exactly the two Banner runs'

if ($checks -eq 0) { throw 'No Banner reader check ran.' }
Write-Host "PASS Cavalier Banner reader checks $checks"
