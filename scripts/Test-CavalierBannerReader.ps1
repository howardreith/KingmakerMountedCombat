[CmdletBinding()] param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')

# Reader cases for the Sprint 03B Banner runs (cavalier-banner-aura, cavalier-banner-charge). Only the live game produces
# qualification evidence. The synthetic records follow the driver's own field schema, checked here against the driver source
# (writer/reader agreement); the placement geometry and the edge records are produced by the driver's own writers in the compiled
# product (scripts/cavalier/CavalierProbe.cs BannerWriterRecords) and serialized with its own JSON settings.
$checks = 0
function Check([bool]$Condition, [string]$Detail) { if (-not $Condition) { throw "FAIL $Detail" }; $script:checks++; Write-Host "PASS $Detail" }
function Copy-Evidence($Value) { ConvertFrom-Json (ConvertTo-Json -InputObject $Value -Depth 40) }
$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))

# --- The production writers, offline: the compiled product and the native assemblies it was built against.
$layout = (Get-Content -Raw -LiteralPath (Join-Path ([IO.Path]::GetFullPath((Join-Path $repoRoot '..\..'))) 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$managed = Join-Path (Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data') 'Managed'
$dll = Join-Path $repoRoot ('bin\' + $Configuration + '\KingmakerMountedCombat.dll')
if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw ('Built product missing: ' + $dll) }
$script:resolving = @{}
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($sender, $eventArgs)
    $short = ($eventArgs.Name -split ',')[0]
    if ($short.EndsWith('.resources') -or $script:resolving.ContainsKey($short)) { return $null }
    $loaded = @([AppDomain]::CurrentDomain.GetAssemblies() | Where-Object { $_.GetName().Name -eq $short }) | Select-Object -First 1
    if ($loaded) { return $loaded }
    $script:resolving[$short] = $true
    try {
        foreach ($dir in @($managed, (Join-Path $managed 'UnityModManager'))) { $path = Join-Path $dir ($short + '.dll'); if (Test-Path -LiteralPath $path) { return [Reflection.Assembly]::LoadFile($path) } }
        return $null
    } finally { $script:resolving.Remove($short) } })
[Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll')) | Out-Null
$kmc = [Reflection.Assembly]::LoadFile($dll)
if (-not ('CavalierChassisProbe' -as [type])) {
    Add-Type -Path (Join-Path $PSScriptRoot 'cavalier\CavalierProbe.cs') -ReferencedAssemblies @((Join-Path $managed 'Assembly-CSharp.dll'), (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.dll'), (Join-Path $managed 'UnityEngine.UI.dll'), (Join-Path $managed 'Newtonsoft.Json.dll'), (Join-Path $managed 'UnityModManager/0Harmony12.dll'), (Join-Path $managed 'UnityModManager/0Harmony.dll'), 'System.Runtime.Serialization', 'System.Core')
}
$writerJson = [CavalierChassisProbe]::BannerWriterRecords($kmc)
$written = ConvertFrom-Json $writerJson
Check ($writerJson.Contains('"plan"') -and $writerJson.Contains('"limit"') -and !$writerJson.Contains('"placement"')) 'the production writer serializes the plan (with its limit) under geometry, never a placement sibling'
Check ([Math]::Abs([double]$written.geometry.plan.limit - 18.288) -lt 0.001) 'the production plan limit is 60 feet (18.288 m, compared independently)'

# --- Synthetic records following the driver's schema.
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
$edges = @{ Ein=$written.edges[0]; Eon=$written.edges[1]; Eout=$written.edges[2] }
$onMember = [bool]$edges.Eon.member

# Members of each source's area per phase (what the native area holds), and the active Banners per unit (hand-written from the
# scenario: blind owner in P4, sleeping S5 in P5, owner outside in P6out, blinded S5 in P8, the Horse on the edge line).
$base = @{ s5=@('rider','horse','s5','s5Horse'); s20=@('s20','s20Horse') }
$noHorse = @{ s5=@('rider','s5','s5Horse'); s20=@('s20','s20Horse') }
$memberSets = [ordered]@{ P1=$base; P2=@{ s5=@('rider','horse','s5','s5Horse','s20'); s20=@('rider','horse','s5','s5Horse','s20') }; P3=$base; P4=$base; P4restored=$base
    P5=$base; P5restored=$base; P6out=@{ s5=@('horse','s5','s5Horse'); s20=@('s20','s20Horse') }; P6back=$base; P7=$base; P8=$base
    Ein=$base; Eon=$(if ($onMember) { $base } else { $noHorse }); Eout=$noHorse }
function Active([string]$Phase, [string]$Unit) {
    if ($Unit -ceq 'main' -or $Phase -ceq 'endNone') { return 'none' }
    if ($Phase -ceq 'endBoth') { return 'both' }
    if ($Phase -ceq 'P2') { if ($Unit -ceq 's20Horse') { return 'none' }; return 'both' }
    if ($Unit -cin @('s20','s20Horse')) { return 's20' }
    if ($Phase -ceq 'P4' -and $Unit -ceq 'rider') { return 'none' }
    if ($Phase -ceq 'P5') { return 'none' }
    if ($Phase -ceq 'P6out' -and $Unit -ceq 'rider') { return 'none' }
    if ($Phase -ceq 'P8' -and $Unit -ceq 's5') { return 'none' }
    if ($Unit -ceq 'horse' -and $memberSets[$Phase].s5 -cnotcontains 'horse') { return 'none' }
    return 's5'
}
# The Banner tables at level 5 (S5) and 20 with Greater Banner (S20); both: the higher morale once.
$bonus = @{ none=@{fear=0;charm=0;compulsion=0;fearCompulsion=0;charge=0}; s5=@{fear=2;charm=0;compulsion=0;fearCompulsion=2;charge=1}
    s20=@{fear=5;charm=2;compulsion=2;fearCompulsion=5;charge=4}; both=@{fear=5;charm=2;compulsion=2;fearCompulsion=5;charge=4} }
$descriptor = @{ none=0; fear=32; charm=32768; compulsion=64; fearCompulsion=96 }
$positions = @{ rider=@(-8.8,0,15.3); horse=@(9.4,0,16.3); s5=@(0,0,0); s5Horse=@(1.5,0,-2.6); s20=@(-23,0,-5); s20Horse=@(-24.5,0,-7.6); main=@(0,0,-29) }

function EffectRow([string]$Caster, [int]$Instance) { [ordered]@{ caster=$Caster; area="area-$Caster"; instance=$Instance; icon=$true; name='Banner'; hidden=$false } }
function Effects([string]$Id, [string]$Phase, [hashtable]$Members) {
    ,@(foreach ($s in @('s5','s20')) { if ($Members[$s] -ccontains $Id) {
        $instance = if ($Phase -ceq 'P6back' -and $Id -ceq 'rider' -and $s -ceq 's5') { 999 } else { 100 + [array]::IndexOf($units, $Id) + $(if ($s -ceq 's20') { 50 } else { 0 }) }
        EffectRow $s $instance } })
}
function Position([string]$Id, [string]$Phase) {
    if ($Id -ceq 'horse' -and $edges.ContainsKey($Phase)) { return @($edges[$Phase].at) }
    return $positions[$Id]
}
function Facts([string]$Id, [string]$Phase, [hashtable]$Members) {
    $level = if ($Id -ceq 's5') { 5 } elseif ($Id -ceq 's20') { 20 } elseif ($Id -ceq 'rider') { 1 } else { 0 }
    $effects = Effects $Id $Phase $Members
    [ordered]@{ id=$Id; cavalier=$level; character=[Math]::Max($level,1); banner=($level -ge 5); greater=($level -ge 14); aura=($level -ge 5); lifeState='Conscious'
        conscious=!($Phase -ceq 'P5' -and $Id -ceq 's5'); sleeping=($Phase -ceq 'P5' -and $Id -ceq 's5'); unconscious=$false; prone=($Phase -ceq 'P5' -and $Id -ceq 's5'); invisible=$false
        blind=(($Phase -ceq 'P4' -and $Id -ceq 'rider') -or ($Phase -ceq 'P8' -and $Id -ceq 's5')); seeInvisibility=$false; effects=$effects
        listeners=[ordered]@{ save=$effects.Count; attack=$effects.Count }; position=(Position $Id $Phase) }
}
function RangeRow([string]$Source, [string]$Id, [string]$Phase, [hashtable]$Members) {
    $in = $Members[$Source] -ccontains $Id
    $distance = if ($Id -ceq $Source) { 0.0 } elseif ($Phase -ceq 'P1' -and $Source -ceq 's5' -and $Id -ceq 'rider') { $limit + $corp[$Id] - 1.0 }
        elseif ($Phase -ceq 'P1' -and $Source -ceq 's5' -and $Id -ceq 'horse') { $limit + $corp[$Id] - 0.3 }
        elseif ($Source -ceq 's5' -and $Id -ceq 'horse' -and $edges.ContainsKey($Phase)) { $p = @($edges[$Phase].at); [Math]::Sqrt([double]$p[0] * [double]$p[0] + [double]$p[2] * [double]$p[2]) }
        elseif ($in) { 5.0 } else { 40.0 }
    [ordered]@{ source=$Source; id=$Id; isSource=($Id -ceq $Source); ally=$true; distance=$distance; corpulence=$corp[$Id]; inRange=$in; los=$true
        blind=(($Phase -ceq 'P4' -and $Id -ceq 'rider') -or ($Phase -ceq 'P8' -and $Id -ceq 's5')); seeInvisibility=$false; conscious=!($Phase -ceq 'P5' -and $Id -ceq 's5')
        effects=(Effects $Id $Phase $Members) }
}
function MeasureRow([string]$Id, [string]$Phase, [hashtable]$Members) {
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
    function Swing($Value, [bool]$Charge, [bool]$Opportunity) { [ordered]@{ value=$Value; computed=$true; result='Hit'; charge=$Charge; opportunity=$Opportunity; weaponRuleTriggered=$false } }
    [ordered]@{ id=$Id; will=$w; morale=[ordered]@{will=@($mw);attack=@()}; attackFloor=-1; effects=(Effects $Id $Phase $Members); before=$side; saves=$saves
        target=$(if ($Id -ceq 'main') { 'rider' } else { 'main' }); weapon=('c'*32)
        attacks=[ordered]@{ nonCharge=(Swing $a $false $false); charge=(Swing ($a + $b.charge) $true $false); opportunityOnly=(Swing ($a + $o) $false $true); opportunity=(Swing ($a + $o) $true $true) }
        after=$side }
}
function Settle { [ordered]@{frames=25;realSeconds=0.5;gameSeconds=0.5;settled=$true} }
function Census([string]$Phase, [hashtable]$Members) { ,@(foreach ($u in $units) { $e = Effects $u $Phase $Members; if ($e.Count) { [ordered]@{ id=$u; effects=$e } } }) }
function Areas([hashtable]$Members) { ,@(foreach ($s in @('s5','s20')) { [ordered]@{ id="area-$s"; caster=$s; ended=$false; units=@(@($Members[$s]) + @('npc-elsewhere')) } }) }
function Phase([string]$Name) {
    $m = $memberSets[$Name]
    $p = [ordered]@{ name=$Name; settle=(Settle); frame=1000; gameSeconds=60.0
        sources=@((Facts 's5' $Name $m),(Facts 's20' $Name $m)); world=@($units | ForEach-Object { Facts $_ $Name $m })
        range=@(foreach ($s in @('s5','s20')) { foreach ($u in $units) { RangeRow $s $u $Name $m } }); areas=(Areas $m); census=(Census $Name $m) }
    if ($edges.ContainsKey($Name)) { $p.edge = $edges[$Name] }
    $p.units = @($units | ForEach-Object { MeasureRow $_ $Name $m })
    $p
}
function Levels([string]$Id, [int]$Count) {
    @(1..$Count | ForEach-Object { $f = Facts $Id 'level' @{ s5=@(); s20=@() }; $f.cavalier=$_; $f.character=$_; $f.banner=($_ -ge 5); $f.greater=($_ -ge 14); $f.aura=($_ -ge 5); $f })
}
$finalMembers = @{ s5=@('s5','s5Horse','s20','s20Horse'); s20=@('s5','s5Horse','s20','s20Horse') }
$banner = [ordered]@{
    injections=@([ordered]@{phase='P4';unit='rider';condition='Blindness';before=$false;during=$true;after=$false},
        [ordered]@{phase='P5';unit='s5';condition='Sleeping';before=$false;during=$true;after=$false},
        [ordered]@{phase='P8';unit='s5';condition='Blindness';before=$false;during=$true;after=$false})
    olderCheckpoint=(Facts 'rider' 'older' @{ s5=@(); s20=@() })
    geometry=$written.geometry
    hire0=(Levels 's5' 5); hire1=(Levels 's20' 20); withdrawnExact=$true; autoLevelRestored=$true
    hires=[ordered]@{s5='s5';s20='s20';s5Horse='s5Horse';s20Horse='s20Horse'}; guard=[ordered]@{save=@();attack=@();sleep=@()}
    phases=@($memberSets.Keys | ForEach-Object { Phase $_ })
    final=[ordered]@{ settle=(Settle); sources=@((Facts 's5' 'final' $finalMembers),(Facts 's20' 'final' $finalMembers))
        world=@($units | ForEach-Object { Facts $_ 'final' $finalMembers }); range=@(foreach ($s in @('s5','s20')) { foreach ($u in $units) { RangeRow $s $u 'final' $finalMembers } })
        areas=(Areas $finalMembers); census=(Census 'final' $finalMembers); party=@('main','rider','s5','s20') }
    injectionsReleased=$true; aiRestored=$true
}
# The ends: S20 (with its Horse) dismissed beside the living S5, both holding the switched-off effects of its ended area; S20 back with a
# new area and its Horse beyond both, then inside; the same after the native cleanup; then S5 dead.
$endSets = [ordered]@{ removed=@{ s5=@('s5','s5Horse'); s20=@() }; rejoinedOut=@{ s5=@('s5','s5Horse','s20'); s20=@('s5','s5Horse','s20') }
    rejoinedIn=$finalMembers; cleaned=$finalMembers; death=@{ s5=@(); s20=@('s5Horse','s20','s20Horse') } }
function EndState([string]$Name, [int]$Frame) {
    $set = $endSets[$Name]; $left = @('s20','s20Horse'); $away = $Name -ceq 'removed'
    $fix = { param($Effects) foreach ($e in @($Effects)) { if ($e.caster -ceq 's20') { $e.area = 'area-s20-new'; $e.instance += 500 } } }
    $orphan = { param($Id) if ($Name -cin @('removed','rejoinedOut','rejoinedIn') -and $Id -cin $left) { EffectRow 's20' (150 + [array]::IndexOf($units, $Id)) } }
    $world = @(foreach ($u in $units) {
        $row = Facts $u 'end' $set; & $fix $row.effects
        if ($u -ceq 's5' -and $Name -ceq 'death') { $row.lifeState = 'Dead'; $row.conscious = $false; $row.aura = $false }
        $row.effects = @(@($row.effects) + @(& $orphan $u))
        $n = if ($away -and $u -cin $left) { 0 } else { $row.effects.Count }; $row.listeners = [ordered]@{ save=$n; attack=$n }
        $row })
    $areas = @(foreach ($s in 's5','s20') { if ($set[$s].Count) { [ordered]@{ id=$(if ($s -ceq 's20') { 'area-s20-new' } else { 'area-s5' }); caster=$s; ended=$false; units=@($set[$s]) } } })
    $state = [ordered]@{ name=$Name; settle=(Settle); frame=$Frame; world=$world; inGame=@($units | Where-Object { !$away -or $_ -cnotin $left }); finallyDead=@(if ($Name -ceq 'death') { 's5' }); areas=$areas
        # The native unit pool's enumerator skips units out of the game (EntityPoolEnumerator.MoveNext).
        census=@($world | Where-Object { $_.effects.Count -and (!$away -or $_.id -cnotin $left) } | ForEach-Object { [ordered]@{ id=$_.id; effects=$_.effects } }) }
    if ($Name -cin @('rejoinedOut','rejoinedIn','cleaned')) {
        $state.sources = @($world | Where-Object { $_.id -cin @('s5','s20') })
        $state.range = @(foreach ($s in 's5','s20') { foreach ($u in $units) { $r = RangeRow $s $u 'end' $set; $r.effects = @($world | Where-Object { $_.id -ceq $u })[0].effects; $r } })
        # Every member of both areas takes S20's higher values once; the Horse outside and everyone else none.
        $state.units = @(foreach ($u in $units) { $m = MeasureRow $u $(if ($set.s20 -ccontains $u) { 'endBoth' } else { 'endNone' }) $set; $m.effects = @($world | Where-Object { $_.id -ceq $u })[0].effects; $m })
    }
    $state
}
$frame = 5000; $banner.ends = [ordered]@{}; foreach ($name in $endSets.Keys) { $banner.ends[$name] = EndState $name $frame; $frame += 100 }
$banner.pauseCycle = [ordered]@{ before=$false; during=$true; after=$false }
$fixture = [ordered]@{runId='cav03-banner-aura-01';candidate=('a' * 40);dll=('b' * 64);sourceRun='cav02-foundation-horse-01';sourceSha256=$src.manual.sha256
    rider='rider';horse='horse';control='main';initialChallenge=[ordered]@{feature=$true;featureCount=1;abilities=1;resourceMax=1;resourceLeft=1;marks=0}
    controlIdentityBefore=$ordinary;controlIdentityAfter=$ordinary;controlBefore=[ordered]@{feature=$false;featureCount=0;abilities=0;resourceMax=0;resourceLeft=0;marks=0}
    levels=@();weaponObserverErrors=@();petLevels=@();stage=13
    cleanup=[ordered]@{targetRemoved=$null;groupRemoved=$null;factionRemoved=$null;peerMemoryRemoved=$null;memoryRemoved=$null;brainReleased=$null
        sleeplessReleased=$null;aiRestored=$null;pairAiRestored=$null;pauseRestored=$true;errors=@()}
    banner=$banner}
$valid = Copy-Evidence ([ordered]@{ combatFixture=$fixture; owner=[ordered]@{id='rider'} })
$req = Copy-Evidence $request

# --- The Banner charge record (combatFixture.bannerCharge beside the strike's own rolls).
function ChargeActor([string]$Id, [int]$Effects, [int]$Ac, [int]$Buff, [bool]$InRange, [int]$Frame = 2000) {
    $e = @(if ($Effects) { EffectRow 'rider' (200 + [array]::IndexOf(@('rider','horse','main'), $Id)) })
    [ordered]@{ id=$Id; frame=$Frame; range=[ordered]@{ source='rider'; id=$Id; isSource=($Id -ceq 'rider'); ally=$true; distance=4.0; corpulence=$corp[$Id]; inRange=$InRange; los=$true
            blind=$false; seeInvisibility=$false; conscious=$true; effects=$e }
        effects=$e; listeners=[ordered]@{save=$e.Count;attack=$e.Count}; ac=$Ac; chargeBuff=$Buff; bannerStats=@(); moraleAttack=@(); position=@(1,0,1) }
}
function ChargeRoll([string]$Part, [string]$Actor, [int]$Roll, [bool]$Charge, [int[]]$Stock, [int[]]$Cavalier, [int]$Banner, [int]$Ac, [int]$Buff) {
    $e = @(EffectRow 'rider' (200 + [array]::IndexOf(@('rider','horse','main'), $Actor)))
    $mods = @(if ($Banner) { [ordered]@{ value=$Banner; descriptor='Morale'; caster='rider'; component='$KMC_Cavalier_Banner_Bonus' } })
    [ordered]@{ part=$Part; frame=3000 + $Roll; actor=$Actor; target='foe'; roll=$Roll; attack=$Roll + 500; charge=$Charge; opportunity=$false; d20=11; hit=$true
        attackBonus=9; calculation=[ordered]@{ innerResult=9; result=9; concealment=0; flanking=0; shootIntoCombat=0; bab=6; playerFaction=$true; trueDeath=$false }
        stock=@($Stock); cavalier=@($Cavalier); banner=$mods; morale=@(if ($Banner) { [ordered]@{ value=$Banner; source=('d'*32); banner=$true } })
        effects=$e; listeners=[ordered]@{save=1;attack=1}; blind=$false; ac=$Ac; chargeBuff=$Buff; bannerStats=@(if ($Banner) { "AdditionalAttackBonus:Morale:$Banner" }) }
}
function OrderState($Manual, $Last) { [ordered]@{ manual=$Manual; last=$Last; idle=$true; hold=$false; standard=5.9; move=0.0; swift=0.0; reactions=1 } }
function ChargePart {
    [ordered]@{ ability='c78506dd0e14f7c45a599990e4e65038'; lane=[ordered]@{ point=@(8,0,0); radius=8.0; angle=90; tried=1; sourceDistance=7.6; targetDistance=8.0 }
        before=(ChargeActor 'main' 1 0 0 $true 3025); click=3026; shell=41; acts=@([ordered]@{ actor='main'; target='foe'; command=41; frame=3026; tick=99; actionType='Standard' }); terminal=3040; result='Success'; acted=$true; travel=6.6
        order=[ordered]@{ actor='main'; target='foe'; command=41; frame=3040; before=(OrderState 'foe' 'foe'); stopped=$true; after=(OrderState $null $null) }
        rolls=@(31); handed=77; terminalAC=-2; expiry=3400; after=(ChargeActor 'main' 1 0 0 $true 3400) }
}
function StrikeSource([string]$Caster, [int]$Level, [bool]$Self) { [ordered]@{ caster=$Caster; level=$Level; conscious=$true; sleeping=$false; unconscious=$false; invisible=$false; self=$Self; ally=$true } }
function StrikeRow([int]$Roll, [bool]$Charge) {
    [ordered]@{ roll=$Roll; charge=$Charge; opportunity=$false; bannerEffects=@((StrikeSource 'rider' 6 $true)); bannerBlind=$false; bannerSeeInvisibility=$false
        banner=@(if ($Charge) { [ordered]@{ value=1; descriptor='Morale'; caster='rider' } }); recordVersion=2 }
}
# The phase after the native dismount: the level 6 source on foot, its Horse and the main character (which holds +1 on fear of its own).
function DismountedPhase {
    $three = @('rider','horse','main'); $k = @{ rider=200; horse=201; main=202 }
    $world = @(foreach ($u in $three) {
        $row = Facts $u 'dismounted' @{ s5=@(); s20=@() }
        if ($u -ceq 'rider') { $row.cavalier = 6; $row.character = 6; $row.banner = $true; $row.aura = $true }
        $row.effects = @(EffectRow 'rider' $k[$u]); $row.listeners = [ordered]@{ save=1; attack=1 }; $row })
    $rows = @(foreach ($u in $three) {
        $row = MeasureRow $u 'P7' @{ s5=@(); s20=@() }
        $row.effects = @(EffectRow 'rider' $k[$u])
        $own = if ($u -ceq 'main') { 1 } else { 0 }
        foreach ($x in @(@('none',0),@('fear',[Math]::Max(2,$own)),@('charm',0),@('compulsion',0),@('fearCompulsion',[Math]::Max(2,$own)))) { $row.saves[$x[0]].value = $will[$u] + $x[1] }
        $row.attacks.charge.value = $row.attacks.nonCharge.value + 1
        $row })
    [ordered]@{ name='dismounted'; settle=(Settle); frame=3600; gameSeconds=90.0; sources=@($world[0]); world=$world
        range=@(foreach ($u in $three) { $r = RangeRow 's5' $u 'P7' @{ s5=@('rider','horse','main'); s20=@() }; $r.source = 'rider'; $r.isSource = ($u -ceq 'rider'); $r.effects = @(EffectRow 'rider' $k[$u]); $r })
        areas=@([ordered]@{ id='area-rider'; caster='rider'; ended=$false; units=$three }); census=@(foreach ($w in $world) { [ordered]@{ id=$w.id; effects=$w.effects } }); units=$rows; unpaired=$true }
}
$chargeAreas = @([ordered]@{ id='area-rider'; caster='rider'; ended=$false; units=@('rider','horse','main') })
$bannerCharge = [ordered]@{
    source=[ordered]@{ id='rider'; cavalier=6; character=6; banner=$true; greater=$false; aura=$true; lifeState='Conscious'; conscious=$true; sleeping=$false; unconscious=$false
        prone=$false; invisible=$false; blind=$false; seeInvisibility=$false; effects=@(EffectRow 'rider' 200); listeners=[ordered]@{save=1;attack=1}; position=@(0,0,0) }
    before=@((ChargeActor 'rider' 1 0 0 $true),(ChargeActor 'horse' 1 0 0 $true),(ChargeActor 'main' 1 0 0 $true)); areasBefore=$chargeAreas; errors=@()
    rolls=@((ChargeRoll 'cavalier' 'rider' 21 $true @(2) @(2) 1 0 66),(ChargeRoll 'cavalier' 'rider' 22 $false @(2) @() 0 0 66),(ChargeRoll 'ally' 'main' 31 $true @(2) @() 1 -2 77))
    afterCavalier=@((ChargeActor 'rider' 1 0 0 $true),(ChargeActor 'horse' 1 0 0 $true),(ChargeActor 'main' 1 0 0 $true))
    ally=(ChargePart)
    cleanup=@((ChargeActor 'rider' 1 0 0 $true 3410),(ChargeActor 'horse' 1 0 0 $true 3410),(ChargeActor 'main' 1 0 0 $true 3410)); dismounted=@((DismountedPhase))
    census=@(foreach ($u in 'rider','horse','main') { [ordered]@{ id=$u; effects=@(EffectRow 'rider' (200 + [array]::IndexOf(@('rider','horse','main'), $u))) } }); areasAfter=$chargeAreas
}
$chargeValid = Copy-Evidence ([ordered]@{ combatFixture=[ordered]@{ runId='cav03-banner-charge-01'; rider='rider'; horse='horse'; control='main'
    foe=[ordered]@{ id='foe'; blueprint=('e'*32) }
    strike=[ordered]@{ rolls=@((StrikeRow 21 $true),(StrikeRow 22 $false)) }; bannerCharge=$bannerCharge
    mounted=[ordered]@{ dismounted=$true; dismountFrame=3500; dismountedFrame=3520 } }; owner=[ordered]@{id='rider'} })
$chargeReq = Copy-Evidence ([ordered]@{runId='cav03-banner-charge-01';scenario='cavalier-banner-charge';commit=('a' * 40);dllSha256=('b' * 64);cavalierCold=$src})

# --- Writer/reader agreement: every object kind of both records has exactly the fields the driver writes (its JObject initializers
# and keyed assignments, read from the driver source, with the JSON type of each value where the writing expression shows it), every
# writer in the Banner driver files is covered by a kind, the dynamic keys (the save kinds, the hire records) come from the driver's
# own lists, and the foreign records the readers read (the strike rows and their Banner fields, the foe) carry only their writers' fields.
# The scan runs in compiled code (C# 5, Add-Type): every JObject initializer's top-level keys with their value expressions, every keyed
# assignment with its expression, each attributed to the enclosing method (declared at class-member indentation) and numbered per method.
if (-not ('KmcWriterShapeScanner' -as [type])) {
    Add-Type -TypeDefinition @"
using System.Collections.Generic;
using System.Text.RegularExpressions;
public sealed class KmcWriterInit { public string Id; public List<string> Keys = new List<string>(); public Dictionary<string, string> Exprs = new Dictionary<string, string>(); }
public sealed class KmcWriterAssign { public string Id; public string Key; public string Expr; }
public static class KmcWriterShapeScanner {
    static string MethodAt(List<KeyValuePair<int, string>> methods, int index) {
        string name = ""; foreach (var m in methods) { if (m.Key <= index) name = m.Value; else break; } return name;
    }
    public static void Scan(string text, List<KmcWriterInit> inits, List<KmcWriterAssign> assigns) {
        var methods = new List<KeyValuePair<int, string>>();
        foreach (Match m in Regex.Matches(text, @"(?m)^ {8}(?:private|internal|public)[^\r\n=;]*?\s(\w+)\s*\(")) methods.Add(new KeyValuePair<int, string>(m.Index, m.Groups[1].Value));
        var count = new Dictionary<string, int>();
        foreach (Match match in Regex.Matches(text, @"new JObject \{")) {
            int i = match.Index + match.Length - 1, depth = 0, paren = 0, from = -1; string key = null;
            var init = new KmcWriterInit();
            while (i < text.Length) {
                char c = text[i];
                if (c == '[' && depth == 1 && paren == 0 && text[i + 1] == '"') {
                    int end = text.IndexOf("\"]", i + 2); key = text.Substring(i + 2, end - i - 2); init.Keys.Add(key);
                    from = text.IndexOf('=', end) + 1; i = from; continue;
                }
                if (c == '/' && text[i + 1] == '/') { i = text.IndexOf('\n', i); continue; }
                if (c == '"' || c == '\'') { char q = c; i++; while (text[i] != q) { if (text[i] == '\\') i++; i++; } i++; continue; }
                if (c == '(') paren++;
                else if (c == ')') paren--;
                else if (c == '{') depth++;
                else if (c == '}') { depth--; if (depth == 0) { if (key != null) init.Exprs[key] = text.Substring(from, i - from).Trim(); break; } }
                else if (c == ',' && depth == 1 && paren == 0 && key != null) { init.Exprs[key] = text.Substring(from, i - from).Trim(); key = null; }
                i++;
            }
            string method = MethodAt(methods, match.Index);
            int n; count.TryGetValue(method, out n); count[method] = n + 1;
            init.Id = method + "#" + n;
            inits.Add(init);
        }
        foreach (Match match in Regex.Matches(text, @"\b(\w+)\[""(\w+)""\]\s*=(?!=)([^;]*);"))
            assigns.Add(new KmcWriterAssign { Id = MethodAt(methods, match.Index) + ":" + match.Groups[1].Value, Key = match.Groups[2].Value, Expr = match.Groups[3].Value.Trim() });
    }
}
"@
}
function Get-KmcWriterShapes([string[]]$Paths) {
    $inits = New-Object 'System.Collections.Generic.List[KmcWriterInit]'
    $assigns = New-Object 'System.Collections.Generic.List[KmcWriterAssign]'
    foreach ($path in $Paths) { [KmcWriterShapeScanner]::Scan([IO.File]::ReadAllText($path), $inits, $assigns) }
    return [pscustomobject]@{ inits = @($inits | ForEach-Object { [pscustomobject]@{ id = $_.Id; keys = @($_.Keys); exprs = $_.Exprs } })
        assigns = @($assigns | ForEach-Object { [pscustomobject]@{ id = $_.Id; key = $_.Key; expr = $_.Expr } }) }
}
# The JSON type a writing expression produces, where it is evident; '' when it is not (that field's type is then not checked).
function Get-KmcExprType([string]$Expr) {
    $e = ($Expr -replace '\s+', ' ').Trim()
    if ($e -match '^(new JArray|BannerVector\(|BannerEffectRows\(|BannerAreas\(|BannerCensus\(|BannerMorale\(|BannerResidual\(|StrikeBannerEffects\(|StrikeBannerModifiers\(|act\.Acts$|rolls\.Rows$|phases$)') { return 'array' }
    if ($e -match '^(new JObject|BannerFacts\(|BannerRange\(|BannerListeners\(|BannerSideState\(|BannerPlanRecord\(|BannerChargeActor\(|BannerChargeLane\(|BannerSave\(|BannerAttack\(|BannerEdgeObserve|NativeAttackBonusEvidence\.Capture\()') { return 'object' }
    if ($e -match '^(true|false)$|\.HasFact\(|\.HasCondition\(|^BannerConscious\(|ReferenceEquals\(|\.IsCharge\b|\.IsAttackOfOpportunity\b|\.IsTriggererd$|\.IsHit$|IsUnitInRange\(|CheckLOS\(|\.IsAlly\(|\.IsEnded$|\.Active$|IsHiddenInUI$|\.IsActed$|\.IsCharging$|Prone\.Active$|!= null$|<=|>=|&&|\|\||^!|\.Contains\(') { return 'bool' }
    if ($e -match '^(StrikeId\(|StrikeArmor\(|Time\.frameCount$|\(int\)|\(long\)|BannerDistance\(|RuntimeHelpers\.GetHashCode\(|elapsedSeconds|limit$|plan\.(Limit|Away|EdgeBearing)$|BannerHumanoidCorpulenceBound$|BannerHorseCorpulenceBound$|(owner|horse|main)Corp$|candidates$|bystanders$|tried$|crowded$|aim$|attempts$|corpulence$|radius$|angle$|frames$|gameSeconds$)|\.Corpulence$|\.TotalSeconds$|GetClassLevel\(|\.CharacterLevel$|\.ModifiedValue|\.ModValue$|\.Bonus$|\.AttackBonus$|\.StatValue$|\.HPLeft$|\.Count$|\.StandardAction$') { return 'number' }
    if ($e -match '\.UniqueId$|\.AssetGuid$|\.ToString\(\)$|^"|^(name|intended|unit|source|area|part)$|\.Name$|SourceComponent$') { return 'string' }
    return ''
}
function Test-KmcJsonType($Value, [string]$Type) {
    switch ($Type) {
        'array' { return $Value -is [array] }
        'object' { return $null -eq $Value -or $Value -is [pscustomobject] }
        'bool' { return $Value -is [bool] }
        'number' { return (Test-KmcBannerNumber $Value) }
        'string' { return $null -eq $Value -or $Value -is [string] }
    }
    return $true
}
$diag = Join-Path $repoRoot 'src\KingmakerMountedCombat\Diagnostics'
$bannerWriters = @((Join-Path $diag 'RuntimeAutomationHost.CavalierBanner.cs'), (Join-Path $diag 'RuntimeAutomationHost.CavalierBannerCharge.cs'))
$shapes = Get-KmcWriterShapes ($bannerWriters + @((Join-Path $diag 'RuntimeAutomationHost.CavalierTactician.cs'), (Join-Path $diag 'NativeAttackBonusEvidence.cs'),
    (Join-Path $diag 'RuntimeAutomationHost.CavalierStrike.cs'), (Join-Path $diag 'RuntimeAutomationHost.CavalierChallengeFixture.cs')))
# Only the native stop's two writers of the rules run; that file's other writers share names with the ones above.
$ruleShapes = Get-KmcWriterShapes @(Join-Path $diag 'RuntimeAutomationHost.CavalierChallengeRules.cs')
$stopWriters = '^(EndChallengeOrder|ChallengeOrderState)[#:]'
$shapes = [pscustomobject]@{ inits = @($shapes.inits) + @($ruleShapes.inits | Where-Object { $_.id -cmatch $stopWriters }); assigns = @($shapes.assigns) + @($ruleShapes.assigns | Where-Object { $_.id -cmatch $stopWriters }) }
# Foreign writers, found by their own fields: the Sprint 02 strike roll row and the fixture's foe record.
function Get-KmcInitBySignature([string[]]$Keys, [string]$Label) {
    $found = @($shapes.inits | Where-Object { $init = $_; @($Keys | Where-Object { $init.keys -cnotcontains $_ }).Count -eq 0 })
    if ($found.Count -ne 1) { throw "The $Label writer is not found exactly once in the driver source." }
    return $found[0].id
}
$strikeRowWriter = Get-KmcInitBySignature @('roll','attackBonus','stock','sources','bannerEffects','banner') 'strike roll'
$actWriter = Get-KmcInitBySignature @('actor','target','command','frame','tick','actionType') 'command act'
$foeWriter = Get-KmcInitBySignature @('id','blueprint','group','noLoot') 'foe'
# Dynamic keys from the driver's own lists: the save kinds (into[BannerSaveKinds[i].Key]) and one hire record per ceiling (into["hire" + i]).
$bannerText = [IO.File]::ReadAllText($bannerWriters[0])
$saveKinds = @([regex]::Matches($bannerText, 'new KeyValuePair<string, SpellDescriptor>\("(\w+)"') | ForEach-Object { $_.Groups[1].Value })
$ceilings = [regex]::Match($bannerText, 'CavalierHires\(game, graph, new\[\] \{([^}]*)\}')
$endKeys = @([regex]::Matches($bannerText, 'BannerEnd\(game, graph, ends, "(\w+)"') | ForEach-Object { $_.Groups[1].Value })
$hireKeys = @(for ($i = 0; $i -lt @($ceilings.Groups[1].Value -split ',').Count; $i++) { "hire$i" })
Check ($saveKinds.Count -eq 5 -and $ceilings.Success -and $hireKeys.Count -eq 2) "the driver's dynamic keys are read from its own lists (saves: $($saveKinds -join ','); $($hireKeys -join ','))"
# Kind: the writers (initializers 'Method#n', assignments 'Method:variable'), explicit dynamic keys (x), the fields a writer adds only on
# one path (o), and subset kinds (s: foreign records the synthetic carries only in part). Where several writers build one record (the
# geometry, a phase, the final, a unit row, the injection, the Banner record), every writer's own fields are required in that record.
$kinds = [ordered]@{
    effect = @{ w=@('BannerEffectRows#0') }; listeners = @{ w=@('BannerListeners#0') }; facts = @{ w=@('BannerFacts#0') }; range = @{ w=@('BannerRange#0') }
    area = @{ w=@('BannerAreas#0') }; census = @{ w=@('BannerCensus#0') }
    unit = @{ w=@('BannerMeasureUnit#0','BannerMeasureUnit:row'); o=@('saves','savesSkipped','target','weapon','attacks','attackSkipped') }
    morale = @{ w=@('BannerMeasureUnit#1') }; attacks = @{ w=@('BannerMeasureUnit#2') }; saves = @{ w=@(); x=$saveKinds }; side = @{ w=@('BannerSideState#0') }
    save = @{ w=@('BannerSave#0') }; swing = @{ w=@('BannerAttack#0') }; settle = @{ w=@('BannerSettle#0') }
    plan = @{ w=@('BannerPlanRecord#0') }; search = @{ w=@('BannerSearchRecord:search') }; edge = @{ w=@('BannerEdgeRecord#0') }
    geometry = @{ w=@('BannerGeometryRecord#0','BannerAura:geometry','BannerGeometryPlanned:geometry','BannerGeometryHires:geometry'); o=@('error') }
    phase = @{ w=@('BannerPhase#0','BannerPhase:phase','BannerMeasured:into','BannerSettle:into'); o=@('edge') }
    final = @{ w=@('BannerAura:final','BannerSettle:into') }
    injection = @{ w=@('BannerInject#0','BannerInject:row','BannerRelease:row') }
    banner = @{ w=@('BannerAura:banner','BannerPauseCycle:banner','CavalierHires:into'); x=$hireKeys }
    hires = @{ w=@('BannerAura#0') }; guard = @{ w=@('BannerAura#1') }
    chargeRow = @{ w=@('BannerChargeRow#0') }; chargeBanner = @{ w=@('BannerChargeRow#1') }; chargeMorale = @{ w=@('BannerChargeRow#2') }
    actor = @{ w=@('BannerChargeActor#0') }; lane = @{ w=@('BannerChargeLane#0') }
    order = @{ w=@('EndChallengeOrder#0','EndChallengeOrder:order') }; orderState = @{ w=@('ChallengeOrderState#0') }
    ally = @{ w=@('BannerAllyCharge:into'); x=@('order') }; bannerCharge = @{ w=@('BannerCharge:bannerCharge','BannerDismounted:bannerCharge') }; calculation = @{ w=@('Capture#0') }
    strikeRow = @{ w=@($strikeRowWriter); s=$true }; strikeBannerEffect = @{ w=@('StrikeBannerEffects#0') }; strikeBannerModifier = @{ w=@('StrikeBannerModifiers#0') }
    foe = @{ w=@($foeWriter); s=$true }; act = @{ w=@($actWriter) }
    dismounted = @{ w=@('BannerPhase#0','BannerPhase:phase','BannerMeasured:into','BannerSettle:into','BannerDismounted:row'); o=@('edge') }
    ends = @{ w=@(); x=$endKeys }; end = @{ w=@('BannerEnd#0','BannerState:into','BannerSettle:into','BannerMeasured:into'); o=@('sources','range','units') }
    pause = @{ w=@('BannerPauseCycle#0') }
}
# Every writer of the two Banner driver files must belong to a kind, except the attachment of each record to the fixture evidence.
$bannerShapes = Get-KmcWriterShapes $bannerWriters
$exempt = '^\w+:fixtureEvidence$'
function Get-KmcKindKeys($Spec) {
    $keys = New-Object 'System.Collections.Generic.List[string]'
    $types = @{}
    foreach ($w in $Spec.w) {
        $init = @($shapes.inits | Where-Object { $_.id -ceq $w }); $assign = @($shapes.assigns | Where-Object { $_.id -ceq $w })
        if ($init.Count -eq 0 -and $assign.Count -eq 0) { throw "Writer $w is not in the driver source." }
        foreach ($i in $init) { foreach ($k in $i.keys) { if (!$keys.Contains($k)) { $keys.Add($k) }; if ($i.exprs.ContainsKey($k)) { $types[$k] = Get-KmcExprType $i.exprs[$k] } } }
        foreach ($a in $assign) { if (!$keys.Contains($a.key)) { $keys.Add($a.key) }; if (!$types.ContainsKey($a.key) -or $types[$a.key] -eq '') { $types[$a.key] = Get-KmcExprType $a.expr } }
    }
    if ($Spec.ContainsKey('x')) { foreach ($k in $Spec.x) { if (!$keys.Contains($k)) { $keys.Add($k) } } }
    return [pscustomobject]@{ keys = $keys.ToArray(); types = $types }
}
function Get-KmcEvidenceKinds($Valid, $Charge) {
    $k = [ordered]@{}; foreach ($name in $kinds.Keys) { $k[$name] = New-Object 'System.Collections.Generic.List[object]' }
    $b = $Valid.combatFixture.banner
    function Add([string]$Kind, $Objects) { foreach ($o in @($Objects)) { if ($null -ne $o) { $k[$Kind].Add($o) } } }
    function AddFacts($Rows) { foreach ($r in @($Rows)) { Add 'facts' $r; Add 'listeners' $r.listeners; Add 'effect' $r.effects } }
    Add 'banner' $b; Add 'geometry' $b.geometry; Add 'plan' $b.geometry.plan; Add 'search' $b.geometry.search; Add 'hires' $b.hires; Add 'guard' $b.guard
    Add 'injection' $b.injections; AddFacts $b.olderCheckpoint; AddFacts $b.hire0; AddFacts $b.hire1
    foreach ($holder in @($b.phases) + @($b.final)) {
        Add 'settle' $holder.settle; AddFacts $holder.sources; AddFacts $holder.world
        foreach ($r in @($holder.range)) { Add 'range' $r; Add 'effect' $r.effects }
        Add 'area' $holder.areas; foreach ($r in @($holder.census)) { Add 'census' $r; Add 'effect' $r.effects }
    }
    Add 'final' $b.final
    foreach ($p in @($b.phases)) {
        Add 'phase' $p; if ($null -ne $p.PSObject.Properties['edge']) { Add 'edge' $p.edge }
        foreach ($u in @($p.units)) { Add 'unit' $u; Add 'morale' $u.morale; Add 'side' $u.before; Add 'side' $u.after; Add 'attacks' $u.attacks; Add 'saves' $u.saves
            foreach ($s in $u.saves.PSObject.Properties) { Add 'save' $s.Value }; foreach ($s in $u.attacks.PSObject.Properties) { Add 'swing' $s.Value }; Add 'effect' $u.effects }
    }
    $c = $Charge.combatFixture.bannerCharge
    Add 'bannerCharge' $c; AddFacts $c.source; Add 'area' $c.areasBefore; Add 'area' $c.areasAfter
    foreach ($r in @($c.census)) { Add 'census' $r; Add 'effect' $r.effects }
    function AddActor($Rows) { foreach ($r in @($Rows)) { Add 'actor' $r; Add 'range' $r.range; Add 'effect' $r.effects; Add 'effect' $r.range.effects; Add 'listeners' $r.listeners } }
    AddActor $c.before; AddActor $c.afterCavalier; AddActor $c.cleanup
    Add 'ally' $c.ally; Add 'order' $c.ally.order; Add 'orderState' $c.ally.order.before; Add 'orderState' $c.ally.order.after; Add 'lane' $c.ally.lane; AddActor $c.ally.before; AddActor $c.ally.after
    foreach ($r in @($c.rolls)) { Add 'chargeRow' $r; Add 'chargeBanner' $r.banner; Add 'chargeMorale' $r.morale; Add 'effect' $r.effects; Add 'listeners' $r.listeners; Add 'calculation' $r.calculation }
    foreach ($r in @($Charge.combatFixture.strike.rolls)) { Add 'strikeRow' $r; Add 'strikeBannerEffect' $r.bannerEffects; Add 'strikeBannerModifier' $r.banner }
    Add 'foe' $Charge.combatFixture.foe; Add 'act' $c.ally.acts
    Add 'ends' $b.ends; Add 'pause' $b.pauseCycle
    foreach ($end in $b.ends.PSObject.Properties) { if ($end.Value.PSObject.Properties['units']) { Add 'unit' $end.Value.units; Add 'range' $end.Value.range; AddFacts $end.Value.sources }; Add 'end' $end.Value; AddFacts $end.Value.world; Add 'area' $end.Value.areas; foreach ($r in @($end.Value.census)) { Add 'census' $r; Add 'effect' $r.effects } }
    $d = $c.dismounted[0]; Add 'dismounted' $d; AddFacts $d.sources; AddFacts $d.world; Add 'range' $d.range; Add 'area' $d.areas; Add 'census' $d.census; Add 'unit' $d.units
    return $k
}
function Test-KmcWriterAgreement($Valid, $Charge) {
    $problems = New-Object 'System.Collections.Generic.List[string]'
    $objects = Get-KmcEvidenceKinds $Valid $Charge
    foreach ($name in $kinds.Keys) {
        $spec = $kinds[$name]
        $writer = Get-KmcKindKeys $spec
        $optional = if ($spec.ContainsKey('o')) { $spec.o } else { @() }
        if ($objects[$name].Count -eq 0) { $problems.Add("$name has no object in the records"); continue }
        foreach ($o in $objects[$name]) {
            $have = @($o.PSObject.Properties | ForEach-Object { $_.Name })
            $extra = @($have | Where-Object { $writer.keys -cnotcontains $_ })
            $missing = @(if (!$spec.ContainsKey('s')) { $writer.keys | Where-Object { $have -cnotcontains $_ -and $optional -cnotcontains $_ } })
            $mistyped = @($have | Where-Object { $writer.types.ContainsKey($_) -and $writer.types[$_] -ne '' -and !(Test-KmcJsonType $o.$_ $writer.types[$_]) } | ForEach-Object { "$_ ($($writer.types[$_]))" })
            if ($extra.Count -or $missing.Count -or $mistyped.Count) { $problems.Add("$name extra (" + ($extra -join ',') + ') missing (' + ($missing -join ',') + ') mistyped (' + ($mistyped -join ',') + ')'); break }
        }
    }
    # Every writer of the Banner driver files belongs to a kind.
    $covered = @($kinds.Values | ForEach-Object { $_.w })
    foreach ($id in @($bannerShapes.inits | ForEach-Object { $_.id }) + @($bannerShapes.assigns | ForEach-Object { $_.id }) | Sort-Object -Unique) {
        if ($covered -cnotcontains $id -and $id -cnotmatch $exempt) { $problems.Add("writer $id has no evidence kind") }
    }
    return ,$problems.ToArray()
}
$agreement = Test-KmcWriterAgreement $valid $chargeValid
Check ($agreement.Count -eq 0) ("every field of both records is exactly what the driver writes (" + $kinds.Count + " object kinds) " + ($agreement -join '; '))
# The agreement check catches the R2 shape: a reader-side sibling the driver never writes, a plan field renamed in the driver.
$bad = Copy-Evidence $valid; $bad.combatFixture.banner | Add-Member NoteProperty placement ([pscustomobject]@{ limit = 18.288 })
Check (@(Test-KmcWriterAgreement $bad $chargeValid | Where-Object { $_ -like 'banner extra (placement)*' }).Count -eq 1) 'the agreement check refuses a placement sibling the driver never writes'
$bad = Copy-Evidence $valid; $bad.combatFixture.banner.geometry.plan.PSObject.Properties.Remove('limit')
Check (@(Test-KmcWriterAgreement $bad $chargeValid | Where-Object { $_ -like 'plan extra () missing (limit)*' }).Count -eq 1) 'the agreement check refuses a plan without the limit the driver writes'
$bad = Copy-Evidence $chargeValid; $bad.combatFixture.bannerCharge.rolls[0] | Add-Member NoteProperty bannerValue 1
Check (@(Test-KmcWriterAgreement $valid $bad | Where-Object { $_ -like 'chargeRow extra (bannerValue)*' }).Count -eq 1) 'the agreement check refuses a charge-roll field the driver never writes'

$passed = Assert-KmcCavalierBannerEvidence $req $valid -PassThru
Check ($passed.Count -ge 80) "valid Banner evidence (production-written geometry and edges) passes every check ($($passed.Count))"
foreach ($id in 'cav03-banner-aura-02','cav08-banner-aura-01','cav08-banner-aura-02','cav08-banner-aura-03') {
    $freshRequest = Copy-Evidence $req
    $fresh = Copy-Evidence $valid
    $freshRequest.runId = $fresh.combatFixture.runId = $id
    $actual = Assert-KmcCavalierBannerEvidence $freshRequest $fresh -PassThru
    Check (($actual -join '|') -ceq ($passed -join '|')) ("the same Banner observations on " + $id)
}
foreach ($name in @('banner 4->5','greater 13->14','placement P1','geometry','P2 max morale','P3 restored once','P4 blind','P5 asleep','P6 re-entry','P7 once','P8 blinded source','edge Ein','edge Eon','edge Eout','edges straddle','final','membership P1','values P2','foreign P1','listeners Eon')) {
    Check ($passed -ccontains $name) "the check '$name' ran on the valid evidence"
}
# As the real strike runs recorded it (cav02-strike-pounce-01, cav02-strike-miss-01): Pounce's second roll is a charge roll too.
$pounce = Copy-Evidence $chargeValid; $second = $pounce.combatFixture.bannerCharge.rolls[1]
$second.charge = $true; $second.banner = $pounce.combatFixture.bannerCharge.rolls[0].banner; $second.morale = $pounce.combatFixture.bannerCharge.rolls[0].morale
$second.bannerStats = $pounce.combatFixture.bannerCharge.rolls[0].bannerStats; $pounce.combatFixture.strike.rolls[1] = [pscustomobject](StrikeRow 22 $true)
Check ((Assert-KmcCavalierBannerChargeEvidence $chargeReq (Copy-Evidence $pounce) -PassThru).Count -eq 9) 'a Pounce whose second roll is a charge roll with the Banner passes'
# The lab save plays True Death, where the native difficulty floor does not apply (recorded null).
$noFloor = Copy-Evidence $valid; foreach ($state in @($noFloor.combatFixture.banner.phases) + @('rejoinedOut','rejoinedIn','cleaned' | ForEach-Object { $noFloor.combatFixture.banner.ends.$_ })) { foreach ($u in $state.units) { $u.attackFloor = $null } }
Check ((Assert-KmcCavalierBannerEvidence $req $noFloor -PassThru).Count -eq $passed.Count) 'a run without a native attack floor (True Death) passes'
$chargePassed = Assert-KmcCavalierBannerChargeEvidence $chargeReq $chargeValid -PassThru
Check ($chargePassed.Count -eq 9) "valid Banner charge evidence passes every check ($($chargePassed.Count))"

# Each targeted mutation must fail, and fail by the named check.
function Expect-Failure([string]$Check, [string]$Label, [scriptblock]$Mutate, $Request = $req, $Evidence = $valid, [string]$Reader = 'Assert-KmcCavalierBannerEvidence') {
    $copy = Copy-Evidence $Evidence
    $target = if ($Reader -ceq 'Assert-KmcCavalierBannerEvidence') { $copy.combatFixture.banner } else { $copy.combatFixture.bannerCharge }
    & $Mutate $target $copy
    $message = $null
    try { & $Reader $Request $copy } catch { $message = $_.Exception.Message }
    $entries = if ($message) { @(($message -replace '^Banner (charge )?evidence failed \d+ check\(s\): ', '') -split ' \|\| ') } else { @() }
    Check (@($entries | Where-Object { $_.StartsWith($Check + ': ', [StringComparison]::Ordinal) }).Count -eq 1) "$Label fails '$Check'"
}
function Expect-ChargeFailure([string]$Check, [string]$Label, [scriptblock]$Mutate) { Expect-Failure $Check $Label $Mutate $chargeReq $chargeValid 'Assert-KmcCavalierBannerChargeEvidence' }
function PhaseOf($B, [string]$Name) { @($B.phases | Where-Object { $_.name -ceq $Name })[0] }
function UnitOf($Rows, [string]$Id) { @($Rows | Where-Object { $_.id -ceq $Id })[0] }
function RangeOf($P, [string]$Source, [string]$Id) { @($P.range | Where-Object { $_.source -ceq $Source -and $_.id -ceq $Id })[0] }

# R2: the plan limit is read where the driver writes it.
Expect-Failure 'placement P1' 'a record without the plan' { param($b) $b.geometry.PSObject.Properties.Remove('plan') }
Expect-Failure 'placement P1' 'a wrong plan limit' { param($b) $b.geometry.plan.limit = 18.0 }
Expect-Failure 'placement P1' 'a nonnumeric plan limit' { param($b) $b.geometry.plan.limit = '18.288' }
Expect-Failure 'placement P1' 'only the obsolete placement sibling' { param($b) $b | Add-Member NoteProperty placement ([pscustomobject]@{ limit = $b.geometry.plan.limit }); $b.geometry.PSObject.Properties.Remove('plan') }
Expect-Failure 'geometry' 'no recorded origin search' { param($b) $b.geometry.search.originsTried = 0 }
Expect-Failure 'geometry' 'an edge line on a world axis' { param($b) $b.geometry.plan.edgeBearing = 90.0 }
# The aura rules.
Expect-Failure 'banner 4->5' 'a Banner at level 4' { param($b) $b.hire0[3].banner = $true; $b.hire0[3].aura = $true }
Expect-Failure 'greater 13->14' 'Greater Banner missing at 14' { param($b) $b.hire1[13].greater = $false }
Expect-Failure 'older checkpoint' 'a retroactive Banner on the foundation owner' { param($b) $b.olderCheckpoint.banner = $true }
Expect-Failure 'membership P1' 'a derived member without its effect' { param($b) $u = UnitOf (PhaseOf $b 'P1').world 'horse'; $u.effects = @(); $u.listeners.save = 0; $u.listeners.attack = 0; (@((PhaseOf $b 'P1').census | Where-Object { $_.id -ceq 'horse' }))[0].effects = @() }
Expect-Failure 'P1 values' 'no fear bonus for a member in P1' { param($b) (UnitOf (PhaseOf $b 'P1').units 'rider').saves.fear.value = 2 }
Expect-Failure 'P1 values' 'no charge bonus in P1' { param($b) (UnitOf (PhaseOf $b 'P1').units 'horse').attacks.charge.value = 5 }
Expect-Failure 'values P1' 'a bonus on a charged attack of opportunity' { param($b) (UnitOf (PhaseOf $b 'P1').units 's5').attacks.opportunity.value = 7 }
Expect-Failure 'P2 max morale' 'two Banners summed' { param($b) (UnitOf (PhaseOf $b 'P2').units 'rider').saves.fear.value = 9 }
Expect-Failure 'P3 restored once' 'the stronger effect left behind' { param($b) $u = UnitOf (PhaseOf $b 'P3').world 'rider'; $u.effects = @($u.effects) + @([pscustomobject]@{caster='s20';area='area-s20';instance=5;icon=$true;name='Banner';hidden=$false}) }
Expect-Failure 'P4 blind' 'a bonus while blind' { param($b) (UnitOf (PhaseOf $b 'P4').units 'rider').saves.fear.value = 4 }
Expect-Failure 'P5 asleep' 'a bonus from a sleeping source' { param($b) (UnitOf (PhaseOf $b 'P5').units 'horse').attacks.charge.value = 6 }
Expect-Failure 'P5 asleep' 'the Sleeping injection never removed' { param($b) $b.injections[1].after = $true }
Expect-Failure 'P6 re-entry' 're-entry keeps the old effect instance' { param($b) (UnitOf (PhaseOf $b 'P6back').world 'rider').effects[0].instance = 100 }
Expect-Failure 'P7 once' 'Greater Banner added to the fear bonus' { param($b) (UnitOf (PhaseOf $b 'P7').units 's20Horse').saves.fearCompulsion.value = 14 }
Expect-Failure 'final' 'the main character keeps a Banner effect' { param($b) (UnitOf $b.final.world 'main').effects = @([pscustomobject]@{caster='s5';area='area-s5';instance=1;icon=$true;name='Banner';hidden=$false}) }
Expect-Failure 'withdrawn exact' 'the private publication left in place' { param($b) $b.withdrawnExact = $false }
Expect-Failure 'restored' 'the AI lease not restored' { param($b) $b.aiRestored = $false }
Expect-Failure 'guard' 'a blocking native handler' { param($b) $b.guard.save = @('rider:abc:SaveSuccessIfBonus') }
Expect-Failure 'side effects' 'a lasting change of the Will save' { param($b) (UnitOf (PhaseOf $b 'P2').units 'horse').after.will = 9 }
Expect-Failure 'unrelated' 'a bonus on a save without a descriptor' { param($b) $u = UnitOf (PhaseOf $b 'P1').units 'rider'; $u.saves.none.value = 4; foreach ($k in 'fear','charm','compulsion','fearCompulsion') { $u.saves.$k.value = [int]$u.saves.$k.value + 2 } }
Expect-Failure 'placement P1' 'the Horse well inside the boundary' { param($b) (RangeOf (PhaseOf $b 'P1') 's5' 'horse').distance = 15.0 }
Expect-Failure 'main outside' 'the main character inside a Banner' { param($b) (RangeOf (PhaseOf $b 'P3') 's5' 'main').inRange = $true }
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
# R5(b): no Banner from an unknown or missing caster, even when its bonus is masked by a stronger one.
Expect-Failure 'foreign P2' 'an extra masked Banner effect from an unknown caster' { param($b) $p = PhaseOf $b 'P2'; $u = UnitOf $p.world 'rider'; $e = [pscustomobject]@{caster='stranger';area='area-stranger';instance=7;icon=$true;name='Banner';hidden=$false}; $u.effects = @($u.effects) + @($e); $u.listeners.save = 3; $u.listeners.attack = 3; (@($p.census | Where-Object { $_.id -ceq 'rider' }))[0].effects = $u.effects }
Expect-Failure 'foreign P1' 'an extra Banner effect without a caster' { param($b) $p = PhaseOf $b 'P1'; $u = UnitOf $p.world 'horse'; $e = [pscustomobject]@{caster=$null;area='area-x';instance=8;icon=$true;name='Banner';hidden=$false}; $u.effects = @($u.effects) + @($e); $u.listeners.save = 2; $u.listeners.attack = 2; (@($p.census | Where-Object { $_.id -ceq 'horse' }))[0].effects = $u.effects }
Expect-Failure 'foreign P1' 'a live Banner area with a missing caster' { param($b) $p = PhaseOf $b 'P1'; $p.areas = @($p.areas) + @([pscustomobject]@{id='area-x';caster=$null;ended=$false;units=@('npc')}) }
Expect-Failure 'foreign P3' 'a live Banner area with an unknown caster' { param($b) $p = PhaseOf $b 'P3'; $p.areas = @($p.areas) + @([pscustomobject]@{id='area-y';caster='stranger';ended=$false;units=@()}) }
Expect-Failure 'foreign P1' 'a Banner effect on an unobserved unit' { param($b) $p = PhaseOf $b 'P1'; $p.census = @($p.census) + @([pscustomobject]@{id='bystander';effects=@([pscustomobject]@{caster='s5';area='area-s5';instance=9;icon=$true;name='Banner';hidden=$false})}) }
Expect-Failure 'listeners P6back' 'a duplicate Banner listener after re-entry' { param($b) (UnitOf (PhaseOf $b 'P6back').world 'rider').listeners.attack = 2 }
Expect-Failure 'listeners P1' 'a member effect without its icon' { param($b) (UnitOf (PhaseOf $b 'P1').world 'horse').effects[0].icon = $false }
# R5(c): a blinded source gains nothing from its own Banner; its sighted allies keep it.
Expect-Failure 'P8 blinded source' 'a blinded source still gains its own Banner' { param($b) $u = UnitOf (PhaseOf $b 'P8').units 's5'; $u.saves.fear.value = [int]$u.saves.none.value + 2; $u.saves.fearCompulsion.value = [int]$u.saves.none.value + 2; $u.attacks.charge.value = [int]$u.attacks.nonCharge.value + 1 }
Expect-Failure 'P8 blinded source' 'a sighted ally loses the blinded source''s Banner' { param($b) $u = UnitOf (PhaseOf $b 'P8').units 'rider'; $u.saves.fear.value = $u.saves.none.value; $u.saves.fearCompulsion.value = $u.saves.none.value; $u.attacks.charge.value = $u.attacks.nonCharge.value }
Expect-Failure 'P8 blinded source' 'the source blindness never injected' { param($b) $b.injections = @($b.injections[0], $b.injections[1]) }
# R5(a): the edge observations.
Expect-Failure 'edge Ein' 'the inside edge realized outside' { param($b) $e = (PhaseOf $b 'Ein').edge; $e.at[0] = [double]$e.at[0] + 0.03; $e.at[2] = [double]$e.at[2] + 0.03 }
Expect-Failure 'edge Eout' 'the outside edge decided inside natively' { param($b) $p = PhaseOf $b 'Eout'; $p.edge.contains = $true }
Expect-Failure 'edge Eon' 'an on-edge margin of 2 mm' { param($b) $e = (PhaseOf $b 'Eon').edge; $e.at[0] = [double]$e.at[0] - 0.0015; $e.at[2] = [double]$e.at[2] - 0.0015 }
Expect-Failure 'edge Eon' 'the native member list against the cylinder test' { param($b) $e = (PhaseOf $b 'Eon').edge; $e.member = !$e.member }
Expect-Failure 'edge Ein' 'an edge unit outside the native grid bounds' { param($b) (PhaseOf $b 'Ein').edge.gridBounds = $false }
Expect-Failure 'edge Eout' 'a radius that is not 60 feet' { param($b) (PhaseOf $b 'Eout').edge.radius = 18.0 }
Expect-Failure 'edge Ein' 'an edge without line of sight' { param($b) (PhaseOf $b 'Ein').edge.los = $false }
Expect-Failure 'phases' 'a missing edge phase' { param($b) $b.phases = @($b.phases | Where-Object { $_.name -cne 'Eon' }) }
Expect-Failure 'values Eout' 'a Banner value just outside' { param($b) (UnitOf (PhaseOf $b 'Eout').units 'horse').saves.fear.value = [int](UnitOf (PhaseOf $b 'Eout').units 'horse').saves.none.value + 2 }

# The Banner charge reader.
Expect-ChargeFailure 'Cavalier charge' 'the Cavalier''s charge without its Banner term' { param($c) $c.rolls[0].banner = @(); $c.rolls[0].bannerStats = @() }
Expect-ChargeFailure 'Cavalier charge' 'Cavalier''s Charge on a follow-up' { param($c) $c.rolls[1].cavalier = @(2) }
Expect-ChargeFailure 'Cavalier charge' 'a Banner term on a non-charge follow-up' { param($c) $c.rolls[1].banner = @([pscustomobject]@{value=1;descriptor='Morale';caster='rider';component='x'}); $c.rolls[1].bannerStats = @('AdditionalAttackBonus:Morale:1') }
Expect-ChargeFailure 'Cavalier charge' 'a stock term without the charge buff' { param($c) $c.rolls[1].chargeBuff = 0 }
Expect-ChargeFailure 'Cavalier charge' 'the stock -2 armour on the Cavalier' { param($c) $c.rolls[0].ac = -2 }
Expect-ChargeFailure 'Cavalier charge' 'the Banner rolls not the strike''s own' { param($c, $x) $x.combatFixture.strike.rolls[1].roll = 99 }
Expect-ChargeFailure 'ally charge' 'the ordinary ally''s charge without the Banner' { param($c) $c.rolls[2].banner = @(); $c.rolls[2].bannerStats = @() }
Expect-ChargeFailure 'ally charge' 'a Banner value from another caster' { param($c) $c.rolls[2].banner[0].caster = 's9' }
Expect-ChargeFailure 'ally charge' 'Cavalier''s Charge on the ordinary ally' { param($c) $c.rolls[2].cavalier = @(2) }
Expect-ChargeFailure 'ally charge' 'the ordinary ally without the stock -2 armour' { param($c) $c.rolls[2].ac = 0 }
Expect-ChargeFailure 'ally charge' 'the ordinary ally outside the Banner' { param($c) $c.ally.before.range.inRange = $false }
Expect-ChargeFailure 'ally charge' 'a duplicate Banner listener on the charging ally' { param($c) $c.rolls[2].listeners.attack = 2 }
Expect-ChargeFailure 'ally charge' 'a residual Banner modifier after the ally''s charge' { param($c) $c.ally.after.bannerStats = @('AdditionalAttackBonus:Morale:1') }
Expect-ChargeFailure 'ally charge' 'a cancelled native charge recorded (the engine cannot interrupt it)' { param($c) $c | Add-Member NoteProperty cancel ([pscustomobject]@{ result = 'Interrupt' }) }
Expect-ChargeFailure 'Cavalier charge' 'another morale modifier as large as the Banner' { param($c) $c.rolls[0].morale = @($c.rolls[0].morale) + @([pscustomobject]@{ value=1; source=('f'*32); banner=$false }) }
Expect-ChargeFailure 'Cavalier charge' 'the Banner absent from the roll''s morale list' { param($c) $c.rolls[0].morale = @() }
Expect-ChargeFailure 'Cavalier charge' 'the strike row without the Banner term' { param($c, $x) $x.combatFixture.strike.rolls[0].banner = @() }
Expect-ChargeFailure 'Cavalier charge' 'the strike row with only part of its Banner evidence' { param($c, $x) $x.combatFixture.strike.rolls[0].PSObject.Properties.Remove('bannerBlind') }

# The Banner term of a Sprint 02 strike roll (Assert-KmcStrikeBannerTerm, called by the strike reader for every roll).
function StrikeTerm($Row) { try { [string](Assert-KmcStrikeBannerTerm (Copy-Evidence $Row) 'roll') } catch { 'refused' } }
$old = [ordered]@{ roll=1; charge=$true; opportunity=$false }
Check ((StrikeTerm $old) -ceq '0') 'a receipt recorded before the Banner (no Banner fields) reads as before: no Banner term'
Check ((StrikeTerm (StrikeRow 1 $true)) -ceq '1' -and (StrikeTerm (StrikeRow 2 $false)) -ceq '0') 'a level 6 owner''s Banner: +1 morale on its charge roll, nothing on a follow-up that is not a charge'
$r = StrikeRow 1 $true; $r.banner = @()
Check ((StrikeTerm $r) -ceq 'refused') 'a charge roll under a Banner without its morale term is refused'
$r = StrikeRow 2 $false; $r.banner = @([ordered]@{ value=1; descriptor='Morale'; caster='rider' })
Check ((StrikeTerm $r) -ceq 'refused') 'a Banner term on a roll that is not a charge is refused'
$r = StrikeRow 1 $true; $r.opportunity = $true
Check ((StrikeTerm $r) -ceq 'refused') 'a Banner term on a charged attack of opportunity is refused'
$r = StrikeRow 1 $true; $r.bannerBlind = $true
Check ((StrikeTerm $r) -ceq 'refused') 'a Banner term for a blinded attacker is refused'
$r = StrikeRow 1 $true; $r.bannerEffects = @((StrikeSource 'rider' 12 $true)); $r.banner = @([ordered]@{ value=2; descriptor='Morale'; caster='rider' })
Check ((StrikeTerm $r) -ceq '2') 'a level 12 owner (strike-high, strike-dual): +2 morale'
$r = StrikeRow 1 $true; $r.bannerEffects = @((StrikeSource 'rider' 12 $true),(StrikeSource 'second' 12 $false))
$r.banner = @([ordered]@{ value=2; descriptor='Morale'; caster='rider' },[ordered]@{ value=2; descriptor='Morale'; caster='second' })
Check ((StrikeTerm $r) -ceq '2') 'two Banners (strike-dual): one modifier from each, applied once (+2)'
$r = StrikeRow 1 $true; $r.bannerEffects = @(); $r.banner = @([ordered]@{ value=1; descriptor='Morale'; caster='rider' })
Check ((StrikeTerm $r) -ceq 'refused') 'a Banner term without a Banner effect is refused'
$r = StrikeRow 1 $true; $r.bannerEffects = @((StrikeSource 'rider' 3 $true)); $r.banner = @()
Check ((StrikeTerm $r) -ceq '0') 'an effect from a source below 5 gives nothing'
$r = StrikeRow 1 $true; $r.Remove('bannerBlind')
Check ((StrikeTerm $r) -ceq 'refused') 'a roll with only part of its Banner evidence is refused'
$r = StrikeRow 1 $true; foreach ($k in 'bannerEffects','bannerBlind','bannerSeeInvisibility','banner') { $r.Remove($k) }
Check ((StrikeTerm $r) -ceq 'refused') 'a record-version 2 row without its Banner fields is refused (never read as pre-Banner)'
$r = StrikeRow 1 $true; $r.Remove('recordVersion')
Check ((StrikeTerm $r) -ceq 'refused') 'Banner fields without the record version are refused'
$r = StrikeRow 1 $true; $r.recordVersion = 3
Check ((StrikeTerm $r) -ceq 'refused') 'an unknown record version is refused'
# The production rules withhold the Banner: each case expects no term, so a recorded +1 is refused and an absent term accepted.
$withheld = [ordered]@{
    'a sleeping source' = { param($r) $r.bannerEffects[0].sleeping = $true }
    'an unconscious source' = { param($r) $r.bannerEffects[0].unconscious = $true; $r.bannerEffects[0].conscious = $false }
    'a source that is not conscious' = { param($r) $r.bannerEffects[0].conscious = $false }
    'an invisible source unseen by an attacker without See Invisibility' = { param($r) $r.bannerEffects = @((StrikeSource 'second' 6 $false)); $r.bannerEffects[0].invisible = $true; $r.banner[0].caster = 'second' }
    'a source the attacker is no longer allied with' = { param($r) $r.bannerEffects = @((StrikeSource 'second' 6 $false)); $r.bannerEffects[0].ally = $false; $r.banner[0].caster = 'second' }
    'a blind attacker' = { param($r) $r.bannerBlind = $true }
}
foreach ($case in $withheld.Keys) {
    $r = StrikeRow 1 $true; & $withheld[$case] $r
    $withTerm = StrikeTerm $r
    $r.banner = @()
    Check ($withTerm -ceq 'refused' -and (StrikeTerm $r) -ceq '0') "the Banner is withheld for $case`: a recorded term is refused, none expected"
}
$r = StrikeRow 1 $true; $r.bannerEffects = @((StrikeSource 'second' 6 $false)); $r.bannerEffects[0].invisible = $true; $r.bannerSeeInvisibility = $true; $r.banner[0].caster = 'second'
Check ((StrikeTerm $r) -ceq '1') 'an invisible source seen with See Invisibility still gives its Banner'
$r = StrikeRow 1 $true; $r.bannerEffects[0].invisible = $true
Check ((StrikeTerm $r) -ceq '1') 'an invisible source still benefits from its own Banner'
$strikeReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1'))
Check ($strikeReader.Contains("        Assert-StrikeTotal `$r`r`n        `$null = Assert-KmcStrikeBannerTerm `$r `"Strike roll `$k`"")) 'the strike reader attributes the Banner term on every strike roll'
Expect-ChargeFailure 'cleanup' 'a residual charge buff' { param($c) $c.cleanup[2].chargeBuff = 5 }
Expect-ChargeFailure 'cleanup' 'a duplicate listener at cleanup' { param($c) $c.cleanup[0].listeners.save = 2 }
Expect-ChargeFailure 'cleanup' 'a foreign Banner effect at cleanup' { param($c) $c.cleanup[1].effects = @([pscustomobject]@{caster='s9';area='a';instance=1;icon=$true;name='Banner';hidden=$false}); $c.cleanup[1].listeners.save = 1; $c.cleanup[1].listeners.attack = 1 }
Expect-ChargeFailure 'source' 'a level 5 source' { param($c) $c.source.cavalier = 5 }
Expect-ChargeFailure 'source' 'a second live Banner area' { param($c) $c.areasAfter = @($c.areasAfter) + @([pscustomobject]@{id='x';caster='stranger';ended=$false;units=@()}) }
Expect-ChargeFailure 'rolls' 'a roll outside the charges' { param($c) $r = Copy-Evidence $c.rolls[1]; $r.part = 'between'; $c.rolls = @($c.rolls) + @($r) }
# F5 (Pro's second review): the positive above was once incoherent - the ally's roll at frame 3031 before its click at 4000, and no
# act - and the reader of bbf0303d accepted it. Kept as a named negative, with that reader as a fixture.
$incoherent = { param($c) $c.ally.click = 4000; $c.ally.acts = @(); $c.ally.terminal = 4100; $c.ally.expiry = 4300 }
# charge-01 (live): the charge left the foe as the ally's manual target and the native brain went on attacking it.
Expect-ChargeFailure 'ally command' 'no native stop after the charge' { param($c) $c.ally.PSObject.Properties.Remove('order') }
Expect-ChargeFailure 'ally command' 'an attack order left standing' { param($c) $c.ally.order.after.manual = 'foe' }
Expect-ChargeFailure 'ally command' 'a stop of another command' { param($c) $c.ally.order.command = 42 }
Expect-ChargeFailure 'ally command' 'a stop of another unit' { param($c) $c.ally.order.actor = 'rider' }
Expect-ChargeFailure 'ally command' 'a stop before the charge ended' { param($c) $c.ally.order.frame = 3030 }
Expect-ChargeFailure 'ally command' 'a stop that interrupted a new command' { param($c) $c.ally.order.before.idle = $false }
Expect-ChargeFailure 'ally command' 'a stop that refunded the standard action' { param($c) $c.ally.order.after.standard = 0.0 }
Expect-ChargeFailure 'ally command' 'the old positive (roll before its click, no act)' $incoherent
Expect-ChargeFailure 'ally command' 'a roll before the click' { param($c) $c.rolls[2].frame = 3025 }
Expect-ChargeFailure 'ally command' 'a roll after the terminal' { param($c) $c.rolls[2].frame = 3041 }
Expect-ChargeFailure 'ally command' 'a roll before the act' { param($c) $c.ally.acts[0].frame = 3032 }
Expect-ChargeFailure 'ally command' 'an act before the click' { param($c) $c.ally.acts[0].frame = 3025 }
Expect-ChargeFailure 'ally command' 'a click before the Cavalier''s last roll' { param($c) $c.ally.before.frame = 3010; $c.ally.click = 3020 }
Expect-ChargeFailure 'ally command' 'no act' { param($c) $c.ally.acts = @() }
Expect-ChargeFailure 'ally command' 'two acts' { param($c) $c.ally.acts = @($c.ally.acts) + @(Copy-Evidence $c.ally.acts[0]) }
Expect-ChargeFailure 'ally command' 'an act by the rider' { param($c) $c.ally.acts[0].actor = 'rider' }
Expect-ChargeFailure 'ally command' 'an act on another target' { param($c) $c.ally.acts[0].target = 'horse' }
Expect-ChargeFailure 'ally command' 'a roll by the rider' { param($c) $c.rolls[2].actor = 'rider' }
Expect-ChargeFailure 'ally command' 'a roll on another target' { param($c) $c.rolls[2].target = 'bystander' }
Expect-ChargeFailure 'ally command' 'an act of another command' { param($c) $c.ally.acts[0].command = 42 }
Expect-ChargeFailure 'ally command' 'an unidentified command' { param($c) $c.ally.shell = 0; $c.ally.acts[0].command = 0 }
Expect-ChargeFailure 'ally command' 'the mounted charge ability' { param($c) $c.ally.ability = 'd79eaec224a7a832e738eb81baef9d49' }
Expect-ChargeFailure 'ally command' 'no movement' { param($c) $c.ally.travel = 0.0 }
Expect-ChargeFailure 'ally command' 'travel beyond the lane' { param($c) $c.ally.travel = 12.0 }
Expect-ChargeFailure 'ally command' 'a roll under another charge buff' { param($c) $c.rolls[2].chargeBuff = 78 }
Expect-ChargeFailure 'ally command' 'a charge buff held before the click' { param($c) $c.ally.before.chargeBuff = 77 }
Expect-ChargeFailure 'ally command' 'a buff expiry at the terminal' { param($c) $c.ally.expiry = 3040 }
Expect-ChargeFailure 'ally command' 'a buff still held after its expiry' { param($c) $c.ally.after.chargeBuff = 77 }
Expect-ChargeFailure 'ally command' 'a cleanup taken before the expiry' { param($c) $c.cleanup[2].frame = 3390 }
$sameFrame = Copy-Evidence $chargeValid; $z = $sameFrame.combatFixture.bannerCharge; $z.ally.click = 3031; $z.ally.acts[0].frame = 3031; $z.ally.terminal = 3031; $z.rolls[2].hit = $false
Assert-KmcCavalierBannerChargeEvidence $chargeReq $sameFrame
Check $true 'click, act, roll and terminal in one frame, and a miss, are accepted'
# The dismount observation.
Expect-ChargeFailure 'dismounted' 'no observation after the dismount' { param($c) $c.dismounted = @() }
Expect-ChargeFailure 'dismounted' 'an observation before the dismount' { param($c) $c.dismounted[0].frame = 3510 }
Expect-ChargeFailure 'dismounted' 'a pair still mounted' { param($c) $c.dismounted[0].unpaired = $false }
Expect-ChargeFailure 'dismounted' 'another Horse' { param($c) $c.dismounted[0].world[1].id = 'horse2'; $c.dismounted[0].units[1].id = 'horse2' }
Expect-ChargeFailure 'dismounted' 'the Horse out of the Banner' { param($c) $c.dismounted[0].range[1].inRange = $false }
Expect-ChargeFailure 'dismounted' 'a duplicate listener' { param($c) $c.dismounted[0].world[0].listeners.attack = 2 }
Expect-ChargeFailure 'dismounted' 'a second effect on the rider' { param($c) $w = $c.dismounted[0].world[0]; $e = Copy-Evidence $w.effects[0]; $e.instance = 9; $w.effects = @($w.effects) + @($e); $w.listeners.save = 2; $w.listeners.attack = 2; $c.dismounted[0].census[0].effects = $w.effects }
Expect-ChargeFailure 'dismounted' 'a new area' { param($c) $c.dismounted[0].areas[0].id = 'area-2'; foreach ($w in @($c.dismounted[0].world) + @($c.dismounted[0].census)) { $w.effects[0].area = 'area-2' } }
Expect-ChargeFailure 'dismounted' 'the rider''s lost fear bonus' { param($c) $c.dismounted[0].units[0].saves.fear.value = [int]$c.dismounted[0].units[0].saves.fear.value - 2 }
Expect-ChargeFailure 'dismounted' 'the main character''s lost charge term' { param($c) $c.dismounted[0].units[2].attacks.charge.value = $c.dismounted[0].units[2].attacks.nonCharge.value }
Expect-ChargeFailure 'dismounted' 'a probe skipped by a guard' { param($c) $c.dismounted[0].units[0] | Add-Member NoteProperty savesSkipped 'guard' }
# The ends of a source. Edit: change one unit's effects everywhere a state records them, with matching listeners.
function Edit-End($B, [string]$Name, [string]$Id, [scriptblock]$Change) {
    $e = $B.ends.$Name; $w = UnitOf $e.world $Id; $w.effects = @(& $Change $w.effects)
    if ($e.inGame -ccontains $Id) { $w.listeners.save = $w.effects.Count; $w.listeners.attack = $w.effects.Count }
    $e.census = @(@($e.census | Where-Object { $_.id -cne $Id }) + @(if ($w.effects.Count -and $e.inGame -ccontains $Id) { [pscustomobject]@{ id=$Id; effects=$w.effects } }))
}
function Give-Banner($State, [string]$Id, [int]$Fear, [int]$Charge) {
    $r = UnitOf $State.units $Id; $r.saves.fear.value = [int]$r.saves.fear.value + $Fear; $r.attacks.charge.value = [int]$r.attacks.charge.value + $Charge
}
Check ($passed -ccontains 'leftover effect observed inert') 'the valid run reports that a leftover effect was really seen and gave nothing'
$clean = Copy-Evidence $valid; foreach ($state in 'rejoinedOut','rejoinedIn') { foreach ($id in 's20','s20Horse') { Edit-End $clean.combatFixture.banner $state $id { param($x) $x | Where-Object { $_.area -cne 'area-s20' } } } }
Check ((Assert-KmcCavalierBannerEvidence $req $clean -PassThru) -ccontains 'leftover effect not observed (already removed natively)') 'a run whose leftovers were already removed passes and is not credited with observing one'
# R3.2: the old area's effect still gives S20's Horse its bonus outside 60 feet (the product before the fix).
Expect-Failure 'source rejoined' 'a leftover effect that still gives its fear and charge bonus outside' { param($b) Give-Banner $b.ends.rejoinedOut 's20Horse' 2 4 }
Expect-Failure 'source rejoined' 'a leftover effect that still gives only its charge bonus outside' { param($b) Give-Banner $b.ends.rejoinedOut 's20Horse' 0 4 }
Expect-Failure 'source rejoined' 'a Horse barely outside' { param($b) (RangeOf $b.ends.rejoinedOut 's20' 's20Horse').distance = 18.288 + 0.9 + 0.1 }
Expect-Failure 'source rejoined' 'a Horse inside the living source''s Banner' { param($b) (RangeOf $b.ends.rejoinedOut 's5' 's20Horse').inRange = $true }
Expect-Failure 'source rejoined' 'the bonus counted twice inside' { param($b) Give-Banner $b.ends.rejoinedIn 's20Horse' 5 4 }
Expect-Failure 'source rejoined' 'no bonus on returning inside' { param($b) Give-Banner $b.ends.rejoinedIn 's20Horse' -2 -4 }
Expect-Failure 'source rejoined' 'a leftover effect on a unit that never left' { param($b) Edit-End $b 'rejoinedOut' 's5Horse' { param($x) @($x) + @([pscustomobject](EffectRow 's20' 8)) } }
Expect-Failure 'source rejoined' 'a leftover effect of another area' { param($b) Edit-End $b 'rejoinedOut' 's20Horse' { param($x) $e = $x[0]; $e.area = 'area-s5-old'; $e } }
Expect-Failure 'source rejoined' 'the old area back after the rejoin' { param($b) $b.ends.rejoinedOut.areas[1].id = 'area-s20' }
Expect-Failure 'source rejoined' 'two effects from the new area' { param($b) Edit-End $b 'rejoinedIn' 's20Horse' { param($x) $x[2].area = 'area-s20-new'; $x } }
Expect-Failure 'source rejoined' 'the living source''s effects replaced' { param($b) Edit-End $b 'rejoinedOut' 's5Horse' { param($x) $x[0].instance = 4242; $x } }
Expect-Failure 'source rejoined' 'a skipped outside measurement' { param($b) $b.ends.rejoinedOut.units = @($b.ends.rejoinedOut.units | Where-Object { $_.id -cne 's20Horse' }) }
Expect-Failure 'guard' 'a probe skipped by a guard after the rejoin' { param($b) (UnitOf $b.ends.rejoinedOut.units 's20Horse') | Add-Member NoteProperty savesSkipped 'guard' }
Expect-Failure 'side effects' 'a rule that changed the returned Horse' { param($b) (UnitOf $b.ends.rejoinedOut.units 's20Horse').after.buffs = 3 }
Expect-Failure 'orphans cleaned' 'a leftover effect after the native cleanup' { param($b) Edit-End $b 'cleaned' 's20Horse' { param($x) @($x) + @([pscustomobject](EffectRow 's20' 8)) } }
Expect-Failure 'orphans cleaned' 'a leaked listener after the native cleanup' { param($b) (UnitOf $b.ends.cleaned.world 's20Horse').listeners.attack = 3 }
Expect-Failure 'orphans cleaned' 'a pause that never happened' { param($b) $b.pauseCycle.during = $false }
Expect-Failure 'orphans cleaned' 'a game left paused' { param($b) $b.pauseCycle.after = $true }
Expect-Failure 'orphans cleaned' 'a cleanup that took the living source''s Banner' { param($b) $b.ends.cleaned.areas = @($b.ends.cleaned.areas | Where-Object { $_.caster -cne 's5' }) }
Expect-Failure 'source dismissed' 'a census row for a unit out of the game' { param($b) $b.ends.removed.census = @($b.ends.removed.census) + @([pscustomobject]@{ id='s20'; effects=(UnitOf $b.ends.removed.world 's20').effects }) }
Expect-Failure 'source dismissed' 'a unit in the game missing from the census' { param($b) $b.ends.removed.census = @($b.ends.removed.census | Where-Object { $_.id -cne 's5Horse' }) }
Expect-Failure 'source rejoined' 'a leftover effect twice on one unit' { param($b) Edit-End $b 'rejoinedOut' 's20Horse' { param($x) @($x) + @($x[0]) } }
Expect-Failure 'source rejoined' 'an effect of the old area that is not the one it left with' { param($b) Edit-End $b 'rejoinedOut' 's20Horse' { param($x) $x[0].instance = 777; $x } }
Expect-Failure 'source rejoined' 'an effect of the old area naming the other source' { param($b) Edit-End $b 'rejoinedOut' 's20Horse' { param($x) $x[0].caster = 's5'; $x } }
Expect-Failure 'source rejoined' 'the living source''s area replaced while the Horse returns inside' { param($b) $s = $b.ends.rejoinedIn; foreach ($a in $s.areas) { if ($a.caster -ceq 's5') { $a.id = 'area-s5-b' } }; foreach ($r in @($s.world) + @($s.census) + @($s.units)) { foreach ($e in @($r.effects)) { if ($e.caster -ceq 's5') { $e.area = 'area-s5-b' } } } }
Expect-Failure 'orphans cleaned' 'the living source''s effects replaced by the pause' { param($b) Edit-End $b 'cleaned' 's5Horse' { param($x) foreach ($e in $x) { if ($e.caster -ceq 's5') { $e.instance = 4242 } }; $x } }
Expect-Failure 'orphans cleaned' 'the returned source''s area restarted by the pause' { param($b) $s = $b.ends.cleaned; foreach ($a in $s.areas) { if ($a.caster -ceq 's20') { $a.id = 'area-s20-c' } }; foreach ($r in @($s.world) + @($s.census) + @($s.units)) { foreach ($e in @($r.effects)) { if ($e.caster -ceq 's20') { $e.area = 'area-s20-c' } } } }
Expect-Failure 'source dismissed' 'an S5 already dead at the dismissal' { param($b) $b.ends.removed.finallyDead = @('s5') }
Expect-Failure 'source dismissed' 'an area left by the dismissed source' { param($b) $b.ends.removed.areas = @($b.ends.removed.areas) + @([pscustomobject]@{ id='area-s20'; caster='s20'; ended=$false; units=@() }) }
Expect-Failure 'source dismissed' 'an effect left on a unit that stayed' { param($b) Edit-End $b 'removed' 's5Horse' { param($x) @($x) + @([pscustomobject](EffectRow 's20' 8)) } }
Expect-Failure 'source dismissed' 'the living source''s effect kept on a unit that left' { param($b) Edit-End $b 'removed' 's20Horse' { param($x) @($x) + @([pscustomobject](EffectRow 's5' 8)) } }
Expect-Failure 'source dismissed' 'the living source''s Banner lost with the dismissed one' { param($b) Edit-End $b 'removed' 's5Horse' { param($x) } }
Expect-Failure 'source dismissed' 'a listening effect on the dismissed source' { param($b) (UnitOf $b.ends.removed.world 's20').listeners.attack = 1 }
Expect-Failure 'source dismissed' 'the dismissed source still in the game' { param($b) $b.ends.removed.inGame = @($b.ends.removed.inGame) + @('s20') }
Expect-Failure 'source dismissed' 'no unit that stays in S20''s Banner before' { param($b) foreach ($w in @($b.final.world)) { if ($w.id -cnotin @('s20','s20Horse')) { $w.effects = @($w.effects | Where-Object { $_.caster -cne 's20' }) } } }
# Death's Door (the fixture save has it): a MarkedForDeath companion is not finally dead and natively comes back in the same tick.
Expect-Failure 'source death' 'an S5 revived at Death''s Door' { param($b) $d = $b.ends.death; $w = UnitOf $d.world 's5'; $w.lifeState = 'Conscious'; $w.conscious = $true; $w.aura = $true; $d.finallyDead = @(); $d.settle.settled = $false }
Expect-Failure 'source death' 'an S5 dead but not finally' { param($b) $b.ends.death.finallyDead = @() }
Expect-Failure 'source death' 'a living S5' { param($b) (UnitOf $b.ends.death.world 's5').lifeState = 'Conscious' }
Expect-Failure 'source death' 'an aura left on the dead source' { param($b) (UnitOf $b.ends.death.world 's5').aura = $true }
Expect-Failure 'source death' 'a stale area of the dead source' { param($b) $b.ends.death.areas = @($b.ends.death.areas) + @([pscustomobject]@{ id='area-s5'; caster='s5'; ended=$false; units=@() }) }
Expect-Failure 'source death' 'a stale effect from the dead source' { param($b) Edit-End $b 'death' 's20' { param($x) @($x) + @([pscustomobject](EffectRow 's5' 8)) } }
Expect-Failure 'source death' 'a leaked listener on the dead source' { param($b) (UnitOf $b.ends.death.world 's5').listeners.save = 1 }
Expect-Failure 'source death' 'no unit in S5''s Banner before its death' { param($b) foreach ($w in @($b.ends.cleaned.world)) { if ($w.id -cne 's5') { $w.effects = @($w.effects | Where-Object { $_.caster -cne 's5' }) } } }
Expect-Failure 'source death' 'a death recorded before the cleanup' { param($b) $b.ends.death.frame = 5200 }
Expect-Failure 'listeners P1' 'a beneficiary effect under another name' { param($b) (UnitOf (PhaseOf $b 'P1').world 'horse').effects[0].name = 'Aura' }
# A retrained live source (read by the Tactician life run's reader).
function RespecState([bool]$After) {
    $ids = @('hireA','hireB','rider')
    $world = @(foreach ($u in $ids) { $r = Facts 'main' 'r' @{ s5=@(); s20=@() }; $r.id = $u
        if (!$After) { if ($u -ceq 'hireB') { $r.cavalier = 9; $r.banner = $true; $r.aura = $true }; $r.effects = @(EffectRow 'hireB' (800 + [array]::IndexOf($ids, $u))); $r.listeners = [ordered]@{ save=1; attack=1 } }
        $r })
    Copy-Evidence ([ordered]@{ frame=$(if ($After) { 90 } else { 10 }); world=$world; inGame=$ids; areas=@(if (!$After) { [ordered]@{ id='area-hireB'; caster='hireB'; ended=$false; units=$ids } })
        census=@($world | Where-Object { $_.effects.Count } | ForEach-Object { [ordered]@{ id=$_.id; effects=$_.effects } }) })
}
Assert-KmcBannerRespec (RespecState $false) (RespecState $true) 'hireB'
Check $true 'a retrained source whose Banner ends with its feature, aura, area, effects and listeners is accepted'
foreach ($case in @(@('its aura kept', { param($x) $x.world[1].aura = $true }), @('its feature kept', { param($x) $x.world[1].banner = $true }), @('a leaked listener', { param($x) $x.world[1].listeners.save = 1 }),
    @('its area kept', { param($x) $x.areas = @([pscustomobject]@{ id='area-hireB'; caster='hireB'; ended=$false; units=@() }) }),
    @('an effect kept on another unit', { param($x) $x.world[2].effects = @([pscustomobject](EffectRow 'hireB' 802)); $x.world[2].listeners.save = 1; $x.world[2].listeners.attack = 1; $x.census = @([pscustomobject]@{ id='rider'; effects=$x.world[2].effects }) }))) {
    $x = RespecState $true; & $case[1] $x; $threw = $false
    try { Assert-KmcBannerRespec (RespecState $false) $x 'hireB' } catch { $threw = $true }
    Check $threw "a retrained source with $($case[0]) is refused"
}
Expect-ChargeFailure 'identity' 'an observer fault' { param($c) $c.errors = @('boom') }

# --- R2 against the reader of 8a37f976, kept as a test fixture (scripts/cavalier/fixtures/CavalierBanner-8a37f976.ps1.txt, git blob
# 91f776c4 of scripts/runtime/CavalierBanner.ps1 at 8a37f976): on a record in that driver's own shape (its ten phases, the plan under
# geometry) the old reader fails 'placement P1'; given the self-test's manufactured placement sibling it passed.
$oldReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'cavalier\fixtures\CavalierBanner-8a37f976.ps1.txt')).Replace("`r`n", "`n")
$oldHash = -join ([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($oldReader)) | ForEach-Object { $_.ToString('x2') })
Check ($oldHash -ceq '52ac07e5fdf766d98bd6ac875c69d34404c3bd7ee8b263457b8e6ca65964298c' -and $oldReader.Contains('$b.placement.limit')) 'the 8a37f976 reader fixture is byte-identical to that commit''s reader (line endings normalized)'
$oldReader = $oldReader.Replace("`n", "`r`n")
$oldReader = $oldReader.Replace(". (Join-Path `$PSScriptRoot 'CavalierControlEvidence.ps1')", ". '" + (Join-Path $PSScriptRoot 'runtime\CavalierControlEvidence.ps1') + "'")
function Invoke-OldReader($Request, $Evidence, [string]$Text = $oldReader, [string]$Entry = 'Assert-KmcCavalierBannerEvidence') {
    $ps = [PowerShell]::Create()
    try {
        $null = $ps.AddScript("Set-StrictMode -Version Latest; `$ErrorActionPreference = 'Stop'; . '" + (Join-Path $PSScriptRoot 'runtime\RuntimeArtifactManifestEvidence.ps1') + "'`r`n" + $Text +
            "`r`ntry { $Entry (ConvertFrom-Json `$args[0]) (ConvertFrom-Json `$args[1]); 'PASS' } catch { `$_.Exception.Message }")
        $null = $ps.AddArgument((ConvertTo-Json -InputObject $Request -Depth 40)).AddArgument((ConvertTo-Json -InputObject $Evidence -Depth 40))
        return [string](@($ps.Invoke()) -join '')
    } finally { $ps.Dispose() }
}
# F5: the incoherent ordinary charge passed the reader of bbf0303d (a fixture, git blob of scripts/runtime/CavalierBanner.ps1 there).
$f5Text = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'cavalier\fixtures\CavalierBanner-bbf0303d.ps1.txt')).Replace("`r`n", "`n")
$f5Hash = -join ([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($f5Text)) | ForEach-Object { $_.ToString('x2') })
Check ($f5Hash -ceq '7671c99de0cea088e2d4d5aba09fe1304c1a39032e2a80d358a0192355c7f3b8') 'the bbf0303d reader fixture is that commit''s reader (line endings normalized)'
$f5Text = $f5Text.Replace("`n", "`r`n").Replace(". (Join-Path `$PSScriptRoot 'CavalierControlEvidence.ps1')", ". '" + (Join-Path $PSScriptRoot 'runtime\CavalierControlEvidence.ps1') + "'")
$bad = Copy-Evidence $chargeValid; & $incoherent $bad.combatFixture.bannerCharge
$f5Old = Invoke-OldReader $chargeReq $bad $f5Text 'Assert-KmcCavalierBannerChargeEvidence'
Check ($f5Old -ceq 'PASS') "the bbf0303d reader accepted the roll before its click without an act ($f5Old)"
$oldShape = Copy-Evidence $valid
$oldShape.combatFixture.banner.phases = @($oldShape.combatFixture.banner.phases | Where-Object { $_.name -cin @('P1','P2','P3','P4','P4restored','P5','P5restored','P6out','P6back','P7') })
$oldShape.combatFixture.banner.injections = @($oldShape.combatFixture.banner.injections[0], $oldShape.combatFixture.banner.injections[1])
$oldOnWritten = Invoke-OldReader $req $oldShape
Check ($oldOnWritten.StartsWith('Banner evidence failed 1 check(s): placement P1: ', [StringComparison]::Ordinal)) "the 8a37f976 reader fails only 'placement P1' on the production-written plan ($oldOnWritten)"
$oldShape.combatFixture.banner | Add-Member NoteProperty placement ([pscustomobject]@{ limit = 18.288 })
Check ((Invoke-OldReader $req $oldShape) -ceq 'PASS') 'the 8a37f976 reader passed only with the manufactured placement sibling'
Check (@(Test-KmcWriterAgreement $oldShape $chargeValid | Where-Object { $_ -like 'banner extra (placement)*' }).Count -eq 1) 'the manufactured sibling is exactly what the writer/reader agreement check refuses'

# --- The launcher and standalone result dispatch, executed: the exact dispatch statements of Test-RuntimeGameResult.ps1 (raw
# game result) and Test-RuntimeResult.ps1 (final result) run on the production-shaped records, then on the obsolete shape.
foreach ($rel in @('Test-RuntimeGameResult.ps1','Test-RuntimeResult.ps1')) {
    $parseErrors = $null
    $ast = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "runtime/$rel"), [ref]$null, [ref]$parseErrors)
    foreach ($case in @(@('cavalier-banner-aura','Assert-KmcCavalierBannerEvidence',$req,$valid), @('cavalier-banner-charge','Assert-KmcCavalierBannerChargeEvidence',$chargeReq,$chargeValid))) {
        $dispatch = @($ast.FindAll({ param($node) $node -is [Management.Automation.Language.IfStatementAst] -and
            $node.Clauses[0].Item1.Extent.Text -ceq ('$request.scenario -ceq ''' + $case[0] + '''') -and
            $node.Clauses[0].Item2.Extent.Text.Trim().StartsWith('{ ' + $case[1] + ' $request ') }, $true))
        Check ($parseErrors.Count -eq 0 -and $dispatch.Count -eq 1) "$rel holds one $($case[0]) dispatch to $($case[1])"
        $call = [scriptblock]::Create('param($request,$co,$coldGame) ' + $dispatch[0].Extent.Text)
        $raw = $rel -ceq 'Test-RuntimeGameResult.ps1'
        $record = Copy-Evidence $case[3]
        $threw = $null
        try { if ($raw) { & $call $case[2] $record $null } else { & $call $case[2] $null ([pscustomobject]@{ cavalierIsolatedCold = $record }) } } catch { $threw = $_.Exception.Message }
        Check ($null -eq $threw) "$rel dispatch accepts the production-shaped $($case[0]) record"
        $record = Copy-Evidence $case[3]
        if ($case[0] -ceq 'cavalier-banner-aura') { $record.combatFixture.banner | Add-Member NoteProperty placement ([pscustomobject]@{ limit = 18.288 }); $record.combatFixture.banner.geometry.PSObject.Properties.Remove('plan') }
        else { $record.combatFixture.bannerCharge.rolls[0].banner = @() }
        $threw = $null
        try { if ($raw) { & $call $case[2] $record $null } else { & $call $case[2] $null ([pscustomobject]@{ cavalierIsolatedCold = $record }) } } catch { $threw = $_.Exception.Message }
        Check ($null -ne $threw) "$rel dispatch refuses the obsolete or mutated $($case[0]) record"
    }
}

# Control owners: the foundation owner and both hires, distinct.
Check (((Get-KmcBannerControlOwners $req $valid) -join ',') -ceq 'rider,s5,s20') 'control owners are the owner and both hires'

# Registration: request reader, display plan, stable session, dispatch and launcher.
foreach ($pair in @(@('cav03-banner-aura-01','cavalier-banner-aura'),@('cav03-banner-aura-02','cavalier-banner-aura'),@('cav03-banner-aura-03',''),@('cav08-banner-aura-01','cavalier-banner-aura'),@('cav08-banner-aura-02','cavalier-banner-aura'),@('cav08-banner-aura-03','cavalier-banner-aura'),@('cav08-banner-aura-04',''),
    @('cav03-banner-charge-01','cavalier-banner-charge'),@('cav03-banner-charge-02','cavalier-banner-charge'),@('cav03-banner-charge-03',''))) {
    Check ((Get-KmcCavalierPlannedScenario $pair[0]) -ceq $pair[1]) "display plan maps $($pair[0]) to '$($pair[1])'"
}
foreach ($run in 'cav03-banner-aura-01','cav03-banner-aura-02','cav08-banner-aura-01','cav08-banner-aura-02','cav08-banner-aura-03','cav03-banner-charge-01','cav03-banner-charge-02') { Check (@(Get-KmcSprint03StableAttempts) -ccontains $run) "$run carries the stable-session guard" }
Check ((@(Get-KmcStrikeAttempts Modern) -ccontains 'cav03-banner-charge-01') -and (@(Get-KmcStrikeAttempts Modern) -ccontains 'cav03-banner-charge-02')) 'both Banner charge runs take the modern strike armour checks'
foreach ($rel in @('runtime/Test-RuntimeGameResult.ps1','runtime/Test-RuntimeResult.ps1')) {
    $lines = [IO.File]::ReadAllLines((Join-Path $PSScriptRoot $rel))
    $challenge = @($lines | Where-Object { $_.Contains('{ Assert-KmcCavalierCombatFixtureEvidence $request') })
    $own = @($lines | Where-Object { $_.Contains("-ceq 'cavalier-banner-aura') { Assert-KmcCavalierBannerEvidence `$request") })
    $charge = @($lines | Where-Object { $_.Contains("-ceq 'cavalier-banner-charge') { Assert-KmcCavalierBannerChargeEvidence `$request") })
    Check ($challenge.Count -eq 1 -and !$challenge[0].Contains('cavalier-banner-aura') -and $challenge[0].Contains("'cavalier-banner-charge'") -and $own.Count -eq 1 -and $charge.Count -eq 1) "$rel dispatches the aura run to its own reader only and the charge run to the strike and Banner charge readers"
}
$gameResult = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeGameResult.ps1'))
Check ($gameResult.Contains("elseif (`$request.scenario -ceq 'cavalier-banner-aura') { Get-KmcBannerControlOwners `$request `$holder }")) 'the game result reads the Banner control owners'
$requestReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeRequest.ps1'))
Check ($requestReader.Contains("(`$request.scenario -ceq 'cavalier-banner-aura' -and `$request.runId -cnotin @('cav03-banner-aura-01','cav03-banner-aura-02','cav08-banner-aura-01','cav08-banner-aura-02','cav08-banner-aura-03'))") -and
    $requestReader.Contains("(`$request.scenario -ceq 'cavalier-banner-charge' -and `$request.runId -cnotin @('cav03-banner-charge-01','cav03-banner-charge-02'))")) 'the request reader admits exactly five Banner aura and two Banner charge runs'
$launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1'))
Check ($launcher.Contains("'cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low'") -and
    !$launcher.Contains("'cavalier-banner-aura','cavalier-banner-aura'") -and !$launcher.Contains("'cavalier-banner-charge','cavalier-banner-charge'")) 'the launcher registers both Banner scenarios once beside the Tactician scenarios'
$protocol = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Diagnostics\RuntimeProtocol.cs'))
Check ($protocol.Contains('if (scenario == CavalierBannerAuraScenario) return run == "cav03-banner-aura-01" || run == "cav03-banner-aura-02" || run == "cav08-banner-aura-01" || run == "cav08-banner-aura-02" || run == "cav08-banner-aura-03";') -and
    $protocol.Contains('if (scenario == CavalierBannerChargeScenario) return run == "cav03-banner-charge-01" || run == "cav03-banner-charge-02";')) 'the protocol declares exactly five Banner aura and two Banner charge runs'

if ($checks -eq 0) { throw 'No Banner reader check ran.' }
Write-Host "PASS Cavalier Banner reader checks $checks"
