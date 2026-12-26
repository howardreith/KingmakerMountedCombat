[CmdletBinding()] param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierColdSource.ps1')

# Synthetic reader cases for the Sprint 03 party pair (cavalier-party-save, cavalier-party-cold). No native run exists; only the live
# game produces qualification evidence. The synthetic evidence is built only from the fields the production writers write: each
# record type's fields are extracted from the C# writers (path-bound regions) and the synthetic record must carry exactly those; under
# strict mode a field a reader reads that no writer writes fails the valid case. Every reader check is then refused by one mutation.
# The Tactician part (every unit record, share, cast and expiry transition) is not written here at all: the compiled product's own
# TacticianCast, TacticianWorld, TacticianEveryShare and TacticianExpiries run on detached native units with the production share
# holders (scripts/cavalier/CavalierProbe.cs PartyWriterRecords) and their serialized output is the passing evidence.
$checks = 0
function Check([bool]$Condition, [string]$Detail) { if (-not $Condition) { throw "FAIL $Detail" }; $script:checks++; Write-Host "PASS $Detail" }
function Copy-Evidence($Value) { ConvertFrom-Json (ConvertTo-Json -InputObject $Value -Depth 40) }

$repoRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
# The production writers, offline: the compiled product and the native assemblies it was built against.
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
$nativeFeats = [string[]]@($script:KmcTacticianIdentities | ForEach-Object { $script:KmcTacticianNativeFeats[$_.Split('|')[0]] })
$writtenJson = [CavalierChassisProbe]::PartyWriterRecords($kmc, $nativeFeats)
$written = ConvertFrom-Json $writtenJson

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
$peace = Get-Region $partyText 'private void PartyPeace(' '// Every party character'
$guarded = Get-Region $partyText 'private static JArray PartyProbes(' 'private IEnumerator PartySave('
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
    Party = [string[]]@((Get-WriterKeys $save 'tactician') + (Get-WriterKeys $hires 'into') + (Get-WriterKeys $peace 'log') + (Get-WriterKeys $guarded 'into') + @('hire0','hire1','layout') | Sort-Object -Unique)
    # The Lion's Call load alone adds its ride, which has a reader of its own.
    Cold = [string[]]@(((Get-WriterKeys $cold 'party') | Where-Object { $_ -cne 'ride' }) + (Get-WriterKeys $peace 'log') + (Get-WriterKeys $guarded 'into'))
    Guard = Get-WriterKeys (Get-Region $partyText '["probeGuard"] = new JObject' '};').Substring(16)
    Round = Get-WriterKeys (Get-Region $partyText 'rounds.Add(new JObject' '});')
    Turn = Get-WriterKeys (Get-Region ([IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.CavalierTacticianCombat.cs'))) 'private static JObject TacticianTurn(' '// Wait for the actor')
    Checkpoint = [string[]]@((Get-WriterKeys (Get-Region $fixtureText '["before"] = observed, ["saveAllowed"]' 'if (!fixtureAdmission.Checkpoint)')) +
        (Get-WriterKeys (Get-Region $fixtureText 'var cp = (JObject)fixtureEvidence["checkpoint"];' 'if (fixtureAdmission.Checkpoint)') 'cp') | Sort-Object -Unique)
    Manual = Get-WriterKeys (Get-Region $fixtureText '["fileName"] = saved.FileName' 'cp["callbacks"]')
    Cleanup = Get-WriterKeys (Get-Region $fixtureText '["targetRemoved"] = fixtureTargets?.TargetEntityRemoved' 'fixtureSettled = true;')
}
# The probe row: the measure writer's own top-level fields (its nested morale, save and attack kinds are separate records).
$schemas['Probe'] = [string[]]@((Get-WriterKeys $measure) | Where-Object { $_ -cnotin @('attack','nonCharge','charge','opportunityOnly','opportunity') })
Check (@($schemas.Keys | Where-Object { @($schemas[$_]).Count -eq 0 }).Count -eq 0 -and $schemas.Count -eq 28) "the writer model extracts 28 record types from the driver sources"

# The world: S5 and S20, the untrained main character, the foundation owner (no Tactician pick before Sprint 03) and its Horse, the
# hires' Horses and the hostile; the shared feat F; one area per source. S5's share (five rounds) ends at 125 s, S20's (thirteen) at
# 174 s. World gives the compiled writers' own unit records at another moment of the same interval: both sources, S20 alone, or none.
# Shift renames every fact instance (another process).
$F = $nativeFeats[0]; $G = $nativeFeats[1]; $H = $nativeFeats[2]
$allies = @('s5','s20','main','rider','horse','s5h','s20h')
$ends = @{ s5 = 125.0; s20 = 174.0 }
$worlds = @{ both = $written.initial.tactician; one = $written.expiries[0].world; none = $written.expiries[1].world }
function World([double]$T, [string]$Holds, [int]$Shift = 0) {
    $rows = ConvertFrom-Json (ConvertTo-Json -InputObject $worlds[$Holds] -Depth 20)
    foreach ($row in @($rows)) {
        $row.feats = @(@($row.feats) | ForEach-Object { $p = $_.Split('/'); $p[0] + '/' + ([long]$p[1] + $Shift) })
        $row.featFacts = @(@($row.featFacts) | ForEach-Object { $p = $_.Split('/'); $p[0] + '/' + ([long]$p[1] + $Shift) + '/' + $p[2] })
        foreach ($x in @($row.shares)) { $x.remaining = $ends[[string]$x.caster] - $T; if ($x.carries) { $x.carried = [int]([long]$x.carried + $Shift) } }
    }
    $rows
}
function Effect([string]$Caster) { [ordered]@{caster=$Caster;area=('a' + $Caster);instance=7;icon=$true;name='Banner';hidden=$false} }
function BannerRow([string]$Id, [int]$Level, [bool]$Ally) {
    $e = @(if ($Ally) { (Effect 's5'); (Effect 's20') })
    [ordered]@{id=$Id;cavalier=$Level;character=[Math]::Max($Level,1);banner=($Level -ge 5);greater=($Level -ge 14);aura=($Level -ge 5);lifeState='Conscious';conscious=$true;sleeping=$false
        unconscious=$false;prone=$false;invisible=$false;blind=$false;seeInvisibility=$false;effects=$e;listeners=[ordered]@{save=$e.Count;attack=$e.Count};position=@(1.0,0.0,2.0)}
}
$levels = @{ s5 = 5; s20 = 20; rider = 1 }
function State([double]$T, [string]$Holds, [int]$Shift = 0) {
    $units = @(World $T $Holds $Shift)
    $banner = @($allies | ForEach-Object { BannerRow $_ $(if ($levels.ContainsKey($_)) { $levels[$_] } else { 0 }) $true }) + @(BannerRow 'foe' 0 $false)
    $range = @(foreach ($s in 's5','s20') { foreach ($b in $banner) { [ordered]@{source=$s;id=$b.id;isSource=($b.id -ceq $s);ally=($b.id -cne 'foe');distance=3.0;corpulence=0.5
        inRange=$true;los=$true;blind=$false;seeInvisibility=$false;conscious=$true;effects=$b.effects} } })
    [ordered]@{frame=[int](1000 + $T);gameSeconds=$T;inCombat=$false;paused=$false;peaceful=$true;tactician=@($units);banner=$banner;range=$range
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
# The transitions exactly as the compiled TacticianExpiries wrote them (another process: only the instance names differ).
function Expiries([int]$Shift = 0) {
    $rows = ConvertFrom-Json (ConvertTo-Json -InputObject $written.expiries -Depth 20)
    if ($Shift) { $rows[0].world = @(World $rows[0].gameSeconds 'one' $Shift); $rows[1].world = @(World $rows[1].gameSeconds 'none' $Shift) }
    $rows
}
# Every level of a hire, from the compiled record of the finished hire before its cast.
function Hire($Finished, [int]$Top) {
    foreach ($level in 1..$Top) {
        $row = Copy-Evidence $Finished
        $row.cavalier = $level; $row.character = $level; $row.shares = @()
        $row.picks = @(@($row.picks) | Where-Object { [int]$_.Split(':')[0] -le $level })
        $row
    }
}
$src = [ordered]@{producerRunId='cav02-foundation-horse-01';ownerId='rider';petId='horse';mainId='main';manual=[ordered]@{sha256=$script:KmcPartyFoundationSha}}
$saveRequest = [ordered]@{runId='cav03-party-save-01';scenario='cavalier-party-save';commit=('a' * 40);dllSha256=('b' * 64);cavalierCold=$src}
$party = [ordered]@{recordVersion=1;teamwork=@();hire0=@(Hire $written.castS5.before 5);hire1=@(Hire $written.castS20.before 20);withdrawnExact=$true;autoLevelRestored=$true;feat=$F;sources=@('s5','s20')
    rests=@([ordered]@{id='s5';poolBefore=1;poolAfter=2},[ordered]@{id='s20';poolBefore=1;poolAfter=5});layout=[ordered]@{originsTried=1;crowdedOrigins=0;bystanders=0;origin=@(0.0,0.0,0.0);distances=@(2.5)}
    hostile='foe';castS5=$written.castS5;castS20=$written.castS20;settle=[ordered]@{settle=[ordered]@{frames=20;realSeconds=0.5;gameSeconds=0.6;settled=$true}}
    probes=@($allies | ForEach-Object { Probe $_ });probeGuard=[ordered]@{save=@();attack=@()};atSave=(State 97.0 'both');committed=(State 97.5 'both');expiries=@(Expiries);expiryCalm=@($written.expiryCalm);final=(State $written.final.gameSeconds 'none');aiRestored=$true;peace=@(0,1,1,0)}
$manual = [ordered]@{fileName='Manual_2_KMC_CAV_PARTY.zks';internalName='KMC_CAV_PARTY';gameId=[guid]::NewGuid().ToString();gameName='KMC';area=('9' * 32);sha256=('c' * 64);length=4096}
$checkpoint = [ordered]@{before=@{};saveAllowed=$true;inCombat=$false;nativeNumber=2;inputSha256=$script:KmcPartyFoundationSha;requestedFrame=10;owner=@{};pet=@{};benefits=@()
    after=@{};manual=$manual;callbacks=1;loads=1;writes=1;completedFrame=12}
$fixture = [ordered]@{runId='cav03-party-save-01';candidate=('a' * 40);dll=('b' * 64);sourceRun='cav02-foundation-horse-01';sourceSha256=$script:KmcPartyFoundationSha
    rider='rider';horse='horse';control='main';party=$party;cleanup=[ordered]@{targetRemoved=$true;groupRemoved=$true;factionRemoved=$true;peerMemoryRemoved=$null;memoryRemoved=$true
        brainReleased=$true;sleeplessReleased=$true;aiRestored=$true;pairAiRestored=$null;pauseRestored=$true;errors=@()};foe=[ordered]@{id='foe';blueprint=('9' * 32);group='g';hostile=$true;distance=8.0};checkpoint=$checkpoint}
$saveCase = Copy-Evidence ([ordered]@{request=$saveRequest;cold=[ordered]@{combatFixture=$fixture;owner=[ordered]@{id='rider'}}})
$coldSrc = [ordered]@{producerRunId='cav03-party-save-01';ownerId='rider';petId='horse';mainId='main';chargeTargetId='foe';manual=[ordered]@{sha256=('c' * 64)}}
$coldRequest = [ordered]@{runId='cav03-party-cold-01';scenario='cavalier-party-cold';commit=('a' * 40);dllSha256=('b' * 64);cavalierCold=$coldSrc}
# Another process: every fact instance has another hash. The serialized clock lies inside the write; the first sample follows it.
$coldParty = [ordered]@{hostile='foe';savedGameSeconds=97.2;first=(State 97.3 'both' 5000);settled=(State 97.8 'both' 5000);later=(State 100.8 'both' 5000);probes=@($allies | ForEach-Object { Probe $_ });probeGuard=[ordered]@{save=@();attack=@()}
    expiries=@(Expiries 5000);expiryCalm=@($true,$true);final=(State 174.1 'none' 5000);peace=@(0,1,1,0)}
$coldCase = Copy-Evidence ([ordered]@{request=$coldRequest;cold=[ordered]@{party=$coldParty;owner=[ordered]@{id='rider'}};producer=$fixture})
# The turn-based cold run (cold-03 reads save-01). Natively (BuffCollection.Tick) a share ends only on its owner's or caster's turn
# whose start time has reached its end, so around each end the recipients lose it one by one on their own turns until the caster's
# turn takes the rest. The whole fourth round and the turns around both ends are recorded; nothing ends in the rounds between.
$initiative = @('s5','main','s20','foe','rider','horse','s5h','s20h')
$turnState = @{ s5 = @(); s20 = @() }
function TurnRow([int]$Round, [string]$Unit) {
    $at = [array]::IndexOf($initiative, $Unit); $t = 104.0 + 6.0 * ($Round - 1) + 0.7 * $at
    $state = Copy-Evidence (State $t 'both' 7000)
    foreach ($caster in 's5','s20') { if ($t -ge $ends[$caster]) { $turnState[$caster] = @($turnState[$caster]) + $(if ($Unit -ceq $caster) { $initiative } else { $Unit }) } }
    foreach ($row in @($state.tactician)) {
        $row.shares = @(@($row.shares) | Where-Object { $turnState[[string]$_.caster] -cnotcontains $row.id })
        if (@($row.picks).Count) { continue }
        if ($row.shares.Count -eq 0) { $row.feats = @(); $row.featFacts = @() } elseif ($row.shares.Count -eq 1) { $row.shares[0].carries = $true; $row.shares[0].carried = [int]$row.featFacts[0].Split('/')[1] }
    }
    $state.everyShare = @(@($state.tactician) | Where-Object { @($_.shares).Count } | ForEach-Object { [pscustomobject]@{id=$_.id;shares=$_.shares} })
    $state.inCombat = $true; $state.peaceful = $false
    [ordered]@{turn=[ordered]@{turnBased=$true;round=$Round;unit=$Unit;status='Preparing';token=($Round * 100 + $at + 1);acting=$false};real=(20.0 + $Round * 8 + $at);state=$state}
}
$turnRows = @((TurnRow 1 's5')) + @($initiative | ForEach-Object { TurnRow 4 $_ }) + @('s5','main' | ForEach-Object { TurnRow 5 $_ }) + @('horse','s5h','s20h' | ForEach-Object { TurnRow 12 $_ }) + @('s5','main','s20' | ForEach-Object { TurnRow 13 $_ })
$turnParty = [ordered]@{hostile='foe';savedGameSeconds=97.2;first=(State 97.3 'both' 7000);settled=(State 97.8 'both' 7000);later=(State 100.8 'both' 7000);probes=@($allies | ForEach-Object { Probe $_ });probeGuard=[ordered]@{save=@();attack=@()}
    rounds=$turnRows;mode=@($false,$true,$true,$true);final=(Copy-Evidence $turnRows[-1].state);peace=@(0,1,1,0)}
$turnRequest = Copy-Evidence $coldRequest; $turnRequest.runId = 'cav03-party-cold-03'
$turnCase = Copy-Evidence ([ordered]@{request=$turnRequest;cold=[ordered]@{party=$turnParty;owner=[ordered]@{id='rider'}};producer=$fixture})

# Writer/reader field agreement: every synthetic record carries exactly its writer's fields.
$s = $saveCase.cold.combatFixture.party; $st = $s.atSave
$memberTypes = { param($O) (@($O.PSObject.Properties | ForEach-Object { $_.Name + ':' + $(if ($null -eq $_.Value) { 'null' } else { $_.Value.GetType().Name }) }) -join ',') }
$samples = [ordered]@{ Unit=$st.tactician[2]; Share=$st.tactician[2].shares[0]; Every=$st.everyShare[0]; Banner=$st.banner[0]; Effect=$st.banner[0].effects[0]; Listeners=$st.banner[0].listeners
    Range=$st.range[0]; Area=$st.areas[0]; Census=$st.census[0]; State=$st; Save=$s.probes[0].saves.fear; Attack=$s.probes[0].attacks.charge; Side=$s.probes[0].before
    Expiry=$s.expiries[0]; Cast=$s.castS5; Rest=$s.rests[0]; Layout=$s.layout; Settle=$s.settle.settle; Foe=$saveCase.cold.combatFixture.foe; Party=$s; Round=$turnCase.cold.party.rounds[0]; Turn=$turnCase.cold.party.rounds[0].turn
    Cold=[pscustomobject]@{savedGameSeconds=1;peace=1;expiries=1;expiryCalm=1;rounds=1;mode=1;hostile=1;first=1;settled=1;later=1;probes=1;probeGuard=1;final=1}
    Checkpoint=$saveCase.cold.combatFixture.checkpoint; Manual=$saveCase.cold.combatFixture.checkpoint.manual; Cleanup=$saveCase.cold.combatFixture.cleanup
    Probe=$null; Guard=$s.probeGuard }
Check ([regex]::Matches($partyText, 'party\["ride"\]').Count -eq 1 -and $cold -match 'if \(lion\)\s*\{\s*var use = new JObject\(\);\s*party\["ride"\] = use;') 'only a Lion''s Call load writes a ride'
$probeSample = Probe 'x'; $probeSample['savesSkipped'] = 'guard'; $probeSample['attackSkipped'] = 'guard'; $samples['Probe'] = Copy-Evidence $probeSample
# The passing evidence is the compiled output: the same serialized casts, the same member order and JSON types in every unit record.
$json = { param($V) (ConvertTo-Json -InputObject $V -Depth 20 -Compress) -replace '(\d)\.0(?=[,}\]])', '$1' }
Check ((& $json $s.castS5) -ceq (& $json $written.castS5) -and (& $json $s.castS20) -ceq (& $json $written.castS20) -and (& $json $s.expiries) -ceq (& $json $written.expiries)) 'the passing casts and expiry transitions are the compiled TacticianCast and TacticianExpiries output, unchanged'
Check ((& $memberTypes $st.tactician[2]) -ceq (& $memberTypes $written.initial.tactician[2]) -and (& $memberTypes $s.hire1[16]) -ceq (& $memberTypes $written.castS20.before) -and
    (& $json @(World 97.0 'both')) -ceq (& $json $written.initial.tactician)) 'the passing unit records are the compiled TacticianWorld records, member for member'
Assert-KmcPartyExpiries $written.expiries $written.expiryCalm $written.initial $written.final ([pscustomobject]@{s5='s5';s20='s20'}) 'the compiled output'
Check (@($written.expiries).Count -eq 2 -and $written.castS5.before.pool -eq 2 -and $written.castS5.after.pool -eq 1 -and $written.castS20.before.pool -eq 5 -and $written.castS20.after.pool -eq 4) 'the expiry reader accepts the compiled output alone: 2 -> 1 and 5 -> 4 uses, then one transition per source'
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
# The Horse's shares of another state put back into this one, every absolute end, carrier and the census kept consistent.
function Return-Share($S, $From) {
    $back = Copy-Evidence (Row $From.tactician 'horse')
    foreach ($x in @($back.shares)) { $x.remaining = $ends[[string]$x.caster] - $S.gameSeconds }
    $S.tactician = @(@($S.tactician) | ForEach-Object { if ($_.id -ceq 'horse') { $back } else { $_ } })
    $S.everyShare = @(@($S.everyShare | Where-Object { $_.id -cne 'horse' }) + @([pscustomobject]@{id='horse';shares=$back.shares}))
}
# R3.3: the Horse loses S5's share on its own turn (125.5 s), holds it again on the next two turns (126.2 and 126.9 s) and loses it
# finally on S5's turn (128 s).
$returned = { param($e) $r = $e.cold.party.rounds; foreach ($i in 7,8) { Return-Share $r[$i].state $r[5].state } }
# One category skipped by the driver's guard on every unit, with the recorded reasons.
$blocker = 'rider:' + ('e' * 32) + ':SaveSuccessIfBonus'
$attackBlocker = 'rider:' + ('e' * 32) + ':DuelistParry'
function Skip-Probes($Party, [string]$Category, [string[]]$Reasons) {
    foreach ($r in @($Party.probes)) { $r.PSObject.Properties.Remove($Category); $r | Add-Member NoteProperty $(if ($Category -ceq 'saves') { 'savesSkipped' } else { 'attackSkipped' }) 'guard' }
    $Party.probeGuard.$(if ($Category -ceq 'saves') { 'save' } else { 'attack' }) = @($Reasons)
}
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
    @('two carriers of one feat', 'two carriers', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.atSave.tactician 'main'; $r.shares[1].carries = $true; $r.shares[1].carried = $r.shares[0].carried }),
    @('a non-carrying share naming a fact', 'non-carrying share', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.atSave.tactician 'main').shares[1].carried = 5 }),
    @('a permanent owner without its feat', 'permanent owner', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.atSave.tactician 's20'; $r.featFacts = @($r.featFacts | Select-Object -Skip 1) }),
    @('a share outside the observed units', 'share outside', $saveReader, $saveCase, { param($e) $s = $e.cold.combatFixture.party.atSave; $s.everyShare = @($s.everyShare) + @([pscustomobject]@{id='stranger';shares=@()}) }),
    @('one share missing on the untrained ally', 'both shares', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.atSave.tactician 'main'; $r.shares = @($r.shares[0]) }),
    @('a share left after every expiry', 'still holds', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.final.everyShare = @([pscustomobject]@{id='main';shares=@()}) }),
    @('game time running backwards', 'backwards', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.committed.gameSeconds = 96.0 }),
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
    @('a cold fact kept after every expiry', 'expected teamwork facts', $coldReader, $coldCase, { param($e) $r = Row $e.cold.party.final.tactician 'main'; $r.featFacts = @("$F/31/1") }),
    @('another producer', 'lineage', $crossReader, $coldCase, { param($e) $e.request.cavalierCold.producerRunId = 'cav03-party-save-02' }),
    @('a reloaded identity that differs', 'identities', $crossReader, $coldCase, { param($e) $e.producer.control = 'rider2' }),
    @('a share end moved by the load', 'end time', $crossReader, $coldCase, { param($e) (Row $e.cold.party.first.tactician 'rider').shares[1].remaining = 60.0 }),
    @('a serialized clock outside the producer''s write', 'not the producer''s write', $crossReader, $coldCase, { param($e) $e.cold.party.savedGameSeconds = 97.6 }),
    @('a first sample before the serialized clock', 'precedes the serialized', $coldReader, $coldCase, { param($e) $e.cold.party.savedGameSeconds = 97.4 }),
    @('durations restarted by the load', 'end time', $crossReader, $coldCase, { param($e) foreach ($r in @($e.cold.party.first.tactician)) { foreach ($x in @($r.shares)) { $x.remaining = $(if ($x.caster -ceq 's5') { 30.0 } else { 78.0 }) } } }),
    @('uses refilled by the load', 'level, choices or uses', $crossReader, $coldCase, { param($e) (Row $e.cold.party.first.tactician 's20').pool = 5 }),
    @('a final state that lost a permanent choice', 'differs after the load', $crossReader, $coldCase, { param($e) $r = Row $e.cold.party.final.tactician 's20'; $r.featFacts = @($r.featFacts | Select-Object -First 2) }),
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
    @('a share end moved in turn-based combat', 'moves a share''s end time', $coldReader, $turnCase, { param($e) (Row $e.cold.party.rounds[0].state.tactician 'main').shares[1].remaining = 60.0 }),
    @('a share gone in turn-based combat before its end', 'before its end', $coldReader, $turnCase, { param($e) $s = $e.cold.party.rounds[1].state; $n = Copy-Evidence (State 122.0 'one' 7000); $s.tactician = $n.tactician; $s.everyShare = $n.everyShare }),
    @('no round passed', 'never passed a round', $coldReader, $turnCase, { param($e) foreach ($r in @($e.cold.party.rounds)) { $r.turn.round = 1 } }),
    @('a turn-based final out of combat', 'last turn-based sample', $coldReader, $turnCase, { param($e) $e.cold.party.final.inCombat = $false }),
    @('a turn-based final long after the last turn', 'last turn-based sample', $coldReader, $turnCase, { param($e) $e.cold.party.final.gameSeconds = 190.0 }),
    @('a turn-based final with flipped AI flags', 'last turn-based sample', $coldReader, $turnCase, { param($e) $s = $e.cold.party.final; $s.flags = @(@($s.flags) | ForEach-Object { $_ -replace '/False/True/False$', '/True/True/False' }) }),
    @('turn real time running backwards', 'runs backwards', $coldReader, $turnCase, { param($e) $e.cold.party.rounds[2].real = 10.0 }),
    @('a stale effect in a turn', 'stale Banner effect', $coldReader, $turnCase, { param($e) (Row $e.cold.party.rounds[1].state.banner 'horse').effects[0].area = 'gone' }),
    # Expiry: the full roster at each transition.
    @('a pet missing from a transition', 'full roster', $saveReader, $saveCase, { param($e) $x = $e.cold.combatFixture.party.expiries[0]; $x.world = @($x.world | Where-Object { $_.id -cne 's20h' }) }),
    @('the long share gone at the first transition', 'before its end', $saveReader, $saveCase, { param($e) $x = $e.cold.combatFixture.party.expiries; $x[0].world = $x[1].world }),
    @('no handoff at the first transition', 'hand the carried fact', $saveReader, $saveCase, { param($e) $y = (Row $e.cold.combatFixture.party.expiries[0].world 'horse').shares[0]; $y.carries = $false; $y.carried = 0 }),
    @('a fact instance replaced at the handoff', 'expected teamwork facts', $saveReader, $saveCase, { param($e) $r = Row $e.cold.combatFixture.party.expiries[0].world 'rider'; $r.featFacts = @("$F/999/1"); $r.shares[0].carried = 999 }),
    @('a pet keeping the temporary fact', 'expected teamwork facts', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.expiries[1].world 's5h').featFacts = @("$F/999/1") }),
    @('a permanent choice removed by an expiry', 'expected teamwork facts', $coldReader, $coldCase, { param($e) $r = Row $e.cold.party.expiries[1].world 's20'; $r.featFacts = @($r.featFacts | Select-Object -First 2) }),
    @('an expired share still held', 'after its end', $saveReader, $saveCase, { param($e) $x = $e.cold.combatFixture.party.expiries[0]; $x.world = @(World $x.gameSeconds 'both') }),
    @('a skipped frame before a transition', 'frame just before', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.expiries[0].previousFrame -= 1 }),
    @('a previous sample at the end', 'not before the recorded end', $coldReader, $coldCase, { param($e) $e.cold.party.expiries[1].previousGameSeconds = 174.0 }),
    @('a transition seen late', 'one native tick', $coldReader, $coldCase, { param($e) $x = $e.cold.party.expiries[0]; $x.gameSeconds = 125.2; $x.previousGameSeconds = 125.15; foreach ($r in @($x.world)) { foreach ($y in @($r.shares)) { $y.remaining = 48.8 } } }),
    @('a third transition', 'not one per source', $saveReader, $saveCase, { param($e) $p = $e.cold.combatFixture.party; $p.expiries = @($p.expiries) + @($p.expiries[1]); $p.expiryCalm = @($true,$true,$true) }),
    @('a horse keeping its fact in the final state', 'expected teamwork facts', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.final.tactician 'horse').featFacts = @("$F/999/1") }),
    @('uses refunded at an expiry', 'level, choices or uses', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.expiries[1].world 's5').pool = 2 }),
    # Casts: executor, earned variant, feat, command, native action and one-use debit.
    @('a cast by another unit', 'is not the caster', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.castS20.commandExecutor = 's5' }),
    @('a command other than the variant', 'not the variant', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.castS5.commandSpell = '79c04afbdb3e34079666087082c4721d' }),
    @('a native action other than swift', 'not Swift', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.castS20.commandAction = 'Standard' }),
    @('a failed cast', 'not Success', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.castS5.result = 'Fail' }),
    @('a cast that spent nothing', 'not exactly one', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.castS20.after.pool = 5 }),
    @('a use refunded after the cast', 'between its cast and the save', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.atSave.tactician 's20').pool = 5 }),
    @('a level-5 caster with other uses', 'pool before the cast', $saveReader, $saveCase, { param($e) $x = $e.cold.combatFixture.party.castS5; $x.before.pool = 1; $x.after.pool = 0 }),
    @('swapped earned choices', 'earned choice', $saveReader, $saveCase, { param($e) $x = $e.cold.combatFixture.party.castS20; foreach ($r in @($x.before,$x.after)) { $r.picks = @("1:$G","9:$F","17:$H") } }),
    @('a missing third choice', 'earned choice', $saveReader, $saveCase, { param($e) $x = $e.cold.combatFixture.party.castS20; foreach ($r in @($x.before,$x.after)) { $r.picks = @("1:$F","9:$G") } }),
    @('a repeated earned choice on the level-20 hire', 'repeats an earned choice', $saveReader, $saveCase, { param($e) foreach ($r in @($e.cold.combatFixture.party.hire1 | Select-Object -Last 4)) { $r.picks = @("1:$F","9:$F","17:$H") } }),
    @('another level-1 choice on the level-20 hire', 'the shared feat first', $saveReader, $saveCase, { param($e) foreach ($r in @($e.cold.combatFixture.party.hire1)) { $r.picks = @("1:$G") + @($r.picks | Select-Object -Skip 1) } }),
    @('choices changed while settling after the load', 'level, choices or uses', $coldReader, $coldCase, { param($e) (Row $e.cold.party.settled.tactician 's20').picks = @("1:$F","9:$H","17:$G") }),
    @('a fact instance replaced while loaded', 'replaces a teamwork fact', $coldReader, $coldCase, { param($e) $r = Row $e.cold.party.settled.tactician 's20'; $r.featFacts = @("$F/999/1") + @($r.featFacts | Select-Object -Skip 1) }),
    @('a share on no eligible recipient', 'native recipient facts', $saveReader, $saveCase, { param($e) @($e.cold.combatFixture.party.atSave.range | Where-Object { $_.id -ceq 's5h' -and $_.source -ceq 's20' })[0].distance = 12.0 }),
    @('a census that disagrees with the units', 'census disagrees', $saveReader, $saveCase, { param($e) $s = $e.cold.combatFixture.party.atSave; $s.everyShare = @($s.everyShare | Where-Object { $_.id -cne 'horse' }) }),
    # Turns: actual turn-based combat, valid actors, the final transition and the three intervals.
    @('a turn of an unobserved unit', 'no distinct turn', $coldReader, $turnCase, { param($e) $e.cold.party.rounds[2].turn.unit = 'stranger' }),
    @('one turn recorded twice', 'no distinct turn', $coldReader, $turnCase, { param($e) $e.cold.party.rounds[2].turn.token = $e.cold.party.rounds[1].turn.token }),
    @('a share a round past its end', 'after its end', $coldReader, $turnCase, { param($e) $s = $e.cold.party.rounds[2].state; $n = Copy-Evidence (State 131.5 'both' 7000); $s.gameSeconds = 131.5; $s.tactician = $n.tactician; $s.everyShare = $n.everyShare }),
    @('no one-source interval', 'one-source interval', $coldReader, $turnCase, { param($e) $p = $e.cold.party; $p.rounds = @($p.rounds[0], $p.rounds[1], $p.rounds[16]) }),
    @('one unit with two turns in a round', 'two recorded turns', $coldReader, $turnCase, { param($e) $e.cold.party.rounds[3].turn.unit = 's5' }),
    @('the turn that ends S5''s share relabelled as the hostile''s', 'ends on the turn of', $coldReader, $turnCase, { param($e) (@($e.cold.party.rounds | Where-Object { $_.turn.round -eq 5 -and $_.turn.unit -ceq 's5' })[0]).turn.unit = 'foe' }),
    @('the turn that ends S20''s share relabelled as the hostile''s', 'ends on the turn of', $coldReader, $turnCase, { param($e) (@($e.cold.party.rounds | Where-Object { $_.turn.round -eq 13 -and $_.turn.unit -ceq 's20' })[0]).turn.unit = 'foe' }),
    @('a holder''s turn missing from the record', 'ends on the turn of', $coldReader, $turnCase, { param($e) $e.cold.party.rounds = @($e.cold.party.rounds | Where-Object { $_.turn.round -ne 4 -or $_.turn.unit -cne 'horse' }) }),
    @('a share ending on another unit''s turn', 'ends on the turn of rider', $coldReader, $turnCase, { param($e) $r = $e.cold.party.rounds; $r[5].turn.unit = 'horse'; $r[6].turn.unit = 'rider' }),
    @('a caster''s remaining shares ending on the next turn', 'ends on the turn of main', $coldReader, $turnCase, { param($e) $r = $e.cold.party.rounds; $n = Copy-Evidence $r[8].state; $r[9].state.tactician = $n.tactician; foreach ($u in @($n.tactician)) { foreach ($x in @($u.shares)) { $x.remaining = [double]$x.remaining - 1.1 } }; $r[9].state.everyShare = $n.everyShare }),
    # Every recipient: one fact and one carrier while a share lasts.
    @('an owner and Horses with shares but no feat and no carrier', 'one shared fact and one carrier', $saveReader, $saveCase, { param($e) $p = $e.cold.combatFixture.party
        foreach ($w in @($p.atSave.tactician, $p.committed.tactician, $p.expiries[0].world)) { foreach ($u in @($w | Where-Object { $_.id -cin @('rider','horse','s5h','s20h') })) { $u.feats = @(); $u.featFacts = @(); foreach ($x in @($u.shares)) { $x.carries = $false; $x.carried = 0 } } } }),
    @('the same after the load', 'one shared fact and one carrier', $coldReader, $coldCase, { param($e) $p = $e.cold.party
        foreach ($w in @($p.first.tactician, $p.settled.tactician, $p.later.tactician, $p.expiries[0].world)) { foreach ($u in @($w | Where-Object { $_.id -cin @('rider','horse','s5h','s20h') })) { $u.feats = @(); $u.featFacts = @(); foreach ($x in @($u.shares)) { $x.carries = $false; $x.carried = 0 } } } }),
    # Calm, unpaused and held out of combat where the design says so.
    @('a committed state in combat', 'committed is in combat', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.committed.inCombat = $true }),
    @('a save-run final state in combat', 'save-run final is in combat', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.final.inCombat = $true }),
    @('a paused committed state', 'committed is paused', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.committed.paused = $true }),
    @('a paused real-time final state', 'cold final is paused', $coldReader, $coldCase, { param($e) $e.cold.party.final.paused = $true }),
    @('a loaded state without the combat-memory guard', 'not held out of combat', $coldReader, $coldCase, { param($e) $e.cold.party.first.peaceful = $false }),
    @('a guard still held in a turn', 'out of combat', $coldReader, $turnCase, { param($e) $e.cold.party.rounds[1].state.peaceful = $true }),
    @('a guard never released', 'held and released exactly once', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.peace = @(0,1) }),
    @('a guard held twice', 'held and released exactly once', $coldReader, $turnCase, { param($e) $e.cold.party.peace = @(0,1,1,0,0,1,1,0) }),
    # No cast after the save: a share that has gone never returns, whatever the turn-based delay would still allow.
    @('an expired share back on the Horse for two turns', 'returned without a cast', $coldReader, $turnCase, $returned),
    @('a share back on the last turn before its caster''s', 'returned without a cast', $coldReader, $turnCase, { param($e) Return-Share $e.cold.party.rounds[8].state $e.cold.party.rounds[5].state }),
    @('a share back in the turn-based final state', 'final state holds the share horse|s20', $coldReader, $turnCase, { param($e) $p = $e.cold.party; Return-Share $p.final $p.rounds[11].state }),
    @('a share back at the second real-time transition', 'after its end', $coldReader, $coldCase, { param($e) $x = $e.cold.party.expiries[1]; $n = [pscustomobject]@{gameSeconds=$x.gameSeconds;tactician=$x.world;everyShare=@()}; Return-Share $n $e.cold.party.later; $x.world = $n.tactician }),
    # A guard skip is evidence of nothing: it needs its recorded reason, for the whole party, and never stands for a measured value.
    @('a guard skip without a recorded reason in the save run', 'recorded guard reasons', $saveReader, $saveCase, { param($e) Skip-Probes $e.cold.combatFixture.party 'saves' @() }),
    @('a guard skip without a recorded reason in the cold run', 'recorded guard reasons', $coldReader, $coldCase, { param($e) Skip-Probes $e.cold.party 'attacks' @() }),
    @('two matching skips without a recorded reason', 'recorded guard reasons', $crossReader, $coldCase, { param($e) Skip-Probes $e.cold.party 'saves' @(); Skip-Probes $e.producer.party 'saves' @() }),
    @('a run without its guard record', 'probeGuard', $coldReader, $coldCase, { param($e) $e.cold.party.PSObject.Properties.Remove('probeGuard') }),
    @('a guard record that is no list', 'does not record the handlers', $saveReader, $saveCase, { param($e) $e.cold.combatFixture.party.probeGuard.attack = 'none' }),
    @('a reason without its component', 'without a usable reason', $saveReader, $saveCase, { param($e) Skip-Probes $e.cold.combatFixture.party 'saves' @('rider:' + $G) }),
    @('a reason naming an unobserved unit', 'without a usable reason', $coldReader, $coldCase, { param($e) Skip-Probes $e.cold.party 'saves' @('stranger:' + $G + ':SaveSuccessIfBonus') }),
    @('a reason recorded for the other category', 'recorded guard reasons', $coldReader, $coldCase, { param($e) Skip-Probes $e.cold.party 'saves' @($blocker); $g = $e.cold.party.probeGuard; $g.attack = $g.save; $g.save = @() }),
    @('a save skip explained by an attack handler', 'cannot guard its saves probes', $saveReader, $saveCase, { param($e) Skip-Probes $e.cold.combatFixture.party 'saves' @('rider:' + $G + ':DuelistParry') }),
    @('a save skip explained by mirror images', 'cannot guard its saves probes', $coldReader, $coldCase, { param($e) Skip-Probes $e.cold.party 'saves' @('rider:UnitPartMirrorImage') }),
    @('an attack skip explained by a save handler', 'cannot guard its attacks probes', $coldReader, $coldCase, { param($e) Skip-Probes $e.cold.party 'attacks' @('rider:' + $G + ':SaveSuccessIfBonus') }),
    @('values measured past a recorded handler', 'recorded guard reasons', $coldReader, $coldCase, { param($e) $e.cold.party.probeGuard.save = @($blocker) }),
    @('a guard skip of one unit only', 'recorded guard reasons', $saveReader, $saveCase, { param($e) $p = $e.cold.combatFixture.party; $keep = (Row $p.probes 's5h').saves; Skip-Probes $p 'saves' @($blocker); $r = Row $p.probes 's5h'; $r.PSObject.Properties.Remove('savesSkipped'); $r | Add-Member NoteProperty saves $keep }),
    @('a probe both measured and skipped', 'recorded guard reasons', $saveReader, $saveCase, { param($e) (Row $e.cold.combatFixture.party.probes 'main') | Add-Member NoteProperty attackSkipped 'no weapon' }),
    @('saves measured before the save and skipped after the load', 'one side of the load only', $crossReader, $coldCase, { param($e) Skip-Probes $e.cold.party 'saves' @($blocker) }),
    @('attacks skipped before the save and measured after the load', 'one side of the load only', $crossReader, $coldCase, { param($e) Skip-Probes $e.producer.party 'attacks' @($attackBlocker) }),
    @('a save value changed beside a matching attack skip', 'probe values of main differ after the load (saves, fear)', $crossReader, $coldCase, { param($e) Skip-Probes $e.cold.party 'attacks' @($attackBlocker); Skip-Probes $e.producer.party 'attacks' @($attackBlocker); (Row $e.cold.party.probes 'main').saves.fear.value = 7 })
)
foreach ($c in $cases) { Refuse $c[0] $c[1] $c[2] $c[3] $c[4] }

# The probe report: the reload passes with matching skips, but each category says whether its values were measured on both sides.
function Get-ProbeReport($Reader, $E) { @(& $Reader (Copy-Evidence $E) 6>&1 | ForEach-Object { [string]$_ }) }
$bannerSource = [IO.File]::ReadAllText((Join-Path $PSScriptRoot '..\src\KingmakerMountedCombat\Diagnostics\RuntimeAutomationHost.CavalierBanner.cs'))
$guardNames = { param($List) (@([regex]::Matches([regex]::Match($bannerSource, $List + ' = \{([^}]*)\}').Groups[1].Value, '"(\w+)"') | ForEach-Object { $_.Groups[1].Value }) -join ',') }
Check ((& $guardNames 'BannerSaveBlockers') -ceq ($script:KmcPartySaveGuards -join ',') -and ((& $guardNames 'BannerAttackBlockers') + ',UnitPartMirrorImage') -ceq ($script:KmcPartyAttackGuards -join ',')) 'the reader knows exactly the driver''s one-category guard handlers'
$credited = { param($Category) "PARTY PROBES across the load ${Category}: CREDITED if this run ends in PASS, measured before the save and after the load with equal values" }
$uncredited = { param($Category, $Why) "PARTY PROBES across the load ${Category}: NOT CREDITED, skipped before the save ($Why) and after the load ($Why)" }
$single = { param($What, $Category, $Why) if ($Why) { "PARTY PROBES $What ${Category}: SKIPPED, nothing measured or credited ($Why)" } else { "PARTY PROBES $What ${Category}: measured in this run (no persisted value credited by one run)" } }
foreach ($case in @($coldCase, $turnCase)) {
    $got = Get-ProbeReport $crossReader $case
    Check (($got -join '/') -ceq ((& $credited 'saves') + '/' + (& $credited 'attacks'))) "both categories measured on both sides are credited ($($case.request.runId))"
}
Check (((Get-ProbeReport $saveReader $saveCase) -join '/') -ceq ((& $single 'save-run' 'saves') + '/' + (& $single 'save-run' 'attacks')) -and
    ((Get-ProbeReport $coldReader $coldCase) -join '/') -ceq ((& $single 'cold' 'saves') + '/' + (& $single 'cold' 'attacks'))) 'one run alone reports its measurements and credits no persisted value'
$skippedCases = @()
foreach ($skipped in @(@('saves','attacks',$blocker), @('attacks','saves',('horse:UnitPartMirrorImage')))) {
    foreach ($base in @($coldCase, $turnCase)) {
        $e = Copy-Evidence $base
        Skip-Probes $e.cold.party $skipped[0] @($skipped[2]); Skip-Probes $e.producer.party $skipped[0] @($skipped[2]); $skippedCases += $e
        $why = 'guard: ' + $skipped[2]
        $got = Get-ProbeReport $crossReader $e; $alone = Get-ProbeReport $coldReader $e
        Check ($got.Count -eq 2 -and $got -ccontains (& $uncredited $skipped[0] $why) -and $got -ccontains (& $credited $skipped[1]) -and $alone.Count -eq 2 -and
            $alone -ccontains (& $single 'cold' $skipped[0] $why) -and $alone -ccontains (& $single 'cold' $skipped[1])) "matching $($skipped[0]) skips pass uncredited, with the category and its reason, beside credited $($skipped[1]) ($($e.request.runId))"
    }
}
$skippedSave = Copy-Evidence $saveCase; Skip-Probes $skippedSave.cold.combatFixture.party 'saves' @($blocker)
Check (@(Get-ProbeReport $saveReader $skippedSave) -ccontains (& $single 'save-run' 'saves' ('guard: ' + $blocker))) 'a save run with skipped saves passes and reports the skip with its reason'
$unarmed = Copy-Evidence $coldCase
foreach ($r in @((Row $unarmed.cold.party.probes 'horse'), (Row $unarmed.producer.party.probes 'horse'))) { $r.PSObject.Properties.Remove('attacks'); $r | Add-Member NoteProperty attackSkipped 'no weapon' }
Check (@(Get-ProbeReport $crossReader $unarmed) -ccontains (& $uncredited 'attacks' 'no weapon on horse') -and @(Get-ProbeReport $crossReader $unarmed) -ccontains (& $credited 'saves')) 'a unit without a weapon on both sides leaves the attacks uncredited'

# A slow consumer after a fast producer: the first sample long after the committed write still passes, every absolute end unchanged.
$slow = Copy-Evidence $coldCase
foreach ($at in @(@('first',99.0),@('settled',99.5),@('later',102.5))) { $slow.cold.party.($at[0]) = Copy-Evidence (State $at[1] 'both' 5000) }
& $coldReader (Copy-Evidence $slow); & $crossReader (Copy-Evidence $slow)
Check ($slow.cold.party.first.gameSeconds -gt $slow.producer.party.committed.gameSeconds) 'a slow consumer of a fast producer passes: the load time is anchored to the serialized clock'

# --- The counterexamples of Pro's second review, each in the form the passing fixture of bbf0303d carried: accepted by that commit's
# reader (scripts/cavalier/fixtures/CavalierParty-bbf0303d.ps1.txt, git blob 3066cb2e of scripts/runtime/CavalierParty.ps1) and
# refused by this one.
$oldText = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'cavalier\fixtures\CavalierParty-bbf0303d.ps1.txt')).Replace("`r`n", "`n")
$oldHash = -join ([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($oldText)) | ForEach-Object { $_.ToString('x2') })
Check ($oldHash -ceq '7b4dfe93785cdf278386365773b5da2d825d978f3d0336eb096ba4a68021ca5b') 'the bbf0303d party reader fixture is that commit''s reader (line endings normalized)'
function Invoke-OldReader([string]$Call, $Evidence) {
    $ps = [PowerShell]::Create()
    try {
        $null = $ps.AddScript("param(`$json) Set-StrictMode -Version Latest; `$ErrorActionPreference = 'Stop'; . '" + (Join-Path $PSScriptRoot 'runtime\CavalierStrikeAttempts.ps1') + "'`n" + $oldText +
            "`n`$e = ConvertFrom-Json `$json; try { `$null = $Call; 'PASS' } catch { `$_.Exception.Message }").AddArgument((ConvertTo-Json -InputObject $Evidence -Depth 40))
        return [string](@($ps.Invoke()) -join '')
    } finally { $ps.Dispose() }
}
$oldSave = 'Assert-KmcCavalierPartySaveEvidence $e.request $e.cold'; $oldCold = 'Assert-KmcCavalierPartyColdEvidence $e.request $e.cold'; $oldCross = 'Assert-KmcCavalierPartyCold $e.request $e.cold $e.producer'
$accepted = @((Invoke-OldReader $oldSave $saveCase),(Invoke-OldReader $oldCold $coldCase),(Invoke-OldReader $oldCross $coldCase),(Invoke-OldReader $oldCold $turnCase)) -join ' / '
Check ($accepted -ceq 'PASS / PASS / PASS / PASS') "the bbf0303d reader also accepts the corrected evidence ($accepted)"
function Old-Unit([string]$Id, [int]$Level) { $r = Copy-Evidence $written.final.tactician[2]; $r.id = $Id; $r.cavalier = $Level; $r.character = [Math]::Max($Level, 1); $r.pool = 1; $r.poolMax = 2; $r }
foreach ($case in @(
    @('expiry records showing only the main character, empty while the long share has 48.4 s left', 'full roster', $oldSave, $saveReader, $saveCase, {
        param($e) $x = $e.cold.combatFixture.party.expiries; $x[0].gameSeconds = 125.6; $x[0].previousGameSeconds = 100.5; $x[1].gameSeconds = 174.0; $x[1].previousGameSeconds = 170.4; foreach ($r in $x) { $r.world = @(Old-Unit 'main' 0) } }),
    @('the same expiry records in a cold run', 'full roster', $oldCold, $coldReader, $coldCase, {
        param($e) $x = $e.cold.party.expiries; $x[0].gameSeconds = 128.8; $x[0].previousGameSeconds = 103.7; foreach ($r in $x) { $r.world = @(Old-Unit 'main' 0) } }),
    @('two casts that both record level 5 with 1 of 2 uses before and after', 'casts', $oldSave, $saveReader, $saveCase, {
        param($e) foreach ($x in @($e.cold.combatFixture.party.castS5, $e.cold.combatFixture.party.castS20)) { $x.before = Old-Unit $x.commandExecutor 5; $x.after = Old-Unit $x.commandExecutor 5 } }),
    @('a level-20 hire with a single earned choice', 'earned choice', $oldSave, $saveReader, $saveCase, { param($e) foreach ($r in @($e.cold.combatFixture.party.hire1)) { $r.picks = @("1:$F") } }),
    @('turns recorded out of combat', 'out of combat', $oldCold, $coldReader, $turnCase, { param($e) foreach ($r in @($e.cold.party.rounds)) { $r.state.inCombat = $false } }),
    @('a share gone between the last turn and the final sample, before its end', 'before its end', $oldCold, $coldReader, $turnCase, { param($e) $p = $e.cold.party; $p.rounds = @($p.rounds | Select-Object -First 12); $p.final.gameSeconds = 173.8 }),
    @('a share returned on the Horse for two turns without a cast', 'returned without a cast', $oldCold, $coldReader, $turnCase, $returned),
    @('matching guard skips without a reason, taken as equal values', 'recorded guard reasons', $oldCross, $crossReader, $coldCase, { param($e) foreach ($x in 'saves','attacks') { Skip-Probes $e.cold.party $x @(); Skip-Probes $e.producer.party $x @() } }))) {
    $broken = Copy-Evidence $case[4]
    & $case[5] $broken
    $before = Invoke-OldReader $case[2] $broken
    Check ($before -ceq 'PASS') "the bbf0303d reader accepted $($case[0]) ($before)"
    Refuse $case[0] $case[1] $case[3] $case[4] $case[5]
    $cases += ,@($case[0], $case[1], $case[3], $case[4], $case[5])
}
Check ((Invoke-OldReader $oldCross $slow).Contains('The load is later than the committed write.')) 'the bbf0303d reader refused a slow consumer of a fast producer'

# --- The launcher's final postprocessor and the standalone reader, executed: the exact dispatch statements of Test-RuntimeResult.ps1
# and Test-RuntimeGameResult.ps1 accept the passing evidence and refuse every mutation above with the same finding.
$dispatchers = @{}
foreach ($rel in @('Test-RuntimeGameResult.ps1','Test-RuntimeResult.ps1')) {
    $parseErrors = $null
    $ast = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot "runtime/$rel"), [ref]$null, [ref]$parseErrors)
    foreach ($kind in @('save','cold')) {
        $found = @($ast.FindAll({ param($node) $node -is [Management.Automation.Language.IfStatementAst] -and $node.Clauses[0].Item1.Extent.Text -ceq ("`$request.scenario -ceq 'cavalier-party-$kind'") -and
            $node.Clauses[0].Item2.Extent.Text.Contains('Assert-KmcCavalierParty') }, $true))
        Check (@($parseErrors).Count -eq 0 -and $found.Count -eq 1) "$rel holds one party $kind dispatch"
        $dispatchers["$rel/$kind"] = [scriptblock]::Create('param($request,$co,$coldGame,$producerGame,$partyReload) ' + $found[0].Extent.Text)
    }
    if ($rel -ceq 'Test-RuntimeResult.ps1') {
        $cross = @($ast.FindAll({ param($node) $node -is [Management.Automation.Language.IfStatementAst] -and $node.Clauses[0].Item1.Extent.Text -ceq '$partyReload' -and $node.Clauses[0].Item2.Extent.Text.Contains('Assert-KmcCavalierPartyCold ') }, $true))
        Check ($cross.Count -eq 1) 'the final reader holds one party producer comparison'
        $dispatchers['cross'] = [scriptblock]::Create('param($request,$co,$coldGame,$producerGame,$partyReload) if ($partyReload) ' + $cross[0].Clauses[0].Item2.Extent.Text)
    }
}
function Invoke-Dispatch([string]$Name, $E) {
    $producer = if ($null -ne $E.PSObject.Properties['producer']) { [pscustomobject]@{ cavalierIsolatedCold = [pscustomobject]@{ combatFixture = $E.producer } } } else { $null }
    try { $null = & $dispatchers[$Name] $E.request $E.cold ([pscustomobject]@{ cavalierIsolatedCold = $E.cold }) $producer $true; 'PASS' } catch { $_.Exception.Message }
}
function Get-Routes($Reader) { if ([object]::ReferenceEquals($Reader, $saveReader)) { 'Test-RuntimeGameResult.ps1/save','Test-RuntimeResult.ps1/save' } elseif ([object]::ReferenceEquals($Reader, $coldReader)) { 'Test-RuntimeGameResult.ps1/cold','Test-RuntimeResult.ps1/cold' } else { 'cross' } }
foreach ($valid in @(@($saveReader,$saveCase),@($coldReader,$coldCase),@($coldReader,$turnCase),@($crossReader,$coldCase),@($crossReader,$turnCase),@($coldReader,$slow),@($crossReader,$slow))) {
    foreach ($route in @(Get-Routes $valid[0])) { $got = Invoke-Dispatch $route (Copy-Evidence $valid[1]); if ($got -cne 'PASS') { throw "FAIL $route refuses valid evidence: $got" } }
}
foreach ($e in $skippedCases) {
    $lines = @(Invoke-Dispatch 'cross' (Copy-Evidence $e) 6>&1 | ForEach-Object { [string]$_ }); $first = @(Invoke-Dispatch 'Test-RuntimeResult.ps1/cold' (Copy-Evidence $e) 6>&1 | ForEach-Object { [string]$_ })
    if ($lines[-1] -cne 'PASS' -or $first[-1] -cne 'PASS' -or @($lines | Where-Object { $_.Contains('NOT CREDITED, skipped') }).Count -ne 1 -or @($first | Where-Object { $_.Contains('SKIPPED, nothing measured') }).Count -ne 1) { throw "FAIL the launcher's final reader does not show the skip: $($lines -join ' / ')" }
}
Check ($skippedCases.Count -eq 4) "the launcher's final reader passes matching skips and prints each as NOT CREDITED with its reason"
$refused = 0
foreach ($c in $cases) {
    $broken = Copy-Evidence $c[3]
    & $c[4] $broken
    foreach ($route in @(Get-Routes $c[2])) { $got = Invoke-Dispatch $route $broken; if (!$got.Contains($c[1])) { throw "FAIL $route does not refuse $($c[0]): $got" }; $refused++ }
}
Check ($refused -gt $cases.Count) "the standalone and launcher dispatches accept every passing record and refuse each of the $($cases.Count) mutations with its own finding ($refused refusals)"

# --- F6: the producer's exact identity for every party cold run, through the launcher's own two admission blocks (before staging, then
# again under the lock), executed from its source on a sandbox lab: package ZIP, MVID, commit, DLL, Manual, transaction and settlement.
# The foundation Manual's bytes cannot exist here, so one marker file answers with its pinned hash; every other hash is real.
$lab = Join-Path ([IO.Path]::GetTempPath()) ('kmc-party-lab-' + [guid]::NewGuid().ToString('N'))
$realSha = ${function:Get-KmcSha256}
function Get-KmcSha256([string]$Path) { if ([IO.File]::Exists($Path) -and (Get-Item -LiteralPath $Path).Length -eq 10 -and [IO.File]::ReadAllText($Path) -ceq 'FOUNDATION') { $script:KmcPartyFoundationSha } else { & $realSha -Path $Path } }
function Get-KmcWorkflowBudgetId([string]$Value) { 'sandbox' }
function Read-KmcWorkflowBudget($Root, $Id) { [pscustomobject]@{ Record = (Read-KmcJson (Join-Path $lab 'budget.json')) } }
$launcherErrors = $null
$launcherAst = [Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1'), [ref]$null, [ref]$launcherErrors)
function Get-ColdBlock([string]$Assignment) {
    $found = @($launcherAst.FindAll({ param($node) $node -is [Management.Automation.Language.IfStatementAst] -and @($node.Clauses[0].Item2.Statements | Where-Object { $_.Extent.Text.StartsWith($Assignment, [StringComparison]::Ordinal) }).Count -eq 1 }, $true))
    if ($found.Count -ne 1) { throw "The launcher's '$Assignment' block is not found once." }
    $lines = foreach ($statement in $found[0].Clauses[0].Item2.Statements) { if ($statement.Extent.Text.Contains("'runtime staging root'")) { break }; $statement.Extent.Text }
    [scriptblock]::Create('param($labRoot,$Scenario,$RunId,$PersistenceSourceRunId,$ExpectedPersistenceSourceSha256,$PackagePath,$f1Budget,$manifest,$cavalierColdSource,$repoRoot) ' + (@($lines) -join "`n") + "`n" + $Assignment.TrimEnd('='))
}
$admit = Get-ColdBlock '$cavalierColdSource='; $recheck = Get-ColdBlock '$currentColdSource='
Check ($launcherErrors.Count -eq 0 -and $admit.ToString().Contains('Assert-KmcStrikeProducerPackage') -and $recheck.ToString().Contains('Assert-KmcStrikeProducerPackage') -and $recheck.ToString().Contains('The cold producer changed before locked staging.')) 'the launcher checks the producer package in both admission blocks'
function Write-Lab([string]$Path, $Value) { $full = Join-Path $lab $Path; [void][IO.Directory]::CreateDirectory((Split-Path -Parent $full)); [IO.File]::WriteAllText($full, $(if ($Value -is [string]) { $Value } else { ConvertTo-Json -InputObject $Value -Depth 40 })) }
# A complete settled producer (save-01 or -02) and this consumer's package; Mutate edits the records before they are written.
function New-Lab([string]$Run, [scriptblock]$Mutate = $null) {
    if (Test-Path -LiteralPath $lab) { Remove-Item -LiteralPath $lab -Recurse -Force }
    $case = Copy-Evidence $saveCase
    $token = 'c' * 64; $mvid = '292c1e9e-3a36-4204-8808-2de48794d299'
    Write-Lab "runtime-staging/persistence-$Run/Saved Games/Manual_1_KMC_CAV.zks" 'FOUNDATION'
    Write-Lab "runtime-staging/persistence-$Run/Saved Games/Manual_2_KMC_CAV_PARTY.zks" "party manual $Run"
    Write-Lab "runtime-staging/$Run/package.zip" 'package bytes'; Write-Lab 'package.zip' 'package bytes'
    $root = Join-Path $lab "runtime-staging\persistence-$Run"; $saved = Join-Path $root 'Saved Games\Manual_2_KMC_CAV_PARTY.zks'
    $cp = $case.cold.combatFixture.checkpoint.manual; $cp.sha256 = Get-KmcSha256 $saved; $cp.length = (Get-Item -LiteralPath $saved).Length
    $case.request.runId = $Run; $case.cold.combatFixture.runId = $Run
    $case.request.cavalierCold.manual = [pscustomobject]@{ fileName='Manual_1_KMC_CAV.zks'; sha256=$script:KmcPartyFoundationSha; length=10 }
    $ident = @{ runId=$Run; scenario='cavalier-party-save'; transactionToken=$token; commit=('a' * 40); dllSha256=('b' * 64); dllMvid=$mvid }
    $m = @{
        manifest = @{ packageSha256=(Get-KmcSha256 (Join-Path $lab 'package.zip')); commit=('a' * 40); dllSha256=('b' * 64); dllMvid=$mvid }
        request = $ident + @{ evidenceRoot=(Join-Path $lab "runtime-evidence\$Run"); cavalierCold=$case.request.cavalierCold }
        game = $ident + @{ status='PASS'; saveRequestCount=1; loadRequestCount=1; cavalierIsolatedCold=$case.cold }
        final = $ident + @{ status='PASS'; errors=@(); modsRestored=$true; saveProtectionPassed=$true }
        mods = @{ runId=$Run; token=$token; phase='restored'; frozenPackage=(Join-Path $lab "runtime-staging/$Run/package.zip"); packageSha256=(Get-KmcSha256 (Join-Path $lab 'package.zip')) }
        combined = @{ runId=$Run; token=$token; phase='restored'; modsRestored=$true; saveProtectionPassed=$true; restoredModsDigest=('4' * 64); modsDigestBefore=('4' * 64)
            restoredSaveInventoryDigest=('3' * 64); saveInventoryDigestBefore=('3' * 64); restorationErrors=@() }
        settled = @{ runId=$Run; profileRestoredAndVerified=$true }
        inventory = @{ runId=$Run; root=$root; unexpectedLeaves=@(); savedGames=@(@{name='Manual_1_KMC_CAV.zks';directory=$false;length=10;sha256=$script:KmcPartyFoundationSha},@{name='Manual_2_KMC_CAV_PARTY.zks';directory=$false;length=$cp.length;sha256=$cp.sha256}) }
        budget = @{ entries=@(@{ kind='native'; selection="cavalier-party-save/-/launch/$Run"; status='completed' }) }
        pin = $cp.sha256
    }
    if ($Mutate) { & $Mutate $m }
    Write-Lab 'package.zip.manifest.json' $m.manifest; Write-Lab 'budget.json' $m.budget
    Write-Lab "runtime-evidence/$Run/runtime-request.json" $m.request; Write-Lab "runtime-evidence/$Run/runtime-game-result.json" $m.game
    $m.final.gameResultSha256 = Get-KmcSha256 (Join-Path $lab "runtime-evidence/$Run/runtime-game-result.json")
    Write-Lab "runtime-evidence/$Run/runtime-result.json" $m.final; Write-Lab "runtime-evidence/$Run/cavalier-profile-settled.json" $m.settled; Write-Lab "runtime-evidence/$Run/isolated-campaign-root.json" $m.inventory
    Write-Lab "runtime-state/transactions/$Run.json" $m.mods; Write-Lab "runtime-state/run-transactions/$Run.json" $m.combined
    $m.pin
}
function Invoke-Admission($Block, [string]$Consumer, [string]$Producer, [string]$Pin, $First = $null) {
    $package = Join-Path $lab 'package.zip'
    & $Block $lab 'cavalier-party-cold' $Consumer $Producer $Pin $package ([pscustomobject]@{ Record = (Read-KmcJson (Join-Path $lab 'budget.json')) }) (Read-KmcJson ($package + '.manifest.json')) $First 'unused'
}
function Admission-Error([scriptblock]$Call) { try { $null = & $Call; '' } catch { $_.Exception.Message } }
try {
    foreach ($pair in @(@('cav03-party-cold-01','cav03-party-save-01'),@('cav03-party-cold-02','cav03-party-save-02'),@('cav03-party-cold-03','cav03-party-save-01'),@('cav03-party-cold-04','cav03-party-save-02'))) {
        $pin = New-Lab $pair[1]
        $first = Invoke-Admission $admit $pair[0] $pair[1] $pin
        $second = Invoke-Admission $recheck $pair[0] $pair[1] $pin $first
        Check ($first.request.chargeTargetId -ceq 'foe' -and $first.request.manual.sha256 -ceq $pin -and $second.path -ceq $first.path) "$($pair[0]) admits its settled producer $($pair[1]) before staging and again under the lock"
    }
    $run = 'cav03-party-save-01'; $consumer = 'cav03-party-cold-01'
    $mismatches = @(
        @('another package ZIP manifest', { param($m) $m.manifest.packageSha256 = 'd' * 64 }), @('another package MVID', { param($m) $m.manifest.dllMvid = '392c1e9e-3a36-4204-8808-2de48794d299' }),
        @('another source commit', { param($m) $m.manifest.commit = 'e' * 40 }), @('another DLL', { param($m) $m.manifest.dllSha256 = 'e' * 64 }),
        @('a producer request with another MVID', { param($m) $m.request.dllMvid = '392c1e9e-3a36-4204-8808-2de48794d299' }), @('a producer game result with another transaction', { param($m) $m.game.transactionToken = 'd' * 64 }),
        @('a producer final result with another transaction', { param($m) $m.final.transactionToken = 'd' * 64 }), @('a Mods transaction of another token', { param($m) $m.mods.token = 'd' * 64 }),
        @('a Mods transaction of another package', { param($m) $m.mods.packageSha256 = 'd' * 64 }), @('an unsettled Mods transaction', { param($m) $m.mods.phase = 'active' }), @('an unsettled run transaction', { param($m) $m.combined.phase = 'prepared' }),
        @('a restoration error', { param($m) $m.combined.restorationErrors = @('left over') }), @('a different restored save inventory', { param($m) $m.combined.restoredSaveInventoryDigest = '5' * 64 }), @('an unverified profile settlement', { param($m) $m.settled.profileRestoredAndVerified = $false }),
        @('a settlement of another run', { param($m) $m.settled.runId = 'cav03-party-save-02' }), @('a failed producer', { param($m) $m.final.status = 'FAIL' }), @('a producer launch that did not complete', { param($m) $m.budget.entries[0].status = 'failed' }),
        @('two launches of the producer', { param($m) $m.budget.entries = @($m.budget.entries) + @($m.budget.entries) }), @('another recorded Manual', { param($m) $m.inventory.savedGames[1].sha256 = 'd' * 64 }))
    foreach ($case in $mismatches) {
        $pin = New-Lab $run $case[1]
        $message = Admission-Error { Invoke-Admission $admit $consumer $run $pin }
        Check ($message -cne '') "before staging, the launcher refuses $($case[0]) ($message)"
        # The same change made after a valid first read is refused under the lock.
        $pin = New-Lab $run; $first = Invoke-Admission $admit $consumer $run $pin
        $null = New-Lab $run $case[1]
        $message = Admission-Error { Invoke-Admission $recheck $consumer $run $pin $first }
        Check ($message -cne '') "under the lock, the launcher refuses $($case[0]) that appeared after the first read"
    }
    foreach ($bytes in @(@('the frozen producer ZIP', "runtime-staging/$run/package.zip"), @('the consumer package ZIP', 'package.zip'), @('the party Manual', "runtime-staging/persistence-$run/Saved Games/Manual_2_KMC_CAV_PARTY.zks"), @('the foundation Manual', "runtime-staging/persistence-$run/Saved Games/Manual_1_KMC_CAV.zks"))) {
        $pin = New-Lab $run; $first = Invoke-Admission $admit $consumer $run $pin
        Write-Lab $bytes[1] 'other bytes'
        Check ((Admission-Error { Invoke-Admission $admit $consumer $run $pin }) -cne '' -and (Admission-Error { Invoke-Admission $recheck $consumer $run $pin $first }) -cne '') "both reads refuse changed bytes of $($bytes[0])"
    }
    $pin = New-Lab $run
    Check ((Admission-Error { Invoke-Admission $admit $consumer $run ('d' * 64) }) -cne '' -and (Admission-Error { Invoke-Admission $admit 'cav03-party-cold-02' $run $pin }).Contains('does not belong') -and
        (Admission-Error { Assert-KmcStrikeProducerPackage $lab 'cav03-party-cold-04' $run (Join-Path $lab 'package.zip') (Read-KmcJson (Join-Path $lab 'package.zip.manifest.json')) }).Contains('does not belong')) 'another pinned Manual and a producer outside the explicit pairing are refused'
    Check ((Admission-Error { & $admit $lab 'cavalier-party-cold' $consumer $run $pin 'package.zip' ([pscustomobject]@{ Record = (Read-KmcJson (Join-Path $lab 'budget.json')) }) $null $null 'unused' }).Contains('absolute')) 'a relative package path is refused'
    Check (@(Get-ChildItem -LiteralPath (Join-Path $lab 'runtime-staging') | Where-Object { $_.Name.Contains('party-cold') }).Count -eq 0) 'no refusal left a staged consumer root'
} finally {
    ${function:Get-KmcSha256} = $realSha
    if (Test-Path -LiteralPath $lab) { Remove-Item -LiteralPath $lab -Recurse -Force }
}
Check (@(@(Get-KmcStrikeAttempts Clock) + @(Get-KmcPartyColdAttempts) | Where-Object { !(Test-KmcBoundProducerRun $_) }).Count -eq 0 -and !(Test-KmcBoundProducerRun 'cav02-strike-cold-02') -and !(Test-KmcBoundProducerRun 'cav03-party-save-01') -and
    [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeResult.ps1')).Contains("if (`$partyReload) {`r`n                `$packageIdentity=Read-KmcJson (`$PackagePath+'.manifest.json')".Replace("`r`n", [Environment]::NewLine))) 'the identity check covers the Charge clock runs as before and every party cold run, and the final reader repeats it'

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
    $protocol.Contains('if (chargeReload || partyReload || ownReload ? !Guid.TryParse(source.ChargeTargetId, out var target)')) 'the protocol declares the two save runs, their cold consumers, the party leaf and the durable hostile'
$authority = [IO.File]::ReadAllText((Join-Path $diag 'PersistenceSaveAuthorization.IsolatedCampaign.cs'))
$isolation = [IO.File]::ReadAllText((Join-Path $diag 'IsolatedCampaignColdIsolation.cs'))
$admission = [IO.File]::ReadAllText((Join-Path $diag 'CavalierCombatFixtureAdmission.cs'))
Check ($authority.Contains('if (!RuntimeRequest.ChargeWriter(runId) && !party && !own || input?.FileName != CavalierColdSource.ManualLeaf ||') -and $authority.Contains('scope.PartyCheckpoint = party;') -and
    $isolation.Contains('var charge = request.Scenario == RuntimeRequest.StrikeSave || request.Scenario == RuntimeRequest.PartySave || request.OwnSave;') -and
    $admission.Contains('PartySave && (string)operations[1] != "party-manual-save"') -and $admission.Contains('ChargeSave != isolation.Authority.ChargeCheckpoint || PartySave != isolation.Authority.PartyCheckpoint ||') -and
    $admission.Contains('(BannerSelection || PartySave ? (ceiling != 5 && ceiling != 20) || tacticianHires.ContainsValue(ceiling) :')) 'the save run writes through the one-load one-write checkpoint authority, with its own operation and the Banner ceilings'
Check ($coldText.Contains('PartyColdFirst(game, service.Graph);') -and $coldText.Contains('if (PartyReload && coldFailures.Count == 0 && coldPasses == ColdExpectedAssertions)') -and
    $fixtureText.Contains('challengeRulesSequence = fixtureAdmission.PartySave ? PartySave(game, graph) :') -and
    $partyText.Contains('if (game.Player.IsInCombat || !game.SaveManager.IsSaveAllowed() || NativePersistenceIsolation.HasPendingWrites)')) 'the cold run records the first eligible frame and the save run refuses a save in combat'
$launcher = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Invoke-KingmakerRuntimeScenario.ps1'))
# Every launcher list naming the Banner charge run names the party save beside it (the action text names its own two scenarios).
Check (([regex]::Matches($launcher, "'cavalier-banner-charge','cavalier-party-save'")).Count -eq 13 -and ([regex]::Matches($launcher, "'cavalier-banner-charge'")).Count -eq 14 -and
    ([regex]::Matches($launcher, "'cavalier-strike-cold','cavalier-party-cold'")).Count -eq 11 -and
    $launcher.Contains("'cavalier-banner-aura','cavalier-party-save','cavalier-plan') -or (`$Scenario -ceq 'cavalier-strike-dual'") -and
    $launcher.Contains("if (`$Scenario -ceq 'cavalier-party-save') { `$coldOperations += 'party-manual-save' }") -and
    $launcher.Contains("-PartyCheckpoint:(`$Scenario -ceq 'cavalier-party-cold')") -and
    $launcher.Contains("elseif (`$Scenario -ceq 'cavalier-party-save') {'Manual_2_KMC_CAV_PARTY.zks'}")) 'the launcher registers both party scenarios, the hire authorization, the declared write, the cold source and both leaves'
$gameReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeGameResult.ps1'))
$finalReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeResult.ps1'))
$requestReader = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/Test-RuntimeRequest.ps1'))
Check ($gameReader.Contains("if (`$request.scenario -ceq 'cavalier-party-save') { Assert-KmcCavalierPartySaveEvidence `$request `$co }") -and
    $gameReader.Contains("if (`$request.scenario -ceq 'cavalier-party-cold') { Assert-KmcCavalierPartyColdEvidence `$request `$co }") -and
    $gameReader.Contains("@('cavalier-challenge-spent','cavalier-strike-save','cavalier-party-save') -or (") -and
    $finalReader.Contains("if (`$partyReload) { Assert-KmcCavalierPartyCold `$request `$coldGame.cavalierIsolatedCold `$producerGame.cavalierIsolatedCold.combatFixture } else {") -and
    $requestReader.Contains("(`$request.scenario -ceq 'cavalier-party-save' -and `$request.runId -cnotin @('cav03-party-save-01','cav03-party-save-02')) -or") -and
    $requestReader.Contains("if (`$partyCold -and !(Test-KmcPartyPair `$request.runId `$cold.producerRunId)) { throw 'Wrong party producer.' }")) 'the request, game-result and final readers dispatch each party run to its own reader and pin its producer'
$coldSource = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'runtime/CavalierColdSource.ps1'))
Check ($coldSource.Contains("if (`$PartyCheckpoint -and (`$SpentCheckpoint -or `$ChargeCheckpoint -or !(Test-KmcPartyPair `$ConsumerRunId `$ProducerRunId))) {throw 'The party checkpoint does not belong to this cold attempt.'}") -and
    $coldSource.Contains("if (`$PartyCheckpoint) { Assert-KmcCavalierPartySaveEvidence `$Request `$Game.cavalierIsolatedCold } elseif (`$OwnCheckpoint) { Assert-KmcCavalierPlanEvidence `$Request `$Game.cavalierIsolatedCold } else { Assert-KmcCavalierCombatFixtureEvidence `$Request `$Game.cavalierIsolatedCold }")) 'the cold source admits a party producer only through its own lineage and save reader'
Check ($partyText.Contains('coldPause = game.IsPaused;') -and $partyText.Contains('while (wait.MoveNext()) { PartyCustody(game); yield return null; }') -and
    $partyText.Contains('game.PauseBind();') -and $partyText.Contains('finally { (wait as IDisposable)?.Dispose(); }') -and
    $coldText.Contains('try { (partyCold as IDisposable)?.Dispose(); partyCold = null; }') -and $partyText.Contains('if (!inTurns && seen != null) throw new InvalidOperationException("Turn-based combat ended early");') -and
    $partyText.Contains('if (game.Player.IsInCombat) game.IsPaused = (coldPause = true).Value;') -and $partyText.Contains('if (!foe.Sleepless || foe.IsBrainActive) throw') -and
    $partyText.Contains('while (elapsedSeconds - started < 3) { PartyCustody(game); yield return null; }') -and $partyText.Contains('if (!inTurns || turn == null) continue;') -and
    $partyText.Contains('if (game.IsPaused && party["rounds"] == null) throw new InvalidOperationException("Party paused");') -and
    $partyText.Contains('var a = owner.Group.Memory.Add(foe);') -and $partyText.Contains('!a.MatchesLoadedIsolatedCampaignColdPlan(') -and
    $coldText.Contains('if (coldPause == true) Game.Instance.IsPaused = true; else if (coldPause == false) ResumePlay();')) 'the cold run unpauses after the first frame and restores the loaded pause, keeps custody every frame and ends only turn-based turns natively'
$hostText = [IO.File]::ReadAllText((Join-Path $diag 'RuntimeAutomationHost.cs'))
$order = { param($Text, [string[]]$Parts) $at = -1; foreach ($part in $Parts) { $next = $Text.IndexOf($part, $at + 1, [StringComparison]::Ordinal); if ($next -lt 0) { return $false }; $at = $next }; $true }
Check ((& $order $partyText @('PartyPeace(true);','SpawnForCavalier(')) -and (& $order $coldText @('PartyPeace(true);','if (request.Scenario == CavalierPublic.CompareCold) PartyPeace(true);','LoadGame(coldIsolation.Source);','if (WaitForChallengeTargetCleanup()) return;','PartyPeace(false);','coldFinished = true;')) -and
    (& $order $partyText @('if (!mode.TemporaryValueIsCurrent) continue;','PartyPeace(false);','owner.Group.Memory.Add(foe)')) -and (& $order $hostText @('private void Complete(string status','PartyPeace(false);','if (IsManualReview)')) -and
    $coldText.Contains('if (request.Scenario == CavalierPublic.CompareCold) PartyPeace(true);') -and $coldText.Contains('party; if (!ReloadPaidMarks || ReloadQuietMarks) PartyPeace(true); }') -and
    ([regex]::Matches($partyText + $coldText, 'PartyPeace\(true\);')).Count -eq 3) 'the guard is held before the spawn and before the load, released when turn-based mode is current, else after the hostile is gone, and before any result is completed'
$map = Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'workflow-impact-map.json')
Check ($map.Contains('scripts/Test-CavalierPartyReader.ps1') -and $map.Contains('scripts/runtime/CavalierParty.ps1')) 'the impact map names the party reader and its self-test'
Write-Host "PASS Cavalier party reader checks $checks"
