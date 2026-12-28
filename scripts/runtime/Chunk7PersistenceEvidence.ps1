# Distinct schema-3 native evidence family. Historical one-pair readers are unchanged.
Set-StrictMode -Version Latest
# Historical receipts used capacity two; the selected all-pair candidate uses
# six. This is a capability field, not the number of pairs exercised by a case.
# Existing case-specific graph, budget and input assertions remain unchanged.
function Test-KmcChunk7NativePairCapacity($Value){
    (Test-KmcExactJsonInteger $Value)-and($Value-eq2-or$Value-eq6)
}
# JSON value comparison for Chunk 7 evidence only. PowerShell may report wrapped
# JSON strings/arrays as PSCustomObject, so inspect scalar/array values first.
function ConvertTo-KmcChunk7Canonical($Value,[int]$Depth=0) {
    if($Depth-gt64){throw 'Chunk 7 evidence comparison exceeded its JSON depth bound.'}
    if($null-eq$Value){return 'null'}
    $type=$Value.GetType()
    if($Value-is[string]-or$Value-is[bool]){return (ConvertTo-Json -InputObject $Value -Compress)}
    if($type.IsPrimitive-or$Value-is[decimal]) {
        if($Value-is[char]-or$Value-is[IntPtr]-or$Value-is[UIntPtr]){throw 'Chunk 7 evidence contains a non-JSON scalar.'}
        if(($Value-is[double]-or$Value-is[single])-and([double]::IsNaN([double]$Value)-or[double]::IsInfinity([double]$Value))){throw 'Chunk 7 evidence contains a nonfinite number.'}
        return (ConvertTo-Json -InputObject $Value -Compress)
    }
    if($Value-is[Array]) {
        if($Value.Rank-ne1){throw 'Chunk 7 evidence contains a non-JSON array.'}
        $items=@(foreach($item in $Value){ConvertTo-KmcChunk7Canonical $item ($Depth+1)})
        return ('['+($items-join',')+']')
    }
    if($Value-is[Collections.IDictionary]) {
        foreach($key in $Value.Keys){if($key-isnot[string]){throw 'Chunk 7 evidence object has a non-string key.'}}
        [string[]]$keys=@($Value.Keys);[Array]::Sort($keys,[StringComparer]::Ordinal)
        $members=@(foreach($key in $keys){(ConvertTo-Json -InputObject $key -Compress)+':'+(ConvertTo-KmcChunk7Canonical $Value[$key] ($Depth+1))})
        return ('{'+($members-join',')+'}')
    }
    if($type.FullName-ceq'System.Management.Automation.PSCustomObject') {
        [string[]]$keys=@($Value.PSObject.Properties|ForEach-Object{$_.Name});[Array]::Sort($keys,[StringComparer]::Ordinal)
        $members=@(foreach($key in $keys){(ConvertTo-Json -InputObject $key -Compress)+':'+(ConvertTo-KmcChunk7Canonical $Value.PSObject.Properties[$key].Value ($Depth+1))})
        return ('{'+($members-join',')+'}')
    }
    throw ('Chunk 7 evidence contains an unsupported JSON value: '+$type.FullName)
}
function Assert-KmcChunk7NativeCounters($Value,[string[]]$Fields) {
    foreach($field in $Fields) {
        if(-not(Test-KmcExactJsonInteger $Value.$field)-or$Value.$field-lt0){throw ('Native identity/counter must be a nonnegative JSON integer: '+$field)}
    }
}
# PR #70 R13-F2 (round 16): the mounted-archive versions this family reads, kept distinct (one definition for every reader):
#  (a) a historical input (schema 1 or 2) is read only by its explicit migration reader and recorded as that migration's inputSchema;
#  (b) a normalized in-memory graph (loadedArchive, migratedArchive) carries the reading build's writer version;
#  (c) the writer: a producer records its build's writer as nativeSchema and every write (nativeWrite.sourceSchema/archive) carries it.
#      The selected current writer is schema 4 (MountedArchiveData.Schema = NativeMountedSaveFormat.SelectedWriterSchema) and requires
#      StepTravel; schema 3 (no StepTravel) is the previous writer, whose recorded evidence keeps its own label and exact shape;
#  (d) a parent-child relationship accepts exactly one version: the child's input is the parent's write by the same writer.
function Get-KmcChunk7CurrentWriterSchema { 4 }
function Get-KmcChunk7PreviousWriterSchema { 3 }
function Test-KmcChunk7WriterSchema($Value){(Test-KmcExactJsonInteger $Value)-and($Value-eq(Get-KmcChunk7CurrentWriterSchema)-or$Value-eq(Get-KmcChunk7PreviousWriterSchema))}
function Assert-KmcChunk7WriterSchema($Value,[string]$Label){if(-not(Test-KmcChunk7WriterSchema $Value)){throw ($Label+' is neither the current writer schema 4 nor the previous writer schema 3.')};return [int]$Value}
function Get-KmcChunk7WriterArchiveKeys([int]$Schema){$keys=@('SchemaVersion','CampaignId','AreaId','GameTimeTicks','Policy','RulesId','Pairs','Participations','Slots','Combat');if($Schema-eq(Get-KmcChunk7CurrentWriterSchema)){$keys+='StepTravel'};$keys}
# A writer graph's exact versioned field set: schema 4 requires the validated StepTravel rows, schema 3 refuses the member. Returns its version.
function Assert-KmcChunk7WriterArchive($Archive,[string]$Label){
    if($null-eq$Archive-or$null-eq$Archive.PSObject.Properties['SchemaVersion']){throw ($Label+' has no version.')}
    $schema=Assert-KmcChunk7WriterSchema $Archive.SchemaVersion ($Label+' version')
    Assert-KmcExactProperties $Archive (Get-KmcChunk7WriterArchiveKeys $schema) $Label
    if($schema-eq(Get-KmcChunk7CurrentWriterSchema)){Assert-KmcChunk7StepTravel $Archive}
    return $schema
}
# Round 18 (R13-F2): a producer that records the version of a graph it DECODED records the normalized in-memory version, which is the
# reading build's writer (this candidate normalizes every read, a genuine schema-3 input included, to 4; earlier builds normalized to 3).
# It is never the observed input version, which these observations do not carry.
function Assert-KmcChunk7NormalizedGraphVersion($Value,[string]$Label){return (Assert-KmcChunk7WriterSchema $Value ($Label+' normalized graph version'))}
# Round 17 (R16-F5): a record's advertised writer capability is the writer of its own Manual output (recorded version and graph).
function Assert-KmcChunk7ManualWriterCapability($Capability,$Write,[string]$Label){
    $writer=Assert-KmcChunk7WriterSchema $Capability.nativeWriterSchema ($Label+' writer capability')
    if($Write.sourceSchema-ne$writer-or$Write.archive.SchemaVersion-ne$writer){throw ($Label+' writer capability differs from the Manual output version.')}
}
# Round 19 (R18-F3, R18-F4): the one save-archive evidence chain shared by the UPG-01 and Finalize2 readers:
#   verified file identity (SHA-256 and length) -> the exact 'kmc-mounted-state' ZIP member -> strict raw decoding by the candidate's own
#   product codec (MountedArchiveCodec.Decode compiled from src/ at this checkout, the mechanism of chunk7\Test-Chunk7CurrentWriterReaders.ps1:
#   it bounds the member, refuses duplicate JSON names and validates the versioned shape) -> the actual SourceSchema and the normalized
#   graph -> a complete comparison with the producer's reported snapshot. The raw text reaches ConvertFrom-Json (which keeps only one of
#   two duplicate names) only after the codec has accepted it. No other parser decides what was written.
function Get-KmcChunk7ProductArchiveCodec {
    if(Test-Path variable:script:KmcChunk7ProductArchiveCodec){return $script:KmcChunk7ProductArchiveCodec}
    $repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
    $managed=Join-Path (Read-KmcJson (Join-Path (Get-KmcLabRoot) 'environment-intake.json')).requestedLayout.kingmakerInstallDir 'Kingmaker_Data\Managed'
    $probe=Join-Path $repo 'obj\current-writer-readers';[void][IO.Directory]::CreateDirectory($probe)
    foreach($stale in @(Get-ChildItem -LiteralPath $probe -Filter 'ProductArchiveCodec-*.dll' -ErrorAction SilentlyContinue)){try{Remove-Item -LiteralPath $stale.FullName -Force -ErrorAction Stop}catch{}}
    $vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    $compiler=@(& $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild/**/Bin/Roslyn/csc.exe')|Select-Object -First 1
    if([string]::IsNullOrEmpty($compiler)){throw 'The product archive codec cannot be compiled: no Roslyn compiler was found.'}
    $dll=Join-Path $probe ('ProductArchiveCodec-'+$PID+'-'+[Guid]::NewGuid().ToString('N').Substring(0,8)+'.dll')
    # The same production source set as Test-PersistenceData.ps1 and the current-writer reader suite compile (no test code).
    $sources=@('Integration/MountedSaveData.cs','Integration/SavedCombatData.cs','Domain/PairedActivationSnapshot.cs','Integration/MountedLoadAdmissionPolicy.cs','Integration/MountedArchiveData.cs','Domain/MountedControlSlotPolicy.cs','Domain/NativeMountedControl.cs','Integration/MountedArchiveCodec.cs','Integration/NativeMountedSaveFormat.cs','Integration/RetainedNativeReentryPolicy.cs','Domain/DeclaredSmallRiderBody.cs','Domain/MountedRiderProfileCatalog.cs','Domain/StockCompanionMounts.cs','Domain/MountedRiderPoseProfile.cs','Domain/PoseVector3.cs')|ForEach-Object{Join-Path $repo ('src/KingmakerMountedCombat/'+$_)}
    $output=& $compiler /nologo /target:library /langversion:7.3 "/out:$dll" "/reference:$managed\Newtonsoft.Json.dll" @sources
    if($LASTEXITCODE-ne0){throw ('The product archive codec failed to compile: '+(@($output)-join' '))}
    [void][Reflection.Assembly]::LoadFrom((Join-Path $managed 'Newtonsoft.Json.dll'));$assembly=[Reflection.Assembly]::LoadFrom($dll)
    $static=[Reflection.BindingFlags]'NonPublic,Public,Static';$instance=[Reflection.BindingFlags]'NonPublic,Public,Instance'
    $codec=$assembly.GetType('KingmakerMountedCombat.Integration.MountedArchiveCodec',$true);$read=$assembly.GetType('KingmakerMountedCombat.Integration.MountedArchiveReadResult',$true)
    $script:KmcChunk7ProductArchiveCodec=[pscustomobject]@{decode=$codec.GetMethod('Decode',$static);encode=$codec.GetMethod('Encode',$static)
        kind=$read.GetField('Kind',$instance);source=$read.GetField('SourceSchema',$instance);data=$read.GetField('Data',$instance);feedback=$read.GetField('Feedback',$instance)
        writer=[int]$assembly.GetType('KingmakerMountedCombat.Integration.MountedArchiveData',$true).GetField('Schema',$static).GetRawConstantValue()
        maximumBytes=[int]$codec.GetField('MaximumBytes',$static).GetRawConstantValue();assembly=$dll}
    return $script:KmcChunk7ProductArchiveCodec
}
# The mounted member of one hash-verified native save. Returns sourceSchema (the version actually written: 4, or the previous writer 3;
# historical 1/2 inputs and future versions are not writer output), graph and graphJson (the codec's normalized graph, re-serialized by the
# product writer), raw (the member as written, parsed only after strict acceptance), sha256 and length. Throws on any identity, container
# or decoding failure.
function Read-KmcChunk7MountedArchiveMember([string]$Path,$Sha256,$Length,[string]$Label){
    if($Sha256-isnot[string]-or$Sha256-cnotmatch'^[0-9a-f]{64}$'-or-not(Test-KmcExactJsonInteger $Length)-or$Length-le0){throw ($Label+' has no exact recorded identity (SHA-256 and length).')}
    if(-not(Test-Path -LiteralPath $Path -PathType Leaf)-or(Get-KmcSha256 $Path)-cne$Sha256-or(Get-Item -LiteralPath $Path).Length-ne$Length){throw ($Label+' bytes differ from their recorded SHA-256 and length.')}
    $codec=Get-KmcChunk7ProductArchiveCodec
    Add-Type -AssemblyName System.IO.Compression
    $json=$null;$stream=[IO.File]::Open($Path,[IO.FileMode]::Open,[IO.FileAccess]::Read,[IO.FileShare]::Read);$zip=$null
    try{
        try{$zip=[IO.Compression.ZipArchive]::new($stream,[IO.Compression.ZipArchiveMode]::Read,$true)}catch{throw ($Label+' is not a ZIP save archive.')}
        $entries=@($zip.Entries|Where-Object{$_.FullName-ceq'kmc-mounted-state'})
        if($entries.Count-ne1-or$entries[0].Length-le0-or$entries[0].Length-gt$codec.maximumBytes){throw ($Label+' lacks exactly one bounded kmc-mounted-state member.')}
        # R19-F3 (round 20): the production byte semantics (NativeMountedSaveStorage.Read): the bounded member bytes, their actual length equal to
        # the declared size, then strict UTF-8 GetString (new UTF8Encoding(false, true)). No byte-order-mark detection: a UTF-16 member is not
        # UTF-8 and is refused, and a UTF-8 BOM is kept as U+FEFF, which the product codec then refuses exactly as the product does.
        $declared=[long]$entries[0].Length;$bytes=[byte[]]::new($codec.maximumBytes+1);$count=0;$in=$entries[0].Open()
        try{while($count-lt$bytes.Length){$n=$in.Read($bytes,$count,$bytes.Length-$count);if($n-le0){break};$count+=$n}}finally{$in.Dispose()}
        if($count-ne$declared){throw ($Label+' mounted member length differs from its declared size.')}
        try{$json=[Text.UTF8Encoding]::new($false,$true).GetString($bytes,0,$count)}catch{throw ($Label+' mounted member is not valid UTF-8.')}
    }finally{if($zip){$zip.Dispose()};$stream.Dispose()}
    if((Get-KmcSha256 $Path)-cne$Sha256){throw ($Label+' changed while its member was read.')}
    $result=$codec.decode.Invoke($null,@([string]$json));$kind=$codec.kind.GetValue($result).ToString()
    if($kind-cne'Current'){throw ($Label+' mounted member is refused by the product codec ('+$kind+'): '+[string]$codec.feedback.GetValue($result))}
    $source=$codec.source.GetValue($result)
    if(-not(Test-KmcChunk7WriterSchema $source)){throw ($Label+' mounted member was written as schema '+$source+', which is not a writer format (4, or the previous writer 3).')}
    try{$graphJson=[string]$codec.encode.Invoke($null,@($codec.data.GetValue($result)))}catch{throw ($Label+' decoded member cannot be re-encoded by the product writer: '+$_.Exception.Message)}
    [pscustomobject]@{sourceSchema=[int]$source;graph=($graphJson|ConvertFrom-Json);graphJson=$graphJson;raw=($json|ConvertFrom-Json);sha256=$Sha256;length=[long]$Length}
}
# JSON comparison that ignores only the lexical form of numbers (the writer emits 0.0 where a decoded copy may carry 0).
function ConvertTo-KmcChunk7NumericCanonical($Value){(ConvertTo-KmcChunk7Canonical $Value)-replace'(\.\d*?[1-9])0+(?=[,\]}])','$1'-replace'(\d)\.0+(?=[,\]}])','$1'}
# The explicit version-appropriate view of a decoded member. A build normalizes every read to its own writer version, so a producer's
# snapshot of its own write is recorded at the version it wrote: version 4 is the decoded graph itself; version 3 (an earlier build's
# writer) is that graph without the only schema-4 additions (the version number and StepTravel). Nothing else is normalized.
function Get-KmcChunk7ArchiveMemberView($Member,[int]$Version){
    $view=$Member.graphJson|ConvertFrom-Json
    if($Version-eq(Get-KmcChunk7PreviousWriterSchema)){$view.SchemaVersion=$Version;$view.PSObject.Properties.Remove('StepTravel')}
    elseif($Version-ne(Get-KmcChunk7CurrentWriterSchema)){throw ('No archive view for version '+$Version+'.')}
    $view
}
# The complete comparison: the snapshot's exact versioned field set, its version against the member's ACTUAL source schema (compared
# separately), then every field of the decoded member's view against the snapshot. Returns the written version.
function Assert-KmcChunk7ArchiveMemberSnapshot($Member,$Snapshot,[string]$Label){
    $version=Assert-KmcChunk7WriterArchive $Snapshot ($Label+' reported snapshot')
    if($Member.sourceSchema-ne$version){throw ($Label+': the reported snapshot is version '+$version+' but its archive member was written as schema '+$Member.sourceSchema+'.')}
    if((ConvertTo-KmcChunk7NumericCanonical (Get-KmcChunk7ArchiveMemberView $Member $version))-cne(ConvertTo-KmcChunk7NumericCanonical $Snapshot)){throw ($Label+': the reported snapshot differs from the decoded archive member.')}
    return $version
}
. (Join-Path $PSScriptRoot 'Chunk7CombatPersistenceEvidence.ps1')
. (Join-Path $PSScriptRoot 'Chunk7AreaPersistenceEvidence.ps1')
. (Join-Path $PSScriptRoot 'Chunk7OwnerSeedAreaEvidence.ps1')
. (Join-Path $PSScriptRoot 'Chunk7ManticoreFixtureEvidence.ps1')
. (Join-Path $PSScriptRoot 'Chunk7Schema1PersistenceEvidence.ps1')
. (Join-Path $PSScriptRoot 'Chunk7OwnedSchema1Evidence.ps1')
. (Join-Path $PSScriptRoot 'Chunk7OwnedSchema2Evidence.ps1')
. (Join-Path $PSScriptRoot 'Chunk7CurrentMigrationEvidence.ps1')
. (Join-Path $PSScriptRoot 'Chunk7RepeatedWorldEvidence.ps1')
. (Join-Path $PSScriptRoot 'Chunk7CapitalArrivalEvidence.ps1')
. (Join-Path $PSScriptRoot 'Chunk7SaveBoundaryEvidence.ps1')
. (Join-Path $PSScriptRoot 'Finalize5CompanionEvidence.ps1')
. (Join-Path $PSScriptRoot 'Finalize6FallsEvidence.ps1')
. (Join-Path $PSScriptRoot 'Finalize6RiderFallEvidence.ps1')
. (Join-Path $PSScriptRoot 'Finalize6PinnedFallSource.ps1')
# Sprint 5: the same exploration Manual route with a Riding Dog pair as its second pair.
function Get-KmcChunk7SecondPairProfile($Request){ if($Request.persistenceCase-cin@('riding-dog-exploration-manual','companion-names-tack-manual')){'small-halfling-female-ridingdog-v1'}else{'medium-humanoid-horse-v1'} }
function Get-KmcChunk7PersistenceCases { @('mounted-charge-tb-committed-manual','integrated-tb-feat-charge-manual','mounted-combat-feat-tb-debt-manual','mounted-shield-tb-manual','multi-exploration-manual','riding-dog-exploration-manual','companion-names-tack-manual','rider-fall-integration-manual','paladin-bond-exploration-manual','multi-exploration-quick','multi-exploration-auto','multi-rt-debt-manual','multi-tb-debt-manual','zero-mounted-tb-retained-manual','legacy-mounted-pending-tb-manual','pending-schema3-control-manual','multi-area-autosave','legacy-schema1-resave-manual','multi-exploration-three-loads-manual','multi-exploration-three-area-transfers-manual','multi-exploration-capital-arrival-manual','multi-exploration-capital-arrival-cold-manual','multi-nonselected-mount-unsettled-manual','multi-owned-worker-cancel-manual','owned-schema1-manual','owned-schema1-resave-manual','owned-schema1-current-manual','owned-schema2-pending-current-manual','multi-malformed-refusal-manual','multi-future-refusal-manual','owner-seed-manticore-fixture-manual','owner-seed-tomb-door-fixture-manual','owner-seed-thorn-river-door-fixture-manual','manticore-fixture-cold-manual','multi-exploration-rotation-quick','multi-exploration-overwrite-manual') }
# Sprint 1 slot rotation: the owner-seed checkpoint producer overwrites its selected output through
# ordinary saves (the QuickSave handler body, or SaveGame on the existing Manual). Writes after the
# first are native replacement commits; the final bytes at the unchanged leaf are the receipt.
function Get-KmcChunk7SlotRotationCases { @('multi-exploration-rotation-quick','multi-exploration-overwrite-manual') }
function Test-KmcChunk7SlotRotationCase([string]$Case) { $Case -cin (Get-KmcChunk7SlotRotationCases) }
function Get-KmcChunk7SlotRotationWrites([string]$Case) { if($Case-ceq'multi-exploration-rotation-quick'){return 3}; if($Case-ceq'multi-exploration-overwrite-manual'){return 2}; return 0 }
function Test-KmcChunk7PersistenceScenario([string]$Scenario) { $Scenario -cin @('chunk7-persistence-save','chunk7-persistence-load') }
function Get-KmcChunk7PersistenceRows {
    @('chunk7-persistence-save','chunk7-persistence-load','F6-rider-fall-rt-producer','C7-persistence-cold-post-fall-identity-and-no-prepare','C7-persistence-two-native-mounts','C7-persistence-native-category-all-pair-archive',
      'C7-persistence-cold-all-pair-identity-and-no-prepare','C7-persistence-nonselected-mount-save-deferral','C7-persistence-owned-worker-cancel-drain','C7-persistence-three-native-loads','C7-persistence-three-native-area-transfers','C7-persistence-capital-arrival-retirement','C7-persistence-capital-arrival-native-manual','C7-persistence-capital-arrival-cold','C7-persistence-owned-schema1-source','C7-persistence-owner-seed-restored-start','C7-persistence-schema1-native-restoration','C7-persistence-schema1-native-resave','C7-persistence-schema2-native-resave','C7-persistence-native-continuation','C7-persistence-all-pair-area-before-autosave','C7-persistence-one-native-mount-legacy-source','C7-persistence-native-combat-continuation','C7-persistence-cleanup','C7-persistence-runtime','C7-persistence-interrupted','C7-persistence-owner-seed-derived-cold-identity','C7-persistence-current-migration-native-load','C7-persistence-current-migration-continuation','C7-persistence-real-entry-load-refusal','C7-persistence-manticore-fixture-native-manual','C7-persistence-tomb-door-fixture-native-manual','C7-persistence-thorn-river-door-fixture-native-manual','C7-persistence-manticore-manual-cold-identity',
      'C7-persistence-six-native-mounts','C7-persistence-six-mounted-archive','C7-persistence-six-native-continuation','C7-persistence-native-slot-rotation','C7-persistence-feat-debt-renewal','C7-persistence-charge-committed-renewal')
}
function Get-KmcChunk7PersistenceType([string]$Case) {
    if($Case-cnotin(Get-KmcChunk7PersistenceCases)){throw 'Undeclared Chunk 7 native persistence case.'}
    if($Case.EndsWith('-quick',[StringComparison]::Ordinal)){return 'Quick'}
    if($Case-ceq'multi-area-autosave'-or$Case.EndsWith('-auto',[StringComparison]::Ordinal)){return 'Auto'}
    return 'Manual'
}
function Get-KmcChunk7PersistenceLeaf([string]$Case) {
    $type=Get-KmcChunk7PersistenceType $Case
    if($Case-ceq'legacy-schema1-resave-manual'){return 'Manual_813_KMC_C7_SCHEMA1.zks'}
    if($type-ceq'Manual'){return 'Manual_300_KMC_C7_WORLD.zks'}
    return ($type+'_1.zks')
}
function Get-KmcChunk7ExpectedArchiveArea($Request) {
    if($Request.persistenceCase-ceq'owner-seed-tomb-door-fixture-manual'){Assert-KmcChunk7TombSelection $Request;return '81b13ce8765469045864ffb878b0944b'}
    if($Request.persistenceCase-ceq'owner-seed-thorn-river-door-fixture-manual'){Assert-KmcChunk7ThornRiverSelection $Request;return '7d72372ade2f14448a3fec6d61e06bd8'}
    if($Request.persistenceCase-cin@('owner-seed-manticore-fixture-manual','manticore-fixture-cold-manual')){if($Request.persistenceCase-ceq'owner-seed-manticore-fixture-manual'){Assert-KmcChunk7ManticoreSelection $Request}else{Assert-KmcChunk7OwnedPairsDescriptor $Request};return '314e8c3b15b896a4f847c85f9250f02b'}
    if($Request.persistenceCase-ceq'multi-area-autosave'){Assert-KmcChunk7AreaTarget $Request;return [string]$Request.persistenceAreaTarget.area}
    if(Test-KmcChunk7CapitalCase $Request.persistenceCase){return Get-KmcChunk7CapitalArrivalArea}
    return [string](Get-KmcChunk7SelectedFixture $Request).area
}
function Assert-KmcChunk7AreaTarget($Request) {
    if($Request.persistenceCase-cne'multi-area-autosave'){return}
    $t=$Request.persistenceAreaTarget
    $sourceArea=if(Test-KmcChunk7OwnedPairsScenario $Request.scenario){$Request.ownedPairs.sourceArea}else{$Request.fixture.working.area}
    Assert-KmcExactProperties $t @('enterPoint','area','autoSaveMode') 'Chunk 7 area target'
    if($t.enterPoint-isnot[string]-or$t.area-isnot[string]-or$t.enterPoint-cnotmatch'^[0-9a-f]{32}$'-or$t.area-cnotmatch'^[0-9a-f]{32}$'-or
       $t.enterPoint-ceq$t.area-or$t.enterPoint-ceq('0'*32)-or$t.area-ceq('0'*32)-or$t.area-ceq$sourceArea-or$t.autoSaveMode-isnot[string]-or$t.autoSaveMode-cne'AfterEntry'){throw 'Chunk 7 area autosave requires an exact distinct AfterEntry destination.'}
}
function Assert-KmcChunk7PersistenceNativeActor($Actor) {
    Assert-KmcExactProperties $Actor @('Id','Standard','Move','Swift','Initiative','Reaction','ReactionsRemaining','LastSurpriseTicks') 'Chunk 7 native actor debt'
    $id=[Guid]::Empty
    if($Actor.Id-isnot[string]-or-not[Guid]::TryParse($Actor.Id,[ref]$id)-or$id-eq[Guid]::Empty){throw 'Native actor ID invalid.'}
    foreach($field in @('Standard','Move','Swift','Initiative','Reaction')) {
        if(-not(Test-KmcChunk7FiniteNumber $Actor.$field)-or$Actor.$field-lt0-or$Actor.$field-gt86400){throw 'Native debt is missing, nonnumeric, nonfinite or out of bounds.'}
    }
    if(-not(Test-KmcExactJsonInteger $Actor.ReactionsRemaining)-or$Actor.ReactionsRemaining-lt0-or$Actor.ReactionsRemaining-gt1024-or
       -not(Test-KmcExactJsonInteger $Actor.LastSurpriseTicks)-or$Actor.LastSurpriseTicks-lt0){throw 'Native reaction or surprise debt differs.'}
}
function Assert-KmcChunk7PersistenceArchive($Archive,$Request) {
    $partialSlots=$Request.persistenceCase-ceq'multi-nonselected-mount-unsettled-manual'
    $slotCount=if($partialSlots){2}else{4}
    $postF2=Test-KmcChunk7PostF2Slots $Request
    [void](Assert-KmcChunk7WriterArchive $Archive 'Chunk 7 native archive')
    if($Archive.CampaignId-cne(Get-KmcChunk7SelectedFixture $Request).gameId-or
       $Archive.AreaId-cne(Get-KmcChunk7ExpectedArchiveArea $Request)-or-not(Test-KmcExactJsonInteger $Archive.GameTimeTicks)-or$Archive.GameTimeTicks-lt0-or
       $Archive.Policy-cne'rider-principal-distinct-native-v1'-or$Archive.RulesId-cne'crpg-transport-v1'-or$Archive.Pairs-isnot[Array]-or$Archive.Pairs.Count-ne2-or
       $Archive.Participations-isnot[Array]-or$Archive.Participations.Count-ne0-or$null-ne$Archive.Combat-or$Archive.Slots-isnot[Array]-or(-not$postF2-and$Archive.Slots.Count-ne$slotCount)-or($postF2-and($Archive.Slots.Count-lt2-or$Archive.Slots.Count-gt6))){
        throw 'Exploration native archive omitted owners, invented combat/retained state or changed version/policy/slots.'
    }
    $ids=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $owners=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach($pair in $Archive.Pairs) {
        Assert-KmcExactProperties $pair @('PairId','Generation','ProfileId','Rider','Mount') 'Chunk 7 native pair'
        $owner=[Guid]::Empty
        if(-not[Guid]::TryParse([string]$pair.PairId,[ref]$owner)-or$owner-eq[Guid]::Empty-or-not$owners.Add($owner.ToString('N'))-or
           -not(Test-KmcExactJsonInteger $pair.Generation)-or$pair.Generation-le0){throw 'Stable native owner identity or generation invalid.'}
        foreach($actor in @($pair.Rider,$pair.Mount)) {
            Assert-KmcChunk7PersistenceNativeActor $actor
            if(-not$ids.Add(([Guid]$actor.Id).ToString('N'))){throw 'Actor has duplicate or cross-role mounted custody.'}
        }
    }
    if(Test-KmcChunk7OwnedPairsScenario $Request.scenario){
        Assert-KmcChunk7OwnedPairsDescriptor $Request;$roles=Get-KmcChunk7OwnedPairIds $Request
        $first=@($Archive.Pairs|Where-Object{$_.Rider.Id-ceq$roles[0]});$second=@($Archive.Pairs|Where-Object{$_.Rider.Id-ceq$roles[2]})
        if($first.Count-ne1-or$second.Count-ne1-or$first[0].Mount.Id-cne$roles[1]-or$second[0].Mount.Id-cne$roles[3]){throw 'Native archive substituted inherited rider/mount roles.'}
        foreach($pair in @($first[0],$second[0])){if($pair.ProfileId-isnot[string]-or$pair.ProfileId-cnotmatch'^[a-z0-9][a-z0-9.-]{0,127}$'){throw 'Inherited archive profile token invalid.'}}
    }else{
    $first=@($Archive.Pairs|Where-Object ProfileId -CEQ 'medium-humanoid-mammoth-v1')
    $second=@($Archive.Pairs|Where-Object ProfileId -CEQ (Get-KmcChunk7SecondPairProfile $Request))
    if($first.Count-ne1-or$second.Count-ne1-or$first[0].Rider.Id-cne'b6628a77-4962-47a4-a17c-88d9836fc9d5'-or
       $first[0].Mount.Id-cne'd79a4f6c-b74e-4868-95bd-533899131acb'-or$second[0].Rider.Id-cne'd17c8fd0-6627-40c4-bf9a-024cf001c1f7'){
        throw 'Native archive actor/profile roles differ from the exact qualified fixture.'
    }
    }
    $slotIds=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    foreach($slot in $Archive.Slots) {
        Assert-KmcExactProperties $slot @('ActorId','Index','Kind') 'Chunk 7 native slot'
        if($slot.ActorId-cnotin@($first[0].Rider.Id,$second[0].Rider.Id)-or-not(Test-KmcExactJsonInteger $slot.Index)-or$slot.Index-lt0-or$slot.Index-gt127-or
           -not(Test-KmcExactJsonInteger $slot.Kind)-or$slot.Kind-cnotin$(if($postF2){@(2,3,6,7)}else{@(2,3)})-or($slot.Kind-eq7-and$slot.Index-ne0)-or($slot.Kind-ne7-and-not$slotIds.Add($slot.ActorId+':'+$slot.Index))){throw 'Owned native control slot invalid or duplicated.'}
    }
    foreach($rider in @($first[0].Rider.Id,$second[0].Rider.Id)) {
        $kinds=@($Archive.Slots|Where-Object ActorId -CEQ $rider|ForEach-Object{$_.Kind}|Sort-Object)
        if($postF2){if(@($kinds|Where-Object{$_-eq6}).Count-gt1-or@($kinds|Where-Object{$_-eq7}).Count-gt1){throw 'Each pair must retain its exact declared native controls.'};$kinds=@($kinds|Where-Object{$_-in@(2,3)})}
        $expectedKinds=if($partialSlots-and$rider-ceq$second[0].Rider.Id){''}elseif($postF2){'3'}else{'2,3'}
        if(($kinds-join',')-cne$expectedKinds){throw 'Each pair must retain its exact declared native controls.'}
    }
}
function Test-KmcChunk7PostF2Slots($Request){ $Request.persistenceCase-cin@('companion-names-tack-manual','rider-fall-integration-manual') }
function Assert-KmcChunk7PersistenceSnapshot($Snapshot,$Archive,[string]$Label,[bool]$PostF2=$false) {
    if($Snapshot.label-cne$Label-or$Snapshot.owners-isnot[Array]-or$Snapshot.owners.Count-ne2-or$Snapshot.actors-isnot[Array]-or$Snapshot.actors.Count-ne4){throw 'All-pair native snapshot incomplete.'}
    Assert-KmcChunk7NativeCounters $Snapshot @('semanticRestores','presentationRestores','nativePostLoads','snapshots','nativeCastRequests')
    Assert-KmcChunk7NativeCounters $Snapshot.controls @('DuplicateFactCount','ManagedHotbarSlotCount')
    Assert-KmcChunk7Boolean $Snapshot.controls.SerializationSuspended $false
    foreach($owner in $Snapshot.owners){Assert-KmcChunk7NativeCounters $owner @('generation')}
    $native=@($Archive.Pairs|ForEach-Object{$_.Rider;$_.Mount})
    foreach($pair in $Archive.Pairs) {
        $row=@($Snapshot.owners|Where-Object{([Guid]$_.ownerId)-eq([Guid]$pair.PairId)})
        if($row.Count-ne1-or$row[0].generation-ne$pair.Generation-or$row[0].riderId-cne$pair.Rider.Id-or$row[0].mountId-cne$pair.Mount.Id-or$row[0].state-cne'Active'){
            throw 'Stable owner, generation or native actor mapping changed across the archive boundary.'
        }
    }
    if(-not(Test-KmcExactJsonInteger $Snapshot.gameTicks)-or$Snapshot.gameTicks-lt$Archive.GameTimeTicks){throw 'Native restored clock precedes the saved snapshot.'}
    $elapsed=([double]$Snapshot.gameTicks-[double]$Archive.GameTimeTicks)/10000000.0
    if($elapsed-gt30){throw 'Native debt comparison escaped its bounded observation window.'}
    foreach($a in $native) {
        $row=@($Snapshot.actors|Where-Object{$_.native.Id-ceq$a.Id})
        if($row.Count-ne1){throw 'Native actor debt snapshot omitted or duplicated an actor.'}
        $b=$row[0].native;Assert-KmcChunk7PersistenceNativeActor $b
        Assert-KmcChunk7Boolean $row[0].inCombat $false
        foreach($field in @('Standard','Move','Swift','Initiative','Reaction')) {
            if([double]$b.$field-gt[double]$a.$field+0.001-or[double]$b.$field+$elapsed+0.001+($elapsed*0.1)-lt[double]$a.$field){throw 'Native cooldown changed beyond elapsed native clock progress.'}
        }
        if($a.ReactionsRemaining-ne$b.ReactionsRemaining-or$a.LastSurpriseTicks-ne$b.LastSurpriseTicks){throw 'Native reaction/surprise history changed across restoration.'}
    }
    if($Snapshot.controls.DuplicateFactCount-ne0-or$Snapshot.controls.SerializationSuspended-ne$false-or$(if($PostF2){$Snapshot.controls.ManagedHotbarSlotCount-lt@($Archive.Slots|Where-Object{$_.Kind-ne7}).Count}else{$Snapshot.controls.ManagedHotbarSlotCount-ne$Archive.Slots.Count})){throw 'Native control restoration differs.'}
}
function Assert-KmcChunk7PersistenceObservation($Request,$Artifact,[string]$Status) {
    Assert-KmcChunk7ArtifactEnvelope $Request $Artifact 'chunk7-persistence-evidence'
    Assert-KmcChunk7NativeCounters $Artifact @('schemaVersion')
    if($Status-cne'PASS'){return}
    if($null-ne$Artifact.observations.PSObject.Properties['manticoreFixturePreparation']-and-not(Test-KmcChunk7ManticoreFixture $Request)){throw 'Another persistence case supplied Manticore fixture preparation.'}
    if($null-ne$Artifact.observations.PSObject.Properties['tombDoorFixturePreparation']-and-not(Test-KmcChunk7TombFixture $Request)){throw 'Another persistence case supplied Tomb fixture preparation.'}
    if($null-ne$Artifact.observations.PSObject.Properties['thornRiverDoorFixturePreparation']-and-not(Test-KmcChunk7ThornRiverFixture $Request)){throw 'Another persistence case supplied Thorn River fixture preparation.'}
    if($null-ne$Artifact.observations.PSObject.Properties['manticoreManualCold']-and-not(Test-KmcChunk7ManticoreManualCold $Request)){throw 'Another persistence case supplied Manticore Manual cold proof.'}
    $doorInventoryCase=$Request.persistenceCase-ceq'multi-area-autosave'-or(Test-KmcChunk7ManticoreManualCold $Request)
    if($null-ne$Artifact.observations.PSObject.Properties['areaDoorInventory']-and-not$doorInventoryCase){throw 'Native door inventory belongs only to an admitted area continuation.'}
    if(Test-KmcChunk7OwnerSeedCurrentCheckpoint $Request.persistenceCase){Assert-KmcChunk7CurrentMigrationObservation $Request $Artifact;return}
    if(Test-KmcOwnedSchema1Case $Request.persistenceCase){Assert-KmcOwnedSchema1Observation $Request $Artifact;return}
    if(Test-KmcChunk7RepeatedWorldCase $Request.persistenceCase){Assert-KmcChunk7RepeatedWorldObservation $Request $Artifact;return}
    if(Test-KmcChunk7CapitalArrivalCase $Request.persistenceCase){Assert-KmcChunk7CapitalArrivalObservation $Request $Artifact;return}
    if(Test-KmcChunk7CapitalColdCase $Request.persistenceCase){Assert-KmcChunk7CapitalColdObservation $Request $Artifact;return}
    if($Request.persistenceCase-ceq'legacy-schema1-resave-manual'){Assert-KmcChunk7Schema1Observation $Request $Artifact;return}
    if(Test-KmcChunk7CombatPersistenceCase $Request.persistenceCase){Assert-KmcChunk7CombatPersistenceObservation $Request $Artifact;return}
    if((Test-KmcChunk7OwnedPairsScenario $Request.scenario)-and(Test-KmcChunk7SixPairPersistence $Request)){Assert-KmcChunk7SixPairPersistenceObservation $Request $Artifact;return}
    if($Request.persistenceCase-ceq'rider-fall-integration-manual'){Assert-KmcFinalize6RiderFallObservation $Request $Artifact;return}
    if($Artifact.status-cne'PASS'){throw 'Native persistence artifact failed.'}
    $o=$Artifact.observations;$cold=(Get-KmcChunk7SelectedScenario $Request)-ceq'chunk7-persistence-load'
    if(-not(Test-KmcChunk7LoadRefusal $Request)-and$null-ne$o.PSObject.Properties['loadRefusal']){throw 'Another persistence case supplied native refusal evidence.'}
    if($Request.persistenceCase-ceq'companion-names-tack-manual'){Assert-KmcFinalize5CompanionNames $Request $o $cold}
    if($Request.persistenceCase-cin@('riding-dog-exploration-manual','companion-names-tack-manual')-and$cold){
        $d=$o.ridingDogCold
        if($null-eq$d-or$d.restoredProfile-cne'small-halfling-female-ridingdog-v1'-or$d.mountBlueprint-cne'b7a14f25d3c94e0d8e6f1a2c5d90e431'-or$d.mountEffectiveSize-cne'Medium'-or
           $d.riderEffectiveSize-cne'Small'-or$d.dismounted-ne$true-or$d.remounted-ne$true-or$d.owner-cne'd17c8fd0-6627-40c4-bf9a-024cf001c1f7'-or$d.featureSourced-ne$true){throw 'The cold Riding Dog pair lost its identity, size, owner or usable controls.'}
        foreach($view in 'dog-cold-restored-side','dog-cold-restored-other','dog-cold-remounted-side'){if(@($d.shots|Where-Object{$_.name-ceq$view-and$null-eq$_.PSObject.Properties['error']}).Count-ne1){throw ('The cold Riding Dog view is missing: '+$view)}}
    }
    if($Request.persistenceCase-ceq'paladin-bond-exploration-manual'){Assert-KmcSprint8PaladinPersistence $o $cold}
    Assert-KmcChunk7NativeCounters $o @('nativeSchema','nativeCapacity','processId')
    $owned=Test-KmcChunk7OwnedPairsScenario $Request.scenario
    if($owned){
        Assert-KmcChunk7InheritedEvidence $Request $o
        if(-not(Test-KmcChunk7PersistenceScenario (Get-KmcChunk7SelectedScenario $Request))-or$o.checkpoint-isnot[string]-or$o.checkpoint-cne$Request.persistenceCase-or$null-ne$o.sourceWorkingSha256-or-not(Test-KmcChunk7WriterSchema $o.nativeSchema)-or-not(Test-KmcChunk7NativePairCapacity $o.nativeCapacity)-or-not(Test-KmcExactJsonInteger $o.processId)-or$o.processId-le0){throw 'Inherited native persistence case or capability differs.'}
        Assert-KmcBootstrapInventoryString $o.inheritedManualSha256 $Request.ownedPairs.sourceArchiveSha256
    }else{
    if(-not(Test-KmcChunk7PersistenceScenario (Get-KmcChunk7SelectedScenario $Request))-or$Request.persistenceCase-cnotin(Get-KmcChunk7PersistenceCases)-or
       $o.checkpoint-cne$Request.persistenceCase-or$o.sourceWorkingSha256-cne$Request.fixture.working.sha256-or
       $o.sourceWorkingSha256-cne'5eb4e0b4cbd8d60dc879a02ff71aadfde3f517304754857f0cc68d0f9a93f1c6'-or
       -not(Test-KmcChunk7WriterSchema $o.nativeSchema)-or-not(Test-KmcChunk7NativePairCapacity $o.nativeCapacity)-or-not(Test-KmcExactJsonInteger $o.processId)-or$o.processId-le0){throw 'Native persistence family/fixture/capability identity differs.'}
    }
    Assert-KmcChunk7Boolean $o.cold $cold
    Assert-KmcChunk7Boolean $o.nativeProgressionRequiresExternalWorkingRestoration (-not$owned)
    Assert-KmcChunk7Boolean $o.ordinaryRespecProven $false
    Assert-KmcChunk7Boolean $o.combatDebtProof $false
    $archive=if($cold){$o.loadedArchive}else{$o.nativeWrite.archive}
    Assert-KmcChunk7PersistenceArchive $archive $Request
    # R13-F2 (round 16): the written graph and the normalized cold graph both carry this build's writer version.
    if($archive.SchemaVersion-ne$o.nativeSchema){throw 'Native persistence archive version differs from the build''s writer schema.'}
    if($owned){Assert-KmcChunk7OwnedArchiveProfiles $Request $o $archive;if(-not$cold){Assert-KmcChunk7OwnedOutputEvidence $Request $o}}
    $seedCheckpointSave=$owned-and-not$cold-and(Test-KmcChunk7OwnedPairsSeedCheckpointSave $Request)
    if(-not$seedCheckpointSave-and($null-ne$o.PSObject.Properties['mountedStart']-or$null-ne$o.PSObject.Properties['ownerSeedCheckpointSource']-or$null-ne$o.PSObject.Properties['ownerSeedCheckpointPreparation'])){throw 'Only the owner-seed checkpoint producer may carry a restored mounted start or native preparation.'}
    # Owner-seed-derived cold load: the restored world compared with its pinned producer runtime.
    $derivedCold=$owned-and$cold-and((Test-KmcChunk7OwnedPairsSeedDerivedLoad $Request)-or(Test-KmcChunk7LoadRefusal $Request))
    if(Test-KmcChunk7ManticoreManualCold $Request){Assert-KmcChunk7ManticoreManualColdObservation $Request $o $archive
    }elseif($derivedCold){Assert-KmcChunk7OwnerSeedDerivedColdObservation $Request $o $archive}elseif($null-ne$o.PSObject.Properties['ownerSeedDerivedCold']){throw 'Only the owner-seed-derived consumer may carry its cold proof.'}
    $label=if($cold){'cold-restored-before-input'}else{'native-write-complete'}
    $snapshot=@($o.snapshots|Where-Object label -CEQ $label)
    if($snapshot.Count-ne1){throw 'Exact archive completion snapshot is missing or duplicated.'}
    Assert-KmcChunk7PersistenceSnapshot $snapshot[0] $archive $label (Test-KmcChunk7PostF2Slots $Request)
    if($cold) {
        if((ConvertTo-KmcChunk7Canonical $o.loadedDescriptor)-cne(ConvertTo-KmcChunk7Canonical $Request.persistenceLoad)-or
           $snapshot[0].semanticRestores-ne4-or$snapshot[0].presentationRestores-ne2-or$snapshot[0].nativePostLoads-ne4-or$snapshot[0].snapshots-ne0-or$snapshot[0].nativeCastRequests-ne0-or
           $snapshot[0].archivePhase-cne'all-pair-presentation-restored'-or@($o.inputs).Count-ne0){throw 'Cold load substituted its source or replayed a Mount.'}
        $probe=$o.coldRestoration
        Assert-KmcChunk7NativeCounters $probe @('maximumEvents','dropped','errors')
        Assert-KmcChunk7Boolean $probe.complete $true;Assert-KmcChunk7Boolean $probe.installedBeforeWorldLoad $true
        if($probe.contract-cne'chunk7-native-restoration-entry-observer-v1'-or$probe.maximumEvents-ne2048-or$probe.dropped-ne0-or$probe.errors-ne0-or
           $probe.prepareMetric-cne'native-method-entries-including-production-refused-attempts'-or@($probe.hooks).Count-ne4){throw 'Cold native preparation observer incomplete or wrong.'}
        $ids=@($archive.Pairs|ForEach-Object{$_.Rider.Id;$_.Mount.Id})
        if(@($probe.events|Where-Object{$_.actorId-cin$ids-and$_.kind-cin@('prepare-before','round-before')}).Count-ne0){throw 'Cold load entered native preparation or a new round.'}
        foreach($id in $ids) {foreach($kind in @('restore-debt-before','restore-debt-after')) {
            if(@($probe.events|Where-Object{$_.actorId-ceq$id-and$_.kind-ceq$kind}).Count-ne1){throw 'Native debt restore was not observed once for each actor.'}
        }}
        $prepare=@($probe.hooks|Where-Object{$_.declaringType-ceq'TurnBased.Controllers.TurnController'-and$_.method-ceq'Prepare'-and$_.token-ceq'06000C3C'})
        if($prepare.Count-ne1-or$prepare[0].moduleMvid-cne'07fa1e4d-8618-41b3-9b8d-faa17d3b26f7'){throw 'Preparation hook differs from installed native contract.'}
        $round=@($probe.hooks|Where-Object{$_.token-ceq'0600939D'-and$_.moduleMvid-ceq'07fa1e4d-8618-41b3-9b8d-faa17d3b26f7'})
        if($round.Count-ne1){throw 'Native round observer token differs.'}
        foreach($method in @('RestoreActor','RestoreDebt')) {
            $hook=@($probe.hooks|Where-Object{$_.declaringType-ceq'KingmakerMountedCombat.Integration.NativeCombatActorPersistence'-and$_.method-ceq$method-and$_.moduleMvid-ceq$Request.dllMvid})
            if($hook.Count-ne1){throw 'Supplemental restore observer is not bound to the exact candidate method.'}
        }
        foreach($savedActor in @($archive.Pairs|ForEach-Object{$_.Rider;$_.Mount})) {
            $after=@($probe.events|Where-Object{$_.actorId-ceq$savedActor.Id-and$_.kind-ceq'restore-debt-after'})[0]
            if($after.restorePhase-cne'validated-before-native-mutation'-or(ConvertTo-KmcChunk7Canonical $after.debt)-cne(ConvertTo-KmcChunk7Canonical $savedActor)){
                throw 'Exact post-restore native debt differs from the whole-graph validated source.'
            }
        }
    } else {
        $type=Get-KmcChunk7PersistenceType $Request.persistenceCase
        Assert-KmcChunk7NativeCounters $o.nativeWrite @('snapshotCount')
        $rotation=(Test-KmcChunk7OwnedPairsScenario $Request.scenario)-and$Request.ownedPairs.case-ceq'owner-seed-checkpoint-save'-and(Test-KmcChunk7SlotRotationCase $Request.persistenceCase)
        if($o.nativeWrite.nativeType-cne$type-or$o.nativeWrite.operation-cne'None'-or$o.nativeWrite.snapshotCount-ne$(if($Request.persistenceCase-ceq'multi-owned-worker-cancel-manual'){2}elseif($rotation){Get-KmcChunk7SlotRotationWrites $Request.persistenceCase}else{1})-or
           $o.nativeWrite.sha256-cnotmatch'^[0-9a-f]{64}$'-or-not(Test-KmcExactJsonInteger $o.nativeWrite.length)-or
           $o.nativeWrite.length-le0-or$o.nativeWrite.length-gt256MB){throw 'Native save category/completion identity differs.'}
        if($Request.persistenceCase-ceq'multi-area-autosave'){
            if(@($o.PSObject.Properties.Name)-ccontains'saveRequested'){throw 'Native AfterEntry autosave was replaced with an explicit save request.'}
            Assert-KmcChunk7Boolean $o.nativeWrite.nativeCallback $false
            Assert-KmcChunk7AreaAutosave $Request $o $archive
        }else{
            Assert-KmcChunk7NativeCounters $o.saveRequested @('snapshotCount')
            if($o.saveRequested.nativeType-cne$type-or$o.saveRequested.snapshotCount-ne0){throw 'Explicit native save request differs.'}
            # The final bytes of a slot rotation are the handler-route overwrite's: no callback.
            Assert-KmcChunk7Boolean $o.nativeWrite.nativeCallback ($Request.persistenceCase-cne'multi-owned-worker-cancel-manual'-and-not$rotation)
            Assert-KmcChunk7Boolean $o.saveRequested.nativeSaveAllowed $true
            Assert-KmcChunk7Boolean $o.saveRequested.newSlot $true
            if($rotation){Assert-KmcChunk7SlotRotationEvidence $Request $o}
        }
        $inputs=@($o.inputs)
        # Owner-seed checkpoint producer: the verified restored mounted start replaces both native Mount inputs.
        if($seedCheckpointSave){Assert-KmcChunk7OwnerSeedCheckpointStart $Request $o $archive}else{
        if($inputs.Count-ne2){throw 'Two actual native Mount inputs are required.'}
        $pairs=@($archive.Pairs|Sort-Object ProfileId -Descending)
        if($owned){$roles=Get-KmcChunk7OwnedPairIds $Request;$expected=@(@('mount-mammoth',$roles[0],$roles[1]),@('mount-horse',$roles[2],$roles[3]))}else{
        $expected=@(@('mount-mammoth','b6628a77-4962-47a4-a17c-88d9836fc9d5','d79a4f6c-b74e-4868-95bd-533899131acb'),
          @('mount-horse','d17c8fd0-6627-40c4-bf9a-024cf001c1f7',@($archive.Pairs|Where-Object ProfileId -CEQ (Get-KmcChunk7SecondPairProfile $Request))[0].Mount.Id))
        }
        for($i=0;$i-lt2;$i++) {
            $row=$inputs[$i];$spec=$expected[$i]
            Assert-KmcChunk7NativeCounters $row @('nativeCastDelta','nativeRefusalDelta','generationAtInit')
            if($row.label-cne$spec[0]-or$row.casterId-cne$spec[1]-or$row.targetId-cne$spec[2]-or$row.abilityGuid-cne'f053faad986631688defa003cd7bda0e'-or
               $row.nativeCastDelta-ne1-or$row.nativeRefusalDelta-ne0-or-not(Test-KmcExactJsonInteger $row.generationAtInit)-or$row.generationAtInit-lt0-or
               [string]::IsNullOrEmpty($row.control)-or$row.selectionAfterInput-ceq$row.casterId){throw 'Native Mount input lost exact actor/control/generation/selection binding.'}
            Assert-KmcChunk7Boolean $row.clicked $true;Assert-KmcChunk7Boolean $row.terminal $true
        }
        }
        if(-not$owned-and$Request.persistenceCase-cne'paladin-bond-exploration-manual'){
        Assert-KmcChunk7NativeCounters $o.acquisition @('nativeRangerCommitCount','huntersBondSelectionLevel','rangerCompanionSelectionLevel','horseFactRankAtCommit')
        Assert-KmcChunk7Boolean $o.acquisition.horsePresentAtNativeCommit $true
        if($o.acquisition.nativeRangerCommitCount-ne4-or$o.acquisition.huntersBondSelectionLevel-ne4-or$o.acquisition.rangerCompanionSelectionLevel-ne4-or
           $o.acquisition.horseFactRankAtCommit-ne1-or$o.acquisition.horsePresentAtNativeCommit-ne$true){throw 'Native Horse fixture acquisition evidence differs.'}        }

    }
    if(-not$cold-and(Test-KmcChunk7SaveBoundaryCase $Request.persistenceCase)){Assert-KmcChunk7SaveBoundarySource $Request $o $archive}
    $moves=@($o.movements)
    if($moves.Count-ne2){throw 'Both restored/live pairs require native continuation.'}
    for($i=0;$i-lt2;$i++) {
        $move=$moves[$i];$pair=@($archive.Pairs|Where-Object{$_.Rider.Id-ceq$move.selectedId})
        if($pair.Count-ne1-or$move.executorId-cne$pair[0].Mount.Id-or$move.label-cne@('first-pair','second-pair')[$i]){throw 'Native continuation lost actor routing.'}
        Assert-KmcChunk7Boolean $move.terminal $true;Assert-KmcChunk7Boolean $move.otherCommandsUnchanged $true
        $distance=[Math]::Sqrt([Math]::Pow([double]$move.end.x-$move.start.x,2)+[Math]::Pow([double]$move.end.y-$move.start.y,2)+[Math]::Pow([double]$move.end.z-$move.start.z,2))
        $residual=[Math]::Sqrt([Math]::Pow([double]$move.end.x-$move.goal.x,2)+[Math]::Pow([double]$move.end.y-$move.goal.y,2)+[Math]::Pow([double]$move.end.z-$move.goal.z,2))
        if(-not(Test-KmcChunk7FiniteNumber $move.distance)-or-not(Test-KmcChunk7FiniteNumber $move.residual)-or
           [Math]::Abs($distance-[double]$move.distance)-gt0.0001-or[Math]::Abs($residual-[double]$move.residual)-gt0.0001-or$distance-lt0.75-or$residual-gt1){throw 'Native movement missed the unchanged measured endpoint.'}
    }
    if($cold-and$Request.persistenceCase-ceq'multi-area-autosave'){
        Assert-KmcChunk7AreaContinuationPlans $o
        if($null-ne$o.PSObject.Properties['areaDoorInventory']){Assert-KmcChunk7AreaDoorInventory $o}
    }
    if($cold-and(Test-KmcChunk7ManticoreManualCold $Request)-and$null-ne$o.PSObject.Properties['areaDoorInventory']){
        Assert-KmcChunk7AreaDoorInventory $o
    }
    if($owned){foreach($field in @('pairsClear','controlsSettled','saveCustodyClear','selectionRestored','inheritedPetsPreserved')){Assert-KmcChunk7Boolean $o.cleanup.$field $true};Assert-KmcChunk7Boolean $o.cleanup.sourceHorseRemoved $false;Assert-KmcChunk7Boolean $o.cleanup.nativeProgressionRequiresExternalWorkingRestoration $false}else{
    foreach($field in @('pairsClear','sourceHorseRemoved','controlsSettled','saveCustodyClear','selectionRestored','nativeProgressionRequiresExternalWorkingRestoration')) {Assert-KmcChunk7Boolean $o.cleanup.$field $true}    }
    Assert-KmcChunk7Boolean $o.cleanup.ordinaryRespecProven $false
    if(@($o.cleanup.world.owners).Count-ne0){throw 'Cleanup retained native custody.'}
    if(Test-KmcChunk7LoadRefusal $Request){Assert-KmcChunk7LoadRefusalObservation $Request $Artifact}
}
function Assert-KmcChunk7PersistenceArtifact($Request,$Manifest,[string]$Status='PASS') {
    $present=@($Manifest.artifacts|Where-Object{$_.relativePath-ceq'chunk7-persistence-evidence.json'-or$_.kind-ceq'chunk7-persistence-evidence'})
    if(-not(Test-KmcChunk7PersistenceScenario (Get-KmcChunk7SelectedScenario $Request))){if($present.Count-ne0){throw 'Another scenario supplied Chunk 7 persistence evidence.'};return}
    if($present.Count-eq0-and$Status-cne'PASS'){return}
    $artifact=Read-KmcChunk7ManifestArtifact $Request $Manifest 'chunk7-persistence-evidence.json' 'chunk7-persistence-evidence'
    Assert-KmcChunk7PersistenceObservation $Request $artifact $Status
    if($Status-ceq'PASS'-and((Get-KmcChunk7SelectedScenario $Request)-ceq'chunk7-persistence-save'-or((Get-KmcChunk7SelectedScenario $Request)-ceq'chunk7-persistence-load'-and$Request.persistenceCase-cin@('legacy-schema1-resave-manual','legacy-mounted-pending-tb-manual','owned-schema1-resave-manual','multi-exploration-capital-arrival-manual')))) {
        $w=$artifact.observations.nativeWrite
        $leaf=if(Test-KmcChunk7OwnedPairsScenario $Request.scenario){Get-KmcChunk7OwnedOutputLeaf $Request $artifact.observations}else{if((Get-KmcChunk7SelectedScenario $Request)-ceq'chunk7-persistence-load'-and$Request.persistenceCase-ceq'legacy-mounted-pending-tb-manual'){'Manual_301_KMC_C7_SCHEMA2.zks'}else{Get-KmcChunk7PersistenceLeaf $Request.persistenceCase}}
        $path=Join-Path (Get-KmcLabRoot) ('runtime-staging/persistence-'+$Request.runId+'/Saved Games/'+$leaf)
        if($w.path-isnot[string]-or$w.path-cne$path){throw 'Native save escaped its declared isolated profile leaf.'}
        Assert-KmcNotReparsePoint $path 'Chunk 7 native archive';Assert-KmcNotHardLink $path 'Chunk 7 native archive'
        $metadata=if((Get-KmcChunk7SelectedScenario $Request)-ceq'chunk7-persistence-save'-and$Request.persistenceCase-ceq'legacy-mounted-pending-tb-manual'){$w.nativeMetadata}else{$w.archive}
        Assert-KmcChargeArchiveSnapshot $path $w.sha256 $w.length $metadata
    }
}

function Assert-KmcChunk7PersistenceLoadDescriptor($Request) {
    if(Test-KmcChunk7OwnedPairsScenario $Request.scenario){Assert-KmcChunk7OwnedPairsDescriptor $Request;return}
    $d=$Request.persistenceLoad
    Assert-KmcExactProperties $d @('internalName','fileName','sha256','length','lastWriteTimeUtcTicks','gameId','gameName','area') 'Chunk 7 cold native archive descriptor'
    $type=Get-KmcChunk7PersistenceType $Request.persistenceCase;$leaf=Get-KmcChunk7PersistenceLeaf $Request.persistenceCase
    $schema1=$Request.persistenceCase-ceq'legacy-schema1-resave-manual'
    if($schema1){Assert-KmcChunk7Schema1Request $Request;$leaf='Manual_812_KMC_P06.zks'}
    $nameOk=if($schema1){$d.internalName-ceq'KMC_P01'}elseif($type-ceq'Manual'){$d.internalName-ceq'KMC_C7_WORLD'}else{$d.internalName-is[string]-and$d.internalName.Length-gt0-and$d.internalName.Length-le256-and$d.internalName-cnotmatch'[\x00-\x1f\x7f]'}
    if(-not$nameOk-or$d.fileName-cne$leaf-or$d.sha256-cnotmatch'^[0-9a-f]{64}$'-or$d.sha256-ceq$Request.fixture.baseline.sha256-or
       -not(Test-KmcExactJsonInteger $d.length)-or$d.length-le0-or$d.length-gt256MB-or-not(Test-KmcExactJsonInteger $d.lastWriteTimeUtcTicks)-or
       $d.lastWriteTimeUtcTicks-le0-or$d.lastWriteTimeUtcTicks-gt[DateTime]::MaxValue.Ticks){throw 'Chunk 7 cold archive identity is invalid.'}
    foreach($field in @('gameId','gameName')){if($d.$field-cne$Request.fixture.working.$field){throw 'Chunk 7 cold native archive does not belong to its exact Working campaign.'}}
    if($d.area-cne(Get-KmcChunk7ExpectedArchiveArea $Request)){throw 'Chunk 7 cold native archive differs from its exact declared area.'}
}
