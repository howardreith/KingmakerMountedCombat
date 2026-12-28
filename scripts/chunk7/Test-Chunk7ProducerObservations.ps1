[CmdletBinding()]
param()
# PR-2 round 19 (R13-F2, R18-F5): COMPLETE producer-shaped persistence observations through the affected readers' real dispatch.
# - Hook identity (R13-F2): NativeArchiveRestorationProbe records method.DeclaringType.FullName, method.Name, MetadataToken (X8) and
#   Module.ModuleVersionId of the methods it patches. This child takes the probe's own unconditional Patch/PatchProduct calls from src/,
#   resolves each native token in the installed Assembly-CSharp exactly as the probe does (the declared type's method with that token),
#   and emits the hook rows in the probe's order and shape. The product hooks (NativeCombatActorPersistence.RestoreActor/RestoreDebt, and the
#   Manual save probe's MountedPersistenceService.RecordCompletedSave) are reflected from the BUILT candidate bin\Release\KingmakerMountedCombat.dll
#   (the focused gate builds it first; absent, this child fails rather than substitute values). Round 20: the same rows replace EVERY copy a
#   record carries (outer record, source record, nested cold-inventory and Manual copies) and every request/artifact/source dllMvid becomes the
#   built module MVID; a scan then proves no impossible identity, fixture MVID or synthetic product token survives in any positive.
# - Archive rows: the producer writes data.SchemaVersion/CampaignId/AreaId/Pairs/Participations/Slots/Combat of the DECODED (normalized)
#   graph. Rows here are built from the candidate's own MountedArchiveCodec (compiled from src/) decoding a schema-3 input, so the input's
#   version (3) and the normalized graph version (4) are both real codec results. The Manual-derived write's schema is the SourceSchema of
#   the current writer's own output, re-read by the same codec.
# - Readers: bootstrap (Assert-KmcChunk7BootstrapInventoryEvidence), Manual seed (Assert-KmcChunk7ManualSeedEvidence), Manual-derived
#   non-missing archive (Assert-KmcChunk7ManualDerivedEvidence), pre-owned owner-seed world (Assert-KmcChunk7WorldEvidence), and assisted
#   cold (Assert-KmcChunk7AssistedColdInventoryEvidence) over the capture emitted by the actual assisted scenario source compiled with
#   its controlled native facades (Test-Chunk7AssistedColdScenario.ps1).
# - Same-process version (R18-F5): Manual-derived (normalized graph vs its own Manual write) and pre-owned owner seed (normalized graph vs
#   advertised writer capability) accept 3/3 and 4/4 and refuse both crossings made by changing only the normalized graph field.
# Round 20 controls: an impossible round hook in BOTH agreeing source copies is refused (the readers validate each copy's identity).
# Round 22 (R21-F1, R21-F2): current records carry the built DLL's SHA-256 too, so the readers bind current-build product rows (restoration
# and Manual save) to TRUSTED metadata reflected from that artifact (Get-KmcChunk7CandidateProductHooks, identity verified by SHA-256 and
# MVID); a uniform swap of RestoreActor/RestoreDebt across agreeing copies and a differing RecordCompletedSave token are refused. The synthetic
# earlier-build fixtures keep module 33333333-... with one completion token (06001234) throughout. The Manual seed reader requires its seed
# and cold-inventory normalized graphs to agree (3/3 and 4/4 accepted; 3/4 and 4/3 refused).
# Round 22 (fail closed): a chain at the current writer must obtain the candidate artifact; with it absent or stale (another SHA-256) the
# complete readers refuse current 4/4 records, while the synthetic 3/3 controls are still accepted without any artifact.
# Round 23 (R22-F3..F6): the readers receive the candidate artifact EXPLICITLY as product bytes. Current positives use a package-shaped ZIP
# whose KingmakerMountedCombat/KingmakerMountedCombat.dll member holds the built bytes (Read-KmcChunk7PackageCandidateArtifact, the call the
# runtime scenario makes with its validated package); absent, stale and wrong-package artifacts are refused for current records. A record
# naming the candidate whose whole chain reports 3 is refused against the artifact's reflected MountedArchiveData.Schema. Source save rows
# (and their copy) pass the exact three-row validation. Same path, length and timestamp with different bytes use the new digest.
# Round 24 (R22-F5, R23-F3): no reader consults a local build output; a supplied artifact must be the record's product or the reader
# refuses (no historical fallback). Caller boundaries (both artifact wrappers over on-disk wiring fixtures, the Manual-derived source
# qualifier through the real Manual seed wrapper and reader over a virtual filesystem, and both result validators' own statements) accept
# the matching package with the readers loaded from a tree whose build output is absent or stale, and refuse a mismatched product. The
# owner-seed Manual 303 -> 304 output is checked against its producing artifact (writer and product hooks) independently of its source.
# Round 25 (R24-F4, R22-F5): historical validation is chosen only by caller provenance: the synthetic fixtures are passed under their
# test-declared historical identity (module 33333333-...); a record naming the candidate's identity with the product withheld is refused
# whatever writer it reports. The capital-cold parent, owned progression, inherited schema-1/schema-2 locked rechecks and the load-refusal
# derivation forward the selected product into the real Manual qualifier, wrapper and reader.
# Round 21: every archive row in a current Manual-derived same-build chain (outer, Manual seed source, its cold inventory, and their copies)
# is the candidate codec's normalized 4 of a historical schema-3 input; agreeing source copies downgraded to 3 beside the current writer,
# and agreeing copies that rebind a product method's MethodDef token, are refused. The earlier-writer 3/3 control keeps the retained
# synthetic fixture's own identity (module 33333333-..., its own product tokens): an earlier-build fixture, not the current DLL.
# The 3/3 records are earlier-build (schema-3 writer) controls taken from the retained synthetic fixtures; no earlier codec runs here.
# All observations are generated offline (nativeInvoked=false): reader behavior only, never a native save, load or gameplay session.
$ErrorActionPreference='Stop';Set-StrictMode -Version Latest
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'));$kmcRepo=$repo;$ReaderDirectory=Join-Path $repo 'scripts/runtime'
. (Join-Path $ReaderDirectory 'RuntimeHarness.Common.ps1')
. (Join-Path $ReaderDirectory 'Chunk7OwnedPairsFixtures.ps1')
. (Join-Path $ReaderDirectory 'Chunk7AssistedFixtureEvidence.ps1')
. (Join-Path $ReaderDirectory 'Chunk7AssistedFixtureFixtures.ps1')
. (Join-Path $ReaderDirectory 'Chunk7AssistedColdInventoryEvidence.ps1')
. (Join-Path $ReaderDirectory 'Chunk7AssistedColdInventoryFixtures.ps1')
. (Join-Path $ReaderDirectory 'Chunk7ManualSeedFixtures.ps1')
. (Join-Path $ReaderDirectory 'Chunk7ManualDerivedFixtures.ps1')
. (Join-Path $ReaderDirectory 'Chunk7LoadRefusalFixtures.ps1')
. (Join-Path $repo 'tests/Chunk7Diagnostics/OwnerSeedCheckpointPreparationFixtures.ps1')
. (Join-Path $repo 'tests/Chunk7Diagnostics/OwnerSeedMigrationFixtures.ps1')
$fixtures=(Read-KmcJson (Join-Path $repo 'tests/Chunk7Diagnostics/OwnedPairsEvidenceFixtures.json')).fixtures
# Existing suites' fixture builders, imported unchanged (all functions of the owned-pair suite, selected functions of the others).
function Import-SuiteFunctions([string]$Leaf,[string[]]$Names=@()){
 $ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $PSScriptRoot $Leaf),[ref]$null,[ref]$null)
 $found=@($ast.FindAll({param($n)$n-is[Management.Automation.Language.FunctionDefinitionAst]},$true)|Where-Object{$Names.Count-eq0-or$_.Name-cin$Names})
 if($Names.Count-and$found.Count-ne$Names.Count){throw ('Missing suite functions in '+$Leaf)};$found|ForEach-Object{$_.Extent.Text}}
foreach($text in @(Import-SuiteFunctions 'Test-Chunk7OwnedPairsEvidence.ps1')){. ([scriptblock]::Create($text))}
foreach($text in @(Import-SuiteFunctions 'Test-Chunk7ManualSeedEvidence.ps1' @('Copy-SeedJson','New-ManualSeedFixture'))){. ([scriptblock]::Create($text))}
foreach($text in @(Import-SuiteFunctions 'Test-Chunk7ManualDerivedEvidence.ps1' @('New-ManualDerivedFixture','New-OwnerSeedDerivedFixture'))){. ([scriptblock]::Create($text))}
# Round 24: the cumulative suite's fixture builder (its converter, then its function unchanged).
. (Join-Path $PSScriptRoot 'Convert-Chunk7CumulativeManualFixture.ps1')
foreach($text in @(Import-SuiteFunctions 'Test-Chunk7CumulativeEvidence.ps1' @('New-CumulativeFixture'))){. ([scriptblock]::Create($text))}
# Round 24: the wiring suites' on-disk artifact-wrapper fixture builders, unchanged except that the record builder is a parameter.
foreach($pair in @(@('Test-Chunk7ManualSeedWiring.ps1','New-SeedWrapperCase',' $f=New-ManualSeedFixture;'),@('Test-Chunk7ManualDerivedWiring.ps1','New-DerivedWrapperCase',' $f=New-ManualDerivedFixture;'))){
 $text=@(Import-SuiteFunctions $pair[0] @('ManifestFixture'))[0];$head='function ManifestFixture([bool]$Pending=$false){'
 if($text.IndexOf($head,[StringComparison]::Ordinal)-ne0-or$text.IndexOf($pair[2],[StringComparison]::Ordinal)-lt0){throw ('The wiring fixture builder changed: '+$pair[0])}
 . ([scriptblock]::Create($text.Replace($head,'function '+$pair[1]+'([scriptblock]$Builder,[bool]$Pending=$false){').Replace($pair[2],' $f=& $Builder;')))}
foreach($text in @(Import-SuiteFunctions 'Test-Chunk7CurrentWriterReaders.ps1' @('Read-Archive','Copy-Graph','ConvertTo-KmcNumericCanonical','ConvertTo-CurrentWriterArchive'))){. ([scriptblock]::Create($text))}
foreach($text in @(Import-SuiteFunctions 'Test-Chunk7AssistedColdInventoryEvidence.ps1' @('Clone','Put','Json','Need','New-Fixture','Verify'))){. ([scriptblock]::Create($text))}
$clock=[Diagnostics.Stopwatch]::StartNew();$results=[Collections.Generic.List[object]]::new()
function Check([string]$Name,[scriptblock]$Action,[bool]$Reject=$false){$why=$null;$ok=$false;try{&$Action;$ok=-not$Reject}catch{$why=$_.Exception.Message;$ok=$Reject};$results.Add([pscustomobject]@{name=$Name;pass=$ok;expectedRefusal=$Reject;error=$why});Write-Output ($(if($ok){'PASS '}else{'FAIL '})+$(if($Reject){'refuses '}else{''})+$Name+$(if(-not$ok){': '+$why}elseif($Reject){' ('+$why+')'}else{''}))}
# A refusal counts only when its setup succeeded; only the mutated reader call may refuse.
function Reject([string]$Name,[scriptblock]$Setup,[scriptblock]$Refused){$x=$null;try{$x=& $Setup}catch{$results.Add([pscustomobject]@{name=$Name;pass=$false;expectedRefusal=$true;error=('setup failed: '+$_.Exception.Message)});Write-Output ('FAIL refuses '+$Name+': setup failed: '+$_.Exception.Message);return};$script:refusedCall=$Refused;$script:refusedValue=$x;Check $Name {& $script:refusedCall $script:refusedValue} $true}
function Copy-Json($Value){$Value|ConvertTo-Json -Depth 100 -Compress|ConvertFrom-Json}

# --- The candidate's production archive codec (the source set Test-Chunk7CurrentWriterReaders.ps1 compiles). ---
$lab=Get-KmcLabRoot;$layout=(Read-KmcJson (Join-Path $lab 'environment-intake.json')).requestedLayout
$managed=Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data/Managed'
$probeDirectory=Join-Path $repo 'obj/producer-observations';[void][IO.Directory]::CreateDirectory($probeDirectory)
foreach($stale in @(Get-ChildItem -LiteralPath $probeDirectory -Filter 'ProducerObservationCodec-*.dll' -ErrorAction SilentlyContinue)){try{Remove-Item -LiteralPath $stale.FullName -Force}catch{}}
$vswhere=Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio/Installer/vswhere.exe'
$compiler=@(& $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild/**/Bin/Roslyn/csc.exe')|Select-Object -First 1
$dll=Join-Path $probeDirectory ('ProducerObservationCodec-'+$PID+'.dll')
$sources=@('Integration/MountedSaveData.cs','Integration/SavedCombatData.cs','Domain/PairedActivationSnapshot.cs','Integration/MountedLoadAdmissionPolicy.cs','Integration/MountedArchiveData.cs','Domain/MountedControlSlotPolicy.cs','Domain/NativeMountedControl.cs','Integration/MountedArchiveCodec.cs','Integration/NativeMountedSaveFormat.cs','Integration/RetainedNativeReentryPolicy.cs','Domain/DeclaredSmallRiderBody.cs','Domain/MountedRiderProfileCatalog.cs','Domain/StockCompanionMounts.cs','Domain/MountedRiderPoseProfile.cs','Domain/PoseVector3.cs')|ForEach-Object{Join-Path $repo ('src/KingmakerMountedCombat/'+$_)}
& $compiler /nologo /target:library /langversion:7.3 "/out:$dll" "/reference:$managed/Newtonsoft.Json.dll" @sources
if($LASTEXITCODE-ne0){throw 'Production archive codec compilation failed.'}
[void][Reflection.Assembly]::LoadFrom((Join-Path $managed 'Newtonsoft.Json.dll'));$assembly=[Reflection.Assembly]::LoadFrom($dll)
$flags=[Reflection.BindingFlags]'NonPublic,Public,Static';$instance=[Reflection.BindingFlags]'NonPublic,Public,Instance'
$codec=$assembly.GetType('KingmakerMountedCombat.Integration.MountedArchiveCodec',$true)
$decode=$codec.GetMethod('Decode',$flags);$encode=$codec.GetMethod('Encode',$flags)
$readType=$assembly.GetType('KingmakerMountedCombat.Integration.MountedArchiveReadResult',$true)
$archiveSchema=[int]$assembly.GetType('KingmakerMountedCombat.Integration.MountedArchiveData',$true).GetField('Schema',$flags).GetRawConstantValue()
if($archiveSchema-ne4){throw ('This child pins the candidate writer 4; MountedArchiveData.Schema is '+$archiveSchema+'.')}
# A genuinely schema-3 empty graph (the previous writer's shape) decoded by the candidate codec: SourceSchema 3, normalized Data at 4.
function Read-HistoricalInput([string]$Campaign,[string]$Area){
 $json=[pscustomobject][ordered]@{SchemaVersion=3;CampaignId=$Campaign;AreaId=$Area;GameTimeTicks=12345;Policy='rider-principal-distinct-native-v1';RulesId='crpg-transport-v1';Pairs=@();Participations=@();Slots=@();Combat=$null}|ConvertTo-Json -Depth 8 -Compress
 $read=Read-Archive $json
 if($read.kind-cne'Current'-or$read.source-ne3-or$read.data.SchemaVersion-ne$archiveSchema){throw ('The candidate codec did not normalize the schema-3 input: '+$read.kind+' '+$read.source+' '+$read.feedback)};$read}
# The producers' archive row (Chunk7BootstrapInventoryScenario/ManualSeed/ManualDerived/AssistedCold "archive"; OwnerMadeArchiveRow), from decoded data.
function New-ProducerArchiveRow($Data){Copy-Json ([pscustomobject][ordered]@{schemaVersion=[int]$Data.SchemaVersion;campaignId=$Data.CampaignId;areaId=$Data.AreaId;pairs=@($Data.Pairs).Count;participations=@($Data.Participations).Count;slots=@($Data.Slots).Count;combatPresent=($null-ne$Data.Combat);nativeRestorationGrantedByDiagnostic=$false})}
# The current writer's own output for that data, re-read by the same codec: the Manual-derived producer's nativeWrite.schema (archive.SourceSchema).
function Get-CurrentWrittenSchema($Data){$back=Read-Archive ([string]$encode.Invoke($null,@($Data)));if($back.kind-cne'Current'){throw 'The current writer output did not decode.'};[int]$back.source}

# --- Hook identity as the producer reflects it (R13-F2). ---
$probeText=[IO.File]::ReadAllText((Join-Path $repo 'src/KingmakerMountedCombat/Diagnostics/NativeArchiveRestorationProbe.cs'))
$begin=$probeText.IndexOf('active = this;',[StringComparison]::Ordinal);$end=$probeText.IndexOf('if (world != null)',$begin+1,[StringComparison]::Ordinal)
if($begin-lt0-or$end-lt0){throw 'The restoration probe installation body was not found.'}
$calls=@([regex]::Matches($probeText.Substring($begin,$end-$begin),'(?<kind>PatchProduct|Patch)\((?:typeof\((?<type>\w+)\), 0x(?<token>[0-9A-Fa-f]{8})|nameof\(NativeCombatActorPersistence\.(?<name>\w+)\)), "(?<prefix>\w+)", "(?<postfix>\w+)"\);'))
if($calls.Count-ne4-or$calls[0].Groups['kind'].Value-cne'Patch'-or$calls[1].Groups['kind'].Value-cne'Patch'-or$calls[2].Groups['kind'].Value-cne'PatchProduct'-or$calls[3].Groups['kind'].Value-cne'PatchProduct'){throw 'The restoration probe no longer installs exactly two native and two product hooks in this order.'}
if($probeText.IndexOf('"07fa1e4d-8618-41b3-9b8d-faa17d3b26f7"',[StringComparison]::Ordinal)-lt0){throw 'The restoration probe no longer pins the installed module MVID.'}
$productNamespace=[regex]::Match([IO.File]::ReadAllText((Join-Path $repo 'src/KingmakerMountedCombat/Integration/NativeCombatActorPersistence.cs')),'namespace\s+([A-Za-z0-9_.]+)').Groups[1].Value
[AppDomain]::CurrentDomain.add_AssemblyResolve({param($s,$e)$n=($e.Name-split',')[0];$p=Join-Path $managed ($n+'.dll');if(Test-Path -LiteralPath $p){[Reflection.Assembly]::LoadFrom($p)}else{$null}})
$game=[Reflection.Assembly]::LoadFrom((Join-Path $managed 'Assembly-CSharp.dll'))
$nativeHooks=@(foreach($call in $calls[0..1]){$token=[Convert]::ToInt32($call.Groups['token'].Value,16)
 $method=$game.ManifestModule.ResolveMethod($token);$declared=@($method.DeclaringType.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Instance,Static')|Where-Object{$_.MetadataToken-eq$token})
 if($method.DeclaringType.Name-cne$call.Groups['type'].Value-or$declared.Count-ne1){throw ('Installed token '+$call.Groups['token'].Value+' is not a method of '+$call.Groups['type'].Value+'.')}
 [pscustomobject][ordered]@{declaringType=$method.DeclaringType.FullName;method=$method.Name;token=$method.MetadataToken.ToString('X8');moduleMvid=$method.Module.ModuleVersionId.ToString();prefix=$call.Groups['prefix'].Value;postfix=$call.Groups['postfix'].Value}})
# The built candidate: its module MVID and the product methods the probes patch, reflected exactly as the probes reflect them.
$productDll=Join-Path $repo 'bin/Release/KingmakerMountedCombat.dll'
if(-not(Test-Path -LiteralPath $productDll -PathType Leaf)){throw ('The built candidate '+$productDll+' is absent: build the candidate first (the focused gate runs after the Fast build). No synthetic product identity is substituted.')}
$ummDirectory=Join-Path $managed 'UnityModManager'
[AppDomain]::CurrentDomain.add_AssemblyResolve({param($s,$e)$n=($e.Name-split',')[0];$p=Join-Path $ummDirectory ($n+'.dll');if(Test-Path -LiteralPath $p){[Reflection.Assembly]::LoadFrom($p)}else{$null}})
$product=[Reflection.Assembly]::LoadFrom($productDll);$productMvid=$product.ManifestModule.ModuleVersionId.ToString();$productSha=Get-KmcSha256 $productDll
$allMembers=[Reflection.BindingFlags]'Public,NonPublic,Instance,Static'
$persistenceHooks=$product.GetType($productNamespace+'.NativeCombatActorPersistence',$true)
$productHooks=@(for($i=2;$i-lt4;$i++){$method=$persistenceHooks.GetMethod($calls[$i].Groups['name'].Value,$allMembers)
 if($null-eq$method){throw ('The built candidate lacks '+$calls[$i].Groups['name'].Value+'.')}
 [pscustomobject][ordered]@{declaringType=$method.DeclaringType.FullName;method=$method.Name;token=$method.MetadataToken.ToString('X8');moduleMvid=$method.Module.ModuleVersionId.ToString();prefix=$calls[$i].Groups['prefix'].Value;postfix=$calls[$i].Groups['postfix'].Value}})
# The Manual save probe (Chunk7ManualSeedSaveProbe): SaveManager.SaveRoutine 06008029 and PrepareSave 06008025, then the product's RecordCompletedSave.
$saveHooks=@(foreach($pair in @(@(0x06008029,'SaveRoutine'),@(0x06008025,'PrepareSave'))){$method=$game.ManifestModule.ResolveMethod($pair[0]);if($method.Name-cne$pair[1]-or$method.DeclaringType.FullName-cne'Kingmaker.EntitySystem.Persistence.SaveManager'){throw ('Installed save token '+$pair[0].ToString('X8')+' moved.')}
  [pscustomobject][ordered]@{type=$method.DeclaringType.FullName;method=$method.Name;token=$method.MetadataToken.ToString('X8');moduleMvid=$method.Module.ModuleVersionId.ToString()}}
 $completed=@($product.GetType('KingmakerMountedCombat.Integration.MountedPersistenceService',$true).GetMethods($allMembers)|Where-Object{$_.Name-ceq'RecordCompletedSave'-and$_.GetParameters().Count-eq1})
 if($completed.Count-ne1){throw 'The built candidate does not have exactly one RecordCompletedSave(scope).'}
 [pscustomobject][ordered]@{type=$completed[0].DeclaringType.FullName;method=$completed[0].Name;token=$completed[0].MetadataToken.ToString('X8');moduleMvid=$completed[0].Module.ModuleVersionId.ToString()})
# Emits the rows individually; callers collect them with @() (a ConvertFrom-Json array stored whole would serialize as {value,Count}).
function New-ProducerHooks{foreach($h in @($nativeHooks)+@($productHooks)){Copy-Json $h}}
function New-ProducerSaveHooks{foreach($h in $saveHooks){Copy-Json $h}}
# Round 20: every copy in a record takes the same producer rows; every dllMvid equal to the fixture's becomes the built module MVID.
function Set-ProducerIdentity($Node,[string]$FixtureMvid,[string]$FixtureSha=''){
 if($Node-is[Array]){foreach($item in $Node){Set-ProducerIdentity $item $FixtureMvid $FixtureSha};return}
 if($Node-isnot[Management.Automation.PSCustomObject]){return}
 foreach($property in @($Node.PSObject.Properties)){
  if($property.Name-ceq'noPreparation'-and$null-ne$property.Value-and$null-ne$property.Value.PSObject.Properties['hooks']){$property.Value.hooks=@(New-ProducerHooks)}
  elseif($property.Name-ceq'nativeSave'-and$null-ne$property.Value-and$null-ne$property.Value.PSObject.Properties['hooks']){$property.Value.hooks=@(New-ProducerSaveHooks)}
  elseif($property.Name-ceq'dllMvid'-and$property.Value-ceq$FixtureMvid){$property.Value=$productMvid}
  elseif($property.Name-ceq'dllSha256'-and$FixtureSha-and$property.Value-ceq$FixtureSha){$property.Value=$productSha}
  Set-ProducerIdentity $property.Value $FixtureMvid $FixtureSha}}
# No positive may retain an impossible identity, the fixture product MVID or a synthetic product token anywhere in its tree.
function Assert-NoFixtureIdentity($Value,[string]$FixtureMvid){$text=ConvertTo-Json -InputObject $Value -Depth 100 -Compress
 foreach($bad in @('"NewRound"','Kingmaker.UnitLogic.UnitCombatState',('"'+$FixtureMvid+'"'),'"06001230"','"06001231"','"06001234"')){if($text.Contains($bad)){throw ('A retained fixture identity survives: '+$bad)}}
 $rows=[regex]::Matches($text,'"moduleMvid":"([0-9a-f-]+)"');if($rows.Count-lt4){throw 'No hook rows found.'};foreach($row in $rows){if($row.Groups[1].Value-cnotin@('07fa1e4d-8618-41b3-9b8d-faa17d3b26f7',$productMvid)){throw ('Foreign hook module '+$row.Groups[1].Value)}};$rows.Count}
$fixtureMvid='33333333-3333-4333-8333-333333333333'
$historicalFixture=New-KmcChunk7HistoricalProducer @($fixtureMvid) 'synthetic earlier-build fixture (declared historical by this test)' -WriterSchema 3
# The readers' candidate artifact override: an absent path, and an existing but stale file (the codec DLL compiled above: another SHA-256).
$absentCandidate=Join-Path $probeDirectory 'absent-candidate-KingmakerMountedCombat.dll';$staleCandidate=$dll
if(Test-Path -LiteralPath $absentCandidate){throw 'The absent candidate path exists.'};if((Get-KmcSha256 $staleCandidate)-ceq$productSha){throw 'The stale candidate is the built DLL.'}
# Explicit candidate artifacts (no script-scope override): a package-shaped ZIP of the built bytes, an absent pinned DLL, a stale pinned DLL,
# and a package whose product member is another assembly.
$artifactDirectory=Join-Path ([IO.Path]::GetTempPath()) ('kmc-candidate-artifacts-'+[Guid]::NewGuid().ToString('N'));[void][IO.Directory]::CreateDirectory($artifactDirectory)
Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
function New-PackageZip([string]$Path,[byte[]]$Product){$z=[IO.Compression.ZipFile]::Open($Path,[IO.Compression.ZipArchiveMode]::Create);try{foreach($row in @(@('KingmakerMountedCombat/Info.json',[Text.Encoding]::UTF8.GetBytes('{"AssemblyName":"KingmakerMountedCombat.dll"}')),@('KingmakerMountedCombat/KingmakerMountedCombat.dll',$Product))){$s=$z.CreateEntry($row[0]).Open();try{$s.Write($row[1],0,$row[1].Length)}finally{$s.Dispose()}}}finally{$z.Dispose()}}
New-PackageZip (Join-Path $artifactDirectory 'candidate.zip') ([IO.File]::ReadAllBytes($productDll));New-PackageZip (Join-Path $artifactDirectory 'other.zip') ([IO.File]::ReadAllBytes($staleCandidate))
$packageArtifact=Read-KmcChunk7PackageCandidateArtifact (Join-Path $artifactDirectory 'candidate.zip')
$otherPackageArtifact=Read-KmcChunk7PackageCandidateArtifact (Join-Path $artifactDirectory 'other.zip')
$absentArtifact=Read-KmcChunk7CandidateArtifactFile $absentCandidate;$staleArtifact=Read-KmcChunk7CandidateArtifactFile $staleCandidate
function Set-RecordDigest($Node,[string]$Old,[string]$New){
 if($Node-is[Array]){foreach($item in $Node){Set-RecordDigest $item $Old $New};return}
 if($Node-isnot[Management.Automation.PSCustomObject]){return}
 foreach($property in @($Node.PSObject.Properties)){if($property.Name-ceq'dllSha256'-and$property.Value-ceq$Old){$property.Value=$New}else{Set-RecordDigest $property.Value $Old $New}}}
function Set-ArchiveRowVersions($Node,[int]$Version){
 if($Node-is[Array]){foreach($item in $Node){Set-ArchiveRowVersions $item $Version};return}
 if($Node-isnot[Management.Automation.PSCustomObject]){return}
 foreach($property in @($Node.PSObject.Properties)){if($property.Name-ceq'archive'-and(Test-ArchiveRow $property.Value)){$property.Value.schemaVersion=$Version}else{Set-ArchiveRowVersions $property.Value $Version}}}
Check 'package candidate artifact: the package-shaped ZIP''s exact product member is the built DLL (digest equals its SHA-256)' {if((Get-KmcChunk7CandidateArtifactDigest $packageArtifact)-cne$productSha-or$packageArtifact.source-cnotlike'package:*!KingmakerMountedCombat/KingmakerMountedCombat.dll'){throw 'The package artifact is not the built product.'};if($null-ne$absentArtifact.bytes){throw 'The absent artifact has bytes.'}}
# Round 21: replace every producer archive row (the exact-case observation row, never a capitalized archive graph) with the candidate
# codec's normalized row for a schema-3 input of that row's own campaign and area.
function Test-ArchiveRow($Value){$null-ne$Value-and$Value-is[Management.Automation.PSCustomObject]-and@($Value.PSObject.Properties.Name)-ccontains'schemaVersion'-and@($Value.PSObject.Properties.Name)-ccontains'nativeRestorationGrantedByDiagnostic'}
function Set-CurrentArchiveRows($Node){
 if($Node-is[Array]){foreach($item in $Node){Set-CurrentArchiveRows $item};return}
 if($Node-isnot[Management.Automation.PSCustomObject]){return}
 foreach($property in @($Node.PSObject.Properties)){
  if($property.Name-ceq'archive'-and(Test-ArchiveRow $property.Value)){$in=Read-HistoricalInput $property.Value.campaignId $property.Value.areaId;$property.Value=New-ProducerArchiveRow $in.data}
  else{Set-CurrentArchiveRows $property.Value}}}
function Get-ArchiveRowVersions($Node){
 if($Node-is[Array]){foreach($item in $Node){Get-ArchiveRowVersions $item};return}
 if($Node-isnot[Management.Automation.PSCustomObject]){return}
 foreach($property in @($Node.PSObject.Properties)){if($property.Name-ceq'archive'-and(Test-ArchiveRow $property.Value)){$property.Value.schemaVersion}else{Get-ArchiveRowVersions $property.Value}}}
function Assert-ArchiveRowVersions($Record,[int]$Expected){$versions=@(Get-ArchiveRowVersions $Record);if($versions.Count-lt5-or@($versions|Where-Object{$_-ne$Expected}).Count){throw ('Archive rows in the chain are not all '+$Expected+': '+($versions-join','))};$versions.Count}

$expectedNative=@(@('TurnBased.Controllers.TurnController','Prepare','06000C3C'),@('Kingmaker.Controllers.Combat.UnitCombatState','OnNewRound','0600939D'))
Check 'installed hook identity: the probe''s two native tokens reflect TurnController.Prepare 06000C3C and Kingmaker.Controllers.Combat.UnitCombatState.OnNewRound 0600939D in module 07fa1e4d' {
 for($i=0;$i-lt2;$i++){$h=$nativeHooks[$i];if($h.declaringType-cne$expectedNative[$i][0]-or$h.method-cne$expectedNative[$i][1]-or$h.token-cne$expectedNative[$i][2]-or$h.moduleMvid-cne'07fa1e4d-8618-41b3-9b8d-faa17d3b26f7'){throw ('Reflected '+($h|ConvertTo-Json -Compress))}}
 if($null-ne$game.GetType('Kingmaker.UnitLogic.UnitCombatState',$false)){throw 'The legacy type exists in the installed module.'}
 if(@($game.GetType('Kingmaker.Controllers.Combat.UnitCombatState',$true).GetMember('NewRound',[Reflection.BindingFlags]'Public,NonPublic,Instance,Static')).Count-ne0){throw 'The installed type has a NewRound member.'}}
Check ('built candidate hook identity: product module '+$productMvid+' reflects NativeCombatActorPersistence.RestoreActor/RestoreDebt and MountedPersistenceService.RecordCompletedSave') {
 for($i=0;$i-lt2;$i++){$h=$productHooks[$i];if($h.declaringType-cne'KingmakerMountedCombat.Integration.NativeCombatActorPersistence'-or$h.method-cne@('RestoreActor','RestoreDebt')[$i]-or$h.token-cnotmatch'^06[0-9A-F]{6}$'-or$h.moduleMvid-cne$productMvid){throw ('Reflected '+($h|ConvertTo-Json -Compress))}}
 if($saveHooks[2].type-cne'KingmakerMountedCombat.Integration.MountedPersistenceService'-or$saveHooks[2].moduleMvid-cne$productMvid){throw 'Completion hook differs.'}}
Check 'reader trusted metadata: the candidate artifact matched by SHA-256 and MVID yields exactly the child''s reflected product bindings' {
 $t=Get-KmcChunk7CandidateProductHooks ([pscustomobject]@{dllSha256=$productSha;dllMvid=$productMvid}) $packageArtifact
 if($t.writerSchema-ne$archiveSchema){throw 'The artifact''s reflected MountedArchiveData.Schema differs from the source constant.'}
 if($null-eq$t-or$t.mvid-cne$productMvid-or$t.sha256-cne$productSha-or$t.tokens.Count-ne3){throw 'No trusted candidate metadata.'}
 foreach($h in $productHooks){if($t.tokens[$h.declaringType+'.'+$h.method]-cne$h.token){throw ('Trusted binding differs for '+$h.method)}}
 if($t.tokens[$saveHooks[2].type+'.'+$saveHooks[2].method]-cne$saveHooks[2].token){throw 'Trusted completion binding differs.'}
 $refused=$false;try{[void](Get-KmcChunk7CandidateProductHooks ([pscustomobject]@{dllSha256=('e'*64);dllMvid=$productMvid}) $packageArtifact)}catch{$refused=$true};if(-not$refused){throw 'Another build identity received the candidate metadata.'}}
Reject 'reader trusted metadata: the candidate artifact''s SHA-256 under another module MVID' {[pscustomobject]@{dllSha256=$productSha;dllMvid='11111111-1111-4111-8111-111111111111'}} {param($r)[void](Get-KmcChunk7CandidateProductHooks $r $packageArtifact)}
foreach($h in @($nativeHooks)+@($productHooks)){Write-Output ('HOOK restoration '+$h.declaringType+'.'+$h.method+' token '+$h.token+' module '+$h.moduleMvid+' ('+$h.prefix+'/'+$h.postfix+')')}
foreach($h in $saveHooks){Write-Output ('HOOK manual-save '+$h.type+'.'+$h.method+' token '+$h.token+' module '+$h.moduleMvid)}
# Incorrect hook identities each reader must refuse (round hook unless stated).
$hookMutations=[ordered]@{
 'legacy method name NewRound'={param($h)$h[1].method='NewRound'}
 'legacy declaring type Kingmaker.UnitLogic.UnitCombatState'={param($h)$h[1].declaringType='Kingmaker.UnitLogic.UnitCombatState'}
 'neighbouring token 0600939E'={param($h)$h[1].token='0600939E'}
 'preparation token on the round hook'={param($h)$h[1].token='06000C3C'}
 'round hook in a foreign module'={param($h)$h[1].moduleMvid='11111111-1111-4111-8111-111111111111'}
 'preparation declaring type substituted'={param($h)$h[0].declaringType='Kingmaker.Controllers.Combat.UnitCombatState'}}
$versionMutations=[ordered]@{'the input version 2 as the normalized graph'=2;'unsupported normalized graph 5'=5;'normalized graph as the string 4'='4'}

# --- (1) Bootstrap: a historical schema-3 input normalized to 4, complete current observation. ---
$bootstrapTemplate=Read-KmcJson (Join-Path $repo 'tests/Chunk7Diagnostics/BootstrapInventoryEvidenceFixture.json')
function New-BootstrapObservation{$f=Copy-Json $bootstrapTemplate;Set-ProducerIdentity $f $fixtureMvid $f.request.dllSha256;$o=$f.artifact.observations;$in=Read-HistoricalInput $f.request.persistenceLoad.gameId $f.request.persistenceLoad.area
 $o.archive=New-ProducerArchiveRow $in.data;Copy-Json $f}
function Invoke-Bootstrap($f){Assert-KmcChunk7BootstrapInventoryEvidence $f.request $f.artifact $f.source}
Check 'bootstrap reader: schema-3 input decoded by the candidate codec, normalized graph 4 and producer-reflected hooks accepted' {$f=New-BootstrapObservation;if($f.artifact.observations.archive.schemaVersion-ne4){throw 'not normalized'};[void](Assert-NoFixtureIdentity $f $fixtureMvid);Invoke-Bootstrap $f}
foreach($m in $hookMutations.GetEnumerator()){$script:mutation=$m.Value;Reject ('bootstrap reader: '+$m.Key) {New-BootstrapObservation} {param($f)& $script:mutation $f.artifact.observations.noPreparation.hooks;Invoke-Bootstrap $f}}
foreach($m in $versionMutations.GetEnumerator()){$script:value=$m.Value;Reject ('bootstrap reader: '+$m.Key) {New-BootstrapObservation} {param($f)$f.artifact.observations.archive.schemaVersion=$script:value;Invoke-Bootstrap $f}}

# --- (2) Manual seed: the same producer-shaped cold inventory as its source, through the Manual seed reader. ---
$seedDirectory=Join-Path ([IO.Path]::GetTempPath()) ('kmc-producer-observations-'+[Guid]::NewGuid().ToString('N'))
try{
 [void][IO.Directory]::CreateDirectory($seedDirectory);$seedFixture=Join-Path $seedDirectory 'bootstrap-producer-shaped.json'
 [IO.File]::WriteAllText($seedFixture,((New-BootstrapObservation)|ConvertTo-Json -Depth 100),[Text.UTF8Encoding]::new($false))
 function Invoke-ManualSeed($f,$Candidate=$packageArtifact){Assert-KmcChunk7ManualSeedEvidence $f.request $f.artifact $f.source $f.inventory 'PASS' -CandidateArtifact $Candidate}
 # The suite's builder adds its Manual save observer with a synthetic completion token; the producer rows replace it (and every other copy).
 function New-CurrentManualSeed{$f=New-ManualSeedFixture;Set-ProducerIdentity $f $productMvid;$f} # in place: the builder's arrays must keep their shape
 Check 'Manual seed reader: producer-reflected hooks and normalized graph 4 (schema-3 input) accepted' {$f=New-CurrentManualSeed;[void](Assert-NoFixtureIdentity $f $fixtureMvid);if($f.artifact.observations.archive.schemaVersion-ne4){throw 'not normalized'};Invoke-ManualSeed $f}
 foreach($m in $hookMutations.GetEnumerator()){$script:mutation=$m.Value;Reject ('Manual seed reader: '+$m.Key) {New-CurrentManualSeed} {param($f)& $script:mutation $f.artifact.observations.noPreparation.hooks;Invoke-ManualSeed $f}}
 Reject 'Manual seed reader: impossible round hook in both agreeing cold-inventory copies (record copy and inventory artifact)' {New-CurrentManualSeed} {param($f)foreach($h in @($f.artifact.observations.sourceColdInventory.noPreparation.hooks[1],$f.inventory.observations.noPreparation.hooks[1])){$h.declaringType='Kingmaker.UnitLogic.UnitCombatState';$h.method='NewRound'};Invoke-ManualSeed $f}
 Reject 'Manual seed reader: agreeing cold-inventory copies give RestoreActor the RestoreDebt token' {New-CurrentManualSeed} {param($f)foreach($rows in @($f.artifact.observations.sourceColdInventory.noPreparation.hooks,$f.inventory.observations.noPreparation.hooks)){$rows[2].token=$rows[3].token};Invoke-ManualSeed $f}
 # Round 22 (R21-F2): the seed's normalized graph against its same-build cold inventory (both cold copies keep agreeing).
 $currentSeedFixture=$seedFixture;$earlierSeedFixture=Join-Path $repo 'tests/Chunk7Diagnostics/BootstrapInventoryEvidenceFixture.json'
 # Earlier-build synthetic fixture: module 33333333-..., its own product tokens and completion token 06001234, normalized 3 throughout.
 function New-EarlierManualSeed{$script:seedFixture=$earlierSeedFixture;try{New-ManualSeedFixture}finally{$script:seedFixture=$currentSeedFixture}}
 Check 'Manual seed reader: earlier-build synthetic fixture (module 33333333-..., declared historical, not the current DLL) seed 3 with cold inventory 3 accepted' {$f=New-EarlierManualSeed;if($f.request.dllMvid-cne$fixtureMvid-or$f.artifact.observations.archive.schemaVersion-ne3-or$f.artifact.observations.sourceColdInventory.archive.schemaVersion-ne3-or$f.inventory.observations.archive.schemaVersion-ne3){throw 'not the earlier 3/3 fixture'};Invoke-ManualSeed $f $historicalFixture}
 Reject 'Manual seed reader: seed normalized 3 beside its same-build cold inventory 4 (both cold copies agree)' {New-CurrentManualSeed} {param($f)$f.artifact.observations.archive.schemaVersion=3;Invoke-ManualSeed $f}
 Reject 'Manual seed reader: seed normalized 4 beside its same-build cold inventory 3 (both cold copies agree)' {New-EarlierManualSeed} {param($f)$f.artifact.observations.archive.schemaVersion=4;Invoke-ManualSeed $f $historicalFixture}
 Reject 'Manual seed reader: a uniform RestoreActor/RestoreDebt swap across all agreeing copies' {New-CurrentManualSeed} {param($f)foreach($rows in @($f.artifact.observations.noPreparation.hooks,$f.artifact.observations.sourceColdInventory.noPreparation.hooks,$f.inventory.observations.noPreparation.hooks)){$t=$rows[2].token;$rows[2].token=$rows[3].token;$rows[3].token=$t};Invoke-ManualSeed $f}
 Reject 'Manual seed reader: current 4/4 record with the pinned candidate artifact absent' {New-CurrentManualSeed} {param($f)Invoke-ManualSeed $f $absentArtifact}
 Reject 'Manual seed reader: current 4/4 record with a stale pinned candidate artifact (another SHA-256)' {New-CurrentManualSeed} {param($f)Invoke-ManualSeed $f $staleArtifact}
 Reject 'Manual seed reader: current 4/4 record with a package whose product member is another assembly' {New-CurrentManualSeed} {param($f)Invoke-ManualSeed $f $otherPackageArtifact}
 Reject 'Manual seed reader: earlier-build synthetic 3/3 record given the current package (a supplied mismatched product never falls back to the historical path)' {New-EarlierManualSeed} {param($f)Invoke-ManualSeed $f $packageArtifact}
 # Round 23 (R22-F4): the candidate's real SHA-256, MVID and tokens, with every normalized graph in the chain at 3.
 Reject 'Manual seed reader: record naming the candidate DLL whose seed and both cold-inventory copies report normalized 3' {New-CurrentManualSeed} {param($f)Set-ArchiveRowVersions $f 3;Invoke-ManualSeed $f}
 Reject 'Manual seed reader: candidate identity, product withheld, every graph changed to 3' {New-CurrentManualSeed} {param($f)Set-ArchiveRowVersions $f 3;Invoke-ManualSeed $f $null}
 # Round 23 (R22-F6): one temporary path, the same length and timestamp, different bytes (a changed alignment-padding byte).
 $replacedPath=Join-Path $artifactDirectory 'replaced\KingmakerMountedCombat.dll';[void][IO.Directory]::CreateDirectory((Split-Path $replacedPath -Parent))
 $firstBytes=[IO.File]::ReadAllBytes($productDll);$secondBytes=[byte[]]$firstBytes.Clone();if($secondBytes[$secondBytes.Length-1]-ne0){throw 'The built DLL has no trailing padding byte.'};$secondBytes[$secondBytes.Length-1]=1
 $stamp=[DateTime]::new(2026,11,28,12,0,0,[DateTimeKind]::Utc);[IO.File]::WriteAllBytes($replacedPath,$firstBytes);[IO.File]::SetLastWriteTimeUtc($replacedPath,$stamp)
 Check 'artifact boundary: the first bytes at the temporary path admit the record naming their digest' {$f=New-CurrentManualSeed;Invoke-ManualSeed $f (Read-KmcChunk7CandidateArtifactFile $replacedPath)}
 [IO.File]::WriteAllBytes($replacedPath,$secondBytes);[IO.File]::SetLastWriteTimeUtc($replacedPath,$stamp);$secondSha=Get-KmcSha256 $replacedPath
 Check 'artifact boundary: the replacement has the same path, length and timestamp but another digest' {$i=Get-Item -LiteralPath $replacedPath;if($i.Length-ne$firstBytes.Length-or$i.LastWriteTimeUtc-ne$stamp-or$secondSha-ceq$productSha){throw 'The replacement is not a same-tuple different-bytes file.'}}
 Reject 'artifact boundary: after the replacement, the record naming the first digest is refused' {New-CurrentManualSeed} {param($f)Invoke-ManualSeed $f (Read-KmcChunk7CandidateArtifactFile $replacedPath)}
 Check 'artifact boundary: after the replacement, the record naming the new digest is evaluated against the new bytes and accepted' {$f=New-CurrentManualSeed;Set-RecordDigest $f $productSha $secondSha;Invoke-ManualSeed $f (Read-KmcChunk7CandidateArtifactFile $replacedPath)}
 foreach($m in $versionMutations.GetEnumerator()){$script:value=$m.Value;Reject ('Manual seed reader: '+$m.Key) {New-CurrentManualSeed} {param($f)$f.artifact.observations.archive.schemaVersion=$script:value;Invoke-ManualSeed $f}}
}finally{} # the producer-shaped seed fixture is reused by the round-24 boundary cases; removed at the end

# --- (3) Manual-derived, non-missing archive (R13-F2, R18-F5). ---
$derivedFixtures=Join-Path $repo 'tests/Chunk7Diagnostics'
function Invoke-ManualDerived($f,$Candidate=$packageArtifact){Assert-KmcChunk7ManualDerivedEvidence $f.request $f.artifact $f.source 'PASS' -CandidateArtifact $Candidate}
# Current build: the schema-3 input decoded by the candidate (normalized 4) and this build's own Manual write (SourceSchema of its output).
function New-CurrentManualDerived([bool]$Paid=$true){$f=New-ManualDerivedFixture $Paid;Set-ProducerIdentity $f $fixtureMvid $f.request.dllSha256;Set-CurrentArchiveRows $f;$o=$f.artifact.observations;$in=Read-HistoricalInput $f.request.persistenceLoad.gameId $f.request.persistenceLoad.area
 $o.archive=New-ProducerArchiveRow $in.data;$o.nativeWrite.schema=Get-CurrentWrittenSchema $in.data;Copy-Json $f}
# Earlier build (schema-3 writer) control: the retained synthetic fixture with its own identity (module 33333333-..., product tokens
# 06001230/06001231/06001234 of that module, one completion token across source, copy and outer record) and 3/3 throughout its chain. The
# installed native rows are the real ones. It is not reflection of the current build and not native evidence.
function New-EarlierManualDerived{$f=New-ManualDerivedFixture $true;Copy-Json $f}
function Get-CompletionTokens($f){@(@($f.artifact.observations.nativeSave.hooks[2],$f.artifact.observations.sourceManualObservations.nativeSave.hooks[2],$f.source.observations.nativeSave.hooks[2])|ForEach-Object{$_.token}|Select-Object -Unique)}
foreach($paid in @($true,$false)){$script:paid=$paid;$label=if($paid){'paid'}else{'existing-Horse'}
 Check ('Manual-derived reader ('+$label+'): schema-3 input decoded by the current writer, graph 4 with its own Manual write 4, producer hooks accepted') {$f=New-CurrentManualDerived $script:paid;if($f.artifact.observations.archive.schemaVersion-ne4-or$f.artifact.observations.nativeWrite.schema-ne4){throw 'not 4/4'};[void](Assert-NoFixtureIdentity $f $fixtureMvid);[void](Assert-ArchiveRowVersions $f 4);Invoke-ManualDerived $f}}
Check 'Manual-derived reader: earlier-build synthetic fixture (module 33333333-..., its own product tokens, not the current DLL) 3/3 throughout its chain accepted' {$f=New-EarlierManualDerived;if($f.artifact.observations.nativeWrite.schema-ne3-or$f.request.dllMvid-cne$fixtureMvid-or$f.request.dllMvid-ceq$productMvid){throw 'not the earlier-build fixture'};if(@(Get-CompletionTokens $f).Count-ne1){throw 'The synthetic fixture carries more than one completion token.'};[void](Assert-ArchiveRowVersions $f 3);Invoke-ManualDerived $f $historicalFixture}
Reject 'Manual-derived reader: same-process crossing, normalized graph 3 beside its own Manual write 4' {New-CurrentManualDerived} {param($f)$f.artifact.observations.archive.schemaVersion=3;Invoke-ManualDerived $f}
Reject 'Manual-derived reader: same-process crossing, normalized graph 4 beside its own Manual write 3' {New-EarlierManualDerived} {param($f)$f.artifact.observations.archive.schemaVersion=4;Invoke-ManualDerived $f $historicalFixture}
foreach($m in $hookMutations.GetEnumerator()){$script:mutation=$m.Value;Reject ('Manual-derived reader: '+$m.Key) {New-CurrentManualDerived} {param($f)& $script:mutation $f.artifact.observations.noPreparation.hooks;Invoke-ManualDerived $f}}
# Round 22 (R21-F1): completion-token disagreement and a uniform swap of the reflected current restoration bindings.
Reject 'Manual-derived reader: synthetic fixture whose outer completion token 0600A777 differs from its source and copy 06001234 (same module)' {New-EarlierManualDerived} {param($f)$f.artifact.observations.nativeSave.hooks[2].token='0600A777';Invoke-ManualDerived $f $historicalFixture}
foreach($paid in @($true,$false)){$script:paid=$paid;$label=if($paid){'paid'}else{'existing-Horse'}
 Reject ('Manual-derived reader ('+$label+'): outer RecordCompletedSave token differs from its same-candidate source and copy') {New-CurrentManualDerived $script:paid} {param($f)$f.artifact.observations.nativeSave.hooks[2].token=$(if($f.artifact.observations.nativeSave.hooks[2].token-ceq'06FFFFFD'){'06FFFFFC'}else{'06FFFFFD'});Invoke-ManualDerived $f}
 Reject ('Manual-derived reader ('+$label+'): a uniform RestoreActor/RestoreDebt swap across all otherwise agreeing copies') {New-CurrentManualDerived $script:paid} {param($f)foreach($rows in @($f.artifact.observations.noPreparation.hooks,$f.artifact.observations.sourceManualObservations.noPreparation.hooks,$f.artifact.observations.sourceManualObservations.sourceColdInventory.noPreparation.hooks,$f.source.observations.noPreparation.hooks,$f.source.observations.sourceColdInventory.noPreparation.hooks)){$t=$rows[2].token;$rows[2].token=$rows[3].token;$rows[3].token=$t};Invoke-ManualDerived $f}
 Reject ('Manual-derived reader ('+$label+'): a uniform RecordCompletedSave token change across all otherwise agreeing copies') {New-CurrentManualDerived $script:paid} {param($f)foreach($rows in @($f.artifact.observations.nativeSave.hooks,$f.artifact.observations.sourceManualObservations.nativeSave.hooks,$f.source.observations.nativeSave.hooks)){$rows[2].token='06FFFFFD'};Invoke-ManualDerived $f}}
foreach($paid in @($true,$false)){$script:paid=$paid;$label=if($paid){'paid'}else{'existing-Horse'}
 Reject ('Manual-derived reader ('+$label+'): current 4/4 record with the pinned candidate artifact absent') {New-CurrentManualDerived $script:paid} {param($f)Invoke-ManualDerived $f $absentArtifact}
 Reject ('Manual-derived reader ('+$label+'): current 4/4 record with a package whose product member is another assembly') {New-CurrentManualDerived $script:paid} {param($f)Invoke-ManualDerived $f $otherPackageArtifact}
 # Round 23 (R22-F4): the candidate's real SHA-256, MVID and tokens; every normalized graph and the output writer at 3.
 Reject ('Manual-derived reader ('+$label+'): record naming the candidate DLL whose whole chain and output writer report 3') {New-CurrentManualDerived $script:paid} {param($f)Set-ArchiveRowVersions $f 3;$f.artifact.observations.nativeWrite.schema=3;Invoke-ManualDerived $f}
 # Round 23 (R22-F3): the supplied source's save rows and their copy pass the exact three-row validation.
 Reject ('Manual-derived reader ('+$label+'): source and copy with the completion save row removed') {New-CurrentManualDerived $script:paid} {param($f)foreach($save in @($f.source.observations.nativeSave,$f.artifact.observations.sourceManualObservations.nativeSave)){$save.hooks=@($save.hooks[0],$save.hooks[1])};Invoke-ManualDerived $f}
 Reject ('Manual-derived reader ('+$label+'): source and copy with the completion save row in a foreign module') {New-CurrentManualDerived $script:paid} {param($f)foreach($save in @($f.source.observations.nativeSave,$f.artifact.observations.sourceManualObservations.nativeSave)){$save.hooks[2].moduleMvid='11111111-1111-4111-8111-111111111111'};Invoke-ManualDerived $f}
 Reject ('Manual-derived reader ('+$label+'): current 4/4 record with a stale candidate artifact (another SHA-256)') {New-CurrentManualDerived $script:paid} {param($f)Invoke-ManualDerived $f $staleArtifact}}
Reject 'Manual-derived reader: earlier-build synthetic 3/3 record given the current package (no historical fallback)' {New-EarlierManualDerived} {param($f)Invoke-ManualDerived $f $packageArtifact}
# --- Round 24 (R23-F3): the owner-seed Manual 303 -> 304 output against its own producing artifact, independent of its assisted source. ---
function New-CurrentOwnerSeedDerived{$f=New-OwnerSeedDerivedFixture;Set-ProducerIdentity $f $fixtureMvid $f.request.dllSha256;$in=Read-HistoricalInput $f.request.persistenceLoad.gameId $f.request.persistenceLoad.area
 $f.artifact.observations.nativeWrite.schema=Get-CurrentWrittenSchema $in.data;Copy-Json $f}
Check 'Manual-derived reader (owner seed 303 -> 304): missing mounted input and current output (writer 4, reflected product hooks) accepted' {$f=New-CurrentOwnerSeedDerived;if($f.artifact.observations.archive.kind-cne'Missing'-or$f.artifact.observations.nativeWrite.schema-ne4){throw 'not the current owner-seed output'};[void](Assert-NoFixtureIdentity $f $fixtureMvid);Invoke-ManualDerived $f}
Reject 'Manual-derived reader (owner seed 303 -> 304): only the outer output writer changed from 4 to 3' {New-CurrentOwnerSeedDerived} {param($f)$f.artifact.observations.nativeWrite.schema=3;Invoke-ManualDerived $f}
Reject 'Manual-derived reader (owner seed 303 -> 304): only the outer RecordCompletedSave token changed to another valid token' {New-CurrentOwnerSeedDerived} {param($f)$f.artifact.observations.nativeSave.hooks[2].token=$(if($f.artifact.observations.nativeSave.hooks[2].token-ceq'06FFFFFD'){'06FFFFFC'}else{'06FFFFFD'});Invoke-ManualDerived $f}
Reject 'Manual-derived reader (owner seed 303 -> 304): current output with no supplied artifact' {New-CurrentOwnerSeedDerived} {param($f)Invoke-ManualDerived $f $null}
# Round 25 (R24-F4): the request names the candidate's SHA-256 and MVID with its reflected hooks; the product is withheld; only the writer says 3.
Reject 'Manual-derived reader (owner seed 303 -> 304): candidate identity, product withheld, only the outer writer changed to 3' {New-CurrentOwnerSeedDerived} {param($f)$f.artifact.observations.nativeWrite.schema=3;Invoke-ManualDerived $f $null}
Reject 'Manual-derived reader (owner seed 303 -> 304): candidate identity offered as the synthetic historical producer, outer writer 3' {New-CurrentOwnerSeedDerived} {param($f)$f.artifact.observations.nativeWrite.schema=3;Invoke-ManualDerived $f $historicalFixture}
Check 'Manual-derived reader (owner seed 303 -> 304): declared historical producer with missing input and qualified writer 3 accepted' {
 $f=New-OwnerSeedDerivedFixture
 if($f.artifact.observations.archive.kind-cne'Missing'-or$f.artifact.observations.nativeWrite.schema-ne3){throw 'not the historical owner-seed output'}
 Invoke-ManualDerived $f $historicalFixture
}
Check 'Manual-derived reader (owner seed 303 -> 304): matching historical producer refuses changing only the outer writer from 3 to 4' {
 $f=New-OwnerSeedDerivedFixture
 $f.artifact.observations.nativeWrite.schema=4
 try{Invoke-ManualDerived $f $historicalFixture}catch{
  if($_.Exception.Message-cmatch'differs from the historical producer'){return}
  throw
 }
 throw 'The historical reader accepted an outer writer its producer could not emit.'
}
# --- Round 24: the cumulative output against its producing artifact (the same outer check, cumulative mode). ---
$FixtureDirectory=Join-Path $repo 'tests/Chunk7Diagnostics'
function New-CurrentCumulative{$f=New-CumulativeFixture $true;Set-ProducerIdentity $f $fixtureMvid $f.request.dllSha256;Set-CurrentArchiveRows $f;$f.artifact.observations.nativeWrite.schema=Get-CurrentWrittenSchema (Read-HistoricalInput $f.request.persistenceLoad.gameId $f.request.persistenceLoad.area).data;$f}
function Invoke-Cumulative($f,$Candidate){Assert-KmcChunk7CumulativeEvidence $f.request $f.artifact $f.source 'PASS' $null -CandidateArtifact $Candidate}
Check 'cumulative reader: current-writer output (writer 4, reflected product hooks) accepted with the matching artifact' {$f=New-CurrentCumulative;[void](Assert-NoFixtureIdentity $f $fixtureMvid);Invoke-Cumulative $f $packageArtifact}
Reject 'cumulative reader: current-writer output with no supplied artifact' {New-CurrentCumulative} {param($f)Invoke-Cumulative $f $null}
Reject 'cumulative reader: candidate identity, product withheld, only the outer writer changed to 3' {New-CurrentCumulative} {param($f)$f.artifact.observations.nativeWrite.schema=3;Invoke-Cumulative $f $null}
Reject 'cumulative reader: only the outer output writer changed from 4 to 3 (artifact supplied)' {New-CurrentCumulative} {param($f)$f.artifact.observations.nativeWrite.schema=3;Invoke-Cumulative $f $packageArtifact}
Check 'cumulative reader: earlier-build synthetic 3/3 cumulative record accepted under its test-declared historical identity' {$f=New-CumulativeFixture $true;Invoke-Cumulative $f $historicalFixture}

# --- Round 24 (R22-F5): caller boundaries. Reader trees whose build output (the readers' former ..\..\bin\Release) is absent or stale. ---
$wrapperRoot=Join-Path $lab ('analysis-cache/producer-observations-wrappers-'+[Guid]::NewGuid().ToString('N'));$bridgeOutput=$wrapperRoot;[void][IO.Directory]::CreateDirectory($bridgeOutput)
$readerTrees=[ordered]@{'absent local build output'=(Join-Path $artifactDirectory 'tree-absent');'stale local build output'=(Join-Path $artifactDirectory 'tree-stale')}
foreach($tree in $readerTrees.Values){$runtime=Join-Path $tree 'scripts\runtime';[void][IO.Directory]::CreateDirectory($runtime);foreach($leaf in @('Chunk7ManualSeedEvidence.ps1','Chunk7ManualDerivedEvidence.ps1','Chunk7ManualDerivedFixtures.ps1')){Copy-Item -LiteralPath (Join-Path $ReaderDirectory $leaf) -Destination (Join-Path $runtime $leaf)}}
[void][IO.Directory]::CreateDirectory((Join-Path $readerTrees['stale local build output'] 'bin\Release'));Copy-Item -LiteralPath $staleCandidate -Destination (Join-Path $readerTrees['stale local build output'] 'bin\Release\KingmakerMountedCombat.dll')
Check 'reader trees: absent tree has no build output; stale tree''s build output is another assembly; no reader or validator names a build output' {
 if(Test-Path -LiteralPath (Join-Path $readerTrees['absent local build output'] 'bin')){throw 'The absent tree has a build output.'}
 if((Get-KmcSha256 (Join-Path $readerTrees['stale local build output'] 'bin\Release\KingmakerMountedCombat.dll'))-ceq$productSha){throw 'The stale tree holds the candidate.'}
 foreach($leaf in @('Chunk7ManualSeedEvidence.ps1','Chunk7ManualDerivedEvidence.ps1','Chunk7ManualDerivedFixtures.ps1','Chunk7AcquiredManualFixtures.ps1','Chunk7CumulativeAcquisitionFixtures.ps1','Test-RuntimeGameResult.ps1','Test-RuntimeResult.ps1')){if([IO.File]::ReadAllText((Join-Path $ReaderDirectory $leaf))-match'bin[\\/]Release'){throw ('A reader names a build output: '+$leaf)}}}
# The readers are loaded from the tree inside the call scope (dynamic scoping); their $PSScriptRoot is the tree's scripts\runtime.
function Invoke-WithReaderTree([string]$Tree,[scriptblock]$Action){foreach($leaf in @('Chunk7ManualSeedEvidence.ps1','Chunk7ManualDerivedEvidence.ps1','Chunk7ManualDerivedFixtures.ps1')){. (Join-Path $Tree ('scripts\runtime\'+$leaf))};& $Action}
function Add-BoundaryCases([string]$Boundary,[scriptblock]$NewCase,[scriptblock]$Invoke){
 $script:boundaryNew=$NewCase;$script:boundaryInvoke=$Invoke
 foreach($t in $readerTrees.GetEnumerator()){$script:boundaryTree=$t.Value
  Check ($Boundary+': matching package accepted with '+$t.Key) {$c=& $script:boundaryNew;Invoke-WithReaderTree $script:boundaryTree {& $script:boundaryInvoke $c $packageArtifact (Join-Path $artifactDirectory 'candidate.zip')}}}
 Reject ($Boundary+': mismatched supplied product refused') {& $script:boundaryNew} {param($c)& $script:boundaryInvoke $c $otherPackageArtifact (Join-Path $artifactDirectory 'other.zip')}
 Reject ($Boundary+': current record with the matching DLL present in bin\Release but no supplied product (no substitution)') {& $script:boundaryNew} {param($c)& $script:boundaryInvoke $c $null ''}}
# (a) the Manual seed artifact wrapper and (b) the Manual-derived artifact wrapper, over on-disk manifests, artifacts and lineage files.
Add-BoundaryCases 'Manual seed artifact wrapper' {New-SeedWrapperCase {New-CurrentManualSeed}} {param($c,$a,$p)Assert-KmcChunk7ManualSeedArtifact $c.request $c.manifest 'PASS' -CandidateArtifact $a}
Add-BoundaryCases 'Manual-derived artifact wrapper (paid)' {New-DerivedWrapperCase {New-CurrentManualDerived $true}} {param($c,$a,$p)Assert-KmcChunk7ManualDerivedArtifact $c.request $c.manifest 'PASS' -CandidateArtifact $a}
# (c) source qualification: the real qualifier, Manual seed wrapper, manifest reader, output check and Manual seed reader. Only the file system
# (documents, digests, metadata), the earlier bootstrap/cold lineage qualifier and the strict manifest-file check are substituted.
# The seed run (request, Manual seed artifact, bootstrap evidence and cold inventory) is the Manual seed suite's coherent world with the
# candidate identity; the selection is the Manual-derived fixture's, pointed at that run and archive.
function New-QualificationCase{$seed=New-CurrentManualSeed;$derived=New-CurrentManualDerived $true
 $sel=Copy-Json $derived.request.manualDerived;$sel.sourceRunId=$seed.request.runId;$sel.sourceArchiveSha256=$seed.artifact.observations.nativeWrite.sha256
 [pscustomobject]@{seed=$seed;selection=$sel;fixture=$seed.request.fixture;candidate=[pscustomobject]@{commit=$seed.request.commit;dllSha256=$seed.request.dllSha256;dllMvid=$seed.request.dllMvid}}}
function Invoke-ConnectedQualification($c,$a,$p){
 $seed=$c.seed;$q=$seed.request;if($null-eq$q.PSObject.Properties['transactionToken']){$q|Add-Member -NotePropertyName transactionToken -NotePropertyValue ('a'*64)}
 $vlab=[IO.Path]::GetFullPath((Split-Path (Split-Path $q.evidenceRoot -Parent) -Parent));$run=$q.runId
 $root=[IO.Path]::GetFullPath((Join-Path $vlab ('runtime-evidence\'+$run)));$profile=[IO.Path]::GetFullPath((Join-Path $vlab ('runtime-staging\persistence-'+$run)))
 if($root-cne[IO.Path]::GetFullPath($q.evidenceRoot)){throw 'The seed evidence root is not its lab run root.'}
 $docs=@{};$hashes=@{};$meta=@{};$manifestHash='b'*64;$gameHash='c'*64;$artifactHash=$c.selection.sourceArtifactSha256
 $receipt=[ordered]@{status='PASS';errors=@();evidenceManifestSha256=$manifestHash;gameResultSha256=$gameHash;restoredSaveInventoryDigest=('d'*64);modsRestored=$true;workingRestored=$true;baselineImmutable=$true;saveProtectionPassed=$true;saveWriteAllowlistPassed=$true;assertionFailCount=0;subscenarioFailCount=0;baselineLoadRequestCount=0;unauthorizedLoadRequestCount=0;unauthorizedSaveRequestCount=0;loadRequestCount=1;workingLoadRequestCount=1;saveRequestCount=1;workingSaveRequestCount=1;fixtureIdentityVerified=$true}
 foreach($key in @('runId','scenario','branch','commit','productVersion','dllSha256','dllMvid','transactionToken')){$receipt[$key]=$q.$key}
 $result=[pscustomobject]$receipt;$game=Copy-Json $result
 $isolation=[pscustomobject]@{runId=$run;stagingMode='base-game-only-kmc';stageVerified=$true;dependenciesUnchanged=$true;processExited=$true;modsRestored=$true;saveProtectionPassed=$true;gameReportedPass=$true;nativeInventoryObserved=$true;nativeCompatibilityQualified=$true}
 $owner=[pscustomobject]@{runId=$run;scenario=$q.scenario;transactionToken=$q.transactionToken;sourceSha256=$q.manualSeed.sourceArchiveSha256;saveRoot=(Join-Path $profile 'Saved Games');persistenceCase=$null}
 $manifest=[pscustomobject]@{artifacts=@([pscustomobject]@{relativePath='chunk7-manual-seed-evidence.json';kind='chunk7-manual-seed-evidence';length=[long]100;sha256=$artifactHash})}
 foreach($row in @(@('runtime-request.json',$q),@('runtime-result.json',$result),@('runtime-game-result.json',$game),@('base-game-isolation-result.json',$isolation),@('runtime-artifacts.json',$manifest),@('chunk7-manual-seed-evidence.json',$seed.artifact))){$path=Join-Path $root $row[0];$docs[$path]=$row[1];$hashes[$path]='e'*64;$meta[$path]=100}
 $hashes[(Join-Path $root 'runtime-artifacts.json')]=$manifestHash;$hashes[(Join-Path $root 'runtime-game-result.json')]=$gameHash;$hashes[(Join-Path $root 'chunk7-manual-seed-evidence.json')]=$artifactHash
 $docs[(Join-Path $profile 'owner.json')]=$owner;$hashes[(Join-Path $profile 'owner.json')]='e'*64;$meta[(Join-Path $profile 'owner.json')]=100
 foreach($row in @(@($q.manualSeed.sourceRunId,'chunk7-native-bootstrap-evidence.json',$seed.source,$q.manualSeed.sourceArtifactSha256),@($q.manualSeed.inventoryRunId,'chunk7-bootstrap-inventory-evidence.json',$seed.inventory,$q.manualSeed.inventoryArtifactSha256))){$path=[IO.Path]::GetFullPath((Join-Path (Join-Path $vlab ('runtime-evidence\'+$row[0])) $row[1]));$docs[$path]=$row[2];$hashes[$path]=$row[3];$meta[$path]=100}
 $w=$seed.artifact.observations.nativeWrite;$hashes[[IO.Path]::GetFullPath($w.path)]=$w.sha256;$meta[[IO.Path]::GetFullPath($w.path)]=@([long]$w.length,[long]$w.lastWriteTimeUtcTicks)
 $input=$q.persistenceLoad;$inputPath=[IO.Path]::GetFullPath((Join-Path (Join-Path $profile 'Saved Games') $input.fileName));$hashes[$inputPath]=$input.sha256;$meta[$inputPath]=@([long]$input.length,[long]$input.lastWriteTimeUtcTicks)
 function Get-KmcLabRoot {$vlab}
 function Assert-KmcDirectoryTreeCloneable($Path,$Description){}
 function Assert-KmcNotReparsePoint($Path,$Description){}
 function Assert-KmcNotHardLink($Path,$Description){}
 function Assert-KmcManifestJsonMembersUnique($Path,$Description){}
 function Assert-KmcChildPath($Path,$Parent,$Description){$x=[IO.Path]::GetFullPath($Path);$y=[IO.Path]::GetFullPath($Parent).TrimEnd('\')+'\';if(-not$x.StartsWith($y,[StringComparison]::OrdinalIgnoreCase)){throw 'foreign path'};$x}
 function Read-KmcJson($Path){$k=[IO.Path]::GetFullPath($Path);if(-not$docs.ContainsKey($k)){throw ('unadmitted document '+$k)};ConvertTo-KmcChunk7Canonical $docs[$k]|ConvertFrom-Json}
 function Get-KmcSha256($Path){$k=[IO.Path]::GetFullPath($Path);if(-not$hashes.ContainsKey($k)){throw ('unadmitted digest '+$k)};$hashes[$k]}
 function Get-Item{param([string]$LiteralPath,[switch]$Force)$k=[IO.Path]::GetFullPath($LiteralPath);if(-not$meta.ContainsKey($k)){throw ('unadmitted metadata '+$k)};$m=@($meta[$k]);$ticks=if($m.Count-gt1){$m[1]}else{638960000000000000};[pscustomobject]@{Length=[long]$m[0];LastWriteTimeUtc=[DateTime]::new([long]$ticks,[DateTimeKind]::Utc)}}
 function Get-KmcChunk7ManualSeedSource($Selection,$Fixture,$Candidate){[pscustomobject]@{descriptor=$q.persistenceLoad}}
 function Assert-KmcReadOnlyArtifactManifest($Request,$Hash,[switch]$GameResult){if($Hash-cne$manifestHash-or-not$GameResult){throw 'manifest bound incorrectly'}}
 # The synthetic seed world carries no acquisition body/race pins for any Manual-derived case, so the selection readiness-pin predicate (not a
 # product-identity check) is substituted; it is exercised by the Manual-derived source suite.
 function Assert-KmcManualDerivedSourcePins($Selection,$Observations){}
 $r=Get-KmcChunk7ManualDerivedSource $c.selection $c.fixture $c.candidate $a
 if($r.descriptor.sha256-cne$c.selection.sourceArchiveSha256-or$r.manualRunId-cne$run){throw 'The qualified source descriptor was lost.'}}
Add-BoundaryCases 'Manual-derived source qualification (connected through the real Manual seed wrapper and reader)' {New-QualificationCase} {param($c,$a,$p)Invoke-ConnectedQualification $c $a $p}
# (c2) Round 25 (R22-F5): the remaining callers that re-enter the owned-pair Manual ancestry. Each real caller runs; only its unrelated
# guards (lock owner, game process, selection shape, receipt set) are substituted, and the owned-pair source it calls is replaced by a
# forwarding probe that runs the real connected qualification (qualifier, Manual seed wrapper, manifest reader, output check, Manual seed
# reader) with exactly the artifact the caller forwarded, then stops the caller with a sentinel after the reader accepted.
Check 'callers: the case and source-case helpers the capital-cold parent uses are loaded' {foreach($name in @('Test-KmcChunk7CapitalColdCase','Get-KmcChunk7PersistenceSourceCase','Get-KmcChunk7CapitalColdSource','Get-KmcChunk7ProgressionSource','New-KmcOwnedSchema1Input','New-KmcOwnedSchema2Input','New-KmcChunk7LoadRefusalInput')){if($null-eq(Get-Command $name -ErrorAction SilentlyContinue)){throw ('Missing '+$name)}}}
function Invoke-ThroughCaller([string]$Caller,$c,$a){
 $script:forwardCase=$c;$sentinel='KMC-FORWARDED-TO-THE-REAL-READER-AND-ACCEPTED'
 function Get-KmcChunk7OwnedPairsSource{param($Selection,$PersistenceCase,$Fixture,$Candidate,$AreaTarget=$null,$CandidateArtifact=$null)Invoke-ConnectedQualification $script:forwardCase $CandidateArtifact '';throw 'KMC-FORWARDED-TO-THE-REAL-READER-AND-ACCEPTED'}
 function Assert-KmcRuntimeLockOwner($Lock){};function Assert-KmcNoGameProcesses{};function Assert-KmcChunk7OwnedPairsSelection($Probe){};function Test-KmcChunk7LoadRefusal($Probe){$true}
 function Assert-KmcChunk7ProgressionSelection($Request){};function Test-KmcChunk7ProgressionColdSelection($Selection){$false};function Test-KmcChunk7PaidProgressionCase($Case){$false};function Test-KmcChunk7OwnedProgressionCase($Case){$true}
 $pairs=[ordered]@{sourceRunId='synthetic-owned-source';sourceArtifactSha256=('a'*64);sourceArchiveSha256=('b'*64);riderAId='r';mountAId='m';riderBId='q';mountBId='n';partyIds=@('r')}
 function New-PairsRow($Head){$row=[pscustomobject]$Head;foreach($k in $pairs.Keys){$row|Add-Member -NotePropertyName $k -NotePropertyValue $pairs[$k]};$row}
 $sel=New-PairsRow ([ordered]@{case='owner-seed-checkpoint-load';checkpointSourceRunId='synthetic-capital-parent';ownedSource=[pscustomobject]@{}})
 $capitalCase='multi-exploration-capital-arrival-cold-manual'
 function Get-KmcChunk7OwnedReceiptSet($RunId,$Leaf){[pscustomobject]@{request=[pscustomobject]@{scenario='chunk7-owned-two-pair-campaign';ownedPairs=(New-PairsRow ([ordered]@{case='persistence-load'}));persistenceCase=(Get-KmcChunk7PersistenceSourceCase $capitalCase);persistenceAreaTarget=$null}}}
 $lock=[pscustomobject]@{RunId='synthetic-lock'}
 try{switch($Caller){
  'capital-cold parent'{[void](Get-KmcChunk7CapitalColdSource $sel $capitalCase $c.fixture $c.candidate $null $a)}
  'owned progression'{[void](Get-KmcChunk7ProgressionSource $sel $c.fixture $c.candidate -CandidateArtifact $a)}
  'inherited schema-1 locked recheck'{[void](New-KmcOwnedSchema1Input $null $sel $c.fixture $c.candidate $lock -CandidateArtifact $a)}
  'inherited schema-2 locked recheck'{[void](New-KmcOwnedSchema2Input $null $sel $c.fixture $c.candidate $lock -CandidateArtifact $a)}
  'load-refusal derivation'{[void](New-KmcChunk7LoadRefusalInput $null $sel 'synthetic-checkpoint' $c.fixture $c.candidate $lock -CandidateArtifact $a)}
  default{throw 'Unknown caller.'}}}catch{if($_.Exception.Message-ceq$sentinel){return};throw}
 throw 'The caller did not reach its owned-pair Manual source.'}
foreach($caller in @('capital-cold parent','owned progression','inherited schema-1 locked recheck','inherited schema-2 locked recheck','load-refusal derivation')){$script:forwardCaller=$caller
 Add-BoundaryCases ('caller '+$caller) {New-QualificationCase} {param($c,$a,$p)Invoke-ThroughCaller $script:forwardCaller $c $a}}
# Every runtime caller of the Manual source functions and Manual reader wrappers forwards the selected artifact or a pinned historical producer.
Check 'callers: no runtime call of a Manual source function or Manual reader omits the artifact or a caller-declared historical producer' {
 $names=@('Get-KmcChunk7OwnedPairsSource','Get-KmcChunk7OwnedPairsManualSource','Get-KmcChunk7CapitalColdSource','Get-KmcChunk7AcquiredManualSource','Get-KmcChunk7ManualDerivedSource','Get-KmcChunk7CumulativeSource','Get-KmcChunk7SmallManualSource','Get-KmcChunk7ProgressionSource','Get-KmcChunk7OwnedProgressionSource','Get-KmcChunk7PaidProgressionSource','New-KmcOwnedSchema1Input','New-KmcOwnedSchema2Input','New-KmcChunk7LoadRefusalInput','Assert-KmcChunk7ManualSeedArtifact','Assert-KmcChunk7ManualDerivedArtifact','Assert-KmcChunk7CumulativeArtifact','Assert-KmcChunk7ManualSeedEvidence','Assert-KmcChunk7ManualDerivedEvidence','Assert-KmcChunk7CumulativeEvidence')
 $missing=[Collections.Generic.List[string]]::new()
 foreach($file in @(Get-ChildItem -LiteralPath $ReaderDirectory -Filter '*.ps1' -File)){$ast=[Management.Automation.Language.Parser]::ParseFile($file.FullName,[ref]$null,[ref]$null)
  foreach($call in @($ast.FindAll({param($n)$n-is[Management.Automation.Language.CommandAst]-and$n.GetCommandName()-cin$names},$true))){
   $t=$call.Extent.Text;$ok=$t-cmatch'[\$]CandidateArtifact|[\$]candidateArtifact|New-KmcChunk7HistoricalProducer'
   # The F09/sixth-hire leaves of Get-KmcChunk7ManualDerivedSource never reach a Manual reader; their pinned historical producers are declared at the reader calls.
   if(-not$ok-and$call.GetCommandName()-ceq'Get-KmcChunk7ManualDerivedSource'-and$file.Name-cin@('Chunk7FifthHorseColdSource.ps1','Chunk7SixthHorseColdSource.ps1')){$ok=$true}
   if(-not$ok){$missing.Add($file.Name+':'+$call.Extent.StartLineNumber+' '+$call.GetCommandName())}}}
 if($missing.Count){throw ('Unforwarded: '+($missing-join'; '))}}
# (d) both result validators: their own parameter, acquisition and Manual wrapper statements, executed from their source text.
$launcherAst=[Management.Automation.Language.Parser]::ParseFile((Join-Path $ReaderDirectory 'Invoke-KingmakerRuntimeScenario.ps1'),[ref]$null,[ref]$null)
Check 'launcher: one package acquisition before the first source qualification; both validators receive -PackagePath $PackagePath' {
 $commands=@($launcherAst.FindAll({param($n)$n-is[Management.Automation.Language.CommandAst]},$true))
 $acquire=@($commands|Where-Object{$_.GetCommandName()-ceq'Get-KmcChunk7SelectedCandidateArtifact'});$sources=@($commands|Where-Object{$_.GetCommandName()-cin@('Get-KmcChunk7ManualDerivedSource','Get-KmcChunk7AcquiredManualSource','Get-KmcChunk7CumulativeSource')})
 if($acquire.Count-ne1-or$acquire[0].Extent.Text-cnotmatch'-PackagePath \$PackagePath'-or@($sources|Where-Object{$_.Extent.StartOffset-lt$acquire[0].Extent.StartOffset}).Count-or@($sources|Where-Object{$_.Extent.Text-cnotlike'* $candidateArtifact'}).Count-or$sources.Count-ne9){throw 'Launcher acquisition or source forwarding differs.'}
 foreach($leaf in @('Test-RuntimeGameResult.ps1','Test-RuntimeResult.ps1')){$v=@($commands|Where-Object{$_.InvocationOperator-eq[Management.Automation.Language.TokenKind]::Ampersand-and$_.Extent.Text-clike('*'+$leaf+'*')});if($v.Count-ne1-or$v[0].Extent.Text-cnotlike'*-PackagePath $PackagePath*'){throw ('Validator invocation lacks the package: '+$leaf)}}}
$validatorStatements=@{}
foreach($leaf in @('Test-RuntimeGameResult.ps1','Test-RuntimeResult.ps1')){
 $ast=[Management.Automation.Language.Parser]::ParseFile((Join-Path $ReaderDirectory $leaf),[ref]$null,[ref]$null)
 $acq=@($ast.FindAll({param($n)$n-is[Management.Automation.Language.AssignmentStatementAst]-and$n.Left.Extent.Text-ceq'$candidateArtifact'},$true))
 $calls=@($ast.FindAll({param($n)$n-is[Management.Automation.Language.CommandAst]-and$n.GetCommandName()-cin@('Assert-KmcChunk7ManualDerivedArtifact','Assert-KmcChunk7ManualSeedArtifact')},$true))
 $params=@($ast.ParamBlock.Parameters|ForEach-Object{$_.Name.VariablePath.UserPath})
 Check ($leaf+': PackagePath and ProductDllPath parameters, one verified acquisition, both Manual wrappers given -CandidateArtifact $candidateArtifact') {if('PackagePath'-cnotin$params-or'ProductDllPath'-cnotin$params-or$acq.Count-ne1-or$acq[0].Extent.Text-cnotmatch'Get-KmcChunk7SelectedCandidateArtifact -PackagePath \$PackagePath -ProductDllPath \$ProductDllPath -Identity \$request'-or$calls.Count-ne2-or@($calls|Where-Object{$_.Extent.Text-cnotlike'*-CandidateArtifact $candidateArtifact'}).Count){throw 'Validator forwarding differs.'}}
 $validatorStatements[$leaf]=@(@($acq[0].Extent.Text)+@($calls|ForEach-Object{$_.Extent.Text}))}
function Invoke-ValidatorStatements([string]$Leaf,$Case,[string]$Package){$request=$Case.request;$validatedArtifactManifest=$Case.manifest;$PackagePath=$Package;$ProductDllPath='';$game=[pscustomobject]@{status='PASS'};$result=$game
 foreach($statement in $validatorStatements[$Leaf]){. ([scriptblock]::Create($statement))}}
foreach($leaf in @('Test-RuntimeGameResult.ps1','Test-RuntimeResult.ps1')){$script:validatorLeaf=$leaf
 Add-BoundaryCases ($leaf+' (Manual seed record)') {New-SeedWrapperCase {New-CurrentManualSeed}} {param($c,$a,$p)Invoke-ValidatorStatements $script:validatorLeaf $c $p}
 Add-BoundaryCases ($leaf+' (Manual-derived record)') {New-DerivedWrapperCase {New-CurrentManualDerived $true}} {param($c,$a,$p)Invoke-ValidatorStatements $script:validatorLeaf $c $p}}
# Round 20: both source copies agree (the source record and the outer record's copy), yet each carries the impossible round hook.
foreach($paid in @($true,$false)){$script:paid=$paid;$label=if($paid){'paid'}else{'existing-Horse'}
 Reject ('Manual-derived reader ('+$label+'): impossible round hook in both agreeing Manual seed source copies') {New-CurrentManualDerived $script:paid} {param($f)foreach($h in @($f.source.observations.noPreparation.hooks[1],$f.artifact.observations.sourceManualObservations.noPreparation.hooks[1])){$h.declaringType='Kingmaker.UnitLogic.UnitCombatState';$h.method='NewRound'};Invoke-ManualDerived $f}
 Reject ('Manual-derived reader ('+$label+'): impossible round hook in both agreeing cold-inventory source copies') {New-CurrentManualDerived $script:paid} {param($f)foreach($h in @($f.source.observations.sourceColdInventory.noPreparation.hooks[1],$f.artifact.observations.sourceManualObservations.sourceColdInventory.noPreparation.hooks[1])){$h.declaringType='Kingmaker.UnitLogic.UnitCombatState';$h.method='NewRound'};Invoke-ManualDerived $f}}
# Round 21 (R20-F2, R20-F3): agreeing same-candidate source copies that downgrade a normalized graph, or rebind a product method's token.
foreach($paid in @($true,$false)){$script:paid=$paid;$label=if($paid){'paid'}else{'existing-Horse'}
 Reject ('Manual-derived reader ('+$label+'): agreeing Manual seed source copies downgraded to normalized 3 beside the current writer') {New-CurrentManualDerived $script:paid} {param($f)foreach($row in @($f.source.observations.archive,$f.artifact.observations.sourceManualObservations.archive)){$row.schemaVersion=3};Invoke-ManualDerived $f}
 Reject ('Manual-derived reader ('+$label+'): agreeing cold-inventory source copies downgraded to normalized 3 beside the current writer') {New-CurrentManualDerived $script:paid} {param($f)foreach($row in @($f.source.observations.sourceColdInventory.archive,$f.artifact.observations.sourceManualObservations.sourceColdInventory.archive)){$row.schemaVersion=3};Invoke-ManualDerived $f}
 Reject ('Manual-derived reader ('+$label+'): agreeing Manual seed source copies give RestoreActor the RestoreDebt token') {New-CurrentManualDerived $script:paid} {param($f)foreach($rows in @($f.source.observations.noPreparation.hooks,$f.artifact.observations.sourceManualObservations.noPreparation.hooks)){$rows[2].token=$rows[3].token};Invoke-ManualDerived $f}
 Reject ('Manual-derived reader ('+$label+'): agreeing Manual seed source copies bind RestoreActor to another token of the same module than this record') {New-CurrentManualDerived $script:paid} {param($f)foreach($rows in @($f.source.observations.noPreparation.hooks,$f.artifact.observations.sourceManualObservations.noPreparation.hooks)){$rows[2].token='06FFFFFE'};Invoke-ManualDerived $f}}
foreach($m in $versionMutations.GetEnumerator()){$script:value=$m.Value;Reject ('Manual-derived reader: '+$m.Key) {New-CurrentManualDerived} {param($f)$f.artifact.observations.archive.schemaVersion=$script:value;Invoke-ManualDerived $f}}

# Execute the standalone verifier's parameter binding and body. Load its imports here so
# this generated case can supply a private lab and the already qualified owner-seed ancestor.
. (Join-Path $ReaderDirectory 'Chunk7AcquiredManualFixtures.ps1')
$verifierFile=Join-Path $PSScriptRoot 'Test-Chunk7AcquiredManualOwnerFieldSource.ps1'
$verifierText=[IO.File]::ReadAllText($verifierFile)
foreach($import in @('RuntimeHarness.Common.ps1','Chunk7ManualDerivedFixtures.ps1','Chunk7AcquiredManualFixtures.ps1')){
 $statement='. (Join-Path $reader '+ "'"+$import+"')"
 if(([regex]::Matches($verifierText,[regex]::Escape($statement))).Count-ne1){throw 'The standalone verifier import boundary changed.'}
 $verifierText=$verifierText.Replace($statement,'')
}
$ownerFieldVerifier=[scriptblock]::Create($verifierText)
function Invoke-OwnerFieldVerifier([string]$SelectedPackage,[string]$PinnedDll) {
 $generated=New-CurrentOwnerSeedDerived
 $runId=$generated.request.runId
 $virtualLab=Join-Path $wrapperRoot 'owner-field-verifier'
 $root=Join-Path $virtualLab ('runtime-evidence/'+$runId)
 $profile=Join-Path $virtualLab ('runtime-staging/persistence-'+$runId)
 $saveRoot=Join-Path $profile 'Saved Games'
 $oldRoot=$generated.artifact.observations.beforeLoad.authority.root
 $oldRootJson=(ConvertTo-Json -InputObject $oldRoot -Compress).Trim('"')
 $saveRootJson=(ConvertTo-Json -InputObject $saveRoot -Compress).Trim('"')
 $generated=(ConvertTo-KmcChunk7Canonical $generated).Replace($oldRootJson,$saveRootJson)|ConvertFrom-Json
 $q=$generated.request;$out=$generated.artifact.observations.nativeWrite
 $q.evidenceRoot=$root
 $q|Add-Member -NotePropertyName transactionToken -NotePropertyValue ('a'*64) -Force
 $out.path=Join-Path $saveRoot $out.fileName
 $leaf='chunk7-manual-derived-evidence.json'
 $artifactHash='b'*64;$manifestHash='c'*64;$gameHash='d'*64
 $selection=[pscustomobject]@{case='preserve-acquired-field';sourceRunId=$q.runId;sourceArtifactSha256=$artifactHash;sourceArchiveSha256=$out.sha256;
  actorId=$generated.artifact.observations.field.actorId;petId=$generated.artifact.observations.field.petId;
  baseGameOnly=$true;expectedNativeLoadCount=1;expectedNativeWriteCount=1}
 $manifest=[pscustomobject]@{artifacts=@([pscustomobject]@{relativePath=$leaf;kind='chunk7-manual-derived-evidence';length=100L;sha256=$artifactHash})}
 $gameValues=[ordered]@{status='PASS';errors=@();evidenceManifestSha256=$manifestHash;assertionFailCount=0;subscenarioFailCount=0;
  baselineLoadRequestCount=0;unauthorizedLoadRequestCount=0;unauthorizedSaveRequestCount=0;loadRequestCount=1;workingLoadRequestCount=1;
  saveRequestCount=1;workingSaveRequestCount=1;fixtureIdentityVerified=$true}
 foreach($key in @('runId','scenario','branch','commit','productVersion','dllSha256','dllMvid','transactionToken')){$gameValues[$key]=$q.$key}
 $game=[pscustomobject]$gameValues;$result=Copy-Json $game
 $result|Add-Member -NotePropertyName gameResultSha256 -NotePropertyValue $gameHash
 $result|Add-Member -NotePropertyName restoredSaveInventoryDigest -NotePropertyValue ('e'*64)
 foreach($key in @('modsRestored','workingRestored','baselineImmutable','saveProtectionPassed','saveWriteAllowlistPassed')){
  $result|Add-Member -NotePropertyName $key -NotePropertyValue $true
 }
 $isolation=[pscustomobject]@{runId=$q.runId;stagingMode='base-game-only-kmc';stageVerified=$true;dependenciesUnchanged=$true;processExited=$true;
  modsRestored=$true;saveProtectionPassed=$true;gameReportedPass=$true;nativeInventoryObserved=$true;nativeCompatibilityQualified=$true}
 $owner=[pscustomobject]@{runId=$q.runId;scenario=$q.scenario;transactionToken=$q.transactionToken;
  sourceSha256=$q.manualDerived.sourceArchiveSha256;saveRoot=$saveRoot;persistenceCase=$null}
 $documents=@{};$hashes=@{};$metadata=@{}
 $selectionPath=Join-Path $virtualLab 'owner-field-selection.json'
 $ancestorPath=Join-Path $virtualLab ('runtime-evidence/'+$q.manualDerived.sourceRunId+'/chunk7-assisted-cold-inventory-evidence.json')
 $environment=Read-KmcJson (Join-Path $lab 'environment-intake.json')
 foreach($pair in @(@($selectionPath,$selection),@($ancestorPath,$generated.source),@((Join-Path $profile 'owner.json'),$owner),
   @((Join-Path $root 'runtime-request.json'),$q),@((Join-Path $root 'runtime-result.json'),$result),
   @((Join-Path $root 'runtime-game-result.json'),$game),@((Join-Path $root 'runtime-artifacts.json'),$manifest),
   @((Join-Path $root 'base-game-isolation-result.json'),$isolation),@((Join-Path $root $leaf),$generated.artifact),
   @((Join-Path $virtualLab 'environment-intake.json'),$environment))){
  $key=[IO.Path]::GetFullPath($pair[0]);$documents[$key]=$pair[1];$hashes[$key]='f'*64;$metadata[$key]=@(100L,638960000000000000L)
 }
 $hashes[[IO.Path]::GetFullPath($ancestorPath)]=$q.manualDerived.sourceArtifactSha256
 $hashes[(Join-Path $root $leaf)]=$artifactHash
 $hashes[(Join-Path $root 'runtime-artifacts.json')]=$manifestHash
 $hashes[(Join-Path $root 'runtime-game-result.json')]=$gameHash
 $input=Join-Path $saveRoot $q.persistenceLoad.fileName
 $hashes[$input]=$q.persistenceLoad.sha256;$metadata[$input]=@([long]$q.persistenceLoad.length,[long]$q.persistenceLoad.lastWriteTimeUtcTicks)
 $hashes[$out.path]=$out.sha256;$metadata[$out.path]=@([long]$out.length,[long]$out.lastWriteTimeUtcTicks)

 function Get-KmcLabRoot {$virtualLab}
 function Assert-KmcDirectoryTreeCloneable($Path,$Description){}
 function Assert-KmcNotReparsePoint($Path,$Description){}
 function Assert-KmcNotHardLink($Path,$Description){}
 function Assert-KmcManifestJsonMembersUnique($Path,$Description){}
 function Read-KmcJson($Path){$key=[IO.Path]::GetFullPath($Path);if(-not$documents.ContainsKey($key)){throw ('unadmitted document '+$key)};Copy-Json $documents[$key]}
 function Get-KmcSha256($Path){$key=[IO.Path]::GetFullPath($Path);if(-not$hashes.ContainsKey($key)){throw ('unadmitted hash '+$key)};$hashes[$key]}
 function Get-Item([string]$LiteralPath,[switch]$Force){$key=[IO.Path]::GetFullPath($LiteralPath);if(-not$metadata.ContainsKey($key)){throw ('unadmitted metadata '+$key)}
  $size,$ticks=$metadata[$key];[pscustomobject]@{Length=$size;LastWriteTimeUtc=[DateTime]::new($ticks,[DateTimeKind]::Utc)}}
 function Assert-KmcReadOnlyArtifactManifest($Request,$Hash,[switch]$GameResult){if($Hash-cne$manifestHash-or-not$GameResult){throw 'manifest bound incorrectly'}}
 function Get-KmcChunk7ManualDerivedOwnerSeedSource($Selection,$Fixture,$Candidate){
  [pscustomobject]@{descriptor=$q.persistenceLoad;bootstrapRunId=$null;coldInventoryRunId=$q.manualDerived.sourceRunId;manualRunId=$null}
 }
 if($SelectedPackage){& $ownerFieldVerifier -SourceRunId $q.runId -SelectionPath $selectionPath -PackagePath $SelectedPackage -RepositoryRoot $repo}
 else{& $ownerFieldVerifier -SourceRunId $q.runId -SelectionPath $selectionPath -ProductDllPath $PinnedDll -RepositoryRoot $repo}
}
Check 'standalone owner-field qualifier: matching package reaches the real Manual 304 reader and both built-in refusal controls' {
 Invoke-OwnerFieldVerifier (Join-Path $artifactDirectory 'candidate.zip') ''
}
Check 'standalone owner-field qualifier: the pinned product DLL follows the same verified source path' {
 Invoke-OwnerFieldVerifier '' $productDll
}
Check 'standalone owner-field qualifier: a mismatched supplied product is refused before lineage qualification' {
 try{Invoke-OwnerFieldVerifier (Join-Path $artifactDirectory 'other.zip') ''}catch{
  if($_.Exception.Message-cmatch'SHA-256 differs'){return}
  throw
 }
 throw 'The verifier accepted a different product.'
}

# --- (4) Pre-owned owner seed (R18-F5): the owner-made seed's normalized graph against the same process's writer capability. ---
function Invoke-World($v){Assert-KmcChunk7WorldEvidence $v.request $v.artifact 'PASS'}
# Current build: the owner's schema-3 seed decoded by this build (normalized 4), capability 4 and its own Manual output from the current writer.
function New-CurrentPreOwned{$v=New-KmcMounted6ManualFixture;$o=$v.artifact.observations;$in=Read-HistoricalInput $v.request.persistenceLoad.gameId $v.request.persistenceLoad.area
 $o.ownerSeedSetup.ownerMadeEmptyArchive=New-ProducerArchiveRow $in.data;$o.nativeWrite.archive=ConvertTo-CurrentWriterArchive $o.nativeWrite.archive;$o.nativeWrite.sourceSchema=4;$o.capability.nativeWriterSchema=4;$v}
Check 'pre-owned owner-seed reader: schema-3 seed decoded by the current writer, graph 4 with capability 4 and Manual output 4 accepted' {$v=New-CurrentPreOwned;if($v.artifact.observations.ownerSeedSetup.ownerMadeEmptyArchive.schemaVersion-ne4){throw 'not normalized'};Invoke-World $v}
Check 'pre-owned owner-seed reader: earlier-build 3/3 control accepted' {$v=New-KmcMounted6ManualFixture;$o=$v.artifact.observations;if($o.ownerSeedSetup.ownerMadeEmptyArchive.schemaVersion-ne3-or$o.capability.nativeWriterSchema-ne3){throw 'not 3/3'};Invoke-World $v}
Reject 'pre-owned owner-seed reader: same-process crossing, normalized graph 3 beside writer capability 4' {New-CurrentPreOwned} {param($v)$v.artifact.observations.ownerSeedSetup.ownerMadeEmptyArchive.schemaVersion=3;Invoke-World $v}
Reject 'pre-owned owner-seed reader: same-process crossing, normalized graph 4 beside writer capability 3' {New-KmcMounted6ManualFixture} {param($v)$v.artifact.observations.ownerSeedSetup.ownerMadeEmptyArchive.schemaVersion=4;Invoke-World $v}

# --- (5) Assisted cold: the capture emitted by the actual assisted scenario source (compiled from src/ with controlled native facades). ---
$assistedRoot=Join-Path $lab ('analysis-cache/producer-observations-assisted-'+[Guid]::NewGuid().ToString('N'))
$scenarioScript=Join-Path $PSScriptRoot 'Test-Chunk7AssistedColdScenario.ps1'
$ErrorActionPreference='Continue';try{$global:LASTEXITCODE=0;$scenarioText=@(& (Join-Path $env:WINDIR 'System32/WindowsPowerShell/v1.0/powershell.exe') -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $scenarioScript -RepositoryRoot $repo -OutputDirectory (Join-Path $assistedRoot 'scenario') 2>&1);$scenarioExit=$global:LASTEXITCODE}finally{$ErrorActionPreference='Stop'}
$scenarioReceipt=Join-Path $assistedRoot 'scenario/receipt.json'
Check 'assisted scenario: the actual producer source compiled and emitted its cold capture' {if($scenarioExit-ne0-or-not(Test-Path -LiteralPath $scenarioReceipt)-or(Read-KmcJson $scenarioReceipt).status-cne'PASS'){throw ('Assisted scenario failed (exit '+$scenarioExit+'): '+(@($scenarioText|Select-Object -Last 3)-join' | '))}}
if($scenarioExit-eq0){
 $emitted=Join-Path $assistedRoot 'scenario/emitted';$raw=@{};foreach($leaf in @('cold-actual-capture.json','cold-actual-request.json','cold-generated-source.json')){$raw[$leaf]=Read-KmcJson (Join-Path $emitted $leaf)}
 # The emitted generated request/capture/source carry a placeholder DLL MVID; the built module MVID replaces it before composition.
 foreach($leaf in @($raw.Keys)){if($raw[$leaf].dllMvid-cne'11111111-1111-1111-1111-111111111111'){throw 'The emitted DLL MVID placeholder changed.'};$raw[$leaf].dllMvid=$productMvid}
 $template=Copy-Json $bootstrapTemplate;$output=Join-Path $assistedRoot 'reader-cases';[void][IO.Directory]::CreateDirectory($output);$script:caseNumber=0
 # As in the strict assisted reader suite, only the filesystem lab root is private to each generated case (defined last: later cases only).
 function Get-KmcLabRoot {$script:caseLab}
 function New-CurrentAssisted{$f=New-Fixture;$f.artifact.observations.noPreparation.hooks=@(New-ProducerHooks);$f}
 Check 'assisted cold reader: the emitted current capture (producer archive row at graph 4) with producer-reflected hooks accepted' {$f=New-CurrentAssisted;if($raw['cold-actual-capture.json'].observations.archive.schemaVersion-ne4-or$f.artifact.observations.archive.schemaVersion-ne4){throw 'The emitted capture is not at graph 4.'};[void](Assert-NoFixtureIdentity ([pscustomobject]@{request=$f.request;artifact=$f.artifact;source=$f.source}) $fixtureMvid);if(@($f.request.dllMvid,$f.artifact.dllMvid,$f.source.dllMvid)-cne$productMvid){throw 'A placeholder DLL MVID survives.'};Verify $f}
 Check 'assisted cold reader: earlier-build normalized graph 3 control accepted (this record carries no writer field)' {$f=New-CurrentAssisted;$f.artifact.observations.archive.schemaVersion=3;Verify $f}
 foreach($m in $hookMutations.GetEnumerator()){$script:mutation=$m.Value;Reject ('assisted cold reader: '+$m.Key) {New-CurrentAssisted} {param($f)& $script:mutation $f.artifact.observations.noPreparation.hooks;Verify $f}}
 foreach($m in $versionMutations.GetEnumerator()){$script:value=$m.Value;Reject ('assisted cold reader: '+$m.Key) {New-CurrentAssisted} {param($f)$f.artifact.observations.archive.schemaVersion=$script:value;Verify $f}}
}

foreach($temporary in @($artifactDirectory,$seedDirectory)){if(Test-Path -LiteralPath $temporary){Remove-Item -LiteralPath $temporary -Recurse -Force}}
$clock.Stop();$passed=@($results|Where-Object pass -EQ $true).Count;$failed=@($results|Where-Object pass -EQ $false).Count;$refusals=@($results|Where-Object{$_.pass-and$_.expectedRefusal}).Count
Write-Output ('PRODUCER OBSERVATIONS RESULT '+$passed+' PASS / '+$failed+' FAIL ('+$refusals+' expected refusals; '+[Math]::Round($clock.Elapsed.TotalSeconds,1)+' s; offline generated observations, nativeInvoked=false, no native save/load claim)')
if($failed){exit 1}
