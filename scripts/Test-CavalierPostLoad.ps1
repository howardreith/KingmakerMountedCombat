[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration='Release')
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
foreach ($name in 'RuntimeHarness.Common','RuntimeArtifactManifestEvidence','CavalierCombatFixture','CavalierDisplay','CavalierPublic') {
    . (Join-Path $PSScriptRoot "runtime/$name.ps1")
}
$script:passed=0
function Copy-Sample($State) { ConvertFrom-Json -InputObject (ConvertTo-Json -InputObject $State -Compress -Depth 18) }
function New-Actor([string]$Id) {
    [pscustomobject]@{id=$Id;blueprint='AnimalCompanionUnitMammoth:e7aa96d15a45238438ae4cfb476f6bb9';level=1;hp=10
        master=$null;pet=$null;ai=$false;pools=@();buffs=@();toggles=@();features=@();origins=@();loans=@();picks=@()}
}
function New-Inventory([string]$Id, [string]$Scene, [int]$ProcessId) {
    [pscustomobject]@{commit=$req.commit;branch=$req.branch;dllMvid=$req.dllMvid;dllSha256=$req.dllSha256;runId=$Id;scenario=$Scene
        status='PASS';evidenceKind='runtime-loader-inventory';observations=[pscustomobject]@{processId=$ProcessId;capturedInNativeProcess=$true
            modEntries=@([pscustomobject]@{id='KingmakerMountedCombat';active=$true;enabled=$true},[pscustomobject]@{id='CallOfTheWild';active=$true;enabled=$true})
            loadedAssemblies=@([pscustomobject]@{name='CallOfTheWild';mvid='8caab254-aacf-4811-8093-44b9184e6e53';dynamic=$false
                sha256='4ebf8e1ed3e66ffed72ea33ea325595629423dacd5bffa23e3c9109144b26915'})}}
}
$req=[pscustomobject]@{runId='cav08-own-cold-07';dllMvid='ab54223a-32e8-4f76-8ae0-3b16603231cc';dllSha256='d'*64;commit='a'*40;branch='test'
    cavalierCold=[pscustomobject]@{producerRunId='cav08-plan-own-save-04';chargeTargetId='kept'}}
$proof=[pscustomobject]@{writerProcess=1;readerProcess=2;writer=New-Inventory $req.cavalierCold.producerRunId 'cavalier-plan' 1;reader=New-Inventory $req.runId 'cavalier-own-cold' 2}
$saved=[pscustomobject]@{frame=90;gameSeconds=0;units=@((New-Actor 'kept'),(New-Actor 'other'))}
$first=Copy-Sample $saved
$trace=@()
foreach ($fact in $script:KmcOwnPostLoad.Keys) {
    $stack=@(Get-KmcOwnPostLoadStack $req.dllMvid $script:KmcOwnPostLoad[$fact])
    $trace+=,@('kept',23,$fact,1,$null,$stack)
    $first.units[0].features+="$fact`:1"
    $links=@()
    if ($fact -clike 'RejectRageFeature:*') { $links=,@($script:KmcOwnRage,$true) }
    $first.units[0].origins+=,@($fact,1,$null,$links)
}
$first.units[0].toggles=,@($script:KmcOwnRage,$false)
$first | Add-Member -NotePropertyName grants -NotePropertyValue $trace
$party=[pscustomobject]@{hostile='kept';first=$first;settled=$first;later=$first;final=$first}
function Exercise-Trace([string]$Label, [string]$Pattern, [scriptblock]$Edit) {
    $inputState=Copy-Sample $saved
    $p=Copy-Sample $party
    $w=Copy-Sample $proof
    & $Edit $p $w $inputState
    $original=ConvertTo-Json $inputState -Depth 18 -Compress
    $why=''
    try {
        $baseline=Get-KmcOwnExpectedLoad $inputState $p $req $w
        Assert-KmcOwnLasting $baseline $p.first 120 'load' -Whole
    } catch { $why=$_.Exception.Message }
    if (($original -cne (ConvertTo-Json $inputState -Depth 18 -Compress)) -or ($Pattern -and (!$why -or $why -notmatch $Pattern)) -or (!$Pattern -and $why)) { throw "$Label ($Pattern) got '$why'." }
    $script:passed++
}
Exercise-Trace 'exact witness' '' {}
Exercise-Trace 'unknown writer bytes' 'assembly' {param($p,$w) $w.writer.observations.loadedAssemblies[0].sha256='f'*64}
Exercise-Trace 'disabled reader' 'assembly' {param($p,$w) $w.reader.observations.modEntries[1].active=$false}
Exercise-Trace 'PID mismatch' 'process' {param($p,$w) $w.writerProcess=2}
Exercise-Trace 'missing call' 'count' {param($p) $p.first.grants=$p.first.grants[0..3]}
Exercise-Trace 'another caster' 'trace' {param($p) $p.settled.grants[0][0]='other'}
Exercise-Trace 'wrong actor' 'Unattributed' {param($p) foreach ($s in $p.first,$p.settled,$p.later,$p.final) { $s.grants[0][0]='other' }}
Exercise-Trace 'wrong hook' 'callback' {param($p) foreach ($s in $p.first,$p.settled,$p.later,$p.final) { $s.grants[0][5][5]=$s.grants[1][5][5] }}
Exercise-Trace 'after load' 'Unattributed' {param($p) foreach ($s in $p.first,$p.settled,$p.later,$p.final) { $s.grants[0][1]=123 }}
Exercise-Trace 'wrong rank' 'Unattributed' {param($p) foreach ($s in $p.first,$p.settled,$p.later,$p.final) { $s.grants[0][3]=2 }}
Exercise-Trace 'stale source' 'Unattributed' {param($p) foreach ($s in $p.first,$p.settled,$p.later,$p.final) { $s.grants[0][4]='Other' }}
Exercise-Trace 'duplicate fact' 'changes kept' {param($p) $p.first.units[0].features+=$p.first.units[0].features[1]}
Exercise-Trace 'wrong actor fact' 'changes other' {param($p) $p.first.units[1].features+=$p.first.units[0].features[0]}
Exercise-Trace 'active toggle' 'changes kept' {param($p) $p.first.units[0].toggles[0][1]=$true}
Exercise-Trace 'replaced toggle' 'changes kept' {param($p) $p.first.units[0].toggles[0][0]='Other:0123456789abcdef0123456789abcdef'}
Exercise-Trace 'duplicate toggle' 'changes kept' {param($p) $p.first.units[0].toggles+=,$p.first.units[0].toggles[0]}
Exercise-Trace 'missing toggle' 'changes kept' {param($p) $p.first.units[0].toggles=@()}
Exercise-Trace 'missing fact' 'changes kept' {param($p) $p.first.units[0].features=$p.first.units[0].features[1..4]}
Exercise-Trace 'existing fact' 'already owned' {param($p,$w,$a) $a.units[0].features+=$p.first.units[0].features[2]}
Exercise-Trace 'persisted wrong source' 'changes grant sources' {param($p) $p.first.units[0].origins[2][2]='Other:4f46e00716d142e2aa3e2d3ada1c4dc7'}
Exercise-Trace 'different toggle owner' 'grant link' {param($p) $p.first.units[0].origins[3][3][0][1]=$false}
$req | Add-Member -NotePropertyName scenario -NotePropertyValue 'cavalier-mammoth-cold'
$req.runId='cav08-mammoth-cold-01'; $req.cavalierCold.producerRunId='cav08-mammoth-save-01'
$proof.writer=New-Inventory $req.cavalierCold.producerRunId 'cavalier-mammoth-save' 1
$proof.reader=New-Inventory $req.runId $req.scenario 2
Exercise-Trace 'matched comparison' '' {}
function Exercise-MammothTimer([string]$Label,[string]$Pattern,[scriptblock]$Change) {
    $r=Copy-Sample $req
    $r.cavalierCold | Add-Member -NotePropertyName mainId -NotePropertyValue 'other'
    $w=Copy-Sample $proof
    foreach ($obs in $w.writer.observations,$w.reader.observations) {
        $obs.modEntries+=[pscustomobject]@{id='CraftMagicItems';enabled=$true;active=$true}
        $obs.loadedAssemblies+=[pscustomobject]@{name='CraftMagicItems';dynamic=$false;mvid='7037fb10-06b7-47b8-8334-2127f6eccdb0'
            sha256='f7c06f32f18932e67bd8e36fa380bf593ec1e88a262c9f9ddb0812bc1d8b209a'}
    }
    $version=[pscustomobject]@{id='CraftMagicItems';version='2.1.0'}
    $q=[pscustomobject]@{atSave=Copy-Sample $saved;committed=Copy-Sample $saved;modVersions=@($version)}
    $p=Copy-Sample $party
    $p | Add-Member -NotePropertyName modVersions -NotePropertyValue @(Copy-Sample $version)
    $mark='GlitterdustBlindnessBuff(Clone):52e4be2ba79c8c94d907bdbaf23ec15f#CraftMagicItems(timer)'
    foreach ($state in $q.atSave,$q.committed,$p.first,$p.settled,$p.later,$p.final) {
        $state.units[1].blueprint='PregenFighterLevel1:b5625271e8820de42ae05f1e5d05ec9b'
    }
    foreach ($state in $p.first,$p.settled,$p.later,$p.final) { $state.units[1].buffs=,@($mark,'other',$null,1,$null) }
    & $Change
    $original=ConvertTo-Json @($q,$p) -Depth 18 -Compress
    $why=''
    try {
        $base=Get-KmcOwnExpectedLoad $q.atSave $p $r $w
        $baseline=Get-KmcMammothTimerBaseline $base $q $p $r $w
        Assert-KmcOwnSame $baseline $p.first 120 'comparison' -Whole
    } catch { $why=$_.Exception.Message }
    if (($original -cne (ConvertTo-Json @($q,$p) -Depth 18 -Compress)) -or
        ($Pattern -and (!$why -or $why -notmatch $Pattern)) -or (!$Pattern -and $why)) { throw "Timer $Label ($Pattern) got '$why'." }
    $script:passed++
}
Exercise-MammothTimer 'main timer and five grants' '' {}
Exercise-MammothTimer 'foreign route' 'Wrong Mammoth comparison route' { $r.scenario='cavalier-own-cold' }
Exercise-MammothTimer 'wrong writer' 'inventory on writer' { $w.writer.observations.loadedAssemblies[1].sha256='f'*64 }
Exercise-MammothTimer 'wrong reader' 'inventory on reader' { $w.reader.observations.loadedAssemblies[1].mvid='other' }
Exercise-MammothTimer 'wrong version' 'inventory on reader' { $p.modVersions[0].version='2.0.0' }
Exercise-MammothTimer 'disabled writer' 'inventory on writer' { $w.writer.observations.modEntries[2].active=$false }
Exercise-MammothTimer 'duplicate assembly' 'inventory on reader' { $w.reader.observations.loadedAssemblies+=$w.reader.observations.loadedAssemblies[1] }
Exercise-MammothTimer 'wrong actor' 'timer actor' { $p.first.units[1].blueprint='other' }
Exercise-MammothTimer 'wrong recipient' 'timer row' { $p.first.units[0].buffs=$p.first.units[1].buffs }
Exercise-MammothTimer 'transferred' 'timer row' { $p.first.units[1].buffs[0][1]='kept' }
Exercise-MammothTimer 'alias' 'timer row' { $p.settled.units[1].buffs[0][0]='other#CraftMagicItems(timer)' }
Exercise-MammothTimer 'wrong source' 'timer row' { $p.later.units[1].buffs[0][2]='' }
Exercise-MammothTimer 'wrong rank' 'timer row' { $p.first.units[1].buffs[0][3]='1' }
Exercise-MammothTimer 'wrong deadline' 'timer row' { $p.final.units[1].buffs[0][4]=50 }
Exercise-MammothTimer 'missing' 'timer count' { $p.first.units[1].buffs=@() }
Exercise-MammothTimer 'duplicate' 'timer count' { $p.final.units[1].buffs+=,$p.final.units[1].buffs[0] }
Exercise-MammothTimer 'already saved' 'timer count' { $q.committed.units[1].buffs=$p.first.units[1].buffs }
Exercise-MammothTimer 'extra effect' 'comparison changes' { $p.first.units[1].buffs+=,@('Other:52e4be2ba79c8c94d907bdbaf23ec15f#other','other',$null,1,$null) }
Exercise-MammothTimer 'changed toggle' 'comparison changes' { $p.first.units[0].toggles[0][1]=$true }
$dir = Join-Path ([IO.Path]::GetTempPath()) ('kmc-compare-' + [Guid]::NewGuid().ToString('N'))
$artifact = Join-Path $dir 'runtime-loader-inventory.json'
$index = Join-Path $dir 'runtime-artifacts.json'
try {
    [void][IO.Directory]::CreateDirectory($dir)
    foreach ($origin in $proof.writer,$proof.reader) {
        $created = $origin.scenario -ceq 'cavalier-mammoth-save'
        $info = Copy-Sample $origin
        $info | Add-Member -NotePropertyName productVersion -NotePropertyValue 'synthetic'
        $info | Add-Member -NotePropertyName evidenceRoot -NotePropertyValue $dir
        $game = @{runId=$info.runId;scenario=$info.scenario;processId=$origin.observations.processId}
        $key = if ($created) { 'cavalierIsolatedCreate' } else { 'cavalierIsolatedCold' }
        $game[$key] = @{public=@{mods=@('KingmakerMountedCombat','CallOfTheWild')}}
        foreach ($change in 'unchanged','status','hash','pid','assembly','manifest','roster') {
            $inv = Copy-Sample $origin
            $inv | Add-Member -NotePropertyMembers @{schemaVersion=1;productVersion='synthetic';createdAtUtc='2026-12-21T10:00:00Z';errors=@()}
            switch ($change) {
                'status' { $inv.status='FAIL'; $inv.errors=@('assembly') }
                'pid' { $inv.observations.processId=99 }
                'assembly' { $inv.observations.loadedAssemblies[0].sha256='b'*64 }
                'roster' { $inv.observations.modEntries += [pscustomobject]@{id='Extra';active=$true} }
            }
            [IO.File]::WriteAllText($artifact,(ConvertTo-Json $inv -Depth 10))
            $row = @{relativePath='runtime-loader-inventory.json';kind='runtime-loader-inventory';sha256=(Get-KmcSha256 $artifact);length=(Get-Item $artifact).Length}
            $catalog = @{runId=$info.runId;scenario=$info.scenario;artifacts=@($row)}
            if ($change -eq 'hash') { $row.sha256='0'*64 }
            if ($change -eq 'manifest') { $catalog.runId='foreign' }
            [IO.File]::WriteAllText($index,(ConvertTo-Json $catalog -Depth 6))
            $why=''
            try { [void](Get-KmcComparisonInventory $dir $info $game) } catch { $why=$_.Exception.Message }
            if (($change -eq 'unchanged') -eq [bool]$why) { throw "Inventory $key $change got '$why'." }
            $script:passed++
        }
    }
} finally {
    foreach ($path in $artifact,$index) { if ([IO.File]::Exists($path)) { [IO.File]::Delete($path) } }
    if ([IO.Directory]::Exists($dir)) { [IO.Directory]::Delete($dir) }
}
foreach ($phase in 'later','final') {
    $a=@{frame=10;gameSeconds=10}; $b=@{frame=11;gameSeconds=11}
    Assert-KmcComparisonClock $a $b $phase
    if ($phase -eq 'later') { $b.gameSeconds=10 } else { $b.frame=10 }
    $why=''
    try { Assert-KmcComparisonClock $a $b $phase } catch { $why=$_.Exception.Message }
    if (!$why) { throw "No comparison clock check on $phase." }
    $script:passed++
}
Exercise-Trace 'wrong loader scenario' 'loader' {param($p,$w) $w.writer.scenario='cavalier-plan'}
Exercise-Trace 'wrong comparison toggle' 'changes kept' {param($p) $p.first.units[0].toggles[0][1]=$true}
$req.cavalierCold.producerRunId='cav08-mammoth-save-02'
Exercise-Trace 'different comparison producer' 'route' {}
$proof.writer.scenario='cavalier-plan'; $proof.reader.scenario=$req.scenario='cavalier-own-cold'
$req.runId='cav08-own-cold-09';$req.cavalierCold.producerRunId='cav08-plan-own-save-05'
$proof.writer.runId=$req.cavalierCold.producerRunId; $proof.reader.runId=$req.runId
Exercise-Trace 'contaminated minimal' 'minimal inventory' {}
foreach ($inv in $proof.reader,$proof.writer) { $inv.observations.modEntries=@($inv.observations.modEntries[0]); $inv.observations.loadedAssemblies=@() }
Exercise-Trace 'unexpected grant in minimal' 'count' {}
$plain=Copy-Sample $saved
$plain | Add-Member -NotePropertyName grants -NotePropertyValue @()
$party=[pscustomobject]@{hostile='kept';first=$plain;settled=$plain;later=$plain;final=$plain}
Exercise-Trace 'unchanged minimal' '' {}
function Check-OwnWeapon([string]$Name, [scriptblock]$Change, [bool]$Expected=$false) {
    $feature = 'WeaponFocus:1e1f627d26ad36f43bbd26cc2bf8ac7e'
    $source = 'BasicFeatsProgression:5b72dd2ca2cb73b49903806ee8986325'
    $actor = @{ level=15; id='rider'; picks=@('BasicFeatSelection:247a4068296e8be42890143f451b4b45/15/'+$feature)
        origins=,@($feature,1,$source,@()); features=@($feature+':1') }
    $plan = Copy-Sample @{units=@{rider=@{id='rider'}};actors=@{rider=@{
        levels=@(@{nextLevel=15;choices=@('BasicFeatSelection=WeaponFocus','WeaponFocus=WeaponFocus')})
        sheet=@{cavalier=15;orders=@('Lion');features=@($feature+':1:Longsword')}}}}
    $record = @{units=@($actor);weaponFocus=@(@{owner='rider';feature=$feature;rank=1;source=$source;weapon='Longsword'})}
    $states = @(1..6 | ForEach-Object { Copy-Sample $record })
    & $Change
    $why = ''
    try {
        Assert-KmcOwnWeaponFocus $plan $states[0..1]
        Assert-KmcOwnWeaponFocus $plan $states
    } catch { $why=$_.Exception.Message }
    if ($Expected -eq [bool]$why) { throw "Parameter $Name got '$why'." }
    $script:passed++
}
Check-OwnWeapon 'exact' {} $true
Check-OwnWeapon 'wrong at save' { $states[0].weaponFocus[0].weapon='Dagger' }
Check-OwnWeapon 'missing at commit' { $states[1].weaponFocus=@() }
Check-OwnWeapon 'wrong after load' { $states[2].weaponFocus[0].weapon='Dagger' }
Check-OwnWeapon 'two sheet choices mask drift' {
    $plan.actors.rider.sheet.features+=($feature+':1:Dagger')
    $states[2].weaponFocus[0].weapon='Dagger'
}
Check-OwnWeapon 'no native parameter' { $plan.actors.rider.levels[0].choices=@('BasicFeatSelection=WeaponFocus') }
Check-OwnWeapon 'wrong grant' { $states[3].weaponFocus[0].source=$feature }
Check-OwnWeapon 'substitution' { $states[4].weaponFocus[0].owner='pet' }
Check-OwnWeapon 'duplicate' { $states[5].weaponFocus+=$states[5].weaponFocus[0] }
Check-OwnWeapon 'same wrong choice' { foreach ($s in $states) { $s.weaponFocus[0].weapon='Dagger' } }
Check-OwnWeapon 'wrong rank' { $states[2].weaponFocus[0].rank=2 }
Check-OwnWeapon 'missing selection' { $states[0].units[0].picks=@() }
Check-OwnWeapon 'no native choice' { $plan.actors.rider.levels[0].choices=@() }
"POST LOAD PASS=$script:passed FAIL=0"
