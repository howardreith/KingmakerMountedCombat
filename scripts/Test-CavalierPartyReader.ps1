[CmdletBinding()] param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')

# Synthetic reader cases for the Sprint 03 party pair (cavalier-party-save, cavalier-party-cold). No native run exists; only the live
# game produces qualification evidence. The synthetic evidence is built only from the fields the production writers write: each
# record type's fields are extracted from the C# writers (path-bound regions) and the synthetic record must carry exactly those; under
# strict mode a field a reader reads that no writer writes fails the valid case. Every reader check is then refused by one mutation.
$checks = 0
function Check([bool]$Condition, [string]$Detail) { if (-not $Condition) { throw "FAIL $Detail" }; $script:checks++; Write-Host "PASS $Detail" }
function Copy-Evidence($Value) { ConvertFrom-Json (ConvertTo-Json -InputObject $Value -Depth 40) }

$diag = Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Diagnostics'
$partyText = [IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.CavalierParty.cs'))
$tacticianText = [IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.CavalierTactician.cs'))
$bannerText = [IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.CavalierBanner.cs'))
$fixtureText = [IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.CavalierChallengeFixture.cs'))
$coldText = [IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.CavalierIsolatedCold.cs'))
function Get-Region([string]$Text, [string]$Start, [string]$End) {
    $i = $Text.IndexOf($Start, [StringComparison]::Ordinal)
    $j = if ($i -lt 0) { -1 } elseif ($End) { $Text.IndexOf($End, $i + $Start.Length, [StringComparison]::Ordinal) } else { $Text.Length }
    if ($i -lt 0 -or $j -lt 0) { throw "Writer region '$Start' not found." }
    $Text.Substring($i, $j - $i)
}
function Get-WriterKeys([string]$Region, [string]$Prefix = '') {
    $lead = if ($Prefix) { '(?<!\w)' + [regex]::Escape($Prefix) } else { '' }
    ,([string[]]@([regex]::Matches($Region, $lead + '\["(\w+)"\]\s*=(?!=)') | ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique))
}
function Get-Keys($Object) { ,([string[]]@($Object.PSObject.Properties | ForEach-Object { $_.Name } | Sort-Object -Unique)) }
function Same-Keys([string[]]$A, [string[]]$B) { (@($A | Sort-Object -Unique) -join ',') -ceq (@($B | Sort-Object -Unique) -join ',') }

$facts = Get-Region $tacticianText 'private static JObject TacticianFacts(' 'private static JArray TacticianShares('
$cast = Get-Region $tacticianText 'private IEnumerator TacticianCast(' 'private static JArray TacticianWorld'
$hires = Get-Region $tacticianText 'private IEnumerator CavalierHires(' 'private IEnumerator TacticianCast('
$save = Get-Region $partyText 'private IEnumerator PartySave(' '// The first eligible frame'
$cold = Get-Region $partyText 'private void PartyColdFirst(' ''
$measure = Get-Region $bannerText 'private static JObject BannerMeasureUnit(' '// One phase:'
$schemas = [ordered]@{
    Unit = Get-WriterKeys $facts.Substring($facts.IndexOf('return new JObject', [StringComparison]::Ordinal))
    Share = Get-WriterKeys (Get-Region $tacticianText 'private static JArray TacticianShares(' 'private static JArray TacticianEveryShare')
    Every = Get-WriterKeys (Get-Region $tacticianText 'private static JArray TacticianEveryShare()' '// The native facts each recipient')
    Banner = Get-WriterKeys (Get-Region $bannerText 'private static JObject BannerFacts(' '// The native facts membership')
    Effect = Get-WriterKeys (Get-Region $bannerText 'private static JArray BannerEffectRows(' '// The Banner rule listeners')
    Listeners = Get-WriterKeys (Get-Region $bannerText 'private static JObject BannerListeners(' 'private static bool BannerConscious(')
    Range = Get-WriterKeys (Get-Region $bannerText 'private static JObject BannerRange(' '// Every live native Banner area')
    Area = Get-WriterKeys (Get-Region $bannerText 'private static JArray BannerAreas(' '// Every unit in the loaded area holding')
    Census = Get-WriterKeys (Get-Region $bannerText 'private static JArray BannerCensus(' 'private static string BannerSignature(')
    State = Get-WriterKeys (Get-Region $partyText 'private static JObject PartyState(' '// Native Will saves')
    Save = Get-WriterKeys (Get-Region $bannerText 'private static JObject BannerSave(' '// One native attack roll')
    Attack = Get-WriterKeys (Get-Region $bannerText 'private static JObject BannerAttack(' 'private static JObject BannerMeasureUnit(')
    Side = Get-WriterKeys (Get-Region $bannerText 'private static JObject BannerSideState(' 'private static JArray BannerMorale(')
    Expiry = Get-WriterKeys (Get-Region $tacticianText 'into.Add(new JObject { ["frame"]' '});')
    Cast = Get-WriterKeys $cast 'into'
    Rest = Get-WriterKeys (Get-Region $save 'rests.Add(new JObject' '});')
    Layout = Get-WriterKeys (Get-Region $tacticianText 'tactician[key] = new JObject { ["originsTried"]' 'return new[] { origin }')
    Settle = Get-WriterKeys (Get-Region $bannerText '["frames"] = frames' 'yield break;')
    Foe = Get-WriterKeys (Get-Region $save '["id"] = target.UniqueId' 'tactician["hostile"]')
    Party = [string[]]@((Get-WriterKeys $save 'tactician') + (Get-WriterKeys $hires 'into') + @('hire0','hire1','layout') | Sort-Object -Unique)
    Cold = Get-WriterKeys $cold 'party'
    Round = Get-WriterKeys (Get-Region $partyText 'rounds.Add(new JObject' '});')
    Turn = Get-WriterKeys (Get-Region ([IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.CavalierTacticianCombat.cs'))) 'private static JObject TacticianTurn(' '// Wait for the actor')
    Checkpoint = [string[]]@((Get-WriterKeys (Get-Region $fixtureText '["before"] = observed, ["saveAllowed"]' 'if (!fixtureAdmission.Checkpoint)')) +
        (Get-WriterKeys (Get-Region $fixtureText 'var cp = (JObject)fixtureEvidence["checkpoint"];' 'if (fixtureAdmission.Checkpoint)') 'cp') | Sort-Object -Unique)
    Manual = Get-WriterKeys (Get-Region $fixtureText '["fileName"] = saved.FileName' 'cp["callbacks"]')
    Cleanup = Get-WriterKeys (Get-Region $fixtureText '["targetRemoved"] = fixtureTargets?.TargetEntityRemoved' 'fixtureSettled = true;')
}
# The probe row: the measure writer's own top-level fields (its nested morale, save and attack kinds are separate records).
$schemas['Probe'] = [string[]]@((Get-WriterKeys $measure) | Where-Object { $_ -cnotin @('attack','nonCharge','charge','opportunityOnly','opportunity') })
Check (@($schemas.Keys | Where-Object { @($schemas[$_]).Count -eq 0 }).Count -eq 0 -and $schemas.Count -eq 27) "the writer model extracts 27 record types from the driver sources"

# The synthetic world: S5 and S20, the untrained main character, the foundation owner (no Tactician pick before Sprint 03) and its
# Horse, the hires' Horses and the hostile; the shared feat F; one area per source.
$F = 'f' * 32; $G = 'a1' * 16; $H = 'b2' * 16
$allies = @('s5','s20','main','rider','horse','s5h','s20h')
function Unit([string]$Id, [int]$Level, [string[]]$Picks, [string[]]$FactRows, [object[]]$Shares) {
    $FactRows = @($FactRows | Where-Object { $_ }); $Picks = @($Picks | Where-Object { $_ }); $Shares = @($Shares | Where-Object { $null -ne $_ })
    [ordered]@{id=$Id;cavalier=$Level;character=[Math]::Max($Level,1);tactician=($Level -gt 0);greater=($Level -ge 9);master=($Level -ge 17);pool=1;poolMax=2;picks=@($Picks)
        feats=@($FactRows | ForEach-Object { $p = $_.Split('/'); $p[0] + '/' + $p[1] });featFacts=@($FactRows);shares=@($Shares);visible=@();variantFeats=@();standard=0.0;swift=0.0;conscious=$true;position=@(1.0,0.0,2.0)}
}
function Share([string]$Caster, [double]$Remaining, [bool]$Carries, [int]$Carried) { [ordered]@{feat=$F;caster=$Caster;buff=('c' * 32);remaining=$Remaining;carries=$Carries;carried=$Carried} }
function Effect([string]$Caster) { [ordered]@{caster=$Caster;area=('a' + $Caster);instance=7;icon=$true;name='Banner';hidden=$false} }
function BannerRow([string]$Id, [int]$Level, [bool]$Ally) {
    $e = @(if ($Ally) { (Effect 's5'); (Effect 's20') })
    [ordered]@{id=$Id;cavalier=$Level;character=[Math]::Max($Level,1);banner=($Level -ge 5);greater=($Level -ge 14);aura=($Level -ge 5);lifeState='Conscious';conscious=$true;sleeping=$false
        unconscious=$false;prone=$false;invisible=$false;blind=$false;seeInvisibility=$false;effects=$e;listeners=[ordered]@{save=$e.Count;attack=$e.Count};position=@(1.0,0.0,2.0)}
}
$levels = @{ s5 = 5; s20 = 20; rider = 1 }
function State([double]$T, [bool]$Live) {
    $r5 = 125.0 - $T; $r20 = 170.0 - $T
    $sh = { param($a) if ($Live) { $a } else { @() } }
    $units = @(
        (Unit 's5' 5 @("1:$F") @("$F/11/1") (& $sh @((Share 's20' $r20 $false 0)))),
        (Unit 's20' 20 @("1:$F","9:$G","17:$H") @("$F/21/1","$G/22/1","$H/23/1") (& $sh @((Share 's5' $r5 $false 0)))),
        (Unit 'main' 0 @() $(if ($Live) { @("$F/31/1") } else { @() }) (& $sh @((Share 's5' $r5 $true 31),(Share 's20' $r20 $false 0)))),
        (Unit 'rider' 1 @() $(if ($Live) { @("$F/41/1") } else { @() }) (& $sh @((Share 's5' $r5 $true 41),(Share 's20' $r20 $false 0)))),
        (Unit 'horse' 0 @() @() @()), (Unit 's5h' 0 @() @() @()), (Unit 's20h' 0 @() @() @()), (Unit 'foe' 0 @() @() @()))
    $banner = @($allies | ForEach-Object { BannerRow $_ $(if ($levels.ContainsKey($_)) { $levels[$_] } else { 0 }) $true }) + @(BannerRow 'foe' 0 $false)
    $range = @(foreach ($s in 's5','s20') { foreach ($b in $banner) { [ordered]@{source=$s;id=$b.id;isSource=($b.id -ceq $s);ally=($b.id -cne 'foe');distance=3.0;corpulence=0.5
        inRange=$true;los=$true;blind=$false;seeInvisibility=$false;conscious=$true;effects=$b.effects} } })
    [ordered]@{frame=[int](1000 + $T);gameSeconds=$T;inCombat=$false;paused=$false;tactician=$units;banner=$banner;range=$range
        areas=@([ordered]@{id='as5';caster='s5';ended=$false;units=$allies},[ordered]@{id='as20';caster='s20';ended=$false;units=$allies})
        census=@($allies | ForEach-Object { [ordered]@{id=$_;effects=@((Effect 's5'),(Effect 's20'))} })
        everyShare=@($units | Where-Object { @($_.shares).Count } | ForEach-Object { [ordered]@{id=$_.id;shares=$_.shares} })
        flags=@(@($allies | ForEach-Object { "$_/False/True/False" }) + @('foe/False/False/True'))}
}
function Probe([string]$Id) {
    $kind = { param($v) [ordered]@{value=$v;descriptor=0;triggered=$true} }
    $roll = { param($v,$c,$o) [ordered]@{value=$v;computed=$true;result='Hit';charge=$c;opportunity=$o;weaponRuleTriggered=$false} }
    $side = [ordered]@{will=3;attack=0;hp=10;buffs=4}
    [ordered]@{id=$Id;will=3;morale=[ordered]@{will=@();attack=@()};attackFloor=-1;effects=@((Effect 's5'),(Effect 's20'));before=$side
        saves=[ordered]@{none=(& $kind 3);fear=(& $kind 8);charm=(& $kind 5);compulsion=(& $kind 5);fearCompulsion=(& $kind 8)};target='main';weapon=('d' * 32)
        attacks=[ordered]@{nonCharge=(& $roll 5 $false $false);charge=(& $roll 9 $true $false);opportunityOnly=(& $roll 5 $false $true);opportunity=(& $roll 5 $true $true)};after=$side}
}
function Expiries([double]$T) { @([ordered]@{frame=2000;previousFrame=1999;previousGameSeconds=$T;gameSeconds=($T + 25.1);world=@(Unit 'main' 0 @() @() @())},
    [ordered]@{frame=2900;previousFrame=2899;previousGameSeconds=($T + 69.9);gameSeconds=($T + 70.1);world=@(Unit 'main' 0 @() @() @())}) }
$hire0 = @(1..5 | ForEach-Object { Unit 's5' $_ @("1:$F") @("$F/11/1") @() })
$hire1 = @(1..20 | ForEach-Object { Unit 's20' $_ @("1:$F") @("$F/21/1") @() })
function Cast([string]$Caster, [string]$Action) {
    [ordered]@{available=$true;visible=$true;before=(Unit $Caster 5 @() @() @());everyBefore=@();gameSecondsBefore=90.0;commandAction=$Action;variant=('e' * 32);variantFeat=$F
        variantAction=$Action;runFault=$null;interruptedUnfinished=$false;acted=$true;finished=$true;result='Success';commandSpell=('e' * 32);commandExecutor=$Caster
        gameSecondsAfter=91.0;after=(Unit $Caster 5 @() @() @());everyAfter=@()}
}
$src = [ordered]@{producerRunId='cav02-foundation-horse-01';ownerId='rider';petId='horse';mainId='main';manual=[ordered]@{sha256=$script:KmcPartyFoundationSha}}
$saveRequest = [ordered]@{runId='cav03-party-save-01';scenario='cavalier-party-save';commit=('a' * 40);dllSha256=('b' * 64);cavalierCold=$src}
$party = [ordered]@{recordVersion=1;teamwork=@();hire0=$hire0;hire1=$hire1;withdrawnExact=$true;autoLevelRestored=$true;feat=$F;sources=@('s5','s20')
    rests=@([ordered]@{id='s5';poolBefore=1;poolAfter=2},[ordered]@{id='s20';poolBefore=1;poolAfter=5});layout=[ordered]@{originsTried=1;crowdedOrigins=0;bystanders=0;origin=@(0.0,0.0,0.0);distances=@(2.5)}
    hostile='foe';castS5=(Cast 's5' 'Standard');castS20=(Cast 's20' 'Swift');settle=[ordered]@{settle=[ordered]@{frames=20;realSeconds=0.5;gameSeconds=0.6;settled=$true}}
    probes=@($allies | ForEach-Object { Probe $_ });atSave=(State 100.0 $true);committed=(State 100.5 $true);expiries=(Expiries 100.5);expiryCalm=@($true,$true);final=(State 172.0 $false);aiRestored=$true}
$manual = [ordered]@{fileName='Manual_2_KMC_CAV_PARTY.zks';internalName='KMC_CAV_PARTY';gameId=[guid]::NewGuid().ToString();gameName='KMC';area=('9' * 32);sha256=('c' * 64);length=4096}
$checkpoint = [ordered]@{before=@{};saveAllowed=$true;inCombat=$false;nativeNumber=2;inputSha256=$script:KmcPartyFoundationSha;requestedFrame=10;owner=@{};pet=@{};benefits=@()
    after=@{};manual=$manual;callbacks=1;loads=1;writes=1;completedFrame=12}
$fixture = [ordered]@{runId='cav03-party-save-01';candidate=('a' * 40);dll=('b' * 64);sourceRun='cav02-foundation-horse-01';sourceSha256=$script:KmcPartyFoundationSha
    rider='rider';horse='horse';control='main';party=$party;cleanup=[ordered]@{targetRemoved=$true;groupRemoved=$true;factionRemoved=$true;peerMemoryRemoved=$null;memoryRemoved=$true
        brainReleased=$true;sleeplessReleased=$true;aiRestored=$true;pairAiRestored=$null;pauseRestored=$true;errors=@()};foe=[ordered]@{id='foe';blueprint=('9' * 32);group='g';hostile=$true;distance=8.0};checkpoint=$checkpoint}
$saveCase = Copy-Evidence ([ordered]@{request=$saveRequest;cold=[ordered]@{combatFixture=$fixture;owner=[ordered]@{id='rider'}}})
$coldSrc = [ordered]@{producerRunId='cav03-party-save-01';ownerId='rider';petId='horse';mainId='main';chargeTargetId='foe';manual=[ordered]@{sha256=('c' * 64)}}
$coldRequest = [ordered]@{runId='cav03-party-cold-01';scenario='cavalier-party-cold';commit=('a' * 40);dllSha256=('b' * 64);cavalierCold=$coldSrc}
$coldParty = [ordered]@{hostile='foe';first=(State 100.2 $true);settled=(State 100.7 $true);later=(State 103.7 $true);probes=@($allies | ForEach-Object { Probe $_ })
    expiries=(Expiries 103.7);expiryCalm=@($true,$true);final=(State 175.0 $false)}
$coldCase = Copy-Evidence ([ordered]@{request=$coldRequest;cold=[ordered]@{party=$coldParty;owner=[ordered]@{id='rider'}};producer=$fixture})
# The turn-based cold run (cold-03 reads save-01): three recorded turns, the first with both shares, the second after S5's share ended
# (its carried facts handed to S20's share), the last after every share; the preferences restored exactly.
function Turn([int]$Round, [string]$Unit) { [ordered]@{turnBased=$true;round=$Round;unit=$Unit;status='Preparing';token=$Round;acting=$false} }
$mid = Copy-Evidence (State 128.0 $true)
foreach ($row in @($mid.tactician)) { $row.shares = @(@($row.shares) | Where-Object { $_.caster -cne 's5' }); foreach ($x in @($row.shares)) { if ($row.id -cin @('main','rider')) { $x.carries = $true; $x.carried = $(if ($row.id -ceq 'main') { 31 } else { 41 }) } } }
$mid.everyShare = @(@($mid.tactician) | Where-Object { @($_.shares).Count } | ForEach-Object { [pscustomobject]@{id=$_.id;shares=$_.shares} })
$turnParty = [ordered]@{hostile='foe';first=(State 100.2 $true);settled=(State 100.7 $true);later=(State 103.7 $true);probes=@($allies | ForEach-Object { Probe $_ })
    rounds=@([ordered]@{turn=(Turn 1 's5');real=20.0;state=(State 104.0 $true)},[ordered]@{turn=(Turn 5 'main');real=50.0;state=$mid},[ordered]@{turn=(Turn 13 's20');real=120.0;state=(State 176.0 $false)});mode=@($false,$true,$true,$true)
    final=(State 177.0 $false)}
$turnParty.final.inCombat = $true
$turnRequest = Copy-Evidence $coldRequest; $turnRequest.runId = 'cav03-party-cold-03'
$turnCase = Copy-Evidence ([ordered]@{request=$turnRequest;cold=[ordered]@{party=$turnParty;owner=[ordered]@{id='rider'}};producer=$fixture})

# Writer/reader field agreement: every synthetic record carries exactly its writer's fields.
$s = $saveCase.cold.combatFixture.party; $st = $s.atSave
$samples = [ordered]@{ Unit=$st.tactician[2]; Share=$st.tactician[2].shares[0]; Every=$st.everyShare[0]; Banner=$st.banner[0]; Effect=$st.banner[0].effects[0]; Listeners=$st.banner[0].listeners
    Range=$st.range[0]; Area=$st.areas[0]; Census=$st.census[0]; State=$st; Save=$s.probes[0].saves.fear; Attack=$s.probes[0].attacks.charge; Side=$s.probes[0].before
    Expiry=$s.expiries[0]; Cast=$s.castS5; Rest=$s.rests[0]; Layout=$s.layout; Settle=$s.settle.settle; Foe=$saveCase.cold.combatFixture.foe; Party=$s; Round=$turnCase.cold.party.rounds[0]; Turn=$turnCase.cold.party.rounds[0].turn
    Cold=[pscustomobject]@{expiries=1;expiryCalm=1;rounds=1;mode=1;hostile=1;first=1;settled=1;later=1;probes=1;final=1}
    Checkpoint=$saveCase.cold.combatFixture.checkpoint; Manual=$saveCase.cold.combatFixture.checkpoint.manual; Cleanup=$saveCase.cold.combatFixture.cleanup
    Probe=$null }
$probeSample = Probe 'x'; $probeSample['savesSkipped'] = 'guard'; $probeSample['attackSkipped'] = 'guard'; $samples['Probe'] = Copy-Evidence $probeSample
foreach ($k in $schemas.Keys) { Check (Same-Keys (Get-Keys $samples[$k]) $schemas[$k]) "synthetic $k records carry exactly the writer's fields ($($schemas[$k] -join ','))" }
Check ((Get-WriterKeys (Get-Region $bannerText 'private static JObject BannerMeasureUnit(' '// One phase:') 'row').Count -ge 1 -and $measure.Contains('["morale"] = new JObject { ["will"] = BannerMorale(unit.Stats.SaveWill), ["attack"] = BannerMorale(unit.Stats.AdditionalAttackBonus) }') -and
    $measure.Contains('into[BannerSaveKinds[i].Key] = BannerSave(unit, probes[i]);')) 'the probe row nests morale (will, attack) and one save per declared kind'

# The valid cases.
$saveReader = { param($e) Assert-KmcCavalierPartySaveEvidence $e.request $e.cold }
$coldReader = { param($e) Assert-KmcCavalierPartyColdEvidence $e.request $e.cold }
$crossReader = { param($e) Assert-KmcCavalierPartyCold $e.request $e.cold $e.producer }
& $saveReader (Copy-Evidence $saveCase); Check $true 'valid party save evidence passes every check'
& $coldReader (Copy-Evidence $coldCase); Check $true 'valid party cold evidence passes every check'
& $crossReader (Copy-Evidence $coldCase); Check $true 'valid cold evidence passes against its producer'
Check ((Same-Keys ((Get-Keys $coldCase.cold.party) + (Get-Keys $turnCase.cold.party)) $schemas['Cold']) -and !(Same-Keys (Get-Keys $coldCase.cold.party) (Get-Keys $turnCase.cold.party))) 'the real-time and turn-based cold records together carry exactly the cold writer''s fields'
& $coldReader (Copy-Evidence $turnCase); Check $true 'valid turn-based cold evidence passes every check'
& $crossReader (Copy-Evidence $turnCase); Check $true 'valid turn-based cold evidence passes against its producer'
$owners = Get-KmcPartyControlOwners $saveCase.request $saveCase.cold
Check ((@($owners) -join ',') -ceq 'rider,s5,s20' -and (@(Get-KmcPartyControlOwners $coldCase.request $coldCase.cold) -join ',') -ceq 'rider,s5,s20') 'the control owners are the foundation owner and both hires'
$moraled = Copy-Evidence $saveCase
foreach ($p in @($moraled.cold.combatFixture.party.probes | Where-Object { $_.id -cin @('main','horse') })) { $p.morale.will = @(3); $p.saves.fear.value = 5; $p.saves.fearCompulsion.value = 5; $p.saves.charm.value = 3; $p.saves.compulsion.value = 3 }
& $saveReader $moraled; Check $true 'an existing morale +3 leaves the Banner its non-stacking gain (fear +2, charm and compulsion 0)'

function Refuse([string]$What, [string]$Fragment, [scriptblock]$Reader, $Base, [scriptblock]$Mutate) {
    $copy = Copy-Evidence $Base
    & $Mutate $copy
    $message = $null
    try { & $Reader $copy } catch { $message = $_.Exception.Message }
    Check ($null -ne $message -and $message.Contains($Fragment)) "refuses $What"
}
function Row($Rows, [string]$Id) { @($Rows | Where-Object { $_.id -ceq $Id })[0] }
function Rename-Area($S, [string]$From, [string]$To) {
    foreach ($a in @($S.areas)) { if ($a.id -ceq $From) { $a.id = $To } }
    foreach ($r in @($S.banner) + @($S.census) + @($S.range)) { foreach ($e in @($r.effects)) { if ($e.area -ceq $From) { $e.area = $To } } }
}
$sv = 'saveRead'
$cases = @(
    @('an undeclared save run', 'identity', $saveReader, $saveCase, { param($e) $e.request.runId = 'cav03-party-save-03' }),
    @('a source with another level', 'unreadable', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.atSave.banner 's20').cavalier = 19 }),
    @('a hire short of its level', 'hires', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.hire1[-1].cavalier = 19 }),
    @('an unrested hire', 'rests', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.rests[1].poolAfter = 0 }),
    @('a swift share cast as standard', 'casts', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.castS20.variantAction = 'Standard' }),
    @('a hostile that is not hostile', 'hostile', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.foe.hostile = $false }),
    @('an unreadable state time', 'is not a number', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.atSave.frame = 'x' }),
    @('a save in combat', 'in combat', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.atSave.inCombat = $true }),
    @('an unobserved hostile', 'every party unit', $saveReader, $saveCase, { param($e) $s = $e.cold.combatFixture.party.atSave; $s.banner = @($s.banner | Where-Object { $_.id -cne 'foe' }); $s.tactician = @($s.tactician | Where-Object { $_.id -cne 'foe' }) }),
    @('a source without its aura', 'aura', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.atSave.banner 's20').aura = $false }),
    @('an ended Banner area', 'one live Banner area', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.atSave.areas[1].ended = $true }),
    @('a stale Banner effect', 'stale Banner effect', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.atSave.banner 'horse').effects[0].area = 'gone' }),
    @('a duplicate Banner effect', 'duplicate Banner effect', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.atSave.banner 'main'; $r.effects = @($r.effects) + @($r.effects[0]) }),
    @('a duplicate Banner listener', 'listeners', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.atSave.banner 'main').listeners.save = 3 }),
    @('a Banner effect outside the observed units', 'outside the observed', $saveReader, $saveCase, { param($e) $s = $e.cold.combatFixture.party.atSave; $s.census = @($s.census) + @([pscustomobject]@{id='stranger';effects=@()}) }),
    @('a pet under one Banner only', 'overlap both Banners', $saveReader, $saveCase, { param($e) $s = $e.cold.combatFixture.party.atSave; foreach ($r in @((Row $s.banner 'horse'),(Row $s.census 'horse'))) { $r.effects = @($r.effects[0]) }; (Row $s.banner 'horse').listeners.save = 1; (Row $s.banner 'horse').listeners.attack = 1 }),
    @('a hostile recorded as an ally', 'hostile', $saveReader, $saveCase, { param($e) @($e.cold.combatFixture.party.atSave.range | Where-Object { $_.id -ceq 'foe' })[0].ally = $true }),
    @('a duplicate teamwork fact', 'duplicate teamwork fact', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.atSave.tactician 'main'; $r.featFacts = @($r.featFacts) + @("$F/32/1") }),
    @('an orphaned carried fact', 'orphaned carried fact', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.atSave.tactician 'main').shares[0].carried = 999 }),
    @('two carriers of one feat', 'two carriers', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.atSave.tactician 'main'; $r.shares[1].carries = $true; $r.shares[1].carried = 31 }),
    @('a non-carrying share naming a fact', 'non-carrying share', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.atSave.tactician 'main').shares[1].carried = 5 }),
    @('a permanent owner without its feat', 'permanent owner', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.atSave.tactician 's20'; $r.featFacts = @("$G/22/1","$H/23/1") }),
    @('a share outside the observed units', 'share outside', $saveReader, $saveCase, { param($e) $s = $e.cold.combatFixture.party.atSave; $s.everyShare = @($s.everyShare) + @([pscustomobject]@{id='stranger';shares=@()}) }),
    @('one share missing on the untrained ally', 'both shares', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.atSave.tactician 'main'; $r.shares = @($r.shares[0]) }),
    @('a share left after every expiry', 'still holds', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.final.everyShare = @([pscustomobject]@{id='main';shares=@()}) }),
    @('game time running backwards', 'backwards', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.committed.gameSeconds = 99.0 }),
    @('a Banner area replaced at the write', 'Banner areas', $saveReader, $saveCase, { param($e) Rename-Area $e.cold.combatFixture.party.committed 'as5' 'as5b' }),
    @('changed Banner effects at the write', 'effects or listeners', $saveReader, $saveCase, { param($e) $s = $e.cold.combatFixture.party.committed; $r = Row $s.banner 'rider'; $r.effects = @(); $r.listeners.save = 0; $r.listeners.attack = 0; $s.census = @($s.census | Where-Object { $_.id -cne 'rider' }) }),
    @('a changed teamwork fact at the write', 'teamwork facts', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.committed.tactician 'horse'; $r.featFacts = @("$G/77/1") }),
    @('a lost share at the write', 'changes the shares', $saveReader, $saveCase, { param($e) $s = $e.cold.combatFixture.party.committed; $r = Row $s.tactician 'rider'; $r.shares = @($r.shares[0]); (Row $s.everyShare 'rider').shares = $r.shares }),
    @('a moved share end time', 'end time', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.committed.tactician 'main').shares[1].remaining = 80.0 }),
    @('a stacked fear morale', 'single strongest', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.probes 'main').saves.fear.value = 10 }),
    @('a missing save probe', 'no save probe', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.probes 'horse'; $r.PSObject.Properties.Remove('saves'); $r | Add-Member savesSkipped 'other' }),
    @('a charge roll of the weaker Banner', 'charge roll', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.probes 'main').attacks.charge.value = 6 }),
    @('a missing attack probe', 'no attack probe', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.probes 'main'; $r.PSObject.Properties.Remove('attacks'); $r | Add-Member attackSkipped 'other' }),
    @('another checkpoint name', 'checkpoint', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.checkpoint.manual.internalName = 'KMC_CAV_CHARGE' }),
    @('a hostile left after the save', 'cleanup', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.cleanup.targetRemoved = $false }),
    @('no expiry', 'no share expiry', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.expiries = @() }),
    @('expiries out of order', 'out of order', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.expiries[1].gameSeconds = 101.0 }),
    @('another hostile in the cold source', 'identity', $coldReader, $coldCase, { param($e) $e.cold.party.hostile = 'other' }),
    @('a cold load in combat', 'in combat', $coldReader, $coldCase, { param($e) $e.cold.party.first.inCombat = $true }),
    @('a share end that moves while loaded', 'end time', $coldReader, $coldCase, { param($e) (Row $e.cold.party.later.tactician 'main').shares[0].remaining = 30.0 }),
    @('a cold probe that stacks', 'single strongest', $coldReader, $coldCase, { param($e) (Row $e.cold.party.probes 'horse').saves.charm.value = 7 }),
    @('a cold share after every expiry', 'still holds', $coldReader, $coldCase, { param($e) $r = Row $e.cold.party.final.tactician 'main'; $r.featFacts = @("$F/31/1") }),
    @('another producer', 'lineage', $crossReader, $coldCase, { param($e) $e.request.cavalierCold.producerRunId = 'cav03-party-save-02' }),
    @('a reloaded identity that differs', 'identities', $crossReader, $coldCase, { param($e) $e.producer.control = 'rider2' }),
    @('a share end moved by the load', 'end time', $crossReader, $coldCase, { param($e) (Row $e.cold.party.first.tactician 'rider').shares[1].remaining = 60.0 }),
    @('a load later than the committed write', 'later than the committed write', $crossReader, $coldCase, { param($e) $s = $e.cold.party.first; $s.gameSeconds = 101.0; foreach ($r in @($s.tactician)) { foreach ($x in @($r.shares)) { $x.remaining = [double]$x.remaining - 0.8 } } }),
    @('a probe value changed by the load', 'probe values', $crossReader, $coldCase, { param($e) (Row $e.cold.party.probes 'horse').attacks.nonCharge.value = 4; (Row $e.cold.party.probes 'horse').attacks.charge.value = 8 })
)
$cases += @(
    @('a lease flag changed by the load', 'lease flags', $crossReader, $coldCase, { param($e) $s = $e.cold.party.first; $s.flags = @(@($s.flags) | ForEach-Object { $_ -replace '^foe/False/False', 'foe/False/True' }) }),
    @('a unit without its lease flags', 'lease flags once', $saveReader, $saveCase, { param($e) $s = $e.cold.combatFixture.party.atSave; $s.flags = @(@($s.flags) | Select-Object -Skip 1) }),
    @('a later sample in combat', 'in combat', $coldReader, $coldCase, { param($e) $e.cold.party.later.inCombat = $true }),
    @('an expiry in combat', 'in combat at an expiry', $coldReader, $coldCase, { param($e) $e.cold.party.expiryCalm[1] = $false }),
    @('a save-run expiry in combat', 'in combat at an expiry', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.expiryCalm = @($true) }),
    @('unrestored turn-based preferences', 'restored exactly', $coldReader, $turnCase, { param($e) $e.cold.party.mode[3] = $false }),
    @('a single recorded turn', 'fewer than two turns', $coldReader, $turnCase, { param($e) $e.cold.party.rounds = @($e.cold.party.rounds[0]) }),
    @('a real-time turn', 'not turn-based', $coldReader, $turnCase, { param($e) $e.cold.party.rounds[1].turn.turnBased = $false }),
    @('turns out of order', 'runs backwards', $coldReader, $turnCase, { param($e) $e.cold.party.rounds[1].turn.round = 0 }),
    @('a share end moved in turn-based combat', 'end time moved', $coldReader, $turnCase, { param($e) (Row $e.cold.party.rounds[0].state.tactician 'main').shares[1].remaining = 60.0 }),
    @('a share gone a round early', 'before its time', $coldReader, $turnCase, { param($e) $e.cold.party.rounds[1].state.gameSeconds = 118.0; foreach ($r in @($e.cold.party.rounds[1].state.tactician)) { foreach ($x in @($r.shares)) { $x.remaining = [double]$x.remaining + 10.0 } } }),
    @('no round passed', 'never passed a round', $coldReader, $turnCase, { param($e) foreach ($r in @($e.cold.party.rounds)) { $r.turn.round = 1 } }),
    @('a turn-based final out of combat', 'last turn-based sample', $coldReader, $turnCase, { param($e) $e.cold.party.final.inCombat = $false }),
    @('a turn-based final long after the last turn', 'last turn-based sample', $coldReader, $turnCase, { param($e) $e.cold.party.final.gameSeconds = 190.0 }),
    @('a turn-based final with flipped AI flags', 'last turn-based sample', $coldReader, $turnCase, { param($e) $s = $e.cold.party.final; $s.flags = @(@($s.flags) | ForEach-Object { $_ -replace '/False/True/False$', '/True/True/False' }) }),
    @('turn real time running backwards', 'runs backwards', $coldReader, $turnCase, { param($e) $e.cold.party.rounds[2].real = 10.0 }),
    @('a stale effect in a turn', 'stale Banner effect', $coldReader, $turnCase, { param($e) (Row $e.cold.party.rounds[1].state.banner 'horse').effects[0].area = 'gone' })
)
foreach ($c in $cases) { Refuse $c[0] $c[1] $c[2] $c[3] $c[4] }

# Lineage, registration and the product's own declarations (path-bound).
Check ((Test-KmcPartyPair 'cav03-party-cold-01' 'cav03-party-save-01') -and (Test-KmcPartyPair 'cav03-party-cold-02' 'cav03-party-save-02') -and
    !(Test-KmcPartyPair 'cav03-party-cold-01' 'cav03-party-save-02') -and !(Test-KmcPartyPair 'CAV03-PARTY-COLD-01' 'cav03-party-save-01') -and (Test-KmcPartyPair 'cav03-party-cold-03' 'cav03-party-save-01') -and (Test-KmcPartyPair 'cav03-party-cold-04' 'cav03-party-save-02') -and
    !(Test-KmcPartyPair 'cav03-party-cold-03' 'cav03-party-save-02') -and !(Test-KmcPartyPair 'cav03-party-cold-05' 'cav03-party-save-01')) 'each cold run consumes exactly its one declared save run'
Check ((Get-KmcCavalierPlannedScenario 'cav03-party-save-02') -ceq 'cavalier-party-save' -and (Get-KmcCavalierPlannedScenario 'cav03-party-cold-01') -ceq 'cavalier-party-cold' -and
    (Get-KmcCavalierPlannedScenario 'cav03-party-cold-04') -ceq 'cavalier-party-cold' -and (Get-KmcCavalierPlannedScenario 'cav03-party-cold-05') -ceq '' -and
    @(Get-KmcSprint03StableAttempts) -ccontains 'cav03-party-cold-04') 'the display plan and the session stamp declare the six party runs only'
$protocol = [IO.File]::ReadAllText((Join-Path $diag 'RuntimeProtocol.cs'))
Check ($protocol.Contains('internal static bool PartyWriter(string run) => run == "cav03-party-save-01" || run == "cav03-party-save-02";') -and
    $protocol.Contains('internal static string PartyProducer(string run) => run == "cav03-party-cold-01" || run == "cav03-party-cold-03" ? "cav03-party-save-01" :') -and
    $protocol.Contains('run == "cav03-party-cold-02" || run == "cav03-party-cold-04" ? "cav03-party-save-02" : null;') -and
    $protocol.Contains('internal static bool PartyTurns(string run) => run == "cav03-party-cold-03" || run == "cav03-party-cold-04";') -and
    $protocol.Contains('internal const string PartyLeaf = "Manual_2_KMC_CAV_PARTY.zks";') -and $protocol.Contains('if (scenario == PartySave) return PartyWriter(run);') -and
    $protocol.Contains('if (chargeReload || partyReload ? !Guid.TryParse(source.ChargeTargetId, out var target)')) 'the protocol declares the two save runs, their cold consumers, the party leaf and the durable hostile'
$authority = [IO.File]::ReadAllText((Join-Path $diag 'PersistenceSaveAuthorization.IsolatedCampaign.cs'))
$isolation = [IO.File]::ReadAllText((Join-Path $diag 'IsolatedCampaignColdIsolation.cs'))
$admission = [IO.File]::ReadAllText((Join-Path $diag 'CavalierCombatFixtureAdmission.cs'))
Check ($authority.Contains('if (!RuntimeRequest.ChargeWriter(runId) && !party || input?.FileName != CavalierColdSource.ManualLeaf ||') -and $authority.Contains('scope.PartyCheckpoint = party;') -and
    $isolation.Contains('var charge = request.Scenario == RuntimeRequest.StrikeSave || request.Scenario == RuntimeRequest.PartySave;') -and
    $admission.Contains('PartySave && (string)operations[1] != "party-manual-save"') -and $admission.Contains('ChargeSave != isolation.Authority.ChargeCheckpoint || PartySave != isolation.Authority.PartyCheckpoint ||') -and
    $admission.Contains('(BannerSelection || PartySave ? (ceiling != 5 && ceiling != 20) || tacticianHires.ContainsValue(ceiling) :')) 'the save run writes through the one-load one-write checkpoint authority, with its own operation and the Banner ceilings'
Check ($coldText.Contains('PartyColdFirst(game, service.Graph);') -and $coldText.Contains('if (PartyReload && coldFailures.Count == 0 && coldPasses == ColdExpectedAssertions)') -and
    $fixtureText.Contains('challengeRulesSequence = fixtureAdmission.PartySave ? PartySave(game, graph) :') -and
    $partyText.Contains('if (game.Player.IsInCombat || !game.SaveManager.IsSaveAllowed() || NativePersistenceIsolation.HasPendingWrites)')) 'the cold run records the first eligible frame and the save run refuses a save in combat'
$launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1'))
# Every launcher list naming the Banner charge run names the party save beside it (the action text names its own two scenarios).
Check (([regex]::Matches($launcher, "'cavalier-banner-charge','cavalier-party-save'")).Count -eq 13 -and ([regex]::Matches($launcher, "'cavalier-banner-charge'")).Count -eq 14 -and
    ([regex]::Matches($launcher, "'cavalier-strike-cold','cavalier-party-cold'")).Count -eq 11 -and
    $launcher.Contains("'cavalier-banner-aura','cavalier-party-save') -or (`$Scenario -ceq 'cavalier-strike-dual'") -and
    $launcher.Contains("if (`$Scenario -ceq 'cavalier-party-save') { `$coldOperations += 'party-manual-save' }") -and
    $launcher.Contains("-PartyCheckpoint:(`$Scenario -ceq 'cavalier-party-cold')") -and
    $launcher.Contains("elseif (`$Scenario -ceq 'cavalier-party-save') {'Manual_2_KMC_CAV_PARTY.zks'}")) 'the launcher registers both party scenarios, the hire authorization, the declared write, the cold source and both leaves'
$gameReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeGameResult.ps1'))
$finalReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeResult.ps1'))
$requestReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeRequest.ps1'))
Check ($gameReader.Contains("if (`$request.scenario -ceq 'cavalier-party-save') { Assert-KmcCavalierPartySaveEvidence `$request `$co }") -and
    $gameReader.Contains("if (`$request.scenario -ceq 'cavalier-party-cold') { Assert-KmcCavalierPartyColdEvidence `$request `$co }") -and
    $gameReader.Contains("@('cavalier-challenge-spent','cavalier-strike-save','cavalier-party-save'))") -and
    $finalReader.Contains("if (`$partyReload) { Assert-KmcCavalierPartyCold `$request `$coldGame.cavalierIsolatedCold `$producerGame.cavalierIsolatedCold.combatFixture } else {") -and
    $requestReader.Contains("(`$request.scenario -ceq 'cavalier-party-save' -and `$request.runId -cnotin @('cav03-party-save-01','cav03-party-save-02')) -or") -and
    $requestReader.Contains("if (`$partyCold -and !(Test-KmcPartyPair `$request.runId `$cold.producerRunId)) { throw 'Wrong party producer.' }")) 'the request, game-result and final readers dispatch each party run to its own reader and pin its producer'
$coldSource = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/CavalierColdSource.ps1'))
Check ($coldSource.Contains("if (`$PartyCheckpoint -and (`$SpentCheckpoint -or `$ChargeCheckpoint -or !(Test-KmcPartyPair `$ConsumerRunId `$ProducerRunId))) {throw 'The party checkpoint does not belong to this cold attempt.'}") -and
    $coldSource.Contains("if (`$PartyCheckpoint) { Assert-KmcCavalierPartySaveEvidence `$Request `$Game.cavalierIsolatedCold } else { Assert-KmcCavalierCombatFixtureEvidence `$Request `$Game.cavalierIsolatedCold }")) 'the cold source admits a party producer only through its own lineage and save reader'
Check ($partyText.Contains('coldPause = game.IsPaused;') -and $partyText.Contains('while (wait.MoveNext()) { PartyCustody(game); yield return null; }') -and
    $partyText.Contains('game.PauseBind();') -and $partyText.Contains('finally { (wait as IDisposable)?.Dispose(); }') -and
    $coldText.Contains('try { (partyCold as IDisposable)?.Dispose(); partyCold = null; }') -and $partyText.Contains('if (!inTurns && seen != null) throw new InvalidOperationException("Turn-based combat ended early");') -and
    $partyText.Contains('if (game.Player.IsInCombat) game.IsPaused = (coldPause = true).Value;') -and $partyText.Contains('if (!foe.Sleepless || foe.IsBrainActive) throw') -and
    $partyText.Contains('while (elapsedSeconds - started < 3) { PartyCustody(game); yield return null; }') -and $partyText.Contains('if (!inTurns || turn == null) continue;') -and
    $partyText.Contains('var a = owner.Group.Memory.Add(foe);') -and $partyText.Contains('!a.MatchesLoadedIsolatedCampaignColdPlan(') -and
    $coldText.Contains('if (coldPause.HasValue && !CavalierDialogShown()) Game.Instance.IsPaused = coldPause.Value;')) 'the cold run unpauses after the first frame and restores the loaded pause, keeps custody every frame and ends only turn-based turns natively'
$map = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'workflow-impact-map.json')
Check ($map.Contains('scripts/Test-CavalierPartyReader.ps1') -and $map.Contains('scripts/runtime/CavalierParty.ps1')) 'the impact map names the party reader and its self-test'
Write-Host "PASS Cavalier party reader checks $checks"
