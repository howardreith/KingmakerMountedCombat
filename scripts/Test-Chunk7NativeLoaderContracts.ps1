param([string]$ReaderPath,[string]$OutputDirectory,[string]$RepositoryRoot)
$ErrorActionPreference='Stop';Set-StrictMode -Version Latest
if([string]::IsNullOrWhiteSpace($RepositoryRoot)){$RepositoryRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))}
if([string]::IsNullOrWhiteSpace($ReaderPath)){$ReaderPath=Join-Path $RepositoryRoot 'scripts/runtime/Chunk7WorldEvidence.ps1'}
if([string]::IsNullOrWhiteSpace($OutputDirectory)){$OutputDirectory=Join-Path ([IO.Path]::GetFullPath((Join-Path $RepositoryRoot '../..'))) ('analysis-cache/chunk7-continuation/loader-contract-tests-'+[Guid]::NewGuid().ToString('N'))}
[void][IO.Directory]::CreateDirectory($OutputDirectory)
. (Join-Path $RepositoryRoot 'scripts/runtime/RuntimeHarness.Common.ps1')
. $ReaderPath
$passed=0;$rows=New-Object 'Collections.Generic.List[object]'
function Check([string]$Name,[scriptblock]$TrialBody){& $TrialBody;$script:passed++;$rows.Add([pscustomobject]@{name=$Name;status='PASS'});Write-Host ('PASS '+$Name)}
function Reject([string]$Name,[scriptblock]$TrialBody){$refused=$false;try{& $TrialBody}catch{$refused=$true};if(-not$refused){throw ('Unexpected acceptance: '+$Name)};$script:passed++;$rows.Add([pscustomobject]@{name=$Name;status='PASS'});Write-Host ('PASS refuses '+$Name)}
function Copy-TestValue($Value){return ($Value|ConvertTo-Json -Depth 40 -Compress|ConvertFrom-Json)}
$request=[pscustomobject]@{schemaVersion=2;scenario='chunk7-two-pair-exploration';runId='synthetic-c7-loader-reader';branch='codex/mounted-combat-chunk7-foundation';commit='1'*40;productVersion='synthetic';dllSha256='2'*64;dllMvid='33333333-3333-4333-8333-333333333333'}
function New-Artifact([string]$Kind,$Observations){$value=[ordered]@{schemaVersion=1;evidenceKind=$Kind;createdAtUtc='2026-10-12T00:00:00Z';status='PASS';errors=@();observations=$Observations};foreach($field in @('runId','scenario','branch','commit','productVersion','dllSha256','dllMvid')){$value[$field]=$request.$field};return [pscustomobject]$value}
# Unchanged historical inventory cases; no world-scenario filesystem setup.
$dependencies=[pscustomobject]@{gameRoot='C:\SyntheticKingmaker';modsRoot='C:\SyntheticKingmaker\Mods';files=@()}
$assemblyRows=@([pscustomobject]@{name='KingmakerMountedCombat';fullName='KingmakerMountedCombat';dynamic=$false;location='C:\SyntheticKingmaker\Mods\KingmakerMountedCombat\KingmakerMountedCombat.dll';sha256=$request.dllSha256;mvid=$request.dllMvid})
foreach($relative in @('Kingmaker_Data/Managed/Assembly-CSharp.dll','Kingmaker_Data/Managed/UnityModManager/UnityModManager.dll','Kingmaker_Data/Managed/UnityModManager/0Harmony12.dll')){
    $dependencies.files+=[pscustomobject]@{relativePath=$relative;sha256='8'*64};$assemblyRows+=[pscustomobject]@{name=([IO.Path]::GetFileNameWithoutExtension($relative));fullName=$relative;dynamic=$false;location=(Join-Path $dependencies.gameRoot $relative);sha256='8'*64;mvid='99999999-9999-4999-8999-999999999999'}
}
$inventory=New-Artifact 'runtime-loader-inventory' ([pscustomobject]@{capturedInNativeProcess=$true;processId=100;modEntries=@([pscustomobject]@{id='KingmakerMountedCombat';active=$true;enabled=$true});loadedAssemblies=$assemblyRows})
Check 'exact native base-only loader inventory' {Assert-KmcBaseGameNativeInventory $request $inventory $dependencies}
function New-TestAssembly([string]$Name,[string]$Location) {
    return [pscustomobject]@{name=$Name;fullName=$Name;dynamic=$false;location=$Location;sha256='7'*64;mvid='77777777-7777-4777-8777-777777777777'}
}
Check 'additional native Managed assembly is recorded with hash and MVID' {
    $extra=Copy-TestValue $inventory;$extra.observations.loadedAssemblies+=New-TestAssembly 'System' 'C:\SyntheticKingmaker\Kingmaker_Data\Managed\System.dll'
    $scope=Assert-KmcBaseGameNativeInventory $request $extra $dependencies -PassThru
    if($scope.fileBackedAssemblyCount-ne5-or$scope.completeStockAssemblyAllowlistProven-ne$false){throw 'Directory allowance was mistaken for a complete stock identity allowlist.'}
}
Check 'additional native UMM dependency has a file-backed identity' {
    $extra=Copy-TestValue $inventory;$extra.observations.loadedAssemblies+=New-TestAssembly 'dnlib' 'C:\SyntheticKingmaker\Kingmaker_Data\Managed\UnityModManager\dnlib.dll'
    Assert-KmcBaseGameNativeInventory $request $extra $dependencies
}
Check 'dynamic assembly identities retained without qualification claim' {
    $extra=Copy-TestValue $inventory;$extra.observations.loadedAssemblies+=[pscustomobject]@{name='DynamicNative';fullName='DynamicNative, Version=0.0.0.0';dynamic=$true;location=$null;sha256=$null;mvid=$null}
    $scope=Assert-KmcBaseGameNativeInventory $request $extra $dependencies -PassThru
    if($scope.dynamicAssemblyCount-ne1-or$scope.dynamicAssemblies[0].fullName-cne'DynamicNative, Version=0.0.0.0'-or
        $scope.dynamicAssembliesQualified-ne$false-or$scope.completeStockAssemblyAllowlistProven-ne$false-or[string]::IsNullOrWhiteSpace($scope.limitation)){throw 'Dynamic evidence limit was dropped.'}
}
$inventoryMutations=@(@('foreign active mod',{param($v)$v.observations.modEntries+=[pscustomobject]@{id='ForeignMod';active=$true;enabled=$true}}),
    @('foreign disabled mod',{param($v)$v.observations.modEntries+=[pscustomobject]@{id='ForeignMod';active=$false;enabled=$false}}),@('KMC inactive',{param($v)$v.observations.modEntries[0].active=$false}),
    @('KMC enabled string',{param($v)$v.observations.modEntries[0].enabled='true'}),@('missing loaded Harmony',{param($v)$v.observations.loadedAssemblies=@($v.observations.loadedAssemblies[0..2])}),
    @('changed loaded KMC',{param($v)$v.observations.loadedAssemblies[0].sha256='1'*64}),@('changed loaded gameplay',{param($v)$v.observations.loadedAssemblies[1].sha256='1'*64}),
    @('foreign Mods assembly',{param($v)$v.observations.loadedAssemblies+=New-TestAssembly 'ForeignMod' 'C:\SyntheticKingmaker\Mods\ForeignMod\Foreign.dll'}),
    @('external file-backed assembly',{param($v)$v.observations.loadedAssemblies+=New-TestAssembly 'ForeignMod' 'C:\ForeignMods\Foreign.dll'}),
    @('Managed sibling prefix path',{param($v)$v.observations.loadedAssemblies+=New-TestAssembly 'ForeignMod' 'C:\SyntheticKingmaker\Kingmaker_Data\Managed-foreign\Foreign.dll'}),
    @('Managed nested foreign directory',{param($v)$v.observations.loadedAssemblies+=New-TestAssembly 'ForeignMod' 'C:\SyntheticKingmaker\Kingmaker_Data\Managed\Foreign\Foreign.dll'}),
    @('Managed traversal outside exact roots',{param($v)$v.observations.loadedAssemblies+=New-TestAssembly 'ForeignMod' 'C:\SyntheticKingmaker\Kingmaker_Data\Managed\..\Foreign.dll'}),
    @('non-dynamic assembly without location',{param($v)$v.observations.loadedAssemblies+=New-TestAssembly 'Locationless' $null}),
    @('non-dynamic assembly with whitespace location',{param($v)$v.observations.loadedAssemblies+=New-TestAssembly 'Locationless' ' '}),
    @('relative file-backed assembly location',{param($v)$v.observations.loadedAssemblies[1].location='Kingmaker_Data\Managed\Assembly-CSharp.dll'}),
    @('KMC loaded from Managed instead of candidate path',{param($v)$v.observations.loadedAssemblies[0].location='C:\SyntheticKingmaker\Kingmaker_Data\Managed\KingmakerMountedCombat.dll'}),
    @('KMC loaded from another Mods directory',{param($v)$v.observations.loadedAssemblies[0].location='C:\SyntheticKingmaker\Mods\ForeignMod\KingmakerMountedCombat.dll'}),
    @('missing observed assembly hash',{param($v)$v.observations.loadedAssemblies[1].sha256=$null}),
    @('malformed observed assembly hash',{param($v)$v.observations.loadedAssemblies[1].sha256='not-a-hash'}),
    @('missing observed MVID',{param($v)$v.observations.loadedAssemblies[1].mvid=$null}),
    @('malformed observed MVID',{param($v)$v.observations.loadedAssemblies[1].mvid='not-a-guid'}),
    @('empty observed MVID',{param($v)$v.observations.loadedAssemblies[1].mvid='00000000-0000-0000-0000-000000000000'}),
    @('missing assembly identity field',{param($v)$v.observations.loadedAssemblies[1].PSObject.Properties.Remove('fullName')}),
    @('assembly observation error hidden by PASS',{param($v)$v.observations.loadedAssemblies[1]|Add-Member observationError 'hash unavailable'}),
    @('dynamic assembly claims a file identity',{param($v)$v.observations.loadedAssemblies[1].dynamic=$true}),
    @('dynamic KMC cannot stand in for candidate',{param($v)$v.observations.loadedAssemblies[0].dynamic=$true;$v.observations.loadedAssemblies[0].location=$null;$v.observations.loadedAssemblies[0].sha256=$null;$v.observations.loadedAssemblies[0].mvid=$null}),
    @('duplicated required loaded gameplay assembly',{param($v)$v.observations.loadedAssemblies+=(Copy-TestValue $v.observations.loadedAssemblies[1])}),
    @('process ID string',{param($v)$v.observations.processId='100'}))
foreach($mutation in $inventoryMutations){$changed=Copy-TestValue $inventory;& $mutation[1] $changed;Reject $mutation[0] {Assert-KmcBaseGameNativeInventory $request $changed $dependencies}}

$exact=Copy-TestValue $inventory;$pinned=Copy-TestValue $dependencies
$harmonyHash='df043f05c6e43602fa8e8f38f52a3a2cf962aab7a65a9d85573ea25f01a63e80';$ummHash='63e5baf7b1738e4091b5fd17ccb738ecdb4d1dbf246061dfd55dc52835d52691'
$harmonyRelative='Kingmaker_Data/Managed/UnityModManager/0Harmony.dll';$ummRelative='Kingmaker_Data/Managed/UnityModManager/UnityModManager.dll'
$pinned.files+=@([pscustomobject]@{relativePath=$harmonyRelative;sha256=$harmonyHash});($pinned.files|Where-Object relativePath -CEQ $ummRelative).sha256=$ummHash
$umm=$exact.observations.loadedAssemblies|Where-Object name -CEQ 'UnityModManager';$umm.sha256=$ummHash;$umm.fullName='UnityModManager, Version=0.33.0.0, Culture=neutral, PublicKeyToken=null';$umm.mvid='54059519-2754-445a-b5ee-fdb9326336e2'
$exact.observations.loadedAssemblies+=@([pscustomobject]@{name='0Harmony';fullName='0Harmony, Version=2.3.6.0, Culture=neutral, PublicKeyToken=null';dynamic=$false;location=(Join-Path $pinned.gameRoot $harmonyRelative);mvid='4dbb7cd6-acb5-43ef-8d7e-6fc104af5bdc';sha256=$harmonyHash})
$exact.observations.loadedAssemblies+=@([pscustomobject]@{name='HarmonySharedState';fullName='HarmonySharedState, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null';dynamic=$false;location='';mvid='b2f05641-73ed-4a8d-aa45-8bb46a4b7e2f';sha256=$null})
($exact.observations.loadedAssemblies|Where-Object name -CEQ 'KingmakerMountedCombat').location+='.51087.cache'
# The 0.31.1 baseline profile: its own UnityModManager and Harmony 2.3.1.1 creator are admitted only when selected;
# mixing either identity with the owner profile is refused under both profiles.
$baseline=Copy-TestValue $exact;$baselineDeps=Copy-TestValue $pinned
$h2311='5f7ad0df1eb08e81f66d4006d3a9e5cb40fc05e381f36d7bd0513f334f6a251f';$u0311='2e038ff23ab01d538dfef792096e1f5c04802d1edac3660db20d0d54c167c2c4'
($baselineDeps.files|Where-Object relativePath -CEQ $harmonyRelative).sha256=$h2311;($baselineDeps.files|Where-Object relativePath -CEQ $ummRelative).sha256=$u0311
$bh=$baseline.observations.loadedAssemblies|Where-Object name -CEQ '0Harmony';$bh.fullName='0Harmony, Version=2.3.1.1, Culture=neutral, PublicKeyToken=null';$bh.mvid='6c906b4f-1de4-40f3-a86c-b0ebb3f48ea6';$bh.sha256=$h2311
$bu=$baseline.observations.loadedAssemblies|Where-Object name -CEQ 'UnityModManager';$bu.fullName='UnityModManager, Version=0.31.1.0, Culture=neutral, PublicKeyToken=null';$bu.mvid='230caa64-1cae-4f42-a86c-8f16b5faba9e';$bu.sha256=$u0311
Check 'baseline profile admits its own loader and Harmony 2.3.1.1 creator' {
 $scope=Assert-KmcBaseGameNativeInventory $request $baseline $baselineDeps -PassThru -LoaderProfileId 'umm-0.31.1'
 if($scope.inMemoryAssemblies[0].creatorSha256-cne$h2311-or$scope.inMemoryAssemblies[0].loaderProfile-cne'umm-0.31.1'){throw 'Baseline creator identity was not the selected profile.'}
}
Reject 'baseline observations under the default owner profile' {Assert-KmcBaseGameNativeInventory $request $baseline $baselineDeps}
Reject 'owner observations under the baseline profile' {Assert-KmcBaseGameNativeInventory $request $exact $pinned -LoaderProfileId 'umm-0.31.1'}
$mixed=Copy-TestValue $exact;$mixedDeps=Copy-TestValue $pinned
($mixedDeps.files|Where-Object relativePath -CEQ $harmonyRelative).sha256=$h2311
$mh=$mixed.observations.loadedAssemblies|Where-Object name -CEQ '0Harmony';$mh.fullName='0Harmony, Version=2.3.1.1, Culture=neutral, PublicKeyToken=null';$mh.mvid='6c906b4f-1de4-40f3-a86c-b0ebb3f48ea6';$mh.sha256=$h2311
Reject 'owner UMM with the baseline Harmony creator (owner profile)' {Assert-KmcBaseGameNativeInventory $request $mixed $mixedDeps}
Reject 'owner UMM with the baseline Harmony creator (baseline profile)' {Assert-KmcBaseGameNativeInventory $request $mixed $mixedDeps -LoaderProfileId 'umm-0.31.1'}
Reject 'profile without a runtime record' {Assert-KmcBaseGameNativeInventory $request $exact $pinned -LoaderProfileId 'umm-0.33.2'}
# A selected profile verifies the loader stack even when neither the native-cache nor the shared-state observation
# appears (the candidate loaded from its staged path; no HarmonySharedState).
$plain=Copy-TestValue $exact;$plainDeps=Copy-TestValue $pinned
$plain.observations.loadedAssemblies=@($plain.observations.loadedAssemblies|Where-Object name -CNE 'HarmonySharedState')
($plain.observations.loadedAssemblies|Where-Object name -CEQ 'KingmakerMountedCombat').location=(Join-Path $plainDeps.modsRoot 'KingmakerMountedCombat\KingmakerMountedCombat.dll')
Check 'owner profile verifies its loader stack without cache or shared-state rows' {Assert-KmcBaseGameNativeInventory $request $plain $plainDeps -LoaderProfileId 'umm-0.33.0'}
$plainMixed=Copy-TestValue $plain;$plainMixedDeps=Copy-TestValue $plainDeps
($plainMixedDeps.files|Where-Object relativePath -CEQ $harmonyRelative).sha256=$h2311
$pmh=$plainMixed.observations.loadedAssemblies|Where-Object name -CEQ '0Harmony';$pmh.fullName='0Harmony, Version=2.3.1.1, Culture=neutral, PublicKeyToken=null';$pmh.mvid='6c906b4f-1de4-40f3-a86c-b0ebb3f48ea6';$pmh.sha256=$h2311
Reject 'mixed UMM/Harmony without cache or shared state (owner profile)' {Assert-KmcBaseGameNativeInventory $request $plainMixed $plainMixedDeps -LoaderProfileId 'umm-0.33.0'}
Reject 'mixed UMM/Harmony without cache or shared state (baseline profile)' {Assert-KmcBaseGameNativeInventory $request $plainMixed $plainMixedDeps -LoaderProfileId 'umm-0.31.1'}
$plainBaseline=Copy-TestValue $baseline;$plainBaselineDeps=Copy-TestValue $baselineDeps
$plainBaseline.observations.loadedAssemblies=@($plainBaseline.observations.loadedAssemblies|Where-Object name -CNE 'HarmonySharedState')
($plainBaseline.observations.loadedAssemblies|Where-Object name -CEQ 'KingmakerMountedCombat').location=(Join-Path $plainBaselineDeps.modsRoot 'KingmakerMountedCombat\KingmakerMountedCombat.dll')
Check 'baseline profile verifies its loader stack without cache or shared-state rows' {Assert-KmcBaseGameNativeInventory $request $plainBaseline $plainBaselineDeps -LoaderProfileId 'umm-0.31.1'}
$plainNoHarmony=Copy-TestValue $plain;$plainNoHarmony.observations.loadedAssemblies=@($plainNoHarmony.observations.loadedAssemblies|Where-Object name -CNE '0Harmony')
Reject 'selected profile with no observed Harmony 2' {Assert-KmcBaseGameNativeInventory $request $plainNoHarmony $plainDeps -LoaderProfileId 'umm-0.33.0'}
# The launcher measures the installed loader. Small stand-in assemblies are enough: identity is what is measured.
$loaderFixtures=Join-Path $OutputDirectory 'installed-loaders'
function New-InstalledLoader([string]$Name,[string]$Umm,[string]$Harmony2,[string]$UmmName='UnityModManager') {
 $game=Join-Path $loaderFixtures $Name;$folder=Join-Path $game 'Kingmaker_Data\Managed\UnityModManager';[void][IO.Directory]::CreateDirectory($folder)
 foreach($part in @(@($UmmName,$Umm,'UnityModManager.dll'),@('0Harmony',$Harmony2,'0Harmony.dll'))){
  $built=Join-Path $game ($part[0]+'.dll')
  Add-Type -OutputAssembly $built -TypeDefinition ('[assembly: System.Reflection.AssemblyVersion("'+$part[1]+'")] public class Loader'+[Guid]::NewGuid().ToString('N')+' {}')
  Move-Item -LiteralPath $built -Destination (Join-Path $folder $part[2])
 }
 return $game
}
$newer=New-InstalledLoader 'newer' '0.99.7.0' '2.9.0.0'
$measured=Get-KmcInstalledLoaderProfile $newer $RepositoryRoot
Check 'a loader version nobody listed is admitted and measured exactly' {
 $file=Join-Path $newer 'Kingmaker_Data\Managed\UnityModManager\UnityModManager.dll'
 if($measured.Id-cne'measured-0.99.7.0'-or$measured.UmmVersion-cne'0.99.7.0'-or$measured.UmmFullName-cne'UnityModManager, Version=0.99.7.0, Culture=neutral, PublicKeyToken=null'-or
  $measured.UmmSha256-cne(Get-KmcSha256 $file)-or$measured.Harmony2FullName-cne'0Harmony, Version=2.9.0.0, Culture=neutral, PublicKeyToken=null'-or
  $measured.UmmMvid-cnotmatch'^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$'-or$measured.UmmMvid-ceq$measured.Harmony2Mvid){throw 'The measured identity is not the installed files.'}
}
$minimum=[string](Get-Content -LiteralPath (Join-Path $RepositoryRoot 'Info.json') -Raw|ConvertFrom-Json).ManagerVersion
Check 'the declared minimum itself is admitted' {if((Get-KmcInstalledLoaderProfile (New-InstalledLoader 'minimum' ($minimum+'.0') '2.3.1.1') $RepositoryRoot).UmmVersion-cne($minimum+'.0')){throw 'Another version was measured.'}}
Reject 'a loader older than the declared minimum' {Get-KmcInstalledLoaderProfile (New-InstalledLoader 'older' '0.28.2.0' '2.3.1.1') $RepositoryRoot}
Reject 'another assembly in the place of Unity Mod Manager' {Get-KmcInstalledLoaderProfile (New-InstalledLoader 'impostor' '0.99.7.0' '2.9.0.0' 'SomethingElse') $RepositoryRoot}
Reject 'a loader without its Harmony 2' {$g=New-InstalledLoader 'no-harmony' '0.99.6.0' '2.9.0.0';Remove-Item -LiteralPath (Join-Path $g 'Kingmaker_Data\Managed\UnityModManager\0Harmony.dll');Get-KmcInstalledLoaderProfile $g $RepositoryRoot}

# What the game reports must be the measured files, whatever their version.
$own=Copy-TestValue $exact;$ownDeps=Copy-TestValue $pinned
($ownDeps.files|Where-Object relativePath -CEQ $harmonyRelative).sha256=$measured.Harmony2Sha256;($ownDeps.files|Where-Object relativePath -CEQ $ummRelative).sha256=$measured.UmmSha256
$oh=$own.observations.loadedAssemblies|Where-Object name -CEQ '0Harmony';$oh.fullName=$measured.Harmony2FullName;$oh.mvid=$measured.Harmony2Mvid;$oh.sha256=$measured.Harmony2Sha256
$ou=$own.observations.loadedAssemblies|Where-Object name -CEQ 'UnityModManager';$ou.fullName=$measured.UmmFullName;$ou.mvid=$measured.UmmMvid;$ou.sha256=$measured.UmmSha256
Check 'a game that loaded the measured loader is accepted and labelled with it' {
 $scope=Assert-KmcBaseGameNativeInventory $request $own $ownDeps -PassThru -LoaderProfile $measured
 if($scope.inMemoryAssemblies[0].loaderProfile-cne'measured-0.99.7.0'-or$scope.inMemoryAssemblies[0].creatorSha256-cne$measured.Harmony2Sha256){throw 'The evidence does not name the measured loader.'}
}
Reject 'a game that loaded a reviewed loader other than the measured one' {Assert-KmcBaseGameNativeInventory $request $exact $pinned -LoaderProfile $measured}
Reject 'the measured loader judged as the reviewed default' {Assert-KmcBaseGameNativeInventory $request $own $ownDeps}
foreach($part in @('UnityModManager','0Harmony')){foreach($field in @('fullName','mvid','sha256')){
 Reject ('a game reporting another '+$part+' '+$field+' than measured') {$v=Copy-TestValue $own;$row=$v.observations.loadedAssemblies|Where-Object name -CEQ $part
  $row.$field=($exact.observations.loadedAssemblies|Where-Object name -CEQ $part).$field;Assert-KmcBaseGameNativeInventory $request $v $ownDeps -LoaderProfile $measured}
}}
Reject 'a loader changed on disk after it was measured' {Assert-KmcBaseGameNativeInventory $request $own $pinned -LoaderProfile $measured}
Reject 'a named and a measured profile together' {Assert-KmcBaseGameNativeInventory $request $own $ownDeps -LoaderProfileId 'umm-0.33.0' -LoaderProfile $measured}

# Later readers judge an earlier run against the loader its own receipt recorded.
Check 'an earlier run is judged against the loader it recorded' {
 $record=[pscustomobject]@{id=$measured.Id;ummVersion=$measured.UmmVersion;umm=$measured.UmmFullName;ummMvid=$measured.UmmMvid;ummSha256=$measured.UmmSha256;harmony2=$measured.Harmony2FullName;harmony2Mvid=$measured.Harmony2Mvid;harmony2Sha256=$measured.Harmony2Sha256}
 $back=Get-KmcAdmittedLoaderProfile (Copy-TestValue ([pscustomobject]@{runtimeLoaderProfile=$record}))
 if(($back|ConvertTo-Json -Compress)-cne($measured|ConvertTo-Json -Compress)){throw 'The recorded loader did not survive the receipt.'}
 if((Get-KmcAdmittedLoaderProfile ([pscustomobject]@{runtimeLoaderProfile=[pscustomobject]@{id='umm-0.31.1'}})).UmmSha256-cne$u0311){throw 'An older receipt lost its reviewed profile.'}
 if((Get-KmcAdmittedLoaderProfile ([pscustomobject]@{runId='x'})).Id-cne'umm-0.33.0'){throw 'A receipt without a loader record changed meaning.'}
}
Check 'launcher parameter contract keeps Scenario as the first positional parameter and offers no loader selection' {
 $launcherPath=Join-Path $RepositoryRoot 'scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1'
 $parameters=(Get-Command -Name $launcherPath -CommandType ExternalScript).Parameters
 if($parameters.ContainsKey('RuntimeLoaderProfileId')-or$parameters.ContainsKey('RuntimeLoaderProfile')){throw 'The launcher still offers a runtime loader profile selection.'}
 $positional=@($parameters.Values|ForEach-Object{$p=$_;$p.ParameterSets.Values|Where-Object{$_.Position-ge0}|ForEach-Object{[pscustomobject]@{Name=$p.Name;Position=$_.Position}}}|Sort-Object Position)
 if($positional.Count-eq0-or$positional[0].Name-cne'Scenario'-or$positional[0].Position-ne0){throw ('First positional parameter is '+$(if($positional.Count){$positional[0].Name+' at '+$positional[0].Position}else{'none'}))}
}
Check 'launcher carries the measured loader to the inventory, the result reader and the run evidence' {
 $launcher=[IO.File]::ReadAllText((Join-Path $RepositoryRoot 'scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1'))
 foreach($needle in @('$runtimeLoaderProfile=Get-KmcInstalledLoaderProfile ','-LoaderProfile $runtimeLoaderProfile','-RuntimeLoaderProfile $runtimeLoaderProfile','runtimeLoaderProfile=$runtimeLoaderRecord}',"        runtimeLoaderProfile=`$runtimeLoaderRecord")){
  if($launcher.IndexOf($needle)-lt0){throw ('Launcher does not carry the profile: '+$needle)}
 }
 if($launcher.IndexOf('$runtimeLoaderProfile=Get-KmcInstalledLoaderProfile')-gt$launcher.IndexOf('Get-KmcMeasuredPackage -PackagePath $PackagePath')){throw 'The profile is not resolved before package admission.'}
}
Check 'launcher admits base-game dependencies against the measured loader before staging' {
 $launcher=[IO.File]::ReadAllText((Join-Path $RepositoryRoot 'scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1'))
 $admit=$launcher.IndexOf('Get-KmcBaseGameDependencies -GameRoot ([string]$intake.requestedLayout.kingmakerInstallDir) -Fingerprint $fingerprint -RuntimeLoaderProfile $runtimeLoaderProfile')
 $stage=$launcher.IndexOf('Enter-KmcModsTransaction -Lock')
 if($admit-lt0-or$stage-lt0-or$admit-gt$stage-or$launcher.IndexOf('$runtimeLoaderProfile=Get-KmcInstalledLoaderProfile')-gt$admit){throw 'Dependency admission against the measured loader does not precede staging.'}
}
Check 'exact pinned Harmony memory identity and UMM candidate cache' {
 $scope=Assert-KmcBaseGameNativeInventory $request $exact $pinned -PassThru
 if($scope.fileBackedAssemblyCount-ne5-or$scope.inMemoryAssemblyCount-ne1-or$scope.dynamicAssemblyCount-ne0-or
  $scope.kmcLoadedFromNativeCache-ne$true-or$scope.inMemoryAssemblyCreationObserved-ne$false-or$scope.inMemoryAssemblyContentCertified-ne$false-or
  $scope.inMemoryAssemblies[0].identityShapeVerified-ne$true-or$scope.inMemoryAssemblies[0].creationObserved-ne$false-or$scope.inMemoryAssemblies[0].contentCertified-ne$false-or$scope.completeStockAssemblyAllowlistProven-ne$false){throw 'In-memory or cache evidence was mislabeled as byte-backed/native creation proof.'}
}

# The build baseline and runtime identity are distinct: a cache observation must match the selected runtime,
# including its separately captured dependency receipt. No older/newer version or mixed identity is substituted.
foreach($old in @(
 @('0.31.1.0','230caa64-1cae-4f42-a86c-8f16b5faba9e','2e038ff23ab01d538dfef792096e1f5c04802d1edac3660db20d0d54c167c2c4'),
 @('0.33.2.0','914c93ba-b0bd-409f-9d38-84e575289dc2','f6f7e18aff88910b01d23e3ce0829f3b4188c6784b0fcea56f9b3af8aa14d0a9'))){
 Reject ('another reviewed loader '+$old[0]+' cannot stand in for selected runtime 0.33.0') {
  $v=Copy-TestValue $exact;$deps=Copy-TestValue $pinned
  $row=$v.observations.loadedAssemblies|Where-Object name -CEQ 'UnityModManager'
  $row.fullName='UnityModManager, Version='+$old[0]+', Culture=neutral, PublicKeyToken=null';$row.mvid=$old[1];$row.sha256=$old[2]
  ($deps.files|Where-Object relativePath -CEQ $ummRelative).sha256=$old[2]
  Assert-KmcBaseGameNativeInventory $request $v $deps
 }
 foreach($field in @('fullName','mvid','sha256')){
  Reject ('mixed selected runtime and '+$old[0]+' '+$field) {
   $v=Copy-TestValue $exact;$row=$v.observations.loadedAssemblies|Where-Object name -CEQ 'UnityModManager'
   $row.$field=if($field-ceq'fullName'){'UnityModManager, Version='+$old[0]+', Culture=neutral, PublicKeyToken=null'}elseif($field-ceq'mvid'){$old[1]}else{$old[2]}
   Assert-KmcBaseGameNativeInventory $request $v $pinned
  }
 }
}

foreach($suffix in @('0','65535')){Check ('native UInt16 cache suffix '+$suffix) {$v=Copy-TestValue $exact;($v.observations.loadedAssemblies|Where-Object name -CEQ 'KingmakerMountedCombat').location=(Join-Path $pinned.modsRoot ('KingmakerMountedCombat/KingmakerMountedCombat.dll.'+$suffix+'.cache'));Assert-KmcBaseGameNativeInventory $request $v $pinned}}
$memoryMutations=@(
 @('memory unknown name',{param($m)$m.name='UnknownMemory'}),@('memory version',{param($m)$m.fullName=$m.fullName.Replace('0.0.0.0','1.0.0.0')}),
 @('memory public key',{param($m)$m.fullName=$m.fullName.Replace('PublicKeyToken=null','PublicKeyToken=0000000000000000')}),@('memory dynamic flag',{param($m)$m.dynamic=$true}),
 @('memory null location',{param($m)$m.location=$null}),@('memory whitespace location',{param($m)$m.location=' '}),@('memory relative location',{param($m)$m.location='HarmonySharedState.dll'}),
 @('memory claimed hash',{param($m)$m.sha256='9'*64}),@('memory empty hash string',{param($m)$m.sha256=''}),@('memory missing MVID',{param($m)$m.mvid=$null}),
 @('memory zero MVID',{param($m)$m.mvid='00000000-0000-0000-0000-000000000000'}),@('memory MVID case',{param($m)$m.mvid=$m.mvid.ToUpperInvariant()}),
 @('memory MVID aliases candidate',{param($m)$m.mvid=$request.dllMvid}),@('memory extra observation field',{param($m)$m|Add-Member observedBy 'unproven'})
)
foreach($case in $memoryMutations){$v=Copy-TestValue $exact;& $case[1] ($v.observations.loadedAssemblies|Where-Object name -CEQ 'HarmonySharedState');Reject $case[0] {Assert-KmcBaseGameNativeInventory $request $v $pinned}}
Reject 'duplicate known memory module' {$v=Copy-TestValue $exact;$v.observations.loadedAssemblies+=Copy-TestValue ($v.observations.loadedAssemblies|Where-Object name -CEQ 'HarmonySharedState');Assert-KmcBaseGameNativeInventory $request $v $pinned}
foreach($creator in @('0Harmony','UnityModManager')){
 foreach($field in @('name','fullName','mvid','sha256','location')){$v=Copy-TestValue $exact;$row=$v.observations.loadedAssemblies|Where-Object name -CEQ $creator;$row.$field='changed';Reject ($creator+' creator '+$field) {Assert-KmcBaseGameNativeInventory $request $v $pinned}}
 foreach($field in @('name','fullName','mvid','sha256')){$v=Copy-TestValue $exact;$row=$v.observations.loadedAssemblies|Where-Object name -CEQ $creator;$row.$field=@($row.$field);Reject ($creator+' creator singleton array '+$field) {Assert-KmcBaseGameNativeInventory $request $v $pinned}}
 Reject ($creator+' missing creator') {$v=Copy-TestValue $exact;$v.observations.loadedAssemblies=@($v.observations.loadedAssemblies|Where-Object name -CNE $creator);Assert-KmcBaseGameNativeInventory $request $v $pinned}
 Reject ($creator+' duplicate creator') {$v=Copy-TestValue $exact;$v.observations.loadedAssemblies+=Copy-TestValue ($v.observations.loadedAssemblies|Where-Object name -CEQ $creator);Assert-KmcBaseGameNativeInventory $request $v $pinned}
 $relative=if($creator-ceq'0Harmony'){$harmonyRelative}else{$ummRelative}
 Reject ($creator+' missing dependency role') {$deps=Copy-TestValue $pinned;$deps.files=@($deps.files|Where-Object relativePath -CNE $relative);Assert-KmcBaseGameNativeInventory $request $exact $deps}
 Reject ($creator+' changed dependency bytes') {$deps=Copy-TestValue $pinned;($deps.files|Where-Object relativePath -CEQ $relative).sha256='9'*64;Assert-KmcBaseGameNativeInventory $request $exact $deps}
 Reject ($creator+' duplicate dependency role') {$deps=Copy-TestValue $pinned;$deps.files+=Copy-TestValue ($deps.files|Where-Object relativePath -CEQ $relative);Assert-KmcBaseGameNativeInventory $request $exact $deps}
 foreach($field in @('relativePath','sha256')){Reject ($creator+' dependency singleton array '+$field) {$deps=Copy-TestValue $pinned;$row=$deps.files|Where-Object relativePath -CEQ $relative;$row.$field=@($row.$field);Assert-KmcBaseGameNativeInventory $request $exact $deps}}
}
foreach($suffix in @('-1','65536','0001','1.0','1e2','x','1.cache.pdb')){Reject ('invalid native cache suffix '+$suffix) {$v=Copy-TestValue $exact;($v.observations.loadedAssemblies|Where-Object name -CEQ 'KingmakerMountedCombat').location=(Join-Path $pinned.modsRoot ('KingmakerMountedCombat/KingmakerMountedCombat.dll.'+$suffix+'.cache'));Assert-KmcBaseGameNativeInventory $request $v $pinned}}
foreach($field in @('sha256','mvid')){Reject ('cache foreign candidate '+$field) {$v=Copy-TestValue $exact;($v.observations.loadedAssemblies|Where-Object name -CEQ 'KingmakerMountedCombat').$field=if($field-ceq'sha256'){'9'*64}else{'99999999-9999-4999-8999-999999999999'};Assert-KmcBaseGameNativeInventory $request $v $pinned}}
Reject 'cache outside exact candidate directory' {$v=Copy-TestValue $exact;($v.observations.loadedAssemblies|Where-Object name -CEQ 'KingmakerMountedCombat').location=(Join-Path $pinned.modsRoot 'Foreign/KingmakerMountedCombat.dll.51087.cache');Assert-KmcBaseGameNativeInventory $request $v $pinned}
$syntax=$null;$tokens=$null;[void][Management.Automation.Language.Parser]::ParseFile($ReaderPath,[ref]$tokens,[ref]$syntax);Check 'reader parses' {if($syntax.Count){throw ($syntax|Out-String)}}
$receipt=@{status='PASS';pass=$passed;fail=0;reader=@{path=$ReaderPath;sha256=(Get-FileHash -LiteralPath $ReaderPath).Hash.ToLowerInvariant()};cases=@($rows.ToArray());nativeProof=$false;gameplayProof=$false}
[IO.File]::WriteAllText((Join-Path $OutputDirectory 'receipt.json'),($receipt|ConvertTo-Json -Depth 20),[Text.UTF8Encoding]::new($false));Write-Host ('LOADER CONTRACT PASS '+$passed+' FAIL 0')
