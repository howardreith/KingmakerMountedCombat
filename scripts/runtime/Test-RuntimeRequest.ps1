[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$RequestPath,
    [string]$PackageManifestPath
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'CavalierStrikeAttempts.ps1')
. (Join-Path $PSScriptRoot 'CavalierPlan.ps1')

function Assert-NoDuplicateJsonObjectProperties {
    param([Parameter(Mandatory = $true)][string]$Path, [Parameter(Mandatory = $true)][string]$Description)
    Add-Type -AssemblyName System.Runtime.Serialization
    $reader = $null
    try {
        $reader = [Runtime.Serialization.Json.JsonReaderWriterFactory]::CreateJsonReader(
            [IO.File]::ReadAllBytes([IO.Path]::GetFullPath($Path)),
            [Xml.XmlDictionaryReaderQuotas]::Max)
        # One streaming pass (a name set per open object, no DOM, no recursion); same objects and names as the DOM walk.
        $names = New-Object 'System.Collections.Generic.Stack[System.Collections.Generic.HashSet[string]]'
        $objects = New-Object 'System.Collections.Generic.Stack[bool]'
        $locations = New-Object 'System.Collections.Generic.Stack[string]'
        while ($reader.Read()) {
            if ($reader.NodeType -eq [Xml.XmlNodeType]::Element) {
                $item = $reader.GetAttribute('item')
                $name = if ($reader.LocalName -ceq 'item' -and $null -ne $item) { [string]$item } else { [string]$reader.LocalName }
                $location = if ($locations.Count -eq 0) { '$' } else { $locations.Peek() + '/' + $reader.LocalName }
                if ($objects.Count -gt 0 -and $objects.Peek() -and -not $names.Peek().Add($name)) { throw "$Description contains duplicate JSON property '$name' at $($locations.Peek())." }
                if (-not $reader.IsEmptyElement) {
                    $objects.Push(([string]$reader.GetAttribute('type')) -ceq 'object')
                    $names.Push([Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal))
                    $locations.Push($location)
                }
            }
            elseif ($reader.NodeType -eq [Xml.XmlNodeType]::EndElement) {
                [void]$objects.Pop(); [void]$names.Pop(); [void]$locations.Pop()
            }
        }
    }
    finally { if ($null -ne $reader) { $reader.Dispose() } }
}

function Test-JsonInteger($Value) {
    return $Value -is [byte] -or $Value -is [sbyte] -or $Value -is [int16] -or $Value -is [uint16] -or
        $Value -is [int32] -or $Value -is [uint32] -or $Value -is [int64] -or $Value -is [uint64]
}

function Assert-RuntimeSaveDescriptor {
    param($Descriptor, [string]$Kind)
    Assert-KmcExactProperties $Descriptor @('internalName','fileName','sha256','length','lastWriteTimeUtcTicks','gameId','gameName','area') "runtime $Kind descriptor"
    $expectedName = if ($Kind -ceq 'baseline') { 'KMC_AUTOMATION_BASELINE' } else { 'KMC_AUTOMATION_WORKING' }
    $escapedName = [Regex]::Escape($expectedName)
    if ([string]$Descriptor.internalName -cne $expectedName) { throw "Runtime $Kind internal name is not exact." }
    if ([string]$Descriptor.fileName -cnotmatch "^Manual_[0-9]+_$escapedName\.zks$") { throw "Runtime $Kind filename is not a canonical fixture leaf." }
    if ([string]$Descriptor.sha256 -cnotmatch '^[0-9a-f]{64}$') { throw "Runtime $Kind SHA-256 is invalid." }
    if (-not (Test-JsonInteger $Descriptor.length) -or [long]$Descriptor.length -le 0) { throw "Runtime $Kind length is invalid." }
    if (-not (Test-JsonInteger $Descriptor.lastWriteTimeUtcTicks) -or [long]$Descriptor.lastWriteTimeUtcTicks -le 0 -or [long]$Descriptor.lastWriteTimeUtcTicks -gt [DateTime]::MaxValue.Ticks) { throw "Runtime $Kind timestamp ticks are invalid." }
    $parsedGameId = [Guid]::Empty
    if (-not [Guid]::TryParse([string]$Descriptor.gameId, [ref]$parsedGameId)) { throw "Runtime $Kind GameId is invalid." }
    if ([string]::IsNullOrWhiteSpace([string]$Descriptor.gameName)) { throw "Runtime $Kind GameName is empty." }
    if ([string]$Descriptor.area -cnotmatch '^[0-9a-f]{32}$') { throw "Runtime $Kind Area is not an exact lowercase blueprint GUID." }
}

function Assert-RuntimeFixture {
    param($Fixture, [Parameter(Mandatory = $true)][string]$Scenario)
    Assert-KmcExactProperties $Fixture @('baseline','working','writeAuthorization') 'runtime fixture'
    Assert-RuntimeSaveDescriptor $Fixture.baseline 'baseline'
    Assert-RuntimeSaveDescriptor $Fixture.working 'working'
    if ([string]::Equals([string]$Fixture.baseline.fileName, [string]$Fixture.working.fileName, [StringComparison]::OrdinalIgnoreCase)) { throw 'Runtime fixture leaves are not distinct.' }
    foreach ($name in @('gameId','gameName','area')) {
        if ([string]$Fixture.baseline.$name -cne [string]$Fixture.working.$name) { throw "Runtime fixture raw $name values do not match exactly." }
    }
    $authorization = $Fixture.writeAuthorization
    Assert-KmcExactProperties $authorization @('mode','allowedInternalName','allowedFileName','baselineImmutable') 'runtime fixture write authorization'
    if ($Scenario -ceq 'manual-visual-review') {
        if ([string]$authorization.mode -cne 'read-only' -or
            $null -ne $authorization.allowedInternalName -or
            $null -ne $authorization.allowedFileName -or
            $authorization.baselineImmutable -ne $true) {
            throw 'Manual review fixture is not exact read-only authorization.'
        }
    }
    elseif ([string]$authorization.mode -cne 'working-only' -or
        [string]$authorization.allowedInternalName -cne 'KMC_AUTOMATION_WORKING' -or
        [string]$authorization.allowedFileName -cne [string]$Fixture.working.fileName -or
        $authorization.baselineImmutable -ne $true) {
        throw 'Automated runtime fixture does not authorize writes solely to the exact Working descriptor.'
    }
}

Assert-NoDuplicateJsonObjectProperties $RequestPath 'runtime request'
$request = Read-KmcJson $RequestPath
$hasWorkingObservation = @($request.PSObject.Properties.Name) -ccontains 'observeWorkingDeserialization'
$hasF11AllocationProbe = @($request.PSObject.Properties.Name) -ccontains 'f11AllocationProbe'
$hasOwnerStockRemoval = @($request.PSObject.Properties.Name) -ccontains 'ownerStockRemoval'
$hasEngineShapedSaveRoot = @($request.PSObject.Properties.Name) -ccontains 'engineShapedSaveRoot'
$hasUpgradeChain = @($request.PSObject.Properties.Name) -ccontains 'upgradeChain'
if($hasUpgradeChain -and ($request.upgradeChain -isnot [bool] -or $request.upgradeChain -ne $true -or $request.scenario -cne 'persistence-p05-load' -or
    -not(@($request.PSObject.Properties.Name) -ccontains 'persistenceCase') -or $request.persistenceCase -cnotin @('quick','manual'))){
    throw 'The upgrade chain is an explicit true opt-in for the P05 Quick cold load that resaves and the P05 Manual cold load of that resave.'
}
$hasFinalize2 = @($request.PSObject.Properties.Name) -ccontains 'finalize2Controls'
if($hasFinalize2 -and ($request.finalize2Controls -isnot [bool] -or $request.finalize2Controls -ne $true -or -not $hasUpgradeChain)){
    throw 'The F2 public-control chain is an explicit true opt-in beside the upgrade chain only.'
}
if($hasEngineShapedSaveRoot -and ($request.engineShapedSaveRoot -isnot [bool] -or $request.engineShapedSaveRoot -ne $true -or
    -not(Test-JsonInteger $request.schemaVersion) -or $request.schemaVersion -ne 2)) {
    throw 'The engine-shaped save root is an explicit true opt-in for save-backed isolated runs only.'
}
if($hasOwnerStockRemoval -and ($request.ownerStockRemoval -isnot [bool] -or $request.ownerStockRemoval -ne $true -or
    -not(($request.scenario -ceq 'persistence-p07-save' -and $request.persistenceCase -ceq 'prepare-removal') -or
         ($request.scenario -ceq 'persistence-p07-load' -and $request.persistenceCase -ceq 'removal-no-dll')))) {
    throw 'Owner stock removal is exclusive to its closed P07 producer and no-DLL cold consumer.'
}
if($hasWorkingObservation -and ($request.observeWorkingDeserialization -isnot [bool] -or
    $request.observeWorkingDeserialization -ne $true -or $request.scenario -isnot [string] -or
    $request.scenario -cne 'export-mounted-contracts' -or -not(Test-JsonInteger $request.schemaVersion) -or $request.schemaVersion -ne 2)) {
    throw 'Working observation requires one exact true Boolean in its schema-2 export request.'
}
if($hasF11AllocationProbe){
    if($request.schemaVersion-ne2-or$request.scenario-cne'chunk7-owned-two-pair-campaign'-or
        (Get-KmcChunk7SelectedScenario $request)-cne'chunk7-two-pair-exploration'){
        throw 'F11 native allocation observation is exclusive to inherited two-pair exploration.'
    }
    $f11=$request.f11AllocationProbe
    Assert-KmcExactProperties $f11 @('contract','baseGameOnly','path','sha256','loadedMonoPath','loadedMonoSha256') 'F11 native allocation selection'
    $expectedF11Path=Join-Path (Join-Path (Join-Path 'C:\Dev\KingmakerMountedCombatLab\runtime-staging' ([string]$request.runId)) 'f11-native-probe') 'KmcF11AllocationProbe.dll'
    $expectedMonoPath='C:\Program Files (x86)\Steam\steamapps\common\Pathfinder Kingmaker\MonoBleedingEdge\EmbedRuntime\mono-2.0-bdwgc.dll'
    if($f11.contract-cne'f11-native-allocation-v1'-or$f11.baseGameOnly-isnot[bool]-or-not$f11.baseGameOnly-or
        $f11.path-cne$expectedF11Path-or$f11.sha256-cne'fd7454205bc1b9be2e777f470b40559ed86c7c903dc9a338bd9cda41fab3c13d'-or
        $f11.loadedMonoPath-cne$expectedMonoPath-or$f11.loadedMonoSha256-cne'9dde653c0eda16e02441437e64faa058cda6c5c8c82a193b17895249b2099534'){
        throw 'F11 native selection differs from the reviewed run-owned helper or exact installed Mono.'
    }
    Assert-KmcNotReparsePoint $expectedF11Path 'F11 staged helper'; Assert-KmcNotHardLink $expectedF11Path 'F11 staged helper'
    if((Get-KmcSha256 $expectedF11Path)-cne$f11.sha256-or(Get-KmcSha256 $expectedMonoPath)-cne$f11.loadedMonoSha256){
        throw 'F11 staged helper or installed Mono bytes differ from the closed request.'
    }
    $isolationPath=Join-Path ([string]$request.evidenceRoot) 'base-game-isolation-admission.json'
    if(-not(Test-Path -LiteralPath $isolationPath -PathType Leaf)){throw 'F11 native selection lacks base-only transaction admission.'}
    $isolation=Read-KmcJson $isolationPath
    if($isolation.runId-cne$request.runId-or$isolation.stagingMode-cne'base-game-only-kmc'){
        throw 'F11 native selection does not match the base-only transaction.'
    }
}
Assert-KmcChunk7OrdinarySelection $request
Assert-KmcChunk7NativeBootstrapSelection $request
Assert-KmcChunk7AssistedColdInventorySelection $request
Assert-KmcChunk7AssistedFixtureSelection $request
Assert-KmcChunk7BootstrapInventorySelection $request
Assert-KmcChunk7AcquiredManualSelection $request
Assert-KmcChunk7SmallFixtureSelection $request
Assert-KmcChunk7StockMammothFixtureSelection $request
Assert-KmcChunk7ManualDerivedSelection $request
Assert-KmcChunk7CumulativeSelection $request
Assert-KmcChunk7OwnedPairsSelection $request
Assert-KmcChunk7ManualSeedSelection $request
Assert-KmcChunk7SmallSelection $request
Assert-KmcChunk7FieldSelection $request
Assert-KmcChunk7ProgressionSelection $request
$schemaVersion = [int]$request.schemaVersion
$commonRequired = @('schemaVersion','runId','scenario','branch','commit','productVersion','dllSha256','dllMvid','transactionToken','evidenceRoot')
if ($schemaVersion -eq 1) {
    Assert-KmcExactProperties $request @($commonRequired + @('saveAccessAllowed','saveName') + $(if ((Test-KmcPublicScenario ([string]$request.scenario)) -and -not (Test-KmcPublicScenario ([string]$request.scenario) 'Create') -or [string]$request.scenario -cin @('cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent')) { @('cavalierCold') } else { @() }) + $(if ([string]$request.scenario -ceq 'cavalier-plan') { @('cavalierPlan') } else { @() }) + $(if ([string]$request.scenario -ceq 'bearboar-cold') { @('bearBoarCold') } else { @() })) 'runtime request v1'
    # A native plan: the delivered plan and manifest are the tracked reviewed files, and they list this run.
    if ([string]$request.scenario -ceq 'cavalier-plan') { Assert-KmcCavalierPlanRequest $request }
}
elseif ($schemaVersion -eq 2) {
    $validation=$request.scenario-ceq'persistence-p06-load'
    $hasPersistenceCase=@($request.PSObject.Properties.Name)-ccontains'persistenceCase'
    if(Test-KmcChunk7NormalPlayerScenario $request.scenario){
        if($hasPersistenceCase){throw 'The normal-player control selects no persistence case.'}
        Assert-KmcChunk7NormalPlayerDescriptor $request
    }elseif(Test-KmcChunk7OwnedPairsScenario $request.scenario){
        Assert-KmcChunk7OwnedPairsDescriptor $request
        Assert-KmcChunk7RepeatedWorldRequest $request
    }elseif(Test-KmcChunk7AcquiredManualScenario $request.scenario){
        if($hasPersistenceCase){throw 'Acquired Manual selects no foreign persistence case.'}
        Assert-KmcChunk7AcquiredManualDescriptor $request
    }elseif(Test-KmcChunk7ManualDerivedScenario $request.scenario){
        if($hasPersistenceCase){throw 'Manual-derived acquisition selects no foreign persistence case.'}
        Assert-KmcChunk7ManualDerivedDescriptor $request
    }elseif(Test-KmcChunk7CumulativeScenario $request.scenario){
        if($hasPersistenceCase){throw 'Manual-derived acquisition selects no foreign persistence case.'}
        Assert-KmcChunk7CumulativeDescriptor $request
    }elseif(Test-KmcChunk7ManualSeedScenario $request.scenario){
        if($hasPersistenceCase){throw 'Manual seed selects no foreign persistence case.'}
        Assert-KmcChunk7ManualSeedDescriptor $request
    }elseif(Test-KmcChunk7AssistedColdInventoryScenario $request.scenario){
        if($hasPersistenceCase){throw 'Assisted cold inventory selects no persistence case.'}
        Assert-KmcChunk7AssistedColdInventoryDescriptor $request
    }elseif(Test-KmcChunk7BootstrapInventoryScenario $request.scenario){
        if($hasPersistenceCase){throw 'Bootstrap cold inventory selects no persistence case.'}
        Assert-KmcChunk7BootstrapInventoryDescriptor $request
    }elseif(Test-KmcChunk7SmallScenario $request.scenario){
        if($hasPersistenceCase){throw 'Small calibration selects no native save or persistence case.'}
        Assert-KmcChunk7SmallLoadDescriptor $request
    }
    elseif(Test-KmcChunk7ProgressionScenario $request.scenario){
        if($hasPersistenceCase){throw 'Progression requires its own exact case family.'}
        Assert-KmcChunk7ProgressionLoadDescriptor $request
    }elseif(Test-KmcChunk7FieldScenario $request.scenario){
        if($hasPersistenceCase){throw 'Field admission has no persistence case or native write selection.'}
        Assert-KmcChunk7FieldLoadDescriptor $request
    }elseif(Test-KmcChunk7PersistenceScenario $request.scenario){
        if(-not$hasPersistenceCase-or$request.persistenceCase-cnotin(Get-KmcChunk7PersistenceCases)){throw 'Chunk 7 requires an exact declared native persistence case.'}
        if(Test-KmcOwnedSchema1Case $request.persistenceCase){throw 'Owned schema-1 fixture cases require their separate inherited family.'}
        if($request.persistenceCase-cin@('owner-seed-manticore-fixture-manual','owner-seed-tomb-door-fixture-manual','owner-seed-thorn-river-door-fixture-manual')){throw 'Area fixture preparation requires its separate source-only inherited family.'}
        if(Test-KmcChunk7CapitalCase $request.persistenceCase){throw 'Capital arrival requires its separate owned cold persistence-load family.'}
        Assert-KmcChunk7AreaTarget $request
        Assert-KmcChunk7RepeatedWorldRequest $request
        if($request.persistenceCase-ceq'legacy-schema1-resave-manual'){Assert-KmcChunk7Schema1Request $request}
        if($request.scenario-ceq'chunk7-persistence-load'){Assert-KmcChunk7PersistenceLoadDescriptor $request}
    }elseif($request.scenario-cin @('persistence-p07-save','persistence-p07-load')){
        if(-not$hasPersistenceCase-or$request.persistenceCase-cnotin @('area-dungeon-entry','area-dungeon-entry-auto','timeout','cancel-wait','locked-replace','serialization-cancel','serialization-cancel-output','disable-reenable','campaign-b','prepare-removal','disable-during-load','mounted-charge-area','mounted-charge-session','mounted-charge-disable','mounted-charge-removal','absent-kmc','removal-no-dll','mounted-charge-removal-no-dll','rider-death','mount-death','rider-size-change','area-reload','area-cross-entry','area-cross-exit','area-cross-entry-auto','area-cross-exit-auto')){throw 'P07 requires its exact owned recovery case.'}
        if($request.persistenceCase-cin @('prepare-removal','disable-during-load','mounted-charge-area','mounted-charge-session','mounted-charge-disable','mounted-charge-removal')-and$request.scenario-cne'persistence-p07-save'){throw 'A removal or disable-during-load case is save-only.'}
        if($request.persistenceCase-cin @('absent-kmc','removal-no-dll','mounted-charge-removal-no-dll')-and$request.scenario-cne'persistence-p07-load'){throw 'The integration-absent and no-DLL cases are cold-load only.'}
    }elseif($validation){
        if(-not$hasPersistenceCase-or$request.persistenceCase-cnotin @('legacy','schema1','future','malformed','profile','campaign','foreign-header-campaign','missing-rider','missing-mount','mismatched-profile','policy','combat-missing','combat-ai','failed-area-load')){throw 'P06 requires its exact validation variant.'}
    }elseif($request.scenario-cin @('persistence-p05-save','persistence-p05-load')){
        $slotCases=if($request.scenario-ceq'persistence-p05-load'){@('manual','quick','auto','manual-renamed','alternating','queued')}else{@('manual','quick','auto','alternating','queued')}
        if(-not$hasPersistenceCase-or$request.persistenceCase-cnotin $slotCases){throw 'P05 requires its exact native slot category.'}
    }elseif($request.scenario-cin @('persistence-p04-save','persistence-p04-load')){
        if(-not$hasPersistenceCase-or$request.persistenceCase-cnotin @('unmounted-spent','mounted-spent','unmounted-attack','mounted-attack','unmounted-projectile','mounted-projectile','unmounted-approach','mounted-approach','unmounted-casting','mounted-casting','mounted-casting-items','combat-mount-rt','combat-dismount-rt','mounted-charge-pending','mounted-charge-settled','mounted-charge-cancelled','mounted-charge-failed','mounted-charge-drained','combat-mount-routes','combat-mount-unsettled-save','combat-mount-area-reload','pending-mount-area')){throw 'P04 requires its exact native RT checkpoint.'}
    }elseif($request.scenario-cin @('persistence-p03-save','persistence-p03-load')){
        if(-not$hasPersistenceCase-or$request.persistenceCase-cnotin @('step','conversion','round-effect','reaction','condition','condition-preparing','suspended')){throw 'P03 requires its exact native commitment case.'}
    }elseif($hasPersistenceCase-and($request.scenario-cnotin @('persistence-p02-save','persistence-p02-load')-or
        $request.persistenceCase-cnotin @('partial-movement','rider-spent','between-partner-orders','exhausted','explicit-end','combat-mount-tb','casting-items'))){throw 'Persistence case is outside the exact P02 checkpoint contract.'}
    $alternating=$request.scenario-ceq'persistence-p05-load'-and$hasPersistenceCase-and$request.persistenceCase-ceq'alternating'
    # F2: the upgrade consumer also opens the producer's removed-control Manual.
    $f2Consumer=$hasFinalize2-and$request.scenario-ceq'persistence-p05-load'-and$hasPersistenceCase-and$request.persistenceCase-ceq'manual'
    $crossArea=$hasPersistenceCase-and$request.persistenceCase-cin @('area-cross-entry','area-cross-exit','area-cross-entry-auto','area-cross-exit-auto')
    # F4: the real dungeon entrance on the Working fixture floor, through the pinned roguelike hub, save-only.
    $dungeonEntry=$hasPersistenceCase-and$request.persistenceCase-ceq'area-dungeon-entry'
    $chunk7Area=(Test-KmcChunk7PersistenceScenario (Get-KmcChunk7SelectedScenario $request))-and$hasPersistenceCase-and$request.persistenceCase-ceq'multi-area-autosave'
    $capitalArea=(Test-KmcChunk7OwnedPairsScenario $request.scenario)-and$hasPersistenceCase-and(Test-KmcChunk7CapitalArrivalCase $request.persistenceCase)
    $transitionAuto=$hasPersistenceCase-and$request.persistenceCase-cin @('area-cross-entry-auto','area-cross-exit-auto','area-dungeon-entry-auto')
    # F4: the read-only cold load of the dungeon entry's after-entry Auto, on the floor it committed in.
    $dungeonEntryAuto=$hasPersistenceCase-and$request.persistenceCase-ceq'area-dungeon-entry-auto'
    if($hasPersistenceCase-and(Test-KmcOwnedSchema1Case $request.persistenceCase)){Assert-KmcOwnedSchema1Request $request}
    Assert-KmcOwnedSchema2Request $request
    $loadRefusal=Test-KmcChunk7LoadRefusal $request
    $extra=@(if(Test-KmcChunk7NormalPlayerScenario $request.scenario){'normalPlayer';'persistenceLoad'}; if(Test-KmcChunk7StockMammothFixtureScenario $request.scenario){'stockMammothFixture';'persistenceLoad'}; if(Test-KmcChunk7SmallFixtureScenario $request.scenario){'smallFixture';'persistenceLoad'}; if(Test-KmcChunk7AssistedColdInventoryScenario $request.scenario){'assistedColdInventory';'persistenceLoad'}; if(Test-KmcChunk7AssistedFixtureScenario $request.scenario){'assistedFixture'}; if(Test-KmcChunk7OwnedPairsScenario $request.scenario){'ownedPairs';'persistenceLoad'}; if(Test-KmcChunk7AcquiredManualScenario $request.scenario){'acquiredManual';'persistenceLoad'}; if(Test-KmcChunk7ManualDerivedScenario $request.scenario){'manualDerived';'persistenceLoad'}; if(Test-KmcChunk7CumulativeScenario $request.scenario){'cumulativeAcquisition';'persistenceLoad'}; if(Test-KmcChunk7ManualSeedScenario $request.scenario){'manualSeed';'persistenceLoad'}; if(Test-KmcChunk7BootstrapInventoryScenario $request.scenario){'bootstrapInventory';'persistenceLoad'}; if(Test-KmcChunk7NativeBootstrapScenario $request.scenario){'nativeBootstrap'}; if(Test-KmcChunk7ProgressionScenario $request.scenario){'progression';'persistenceLoad'}; if(Test-KmcChunk7SmallScenario $request.scenario){'smallCalibration';'persistenceLoad'}; if(Test-KmcChunk7FieldScenario $request.scenario){'ordinaryField';'persistenceLoad'}; if(Test-KmcChunk7OrdinaryScenario $request.scenario){'ordinaryAcquisition'}; if($alternating-or$validation-or$f2Consumer){'persistenceAlternate'}; if($loadRefusal){'persistenceAlternate';'loadRefusalDerivationSha256'}; if($request.scenario -cin @('chunk7-persistence-load','persistence-p07-load','persistence-p01-load','persistence-p02-load','persistence-p03-load','persistence-p04-load','persistence-p05-load','persistence-p06-load')){'persistenceLoad'}; if($hasPersistenceCase){'persistenceCase'}; if($crossArea-or$dungeonEntry-or$dungeonEntryAuto-or$chunk7Area-or$capitalArea){'persistenceAreaTarget'}; if($hasPersistenceCase-and$request.persistenceCase-ceq'multi-exploration-three-area-transfers-manual'){'persistenceReplayTargets'}; if($hasPersistenceCase-and(($request.scenario-ceq'chunk7-persistence-load'-and$request.persistenceCase-ceq'legacy-schema1-resave-manual')-or(Test-KmcOwnedSchema1ColdRequest $request))){'schema1DerivationSha256'}; if(Test-KmcOwnedSchema2ColdRequest $request){'schema2DerivationSha256'})
    if($hasWorkingObservation){$extra+=@('observeWorkingDeserialization')}
    if($hasF11AllocationProbe){$extra+=@('f11AllocationProbe')}
    if($hasEngineShapedSaveRoot){$extra+=@('engineShapedSaveRoot')}
    if($hasUpgradeChain){$extra+=@('upgradeChain')}
    if($hasFinalize2){$extra+=@('finalize2Controls')}
    if($hasOwnerStockRemoval){$extra+='ownerStockRemoval';if($request.scenario-ceq'persistence-p07-save'){$extra+='persistenceLoad'}}
    Assert-KmcExactProperties $request @($commonRequired + @('fixture','qualificationSuite') + $extra) 'runtime request v2'
    if($loadRefusal){Assert-KmcChunk7LoadRefusalDescriptor $request}
    if(Test-KmcChunk7SmallFixtureScenario $request.scenario){Assert-KmcChunk7SmallFixtureDescriptor $request}
    if(Test-KmcChunk7StockMammothFixtureScenario $request.scenario){Assert-KmcChunk7StockMammothFixtureDescriptor $request}
    if($hasOwnerStockRemoval){
        $d=$request.persistenceLoad
        $ownerCold=$request.scenario-ceq'persistence-p07-load'
        Assert-KmcExactProperties $d @('internalName','fileName','sha256','length','lastWriteTimeUtcTicks','gameId','gameName','area') 'owner stock removal source'
        foreach($pair in @(@('internalName',$(if($ownerCold){'KMC_CLEANUP'}else{'KMC_C7_STOCK_MAMMOTH'})),
            @('fileName',$(if($ownerCold){'Manual_306_KMC_CLEANUP.zks'}else{'Manual_304_KMC_C7_STOCK_MAMMOTH.zks'})),
            @('gameId','3f7381f7-aba6-43bf-bae6-39c6a66a7180'),@('gameName','Testy the Modless'),
            @('area','b10e86516b6437d45a629931c30936fe'))){Assert-KmcBootstrapInventoryString $d.($pair[0]) $pair[1]}
        # The no-DLL consumer's cleanup Manual is batch65's exact bytes or (run plan gate G7 (a)) a same-candidate
        # final r31 cleanup whose provenance the runner's source gate proved; its bytes are then any genuine Manual.
        $batch65Cleanup=$ownerCold-and$d.sha256-ceq'2c46c2700f117b3f0d50f688d2c89bd879de79d4b0b40eaf3b2502c1015bdfc2'
        if($ownerCold){
            if($d.sha256-isnot[string]-or$d.sha256-cnotmatch'^[0-9a-f]{64}$'-or$d.sha256-ceq'e475d49c3590927c7f216d301aa8535f6dbbdc7af2066f4c01f58fff335866fa'){throw 'Owner stock cleanup source bytes or campaign identity differ.'}
        }else{Assert-KmcBootstrapInventoryString $d.sha256 'e475d49c3590927c7f216d301aa8535f6dbbdc7af2066f4c01f58fff335866fa'}
        if(-not(Test-JsonInteger $d.length)-or$(if($batch65Cleanup){$d.length-ne1263594}elseif($ownerCold){$d.length-lt1-or$d.length-gt256MB}else{$d.length-ne1257468})-or-not(Test-JsonInteger $d.lastWriteTimeUtcTicks)-or
            $d.lastWriteTimeUtcTicks-le0-or$d.lastWriteTimeUtcTicks-gt[DateTime]::MaxValue.Ticks-or
            $d.gameId-ceq$request.fixture.working.gameId){throw 'Owner stock source bytes or campaign identity differ.'}
    }
    if($dungeonEntry){
        $t=$request.persistenceAreaTarget
        Assert-KmcExactProperties $t @('enterPoint','area','autoSaveMode') 'dungeon-entry transition target'
        if($request.scenario-cne'persistence-p07-save'-or$t.enterPoint-cne'd27d1d11f23ba9b46b6cdf00584ad08c'-or$t.area-cne'c49315fe499f0e5468af6f19242499a2'-or
            $t.autoSaveMode-cne'AfterEntry'-or$request.fixture.working.area-cne'9d1278a2f599b2a4daab53abdfe88d2e'){
            throw 'The dungeon entry requires exactly the roguelike hub entry, AfterEntry, from the Working fixture floor, on the P07 save.'
        }
    }
    if($dungeonEntryAuto){
        $t=$request.persistenceAreaTarget
        Assert-KmcExactProperties $t @('enterPoint','area','autoSaveMode') 'dungeon-entry reload transition target'
        if($request.scenario-cne'persistence-p07-load'-or$t.enterPoint-cne'd27d1d11f23ba9b46b6cdf00584ad08c'-or$t.area-cne'c49315fe499f0e5468af6f19242499a2'-or
            $t.autoSaveMode-cne'AfterEntry'-or$request.fixture.working.area-cne'9d1278a2f599b2a4daab53abdfe88d2e'-or
            $null-eq$request.PSObject.Properties['persistenceLoad']-or$request.persistenceLoad.fileName-cne'Auto_1.zks'-or$request.persistenceLoad.area-cne'9d1278a2f599b2a4daab53abdfe88d2e'){
            throw 'The dungeon entry reload opens exactly the entry Auto_1 on the Working fixture floor, on the P07 load.'
        }
    }
    if($crossArea){
        $t=$request.persistenceAreaTarget
        Assert-KmcExactProperties $t @('enterPoint','area','autoSaveMode') 'cross-area transition target'
        $expectedMode=if($request.persistenceCase-cin @('area-cross-entry','area-cross-entry-auto')){'AfterEntry'}else{'BeforeExit'}
        if($t.enterPoint-cnotmatch'^[0-9a-f]{32}$'-or$t.area-cnotmatch'^[0-9a-f]{32}$'-or
            $t.area-ceq$request.fixture.working.area-or$t.enterPoint-ceq$t.area-or$t.autoSaveMode-cne$expectedMode){
            throw 'Cross-area transition target is not an exact distinct native destination for its authored mode.'
        }
    }
    if($request.scenario -cin @('persistence-p07-load','persistence-p01-load','persistence-p02-load','persistence-p03-load','persistence-p04-load','persistence-p05-load','persistence-p06-load')){
        $descriptors=@($request.persistenceLoad)
        if($alternating-or$validation-or$f2Consumer){
            $descriptors+=@($request.persistenceAlternate)
            if(($alternating-or$f2Consumer)-and$request.persistenceAlternate.sha256-ceq$request.persistenceLoad.sha256){throw 'Alternating archives cannot alias the same bytes.'}
        }
        foreach($d in $descriptors){
        $second=($alternating-or$validation-or$f2Consumer)-and[object]::ReferenceEquals($d,$request.persistenceAlternate)
        Assert-KmcExactProperties $d @('internalName','fileName','sha256','length','lastWriteTimeUtcTicks','gameId','gameName','area') 'cold archive descriptor'
        $nativeSlot=($request.scenario-ceq'persistence-p05-load'-and$request.persistenceCase-cin @('quick','auto'))-or$transitionAuto
        # The failed-load derivative is the only P06 variant that edits a native
        # member, so it owns its own leaf instead of the metadata-only one.
        $cleanupCold=$request.scenario-ceq'persistence-p07-load'-and$hasPersistenceCase-and$request.persistenceCase-cin @('absent-kmc','removal-no-dll','mounted-charge-removal-no-dll')
        $deathCold=$request.scenario-ceq'persistence-p07-load'-and$hasPersistenceCase-and$request.persistenceCase-cin @('rider-death','mount-death')
        $sizeCold=$request.scenario-ceq'persistence-p07-load'-and$hasPersistenceCase-and$request.persistenceCase-ceq'rider-size-change'
        $campaignBCold=$request.scenario-ceq'persistence-p07-load'-and$hasPersistenceCase-and$request.persistenceCase-ceq'campaign-b'
        # The foreign-header derivative is campaign B's own archive whose KMC
        # member claims A: its native header carries B's minted identity.
        $foreignHeader=$second-and$validation-and$request.persistenceCase-ceq'foreign-header-campaign'
        $leaf=if($second-and$validation){if($request.persistenceCase-ceq'failed-area-load'){'Manual_813_KMC_P06_AREA.zks'}else{'Manual_812_KMC_P06.zks'}}elseif($second-and$f2Consumer){'Manual_2_KMC_F2_REMOVED.zks'}elseif($second){'Manual_301_KMC_P05_UNMOUNTED.zks'}elseif($nativeSlot){if($request.persistenceCase-ceq'quick'){'Quick_1.zks'}else{'Auto_1.zks'}}elseif($cleanupCold){if($hasOwnerStockRemoval){'Manual_306_KMC_CLEANUP.zks'}else{'Manual_301_KMC_CLEANUP.zks'}}elseif($deathCold){'Manual_301_KMC_DEATH.zks'}elseif($sizeCold){'Manual_301_KMC_SIZE.zks'}elseif($campaignBCold){'Manual_302_KMC_B.zks'}elseif($hasUpgradeChain-and$request.persistenceCase-ceq'manual'){'Manual_1_KMC_P01.zks'}elseif($request.scenario-ceq'persistence-p05-load'-and$request.persistenceCase-ceq'queued'){'Manual_302_KMC_P01.zks'}elseif($request.scenario-ceq'persistence-p05-load'-and$request.persistenceCase-ceq'manual-renamed'){'Manual_811_KMC_RENAMED.zks'}else{'Manual_300_KMC_P01.zks'}
        $nameOk=if($second-and$validation){if($foreignHeader){$d.internalName-ceq'KMC_B'}else{$d.internalName-ceq'KMC_P01'}}elseif($second-and$f2Consumer){$d.internalName-ceq'KMC_F2_REMOVED'}elseif($second){$d.internalName-ceq'KMC_P05_UNMOUNTED'}elseif($nativeSlot){$d.internalName-is[string]-and$d.internalName.Length-gt0-and$d.internalName.Length-le256-and$d.internalName-cnotmatch'[\x00-\x1f\x7f]'}elseif($cleanupCold){$d.internalName-ceq'KMC_CLEANUP'}elseif($deathCold){$d.internalName-ceq'KMC_DEATH'}elseif($sizeCold){$d.internalName-ceq'KMC_SIZE'}elseif($campaignBCold){$d.internalName-ceq'KMC_B'}else{$d.internalName-ceq'KMC_P01'}
        if(-not$nameOk-or$d.fileName-cne$leaf-or$d.sha256-cnotmatch'^[0-9a-f]{64}$'-or
            $d.sha256-ceq$request.fixture.baseline.sha256-or-not(Test-JsonInteger $d.length)-or$d.length-le0-or$d.length-gt256MB-or
            -not(Test-JsonInteger $d.lastWriteTimeUtcTicks)-or$d.lastWriteTimeUtcTicks-le0-or$d.lastWriteTimeUtcTicks-gt[DateTime]::MaxValue.Ticks){throw 'Cold archive identity is invalid.'}
        if($hasOwnerStockRemoval){
            if($d.gameId-cne'3f7381f7-aba6-43bf-bae6-39c6a66a7180'-or$d.gameName-cne'Testy the Modless'){
                throw 'Owner stock cold archive campaign differs.'
            }
        }elseif($campaignBCold-or$foreignHeader){
            # Campaign B's archive carries the identity the engine minted for B, never the fixture's.
            if($d.gameId-ceq$request.fixture.working.gameId-or$d.gameId-cnotmatch'^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'-or$d.gameId-ceq'00000000-0000-0000-0000-000000000000'-or[string]::IsNullOrEmpty([string]$d.gameName)){throw 'Campaign B archive must carry B own minted identity.'}
        }else{
            foreach($name in @('gameId','gameName')){if($d.$name-cne$request.fixture.working.$name){throw 'Cold archive campaign differs.'}}
        }
        # A cross-area source is committed after the transfer, so its native
        # header carries the declared destination rather than the fixture area.
        $expectedArea=if($transitionAuto){if($request.persistenceCase-ceq'area-cross-entry-auto'){[string]$request.persistenceAreaTarget.area}else{[string]$request.fixture.working.area}}elseif($crossArea){[string]$request.persistenceAreaTarget.area}else{[string]$request.fixture.working.area}
        if($hasOwnerStockRemoval){
            if($d.area-cne'b10e86516b6437d45a629931c30936fe'){throw 'Owner stock cold archive area differs.'}
        }elseif($campaignBCold-or$foreignHeader){
            if($d.area-ceq$request.fixture.working.area-or$d.area-cnotmatch'^[0-9a-f]{32}$'){throw 'Campaign B archive area must be B own.'}
        }elseif($d.area-cne$expectedArea){throw 'Cold archive campaign differs.'}
        }
        # A corrupted native member must actually change the bytes; the
        # metadata-only 'policy' variant is deliberately byte-identical instead.
        if($validation-and$request.persistenceCase-ceq'failed-area-load'-and
            $request.persistenceAlternate.sha256-ceq$request.persistenceLoad.sha256){
            throw 'Failed-load derivative is byte-identical to its source.'
        }
        # The foreign-header derivative is campaign B's own archive, never A's bytes.
        if($validation-and$request.persistenceCase-ceq'foreign-header-campaign'-and
            $request.persistenceAlternate.sha256-ceq$request.persistenceLoad.sha256){
            throw 'Foreign-header derivative aliases the primary archive bytes.'
        }
    }
}
else { throw 'Runtime request schemaVersion must be 1 or 2.' }

$missionScenarios = @(
    'chunk7-normal-player-control','chunk7-stock-mammoth-fixture-preparation','chunk7-small-fixture-preparation','chunk7-assisted-cold-inventory','chunk7-assisted-fixture-preparation','chunk7-owned-two-pair-campaign','chunk7-cumulative-acquisition','chunk7-acquired-manual-derivative','chunk7-manual-derived-acquisition','chunk7-bootstrap-manual-seed','chunk7-bootstrap-cold-inventory','chunk7-native-main-bootstrap','chunk7-native-progression','chunk7-small-profile-calibration','chunk7-ordinary-field-admission','chunk7-ordinary-acquisition','chunk7-two-pair-exploration','chunk7-persistence-save','chunk7-persistence-load','chunk7-two-pair-combat-rider-first','chunk7-two-pair-combat-mount-first','chunk7-two-pair-realtime-core','chunk7-two-pair-realtime-casting','chunk7-two-pair-realtime-charge','chunk7-two-pair-native-life-cleanup',
    'chunk4-ground-arrival-rt',
    'mod-load-smoke','finalize-f1-creation-ui','finalize-f1-finish', 'export-mounted-contracts', 'export-candidate-mount-rigs', 'observe-mount-diagnostic-availability', 'horse-native-asset-audit', 'horse-companion-blueprint-registration', 'horse-companion-unmounted-suite', 'horse-mounted-alpha-suite', 'horse-native-controls-ux-suite',
    'chunk6c-casting-rt','chunk6c-casting-tb','chunk6c-casting-unmounted-rt','chunk6c-casting-unmounted-tb','sprint3-approach-rt','sprint3-approach-rt-neighbor','sprint3-approach-rt-spells','sprint3-approach-rt-trap','sprint3-approach-tb','sprint4-natural-rt','finalize4-ai-rt','sprint4-natural-tb','sprint4-intent-rt','sprint5-small-rt','sprint5-dog-rt','sprint6-feat-rt','sprint6-feat-tb','sprint6-feat-forced-rt','sprint6-shield-rt','sprint6-shield-tb','sprint7-charge-rt','sprint7-charge-tb','sprint7-charge-tb-mount-first','sprint7-charge-pounce-rt','sprint7-charge-queue-rt','sprint7-charge-reforce-tb','sprint8-paladin-choice-rt','sprint8-paladin-mount-rt','sprint8-paladin-dog-rt','sprint8-paladin-mixed-rt','sprint8-paladin-celestial-rt','sprint8-paladin-tb','finalize-f2-controls-rt','finalize3-economy-tb','finalize3-economy-rt','finalize6-falls-tb','finalize6-falls-completion-tb',
    'chunk6d-staged-rt','chunk6d-staged-tb','chunk6e-reaction-rt','chunk6e-reaction-tb',
    'chunk6b-charge-rt','chunk6b-charge-core-rt','chunk6b-charge-interruption-rt','chunk6b-charge-lifecycle-rt', 'chunk6b-charge-tb', 'chunk6b-charge-path-rt', 'chunk6b-charge-path-tb', 'chunk6a-combat-mount-rt', 'chunk6a-combat-mount-tb', 'chunk6a-mount-preamble', 'chunk6a-mammoth-mount-rt','chunk6a-mammoth-mount-tb','chunk6a-paused-queue','chunk6a-refused-policy-disabled','chunk6a-refused-foreign-companion','chunk6a-refused-wrong-creature-target','chunk6a-refused-mount-selected','chunk6a-refused-multiple-selection','chunk6a-refused-foreign-selection','chunk6a-mount-approach','chunk6a-geometry-change','chunk6a-obstruction','chunk6a-stop-approach','chunk6a-combat-end-approach','chunk6a-disable-approach','chunk6a-command-replacement','chunk6a-repeated-mount-request','chunk6a-ownership-change','chunk6a-size-form-change','chunk6a-lost-direct-control','chunk6a-rider-incapacitated','chunk6a-mount-incapacitated','chunk6a-hotbar-approach','chunk6a-allocation-rider-first-tb','chunk6a-allocation-mount-first-tb','chunk6a-mount-spent-move-tb','chunk6a-mount-spent-standard-tb','chunk6a-mount-spent-all-tb','chunk6a-rider-without-move-tb','chunk6a-rider-other-action-tb','chunk6a-unrelated-candidate-between-tb','chunk6a-dismount-after-rider-expenditure-tb','chunk6a-dismount-after-mount-expenditure-tb','chunk6a-dismount-immediately-after-mount-tb','chunk6a-dismount-feature-disabled-rt','chunk6a-dismount-policy-disabled-rt','chunk6a-auto-use-mount-rt','chunk6a-auto-use-dismount-rt', 'chunk6a-adoption-compensation-rt', 'chunk6a-adoption-compensation-tb', 'chunk6a-left-area', 'chunk6a-view-agent-lost', 'chunk6a-loading-cutscene', 'chunk6a-generation-change', 'chunk6a-injected-exception', 'chunk6a-rider-death-approach', 'chunk6a-mount-death-approach', 'chunk6a-turn-end-approach-tb', 'chunk6a-mode-exit-tb', 'chunk4-rider-incapacitation-tb', 'chunk4-rider-death-tb', 'chunk4-mount-death-tb', 'chunk4-targeting-rider-rt', 'chunk4-targeting-mount-rt', 'chunk4-horse-strike-comparison-rt', 'chunk4-targeting-area-unmounted-rt', 'chunk4-obstruction-ranged-rt', 'chunk4-ranged-native-control-rt', 'chunk4-interrupt-melee-rt', 'chunk4-interrupt-ranged-rt', 'chunk4-inspection-rt', 'chunk4-session-rt', 'chunk4-session-tb', 'chunk4-sustained-melee-rt', 'chunk4-sustained-ranged-rt', 'chunk4-sustained-tb', 'chunk4-charge-safety-rt', 'chunk4-charge-safety-tb', 'actor-allocation-rider-first-tb', 'actor-allocation-mount-first-tb', 'actor-allocation-rider-first-unmounted-tb', 'actor-allocation-mount-first-unmounted-tb', 'ordinary-attack-controls-tb', 'unmounted-attack-controls-rt', 'phase3h-combat-loop-rt', 'phase3h-combat-loop-tb', 'phase3g-native-controls-rt', 'phase3g-native-controls-tb', 'phase3d-unified-combat-rt-suite', 'phase3d-unified-combat-tb-suite', 'phase3d-horse-presentation-suite',
    'player-action-availability', 'mount-dismount-user-flow',
    'mounted-pair-create-and-clear', 'mounted-pair-double-mount-rejected', 'mounted-pair-invalid-pair-rejected',
    'mounted-pair-cleanup-idempotent', 'mounted-pair-death-cleanup', 'mounted-pair-combat-start-cleanup',
    'mounted-pair-area-unload-cleanup', 'mounted-pair-mod-disable-cleanup',
    'mounted-pair-combat-start-retained', 'mounted-pair-combat-end-retained',
    'mounted-pair-rider-death-cleanup', 'mounted-pair-mount-death-cleanup',
    'mounted-pair-rider-incapacitated-cleanup', 'mounted-pair-mount-incapacitated-cleanup',
    'mounted-pair-rider-native-incapacitated-cleanup', 'mounted-pair-mount-native-incapacitated-cleanup',
    'mounted-pair-companion-removal-cleanup', 'mounted-pair-view-destroyed-cleanup', 'mounted-pair-exception-cleanup',
    'mounted-pair-open-ground',
    'mounted-pair-stop-start', 'mounted-pair-turns-and-corners', 'mounted-pair-doorway', 'mounted-distance-door-interaction', 'mounted-pair-selection',
    'mounted-pair-party-formation', 'mounted-pair-pause-unpause', 'mounted-pair-destination-cancel',
    'mounted-pair-turn-based-entry-cleanup', 'mounted-pair-realtime-entry-cleanup', 'mounted-pair-save-safety',
    'mounted-pair-load-safety', 'mounted-pair-area-transition-safety',
    'native-save-clean-dismount', 'native-area-clean-dismount', 'native-mode-transition-cleanup',
    'presentation-residue-and-uninstall-safety', 'pose-idle', 'pose-walk-run', 'pose-turn-stop',
    'pose-doorway-formation', 'pose-equipment-variants', 'ui-selection-portrait-actionbar',
    'camera-follow-and-command-routing', 'mounted-rider-melee-hit-rt', 'mounted-rider-melee-hit-tb',
    'mounted-rider-melee-miss-rt', 'mounted-mammoth-primary-hit-rt', 'mounted-mammoth-primary-hit-tb',
    'mounted-rider-melee-move-to-attack-rt', 'mounted-rider-melee-move-to-attack-tb',
    'mounted-rider-melee-command-cancel-rt', 'mounted-rider-melee-command-cancel-tb',
    'mounted-rider-melee-command-interrupt-rt', 'mounted-rider-melee-command-interrupt-tb',
    'mounted-rider-melee-combat-end-rt', 'mounted-rider-melee-combat-end-tb',
    'mounted-rider-melee-human-play-path-rt', 'mounted-rider-melee-human-play-path-tb'
)
$aggregateScenarios = @('fixture-intake','persistence-isolation','persistence-p07-save','persistence-p07-load','persistence-p01-save','persistence-p01-load','persistence-p02-save','persistence-p02-load','persistence-p03-save','persistence-p03-load','persistence-p04-save','persistence-p04-load','persistence-p05-save','persistence-p05-load','persistence-p06-load','lifecycle-suite','combat-lifecycle-suite','chunk4-traversal-core','chunk4-traversal-slope','chunk4-area-cleanup','movement-suite','boundary-suite','presentation-suite','combat-core-control-suite')
$interactiveScenarios = @('manual-visual-review')

if ([string]$request.runId -cnotmatch '^[A-Za-z0-9._-]{1,120}$') { throw 'Runtime request runId is invalid.' }
if ([string]$request.branch -cne 'codex/kmc-finalize-f1-creation-ui-icons' -and [string]$request.branch -cne 'codex/kmc-finalize-f2-canonical-controls' -and [string]$request.branch -cne 'codex/kmc-finalize-f3-movement-economy-hud' -and [string]$request.branch -cne 'codex/kmc-finalize-f4-orders-ai-transitions' -and [string]$request.branch -cne 'codex/kmc-finalize-f5-names-dog-tack' -and [string]$request.branch -cne 'codex/kmc-finalize-f6-falls-final-acceptance' -and [string]$request.branch -cnotmatch '^codex/mounted-combat-[A-Za-z0-9._/-]+$') { throw 'Runtime request branch is outside the KMC prefix.' }
if ([string]$request.commit -cnotmatch '^[0-9a-f]{40}$') { throw 'Runtime request commit must be a full lowercase Git SHA.' }
$expectedProductVersion = [string](Read-KmcJson (Join-Path (Get-KmcRepositoryRoot) 'version.json')).productVersion
if ([string]$request.productVersion -cne $expectedProductVersion) { throw 'Runtime request product version is not exact.' }
if ([string]$request.dllSha256 -cnotmatch '^[0-9a-f]{64}$') { throw 'Runtime request DLL SHA-256 is invalid.' }
if ([string]$request.transactionToken -cnotmatch '^[0-9a-f]{64}$') { throw 'Runtime request transaction token is invalid.' }
$parsedMvid = [Guid]::Empty
if (-not [Guid]::TryParse([string]$request.dllMvid, [ref]$parsedMvid)) { throw 'Runtime request DLL MVID is invalid.' }

$evidenceRoot = [IO.Path]::GetFullPath([string]$request.evidenceRoot)
$permittedEvidence = [IO.Path]::GetFullPath((Join-Path (Get-KmcLabRoot) 'runtime-evidence')).TrimEnd('\')
if (-not $evidenceRoot.StartsWith($permittedEvidence + '\', [StringComparison]::OrdinalIgnoreCase)) { throw 'Runtime request evidenceRoot escaped the KMC runtime-evidence root.' }

if ($schemaVersion -eq 1) {
    # A recorded run is a plan: its name opens rules of its own in the readers, which no other scenario may borrow.
    if ((Test-KmcFrameRun ([string]$request.runId)) -and [string]$request.scenario -cne 'cavalier-plan') { throw 'The name of a recorded run belongs to the scenario cavalier-plan alone.' }
    if (Test-KmcPublicScenario ([string]$request.scenario)) { Assert-KmcPublicRequest $request }
    if (@('cavalier-public-create','cavalier-public-base','cavalier-mammoth-save','cavalier-mammoth-cold','cavalier-public-cold','cavalier-removal','cavalier-public-pre','cavalier-removal-absent','mod-load-smoke','cavalier-private-publication','cavalier-outfit-photo','cavalier-isolated-create','cavalier-isolated-paw','cavalier-isolated-paladin','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent','cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold') -cnotcontains [string]$request.scenario) { throw 'Schema-v1 runtime is restricted to mod-load-smoke and the Cavalier publication, isolated-create and isolated-cold scenarios.' }
    if ($request.saveAccessAllowed -ne $false -or $null -ne $request.saveName) { throw 'Schema-v1 runtime request is not an exact no-save request.' }
    if ([string]$request.scenario -cin @('cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent') -and
        (($request.scenario -ceq 'cavalier-challenge-fixture' -and $request.runId -cnotin @('cav02-challenge-fixture-01','cav02-challenge-fixture-02')) -or
        ($request.scenario -ceq 'cavalier-demanding-eleven' -and $request.runId -cnotin @('cav02-demanding-l11-01','cav02-demanding-l11-02')) -or
        ($request.scenario -ceq 'cavalier-demanding-twelve' -and $request.runId -cnotin @('cav02-demanding-l12-01','cav02-demanding-l12-02')) -or
        ($request.scenario -ceq 'cavalier-demanding-overlap' -and $request.runId -cnotin @('cav02-demanding-overlap-01','cav02-demanding-overlap-02','cav02-demanding-overlap-03','cav02-demanding-overlap-04')) -or
        ($request.scenario -ceq 'cavalier-strike-low' -and $request.runId -cnotin (Get-KmcStrikeAttempts Low)) -or
        ($request.scenario -ceq 'cavalier-strike-base' -and $request.runId -cne 'cav02-strike-base-01') -or
        ($request.scenario -ceq 'cavalier-strike-high' -and $request.runId -cne 'cav02-strike-high-01') -or
        ($request.scenario -ceq 'cavalier-strike-rider' -and $request.runId -cnotin @('cav02-strike-rider-01','cav02-strike-rider-02')) -or
        ($request.scenario -ceq 'cavalier-strike-stop' -and $request.runId -cnotin (Get-KmcStrikeAttempts Stop)) -or
        ($request.scenario -ceq 'cavalier-strike-pounce' -and $request.runId -cne 'cav02-strike-pounce-01') -or
        ($request.scenario -ceq 'cavalier-strike-save' -and $request.runId -cnotin (Get-KmcStrikeAttempts Save)) -or
        ($request.scenario -ceq 'cavalier-strike-miss' -and $request.runId -cne 'cav02-strike-miss-01') -or
        ($request.scenario -ceq 'cavalier-strike-dual' -and $request.runId -cne 'cav02-strike-dual-01') -or
        ($request.scenario -ceq 'cavalier-strike-company' -and $request.runId -cne 'cav02-strike-company-01') -or
        ($request.scenario -ceq 'cavalier-strike-ranger' -and $request.runId -cnotin (Get-KmcStrikeAttempts Ranger)) -or
        ($request.scenario -ceq 'cavalier-strike-foot' -and $request.runId -cnotin @('cav02-strike-foot-01','cav02-strike-foot-02')) -or
        ($request.scenario -ceq 'cavalier-strike-horse' -and $request.runId -cne 'cav02-strike-horse-01') -or
        ($request.scenario -ceq 'cavalier-challenge-mounted' -and $request.runId -cnotin @('cav02-challenge-mounted-01','cav02-challenge-mounted-02','cav02-challenge-mounted-03','cav02-challenge-mounted-04')) -or
        ($request.scenario -ceq 'cavalier-challenge-types' -and $request.runId -cnotin @('cav02-challenge-types-01','cav02-challenge-types-02','cav02-challenge-types-03','cav02-challenge-types-04','cav02-challenge-types-05','cav02-challenge-types-06','cav02-challenge-types-07')) -or
        ($request.scenario -ceq 'cavalier-tactician-share' -and $request.runId -cnotin @('cav03-tactician-share-01','cav03-tactician-share-02','cav03-tactician-share-03','cav03-tactician-share-04')) -or
        ($request.scenario -ceq 'cavalier-tactician-swift' -and $request.runId -cnotin @('cav03-tactician-swift-01','cav03-tactician-swift-02')) -or
        ($request.scenario -ceq 'cavalier-tactician-life' -and $request.runId -cnotin @('cav03-tactician-life-01','cav03-tactician-life-02','cav08-tactician-life-01','cav08-tactician-life-02','cav08-tactician-life-03','cav08-tactician-life-04')) -or
        ($request.scenario -ceq 'cavalier-tactician-combat' -and $request.runId -cnotin @('cav03-tactician-combat-01','cav03-tactician-combat-02')) -or
        ($request.scenario -ceq 'cavalier-banner-aura' -and $request.runId -cnotin @('cav03-banner-aura-01','cav03-banner-aura-02','cav08-banner-aura-01','cav08-banner-aura-02','cav08-banner-aura-03')) -or
        ($request.scenario -ceq 'cavalier-banner-charge' -and $request.runId -cnotin @('cav03-banner-charge-01','cav03-banner-charge-02')) -or
        ($request.scenario -ceq 'cavalier-plan' -and $request.runId -cnotin @(Get-KmcCavalierPlanRuns)) -or
        ($request.scenario -ceq 'cavalier-party-save' -and $request.runId -cnotin @('cav03-party-save-01','cav03-party-save-02')) -or
        ($request.scenario -ceq 'cavalier-challenge-life' -and $request.runId -cnotin @('cav02-challenge-life-01','cav02-challenge-life-02','cav02-challenge-life-03','cav02-challenge-life-04')) -or
        ($request.scenario -ceq 'cavalier-challenge-spent' -and $request.runId -cnotin @('cav02-challenge-spent-01','cav02-challenge-spent-02')) -or
        ($request.scenario -ceq 'cavalier-challenge-rules' -and $request.runId -cnotin @('cav02-challenge-rules-01','cav02-challenge-rules-02')) -or
        !(Test-KmcPlanFoundation $request.runId $request.cavalierCold.producerRunId $request.cavalierCold.manual.sha256))) {
        throw 'The combat fixture request does not match the declared run and foundation Manual.'
    }
    if ([string]$request.scenario -cin @('cavalier-challenge-reload','cavalier-strike-cold','cavalier-party-cold','cavalier-own-cold','bearboar-cold','cavalier-isolated-cold','cavalier-challenge-fixture','cavalier-challenge-rules','cavalier-challenge-life','cavalier-demanding-eleven','cavalier-demanding-twelve','cavalier-demanding-overlap','cavalier-challenge-mounted','cavalier-challenge-types','cavalier-tactician-share','cavalier-tactician-swift','cavalier-tactician-life','cavalier-tactician-combat','cavalier-banner-aura','cavalier-banner-charge','cavalier-party-save','cavalier-plan','cavalier-strike-low','cavalier-strike-base','cavalier-strike-high','cavalier-strike-rider','cavalier-strike-horse','cavalier-strike-stop','cavalier-strike-pounce','cavalier-strike-miss','cavalier-strike-save','cavalier-strike-dual','cavalier-strike-company','cavalier-strike-ranger','cavalier-strike-foot','cavalier-challenge-spent')) {
        # The cold source, as the product validates it: the declared Manual of a real created campaign and three distinct identities.
        $cold = $request.cavalierCold; $coldGuid = [Guid]::Empty
        $spentReload = $request.scenario -ceq 'cavalier-challenge-reload'
        if ($spentReload -and ($request.runId -cnotin @('cav02-challenge-reload-01','cav02-challenge-reload-02') -or
            $cold.producerRunId -cnotin @('cav02-challenge-spent-01','cav02-challenge-spent-02'))) {
            throw 'Spent-use reload needs its declared run and checkpoint producer.'
        }
        $chargeCold=$request.scenario -ceq 'cavalier-strike-cold'
    if ($chargeCold -and !(Test-KmcStrikePair $request.runId $cold.producerRunId)) { throw 'Wrong charge producer.' }
        $partyCold=$request.scenario -ceq 'cavalier-party-cold'
        if ($partyCold -and !(Test-KmcPartyPair $request.runId $cold.producerRunId)) { throw 'Wrong party producer.' }
        $ownCold=$request.scenario -ceq 'cavalier-own-cold'
        if ($ownCold -and !(Test-KmcOwnPair $request.runId $cold.producerRunId)) { throw 'Wrong own producer.' }
    $inputLeaf = if ($chargeCold) { 'Manual_2_KMC_CAV_CHARGE.zks' } elseif ($partyCold) { 'Manual_2_KMC_CAV_PARTY.zks' } elseif ($ownCold) { $script:KmcOwnLeaf } elseif ($spentReload) { 'Manual_2_KMC_CAV_SPENT.zks' } else { 'Manual_1_KMC_CAV.zks' }
        $inputName = if ($chargeCold) { 'KMC_CAV_CHARGE' } elseif ($partyCold) { 'KMC_CAV_PARTY' } elseif ($ownCold) { 'KMC_CAV_OWN' } elseif ($spentReload) { 'KMC_CAV_SPENT' } else { 'KMC_CAV' }
        # Bear and Boar cold run: its own leaf, its one producer and its selection (scripts/runtime/BearBoarCold.ps1).
        if ($request.scenario -ceq 'bearboar-cold') { $inputLeaf = Get-KmcPlanSaveLeaf $request.runId; $inputName = Get-KmcPlanSaveName $request.runId; Assert-KmcBearBoarColdRequest $request }
        $keys=@('producerRunId','manual','mainId','ownerId','petId')
    if ($chargeCold -or $partyCold -or $ownCold -or ($request.scenario -ceq 'bearboar-cold' -and (Test-KmcClosingCold ([string]$request.runId)))) {
        $keys+='chargeTargetId'
        $foeId=[guid]::Empty
        if (![guid]::TryParse($cold.chargeTargetId,[ref]$foeId) -or $foeId -eq [guid]::Empty -or
            $cold.chargeTargetId -in @($cold.mainId,$cold.ownerId,$cold.petId)) {throw 'Invalid durable opponent.'}
    }
    Assert-KmcExactProperties $cold $keys 'Cavalier cold source'
        Assert-KmcExactProperties $cold.manual @('internalName','fileName','sha256','length','lastWriteTimeUtcTicks','gameId','gameName','area') 'Cavalier cold source Manual'
        $coldIds = @([string]$cold.mainId, [string]$cold.ownerId, [string]$cold.petId)
        if ([string]$cold.producerRunId -cnotmatch '^[A-Za-z0-9._-]{1,120}$' -or [string]$cold.manual.fileName -cne $inputLeaf -or [string]$cold.manual.internalName -cne $inputName -or
            [string]$cold.manual.sha256 -cnotmatch '^[0-9a-f]{64}$' -or -not (Test-KmcManifestJsonInteger $cold.manual.length) -or [long]$cold.manual.length -le 0 -or
            -not [Guid]::TryParse([string]$cold.manual.gameId, [ref]$coldGuid) -or $coldGuid -eq [Guid]::Empty -or [string]::IsNullOrWhiteSpace([string]$cold.manual.gameName) -or
            [string]$cold.manual.area -cnotmatch '^[0-9a-f]{32}$' -or @($coldIds | Where-Object { [string]::IsNullOrWhiteSpace($_) }).Count -ne 0 -or @($coldIds | Sort-Object -Unique).Count -ne 3) {
            throw 'Cavalier cold source is not the exact declared Manual of a real created campaign with three distinct identities.'
        }
    }
}
else {
    if (@($missionScenarios + $aggregateScenarios + $interactiveScenarios | Where-Object { $_ -ceq [string]$request.scenario }).Count -ne 1 -or [string]$request.scenario -ceq 'mod-load-smoke') { throw 'Schema-v2 scenario is outside the save-backed mission allowlist.' }
    Assert-RuntimeFixture $request.fixture ([string]$request.scenario)
    Assert-KmcExactProperties $request.qualificationSuite @('suiteId','snapshotSha256') 'runtime qualification-suite identity'
    if ([string]$request.qualificationSuite.suiteId -cnotmatch '^[A-Za-z0-9._-]{1,120}$' -or
        [string]$request.qualificationSuite.snapshotSha256 -cnotmatch '^[0-9a-f]{64}$') {
        throw 'Runtime qualification-suite identity is invalid.'
    }
}

if (-not [string]::IsNullOrWhiteSpace($PackageManifestPath)) {
    Assert-NoDuplicateJsonObjectProperties $PackageManifestPath 'package manifest'
    $manifest = Read-KmcJson $PackageManifestPath
    if ([string]$manifest.commit -cne [string]$request.commit -or
        [string]$manifest.branch -cne [string]$request.branch -or
        [string]$manifest.version -cne [string]$request.productVersion -or
        [string]$manifest.dllSha256 -cne [string]$request.dllSha256 -or
        [string]$manifest.dllMvid -cne [string]$request.dllMvid -or
        $manifest.worktreeClean -ne $true -or $manifest.qualificationEligible -ne $true -or [int]$manifest.schemaVersion -ne 2) {
        throw 'Runtime request does not match the clean package manifest.'
    }
}

$passCount = if ($schemaVersion -eq 1) { 12 } else { 33 }
Write-Host "TOTAL PASS=$passCount FAIL=0"
