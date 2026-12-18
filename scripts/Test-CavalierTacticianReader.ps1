[CmdletBinding()] param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')

# Synthetic reader cases for the Sprint 03A Tactician runs. Only the live game produces qualification evidence.
# Review R4: the synthetic evidence follows the structure of the native receipts cav03-tactician-share-04 and -swift-01 (their
# feat, variant and buff identities, game times, pools and carried-fact handover), written with the production driver's own
# field names; the driver cross-check below compares every synthetic record's fields with the keys the driver writes.
$checks = 0
function Check([bool]$Condition, [string]$Detail) { if (-not $Condition) { throw "FAIL $Detail" }; $script:checks++; Write-Host "PASS $Detail" }
function Copy-Evidence($Value) { ConvertFrom-Json (ConvertTo-Json -InputObject $Value -Depth 40) }

$std = 'f7b00160924a01a3b4abe63e91a3b2d4'; $swiftParent = '69cd01dcac2541e62de735eb8ae366b0'
# The receipts' native feats and the product identities of their variants and buffs.
$TT = 'd26eb8ab2aabd0e45a4d7eec0340bbce'; $OF = '422dab7309e1ad343935f33a4d6e9f11'; $CD = '992fd59da1783de49b135ad89142c6d7'
$ttStd = '79c04afbdb3e34079666087082c4721d'; $ttSwift = '815aa2a7834186dbacc8a68c88482f61'; $ttBuff = 'dcfb8dcde6d6a4e72e6216b4be920ebd'
$ofStd = '6d371f856985ec3212b6381f86128f4d'; $ofSwift = '9232c700560df7468c9d6578676bb8c1'; $ofBuff = 'd43627e1ca57cb5b9cd47bd854b277e2'
$cdSwift = '86f47a7d1ff686f2802c2fefb48e8812'; $cdBuff = '49fa1aaa57e7c0b1364b8950c7e9d09e'
$scSwift = 'c7379a0217346eedbf6d74c99119b622'; $scBuff = 'ecdbbee148c77d7e0e647f5d6078851a'; $swSwift = 'ad30da49e96fa55e990f6288ad073853'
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
# TacticianFacts, field for field (featFacts lists every fact instance as guid/hash/rank; here one rank-1 instance per held feat).
function Unit([string]$Id, [string[]]$Feats, [object[]]$Shares, [int]$Pool = 0, [int]$PoolMax = 1) {
    [ordered]@{id=$Id;cavalier=0;character=1;tactician=$false;greater=$false;master=$false;pool=$Pool;poolMax=$PoolMax;picks=@();feats=@($Feats);featFacts=@($Feats | ForEach-Object { "$_/1" })
        shares=@($Shares);visible=@();variantFeats=@();standard=0.0;swift=0.0;conscious=$true;position=@(-24.0,7.3,13.2)}
}
# TacticianShares, field for field: the carried token is the carried fact's identity hash (0 when not carrying).
function Share([string]$Caster, [double]$Remaining, [bool]$Carries, [int]$Carried = 0, [string]$Feat = $TT, [string]$Buff = $ttBuff) {
    [ordered]@{feat=$Feat;caster=$Caster;buff=$Buff;remaining=$Remaining;carries=$Carries;carried=$(if ($Carries) { $Carried } else { 0 })}
}
function VariantFeat([string]$Variant, [string]$Parent, [string]$Feat, [string]$Action, [string]$State) { [ordered]@{variant=$Variant;parent=$Parent;feat=$Feat;action=$Action;state=$State} }
# TacticianRange, field for field: an ally, conscious, not blind, the caster visible, in line of sight.
function Row([string]$Id, [bool]$In, [string]$Refusal, [bool]$IsCaster = $false) {
    [ordered]@{id=$Id;isCaster=$IsCaster;ally=$true;conscious=$true;blind=$false;casterHidden=$false;distance=3.0;corpulence=0.5;inRange=$In;los=$true;refusal=$Refusal}
}
# TacticianEveryShare: only units holding a share.
function EveryOf($World) { ,@($World | Where-Object { @($_.shares).Count -gt 0 } | ForEach-Object { [ordered]@{id=$_.id;shares=@($_.shares)} }) }
function Layout { [ordered]@{originsTried=1;crowdedOrigins=0;bystanders=0;origin=@(-24.06,7.29,13.01);distances=@(2.46,5.03,3.75)} }

# ---- share (structure of cav03-tactician-share-04: Tandem Trip, A cast at 43201.278 for 18 s, B at 43201.665 for 18 s) ----
function Hire([string]$Id, [int]$Hash, [int]$Pool = 1) {
    $h = Unit $Id @("$TT/$Hash") @() $Pool 1
    $h.cavalier = 1; $h.tactician = $true; $h.picks = @("1:$TT")
    $state = if ($Pool -gt 0) { 'castable' } else { 'unavailable' }
    $h.visible = @("${std}:shown", "${ttStd}:$state"); $h.variantFeats = @(VariantFeat $ttStd $std $TT 'Standard' $state)
    $h
}
# The hires A (own fact 111) and B (own fact 222); A's share created the owner's (901), the owner's Horse's (902) and A's Horse's (903) facts.
function World([double]$RemainingA, [int]$PoolA = 0, [int]$PoolB = 1) {
    @((Unit 'rider' @("$TT/901") @(Share 'hireA' $RemainingA $true 901)), (Unit 'horse' @("$TT/902") @(Share 'hireA' $RemainingA $true 902)),
      (Hire 'hireA' 111 $PoolA), (Unit 'hireAHorse' @("$TT/903") @(Share 'hireA' $RemainingA $true 903)),
      (Unit 'hireB' @("$TT/222") @(Share 'hireA' $RemainingA $false) $PoolB), (Unit 'hireBHorse' @() @()), (Unit 'main' @() @()))
}
function Clean([int]$PoolA = 1, [int]$PoolB = 1) { @((Unit 'rider' @() @()), (Unit 'horse' @() @()), (Hire 'hireA' 111 $PoolA), (Unit 'hireAHorse' @() @()), (Hire 'hireB' 222 $PoolB), (Unit 'hireBHorse' @() @()), (Unit 'main' @() @())) }
# After B's cast: B reaches the owner, hire A, A's Horse and its own Horse (moved in; B created its fact 905); the owner's Horse left.
function SecondWorld {
    $w = World 17.613 0 0
    foreach ($u in $w) {
        if ($u.id -cin @('rider','hireAHorse')) { $u.shares = @($u.shares) + @(Share 'hireB' 18.0 $false) }
        if ($u.id -ceq 'hireA') { $u.shares = @(Share 'hireB' 18.0 $false) }
        if ($u.id -ceq 'hireBHorse') { $u.shares = @(Share 'hireB' 18.0 $true 905); $u.feats = @("$TT/905"); $u.featFacts = @("$TT/905/1") }
    }
    $w
}
# The first expiry (A's end): B's shares stay and each fact A carried passes, as the same instance, to B's share on that unit.
$firstExpiry = Clean 0 0
foreach ($u in $firstExpiry) {
    if ($u.id -ceq 'rider') { $u.shares = @(Share 'hireB' 0.375 $true 901); $u.feats = @("$TT/901"); $u.featFacts = @("$TT/901/1") }
    if ($u.id -ceq 'hireA') { $u.shares = @(Share 'hireB' 0.375 $false) }
    if ($u.id -ceq 'hireAHorse') { $u.shares = @(Share 'hireB' 0.375 $true 903); $u.feats = @("$TT/903"); $u.featFacts = @("$TT/903/1") }
    if ($u.id -ceq 'hireBHorse') { $u.shares = @(Share 'hireB' 0.375 $true 905); $u.feats = @("$TT/905"); $u.featFacts = @("$TT/905/1") }
}
$older = Unit 'rider' @() @(); $older.cavalier = 1
# TacticianTeamwork: product key = native feat guid/name for the eleven keys, in the product order (the pinned 2.1.7b natives).
$teamwork = @(@($script:KmcTacticianIdentities | ForEach-Object { $_.Split('|')[0] }) | ForEach-Object { "$_=$($script:KmcTacticianNativeFeats[$_])/$_" })
# TacticianCast, field for field (record version 2).
function Cast([string]$Caster, [int]$Hash, [int]$Pool, [bool]$Available, [string]$Result, [double]$Before, [double]$After, $EveryBefore, $EveryAfter) {
    $spent = if ($Result -ceq 'Success') { $Pool - 1 } else { $Pool }
    [ordered]@{available=$Available;visible=$true;before=(Hire $Caster $Hash $Pool);everyBefore=@($EveryBefore);gameSecondsBefore=$Before;commandAction='Standard'
        variant=$ttStd;variantFeat=$TT;variantAction='Standard';runFault=$null;interruptedUnfinished=$false;acted=$true;finished=$true;result=$Result
        commandSpell=$ttStd;commandExecutor=$Caster;gameSecondsAfter=$After;after=(Hire $Caster $Hash $spent);everyAfter=@($EveryAfter)}
}
$castWorld = World 18.0
$shareCast = Cast 'hireA' 111 1 $true 'Success' 43201.238 43201.278 @() (EveryOf $castWorld)
$shareCast.frame = 565; $shareCast.world = $castWorld
$refused = Cast 'hireA' 111 0 $false 'Fail' 43201.638 43201.651 (EveryOf (World 17.64)) (EveryOf (World 17.627))
$refused.world = World 17.627
$second = [ordered]@{range=@((Row 'rider' $true 'None'),(Row 'horse' $false 'OutOfRange'),(Row 'hireA' $true 'None'),(Row 'hireAHorse' $true 'None'),(Row 'hireB' $true 'Caster' $true),(Row 'hireBHorse' $true 'None'),(Row 'main' $false 'OutOfRange'))}
foreach ($p in (Cast 'hireB' 222 1 $true 'Success' 43201.651 43201.665 (EveryOf (World 17.627)) (EveryOf (SecondWorld))).GetEnumerator()) { $second[$p.Key] = $p.Value }
$second.world = SecondWorld
$shareT = [ordered]@{
    recordVersion=2;teamwork=$teamwork;olderCheckpoint=$older;hire0=@(Hire 'hireA' 111);hire1=@(Hire 'hireB' 222);withdrawnExact=$true;autoLevelRestored=$true;feat="$TT/TandemTrip";layout=(Layout)
    beforeShare=(Clean)
    range=@((Row 'rider' $true 'None'),(Row 'horse' $true 'None'),(Row 'hireA' $true 'Caster' $true),(Row 'hireAHorse' $true 'None'),(Row 'hireB' $true 'None'),(Row 'hireBHorse' $false 'OutOfRange'),(Row 'main' $false 'OutOfRange'))
    cast=$shareCast
    afterMovement=(World 17.64);everyAfterMovement=(EveryOf (World 17.64))
    rangeAfterMovement=@((Row 'rider' $true 'None'),(Row 'horse' $false 'OutOfRange'),(Row 'hireA' $true 'Caster' $true),(Row 'hireAHorse' $true 'None'),(Row 'hireB' $true 'None'),(Row 'hireBHorse' $true 'None'),(Row 'main' $false 'OutOfRange'))
    pause=[ordered]@{before=(World 17.64);after=(World 17.64);held=$true;gameSecondsBefore=43201.638;gameSecondsAfter=43201.638}
    refused=$refused
    second=$second
    expiries=@([ordered]@{frame=2180;previousFrame=2179;previousGameSeconds=43219.274;gameSeconds=43219.29;world=$firstExpiry},[ordered]@{frame=2207;previousFrame=2206;previousGameSeconds=43219.652;gameSeconds=43219.666;world=(Clean 0 0)})
    final=(Clean 0 0);everyFinal=@();aiRestored=$true
}
$shareReq = New-Request 'cavalier-tactician-share' 'cav03-tactician-share-01'
$shareCold = Copy-Evidence ([ordered]@{owner=@{id='rider'};combatFixture=(New-Fixture 'cav03-tactician-share-01' $shareT)})

# ---- swift (structure of cav03-tactician-swift-01: picks Tandem Trip at 1, Outflank at 9, Coordinated Defense at 17; the pool
# stays at one use while levelling raises the maximum to five; one rest fills it; the swift cast at 43202.929 shares for 78 s) ----
$ownHash = @{ $OF = -687769600; $TT = 257942528; $CD = -1902333952 }
function Level([int]$L, [int]$Pool = 1) {
    $r = Unit 'hireA' @() @() $Pool (1 + [Math]::Floor($L / 5))
    $r.cavalier = $L; $r.character = $L; $r.tactician = $true; $r.greater = $L -ge 9; $r.master = $L -ge 17
    $picks = @("1:$TT"); if ($L -ge 9) { $picks += "9:$OF" }; if ($L -ge 17) { $picks += "17:$CD" }
    $r.picks = $picks
    # feats and variants follow the native teamwork order (Outflank, Tandem Trip, Coordinated Defense).
    $held = @(@($OF,$TT,$CD) | Where-Object { $picks -contains ('1:' + $_) -or $picks -contains ('9:' + $_) -or $picks -contains ('17:' + $_) })
    $r.feats = @($held | ForEach-Object { "$_/$($ownHash[$_])" }); $r.featFacts = @($r.feats | ForEach-Object { "$_/1" })
    $state = if ($Pool -gt 0) { 'castable' } else { 'unavailable' }
    if ($L -lt 9) { $r.visible = @("${std}:shown", "${ttStd}:$state"); $r.variantFeats = @(VariantFeat $ttStd $std $TT 'Standard' $state) }
    else {
        $variant = @{ $OF = $ofSwift; $TT = $ttSwift; $CD = $cdSwift }
        $r.visible = @("${std}:hidden", "${swiftParent}:shown") + @($held | ForEach-Object { "$($variant[$_]):$state" })
        $r.variantFeats = @($held | ForEach-Object { VariantFeat $variant[$_] $swiftParent $_ 'Swift' $state })
    }
    $r
}
$levels = foreach ($L in 1..20) { Level $L }
function SwiftShare([double]$Remaining, [int]$Carried) { Share 'hireA' $Remaining $true $Carried $CD $cdBuff }
function SwiftWorld([double]$Remaining) {
    @((Unit 'rider' @("$CD/-345073664") @(SwiftShare $Remaining -345073664)), (Unit 'horse' @("$CD/1712336896") @(SwiftShare $Remaining 1712336896)),
      (Level 20 4), (Unit 'hireAHorse' @("$CD/-2143500288") @(SwiftShare $Remaining -2143500288)), (Unit 'main' @() @()))
}
function SwiftClean([int]$Pool) { @((Unit 'rider' @() @()), (Unit 'horse' @() @()), (Level 20 $Pool), (Unit 'hireAHorse' @() @()), (Unit 'main' @() @())) }
$swiftCastWorld = SwiftWorld 78.0
$swiftT = [ordered]@{recordVersion=2;teamwork=$teamwork;olderCheckpoint=$older;hire0=@($levels);withdrawnExact=$true;autoLevelRestored=$true
    rest=[ordered]@{id='hireA';poolBefore=1;poolMax=5;poolAfter=5};layout=(Layout)
    range=@((Row 'rider' $true 'None'),(Row 'horse' $true 'None'),(Row 'hireA' $true 'Caster' $true),(Row 'hireAHorse' $true 'None'),(Row 'main' $false 'OutOfRange'))
    beforeShare=(SwiftClean 5)
    cast=[ordered]@{available=$true;visible=$true;before=(Level 20 5);everyBefore=@();gameSecondsBefore=43202.897;commandAction='Swift'
        variant=$cdSwift;variantFeat=$CD;variantAction='Swift';runFault=$null;interruptedUnfinished=$false;acted=$true;finished=$true;result='Success'
        commandSpell=$cdSwift;commandExecutor='hireA';gameSecondsAfter=43202.929;after=(Level 20 4);everyAfter=(EveryOf $swiftCastWorld);recipient=$swiftCastWorld[0];world=$swiftCastWorld}
    expiries=@([ordered]@{frame=3054;previousFrame=3053;previousGameSeconds=43280.928;gameSeconds=43280.954;world=(SwiftClean 4)});final=(SwiftClean 4);everyFinal=@();aiRestored=$true}
$swiftReq = New-Request 'cavalier-tactician-swift' 'cav03-tactician-swift-01'
$swiftCold = Copy-Evidence ([ordered]@{owner=@{id='rider'};combatFixture=(New-Fixture 'cav03-tactician-swift-01' $swiftT)})

# ---- the synthetic records use exactly the fields the production driver writes (review R4; a sibling reader once read a field
# its writer never wrote) ----
$driverText = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Diagnostics\RuntimeAutomationHost.CavalierTactician.cs'))
function Get-DriverRegion([string]$Start, [string]$End) {
    $i = $driverText.IndexOf($Start, [StringComparison]::Ordinal)
    $j = if ($i -lt 0) { -1 } elseif ($End) { $driverText.IndexOf($End, $i + $Start.Length, [StringComparison]::Ordinal) } else { $driverText.Length }
    if ($i -lt 0 -or $j -lt 0) { throw "Driver region '$Start' not found." }
    $driverText.Substring($i, $j - $i)
}
function Get-DriverKeys([string]$Region, [string]$Prefix = '') {
    ,([string[]]@([regex]::Matches($Region, [regex]::Escape($Prefix) + '\["(\w+)"\]\s*=') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique))
}
function Get-Keys($Object) { ,([string[]]@($Object.PSObject.Properties | ForEach-Object { $_.Name } | Sort-Object -Unique)) }
function Same-Keys([string[]]$A, [string[]]$B) { ($A -join ',') -ceq ($B -join ',') }
$factsRegion = Get-DriverRegion 'private static JObject TacticianFacts(' 'private static JArray TacticianShares('
$split = $factsRegion.IndexOf('return new JObject', [StringComparison]::Ordinal)
$driverUnit = Get-DriverKeys $factsRegion.Substring($split)
$driverVariant = Get-DriverKeys $factsRegion.Substring(0, $split)
$driverShare = Get-DriverKeys (Get-DriverRegion 'private static JArray TacticianShares(' 'private static JArray TacticianEveryShare')
$driverEvery = Get-DriverKeys (Get-DriverRegion 'TacticianEveryShare() =>' 'private static JObject TacticianRange')
$driverRow = Get-DriverKeys (Get-DriverRegion 'private static JObject TacticianRange(' '// A walkable point')
$driverCast = Get-DriverKeys (Get-DriverRegion 'private IEnumerator TacticianCast(' 'private static JArray TacticianWorld') 'into'
$driverExpiry = Get-DriverKeys (Get-DriverRegion 'private IEnumerator TacticianExpiries(' 'private ScopedDiagnosticAiLease')
$driverPause = Get-DriverKeys (Get-DriverRegion 'new JObject { ["before"] = paused' 'finally { tacticianHoldPause')
$driverRest = Get-DriverKeys (Get-DriverRegion 'var rest = new JObject' 'tactician["rest"] = rest;')
$driverLayout = Get-DriverKeys (Get-DriverRegion 'tactician[key] = new JObject { ["originsTried"]' 'return new[] { origin }')
$shareRegion = Get-DriverRegion 'private IEnumerator TacticianShare(' 'private IEnumerator TacticianSwift('
$swiftRegion = Get-DriverRegion 'private IEnumerator TacticianSwift(' ''
$hiresRegion = Get-DriverRegion 'private IEnumerator TacticianHires(' 'private IEnumerator TacticianCast('
# TacticianHires delegates to CavalierHires with the tactician record as into; into["hire" + i] (CavalierHires) and tactician[key] with key "layout" (TacticianPlace) are written through computed keys.
$computed = @('hire0','hire1','layout')
$shareTKeys = Get-DriverKeys $shareRegion 'tactician'; $swiftTKeys = Get-DriverKeys $swiftRegion 'tactician'; $hiresTKeys = [string[]]((Get-DriverKeys $hiresRegion 'tactician') + (Get-DriverKeys $hiresRegion 'into'))
$driverShareT = [string[]]@($shareTKeys + $hiresTKeys + $computed | Sort-Object -Unique)
$driverSwiftT = [string[]]@($swiftTKeys + $hiresTKeys + @('hire0','layout') | Sort-Object -Unique)
$t = $shareCold.combatFixture.tactician; $w = $swiftCold.combatFixture.tactician
Check (Same-Keys (Get-Keys $t.cast.before) $driverUnit) "synthetic unit records carry exactly the driver's TacticianFacts fields ($($driverUnit -join ','))"
Check (Same-Keys (Get-Keys $w.hire0[19].variantFeats[0]) $driverVariant) "synthetic variant feats carry exactly the driver's fields ($($driverVariant -join ','))"
Check (Same-Keys (Get-Keys $t.cast.world[0].shares[0]) $driverShare) "synthetic shares carry exactly the driver's TacticianShares fields ($($driverShare -join ','))"
Check (Same-Keys (Get-Keys $t.cast.everyAfter[0]) $driverEvery) "synthetic every-unit entries carry exactly the driver's fields"
Check (Same-Keys (Get-Keys $t.range[0]) $driverRow) "synthetic range rows carry exactly the driver's TacticianRange fields"
$shareCastExtra = Get-DriverKeys $shareRegion 'cast'; $refusedExtra = Get-DriverKeys $shareRegion 'refused'; $secondExtra = Get-DriverKeys $shareRegion 'second'; $swiftCastExtra = Get-DriverKeys $swiftRegion 'cast'
Check (Same-Keys (Get-Keys $t.cast) ([string[]]@($driverCast + $shareCastExtra | Sort-Object -Unique))) "the synthetic share cast carries exactly TacticianCast's fields plus $($shareCastExtra -join ',')"
Check (Same-Keys (Get-Keys $t.refused) ([string[]]@($driverCast + $refusedExtra | Sort-Object -Unique))) "the synthetic refused cast carries exactly TacticianCast's fields plus $($refusedExtra -join ',')"
Check (Same-Keys (Get-Keys $t.second) ([string[]]@($driverCast + $secondExtra | Sort-Object -Unique))) "the synthetic second cast carries exactly TacticianCast's fields plus $($secondExtra -join ',')"
Check (Same-Keys (Get-Keys $w.cast) ([string[]]@($driverCast + $swiftCastExtra | Sort-Object -Unique))) "the synthetic swift cast carries exactly TacticianCast's fields plus $($swiftCastExtra -join ',')"
Check (Same-Keys (Get-Keys $t.expiries[0]) $driverExpiry) "synthetic expiry records carry exactly the driver's fields ($($driverExpiry -join ','))"
Check (Same-Keys (Get-Keys $t.pause) $driverPause) "the synthetic pause carries exactly the driver's fields"
Check (Same-Keys (Get-Keys $w.rest) $driverRest) "the synthetic rest carries exactly the driver's fields ($($driverRest -join ','))"
Check (Same-Keys (Get-Keys $t.layout) $driverLayout) "the synthetic layout carries exactly the driver's fields"
Check (Same-Keys (Get-Keys $t) $driverShareT) "the synthetic share record carries exactly the driver's tactician fields"
Check (Same-Keys (Get-Keys $w) $driverSwiftT) "the synthetic swift record carries exactly the driver's tactician fields"
$allDriverKeys = Get-DriverKeys $driverText
Check (@($script:KmcTacticianV2Fields | Where-Object { $allDriverKeys -cnotcontains $_ }).Count -eq 0) 'every field the reader requires from record version 2 is written by the driver'
Check ($driverText.Contains('private const int TacticianRecordVersion = 2;') -and @([regex]::Matches($driverText, 'tactician\["recordVersion"\] = TacticianRecordVersion;')).Count -eq 2) 'the driver marks both Tactician scenarios as record version 2'
# The reader's identity table is the product's (CavalierBlueprintIds.cs, Volley Fire reserved and excluded).
$idsText = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Domain\CavalierBlueprintIds.cs'))
$fromSource = @{}
foreach ($m in [regex]::Matches($idsText, 'new CavalierBlueprintId\("Tactician\.(\w+)\.(Standard|Swift|Buff)", "([0-9a-f]{32})", true\)')) {
    if (!$fromSource.ContainsKey($m.Groups[1].Value)) { $fromSource[$m.Groups[1].Value] = @{} }
    $fromSource[$m.Groups[1].Value][$m.Groups[2].Value] = $m.Groups[3].Value
}
$table = @($fromSource.Keys | Sort-Object | ForEach-Object { "$_|$($fromSource[$_].Standard)|$($fromSource[$_].Swift)|$($fromSource[$_].Buff)" })
Check ((($table) -join ';') -ceq ((@($script:KmcTacticianIdentities | Sort-Object)) -join ';') -and $table.Count -eq 11) 'the reader identity table equals the eleven Tactician identities of CavalierBlueprintIds.cs'

# ---- valid synthetic evidence passes, every check reported ----
$sharePassed = Assert-KmcCavalierTacticianEvidence $shareReq $shareCold -PassThru
Check ($sharePassed.Count -eq 37) "valid share evidence passes all $($sharePassed.Count) independent checks"
$swiftPassed = Assert-KmcCavalierTacticianEvidence $swiftReq $swiftCold -PassThru
Check ($swiftPassed.Count -eq 51) "valid swift evidence passes all $($swiftPassed.Count) independent checks"
foreach ($name in @('swift pool 4->5','swift pool 9->10','swift pool 14->15','swift pool 19->20','swift form 8->9','swift rest (pool before 1)','swift continuity','swift rest actor',
        'swift variant form','swift third pick binding','swift variant feats','swift cast command','swift expiry','swift expiry timing','swift fact instances','swift expiry bracket','swift feat keys','swift native feats')) {
    Check ($swiftPassed -ccontains $name) "the swift reader reports $name on its own"
}
foreach ($name in @('share cast command','share variant binding','share continuity','share second command','share shared recipient','share recipient expiries','share expiry timing','share fact instances','share variant feats','share feat keys','share expiry bracket','share native feat')) {
    Check ($sharePassed -ccontains $name) "the share reader reports $name on its own"
}
$swiftReq.runId = 'cav03-tactician-swift-02'; $swiftCold.combatFixture.runId = 'cav03-tactician-swift-02'
Check ($null -eq (Assert-KmcCavalierTacticianEvidence $swiftReq $swiftCold)) 'the second declared swift run passes and the reader writes nothing to the pipeline'
$swiftReq.runId = 'cav03-tactician-swift-01'; $swiftCold.combatFixture.runId = 'cav03-tactician-swift-01'
$interrupted = Copy-Evidence $shareCold
$interrupted.combatFixture.tactician.refused.finished = $false; $interrupted.combatFixture.tactician.refused.result = 'None'
$interrupted.combatFixture.tactician.refused.interruptedUnfinished = $true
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
$leak = [pscustomobject]@{feat=$TT;caster='hireA';buff=$ttBuff;remaining=1.0;carries=$true;carried=1}

# Recipients, re-derived from the native range facts.
Refuse $shareReq $shareCold { param($t) $t.cast.everyAfter = @($t.cast.everyAfter | Where-Object { $_.id -cne 'horse' }) } @('share recipients') 'wrong recipient set'
Refuse $shareReq $shareCold { param($t) $t.cast.everyAfter = @($t.cast.everyAfter | Where-Object { $_.id -cne 'hireAHorse' }) } @('share recipients') 'a recipient set missing a derived-eligible pet'
Refuse $shareReq $shareCold { param($t) $t.cast.everyAfter = @($t.cast.everyAfter) + @([pscustomobject]@{id='hireBHorse';shares=@($leak)}) } @('share recipients') 'a recipient outside range'
Refuse $shareReq $shareCold { param($t) $t.cast.everyAfter = @($t.cast.everyAfter) + @([pscustomobject]@{id='stranger';shares=@($leak)}) } @('share recipients') 'a recipient outside the observed units'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.range 'hireBHorse').refusal = 'None' } @('share product refusal') 'a product admission beyond native range'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.range 'rider').refusal = 'OutOfRange' } @('share product refusal') 'a unit refused by the product but derived eligible'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.range 'horse').blind = $true } @('share product refusal','share recipients') 'a blind recipient'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.everyAfter 'rider').shares[0].remaining = 30.0 } @('share duration') 'remaining out of bounds'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'hireB').shares[0].carries = $true } @('share permanent owner') 'the permanent owner carrying'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.final 'rider').shares = @($leak) } @('share final') 'a leaked share in final'
Refuse $shareReq $shareCold { param($t) $t.everyFinal = @([pscustomobject]@{id='stranger';shares=@($leak)}) } @('share final') 'a leaked share elsewhere in the area'

# Review R4: each paid cast against one contradictory field at a time (same caster, command, Success, no fault or forced
# interruption, exactly one use). The refused control stays separate.
$paid = [ordered]@{
    'the caster before' = { param($c) $c.before.id = 'other' }
    'the caster after' = { param($c) $c.after.id = 'other' }
    'availability' = { param($c) $c.available = $false }
    'visibility' = { param($c) $c.visible = $false }
    'the command' = { param($c) $c.commandAction = 'Move' }
    'acted' = { param($c) $c.acted = $false }
    'finished' = { param($c) $c.finished = $false }
    'the result' = { param($c) $c.result = 'Fail' }
    'a run fault' = { param($c) $c.runFault = 'InvalidOperationException: refused' }
    'a forced interruption' = { param($c) $c.interruptedUnfinished = $true }
    'a missing run-fault record (version 2)' = { param($c) $c.PSObject.Properties.Remove('runFault') }
    'a missing interruption record (version 2)' = { param($c) $c.PSObject.Properties.Remove('interruptedUnfinished') }
    'two uses spent (pool before)' = { param($c) $c.before.pool = [int]$c.before.pool + 1 }
    'no use spent (pool after)' = { param($c) $c.after.pool = [int]$c.before.pool }
    'a changed maximum' = { param($c) $c.after.poolMax = [int]$c.after.poolMax + 1 }
}
$command = [ordered]@{
    'the variant (another form or feat)' = { param($c) $c.variant = $(if ($c.variant -ceq $ttStd) { $ttSwift } else { $scSwift }) }
    "the variant's feat" = { param($c) $c.variantFeat = $OF }
    "the variant's action" = { param($c) $c.variantAction = 'Move' }
    "the command's ability" = { param($c) $c.commandSpell = $ofStd }
    "the command's executor" = { param($c) $c.commandExecutor = 'main' }
}
foreach ($case in @(@($shareReq,$shareCold,'cast','share cast action','share cast command'), @($shareReq,$shareCold,'second','share second action','share second command'), @($swiftReq,$swiftCold,'cast','swift cast','swift cast command'))) {
    $key = $case[2]
    foreach ($field in $paid.Keys) {
        $mutate = $paid[$field]
        Refuse $case[0] $case[1] ({ param($t) & $mutate $t.$key }.GetNewClosure()) @($case[3]) "$($case[3]) given one contradictory field ($field)"
    }
    foreach ($field in $command.Keys) {
        $mutate = $command[$field]
        Refuse $case[0] $case[1] ({ param($t) & $mutate $t.$key }.GetNewClosure()) @($case[4]) "$($case[4]) given one contradictory field ($field)"
    }
}
Refuse $shareReq $shareCold { param($t) $t.cast.before.visible = @("${std}:shown", "${ttStd}:unavailable") } @('share cast command') 'a cast variant that was not castable before the cast'

# The refused cast (a separate control).
Refuse $shareReq $shareCold { param($t) $t.refused.everyAfter = @($t.refused.everyAfter) + @([pscustomobject]@{id='main';shares=@($leak)}) } @('share refused') 'a refused cast that created a share'
Refuse $shareReq $shareCold { param($t) $t.refused.available = $true } @('share refused') 'a refused cast that was available'
Refuse $shareReq $shareCold { param($t) $t.refused.result = 'Success' } @('share refused') 'a refused cast that succeeded'
Refuse $shareReq $shareCold { param($t) $t.refused.finished = $false } @('share refused') 'an unfinished refused cast left running'
Refuse $shareReq $shareCold { param($t) $t.refused.after.pool = 1 } @('share refused') 'a refused cast that changed the pool'
Refuse $shareReq $shareCold { param($t) $t.refused.after.id = 'hireB' } @('share refused') 'a refused cast recorded on another caster afterwards'
Refuse $shareReq $shareCold { param($t) $t.refused.everyAfter = @($t.refused.everyAfter | Where-Object { $_.id -cne 'rider' }) } @('share refused') 'a refused cast that removed a share'
# The second source.
Refuse $shareReq $shareCold { param($t) $r = Unit-Of $t.second.everyAfter 'rider'; $r.shares = @($r.shares | Where-Object { $_.caster -cne 'hireA' }) } @('share second keeps first') "B's cast removing A's share"
Refuse $shareReq $shareCold { param($t) $t.second.everyAfter = @($t.second.everyAfter | Where-Object { $_.id -cne 'hireBHorse' }) } @('share second recipients') "B's recipients missing an eligible unit"
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.second.everyAfter 'hireA').shares[0].remaining = 40.0 } @('share second recipients') "B's share out of bounds"
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.second.range 'hireA').refusal = 'Ally' } @('share second refusal') "B's product refusal differing from the derivation"
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.second.world 'rider').shares[1].carries = $true } @('share second world') 'two carrying sources'
# Variant binding (review R4).
Refuse $shareReq $shareCold { param($t) $t.hire0[0].visible = @("${std}:shown", "${ofStd}:castable") } @('share variant binding') "a hire showing another feat's variant than its share"
Refuse $shareReq $shareCold { param($t) $t.hire1[0].visible = @("${std}:shown", "${ttSwift}:castable") } @('share variant binding') 'an L1 hire showing the swift form'
Refuse $shareReq $shareCold { param($t) $t.hire0[0].variantFeats[0].feat = $OF } @('share variant feats') 'a visible variant naming a feat that is not the pick'
Refuse $shareReq $shareCold { param($t) foreach ($u in @($t.cast.everyAfter)) { foreach ($s in @($u.shares)) { $s.buff = $ofBuff } } } @('share variant binding') "a cast delivering another feat's share buff"
# Continuity (review R4).
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.final 'hireA').pool = 1 } @('share continuity') 'a pool refunded after the cast'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.refused.world 'hireB').pool = 0 } @('share continuity') "B's use spent before its cast"
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.beforeShare 'hireA').feats = @("$TT/112") } @('share continuity') 'a hire whose fact differs from its level record'
# The named recipient shared by both casters (review R4).
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.beforeShare 'rider').feats = @("$TT/900") } @('share shared recipient') 'a recipient that already held the feat'
Refuse $shareReq $shareCold { param($t) $t.olderCheckpoint.picks = @("1:$TT") } @('share shared recipient') 'a recipient with a Tactician pick'
Refuse $shareReq $shareCold { param($t) $r = Unit-Of $t.second.range 'rider'; $r.inRange = $false; $r.refusal = 'OutOfRange' } @('share shared recipient') 'a recipient the second caster did not admit'
Refuse $shareReq $shareCold { param($t) $r = Unit-Of $t.second.world 'rider'; $r.shares = @($r.shares | Where-Object { $_.caster -cne 'hireB' }) } @('share shared recipient') "a recipient without the second caster's share"
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'rider').shares[0].carried = 999 } @('share shared recipient') 'a first share carrying another fact than the one held'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.second.world 'rider').feats = @("$TT/904") } @('share shared recipient') 'a second cast that replaced the recipient fact'
# Expiries and the final state.
Refuse $shareReq $shareCold { param($t) $t.expiries = @($t.expiries[1]) } @('share expiries','share recipient expiries') 'only one expiry entry'
Refuse $shareReq $shareCold { param($t) $t.expiries = @($t.expiries[0], $t.expiries[1], $t.expiries[1]) } @('share recipient expiries') 'a duplicate expiry record'
Refuse $shareReq $shareCold { param($t) $t.expiries[0].world = @($t.expiries[0].world | Where-Object { $_.id -cne 'rider' }) } @('share recipient expiries') 'the recipient absent from the first expiry'
Refuse $shareReq $shareCold { param($t) $t.expiries[0].world = @($t.expiries[0].world) + @(Unit-Of $t.expiries[0].world 'rider') } @('share recipient expiries') 'the recipient twice in the first expiry'
Refuse $shareReq $shareCold { param($t) $t.expiries[0].world = @($t.expiries[0].world | Where-Object { $_.id -cne 'hireAHorse' }) } @('share expiries') "a second-source recipient absent from the first expiry (no longer skipped)"
Refuse $shareReq $shareCold { param($t) $r = Unit-Of $t.expiries[0].world 'rider'; $r.feats = @("$TT/906"); $r.shares[0].carried = 906 } @('share recipient expiries') 'a surviving fact that is a new instance'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.expiries[1].world 'rider').feats = @("$TT/901") } @('share recipient expiries') 'the fact kept at the second expiry'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.expiries[0].world 'rider').feats = @() } @('share expiries') 'the carried fact lost at the first expiry'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.expiries[0].world 'hireAHorse').shares = @() } @('share expiries') "B's share ending with A's"
Refuse $shareReq $shareCold { param($t) $t.expiries[1].gameSeconds = 43219.29 } @('share expiries') 'expiries not strictly ordered'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.final 'horse').feats = @("$TT/902") } @('share final') 'a temporary feat kept'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.final 'hireA').feats = @("$TT/112") } @('share final') 'a hire whose own feat was replaced'
# Expiry clock (review R4): one native tick is at most 1/12 s plus 1 ms.
Refuse $shareReq $shareCold { param($t) $t.expiries[0].gameSeconds = 43219.278 + 0.2 } @('share expiry timing') 'a late first expiry (0.2 s after its end)'
Refuse $shareReq $shareCold { param($t) $t.expiries[0].gameSeconds = 43219.278 - 0.05 } @('share expiry timing') 'a first expiry before its recorded end'
Refuse $shareReq $shareCold { param($t) $t.expiries[1].gameSeconds = 43219.665 + 0.09 } @('share expiry timing') 'a second expiry one tick late'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.everyAfter 'rider').shares[0].remaining = 17.0 } @('share expiry timing') 'a recorded remaining time the expiry contradicts'
# Fact instances (record version 2).
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.second.world 'rider').featFacts = @("$TT/901/1","$TT/904/1") } @('share fact instances') 'two facts of the feat from two sources'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'hireB').featFacts = @("$TT/222/1","$TT/907/1") } @('share fact instances') 'a permanent owner given a second fact'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.expiries[0].world 'hireAHorse').featFacts = @("$TT/908/1") } @('share fact instances') 'an instance that is not the carried one'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.final 'rider').featFacts = @("$TT/901/1") } @('share fact instances') 'a fact instance left after the shares ended'
# Pause, movement and restoration.
Refuse $shareReq $shareCold { param($t) $t.pause.gameSecondsAfter = 43201.7 } @('share pause') 'a pause with game time passing'
Refuse $shareReq $shareCold { param($t) $t.pause.held = $false } @('share pause') 'a pause that was not held'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.pause.after 'rider').shares[0].remaining = 16.0 } @('share pause') 'remaining time changing while paused'
Refuse $shareReq $shareCold { param($t) $t.everyAfterMovement = @($t.everyAfterMovement | Where-Object { $_.id -cne 'horse' }) } @('share movement') 'movement that removes a recipient'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.rangeAfterMovement 'hireBHorse').inRange = $false } @('share movement') 'no entrant crossing the boundary'
Refuse $shareReq $shareCold { param($t) $t.aiRestored = $false } @('restored') 'AI not restored'
Refuse $shareReq $shareCold { param($t) $t.autoLevelRestored = $false } @('restored') 'auto-level not restored'
# Identity, foundation and the hires.
Refuse $shareReq $shareCold { param($t) $t.withdrawnExact = $false } @('withdrawn exact') 'an inexact withdrawal'
Refuse $shareReq $shareCold { param($t) $t.olderCheckpoint.tactician = $true; $t.olderCheckpoint.picks = @("1:$TT") } @('older checkpoint') 'a retroactive Tactician on the older checkpoint'
Refuse $shareReq $shareCold { param($t,$f) $f | Add-Member foe ([pscustomobject]@{id='target'}) } @('no combat') 'a foe in a Tactician run'
Refuse $shareReq $shareCold { param($t,$f) $f.sourceSha256 = ('0' * 64) } @('identity') 'another foundation Manual'
Refuse $shareReq $shareCold { param($t,$f) $f.controlIdentityAfter.cavalierLevel = 1 } @('control identity') 'a changed control'
Refuse $shareReq $shareCold { param($t,$f) $f.cleanup.errors = @('pause') } @('cleanup') 'a cleanup fault'
Refuse $shareReq $shareCold { param($t) $t.hire1[0].picks = @("1:$('9' * 32)") } @('share pick') 'a second hire with another pick'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'horse').feats = @() } @('share new holders') 'a new recipient without the feat'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'hireB').feats = @("$TT/333") } @('share permanent owner') 'a replaced permanent feat'

# Swift levels.
Refuse $swiftReq $swiftCold { param($t) $t.hire0[8].picks = @($t.hire0[8].picks[0]); $t.hire0[8].visible = @($t.hire0[8].visible | Select-Object -First 3) } @('swift level 9') 'a missing pick at 9'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[8].visible = @("${std}:shown") + @($t.hire0[8].visible | Select-Object -Skip 1) } @('swift level 9','swift form 8->9') 'both forms shown at 9'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[4].poolMax = 1 } @('swift level 5','swift pool 4->5') 'the wrong pool at 5'
Refuse $swiftReq $swiftCold { param($t) $t.hire0 = @($t.hire0 | Select-Object -First 19) } @('swift records','swift cast','swift recipient') 'a missing level record'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[16].master = $false } @('swift level 17') 'no Master Tactician at 17'
Refuse $swiftReq $swiftCold { param($t) $t.rest.poolAfter = 4 } @('swift rest (pool before 1)') 'a rest that left four uses'
Refuse $swiftReq $swiftCold { param($t) $t.PSObject.Properties.Remove('rest') } @('swift rest (pool before ?)','swift continuity','swift rest actor') 'a missing rest record'
# Continuity across levels, rest and cast (review R4).
Refuse $swiftReq $swiftCold { param($t) $t.hire0[10].id = 'other' } @('swift continuity') 'a level record of another actor'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[10].pool = 2 } @('swift continuity') 'a pool refilled during levelling'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[12].feats = @("$OF/1","$TT/$($ownHash[$TT])") } @('swift continuity') 'a pick fact replaced during levelling'
Refuse $swiftReq $swiftCold { param($t) $t.rest.poolBefore = 2 } @('swift continuity') 'a rest that did not start from the levelled pool'
Refuse $swiftReq $swiftCold { param($t) $t.cast.before.feats = @("$OF/1","$TT/2","$CD/3") } @('swift continuity') 'a cast by another actor instance'
Refuse $swiftReq $swiftCold { param($t) (Unit-Of $t.final 'hireA').pool = 5 } @('swift continuity') 'a use refunded after the cast'
Refuse $swiftReq $swiftCold { param($t) $t.rest.id = 'other' } @('swift rest actor') 'a rest applied to another actor'
Refuse $swiftReq $swiftCold { param($t) $t.rest.poolMax = 4 } @('swift rest actor') 'a rested maximum that is not the level-20 maximum'
# Variant binding at every level, the third pick included (review R4).
Refuse $swiftReq $swiftCold { param($t) $t.hire0[11].visible = @($t.hire0[11].visible | ForEach-Object { $_ -replace "^${ttSwift}:", "${ttStd}:" }) } @('swift variant form') 'the standard variant shown in the swift form'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[11].visible = @($t.hire0[11].visible | ForEach-Object { $_ -replace "^${ttSwift}:", "${swSwift}:" }) } @('swift variant form') 'a variant swapped for another feat between picks'
Refuse $swiftReq $swiftCold { param($t) foreach ($i in 16..19) { $t.hire0[$i].visible = @($t.hire0[$i].visible | ForEach-Object { $_ -replace "^${cdSwift}:", "${scSwift}:" }) } } @('swift third pick binding') "a third-pick variant of another feat than the shared one"
Refuse $swiftReq $swiftCold { param($t) foreach ($u in @($t.cast.everyAfter)) { foreach ($s in @($u.shares)) { $s.buff = $scBuff } } } @('swift third pick binding') "a swift cast delivering another feat's share buff"
Refuse $swiftReq $swiftCold { param($t) @($t.hire0[16].variantFeats | Where-Object { $_.variant -ceq $cdSwift })[0].feat = $TT } @('swift variant feats') 'two variants naming one pick'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[19].variantFeats[0].action = 'Standard' } @('swift variant feats') 'a variant recorded with the wrong native action'
Refuse $swiftReq $swiftCold { param($t) @($t.hire0[8].variantFeats | Where-Object { $_.variant -ceq $ofSwift })[0].feat = $CD } @('swift variant feats') 'a variant naming a feat not yet earned'
# The cast and its recipient.
Refuse $swiftReq $swiftCold { param($t) $t.cast.recipient.shares[0].remaining = 18.0 } @('swift recipient') 'a three-round share at 20'
Refuse $swiftReq $swiftCold { param($t) $t.cast.recipient.shares[0].carried = 999 } @('swift recipient') 'a share carrying another fact than the one held'
Refuse $swiftReq $swiftCold { param($t) (Unit-Of $t.beforeShare 'rider').feats = @("$CD/1") } @('swift recipient') 'a recipient that already held the feat'
Refuse $swiftReq $swiftCold { param($t) $t.cast.everyAfter = @($t.cast.everyAfter | Where-Object { $_.id -cne 'hireAHorse' }) } @('swift recipients') 'a swift recipient set missing the pet'
Refuse $swiftReq $swiftCold { param($t) (Unit-Of $t.range 'main').refusal = 'None' } @('swift product refusal') 'a swift product admission beyond range'
# The swift expiry (review R4: it must have evidence).
Refuse $swiftReq $swiftCold { param($t) $t.expiries = @() } @('swift expiry','swift expiry timing') 'no swift expiry record'
Refuse $swiftReq $swiftCold { param($t) $t.expiries = @($t.expiries[0], $t.expiries[0]) } @('swift expiry') 'a duplicate swift expiry record'
Refuse $swiftReq $swiftCold { param($t) $t.expiries[0].world = @($t.expiries[0].world | Where-Object { $_.id -cne 'rider' }) } @('swift expiry') 'the recipient absent from the expiry'
Refuse $swiftReq $swiftCold { param($t) (Unit-Of $t.expiries[0].world 'rider').shares = @($t.cast.recipient.shares[0]) } @('swift expiry') 'a share remaining at the expiry'
Refuse $swiftReq $swiftCold { param($t) $t.expiries[0].gameSeconds = 43280.929 + 0.2 } @('swift expiry timing') 'a late swift expiry'
Refuse $swiftReq $swiftCold { param($t) $t.expiries[0].gameSeconds = 43280.929 - 0.01 } @('swift expiry timing') 'a swift expiry before its recorded end'
Refuse $swiftReq $swiftCold { param($t) (Unit-Of $t.cast.world 'rider').featFacts = @("$CD/-345073664/1","$CD/5/1") } @('swift fact instances') 'a recipient holding two facts of the feat'
Refuse $swiftReq $swiftCold { param($t) (Unit-Of $t.cast.world 'hireA').featFacts = @("$OF/$($ownHash[$OF])/1","$TT/$($ownHash[$TT])/1") } @('swift fact instances') 'a caster missing its third pick fact'
Refuse $swiftReq $swiftCold { param($t) $g = $t.hire0[19].picks[2].Split(':')[1]; foreach ($u in @($t.final)) { if ($u.id -ceq 'horse') { $u.feats = @("$g/9") } } } @('swift final') 'a temporary recipient (the Horse) that kept the feat'
Refuse $swiftReq $swiftCold { param($t) (Unit-Of $t.final 'rider').feats = @("$CD/-345073664") } @('swift final') 'the untrained recipient keeping the feat'
Refuse $swiftReq $swiftCold { param($t) $t.everyFinal = @([pscustomobject]@{id='rider';shares=@($leak)}) } @('swift final') 'a swift share left in the area'
Refuse $swiftReq $swiftCold { param($t) $t.aiRestored = $false } @('restored') 'swift AI not restored'

# Review R4 follow-up: the share variant feats are required on their own; each key tied to its native feat; ranks; the bracket.
Refuse $shareReq $shareCold { param($t) $t.hire1[0].variantFeats[0].feat = $OF } @('share variant feats') "the second hire's variant naming a feat that is not its pick"
Refuse $shareReq $shareCold { param($t) $t.hire1[0].variantFeats = @() } @('share variant feats') "the second hire's variant feats empty"
function Swap-Teamwork($T, [string]$X, [string]$Y) {
    $gx = @($T.teamwork | Where-Object { $_.StartsWith("$X=") })[0].Split('=')[1]; $gy = @($T.teamwork | Where-Object { $_.StartsWith("$Y=") })[0].Split('=')[1]
    $T.teamwork = @($T.teamwork | ForEach-Object { if ($_.StartsWith("$X=")) { "$X=$gy" } elseif ($_.StartsWith("$Y=")) { "$Y=$gx" } else { $_ } })
}
Refuse $shareReq $shareCold { param($t) Swap-Teamwork $t 'TandemTrip' 'Outflank' } @('share feat keys') 'the Tandem Trip key wired to the Outflank feat'
Refuse $shareReq $shareCold { param($t) foreach ($u in @($t.second.everyAfter)) { foreach ($s in @($u.shares)) { if ($s.caster -ceq 'hireB') { $s.buff = $ofBuff } } } } @('share feat keys') 'an Outflank share buff carrying the Tandem Trip feat'
Refuse $shareReq $shareCold { param($t) $t.second.variant = $ofStd; $t.second.commandSpell = $ofStd } @('share feat keys') 'an Outflank cast variant naming the Tandem Trip feat'
Refuse $shareReq $shareCold { param($t) $t.teamwork = @($t.teamwork | Select-Object -Skip 1) } @('share feat keys') 'a teamwork map missing a key'
Refuse $shareReq $shareCold { param($t) $t.teamwork = @($t.teamwork | ForEach-Object { if ($_.StartsWith('ShieldWall=')) { "ShieldWall=$TT/TandemTrip" } else { $_ } }) } @('share feat keys') 'a teamwork map naming one feat twice'
Refuse $swiftReq $swiftCold { param($t) Swap-Teamwork $t 'CoordinatedDefense' 'Outflank' } @('swift feat keys') 'the Coordinated Defense key wired to the Outflank feat'
Refuse $swiftReq $swiftCold { param($t) $t.hire0[3].variantFeats[0].variant = $ofStd } @('swift feat keys') 'a level-4 Outflank variant recorded for the Tandem Trip feat'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'rider').featFacts = @("$TT/901/2") } @('share fact instances') 'a recipient whose fact gained a second rank'
Refuse $shareReq $shareCold { param($t) (Unit-Of $t.cast.world 'hireB').featFacts = @("$TT/222/2") } @('share fact instances') 'a permanent owner whose own fact gained a rank from the share'
Refuse $swiftReq $swiftCold { param($t) (Unit-Of $t.cast.world 'hireA').featFacts = @("$OF/$($ownHash[$OF])/1","$TT/$($ownHash[$TT])/1","$CD/$($ownHash[$CD])/2") } @('swift fact instances') 'a caster whose third pick fact gained a rank'
Refuse $shareReq $shareCold { param($t) $t.expiries[0].previousGameSeconds = 43219.28 } @('share expiry bracket') 'a first expiry whose previous unchanged sample is after its end'
Refuse $shareReq $shareCold { param($t) $t.expiries[1].previousGameSeconds = 43219.665 } @('share expiry bracket') 'a second expiry whose previous unchanged sample is at its end'
Refuse $shareReq $shareCold { param($t) $t.expiries[1].PSObject.Properties.Remove('previousGameSeconds') } @('share expiry bracket') 'a version 2 expiry without its previous sample'
Refuse $swiftReq $swiftCold { param($t) $t.expiries[0].previousGameSeconds = 43280.93 } @('swift expiry bracket') 'a swift expiry whose previous unchanged sample is after its end'

# Review R4 re-review: the previous sample is the frame just before the observation and within one tick of it; the natives are pinned.
Refuse $shareReq $shareCold { param($t) $t.expiries[0].previousFrame = 2178 } @('share expiry bracket') 'a first expiry whose previous sample is two frames earlier (a skipped host frame)'
Refuse $shareReq $shareCold { param($t) $t.expiries[0].previousGameSeconds = 43219.2 } @('share expiry bracket') 'a first expiry whose previous sample is more than one tick before the observation'
Refuse $swiftReq $swiftCold { param($t) $t.expiries[0].previousFrame = 3050 } @('swift expiry bracket') 'a swift expiry whose previous sample is four frames earlier'
Refuse $swiftReq $swiftCold { param($t) $t.expiries[0].previousGameSeconds = 43280.86 } @('swift expiry bracket') 'a swift expiry whose previous sample is more than one tick before the observation'
Refuse $shareReq $shareCold { param($t) $t.teamwork = @($t.teamwork | ForEach-Object { if ($_.StartsWith('ShieldWall=')) { "ShieldWall=$($script:KmcTacticianNativeFeats['BackToBack'])/ShieldWall" } else { $_ } }) } @('share feat keys') "the Shield Wall key mapped to Back to Back's native guid"
Refuse $swiftReq $swiftCold { param($t) $t.teamwork = @($t.teamwork | ForEach-Object { if ($_.StartsWith('PreciseStrike=')) { "PreciseStrike=$('e' * 32)/PreciseStrike" } else { $_ } }) } @('swift feat keys') 'a key mapped to a non-native guid'
Refuse $shareReq $shareCold { param($t) $t.feat = "$TT/Outflank" } @('share native feat') 'a recorded feat whose name is another native feat'
Refuse $swiftReq $swiftCold { param($t) foreach ($i in 8..19) { $t.hire0[$i].visible = @($t.hire0[$i].visible | ForEach-Object { $_ -replace "^${ofSwift}:", "${swSwift}:" }) } } @('swift native feats') 'the Outflank pick shown as the Shield Wall variant from 9 on'
Refuse $swiftReq $swiftCold { param($t) foreach ($i in 8..19) { $t.hire0[$i].picks = @($t.hire0[$i].picks | ForEach-Object { $_ -replace "^9:$OF", "9:$('e' * 32)" }) } } @('swift native feats') 'a level-9 pick that is no native teamwork feat'

# Independence: an action, an effect and a cleanup failure are all reported together.
Refuse $shareReq $shareCold { param($t,$f) $t.cast.after.pool = 1; (Unit-Of $t.final 'rider').shares = @($leak); $f.cleanup.pauseRestored = $false } @('share cast action','share final','cleanup') 'three independent failures at once'

# Review R4: a receipt from the earlier driver (no recordVersion and none of its fields) fails exactly the checks that need them,
# each with the distinct not-recorded message, and passes the rest; a version 2 record missing one reports it as missing.
function Remove-V2Fields($Value) {
    if ($Value -is [array]) { foreach ($item in $Value) { Remove-V2Fields $item }; return }
    if ($Value -isnot [System.Management.Automation.PSCustomObject]) { return }
    foreach ($name in @('recordVersion','teamwork','previousGameSeconds','previousFrame','featFacts','variantFeats','variant','variantFeat','variantAction','commandSpell','commandExecutor','runFault','interruptedUnfinished')) { $Value.PSObject.Properties.Remove($name) }
    foreach ($p in @($Value.PSObject.Properties)) { Remove-V2Fields $p.Value }
}
foreach ($case in @(@($shareReq,$shareCold,@('share cast command','share second command','share fact instances','share variant feats','share feat keys','share expiry bracket')), @($swiftReq,$swiftCold,@('swift cast command','swift rest actor','swift variant feats','swift fact instances','swift expiry bracket','swift feat keys')))) {
    $old = Copy-Evidence $case[1]
    Remove-V2Fields $old.combatFixture.tactician
    if ($null -ne $old.combatFixture.tactician.PSObject.Properties['rest']) { $old.combatFixture.tactician.rest.PSObject.Properties.Remove('id'); $old.combatFixture.tactician.rest.PSObject.Properties.Remove('poolMax') }
    $message = ''; try { Assert-KmcCavalierTacticianEvidence $case[0] $old } catch { $message = $_.Exception.Message }
    $failed = @(($message -replace '^Tactician evidence failed \d+ check\(s\): ', '') -split ' \|\| ' | Where-Object { $_ })
    $names = @($failed | ForEach-Object { $_.Split(':')[0] })
    Check ((($names | Sort-Object) -join ',') -ceq ((@($case[2]) | Sort-Object) -join ',') -and @($failed | Where-Object { !$_.Contains('not recorded by this driver version') }).Count -eq 0) "an earlier-driver $($case[0].scenario) receipt fails exactly $($case[2] -join ', ') as not recorded by this driver version"
}
$v2Missing = Copy-Evidence $shareCold; (Unit-Of $v2Missing.combatFixture.tactician.cast.world 'rider').PSObject.Properties.Remove('featFacts')
$m = $null; try { Assert-KmcCavalierTacticianEvidence $shareReq $v2Missing } catch { $m = $_.Exception.Message }
Check ($null -ne $m -and $m.Contains('share fact instances:') -and $m.Contains('is missing from a recordVersion 2 record') -and !$m.Contains('not recorded by this driver version')) 'a version 2 record missing a field fails as missing, not as not recorded'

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
Check ($launcher.Contains("'cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low'") -and
    !$launcher.Contains("'cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-share'")) 'the launcher registers every Tactician scenario once beside the typed Challenge'

# F3: the hire helper consumes its level-1 pick after the committed hire and before any later level.
$driver = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierTactician.cs'))
$hireAt = $driver.IndexOf('CommitFixtureHire(game, build)'); $consumeAt = $driver.IndexOf('BuilderFallbackChoice.ConsumeFirstLevelPin(build.Choices, graph.TacticianSelection.AssetGuid);')
$levelAt = $driver.IndexOf('CommitChallengeFixtureLevel(game, graph, unit, build')
Check ($hireAt -gt 0 -and $consumeAt -gt $hireAt -and $levelAt -gt $consumeAt -and [regex]::Matches($driver, 'ConsumeFirstLevelPin').Count -eq 1) 'the level-1 Tactician pick is consumed once, after the hire commits and before the next level'

if ($checks -eq 0) { throw 'No Tactician reader check ran.' }
Write-Host "PASS Cavalier Tactician reader checks $checks"
