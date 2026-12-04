Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'Chunk7ManticoreFixtureEvidence.ps1')
function Test-KmcChunk7OwnedPairsScenario([string]$Scenario){$Scenario-ceq'chunk7-owned-two-pair-campaign'}
function Get-KmcChunk7SelectedScenario($Request){
 if(-not(Test-KmcChunk7OwnedPairsScenario $Request.scenario)){return [string]$Request.scenario}
 Assert-KmcChunk7OwnedPairsSelection $Request
 switch -CaseSensitive ($Request.ownedPairs.case){
  'exploration'{'chunk7-two-pair-exploration'}
  'six-horse-cold-fixture-lifecycle-stress'{'chunk7-two-pair-exploration'}
  'six-horse-mounted-persistence-save'{'chunk7-persistence-save'}
  'six-horse-mounted-persistence-load'{'chunk7-persistence-load'}
  'owner-seed-exploration'{'chunk7-two-pair-exploration'}
  'owner-seed-persistence-save'{'chunk7-two-pair-exploration'}
  'owner-surface-speed'{'chunk7-two-pair-exploration'}
  'owner-seed-persistence-load'{'chunk7-persistence-load'}
  'owner-seed-realtime-core'{'chunk7-two-pair-realtime-core'}
  'owner-seed-combat-rider-first'{'chunk7-two-pair-combat-rider-first'}
  'owner-seed-combat-mount-first'{'chunk7-two-pair-combat-mount-first'}
  'owner-seed-combat-disable'{'chunk7-two-pair-combat-rider-first'}
  'owner-seed-native-life-cleanup'{'chunk7-two-pair-native-life-cleanup'}
  'owner-seed-native-death-cleanup'{'chunk7-two-pair-native-life-cleanup'}
  'owner-seed-attack-modes'{'chunk7-two-pair-combat-rider-first'}
  'owner-seed-combat-reaction'{'chunk7-two-pair-combat-rider-first'}
  'owner-seed-staged'{'chunk7-two-pair-combat-rider-first'}
  'owner-seed-realtime-charge'{'chunk7-two-pair-realtime-charge'}
  'owner-seed-prepared-casting'{'chunk7-two-pair-realtime-casting'}
  'owner-seed-checkpoint-save'{'chunk7-persistence-save'}
  'owner-seed-checkpoint-load'{'chunk7-persistence-load'}
  'small-fixture-persistence-save'{'chunk7-persistence-save'}
  'small-fixture-persistence-load'{'chunk7-persistence-load'}
  'small-fixture-third-horse-setup'{'chunk7-two-pair-exploration'}
  'small-fixture-third-horse-persistence-save'{'chunk7-two-pair-exploration'}
  'third-horse-fixture-fourth-horse-setup'{'chunk7-two-pair-exploration'}
  'third-horse-fixture-fourth-horse-persistence-save'{'chunk7-two-pair-exploration'}
  'medium-fixture-persistence-save'{'chunk7-persistence-save'}
  'medium-fixture-persistence-load'{'chunk7-persistence-load'}
  'owner-seed-load-refusal'{'chunk7-persistence-load'}
  'combat-rider-first'{'chunk7-two-pair-combat-rider-first'}
  'combat-mount-first'{'chunk7-two-pair-combat-mount-first'}
  'realtime-core'{'chunk7-two-pair-realtime-core'}
  'realtime-casting'{'chunk7-two-pair-realtime-casting'}
  'realtime-charge'{'chunk7-two-pair-realtime-charge'}
  'native-life-cleanup'{'chunk7-two-pair-native-life-cleanup'}
  'persistence-save'{'chunk7-persistence-save'}
  'persistence-load'{'chunk7-persistence-load'}
 }
}
function Get-KmcChunk7OwnedWriteCount($Request){
 # Owner seed: zero writes. The installed game registers no LevelUpAutoSaveController, so setup makes no level-up Auto.
 if(Test-KmcChunk7OwnedPairsOwnerSeed $Request){return 0}
 # Owner-surface speed (Sprint 2): the owner's own save copy, one pre-owned pair, nothing built and nothing written.
 if(Test-KmcChunk7OwnedPairsOwnerSurfaceSpeed $Request){return 0}
 # Owner-seed-derived Manual producer: exactly its one measured Manual; its cold consumer: none.
 if(Test-KmcChunk7OwnedPairsSeedManual $Request){return 1}
 if((Test-KmcChunk7OwnedPairsSmallSave $Request)-or(Test-KmcChunk7OwnedPairsSmallThirdHorseSave $Request)-or(Test-KmcChunk7OwnedPairsFourthSave $Request)-or(Test-KmcChunk7OwnedPairsMediumSave $Request)-or(Test-KmcChunk7SixPairSave $Request)){return 1}
 # The worker writes a seed and its cancelled replacement to one landed archive.
 # A slot rotation writes its selected output once and then overwrites it (3 Quick writes, 2 Manual writes).
 if(Test-KmcChunk7OwnedPairsSeedCheckpointSave $Request){if($Request.persistenceCase-ceq'multi-owned-worker-cancel-manual'){return 2};if(Test-KmcChunk7SlotRotationCase $Request.persistenceCase){return Get-KmcChunk7SlotRotationWrites $Request.persistenceCase};return 1}
 if(Test-KmcChunk7OwnedPairsSeedCheckpointLoad $Request){if($Request.persistenceCase-cin@('legacy-mounted-pending-tb-manual','owned-schema1-resave-manual')){return 1};return 0}
 if(Test-KmcChunk7OwnedPairsSeedDerivedInput $Request){return 0}
 if($Request.ownedPairs.case-ceq'persistence-save'-and$Request.persistenceCase-ceq'multi-owned-worker-cancel-manual'){return 2}
 # Row 58: the one genuine native Manual written in the capital after the cold load and transfer.
 if($Request.ownedPairs.case-ceq'persistence-load'-and(Test-KmcChunk7CapitalArrivalCase $Request.persistenceCase)){return 1}
 if($Request.ownedPairs.case-ceq'persistence-save'-or($Request.ownedPairs.case-ceq'persistence-load'-and$Request.persistenceCase-cin@('legacy-mounted-pending-tb-manual','owned-schema1-resave-manual'))){return 1};return 0
}
function Get-KmcChunk7OwnedWriteArtifactLeaf($Request){
 if((Test-KmcChunk7OwnedPairsSeedManual $Request)-or(Test-KmcChunk7OwnedPairsSmallThirdHorseSave $Request)-or(Test-KmcChunk7OwnedPairsFourthSave $Request)){return 'chunk7-world-evidence.json'}
 return 'chunk7-persistence-evidence.json'
}
function Get-KmcChunk7OwnedLoadCount($Request){
 if($Request.ownedPairs.case-cin@('persistence-load','owner-seed-persistence-load')-and$Request.persistenceCase-ceq'multi-exploration-three-loads-manual'){return 3};return 1
}
function Get-KmcChunk7OwnedPairIds($Request){
 if(Test-KmcChunk7SixPairLineage $Request){return Get-KmcChunk7SixPairRoles}
 @($Request.ownedPairs.riderAId,$Request.ownedPairs.mountAId,$Request.ownedPairs.riderBId,$Request.ownedPairs.mountBId)
}
function Get-KmcChunk7InheritedPairIds($Request){
 $ids=@(Get-KmcChunk7OwnedPairIds $Request)
 if(Test-KmcChunk7OwnedPairsFourthHorse $Request){return @($ids)+@('fd213210-71cd-41b0-b35b-68e1b18e9b43','da28f0a7-6eb0-4392-b2e0-f401a889b3aa')}
 return $ids
}
function Get-KmcChunk7SelectedFixture($Request){if(Test-KmcChunk7OwnedPairsScenario $Request.scenario){return $Request.persistenceLoad};return $Request.fixture.working}
# The owner-supplied seed kind of the closed family: seed pins, two selected riders,
# the full party and the exact rider-B native XP setup; no producer or pet pins.
function Test-KmcChunk7OwnedPairsOwnerSeed($Request){
 if($Request-is[Collections.IDictionary]){$Request=[pscustomobject]$Request}
 if($null-eq$Request-or$null-eq$Request.PSObject.Properties['ownedPairs']){return $false};$s=$Request.ownedPairs
 if($s-is[Collections.IDictionary]){$s=[pscustomobject]$s}
 $null-ne$s-and$null-ne$s.PSObject.Properties['case']-and$s.case-is[string]-and$s.case-ceq'owner-seed-exploration'
}
function Get-KmcChunk7OwnedPairsCase($Request){
 if($Request-is[Collections.IDictionary]){$Request=[pscustomobject]$Request}
 if($null-eq$Request-or$null-eq$Request.PSObject.Properties['ownedPairs']){return $null};$s=$Request.ownedPairs
 if($s-is[Collections.IDictionary]){$s=[pscustomobject]$s}
 if($null-eq$s-or$null-eq$s.PSObject.Properties['case']-or$s.case-isnot[string]){return $null};[string]$s.case
}
# Owner-seed-derived persistence: the producer runs the unchanged disclosed setup and writes one
# measured Manual; the consumer cold-loads exactly that Manual in a separate process. Both are
# labelled owner-seed-derived; neither is acquired or ordinary ancestry.
function Test-KmcChunk7OwnedPairsSeedManual($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'owner-seed-persistence-save'}
# Sprint 2 (MOVE-01 on the owner's surface): a disposable copy of the owner's own registered save whose one pre-owned pair
# (rider A and the KMC Horse it already owns) is bound exactly; no second pair, no build, no assistance, zero native writes.
function Test-KmcChunk7OwnedPairsOwnerSurfaceSpeed($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'owner-surface-speed'}
function Test-KmcChunk7OwnedPairsTurnBasedDoor($Request){
 if($Request-is[Collections.IDictionary]){$Request=[pscustomobject]$Request}
 if(-not(Test-KmcChunk7OwnedPairsOwnerSeed $Request)-and-not(Test-KmcChunk7OwnedPairsOwnerSurfaceSpeed $Request)){return $false};$s=$Request.ownedPairs
 if($s-is[Collections.IDictionary]){$s=[pscustomobject]$s}
 $null-ne$s.PSObject.Properties['turnBasedDoor']-and$s.turnBasedDoor-is[bool]-and$s.turnBasedDoor
}
function Test-KmcChunk7OwnedPairsFinalize4Exploration($Request){
 if($Request-is[Collections.IDictionary]){$Request=[pscustomobject]$Request}
 if(-not(Test-KmcChunk7OwnedPairsOwnerSurfaceSpeed $Request)){return $false};$s=$Request.ownedPairs
 if($s-is[Collections.IDictionary]){$s=[pscustomobject]$s}
 $null-ne$s.PSObject.Properties['finalize4Exploration']-and$s.finalize4Exploration-is[bool]-and$s.finalize4Exploration
}
function Assert-KmcChunk7OwnerSurfaceSpeedSelection($Request,$Selection,$Checkpoint){
 $s=$Selection
 # Finishing mission 2026-10-31: the explicit true opt-in runs the single-pair turn-based door stage instead of the speed legs.
 $surfaceFields=@('case','seedId','seedSha256','riderAId','mountAId','partyIds','baseGameOnly','expectedNativeLoadCount','expectedNativeWriteCount')
 if($null-ne$s.PSObject.Properties['turnBasedDoor']){if($s.turnBasedDoor-isnot[bool]-or-not$s.turnBasedDoor){throw 'Turn-based door control on the owner surface is an explicit true opt-in.'};$surfaceFields+='turnBasedDoor'}
 # F4: the explicit true opt-in for the group chest order and the native party selection, never with the door stage.
 if($null-ne$s.PSObject.Properties['finalize4Exploration']){if($s.finalize4Exploration-isnot[bool]-or-not$s.finalize4Exploration-or$null-ne$s.PSObject.Properties['turnBasedDoor']){throw 'F4 exploration on the owner surface is an explicit true opt-in without the door stage.'};$surfaceFields+='finalize4Exploration'}
 Assert-KmcExactProperties $s $surfaceFields 'owner-surface speed selection'
 if($Request.runId-isnot[string]-or$Request.runId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'){throw 'Owner-surface run identity is malformed.'}
 if($s.seedId-isnot[string]-or$s.seedId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$s.seedId-ceq$Request.runId){throw 'Owner-surface speed requires an exact registered owner seed identity.'}
 if($s.seedSha256-isnot[string]-or$s.seedSha256-cnotmatch'^[a-f0-9]{64}$'){throw 'Owner-surface speed requires its exact seed SHA256.'}
 Assert-KmcOrdinaryGuid $s.riderAId;Assert-KmcOrdinaryGuid $s.mountAId
 if($s.riderAId-ceq$s.mountAId){throw 'The owner rider and its pre-owned Horse must be distinct actors.'}
 if($s.partyIds-isnot[Array]-or$s.partyIds.Count-lt2-or$s.partyIds.Count-gt8){throw 'Owner-surface field roster must be bounded.'}
 $party=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);foreach($id in $s.partyIds){Assert-KmcOrdinaryGuid $id;if(-not$party.Add($id)){throw 'Owner-surface roster repeats an actor.'}}
 foreach($id in @($s.riderAId,$s.mountAId)){if(-not$party.Contains($id)){throw 'The owner rider and its Horse must be members of the selected field roster.'}}
 if($null-ne$Checkpoint){throw 'Owner-surface speed cannot select a persistence checkpoint.'}
 Assert-KmcChunk7Boolean $s.baseGameOnly $true;Assert-KmcOrdinaryInteger $s.expectedNativeLoadCount 1 1
 if(($s.expectedNativeWriteCount-isnot[int]-and$s.expectedNativeWriteCount-isnot[long])-or$s.expectedNativeWriteCount-ne0){throw 'Owner-surface speed selects zero native writes.'}
}
function Test-KmcChunk7OwnedPairsSmallSave($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'small-fixture-persistence-save'}
function Test-KmcChunk7OwnedPairsSmallLoad($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'small-fixture-persistence-load'}
function Test-KmcChunk7OwnedPairsSmallThirdHorse($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'small-fixture-third-horse-setup'}
function Test-KmcChunk7OwnedPairsSmallThirdHorseSave($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'small-fixture-third-horse-persistence-save'}
function Test-KmcChunk7OwnedPairsFourthSave($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'third-horse-fixture-fourth-horse-persistence-save'}
function Test-KmcChunk7OwnedPairsFourthHorse($Request){(Get-KmcChunk7OwnedPairsCase $Request)-cin@('third-horse-fixture-fourth-horse-setup','third-horse-fixture-fourth-horse-persistence-save')}
function Test-KmcChunk7OwnedPairsSmall($Request){(Test-KmcChunk7OwnedPairsSmallSave $Request)-or(Test-KmcChunk7OwnedPairsSmallLoad $Request)-or(Test-KmcChunk7OwnedPairsSmallThirdHorse $Request)-or(Test-KmcChunk7OwnedPairsSmallThirdHorseSave $Request)}
function Test-KmcChunk7OwnedPairsMediumSave($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'medium-fixture-persistence-save'}
function Test-KmcChunk7OwnedPairsMediumLoad($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'medium-fixture-persistence-load'}
function Test-KmcChunk7OwnedPairsMedium($Request){(Test-KmcChunk7OwnedPairsMediumSave $Request)-or(Test-KmcChunk7OwnedPairsMediumLoad $Request)}
function Assert-KmcChunk7OwnedPairsFourthSelection($Request,$s,$Checkpoint){
 Assert-KmcExactProperties $s @('case','sourceRunId','sourceArtifactSha256','sourceArchiveSha256','checkpointSourceRunId','checkpointSourceArtifactSha256','seedId','seedSha256','coldReceiptSha256','riderAId','mountAId','riderBId','mountBId','partyIds','baseGameOnly','expectedNativeLoadCount','expectedNativeWriteCount') 'three-Horse fourth-setup selection'
 $save=Test-KmcChunk7OwnedPairsFourthSave $Request
 if(($save-and$Checkpoint-cne'multi-exploration-manual')-or
    (-not$save-and-not[string]::IsNullOrEmpty([string]$Checkpoint))-or
    $null-ne$s.checkpointSourceRunId-or$null-ne$s.checkpointSourceArtifactSha256){throw 'Fourth-Horse setup/Manual checkpoint differs.'}
 foreach($pair in @(@('sourceRunId','20261021-c7b-world171-b171s1-thirdhorse-manual'),
  @('sourceArtifactSha256','57ab380ae5c4c95fbed1647446b3ca264f7e140c91a3b7ea4bb41037085450b1'),
  @('sourceArchiveSha256','f70a54865c86a599c3b25f6f2574abde2f663cd07b82472eac4bcbe245ea8c84'),
  @('coldReceiptSha256','4439fbea3608dad76634174b555f9d4ea243f2b4d0480029b03b7de66f9c8766'),
  @('seedId','KMC_C7_NO_MODS_OWNER_SEED'),@('seedSha256','3405d7c813668ad646788efd746a62c1b16e1438fad1bc4bcbebc961821b924f'),
  @('riderAId','73681ef2-b281-4bc6-bc05-2de68c1616cb'),@('mountAId','30b79228-3fe5-48ac-aa88-2de9085837b7'),
  @('riderBId','c4e2c853-4b72-4904-ad84-d0b7bfba7470'),@('mountBId','0e0c7d2d-06b4-4510-9f81-d847340d1424'))){Assert-KmcBootstrapInventoryString $s.($pair[0]) $pair[1]}
 if($Request.runId-isnot[string]-or$Request.runId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$Request.runId-cin@($s.sourceRunId,$s.seedId)){throw 'Fourth-Horse run aliases an immutable source.'}
 $expected=@($s.riderAId,$s.mountAId,$s.riderBId,$s.mountBId,'fd213210-71cd-41b0-b35b-68e1b18e9b43','da28f0a7-6eb0-4392-b2e0-f401a889b3aa','5dd7bd1d-ae4c-4df7-9687-50fceb027344','8265f8cf-0969-4ec7-a266-2448de91c8c4')
 if($s.partyIds-isnot[Array]-or$s.partyIds.Count-ne8-or
  (ConvertTo-KmcChunk7Canonical @($s.partyIds|Sort-Object -CaseSensitive))-cne(ConvertTo-KmcChunk7Canonical @($expected|Sort-Object -CaseSensitive))){throw 'Fourth-Horse setup requires the exact eight-actor three-Horse field.'}
 Assert-KmcChunk7Boolean $s.baseGameOnly $true;Assert-KmcOrdinaryInteger $s.expectedNativeLoadCount 1 1;Assert-KmcOrdinaryInteger $s.expectedNativeWriteCount $(if($save){1}else{0}) $(if($save){1}else{0})
}
function Assert-KmcChunk7OwnedPairsSmallSelection($Request,$Selection,$Checkpoint){
 $s=$Selection;$cold=Test-KmcChunk7OwnedPairsSmallLoad $Request;$third=Test-KmcChunk7OwnedPairsSmallThirdHorse $Request
 Assert-KmcExactProperties $s @('case','sourceRunId','sourceArtifactSha256','sourceArchiveSha256','checkpointSourceRunId','checkpointSourceArtifactSha256','seedId','seedSha256','coldReceiptSha256','riderAId','mountAId','riderBId','mountBId','partyIds','baseGameOnly','expectedNativeLoadCount','expectedNativeWriteCount') 'Small owner-seed-derived persistence selection'
 if($third){if(-not[string]::IsNullOrEmpty($Checkpoint)){throw 'Third-Horse setup has no persistence checkpoint.'}}
 else{Assert-KmcBootstrapInventoryString $Checkpoint 'multi-exploration-manual'}
 foreach($pair in @(@('sourceRunId','20261020-c7b-world71-b53s1-small'),@('sourceArtifactSha256','9d26bd146970fc53192bf2f28cef8c6655a7c79beb1326c075fec0a5c406e52f'),
  @('sourceArchiveSha256','ddf2b9cf4c0c0a49c93a659d2628ae6622f02e0a400a2df287bd5713f12ed829'),@('seedId','KMC_C7_NO_MODS_OWNER_SEED'),
  @('seedSha256','3405d7c813668ad646788efd746a62c1b16e1438fad1bc4bcbebc961821b924f'),
  @('coldReceiptSha256','d188012fb1f9a19410a572b67381bfb15be5e813a215a79196ed734b49c59bfc'),
  @('riderAId','73681ef2-b281-4bc6-bc05-2de68c1616cb'),@('mountAId','30b79228-3fe5-48ac-aa88-2de9085837b7'),
  @('riderBId','c4e2c853-4b72-4904-ad84-d0b7bfba7470'),@('mountBId','0e0c7d2d-06b4-4510-9f81-d847340d1424'))){Assert-KmcBootstrapInventoryString $s.($pair[0]) $pair[1]}
 if($Request.runId-isnot[string]-or$Request.runId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$Request.runId-cin@($s.sourceRunId,$s.seedId)){throw 'Small run identity aliases its immutable source.'}
 if($s.partyIds-isnot[Array]-or$s.partyIds.Count-ne7){throw 'Small persistence requires all seven native field actors.'}
 $seen=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
 foreach($id in $s.partyIds){Assert-KmcOrdinaryGuid $id;if(-not$seen.Add($id)){throw 'Small field roster repeats an actor.'}}
 foreach($id in @($s.riderAId,$s.mountAId,$s.riderBId,$s.mountBId)){if(-not$seen.Contains($id)){throw 'Small field roster omits an owned role.'}}
 if($cold){
  if($s.checkpointSourceRunId-isnot[string]-or$s.checkpointSourceRunId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$s.checkpointSourceRunId-cin@($Request.runId,$s.sourceRunId,$s.seedId)-or
   $s.checkpointSourceArtifactSha256-isnot[string]-or$s.checkpointSourceArtifactSha256-cnotmatch'^[a-f0-9]{64}$'-or$s.checkpointSourceArtifactSha256-cin@($s.sourceArtifactSha256,$s.sourceArchiveSha256)){
   throw 'Small cold consumer requires a distinct exact mounted-checkpoint source.'
  }
 }elseif($null-ne$s.checkpointSourceRunId-or$null-ne$s.checkpointSourceArtifactSha256){throw 'Small producer cannot borrow a checkpoint source.'}
 Assert-KmcChunk7Boolean $s.baseGameOnly $true;Assert-KmcOrdinaryInteger $s.expectedNativeLoadCount 1 1
 $writes=if($cold-or$third){0}else{1};Assert-KmcOrdinaryInteger $s.expectedNativeWriteCount $writes $writes
}
function Assert-KmcChunk7OwnedPairsMediumSelection($Request,$Selection,$Checkpoint){
 $s=$Selection;$cold=Test-KmcChunk7OwnedPairsMediumLoad $Request
 Assert-KmcExactProperties $s @('case','sourceRunId','sourceArtifactSha256','sourceArchiveSha256','checkpointSourceRunId','checkpointSourceArtifactSha256','seedId','seedSha256','coldReceiptSha256','riderAId','mountAId','riderBId','mountBId','partyIds','baseGameOnly','expectedNativeLoadCount','expectedNativeWriteCount') 'Medium paid-fixture persistence selection'
 Assert-KmcBootstrapInventoryString $Checkpoint 'multi-exploration-manual'
 foreach($pair in @(@('sourceRunId','20261021-c7b-world118-b114s1-medium-paid'),@('sourceArtifactSha256','c890e8b2e5aa196407dda420d6b69deb5173ade26afe74e456a827ce1148cd4b'),
  @('sourceArchiveSha256','d25aa931174027b1f1f661db8f5a0db3054fcbe89e930ada1747f327e41a65e3'),@('seedId','KMC_C7_NO_MODS_OWNER_SEED'),
  @('seedSha256','3405d7c813668ad646788efd746a62c1b16e1438fad1bc4bcbebc961821b924f'),
  @('coldReceiptSha256','9183cd19a9df95678eda235a632701a429b57d95bfd8fdb7eb6a5eeef95b6b17'),
  @('riderAId','73681ef2-b281-4bc6-bc05-2de68c1616cb'),@('mountAId','a3e58763-2386-4ee7-a96d-8ccc21123b22'),
  @('riderBId','93f5f59d-403a-4ab2-a5e2-f91ff4d57f5f'),@('mountBId','af4e8966-4d8d-4573-a16c-c2b402a71693'))){Assert-KmcBootstrapInventoryString $s.($pair[0]) $pair[1]}
 if($Request.runId-isnot[string]-or$Request.runId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$Request.runId-cin@($s.sourceRunId,$s.seedId)){throw 'Medium run identity aliases its immutable source.'}
 if($s.partyIds-isnot[Array]-or$s.partyIds.Count-ne7){throw 'Medium persistence requires all seven native field actors.'}
 $seen=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
 foreach($id in $s.partyIds){Assert-KmcOrdinaryGuid $id;if(-not$seen.Add($id)){throw 'Medium field roster repeats an actor.'}}
 foreach($id in @($s.riderAId,$s.mountAId,$s.riderBId,$s.mountBId)){if(-not$seen.Contains($id)){throw 'Medium field roster omits an owned role.'}}
 if($cold){
  if($s.checkpointSourceRunId-isnot[string]-or$s.checkpointSourceRunId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$s.checkpointSourceRunId-cin@($Request.runId,$s.sourceRunId,$s.seedId)-or
   $s.checkpointSourceArtifactSha256-isnot[string]-or$s.checkpointSourceArtifactSha256-cnotmatch'^[a-f0-9]{64}$'-or$s.checkpointSourceArtifactSha256-cin@($s.sourceArtifactSha256,$s.sourceArchiveSha256)){
   throw 'Medium cold consumer requires a distinct exact mounted-checkpoint source.'
  }
 }elseif($null-ne$s.checkpointSourceRunId-or$null-ne$s.checkpointSourceArtifactSha256){throw 'Medium producer cannot borrow a checkpoint source.'}
 Assert-KmcChunk7Boolean $s.baseGameOnly $true;Assert-KmcOrdinaryInteger $s.expectedNativeLoadCount 1 1
 $writes=if($cold){0}else{1};Assert-KmcOrdinaryInteger $s.expectedNativeWriteCount $writes $writes
}
function Test-KmcChunk7OwnedPairsSeedDerivedLoad($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'owner-seed-persistence-load'}
# Owner-seed-derived combat (scenarios 3-5): a disposable copy of the derived Manual, restored mounted.
function Test-KmcChunk7OwnedPairsSeedDerivedCombat($Request){(Get-KmcChunk7OwnedPairsCase $Request)-cin@('owner-seed-realtime-core','owner-seed-combat-rider-first','owner-seed-combat-mount-first','owner-seed-combat-disable','owner-seed-native-life-cleanup','owner-seed-native-death-cleanup','owner-seed-attack-modes','owner-seed-combat-reaction','owner-seed-staged','owner-seed-realtime-charge','owner-seed-prepared-casting')}
function Test-KmcChunk7OwnedPairsAttackModes($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'owner-seed-attack-modes'}
function Test-KmcChunk7OwnedPairsCombatReaction($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'owner-seed-combat-reaction'}
function Test-KmcChunk7OwnedPairsStaged($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'owner-seed-staged'}
function Test-KmcChunk7OwnedPairsRegisteredDisable($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'owner-seed-combat-disable'}
# Owner-seed checkpoint pair: the producer cold-loads a disposable copy of the same derived Manual,
# restored mounted, and writes one genuine native checkpoint; its consumer cold-loads that checkpoint.
function Test-KmcChunk7OwnedPairsSeedCheckpointSave($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'owner-seed-checkpoint-save'}
function Test-KmcChunk7OwnedPairsSeedCheckpointLoad($Request){(Get-KmcChunk7OwnedPairsCase $Request)-ceq'owner-seed-checkpoint-load'}
# The checkpoints the owner-seed checkpoint pair admits; extend this one list as each family is connected.
function Get-KmcChunk7OwnerSeedCheckpoints {@('multi-exploration-quick','multi-exploration-auto','multi-rt-debt-manual','multi-tb-debt-manual','zero-mounted-tb-retained-manual','legacy-mounted-pending-tb-manual','multi-area-autosave','multi-exploration-rotation-quick','multi-exploration-overwrite-manual')}
function Get-KmcChunk7OwnerSeedSourceOnlyCheckpoints {@('multi-nonselected-mount-unsettled-manual','multi-owned-worker-cancel-manual','owned-schema1-manual','owner-seed-manticore-fixture-manual','owner-seed-tomb-door-fixture-manual','owner-seed-thorn-river-door-fixture-manual')}
function Get-KmcChunk7OwnerSeedLoadOnlyCheckpoints {@('owned-schema1-resave-manual','owned-schema1-current-manual','owned-schema2-pending-current-manual','pending-schema3-control-manual')}
function Test-KmcChunk7OwnerSeedCurrentCheckpoint([string]$Checkpoint){$Checkpoint-cin@('owned-schema1-current-manual','owned-schema2-pending-current-manual')}
function Get-KmcChunk7OwnerSeedCurrentParentCase([string]$Checkpoint){
 switch -CaseSensitive ($Checkpoint){'owned-schema1-current-manual'{'owned-schema1-resave-manual'}'owned-schema2-pending-current-manual'{'legacy-mounted-pending-tb-manual'}default{throw 'Current-format load requires its exact historical resave parent.'}}
}
# The connected combat checkpoints write a genuine native Manual under their own distinct name, never
# KMC_C7_WORLD (acquired ancestry) or KMC_C7_SEED_WORLD (the derived input).
function Test-KmcChunk7OwnerSeedCombatCheckpoint([string]$Checkpoint){$Checkpoint-cin@('multi-rt-debt-manual','multi-tb-debt-manual','zero-mounted-tb-retained-manual','legacy-mounted-pending-tb-manual','pending-schema3-control-manual')}
function Get-KmcChunk7OwnerSeedCheckpointManualName {'KMC_C7_SEED_CHECKPOINT'}
# Every kind whose native input is the owner-seed-derived Manual itself.
function Test-KmcChunk7OwnedPairsSeedDerivedInput($Request){(Test-KmcChunk7OwnedPairsSeedDerivedLoad $Request)-or(Test-KmcChunk7OwnedPairsSeedDerivedCombat $Request)-or(Test-KmcChunk7OwnedPairsSeedCheckpointSave $Request)-or(Test-KmcChunk7LoadRefusal $Request)}
# Every kind whose inherited custody keeps the owner-seed-derived labels (its staged receipt is the Manual producer's).
function Test-KmcChunk7OwnedPairsSeedDerivedLineage($Request){(Test-KmcChunk7OwnedPairsSeedDerivedInput $Request)-or(Test-KmcChunk7OwnedPairsSeedCheckpointLoad $Request)}
function Test-KmcChunk7OwnedPairsSeedSetup($Request){(Test-KmcChunk7OwnedPairsOwnerSeed $Request)-or(Test-KmcChunk7OwnedPairsSeedManual $Request)}
function Get-KmcChunk7OwnerSeedManualName {'KMC_C7_SEED_WORLD'}
function Test-KmcChunk7ManticoreManualCold($Request){(Test-KmcChunk7OwnedPairsSeedDerivedLoad $Request)-and$Request.persistenceCase-ceq'manticore-fixture-cold-manual'}
function Test-KmcChunk7ManticoreReturnArea($Selection){
 $null-ne$Selection-and$null-ne$Selection.PSObject.Properties['areaRoute']-and
 $Selection.areaRoute-is[string]-and$Selection.areaRoute-ceq'manticore-to-spider-v1'
}
# Sprint 1 (SAVE-02): the owner-seed area producer may admit one accepted pre-existing destination Auto
# slot (its run, evidence SHA256 and archive SHA256 pinned) so the genuine AfterEntry autosave overwrites it.
function Test-KmcChunk7OwnedAreaOverwriteSelection($Selection){
 $null-ne$Selection-and(($null-ne$Selection.PSObject.Properties['existingAutoRunId'])-or($null-ne$Selection.PSObject.Properties['existingAutoArtifactSha256'])-or($null-ne$Selection.PSObject.Properties['existingAutoSha256']))
}
function Test-KmcChunk7OwnedAreaOverwrite($Request){
 (Test-KmcChunk7OwnedPairsSeedCheckpointSave $Request)-and$null-ne$Request.PSObject.Properties['persistenceCase']-and$Request.persistenceCase-ceq'multi-area-autosave'-and(Test-KmcChunk7OwnedAreaOverwriteSelection $Request.ownedPairs)
}
function Assert-KmcChunk7OwnerSeedDerivedLoadSelection($Request,$Selection,$Checkpoint){
 $s=$Selection
 $manticore=$Checkpoint-ceq'manticore-fixture-cold-manual'
 $fields=@('case','sourceRunId','sourceArtifactSha256','sourceArchiveSha256','seedId','seedSha256','riderAId','mountAId','riderBId','mountBId','partyIds','baseGameOnly','expectedNativeLoadCount','expectedNativeWriteCount');if($manticore){$fields+='sourceArea'}
 Assert-KmcExactProperties $s $fields 'owner-seed-derived cold selection'
 if($Request.runId-isnot[string]-or$Request.runId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'){throw 'Owner-seed-derived consumer run identity is malformed.'}
 if($s.sourceRunId-isnot[string]-or$s.sourceRunId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$s.sourceRunId-cin@($Request.runId,$s.seedId)){throw 'Owner-seed-derived cold load requires its exact distinct producer run.'}
 foreach($key in @('sourceArtifactSha256','sourceArchiveSha256','seedSha256')){if($s.$key-isnot[string]-or$s.$key-cnotmatch'^[a-f0-9]{64}$'){throw 'Owner-seed-derived cold load requires exact SHA256 pins.'}}
 if($s.seedId-isnot[string]-or$s.seedId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$s.seedId-ceq$Request.runId){throw 'Owner-seed-derived cold load requires the exact owner seed identity.'}
 if($s.seedSha256-cin@($s.sourceArchiveSha256,$s.sourceArtifactSha256)){throw 'The derived Manual or its evidence cannot alias the immutable owner seed.'}
 $ids=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);foreach($key in @('riderAId','mountAId','riderBId','mountBId')){Assert-KmcOrdinaryGuid $s.$key;if(-not$ids.Add($s.$key)){throw 'Inherited role IDs collide.'}}
 if($s.partyIds-isnot[Array]-or$s.partyIds.Count-lt4-or$s.partyIds.Count-gt12){throw 'Complete inherited field roster must be bounded.'}
 $party=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);foreach($id in $s.partyIds){Assert-KmcOrdinaryGuid $id;if(-not$party.Add($id)){throw 'Inherited roster repeats an actor.'}}
 foreach($id in $ids){if(-not$party.Contains($id)){throw 'Inherited roster omits a selected pair role.'}}
 if($Checkpoint-isnot[string]-or$Checkpoint-cnotin@('multi-exploration-manual','multi-exploration-three-loads-manual','manticore-fixture-cold-manual')){throw 'Owner-seed-derived cold load requires its exact declared Manual or bounded three-load case.'}
 if($manticore){Assert-KmcBootstrapInventoryString $s.sourceArea '314e8c3b15b896a4f847c85f9250f02b'}
 Assert-KmcChunk7Boolean $s.baseGameOnly $true;$loads=Get-KmcChunk7OwnedLoadCount $Request;Assert-KmcOrdinaryInteger $s.expectedNativeLoadCount $loads $loads;Assert-KmcOrdinaryInteger $s.expectedNativeWriteCount 0 0
}
function Assert-KmcChunk7OwnerSeedPairsSelection($Request,$Selection,$Checkpoint){
 $s=$Selection;$manual=$s.case-ceq'owner-seed-persistence-save'
 # Only the mounted6 Manual producer pins rider A's pre-owned native KMC Horse (mountAId); every other owner seed is petless.
 $preOwned=$manual-and(Test-KmcChunk7Mounted6Selection $s)
 $fields=@('case','seedId','seedSha256','riderAId','riderBId','partyIds','xpAssistance','baseGameOnly','expectedNativeLoadCount','expectedNativeWriteCount');if($preOwned){$fields+='mountAId'}
 # Sprint 2: the turn-based door stage is an explicit true opt-in on owner-seed exploration only (never the Manual producer).
 if($null-ne$s.PSObject.Properties['turnBasedDoor']){
  if($manual-or$s.turnBasedDoor-isnot[bool]-or-not$s.turnBasedDoor){throw 'Turn-based door control is an explicit true opt-in for owner-seed exploration only.'}
  $fields+='turnBasedDoor'
 }
 Assert-KmcExactProperties $s $fields 'owner-seed two-pair selection'
 if($preOwned){$m6=Get-KmcChunk7Mounted6Seed;if($s.riderAId-cne$m6.riderAId-or$s.mountAId-cne$m6.horseId-or@($s.partyIds)-cnotcontains$m6.horseId){throw 'The mounted6 Manual producer pins exactly rider A and its pre-owned native KMC Horse, a member of the selected field roster.'}}
 if($Request.runId-isnot[string]-or$Request.runId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'){throw 'Owner-seed consumer run identity is malformed.'}
 if($s.seedId-isnot[string]-or$s.seedId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$s.seedId-ceq$Request.runId){throw 'Owner-seed two-pair exploration requires an exact registered seed identity.'}
 if($s.seedSha256-isnot[string]-or$s.seedSha256-cnotmatch'^[a-f0-9]{64}$'){throw 'Owner-seed two-pair exploration requires its exact seed SHA256.'}
 Assert-KmcOrdinaryGuid $s.riderAId;Assert-KmcOrdinaryGuid $s.riderBId
 if($s.riderAId-ceq$s.riderBId){throw 'Owner-seed rider A and rider B must be distinct actors.'}
 if($s.partyIds-isnot[Array]-or$s.partyIds.Count-lt2-or$s.partyIds.Count-gt6){throw 'Owner-seed full party must be bounded.'}
 $party=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);foreach($id in $s.partyIds){Assert-KmcOrdinaryGuid $id;if(-not$party.Add($id)){throw 'Owner-seed party repeats an actor.'}}
 foreach($id in @($s.riderAId,$s.riderBId)){if(-not$party.Contains($id)){throw 'Owner-seed riders must be members of the selected party.'}}
 if($null-ne$s.xpAssistance){
  Assert-KmcExactProperties $s.xpAssistance @('unitId','targetCharacterLevel') 'owner-seed XP assistance'
  if($s.xpAssistance.unitId-isnot[string]-or$s.xpAssistance.unitId-cne$s.riderBId){throw 'Owner-seed XP assistance may target only rider B.'}
  Assert-KmcOrdinaryInteger $s.xpAssistance.targetCharacterLevel 2 8
 }
 if($manual){
  # The producer's only write is one measured native Manual after SETUP-COMPLETE.
  if($Checkpoint-isnot[string]-or$Checkpoint-cne'multi-exploration-manual'){throw 'Owner-seed-derived Manual production selects exactly the multi-exploration-manual checkpoint.'}
  Assert-KmcChunk7Boolean $s.baseGameOnly $true;Assert-KmcOrdinaryInteger $s.expectedNativeLoadCount 1 1;Assert-KmcOrdinaryInteger $s.expectedNativeWriteCount 1 1;return
 }
 if($null-ne$Checkpoint){throw 'Owner-seed exploration cannot select a persistence checkpoint.'}
 Assert-KmcChunk7Boolean $s.baseGameOnly $true;Assert-KmcOrdinaryInteger $s.expectedNativeLoadCount 1 1
 if(($s.expectedNativeWriteCount-isnot[int]-and$s.expectedNativeWriteCount-isnot[long])-or$s.expectedNativeWriteCount-ne0){throw 'Owner-seed exploration selects zero native writes: the native game has no level-up autosave (LevelUpAutoSaveController is never registered).'}
}
# 7E X2 F02: the owner's KMC_C7_CHARGE_SEED (its main Ranger's saved active hand set holds a melee weapon) reaches
# only the owner-seed real-time Charge lineage: the Manual producer, its multi-exploration-manual cold consumer and
# the charge case, which requires exactly that seed. Every other owner-seed kind stays on its original seed.
function Get-KmcChunk7ChargeSeed {[pscustomobject][ordered]@{seedId='KMC_C7_CHARGE_SEED';sha256='1ec2f3219102d1967e1e1e7f860543550062ef07f6c270be050d26d7059aba41';handSet=1;primaryWeapon='571c56d11dafbb04094cbaae659974b5'}}
function Assert-KmcChunk7ChargeSeedBinding($Selection,$Checkpoint){
 $c=Get-KmcChunk7ChargeSeed;$p=$Selection.PSObject.Properties
 $id=if($null-ne$p['seedId']){$Selection.seedId}else{$null};$sha=if($null-ne$p['seedSha256']){$Selection.seedSha256}else{$null};$case=if($null-ne$p['case']){$Selection.case}else{$null}
 $exact=($id-is[string]-and$id-ceq$c.seedId)-and($sha-is[string]-and$sha-ceq$c.sha256)
 if($case-ceq'owner-seed-realtime-charge'){if(-not$exact){throw 'Owner-seed real-time Charge requires exactly the registered KMC_C7_CHARGE_SEED lineage.'};return}
 if(($id-is[string]-and$id-ceq$c.seedId)-or($sha-is[string]-and$sha-ceq$c.sha256)){
  if(-not$exact-or-not($case-ceq'owner-seed-persistence-save'-or($case-ceq'owner-seed-persistence-load'-and$Checkpoint-ceq'multi-exploration-manual'))){throw 'KMC_C7_CHARGE_SEED is admitted only along the owner-seed real-time Charge lineage.'}}
}
# Owner decision (d), October 24: KMC_C7_LEVEL6_SEED is registered only for its read-only cold inventory. Its main
# Ranger owns a native animal companion (owner: Smilodon) and is Ranger 6, so no owned two-pair case can use it.
function Get-KmcChunk7Level6Seed {[pscustomobject][ordered]@{seedId='KMC_C7_LEVEL6_SEED';sha256='b1447ae77246d418256ec4aae9be1ee97828880a30376ae1985ca880a80e37d5';petId='7347ab0c-d284-44a1-8c5a-d3c322488404'}}
function Assert-KmcChunk7NoLevel6SeedBinding($Selection){
 $c=Get-KmcChunk7Level6Seed;$p=$Selection.PSObject.Properties
 $id=if($null-ne$p['seedId']){$Selection.seedId}else{$null};$sha=if($null-ne$p['seedSha256']){$Selection.seedSha256}else{$null}
 if(($id-is[string]-and$id-ceq$c.seedId)-or($sha-is[string]-and$sha-ceq$c.sha256)){throw 'KMC_C7_LEVEL6_SEED is refused for every owned two-pair case before input: its main Ranger already owns a native animal companion (owner: Smilodon) and is Ranger 6, so the owner-seed Horse setup (a petless rider reaching exactly Ranger 4) cannot run.'}
}
# Owner decision of October 24, 2026 ("I'll make a mod seed"): KMC_C7_MOUNTED6_SEED, made by the owner with the b205
# candidate installed (rider A took the KMC Horse at Ranger 4 in ordinary play; Ranger 6, BAB 6, memorized rested slots).
# A KMC-made save, never a mod-absent control. It reaches only its own lineage: the Manual producer (rider A keeps its
# pinned pre-owned Horse), that Manual's multi-exploration-manual cold consumer, prepared casting (which requires it)
# and attack modes. Every other kind refuses it; every other seed keeps its original rules.
function Get-KmcChunk7Mounted6Seed {[pscustomobject][ordered]@{seedId='KMC_C7_MOUNTED6_SEED';sha256='2ef426c408e7271c850baab17c4f61a59e2fa34445d297b4b104b88917938f7c';riderAId='73681ef2-b281-4bc6-bc05-2de68c1616cb';horseId='6eb039a1-d500-405e-987c-5a823ee41626';meleeHandSet=1;meleeWeapon='571c56d11dafbb04094cbaae659974b5';rangedHandSet=0;rangedWeapon='4de4658c0e9b0d146b9a08ed6f030f8a';minimumBab=6}}
function Test-KmcChunk7Mounted6Selection($Selection){
 $c=Get-KmcChunk7Mounted6Seed;$p=$Selection.PSObject.Properties
 ($null-ne$p['seedId']-and$Selection.seedId-is[string]-and$Selection.seedId-ceq$c.seedId)-and($null-ne$p['seedSha256']-and$Selection.seedSha256-is[string]-and$Selection.seedSha256-ceq$c.sha256)
}
function Assert-KmcChunk7Mounted6SeedBinding($Selection,$Checkpoint){
 $c=Get-KmcChunk7Mounted6Seed;$p=$Selection.PSObject.Properties
 $id=if($null-ne$p['seedId']){$Selection.seedId}else{$null};$sha=if($null-ne$p['seedSha256']){$Selection.seedSha256}else{$null};$case=if($null-ne$p['case']){$Selection.case}else{$null}
 $exact=Test-KmcChunk7Mounted6Selection $Selection
 if($case-ceq'owner-seed-prepared-casting'){if(-not$exact){throw 'Owner-seed prepared casting requires exactly the registered KMC_C7_MOUNTED6_SEED lineage.'};return}
 if(($id-is[string]-and$id-ceq$c.seedId)-or($sha-is[string]-and$sha-ceq$c.sha256)){
  if(-not$exact-or-not($case-ceq'owner-seed-persistence-save'-or$case-ceq'owner-seed-attack-modes'-or($case-ceq'owner-seed-persistence-load'-and$Checkpoint-ceq'multi-exploration-manual'))){throw 'KMC_C7_MOUNTED6_SEED is admitted only along its own lineage (exact registered identity).'}}
}
function Assert-KmcChunk7OwnedPairsSelection($Request){
 if($Request-is[Collections.IDictionary]){$Request=[pscustomobject]$Request}
 $has=$null-ne$Request.PSObject.Properties['ownedPairs']
 if(-not(Test-KmcChunk7OwnedPairsScenario $Request.scenario)){if($has){throw 'Inherited two-owner selection is forbidden under another family.'};return}
 if(-not$has){throw 'Inherited two-owner campaign requires its explicit selection.'};$s=$Request.ownedPairs
 $checkpoint=$null;if($null-ne$Request.PSObject.Properties['persistenceCase']){$checkpoint=$Request.persistenceCase}
 if($null-ne$s.PSObject.Properties['areaRoute']-and
    ($s.areaRoute-isnot[string]-or$s.areaRoute-cne'manticore-to-spider-v1'-or$checkpoint-cne'multi-area-autosave'-or
     $s.case-cnotin@('owner-seed-checkpoint-save','owner-seed-checkpoint-load'))){throw 'Only the exact owner-seed area checkpoint admits the Manticore return route.'}
 Assert-KmcChunk7NoLevel6SeedBinding $s
 Assert-KmcChunk7ChargeSeedBinding $s $checkpoint
 Assert-KmcChunk7Mounted6SeedBinding $s $checkpoint
 if(Test-KmcChunk7OwnedPairsOwnerSurfaceSpeed $Request){Assert-KmcChunk7OwnerSurfaceSpeedSelection $Request $s $checkpoint;return}
 if(Test-KmcChunk7OwnedPairsSeedSetup $Request){Assert-KmcChunk7OwnerSeedPairsSelection $Request $s $checkpoint;return}
 if(Test-KmcChunk7OwnedPairsSeedDerivedLoad $Request){Assert-KmcChunk7OwnerSeedDerivedLoadSelection $Request $s $checkpoint;return}
 if(Test-KmcChunk7OwnedPairsSeedDerivedCombat $Request){Assert-KmcChunk7OwnerSeedDerivedCombatSelection $Request $s $checkpoint;return}
 if(Test-KmcChunk7LoadRefusal $Request){Assert-KmcChunk7LoadRefusalSelection $Request $s $checkpoint;return}
 if((Test-KmcChunk7OwnedPairsSeedCheckpointSave $Request)-or(Test-KmcChunk7OwnedPairsSeedCheckpointLoad $Request)){Assert-KmcChunk7OwnerSeedCheckpointSelection $Request $s $checkpoint;return}
 if(Test-KmcChunk7OwnedPairsFourthHorse $Request){Assert-KmcChunk7OwnedPairsFourthSelection $Request $s $checkpoint;return}
 if(Test-KmcChunk7SixPairStress $Request){Assert-KmcChunk7SixPairStressSelection $Request $s $checkpoint;return}
 if(Test-KmcChunk7SixPairPersistence $Request){Assert-KmcChunk7SixPairPersistenceSelection $Request $s $checkpoint;return}
 if(Test-KmcChunk7OwnedPairsSmall $Request){Assert-KmcChunk7OwnedPairsSmallSelection $Request $s $checkpoint;return}
 if(Test-KmcChunk7OwnedPairsMedium $Request){Assert-KmcChunk7OwnedPairsMediumSelection $Request $s $checkpoint;return}
 $area=$checkpoint-is[string]-and$checkpoint-ceq'multi-area-autosave'
 # Row 59 loads in the capital; it names the exact non-capital area its acquired lineage Manual was written in.
 $capitalCold=$checkpoint-is[string]-and(Test-KmcChunk7CapitalColdCase $checkpoint)
 $fields=@('case','sourceRunId','sourceArtifactSha256','sourceArchiveSha256','checkpointSourceRunId','checkpointSourceArtifactSha256','riderAId','mountAId','riderBId','mountBId','partyIds','baseGameOnly','expectedNativeLoadCount','expectedNativeWriteCount');if($area-or$capitalCold){$fields+='sourceArea'}
 Assert-KmcExactProperties $s $fields 'inherited native pair selection'
 if($area-and($s.sourceArea-isnot[string]-or$s.sourceArea-cnotmatch'^[a-f0-9]{32}$'-or$s.sourceArea-ceq('0'*32))){throw 'Owned area checkpoint requires the exact original acquired Manual area.'}
 if($capitalCold-and($s.sourceArea-isnot[string]-or$s.sourceArea-cnotmatch'^[a-f0-9]{32}$'-or$s.sourceArea-ceq('0'*32)-or$s.sourceArea-ceq(Get-KmcChunk7CapitalArrivalArea))){throw 'The capital cold consumer requires its exact non-capital acquired lineage Manual area.'}
 if($s.case-isnot[string]-or$s.case-cnotin@('exploration','combat-rider-first','combat-mount-first','realtime-core','realtime-casting','realtime-charge','native-life-cleanup','persistence-save','persistence-load')){throw 'Inherited pair case is not closed.'}
 if($s.sourceRunId-isnot[string]-or$s.sourceRunId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$s.sourceRunId-ceq$Request.runId){throw 'Inherited pair source run must be distinct and exact.'}
 foreach($key in @('sourceArtifactSha256','sourceArchiveSha256')){if($s.$key-isnot[string]-or$s.$key-cnotmatch'^[a-f0-9]{64}$'){throw 'Inherited source requires exact SHA256 pins.'}}
 $ids=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);foreach($key in @('riderAId','mountAId','riderBId','mountBId')){Assert-KmcOrdinaryGuid $s.$key;if(-not$ids.Add($s.$key)){throw 'Inherited role IDs collide.'}}
 if($s.partyIds-isnot[Array]-or$s.partyIds.Count-lt4-or$s.partyIds.Count-gt12){throw 'Complete inherited field roster must be bounded.'}
 $party=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);foreach($id in $s.partyIds){Assert-KmcOrdinaryGuid $id;if(-not$party.Add($id)){throw 'Inherited roster repeats an actor.'}}
 foreach($id in $ids){if(-not$party.Contains($id)){throw 'Inherited roster omits a selected pair role.'}}
 if($s.case-cin@('persistence-save','persistence-load')){if($checkpoint-isnot[string]-or($checkpoint-cnotin@('multi-exploration-manual','multi-exploration-quick','multi-exploration-auto','multi-rt-debt-manual','multi-tb-debt-manual','zero-mounted-tb-retained-manual','legacy-mounted-pending-tb-manual','multi-area-autosave')-and($s.case-cne'persistence-load'-or$checkpoint-cnotin@('multi-exploration-three-loads-manual','multi-exploration-three-area-transfers-manual','owned-schema1-resave-manual','multi-exploration-capital-arrival-manual','multi-exploration-capital-arrival-cold-manual'))-and($s.case-cne'persistence-save'-or$checkpoint-cnotin@('multi-nonselected-mount-unsettled-manual','multi-owned-worker-cancel-manual','owned-schema1-manual')))){throw 'Inherited persistence retains its closed checkpoints; save boundaries are source-only.'}}
 elseif($null-ne$checkpoint){throw 'Non-persistence inherited campaign cannot select a checkpoint.'}
 if($s.case-ceq'persistence-load'){
  if($s.checkpointSourceRunId-isnot[string]-or$s.checkpointSourceRunId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$s.checkpointSourceRunId-cin@($Request.runId,$s.sourceRunId)-or$s.checkpointSourceArtifactSha256-isnot[string]-or$s.checkpointSourceArtifactSha256-cnotmatch'^[a-f0-9]{64}$'){throw 'Cold inherited checkpoint requires its exact separate successful source.'}
 }elseif($null-ne$s.checkpointSourceRunId-or$null-ne$s.checkpointSourceArtifactSha256){throw 'Only cold inherited persistence consumes a checkpoint parent.'}
 Assert-KmcChunk7Boolean $s.baseGameOnly $true;$loads=Get-KmcChunk7OwnedLoadCount $Request;Assert-KmcOrdinaryInteger $s.expectedNativeLoadCount $loads $loads
 $writes=Get-KmcChunk7OwnedWriteCount $Request;Assert-KmcOrdinaryInteger $s.expectedNativeWriteCount $writes $writes
}
function Assert-KmcChunk7OwnedPairsDescriptor($Request){
 Assert-KmcChunk7OwnedPairsSelection $Request
 if($null-ne$Request.PSObject.Properties['persistenceCase']-and$Request.persistenceCase-ceq'multi-area-autosave'-and((Test-KmcChunk7OwnedPairsSeedCheckpointSave $Request)-or(Test-KmcChunk7OwnedPairsSeedCheckpointLoad $Request))){
  Assert-KmcChunk7OwnerSeedAreaTarget $Request.ownedPairs $Request.persistenceCase $Request.persistenceAreaTarget
  Assert-KmcBootstrapInventoryString $Request.persistenceLoad.area $(if(Test-KmcChunk7OwnedPairsSeedCheckpointSave $Request){$Request.ownedPairs.sourceArea}else{$Request.persistenceAreaTarget.area})
 }
 if(-not(Test-KmcChunk7OwnedPairsScenario $Request.scenario)){throw 'Inherited descriptor belongs to the exact separate family.'}
 if(-not(Test-KmcChunk7LoadRefusal $Request)-and$null-ne$Request.PSObject.Properties['loadRefusalDerivationSha256']-and$null-ne$Request.loadRefusalDerivationSha256){throw 'Only the exact refusal request carries refusal provenance.'}
 $d=$Request.persistenceLoad;Assert-KmcExactProperties $d @('internalName','fileName','sha256','length','lastWriteTimeUtcTicks','gameId','gameName','area') 'inherited native descriptor'
 if((Test-KmcChunk7OwnedPairsSeedSetup $Request)-or(Test-KmcChunk7OwnedPairsOwnerSurfaceSpeed $Request)){
  # Registry-supplied exact names, admitted generically as the cold owner-seed kind does; an
  # owner-seed-derived Manual is never re-admitted as an owner seed.
  if($d.internalName-isnot[string]-or$d.internalName-cnotmatch(Get-KmcChunk7OwnerSeedNamePattern)-or$d.internalName-cin@('KMC_C7_ASSISTED_FIXTURE',(Get-KmcChunk7OwnerSeedManualName))){throw 'Owner seed internal name is malformed or impersonates the producer fixture.'}
  if($d.fileName-isnot[string]-or$d.fileName-cnotmatch'^[A-Za-z0-9][A-Za-z0-9_.-]{0,95}\.zks$'-or$d.fileName.EndsWith('_KMC_C7_ASSISTED_FIXTURE.zks',[StringComparison]::Ordinal)-or$d.fileName.EndsWith('_'+(Get-KmcChunk7OwnerSeedManualName)+'.zks',[StringComparison]::Ordinal)){throw 'Owner seed file name is malformed or impersonates the producer fixture.'}
  if($d.sha256-isnot[string]-or$d.sha256-cnotmatch'^[a-f0-9]{64}$'){throw 'Owner seed archive hash is malformed.'};Assert-KmcBootstrapInventoryString $d.sha256 $Request.ownedPairs.seedSha256
  Assert-KmcOrdinaryGuid $d.gameId
  if($d.gameName-isnot[string]-or[string]::IsNullOrWhiteSpace($d.gameName)-or$d.gameName.Length-gt256-or$d.gameName-match'[\x00-\x1f\x7f]'-or$d.area-isnot[string]-or$d.area-cnotmatch'^[a-f0-9]{32}$'-or$d.gameId-ceq$Request.fixture.working.gameId-or$d.sha256-ceq$Request.fixture.working.sha256-or$d.sha256-ceq$Request.fixture.baseline.sha256){throw 'Owner seed campaign must remain distinct from protected Working/Baseline.'}
  Assert-KmcOrdinaryInteger $d.length 1 268435456;Assert-KmcOrdinaryInteger $d.lastWriteTimeUtcTicks 1 ([DateTime]::MaxValue.Ticks);return
 }
 if(Test-KmcChunk7SixPairStress $Request){Assert-KmcChunk7SixPairStressDescriptor $Request;return}
 if(Test-KmcChunk7SixPairPersistence $Request){Assert-KmcChunk7SixPairPersistenceDescriptor $Request;return}
 if(Test-KmcChunk7OwnedPairsFourthHorse $Request){
  Assert-KmcBootstrapInventoryString $d.internalName 'KMC_C7_SMALL_WORLD';Assert-KmcBootstrapInventoryString $d.fileName 'Manual_305_KMC_C7_SMALL_WORLD.zks'
  Assert-KmcBootstrapInventoryString $d.sha256 $Request.ownedPairs.sourceArchiveSha256
  Assert-KmcBootstrapInventoryString $d.gameId '3f7381f7-aba6-43bf-bae6-39c6a66a7180';Assert-KmcBootstrapInventoryString $d.gameName 'Testy the Modless'
  Assert-KmcBootstrapInventoryString $d.area 'b10e86516b6437d45a629931c30936fe'
  if($d.sha256-ceq$Request.fixture.working.sha256-or$d.sha256-ceq$Request.fixture.baseline.sha256-or$d.sha256-ceq$Request.ownedPairs.seedSha256){throw 'Fourth-Horse Manual aliases a protected or immutable seed archive.'}
  Assert-KmcOrdinaryInteger $d.length 1 268435456;Assert-KmcOrdinaryInteger $d.lastWriteTimeUtcTicks 1 ([DateTime]::MaxValue.Ticks);return
 }
 if((Test-KmcChunk7OwnedPairsSmall $Request)-or(Test-KmcChunk7OwnedPairsMedium $Request)){
  $medium=Test-KmcChunk7OwnedPairsMedium $Request
  $producer=(Test-KmcChunk7OwnedPairsSmallSave $Request)-or(Test-KmcChunk7OwnedPairsSmallThirdHorse $Request)-or(Test-KmcChunk7OwnedPairsSmallThirdHorseSave $Request)-or(Test-KmcChunk7OwnedPairsMediumSave $Request)
  $name=if($medium){if($producer){'KMC_C7_MEDIUM_FIXTURE'}else{'KMC_C7_MEDIUM_WORLD'}}else{if($producer){'KMC_C7_SMALL_FIXTURE'}else{'KMC_C7_SMALL_WORLD'}}
  Assert-KmcBootstrapInventoryString $d.internalName $name
  if($d.fileName-isnot[string]-or$d.fileName-cnotmatch('^Manual_([1-9][0-9]*)_'+$name+'\.zks$')){throw 'Small persistence native Manual name/number is not canonical.'}
  $number=0;if(-not[int]::TryParse($Matches[1],[Globalization.NumberStyles]::None,[Globalization.CultureInfo]::InvariantCulture,[ref]$number)-or$number-le0-or$number-eq[int]::MaxValue-or$d.fileName-cne('Manual_'+$number.ToString([Globalization.CultureInfo]::InvariantCulture)+'_'+$name+'.zks')){throw 'Small persistence Manual number is not canonical.'}
  if($d.sha256-isnot[string]-or$d.sha256-cnotmatch'^[a-f0-9]{64}$'-or$d.sha256-ceq$Request.fixture.working.sha256-or$d.sha256-ceq$Request.fixture.baseline.sha256-or$d.sha256-ceq$Request.ownedPairs.seedSha256-or
     $producer-and$d.sha256-cne$Request.ownedPairs.sourceArchiveSha256-or
     -not$producer-and$d.sha256-ceq$Request.ownedPairs.sourceArchiveSha256){throw 'Paid persistence input aliases or substitutes its qualified source.'}
  Assert-KmcBootstrapInventoryString $d.gameId '3f7381f7-aba6-43bf-bae6-39c6a66a7180';Assert-KmcBootstrapInventoryString $d.gameName 'Testy the Modless';Assert-KmcBootstrapInventoryString $d.area 'b10e86516b6437d45a629931c30936fe'
  Assert-KmcOrdinaryInteger $d.length 1 268435456;Assert-KmcOrdinaryInteger $d.lastWriteTimeUtcTicks 1 ([DateTime]::MaxValue.Ticks);return
 }
 if(Test-KmcChunk7OwnedPairsSeedCheckpointLoad $Request){
  # Exactly the checkpoint producer's fresh native slot or distinct checkpoint Manual, never the derived Manual or the immutable seed.
  $type=Get-KmcChunk7PersistenceType $Request.persistenceCase
  if($type-ceq'Manual'){
   $name=if($Request.persistenceCase-ceq'owned-schema1-current-manual'){'KMC_C7_SCHEMA1'}elseif($Request.persistenceCase-ceq'owned-schema2-pending-current-manual'){'KMC_C7_SCHEMA2'}else{Get-KmcChunk7OwnerSeedCheckpointManualName};Assert-KmcBootstrapInventoryString $d.internalName $name
   if($d.fileName-isnot[string]-or$d.fileName-cnotmatch('^Manual_([1-9][0-9]*)_'+$name+'\.zks$')){throw 'Owner-seed checkpoint native Manual name/number is not canonical.'}
  }else{Assert-KmcBootstrapInventoryString $d.fileName ($type+'_1.zks')}
  if($d.internalName-isnot[string]-or[string]::IsNullOrWhiteSpace($d.internalName)-or$d.internalName.Length-gt256-or$d.internalName-match'[\x00-\x1f\x7f]'-or$d.internalName-cin@('KMC_C7_ASSISTED_FIXTURE',(Get-KmcChunk7OwnerSeedManualName))){throw 'Owner-seed checkpoint native localized slot name is invalid.'}
  if($d.sha256-isnot[string]-or$d.sha256-cnotmatch'^[a-f0-9]{64}$'-or$d.sha256-cin@($Request.ownedPairs.sourceArchiveSha256,$Request.ownedPairs.seedSha256)){throw 'Owner-seed checkpoint archive hash is malformed or aliases its Manual or seed.'}
  Assert-KmcOrdinaryGuid $d.gameId
  if($d.gameName-isnot[string]-or[string]::IsNullOrWhiteSpace($d.gameName)-or$d.gameName.Length-gt256-or$d.gameName-match'[\x00-\x1f\x7f]'-or$d.area-isnot[string]-or$d.area-cnotmatch'^[a-f0-9]{32}$'-or$d.gameId-ceq$Request.fixture.working.gameId-or$d.sha256-ceq$Request.fixture.working.sha256-or$d.sha256-ceq$Request.fixture.baseline.sha256){throw 'Owner-seed checkpoint campaign must remain distinct from protected Working/Baseline.'}
  Assert-KmcOrdinaryInteger $d.length 1 268435456;Assert-KmcOrdinaryInteger $d.lastWriteTimeUtcTicks 1 ([DateTime]::MaxValue.Ticks);return
 }
 if(Test-KmcChunk7OwnedPairsSeedDerivedInput $Request){
  # Exactly the producer's written owner-seed-derived Manual, never the immutable seed.
  $name=if((Test-KmcChunk7ManticoreManualCold $Request)-or(Test-KmcChunk7ManticoreReturnArea $Request.ownedPairs)){'KMC_C7_AREA_FIXTURE'}else{Get-KmcChunk7OwnerSeedManualName};Assert-KmcBootstrapInventoryString $d.internalName $name
  if($d.fileName-isnot[string]-or$d.fileName-cnotmatch('^Manual_([1-9][0-9]*)_'+$name+'\.zks$')){throw 'Owner-seed-derived native Manual name/number is not canonical.'}
  if($d.sha256-isnot[string]-or$d.sha256-cnotmatch'^[a-f0-9]{64}$'){throw 'Owner-seed-derived archive hash is malformed.'};Assert-KmcBootstrapInventoryString $d.sha256 $Request.ownedPairs.sourceArchiveSha256
  Assert-KmcOrdinaryGuid $d.gameId
  if($d.gameName-isnot[string]-or[string]::IsNullOrWhiteSpace($d.gameName)-or$d.gameName.Length-gt256-or$d.gameName-match'[\x00-\x1f\x7f]'-or$d.area-isnot[string]-or$d.area-cnotmatch'^[a-f0-9]{32}$'-or$d.gameId-ceq$Request.fixture.working.gameId-or$d.sha256-ceq$Request.fixture.working.sha256-or$d.sha256-ceq$Request.fixture.baseline.sha256-or$d.sha256-ceq$Request.ownedPairs.seedSha256){throw 'Owner-seed-derived campaign must remain distinct from protected Working/Baseline and the immutable seed.'}
  if(((Test-KmcChunk7ManticoreManualCold $Request)-or(Test-KmcChunk7ManticoreReturnArea $Request.ownedPairs))-and$d.area-cne$Request.ownedPairs.sourceArea){throw 'Manticore Manual is outside its exact saved source area.'}
  Assert-KmcOrdinaryInteger $d.length 1 268435456;Assert-KmcOrdinaryInteger $d.lastWriteTimeUtcTicks 1 ([DateTime]::MaxValue.Ticks);return
 }
 $cold=$Request.ownedPairs.case-ceq'persistence-load';$type=if($cold){Get-KmcChunk7PersistenceType $Request.persistenceCase}else{'Manual'}
 if($d.sha256-isnot[string]-or$d.sha256-cnotmatch'^[a-f0-9]{64}$'){throw 'Inherited archive hash is malformed.'};if(-not$cold){Assert-KmcBootstrapInventoryString $d.sha256 $Request.ownedPairs.sourceArchiveSha256}
 if($type-ceq'Manual'){
  $name=if($cold){if(Test-KmcChunk7CapitalColdCase $Request.persistenceCase){Get-KmcChunk7CapitalArrivalManualName}else{'KMC_C7_WORLD'}}else{'KMC_C7_ACQUIRED_FIELD'};Assert-KmcBootstrapInventoryString $d.internalName $name
  if($d.fileName-isnot[string]-or$d.fileName-cnotmatch('^Manual_([1-9][0-9]*)_'+$name+'\.zks$')){throw 'Inherited native Manual name/number is not canonical.'}
  $number=0;if(-not[int]::TryParse($Matches[1],[Globalization.NumberStyles]::None,[Globalization.CultureInfo]::InvariantCulture,[ref]$number)-or$number-le0-or$d.fileName-cne('Manual_'+$number.ToString([Globalization.CultureInfo]::InvariantCulture)+'_'+$name+'.zks')){throw 'Inherited native number is out of range.'}
 }else{
  Assert-KmcBootstrapInventoryString $d.fileName ($type+'_1.zks')
  if($d.internalName-isnot[string]-or[string]::IsNullOrWhiteSpace($d.internalName)-or$d.internalName.Length-gt256-or$d.internalName-match'[\x00-\x1f\x7f]'){throw 'Inherited native localized slot name is invalid.'}
 }
 Assert-KmcOrdinaryGuid $d.gameId
 if($d.gameName-isnot[string]-or[string]::IsNullOrWhiteSpace($d.gameName)-or$d.gameName.Length-gt256-or$d.gameName-match'[\x00-\x1f\x7f]'-or$d.area-isnot[string]-or$d.area-cnotmatch'^[a-f0-9]{32}$'-or$d.gameId-ceq$Request.fixture.working.gameId-or$d.sha256-ceq$Request.fixture.working.sha256-or$d.sha256-ceq$Request.fixture.baseline.sha256){throw 'Inherited native campaign must remain distinct from protected Working/Baseline.'}
 if($Request.PSObject.Properties['persistenceCase']-and$Request.persistenceCase-ceq'multi-area-autosave'){Assert-KmcChunk7AreaTarget $Request;$expectedArea=if($cold){$Request.persistenceAreaTarget.area}else{$Request.ownedPairs.sourceArea};Assert-KmcBootstrapInventoryString $d.area $expectedArea}
 if($Request.PSObject.Properties['persistenceCase']-and(Test-KmcChunk7CapitalCase $Request.persistenceCase)){
  # Row 58 starts outside the capital and declares the exact pin; row 59 loads the Manual written there.
  if(-not$cold){throw 'Capital arrival belongs only to the owned cold persistence-load case.'}
  Assert-KmcChunk7CapitalArrivalTarget $Request
  if((Test-KmcChunk7CapitalArrivalCase $Request.persistenceCase)-eq($d.area-ceq(Get-KmcChunk7CapitalArrivalArea))){throw 'Capital arrival input must start outside the capital; its cold consumer must load the Manual written there.'}
 }
 Assert-KmcOrdinaryInteger $d.length 1 268435456;Assert-KmcOrdinaryInteger $d.lastWriteTimeUtcTicks 1 ([DateTime]::MaxValue.Ticks)
}
function Assert-KmcChunk7InheritedSnapshot($Request,$Snapshot,[string]$Phase){
 if(Test-KmcChunk7SixPairLineage $Request){Assert-KmcChunk7SixPairInheritedSnapshot $Request $Snapshot $Phase;return}
 Assert-KmcExactProperties $Snapshot @('contract','phase','sourceRunId','sourceArtifactSha256','sourceArchiveSha256','sourceCase','nativeLoadVerifiedByHost','decodedReceiptAuthorizesRestoration','inheritedPetsPreserved','ownedFactRemovalCount','partyIds','currentPartyIds','currentCharacterIds','remoteCapturedIds','arrangement','pairs','identities') 'inherited native custody'
 # Owner-seed-derived custody keeps its own labels; it is never relabelled acquired ancestry.
 $derived=Test-KmcChunk7OwnedPairsSeedDerivedLineage $Request;$small=Test-KmcChunk7OwnedPairsSmall $Request;$medium=Test-KmcChunk7OwnedPairsMedium $Request;$fourth=Test-KmcChunk7OwnedPairsFourthHorse $Request
 $contract=if($fourth){'small-fixture-three-horse-native-field-v1'}elseif($small){'owner-seed-small-fixture-two-horse-native-field-v1'}elseif($medium){'owner-seed-medium-fixture-two-horse-native-field-v1'}elseif($derived){'owner-seed-derived-two-horse-native-field-v1'}else{'inherited-two-horse-native-field-v1'};$sourceCase=if($fourth){'small-fixture-third-horse-persistence-save'}elseif($small){'owner-seed-default-halfling-horse-manual'}elseif($medium){'owner-seed-default-human-horse-manual'}elseif((Test-KmcChunk7ManticoreManualCold $Request)-or(Test-KmcChunk7ManticoreReturnArea $Request.ownedPairs)){'owner-seed-manticore-fixture-manual'}elseif($derived){'owner-seed-persistence-save'}else{'preserve-two-acquired-field'}
 foreach($pair in @(@('contract',$contract),@('phase',$Phase),@('sourceCase',$sourceCase))){Assert-KmcBootstrapInventoryString $Snapshot.($pair[0]) $pair[1]}
 foreach($key in @('sourceRunId','sourceArtifactSha256','sourceArchiveSha256')){Assert-KmcBootstrapInventoryString $Snapshot.$key $Request.ownedPairs.$key}
 foreach($key in @('nativeLoadVerifiedByHost','inheritedPetsPreserved')){Assert-KmcChunk7Boolean $Snapshot.$key $true};Assert-KmcChunk7Boolean $Snapshot.decodedReceiptAuthorizesRestoration $false;Assert-KmcOrdinaryInteger $Snapshot.ownedFactRemovalCount 0 0
 if($Snapshot.partyIds-isnot[Array]-or(ConvertTo-KmcChunk7Canonical @($Snapshot.partyIds|Sort-Object -CaseSensitive))-cne(ConvertTo-KmcChunk7Canonical @($Request.ownedPairs.partyIds|Sort-Object -CaseSensitive))){throw 'Inherited full native roster differs.'}
 foreach($name in @('currentPartyIds','currentCharacterIds','remoteCapturedIds')){if($Snapshot.$name-isnot[Array]){throw 'Current native roster observations must be arrays.'};$seen=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);foreach($id in $Snapshot.$name){Assert-KmcOrdinaryGuid $id;if(-not$seen.Add($id)){throw 'Current native roster repeats an actor.'}}}
 if((ConvertTo-KmcChunk7Canonical @($Snapshot.currentPartyIds|Sort-Object -CaseSensitive))-cne(ConvertTo-KmcChunk7Canonical @($Snapshot.partyIds|Sort-Object -CaseSensitive))-or$Snapshot.remoteCapturedIds.Count-ne0-or$Snapshot.currentCharacterIds.Count-lt2-or$Snapshot.currentCharacterIds.Count-gt6){throw 'Current field/remote membership differs from inherited custody.'}
 foreach($id in $Snapshot.currentCharacterIds){if($id-cnotin$Snapshot.partyIds){throw 'Native field character is outside the admitted roster.'}}
 foreach($id in @($Request.ownedPairs.riderAId,$Request.ownedPairs.riderBId)){if($id-cnotin$Snapshot.currentCharacterIds){throw 'Inherited rider left the native character roster.'}}
 Assert-KmcExactProperties $Snapshot.identities @('capacity','ids','faults') 'inherited identity registry';Assert-KmcOrdinaryInteger $Snapshot.identities.capacity 128 128;Assert-KmcOrdinaryInteger $Snapshot.identities.faults 0 0
 $pairCount=if($fourth){3}else{2}
 if($Snapshot.identities.ids-isnot[Array]-or$Snapshot.identities.ids.Count-ne($pairCount*4)){throw 'Inherited identity registry requires the exact retained pair objects.'}
 $labels=[Collections.Generic.HashSet[int]]::new();foreach($id in $Snapshot.identities.ids){Assert-KmcManualSeedObjectIdentity $id;if(-not$labels.Add([int]$id)){throw 'Inherited registry label repeats.'}}
 if($Snapshot.pairs-isnot[Array]-or$Snapshot.pairs.Count-ne$pairCount){throw 'Inherited snapshot requires its exact prior Horse order.'};$used=[Collections.Generic.HashSet[int]]::new();$ids=Get-KmcChunk7InheritedPairIds $Request
 for($i=0;$i-lt$pairCount;$i++){$p=$Snapshot.pairs[$i];Assert-KmcExactProperties $p @('riderId','mountId','rider','mount','feature','rankFact','sourceGuid','rank','profileId') 'inherited pair custody'
  Assert-KmcBootstrapInventoryString $p.riderId $ids[$i*2];Assert-KmcBootstrapInventoryString $p.mountId $ids[$i*2+1]
  foreach($key in @('rider','mount','feature','rankFact')){Assert-KmcManualSeedObjectIdentity $p.$key;if(-not$labels.Contains([int]$p.$key)-or-not$used.Add([int]$p.$key)){throw 'Inherited native roles alias or are unretained.'}}
  if($p.sourceGuid-isnot[string]-or$p.sourceGuid-cnotmatch'^[0-9a-f]{32}$'-or$p.profileId-isnot[string]-or$p.profileId-cnotmatch'^[a-z0-9][a-z0-9.-]{0,127}$'){throw 'Inherited native source/profile token is malformed.'};Assert-KmcOrdinaryInteger $p.rank 1 20
  if($small-or$medium-or$fourth){Assert-KmcBootstrapInventoryString $p.profileId $(if(($small-or$fourth)-and$i-eq1){'small-default-halfling-horse-v1'}else{'medium-humanoid-horse-v1'})}
 }
 Assert-KmcExactProperties $Snapshot.arrangement @('money','experienceRatePercent','actors') 'inherited no-arrangement state';Assert-KmcOrdinaryInteger $Snapshot.arrangement.money 0;Assert-KmcOrdinaryInteger $Snapshot.arrangement.experienceRatePercent 100 100
 if($Snapshot.arrangement.actors-isnot[Array]-or$Snapshot.arrangement.actors.Count-ne$Request.ownedPairs.partyIds.Count){throw 'Inherited progression roster differs.'}
 $actors=[Collections.Generic.HashSet[string]]::new();foreach($a in $Snapshot.arrangement.actors){Assert-KmcExactProperties $a @('actorId','blueprint','experience','characterLevel','classes') 'inherited native progression';Assert-KmcOrdinaryGuid $a.actorId;if(-not$actors.Add($a.actorId)-or$a.actorId-cnotin$Request.ownedPairs.partyIds){throw 'Inherited progression actor repeats or is foreign.'}
  if($a.blueprint-isnot[string]-or$a.blueprint-cnotmatch'^[0-9a-f]{32}$'){throw 'Inherited actor blueprint invalid.'};Assert-KmcOrdinaryInteger $a.experience 0 ([int]::MaxValue);Assert-KmcOrdinaryInteger $a.characterLevel 1 20
  if($a.classes-isnot[Array]-or$a.classes.Count-lt1-or$a.classes.Count-gt20){throw 'Inherited native class rows are unbounded.'};$classes=[Collections.Generic.HashSet[string]]::new();$sum=0
  foreach($c in $a.classes){Assert-KmcExactProperties $c @('classGuid','level') 'inherited class';if($c.classGuid-isnot[string]-or$c.classGuid-cnotmatch'^[0-9a-f]{32}$'-or-not$classes.Add($c.classGuid)){throw 'Inherited class repeats or is malformed.'};Assert-KmcOrdinaryInteger $c.level 1 20;$sum+=$c.level};if($sum-ne$a.characterLevel){throw 'Inherited class levels disagree.'}
 }
}
function Assert-KmcChunk7InheritedEvidence($Request,$Observations){
 Assert-KmcChunk7OwnedPairsDescriptor $Request
 Assert-KmcChunk7InheritedSnapshot $Request $Observations.inheritedFixture 'admitted';Assert-KmcChunk7InheritedSnapshot $Request $Observations.inheritedCleanup 'cleanup'
 foreach($key in @('partyIds','currentPartyIds','currentCharacterIds','remoteCapturedIds','arrangement','pairs','identities')){if((ConvertTo-KmcChunk7Canonical $Observations.inheritedFixture.$key)-cne(ConvertTo-KmcChunk7Canonical $Observations.inheritedCleanup.$key)){throw 'Inherited native roster/facts/progression changed across execution and cleanup.'}}
 Assert-KmcChunk7Boolean $Observations.cleanup.inheritedPetsPreserved $true;Assert-KmcChunk7Boolean $Observations.cleanup.nativeProgressionRequiresExternalWorkingRestoration $false
}

function Assert-KmcChunk7OwnedActionFixture($Request,$Observations){
 Assert-KmcChunk7InheritedEvidence $Request $Observations
 Assert-KmcBootstrapInventoryString $Observations.scenario $Request.scenario
 if($null-ne$Observations.workingSha256){throw 'Inherited action proof cannot claim historical Working fixture identity.'}
 if($Observations.actorIds-isnot[Array]-or(ConvertTo-KmcChunk7Canonical $Observations.actorIds)-cne(ConvertTo-KmcChunk7Canonical @(Get-KmcChunk7OwnedPairIds $Request))){throw 'Native action roles differ from qualified inherited pair order.'}
 Assert-KmcOrdinaryGuid $Observations.targetId
 if($Observations.targetId-cin$Request.ownedPairs.partyIds){throw 'Owned hostile target aliases an inherited native party actor.'}
 Assert-KmcBootstrapInventoryString $Observations.targetGroupId ('KMC.RuntimeHostile.'+$Request.runId+':two-pair-target')
}

function Assert-KmcChunk7OwnedArchiveProfiles($Request,$Observations,$Archive){
 if(Test-KmcChunk7OwnedPairsSmall $Request){
  $roles=Get-KmcChunk7OwnedPairIds $Request
  $medium=@($Archive.Pairs|Where-Object{$_.Rider.Id-ceq$roles[0]})
  $small=@($Archive.Pairs|Where-Object{$_.Rider.Id-ceq$roles[2]})
  if($medium.Count-ne1-or$small.Count-ne1){throw 'Small mounted archive omitted either exact inherited pair.'}
  Assert-KmcBootstrapInventoryString $medium[0].ProfileId 'medium-humanoid-horse-v1'
  Assert-KmcBootstrapInventoryString $small[0].ProfileId 'small-default-halfling-horse-v1'
 }
 if(Test-KmcChunk7OwnedPairsMedium $Request){
  $roles=Get-KmcChunk7OwnedPairIds $Request
  foreach($rider in @($roles[0],$roles[2])){
   $pair=@($Archive.Pairs|Where-Object{$_.Rider.Id-ceq$rider})
   if($pair.Count-ne1){throw 'Medium mounted archive omitted an exact inherited pair.'}
   Assert-KmcBootstrapInventoryString $pair[0].ProfileId 'medium-humanoid-horse-v1'
  }
 }
 foreach($pair in $Archive.Pairs){$rows=@($Observations.inheritedFixture.pairs|Where-Object riderId -CEQ $pair.Rider.Id)
  if($rows.Count-ne1){throw 'Mounted archive rider is outside inherited ownership.'};Assert-KmcBootstrapInventoryString $pair.Mount.Id $rows[0].mountId;Assert-KmcBootstrapInventoryString $pair.ProfileId $rows[0].profileId
 }
}
function Assert-KmcChunk7PaidMountedColdSource($Request,$ProducerArtifact,$ColdArtifact){
 Assert-KmcChunk7OwnedPairsDescriptor $Request
 $small=Test-KmcChunk7OwnedPairsSmallLoad $Request;$medium=Test-KmcChunk7OwnedPairsMediumLoad $Request
 if(-not($small-or$medium)){throw 'Paid mounted cold proof belongs only to its declared consumer.'}
 $s=$Request.ownedPairs;$p=$ProducerArtifact.observations;$c=$ColdArtifact.observations
 Assert-KmcBootstrapInventoryString $ProducerArtifact.runId $s.checkpointSourceRunId
 foreach($artifact in @($ProducerArtifact,$ColdArtifact)){Assert-KmcBootstrapInventoryString $artifact.status 'PASS'}
 foreach($key in @('commit','dllSha256','dllMvid')){Assert-KmcBootstrapInventoryString $ProducerArtifact.$key $Request.$key}
 Assert-KmcBootstrapInventoryString $p.checkpoint 'multi-exploration-manual';Assert-KmcBootstrapInventoryString $c.checkpoint 'multi-exploration-manual'
 Assert-KmcChunk7Boolean $p.cold $false;Assert-KmcChunk7Boolean $c.cold $true
 Assert-KmcBootstrapInventoryString $p.nativeWrite.sha256 $Request.persistenceLoad.sha256
 $sourceCase=if($medium){'owner-seed-default-human-horse-manual'}else{'owner-seed-default-halfling-horse-manual'}
 Assert-KmcBootstrapInventoryString $p.inheritedFixture.sourceCase $sourceCase
 Assert-KmcBootstrapInventoryString $c.inheritedFixture.sourceCase $sourceCase
 Assert-KmcOrdinaryInteger $p.processId 1 ([int]::MaxValue);Assert-KmcOrdinaryInteger $c.processId 1 ([int]::MaxValue)
 if($p.processId-eq$c.processId-or(ConvertTo-KmcChunk7Canonical $p.nativeWrite.archive)-cne(ConvertTo-KmcChunk7Canonical $c.loadedArchive)){
  throw 'Small mounted cold process did not restore the exact producer read-back graph.'
 }
 foreach($key in @('partyIds','currentCharacterIds','remoteCapturedIds','arrangement')){
  if((ConvertTo-KmcChunk7Canonical $p.inheritedCleanup.$key)-cne(ConvertTo-KmcChunk7Canonical $c.inheritedFixture.$key)){
   throw 'Small mounted cold process changed the native field roster or progression.'
  }
 }
 for($i=0;$i-lt2;$i++){foreach($key in @('riderId','mountId','sourceGuid','rank','profileId')){
  if((ConvertTo-KmcChunk7Canonical $p.inheritedCleanup.pairs[$i].$key)-cne(ConvertTo-KmcChunk7Canonical $c.inheritedFixture.pairs[$i].$key)){
   throw 'Small mounted cold process changed inherited pair provenance.'
  }
 }}
}
function Assert-KmcChunk7SmallMountedColdSource($Request,$ProducerArtifact,$ColdArtifact){
 if(-not(Test-KmcChunk7OwnedPairsSmallLoad $Request)){throw 'Small mounted cold proof belongs only to its declared consumer.'}
 Assert-KmcChunk7PaidMountedColdSource $Request $ProducerArtifact $ColdArtifact
}
# The native Manual name a writing owned selection reserves (C# Chunk7OwnedPairsSelection.OwnedManualOutputName).
function Get-KmcChunk7OwnedManualOutputName($Request){
 if(Test-KmcChunk7SixPairSave $Request){return Get-KmcChunk7SixPairManualName}
 if(Test-KmcChunk7OwnedPairsFourthSave $Request){return 'KMC_C7_FOUR_HORSE_WORLD'}
 if((Test-KmcChunk7OwnedPairsSmallSave $Request)-or(Test-KmcChunk7OwnedPairsSmallThirdHorseSave $Request)){return 'KMC_C7_SMALL_WORLD'}
 if(Test-KmcChunk7OwnedPairsMediumSave $Request){return 'KMC_C7_MEDIUM_WORLD'}
 if(Test-KmcChunk7OwnedPairsSeedManual $Request){return Get-KmcChunk7OwnerSeedManualName}
 if(Test-KmcChunk7OwnedPairsSeedCheckpointSave $Request){if(Test-KmcChunk7ManticoreFixture $Request){return 'KMC_C7_AREA_FIXTURE'};if(Test-KmcChunk7TombFixture $Request){return 'KMC_C7_TOMB_DOOR_FIXTURE'};if(Test-KmcChunk7ThornRiverFixture $Request){return 'KMC_C7_THORN_RIVER_DOOR_FIXTURE'};return Get-KmcChunk7OwnerSeedCheckpointManualName}
 if((Test-KmcChunk7OwnedPairsSeedCheckpointLoad $Request)-and$Request.persistenceCase-ceq'legacy-mounted-pending-tb-manual'){return 'KMC_C7_SCHEMA2'}
 if((Test-KmcChunk7OwnedPairsSeedCheckpointLoad $Request)-and$Request.persistenceCase-ceq'owned-schema1-resave-manual'){return 'KMC_C7_SCHEMA1'}
 if($Request.ownedPairs.case-ceq'persistence-load'){if($Request.persistenceCase-ceq'owned-schema1-resave-manual'){return 'KMC_C7_SCHEMA1'};if(Test-KmcChunk7CapitalArrivalCase $Request.persistenceCase){return Get-KmcChunk7CapitalArrivalManualName};return 'KMC_C7_SCHEMA2'}
 'KMC_C7_WORLD'
}
function Get-KmcChunk7OwnedOutputLeaf($Request,$Observations){
 Assert-KmcChunk7OwnedPairsDescriptor $Request
 if((Get-KmcChunk7OwnedWriteCount $Request)-le0){throw 'Read-only inherited case has no output leaf.'}
 $a=$Observations.ownedOutputAdmission;Assert-KmcOrdinaryInteger $a.number 1 ([int]::MaxValue)
 $type=Get-KmcChunk7PersistenceType $Request.persistenceCase
 $seedManual=Test-KmcChunk7OwnedPairsSeedManual $Request
 $name=Get-KmcChunk7OwnedManualOutputName $Request
 if($type-ceq'Manual'){
  # The owner-seed producer numbers its Manual after the owner's registered seed leaf; the owner-seed
  # checkpoint producer after the derived Manual it loaded.
  $sourcePattern=if(Test-KmcChunk7SixPairSave $Request){'^Manual_([1-9][0-9]*)_KMC_C7_SIX_HORSE_WORLD[.]zks$'}elseif((Test-KmcChunk7OwnedPairsSmallSave $Request)-or(Test-KmcChunk7OwnedPairsSmallThirdHorseSave $Request)){'^Manual_([1-9][0-9]*)_KMC_C7_SMALL_FIXTURE[.]zks$'}elseif(Test-KmcChunk7OwnedPairsFourthSave $Request){'^Manual_([1-9][0-9]*)_KMC_C7_SMALL_WORLD[.]zks$'}elseif(Test-KmcChunk7OwnedPairsMediumSave $Request){'^Manual_([1-9][0-9]*)_KMC_C7_MEDIUM_FIXTURE[.]zks$'}elseif($seedManual){'^Manual_([1-9][0-9]*)_[A-Za-z0-9_.-]+[.]zks$'}elseif(Test-KmcChunk7OwnedPairsSeedCheckpointSave $Request){'^Manual_([1-9][0-9]*)_'+(Get-KmcChunk7OwnerSeedManualName)+'[.]zks$'}elseif(Test-KmcChunk7OwnedPairsSeedCheckpointLoad $Request){'^Manual_([1-9][0-9]*)_'+(Get-KmcChunk7OwnerSeedCheckpointManualName)+'[.]zks$'}else{'^Manual_([1-9][0-9]*)_KMC_C7_(ACQUIRED_FIELD|WORLD)[.]zks$'}
  if($Request.persistenceLoad.fileName-cnotmatch$sourcePattern){throw 'Inherited Manual source numbering is not canonical.'}
  $sourceNumber=0;if(-not[int]::TryParse($Matches[1],[ref]$sourceNumber)-or$sourceNumber-eq[int]::MaxValue-or$a.number-ne$sourceNumber+1){throw 'Reserved output is not the exact native next Manual number.'}
  $leaf='Manual_'+([int]$a.number).ToString([Globalization.CultureInfo]::InvariantCulture)+'_'+$name+'.zks'
 }else{if($a.number-ne1){throw 'Fresh native Quick/Auto inventory must select number one.'};$leaf=$type+'_1.zks'}
 Assert-KmcBootstrapInventoryString $a.leaf $leaf;return $leaf
}
function Assert-KmcChunk7OwnedNativeDescriptor($Value,$Descriptor,[string]$Type){
 Assert-KmcExactProperties $Value @('fileName','nativeName','nativeType','gameId','gameName','area','hasFileOnDisk','isActuallySaved','operation','autoLevelup') 'settled inherited native descriptor'
 foreach($pair in @(@('fileName','fileName'),@('nativeName','internalName'),@('gameId','gameId'),@('gameName','gameName'),@('area','area'))){Assert-KmcBootstrapInventoryString $Value.($pair[0]) $Descriptor.($pair[1])}
 Assert-KmcBootstrapInventoryString $Value.nativeType $Type;Assert-KmcBootstrapInventoryString $Value.operation 'None'
 Assert-KmcChunk7Boolean $Value.hasFileOnDisk $true;Assert-KmcChunk7Boolean $Value.isActuallySaved $true;Assert-KmcChunk7Boolean $Value.autoLevelup $false
}
function Assert-KmcChunk7OwnedOutputEvidence($Request,$Observations){
 $leaf=Get-KmcChunk7OwnedOutputLeaf $Request $Observations;$a=$Observations.ownedOutputAdmission;$b=$Observations.ownedOutputCompletion
 Assert-KmcExactProperties $a @('method','token','moduleMvid','number','leaf','nativeInventory','authority') 'inherited native save admission'
 Assert-KmcBootstrapInventoryString $a.method 'FindUnusedSaveNumber';Assert-KmcBootstrapInventoryString $a.token '06008024';Assert-KmcBootstrapInventoryString $a.moduleMvid '07fa1e4d-8618-41b3-9b8d-faa17d3b26f7'
 $worker=$Request.ownedPairs.case-cin@('persistence-save','owner-seed-checkpoint-save')-and$Request.persistenceCase-ceq'multi-owned-worker-cancel-manual'
 $writeCount=Get-KmcChunk7OwnedWriteCount $Request
 $area=$Request.ownedPairs.case-cin@('persistence-save','owner-seed-checkpoint-save')-and$Request.persistenceCase-ceq'multi-area-autosave'
 $rotation=$Request.ownedPairs.case-ceq'owner-seed-checkpoint-save'-and(Test-KmcChunk7SlotRotationCase $Request.persistenceCase)
 $properties=@('completionSequence','callbackCount','nativeWorkerSettled','nativeInventory','authority');if($worker){$properties+='replacement'};if($area){$properties+='areaSaveIdentity'};if($rotation){$properties+='rotation'}
 Assert-KmcExactProperties $b $properties 'inherited native save settlement'
 if($worker){$replacement=$b.replacement;Assert-KmcExactProperties $replacement @('callbackCount','completedSaveCount','drainCount','committed','outcomeEstablished','path','stagingLeaf') 'inherited cancelled replacement';Assert-KmcOrdinaryInteger $replacement.callbackCount 0 0;foreach($key in @('completedSaveCount','drainCount')){Assert-KmcOrdinaryInteger $replacement.$key 1 1};foreach($key in @('committed','outcomeEstablished')){Assert-KmcChunk7Boolean $replacement.$key $true};Assert-KmcBootstrapInventoryString $replacement.path $Observations.nativeWrite.path;Assert-KmcBootstrapInventoryString $replacement.stagingLeaf ('Manual_'+($a.number+1).ToString([Globalization.CultureInfo]::InvariantCulture)+'_'+(Get-KmcChunk7OwnedManualOutputName $Request)+'.zks')}
 # A slot rotation completes once per write; its one callback belongs to the first (slot-route) write.
 $completions=if($rotation){$writeCount}else{1}
 Assert-KmcOrdinaryInteger $b.completionSequence $completions $completions;Assert-KmcOrdinaryInteger $b.callbackCount $(if($area){0}else{1}) $(if($area){0}else{1});Assert-KmcChunk7Boolean $b.nativeWorkerSettled $true
 if($rotation){Assert-KmcChunk7OwnedRotationSettlement $Request $Observations $leaf}
 $type=Get-KmcChunk7PersistenceType $Request.persistenceCase;$name=if($type-ceq'Manual'){Get-KmcChunk7OwnedManualOutputName $Request}else{$Observations.nativeWrite.nativeName}
 if($name-isnot[string]-or[string]::IsNullOrWhiteSpace($name)-or$name.Length-gt256-or$name-match'[\x00-\x1f\x7f]'){throw 'Native output name must be an exact bounded scalar.'}
 $root=Join-Path (Join-Path (Join-Path (Split-Path (Split-Path $Request.evidenceRoot -Parent) -Parent) 'runtime-staging') ('persistence-'+$Request.runId)) 'Saved Games'
 for($i=0;$i-lt2;$i++){$v=if($i-eq0){$a.authority}else{$b.authority}
  Assert-KmcExactProperties $v @('root','loadCap','writeCap','nativeLoads','nativeWrites','authorizedLoads','authorizedWrites','reservationCount','number','leaf','nativeName','nativeType') 'inherited exact output authority'
  Assert-KmcBootstrapInventoryString $v.root $root;foreach($key in @('loadCap','nativeLoads','authorizedLoads','reservationCount')){Assert-KmcOrdinaryInteger $v.$key 1 1}
  Assert-KmcOrdinaryInteger $v.writeCap $writeCount $writeCount
  $writes=if($i-eq0){0}else{$writeCount};foreach($key in @('nativeWrites','authorizedWrites')){Assert-KmcOrdinaryInteger $v.$key $writes $writes};Assert-KmcOrdinaryInteger $v.number $a.number $a.number
  Assert-KmcBootstrapInventoryString $v.leaf $leaf;Assert-KmcBootstrapInventoryString $v.nativeType $type;Assert-KmcBootstrapInventoryString $v.nativeName $name
 }
 # An area overwrite admits the immutable input beside its pre-existing slot; every other case admits the input alone.
 $overwrite=Test-KmcChunk7OwnedAreaOverwrite $Request;$admitted=if($overwrite){2}else{1}
 if($a.nativeInventory-isnot[Array]-or$a.nativeInventory.Count-ne$admitted-or$b.nativeInventory-isnot[Array]-or$b.nativeInventory.Count-ne2){throw 'Inherited native inventory did not transition from one immutable input to one fresh output.'}
 $inputType=if($Request.ownedPairs.case-cin@('persistence-load','owner-seed-checkpoint-load')){Get-KmcChunk7PersistenceType $Request.persistenceCase}else{'Manual'}
 $admittedInput=@($a.nativeInventory|Where-Object fileName -CEQ $Request.persistenceLoad.fileName);if($admittedInput.Count-ne1){throw 'Admitted inherited inventory omits or repeats the immutable input.'}
 Assert-KmcChunk7OwnedNativeDescriptor $admittedInput[0] $Request.persistenceLoad $inputType
 $input=@($b.nativeInventory|Where-Object fileName -CEQ $Request.persistenceLoad.fileName);$output=@($b.nativeInventory|Where-Object fileName -CEQ $leaf)
 if($input.Count-ne1-or$output.Count-ne1-or$leaf-ceq$Request.persistenceLoad.fileName){throw 'Settled inherited inventory aliases or omits the immutable input/fresh output.'}
 Assert-KmcChunk7OwnedNativeDescriptor $input[0] $Request.persistenceLoad $inputType
 $descriptor=[pscustomobject]@{fileName=$leaf;internalName=$name;gameId=$Request.persistenceLoad.gameId;gameName=$Request.persistenceLoad.gameName;area=(Get-KmcChunk7ExpectedArchiveArea $Request)}
 Assert-KmcChunk7OwnedNativeDescriptor $output[0] $descriptor $type
 if($overwrite){$existing=@($a.nativeInventory|Where-Object fileName -CEQ $leaf);if($existing.Count-ne1){throw 'Admitted inherited inventory omits the pre-existing Auto slot.'};Assert-KmcChunk7OwnedNativeDescriptor $existing[0] $descriptor $type}
 Assert-KmcBootstrapInventoryString $Observations.nativeWrite.path (Join-Path $root $leaf)
 Assert-KmcBootstrapInventoryString $Observations.nativeWrite.nativeType $type
 Assert-KmcBootstrapInventoryString $Observations.nativeWrite.nativeName $name
 if($area){Assert-KmcChunk7OwnedAreaSaveIdentity $Request $Observations}
}
# Sprint 1 slot rotation settlement: the selected output was overwritten by ordinary saves. Every
# write after the first is a native replacement commit onto the unchanged leaf: the commit count
# rose by exactly the replacements, the bytes changed each time, the staging leaf is gone, no save
# failed, and the final bytes are the generic receipt the launcher and the cold consumer compare.
function Assert-KmcChunk7OwnedRotationSettlement($Request,$Observations,[string]$Leaf){
 $writes=Get-KmcChunk7SlotRotationWrites $Request.persistenceCase;if($writes-lt2){throw 'Slot rotation requires at least two selected writes.'}
 if($null-eq$Observations.PSObject.Properties['slotRotation']-or$null-eq$Observations.ownedOutputCompletion.PSObject.Properties['rotation']){throw 'Slot rotation producer lacks its rotation receipt.'}
 $type=Get-KmcChunk7PersistenceType $Request.persistenceCase;$b=$Observations.ownedOutputCompletion;$r=$b.rotation;$s=$Observations.slotRotation
 Assert-KmcExactProperties $r @('writes','replacements','commitCount','replacementFailures','failedSaves','landedLeaf','stagingLeaf','sha256ByWrite','finalSha256') 'slot rotation settlement'
 Assert-KmcOrdinaryInteger $r.writes $writes $writes;Assert-KmcOrdinaryInteger $r.replacements ($writes-1) ($writes-1);Assert-KmcOrdinaryInteger $r.commitCount ($writes-1) ($writes-1)
 Assert-KmcOrdinaryInteger $r.replacementFailures 0 0;Assert-KmcOrdinaryInteger $r.failedSaves 0 0;Assert-KmcBootstrapInventoryString $r.landedLeaf $Leaf
 $a=$Observations.ownedOutputAdmission;$stagingNumber=([int]$a.number+1).ToString([Globalization.CultureInfo]::InvariantCulture)
 $staging=if($type-ceq'Manual'){'Manual_'+$stagingNumber+'_'+(Get-KmcChunk7OwnedManualOutputName $Request)+'.zks'}else{$type+'_'+$stagingNumber+'.zks'}
 Assert-KmcBootstrapInventoryString $r.stagingLeaf $staging
 if($r.sha256ByWrite-isnot[Array]-or$r.sha256ByWrite.Count-ne$writes){throw 'Slot rotation recorded a different number of writes than selected.'}
 foreach($h in $r.sha256ByWrite){if($h-isnot[string]-or$h-cnotmatch'^[0-9a-f]{64}$'){throw 'Slot rotation write hash is malformed.'}}
 if(@($r.sha256ByWrite|Select-Object -Unique).Count-ne$writes){throw 'Two slot rotation writes left identical bytes.'}
 Assert-KmcBootstrapInventoryString $r.finalSha256 $r.sha256ByWrite[$writes-1];Assert-KmcBootstrapInventoryString $r.finalSha256 $Observations.nativeWrite.sha256
 Assert-KmcExactProperties $s @('contract','checkpoint','nativeType','selectedWrites','projectedSlotCapacity','overwriteRoute','keyPressSynthesized','replacementSiteInvokedDirectly','commitCountBefore','writes') 'slot rotation'
 Assert-KmcBootstrapInventoryString $s.contract 'sprint1-slot-rotation-v1';Assert-KmcBootstrapInventoryString $s.checkpoint $Request.persistenceCase;Assert-KmcBootstrapInventoryString $s.nativeType $type
 Assert-KmcOrdinaryInteger $s.selectedWrites $writes $writes;Assert-KmcOrdinaryInteger $s.projectedSlotCapacity 1 1;Assert-KmcChunk7Boolean $s.keyPressSynthesized $false;Assert-KmcChunk7Boolean $s.replacementSiteInvokedDirectly $false
 if($s.overwriteRoute-isnot[string]-or($type-ceq'Quick'-and$s.overwriteRoute-cnotlike'Game.MakeQuickSave()*')-or($type-ceq'Manual'-and$s.overwriteRoute-cnotlike'Game.SaveGame(existing Manual descriptor)*')){throw 'Slot rotation overwrite route is not the ordinary handler/menu route.'}
 if($s.writes-isnot[Array]-or$s.writes.Count-ne$writes){throw 'Slot rotation write rows differ from the selected count.'}
 $commitBefore=[int]$s.commitCountBefore
 for($i=0;$i-lt$writes;$i++){$w=$s.writes[$i];Assert-KmcOrdinaryInteger $w.index ($i+1) ($i+1);Assert-KmcBootstrapInventoryString $w.sha256 $r.sha256ByWrite[$i];Assert-KmcBootstrapInventoryString $w.landedLeaf $Leaf
  if($i-eq0){Assert-KmcChunk7Boolean $w.replacement $false;Assert-KmcChunk7Boolean $w.callback $true;Assert-KmcChunk7Boolean $w.commitRecorded $false;Assert-KmcOrdinaryInteger $w.completionSequence 1 1;Assert-KmcOrdinaryInteger $w.commitCount $commitBefore $commitBefore;Assert-KmcOrdinaryInteger $w.nativeWrites 1 1;continue}
  Assert-KmcExactProperties $w @('index','route','replacement','callback','requestedIsExistingSlot','requestedIsListDescriptor','nextSlotIsExisting','nativeSlotCapacity','savedOfCategory','stagingLeaf','landedLeaf','previousSha256','previousLength','commitCountBefore','completionSequenceBefore','replacementFailuresBefore','gameTicks','snapshotCount','completionSequence','commitCountAfter','commitRecorded','committedDestination','path','sha256','length','bytesChanged','stagingAbsent','writtenIsNewDescriptor','requestedDescriptorRetired','nativeWrites','failedSaves','holdsReleased','archiveGameTimeTicks') ('slot rotation write '+($i+1))
  foreach($flag in @('replacement','requestedIsExistingSlot','requestedIsListDescriptor','nextSlotIsExisting','commitRecorded','bytesChanged','stagingAbsent','writtenIsNewDescriptor','requestedDescriptorRetired','holdsReleased')){Assert-KmcChunk7Boolean $w.$flag $true}
  Assert-KmcChunk7Boolean $w.callback $false;Assert-KmcBootstrapInventoryString $w.route $s.overwriteRoute;Assert-KmcBootstrapInventoryString $w.stagingLeaf $staging
  Assert-KmcBootstrapInventoryString $w.previousSha256 $r.sha256ByWrite[$i-1];if($w.sha256-ceq$w.previousSha256){throw 'Slot rotation overwrite left the previous bytes.'}
  Assert-KmcOrdinaryInteger $w.commitCountBefore ($commitBefore+$i-1) ($commitBefore+$i-1);Assert-KmcOrdinaryInteger $w.commitCountAfter ($commitBefore+$i) ($commitBefore+$i)
  Assert-KmcOrdinaryInteger $w.completionSequenceBefore $i $i;Assert-KmcOrdinaryInteger $w.completionSequence ($i+1) ($i+1);Assert-KmcOrdinaryInteger $w.nativeWrites ($i+1) ($i+1)
  # Saved descriptors of the overwritten category before the overwrite: the one Quick slot, or the immutable source Manual plus the new Manual.
  $ofCategory=if($type-ceq'Manual'){2}else{1};Assert-KmcOrdinaryInteger $w.failedSaves 0 0;Assert-KmcOrdinaryInteger $w.replacementFailuresBefore 0 0;Assert-KmcOrdinaryInteger $w.savedOfCategory $ofCategory $ofCategory
  if($type-ceq'Manual'){if($w.nativeSlotCapacity-ne-1){throw 'Manual overwrite reports a slot capacity.'}}elseif($w.nativeSlotCapacity-ne1){throw 'Slot rotation ran outside the disposable one-slot capacity.'}
  if($w.committedDestination-isnot[string]-or[IO.Path]::GetFullPath($w.committedDestination)-cne[IO.Path]::GetFullPath($w.path)-or[IO.Path]::GetFullPath($w.path)-cne[IO.Path]::GetFullPath($Observations.nativeWrite.path)){throw 'Slot rotation commit landed somewhere other than the selected leaf.'}
  if(-not(Test-KmcExactJsonInteger $w.length)-or$w.length-le0-or-not(Test-KmcExactJsonInteger $w.previousLength)-or$w.previousLength-le0){throw 'Slot rotation write lengths are invalid.'}
 }
}
function Assert-KmcChunk7SlotRotationEvidence($Request,$Observations){
 if(-not(Test-KmcChunk7SlotRotationCase $Request.persistenceCase)-or$Request.ownedPairs.case-cne'owner-seed-checkpoint-save'){throw 'Slot rotation evidence belongs only to the owner-seed checkpoint producer.'}
 if($null-eq$Observations.PSObject.Properties['slotRotation']-or$null-eq$Observations.ownedOutputCompletion.PSObject.Properties['rotation']){throw 'Slot rotation producer lacks its rotation receipt.'}
 $writes=Get-KmcChunk7SlotRotationWrites $Request.persistenceCase
 $labels=@($Observations.snapshots|ForEach-Object label);for($i=2;$i-le$writes;$i++){if(@($labels|Where-Object{$_-ceq('slot-rotation-write-'+$i+'-complete')}).Count-ne1){throw 'Slot rotation snapshot for an overwrite is missing.'}}
}
function Assert-KmcChunk7OwnedFinalSaveRoot($Request,[string[]]$Leaves,$Observations){
 Assert-KmcChunk7OwnedPairsDescriptor $Request
 $writes=Get-KmcChunk7OwnedWriteCount $Request;$expected=@($Request.persistenceLoad.fileName)
 if(Test-KmcChunk7LoadRefusal $Request){Assert-KmcChunk7LoadRefusalDescriptor $Request;if($writes-ne0){throw 'Refusal cannot acquire a native output leaf.'};$expected+=$Request.persistenceAlternate.fileName}
 if($writes-gt0){Assert-KmcChunk7OwnedOutputEvidence $Request $Observations;$expected+=Get-KmcChunk7OwnedOutputLeaf $Request $Observations}
 # Two worker requests replace one native target. Its temporary next-number
 # staging archive must be gone, and no other file or directory is admitted.
 if($Leaves.Count-ne$expected.Count-or(@($Leaves|Sort-Object -CaseSensitive)-join'|')-cne(@($expected|Sort-Object -CaseSensitive)-join'|')){throw 'Inherited final save root differs from its exact immutable input and landed output inventory.'}
}

# Owner-seed two-pair exploration evidence. The setup disclosure, every assistance
# item, the SETUP-COMPLETE boundary and the fixture-setup (not acquisition) outcome
# per rider are required exactly; returns the observed roles riderA, mountA, riderB, mountB.
function Get-KmcChunk7OwnerSeedManualDisclosure {'Fixture setup on a disposable run copy of an owner-supplied seed: each Horse was created by the native ordinary Ranger level-up (Hunter''s Bond -> Ranger companion -> KMC Horse) and rider B received only the exact native XP its Ranger 4 eligibility requires. This is not acquisition proof. Setup makes no native write; after SETUP-COMPLETE the only native write is one measured Manual into the run-owned isolated save root, labelled owner-seed-derived with disclosed assistance.'}
function Get-KmcChunk7OwnerSeedPreOwnedManualDisclosure {'Fixture setup on a disposable run copy of an owner-supplied KMC-made seed: rider A''s KMC Horse was taken by the owner in ordinary play with KMC installed and is only verified here (nothing is built, granted or levelled for rider A); rider B''s Horse was created by the native ordinary Ranger level-up (Hunter''s Bond -> Ranger companion -> KMC Horse) after only the exact native XP its Ranger 4 eligibility requires. This is not acquisition proof. Setup makes no native write; after SETUP-COMPLETE the only native write is one measured Manual into the run-owned isolated save root, labelled owner-seed-derived with disclosed assistance.'}
function Get-KmcChunk7OwnerSeedDisclosure {'Fixture setup on a disposable run copy of an owner-supplied seed: each Horse was created by the native ordinary Ranger level-up (Hunter''s Bond -> Ranger companion -> KMC Horse) and rider B received only the exact native XP its Ranger 4 eligibility requires. This is not acquisition proof; the only native writes are the game''s own level-up Autos into the run-owned isolated save root during setup, none after SETUP-COMPLETE.'}
# Stock Kingmaker character XP table (BlueprintRoot.Progression.XPTable, the
# Pathfinder medium advancement track): index = character level, threshold = XP.
# Pinned here; the product emits the native table it used and must match exactly.
function Get-KmcChunk7StockXpTable {@(0,0,2000,5000,9000,15000,23000,35000,51000,75000,105000,155000,220000,315000,445000,635000,890000,1300000,1800000,2550000,3600000)}
function Get-KmcChunk7XpReadyLevel([long]$Experience){$t=Get-KmcChunk7StockXpTable;$level=0;while($level-lt20-and$t[$level+1]-le$Experience){$level++};$level}
function Assert-KmcChunk7OwnerSeedEconomy($Value,[string]$Name,$Selection){
 Assert-KmcExactProperties $Value @('money','itemRows','inventorySha256','characterIds') $Name
 Assert-KmcOrdinaryInteger $Value.money 0 ([long]::MaxValue);Assert-KmcOrdinaryInteger $Value.itemRows 0 100000
 if($Value.inventorySha256-isnot[string]-or$Value.inventorySha256-cnotmatch'^[a-f0-9]{64}$'-or$Value.characterIds-isnot[Array]-or$Value.characterIds.Count-lt1){throw ('Owner-seed '+$Name+' is malformed.')}
 # The digested characters are selected party members and include both riders.
 $ids=@($Value.characterIds);foreach($id in $ids){if($id-isnot[string]-or$id-cnotin@($Selection.partyIds)){throw ('Owner-seed '+$Name+' digests a character outside the selected party.')}}
 if(@($ids|Select-Object -Unique).Count-ne$ids.Count-or$Selection.riderAId-cnotin$ids-or$Selection.riderBId-cnotin$ids){throw ('Owner-seed '+$Name+' must digest both riders exactly once.')}
}
# Disclosure only, never compared: each setup Horse's items read from the Horse itself. No
# minimum count and no pinned blueprint/slot: the native layout (incl. any StartingInventory)
# is not yet observed natively. Each listed item must be held by that Horse.
function Assert-KmcChunk7OwnerSeedHorseItems($Value,[string[]]$HorseIds){
 Assert-KmcExactProperties $Value @('horses','note') 'owner-seed setup Horse item disclosure'
 Assert-KmcBootstrapInventoryString $Value.note 'native Horse body/inventory disclosure; not compared; layout not yet observed natively'
 if($Value.horses-isnot[Array]-or$Value.horses.Count-ne$HorseIds.Count){throw 'Owner-seed setup Horse item disclosure must cover each setup Horse.'}
 for($i=0;$i-lt$HorseIds.Count;$i++){
  $h=$Value.horses[$i];Assert-KmcExactProperties $h @('horseId','sharedCollection','items') 'owner-seed setup Horse items';Assert-KmcBootstrapInventoryString $h.horseId $HorseIds[$i]
  if($h.sharedCollection-isnot[bool]-or$h.items-isnot[Array]-or$h.items.Count-gt256){throw 'Owner-seed setup Horse item disclosure is malformed.'}
  foreach($item in $h.items){
   Assert-KmcExactProperties $item @('blueprint','slot','count','heldBy') 'owner-seed setup Horse item'
   if($item.blueprint-isnot[string]-or[string]::IsNullOrWhiteSpace($item.blueprint)-or$item.slot-isnot[string]-or[string]::IsNullOrWhiteSpace($item.slot)){throw 'Owner-seed setup Horse item identity is malformed.'}
   Assert-KmcOrdinaryInteger $item.count 1 100000;Assert-KmcBootstrapInventoryString $item.heldBy $HorseIds[$i]
  }
 }
}
function Assert-KmcChunk7OwnerSeedWorldSetup($Request,$Observations){
 Assert-KmcChunk7OwnedPairsDescriptor $Request
 if(-not(Test-KmcChunk7OwnedPairsSeedSetup $Request)){throw 'Owner-seed setup evidence belongs only to the owner-seed setup kinds.'}
 $s=$Request.ownedPairs;$o=$Observations;$manual=Test-KmcChunk7OwnedPairsSeedManual $Request
 foreach($key in @('inheritedFixture','inheritedCleanup','acquisition','failurePhase')){if($null-ne$o.PSObject.Properties[$key]){throw ('Owner-seed evidence cannot carry '+$key+'.')}}
 $seed=$o.ownerSeed;Assert-KmcExactProperties $seed @('contract','seedId','seedSha256','riderAId','riderBId','nativeLoadVerifiedByHost','fixtureSetupOnly','acquisitionProof') 'owner-seed identity'
 $seedContract=if($manual){'owner-seed-derived-manual-producer-v1'}else{'owner-seed-two-pair-exploration-v1'}
 foreach($pair in @(@('contract',$seedContract),@('seedId',$s.seedId),@('seedSha256',$s.seedSha256),@('riderAId',$s.riderAId),@('riderBId',$s.riderBId))){Assert-KmcBootstrapInventoryString $seed.($pair[0]) $pair[1]}
 Assert-KmcChunk7Boolean $seed.nativeLoadVerifiedByHost $true;Assert-KmcChunk7Boolean $seed.fixtureSetupOnly $true;Assert-KmcChunk7Boolean $seed.acquisitionProof $false
 $c=$o.capability;Assert-KmcExactProperties $c @('archiveNativeEnabled','nativeWriterSchema','nativePairCapacity','workingSha256','inheritedManualSha256','ownerSeedSha256') 'owner-seed capability'
 Assert-KmcChunk7Boolean $c.archiveNativeEnabled $true;Assert-KmcChunk7WorldCounters $c @('nativeWriterSchema','nativePairCapacity')
 if(-not(Test-KmcChunk7WriterSchema $c.nativeWriterSchema)-or$c.nativePairCapacity-lt2-or$null-ne$c.workingSha256-or$null-ne$c.inheritedManualSha256){throw 'Owner-seed capability differs or claims Working/inherited provenance.'}
 Assert-KmcBootstrapInventoryString $c.ownerSeedSha256 $s.seedSha256
 $u=$o.ownerSeedSetup
 # The mounted6 Manual producer (owner-made KMC seed): rider A's pre-owned Horse is verified, never built; only rider B is built.
 $preOwned=$manual-and(Test-KmcChunk7Mounted6Selection $s)
 $setupFields=@('contract','disclosure','seedId','seedSha256','fixtureSetupOnly','acquisitionProof','producerAncestry','loadedArchiveKind','loadedArchiveCanRestore','riderFacts','nativeLevelUpAutosave','riders','events','setupAutosaves','economyBefore','nativeXpTable','admissionRefusals','eventCount','eventsTruncated','riderBExperience','assistance')
 if($preOwned){$setupFields+=@('ownerMadeEmptyArchive','preOwnedRiderA')}
 Assert-KmcExactProperties $u $setupFields 'owner-seed fixture setup disclosure'
 if($preOwned){
  $m6=Get-KmcChunk7Mounted6Seed;$e=$u.ownerMadeEmptyArchive
  Assert-KmcExactProperties $e @('schemaVersion','campaignId','areaId','pairs','participations','slots','combatPresent','nativeRestorationGrantedByDiagnostic') 'owner-made seed empty archive'
  # Round 19 (R18-F5): the owner-made seed's input format is independent (a schema-3 seed decoded by this build normalizes to its writer);
  # the decoded graph's version is the same process's advertised writer capability.
  $graph=Assert-KmcChunk7NormalizedGraphVersion $e.schemaVersion 'Owner-seed world';if($graph-ne(Assert-KmcChunk7WriterSchema $c.nativeWriterSchema 'Owner-seed writer capability')){throw 'Owner-made seed normalized graph version differs from the same process''s writer capability.'};Assert-KmcBootstrapInventoryString $e.campaignId $Request.persistenceLoad.gameId;Assert-KmcBootstrapInventoryString $e.areaId $Request.persistenceLoad.area
  foreach($key in @('pairs','participations','slots')){Assert-KmcOrdinaryInteger $e.$key 0 0};Assert-KmcChunk7Boolean $e.combatPresent $false;Assert-KmcChunk7Boolean $e.nativeRestorationGrantedByDiagnostic $false
  $q=$u.preOwnedRiderA
  Assert-KmcExactProperties $q @('riderId','horseId','petIsKmcHorse','petReciprocal','petInField','horseFeature','horseRank','characterLevel','rangerLevel','experience','readyLevel','source') 'mounted6 pre-owned rider A'
  Assert-KmcBootstrapInventoryString $q.riderId $m6.riderAId;Assert-KmcBootstrapInventoryString $q.horseId $m6.horseId;Assert-KmcBootstrapInventoryString $q.source 'taken by the owner in ordinary play with KMC installed; verified only'
  foreach($key in @('petIsKmcHorse','petReciprocal','petInField','horseFeature','horseRank')){Assert-KmcChunk7Boolean $q.$key $true}
  foreach($key in @('characterLevel','rangerLevel','experience','readyLevel')){Assert-KmcOrdinaryInteger $q.$key 0 1000000000}
  if($q.rangerLevel-lt4-or$q.rangerLevel-gt$q.characterLevel-or$q.readyLevel-ne(Get-KmcChunk7XpReadyLevel $q.experience)-or$q.readyLevel-lt$q.characterLevel){throw 'Mounted6 rider A is not a consistent Ranger of at least level 4.'}
 }
 $table=Get-KmcChunk7StockXpTable
 if($u.nativeXpTable-isnot[Array]-or$u.nativeXpTable.Count-ne20){throw 'Owner-seed native XP table observation is missing.'}
 for($level=1;$level-le20;$level++){Assert-KmcOrdinaryInteger $u.nativeXpTable[$level-1] $table[$level] $table[$level]}
 Assert-KmcChunk7OwnerSeedEconomy $u.economyBefore 'economy before setup' $s
 Assert-KmcBootstrapInventoryString $u.contract 'owner-seed-fixture-setup-v1';Assert-KmcBootstrapInventoryString $u.disclosure $(if($preOwned){Get-KmcChunk7OwnerSeedPreOwnedManualDisclosure}elseif($manual){Get-KmcChunk7OwnerSeedManualDisclosure}else{Get-KmcChunk7OwnerSeedDisclosure})
 # Every owner seed loads through the Missing path except the owner-made mounted6 seed, whose empty schema-3 archive is checked above.
 Assert-KmcBootstrapInventoryString $u.seedId $s.seedId;Assert-KmcBootstrapInventoryString $u.seedSha256 $s.seedSha256;Assert-KmcBootstrapInventoryString $u.loadedArchiveKind $(if($preOwned){'Current'}else{'Missing'})
 Assert-KmcChunk7Boolean $u.fixtureSetupOnly $true;foreach($key in @('acquisitionProof','producerAncestry','eventsTruncated')){Assert-KmcChunk7Boolean $u.$key $false}
 if($preOwned){if($u.loadedArchiveCanRestore-isnot[bool]){throw 'Owner-made seed archive restorability is not an observed boolean.'}}else{Assert-KmcChunk7Boolean $u.loadedArchiveCanRestore $false}
 if($u.admissionRefusals-isnot[Array]-or$u.admissionRefusals.Count-ne0){throw 'Owner-seed setup recorded an admission refusal.'}
 $a=$u.nativeLevelUpAutosave;Assert-KmcExactProperties $a @('autosaveEnabled','onlyOneSave','autosaveSlots','settingsWritten','case','riderBuilds','expectedWrites','selectedWrites','slotProjectionDuringBuild','mountedPersistenceProof') 'native level-up autosave observation'
 if($a.autosaveEnabled-isnot[bool]){throw 'Native autosave setting must be an observed boolean.'}
 foreach($key in @('onlyOneSave','settingsWritten','mountedPersistenceProof')){Assert-KmcChunk7Boolean $a.$key $false}
 if(-not(Test-KmcChunk7FiniteNumber $a.autosaveSlots)){throw 'Native autosave slot setting must be a finite observation.'}
 # The installed game has no level-up autosave (LevelUpAutoSaveController is never registered):
 # zero setup writes whatever the observed (read-only) autosave setting.
 $builds=if($preOwned){1}else{2};Assert-KmcOrdinaryInteger $a.riderBuilds $builds $builds;$writesExpected=0
 Assert-KmcBootstrapInventoryString $a.case 'no-native-levelup-autosave'
 Assert-KmcOrdinaryInteger $a.expectedWrites $writesExpected $writesExpected;Assert-KmcOrdinaryInteger $a.selectedWrites $writesExpected $writesExpected
 # The Manual producer's one selected write is its measured Manual, never a setup write.
 if(([int]$s.expectedNativeWriteCount-$(if($manual){1}else{0}))-ne$writesExpected){throw 'Selected native write count must be zero: the native game has no level-up autosave.'}
 Assert-KmcChunk7Boolean $a.slotProjectionDuringBuild $false
 $autos=@($u.setupAutosaves);if($u.setupAutosaves-isnot[Array]-or$autos.Count-ne$a.riderBuilds){throw 'Owner-seed setup must observe the absence of a native level-up autosave once per rider build.'}
 for($i=0;$i-lt$autos.Count;$i++){
  $w=$autos[$i];$rid=if($i-eq0-and-not$preOwned){$s.riderAId}else{$s.riderBId}
  Assert-KmcExactProperties $w @('sequence','riderId','case','requested','written','probe') 'owner-seed absent level-up autosave'
  Assert-KmcOrdinaryInteger $w.sequence ($i+1) ($i+1);Assert-KmcBootstrapInventoryString $w.riderId $rid;Assert-KmcBootstrapInventoryString $w.case 'no-native-levelup-autosave'
  Assert-KmcChunk7Boolean $w.requested $false;Assert-KmcChunk7Boolean $w.written $false
  # The probe was installed for the build and observed no completion entry, save request or prepared write.
  $p=$w.probe;if($null-eq$p-or$null-eq$p.PSObject.Properties['installed']-or$null-eq$p.PSObject.Properties['complete']){throw 'Owner-seed level-up probe observation is missing.'}
  Assert-KmcChunk7Boolean $p.installed $true;Assert-KmcChunk7Boolean $p.complete $false
  if($p.errors-isnot[Array]-or@($p.errors).Count-ne0-or$p.events-isnot[Array]-or@($p.events).Count-ne0){throw 'Owner-seed level-up probe recorded an error or a native event.'}
  foreach($key in @('completionEntries','completionExits','saveRequests','preparedWrites')){
   if($null-eq$p.PSObject.Properties[$key]){throw 'Owner-seed level-up probe counter is missing.'}
   if([int]$p.$key-ne0){throw 'A native level-up completion, save request or prepared write was observed during owner-seed setup; the installed game registers no LevelUpAutoSaveController.'}
  }
 }
 if($u.events-isnot[Array]-or$u.events.Count-lt2-or$u.events.Count-gt768){throw 'Owner-seed native build events are missing or unbounded.'};Assert-KmcOrdinaryInteger $u.eventCount $u.events.Count $u.events.Count
 if($u.riderFacts-isnot[Array]-or$u.riderFacts.Count-ne2-or$u.riders-isnot[Array]-or$u.riders.Count-ne2){throw 'Owner-seed setup must disclose exactly two riders.'}
 $party=@($s.partyIds);$horses=@();$roles=@()
 for($i=0;$i-lt2;$i++){
  $role=@('A','B')[$i];$id=if($i-eq0){$s.riderAId}else{$s.riderBId};$f=$u.riderFacts[$i];$r=$u.riders[$i];$pre=$preOwned-and$i-eq0
  Assert-KmcExactProperties $f @('role','riderId','size','originalSize','polymorphed','controllable','petless','characterLevel','rangerLevel','experience','readyLevel','eligibleWithoutAssistance','minimalTargetLevel') 'owner-seed rider facts'
  Assert-KmcBootstrapInventoryString $f.role $role;Assert-KmcBootstrapInventoryString $f.riderId $id;Assert-KmcBootstrapInventoryString $f.size 'Medium';Assert-KmcBootstrapInventoryString $f.originalSize 'Medium'
  Assert-KmcChunk7Boolean $f.polymorphed $false;Assert-KmcChunk7Boolean $f.controllable $true;Assert-KmcChunk7Boolean $f.petless (-not$pre)
  foreach($key in @('characterLevel','rangerLevel','experience','readyLevel','minimalTargetLevel')){Assert-KmcOrdinaryInteger $f.$key 0 1000000000}
  if($f.eligibleWithoutAssistance-isnot[bool]-or$f.eligibleWithoutAssistance-ne(($f.rangerLevel+$f.readyLevel-$f.characterLevel)-ge4)-or$f.minimalTargetLevel-ne($f.characterLevel+4-$f.rangerLevel)){throw 'Owner-seed eligibility arithmetic differs from the ordinary driver rule.'}
  if($i-eq0-and-not$pre-and-not$f.eligibleWithoutAssistance){throw 'Rider A received setup without its own native eligibility.'}
  Assert-KmcExactProperties $r @('role','riderId','before','after','nativeCommits','nativeChoices','nativeAutoLevelupOverrides','horseId','horseBlueprint','horseMasterId','horseFeatureSourceGuid','presentation','acquisitionProof','profileId','rigValidated') 'owner-seed rider setup outcome'
  Assert-KmcBootstrapInventoryString $r.role $role;Assert-KmcBootstrapInventoryString $r.riderId $id;Assert-KmcBootstrapInventoryString $r.horseMasterId $id
  Assert-KmcBootstrapInventoryString $r.horseBlueprint '4016c7db400ab721ff125aef9e65e202';Assert-KmcBootstrapInventoryString $r.profileId 'medium-humanoid-horse-v1'
  Assert-KmcBootstrapInventoryString $r.presentation $(if($pre){'owner-pre-owned'}else{'fixture-setup'});Assert-KmcChunk7Boolean $r.acquisitionProof $false;Assert-KmcChunk7Boolean $r.rigValidated $true
  Assert-KmcOrdinaryGuid $r.horseId
  # The pre-owned Horse is the pinned field member; a built Horse is new and aliases no party actor.
  if($pre){if($r.horseId-cne$m6.horseId-or$r.horseId-cnotin$party){throw 'Mounted6 rider A row does not name its pinned pre-owned Horse in the field.'}}
  elseif($r.horseId-cin$party-or$r.horseId-cin$horses-or$r.horseId-cin@($roles)){throw 'Owner-seed setup Horse aliases a party actor or the other Horse.'}else{$horses+=$r.horseId}
  if($r.horseFeatureSourceGuid-isnot[string]-or$r.horseFeatureSourceGuid-cnotmatch'^[a-f0-9]{32}$'){throw 'Owner-seed Horse feature lacks its native progression source.'}
  foreach($state in @($r.before,$r.after)){Assert-KmcExactProperties $state @('characterLevel','experience','rangerLevel','classes') 'owner-seed rider progression';foreach($key in @('characterLevel','experience','rangerLevel')){Assert-KmcOrdinaryInteger $state.$key 0 1000000000}}
  if($pre){
   # Verified only: zero native commits or choices and an unchanged progression (Ranger 4 or above, pending levels untouched).
   foreach($key in @('nativeCommits','nativeChoices','nativeAutoLevelupOverrides')){Assert-KmcOrdinaryInteger $r.$key 0 0}
   if((ConvertTo-KmcChunk7Canonical $r.before)-cne(ConvertTo-KmcChunk7Canonical $r.after)-or$r.before.characterLevel-ne$f.characterLevel-or$r.before.rangerLevel-ne$f.rangerLevel-or$r.before.rangerLevel-lt4-or$r.before.experience-ne$f.experience-or
      $f.readyLevel-ne(Get-KmcChunk7XpReadyLevel $f.experience)-or$f.characterLevel-ne$q.characterLevel-or$f.rangerLevel-ne$q.rangerLevel-or$f.experience-ne$q.experience){throw 'Mounted6 rider A progression changed or differs from its pre-owned observation.'}
  }else{
  Assert-KmcOrdinaryInteger $r.nativeCommits 1 20;Assert-KmcOrdinaryInteger $r.nativeChoices 1 512;Assert-KmcOrdinaryInteger $r.nativeAutoLevelupOverrides 0 20
  if($r.after.rangerLevel-ne4-or$r.after.characterLevel-ne($r.before.characterLevel+$r.nativeCommits)-or$r.before.characterLevel-ne$f.characterLevel){throw 'Owner-seed rider did not reach exactly Ranger 4 through exactly its native commits.'}
  # Pinned XP table: reported ready levels and the final level follow the stock thresholds; no extra levels.
  if($f.readyLevel-ne(Get-KmcChunk7XpReadyLevel $f.experience)-or$r.after.characterLevel-ne(Get-KmcChunk7XpReadyLevel $r.after.experience)-or$r.after.experience-ne$r.before.experience){throw 'Owner-seed rider levels differ from the stock XP table or exceed the XP-ready level.'}
  }
  $roles+=@($id,$r.horseId)
 }
 $x=$u.riderBExperience;$assist=$s.xpAssistance
 if($null-eq$assist){
  Assert-KmcExactProperties $x @('assisted','experience') 'rider B unassisted experience';Assert-KmcChunk7Boolean $x.assisted $false
  if(-not$u.riderFacts[1].eligibleWithoutAssistance){throw 'Rider B needed assistance that was not selected.'}
 }else{
  Assert-KmcExactProperties $x @('assisted','targetCharacterLevel','before','after','delta','threshold','characterLevelBefore','characterLevelAfter','levelReadyAfter','readyLevelAfter') 'rider B native XP assistance'
  Assert-KmcChunk7Boolean $x.assisted $true;Assert-KmcChunk7Boolean $x.levelReadyAfter $true
  foreach($key in @('before','after','delta','threshold','characterLevelBefore','characterLevelAfter','readyLevelAfter')){Assert-KmcOrdinaryInteger $x.$key 0 1000000000}
  if($u.riderFacts[1].eligibleWithoutAssistance-or$x.targetCharacterLevel-ne$assist.targetCharacterLevel-or$assist.targetCharacterLevel-ne$u.riderFacts[1].minimalTargetLevel-or
     $x.delta-le0-or$x.after-ne($x.before+$x.delta)-or$x.after-ne$x.threshold-or$x.characterLevelAfter-ne$x.characterLevelBefore-or$x.readyLevelAfter-ne$assist.targetCharacterLevel-or
     $x.before-ne$u.riderFacts[1].experience-or$u.riders[1].before.experience-ne$x.after){throw 'Rider B XP assistance exceeds or differs from the exact minimal eligibility it requires.'}
 # Pinned stock XP table: threshold is the target level's value, 'before' lies in the current level's band.
 $target=[int]$assist.targetCharacterLevel;$cl=[int]$x.characterLevelBefore
 # The mounted6 producer's rider B holds pending levels (party XP is shared) short of Ranger 4: its band ends at the target, not at CL+1.
 $bandEnd=if($preOwned){$table[$target]}else{$table[$cl+1]}
 if($cl-lt1-or$cl-ge20-or$x.threshold-ne$table[$target]-or$x.before-lt$table[$cl]-or$x.before-ge$bandEnd-or$x.delta-ne($table[$target]-$x.before)-or
    $x.after-ne$table[$target]-or$u.riders[1].after.characterLevel-ne$target-or$u.riders[1].after.rangerLevel-ne4){throw 'Rider B XP assistance differs from the stock XP table minimum or ends beyond its exact target level.'}
 }
 # Ledger order: A build, [B XP], B build (no native level-up autosave exists).
 $expected=@();$units=@();$riderOf=@()
 foreach($step in @(@('native-ordinary-ranger-levels',$s.riderAId,0),@('native-xp',$s.riderBId,1),@('native-ordinary-ranger-levels',$s.riderBId,1))){
  if($step[0]-ceq'native-xp'-and$null-eq$assist){continue}
  if($preOwned-and$step[2]-eq0){continue}
  $expected+=$step[0];$units+=$step[1];$riderOf+=$step[2]
 }
 $items=@($u.assistance)
 if($u.assistance-isnot[Array]-or$items.Count-ne$expected.Count){throw 'Owner-seed assistance disclosure is incomplete or contains an undeclared setup item.'}
 for($i=0;$i-lt$items.Count;$i++){
  $v=$items[$i];Assert-KmcExactProperties $v @('unitId','kind','nativeApi','before','after','amount','detail') 'owner-seed assistance item'
  Assert-KmcBootstrapInventoryString $v.kind $expected[$i];Assert-KmcBootstrapInventoryString $v.unitId $units[$i]
  if($v.nativeApi-isnot[string]-or[string]::IsNullOrWhiteSpace($v.nativeApi)-or$v.detail-isnot[string]){throw 'Owner-seed assistance must name its native API.'}
  foreach($key in @('before','after','amount')){Assert-KmcOrdinaryInteger $v.$key 0 1000000000}
  if($v.kind-ceq'native-xp'){if($v.nativeApi-cne'Kingmaker.UnitLogic.UnitProgressionData.GainExperience(int, log: false)'-or$v.before-ne$x.before-or$v.after-ne$x.after-or$v.amount-ne$x.delta){throw 'Owner-seed XP assistance item differs from its observation.'}}
  elseif($v.kind-ceq'native-levelup-autosave'){$w=$autos[$riderOf[$i]];if($v.nativeApi-cne'Kingmaker.Controllers.LevelUpAutoSaveController.HandleLevelUpComplete -> Game.SaveGame(Auto) into the run-owned isolated save root'-or$v.before-ne$riderOf[$i]-or$v.after-ne($riderOf[$i]+1)-or$v.amount-ne1-or$v.detail-cne$w.path){throw 'Owner-seed level-up Auto assistance item differs from its observed write.'}}
  else{$row=$u.riders[$riderOf[$i]];if($v.before-ne$row.before.characterLevel-or$v.after-ne$row.after.characterLevel-or$v.amount-ne$row.nativeCommits){throw 'Owner-seed build assistance item differs from its rider outcome.'}}
 }
 $b=$o.setupComplete;$boundaryFields=@('boundary','frame','gameTicks','assistanceCount','setupSeconds','measuredClockRestarted','state','writesAtBoundary','writeScopeClosed','economy','horseItems');if($manual){$boundaryFields+='measuredOutputReservation'}
 Assert-KmcExactProperties $b $boundaryFields 'SETUP-COMPLETE boundary'
 if($manual){
  # The sole measured Manual is reserved, unwritten, at SETUP-COMPLETE.
  $m=$b.measuredOutputReservation;Assert-KmcExactProperties $m @('leaf','nativeName','nativeType','number','reservationCount','unwritten') 'owner-seed measured Manual reservation'
  Assert-KmcBootstrapInventoryString $m.nativeName (Get-KmcChunk7OwnerSeedManualName);Assert-KmcBootstrapInventoryString $m.nativeType 'Manual'
  Assert-KmcOrdinaryInteger $m.number 1 ([int]::MaxValue);Assert-KmcOrdinaryInteger $m.reservationCount 1 1;Assert-KmcChunk7Boolean $m.unwritten $true
  Assert-KmcBootstrapInventoryString $m.leaf ('Manual_'+([int]$m.number).ToString([Globalization.CultureInfo]::InvariantCulture)+'_'+(Get-KmcChunk7OwnerSeedManualName)+'.zks')
 }
 Assert-KmcChunk7OwnerSeedEconomy $b.economy 'economy at SETUP-COMPLETE' $s
 if($b.state-eq$null-or[long]$b.economy.money-ne[long]$b.state.money){throw 'Owner-seed boundary economy money differs from the boundary state.'}
 Assert-KmcChunk7OwnerSeedHorseItems $b.horseItems @($u.riders[0].horseId,$u.riders[1].horseId)
 if((ConvertTo-KmcChunk7Canonical $b.economy)-cne(ConvertTo-KmcChunk7Canonical $u.economyBefore)){throw 'Owner-seed setup changed party money or the party item inventory.'}
 # SETUP-COMPLETE precedes the first measured observation.
 $firstMeasured=@($o.measurements)[0];$firstInput=@($o.inputs)[0]
 if($null-eq$firstMeasured-or$null-eq$firstInput-or[long]$b.frame-gt[long]$firstMeasured.startFrame-or[long]$b.gameTicks-gt[long]$firstInput.resourcesBefore.gameTicks){throw 'SETUP-COMPLETE does not precede the measured phase.'}
 Assert-KmcOrdinaryInteger $b.writesAtBoundary $writesExpected $writesExpected;Assert-KmcChunk7Boolean $b.writeScopeClosed $true
 Assert-KmcBootstrapInventoryString $b.boundary 'SETUP-COMPLETE';Assert-KmcOrdinaryInteger $b.frame 0 ([int]::MaxValue);Assert-KmcOrdinaryInteger $b.gameTicks 0 ([long]::MaxValue);Assert-KmcOrdinaryInteger $b.assistanceCount $items.Count $items.Count
 Assert-KmcChunk7Boolean $b.measuredClockRestarted $true;if(-not(Test-KmcChunk7FiniteNumber $b.setupSeconds)-or$b.setupSeconds-lt0){throw 'Owner-seed setup duration is not a finite observation.'}
 if($b.state-eq$null-or$b.state.pairs-isnot[Array]-or$b.state.pairs.Count-ne2){throw 'SETUP-COMPLETE lacks its captured setup state.'}
 for($i=0;$i-lt2;$i++){$p=$b.state.pairs[$i];if($p.riderId-cne$roles[$i*2]-or$p.petId-cne$roles[$i*2+1]-or$p.petMasterId-cne$roles[$i*2]){throw 'SETUP-COMPLETE state differs from the disclosed setup pairs.'}}
 Assert-KmcChunk7ExactIds @($o.partyBefore) $party
 foreach($id in @($s.riderAId,$s.riderBId)){$row=@($o.partyBefore|Where-Object id -CEQ $id);$petBefore=if($preOwned-and$id-ceq$s.riderAId){$s.mountAId}else{$null}
  if($row.Count-ne1-or$row[0].petId-cne$petBefore){throw 'Owner-seed rider was not petless before setup (or the mounted6 rider A lacked its pre-owned Horse).'}}
 Assert-KmcChunk7ExactIds @($o.partyWithHorse) @($party+$horses)
 for($i=0;$i-lt2;$i++){$rider=@($o.partyWithHorse|Where-Object id -CEQ $roles[$i*2]);$horse=@($o.partyWithHorse|Where-Object id -CEQ $roles[$i*2+1]);if($rider.Count-ne1-or$horse.Count-ne1-or$rider[0].petId-cne$horse[0].id-or$horse[0].masterId-cne$rider[0].id-or$horse[0].blueprint-cne'4016c7db400ab721ff125aef9e65e202'){throw 'Owner-seed setup Horse reciprocity differs.'}}
 return ,@($roles)
}
function Assert-KmcChunk7DoorNotApplicable($Door,$Owners,$Movements){
 # The legacy four-field shape predates the scan rows. It is admitted only for an empty scan
 # (every retained not-applicable artifact scanned zero doors); any observed door requires
 # the deciding rows, so a door too close is never read as no door.
 $legacy=$null-eq$Door.PSObject.Properties['rows']
 # Review 2026-10-31: a turn-based selection records that it required combat usability (requiredCombatUsable true) and its
 # rows carry the native flag; such a scan is not applicable when every eligible door is NotInCombat.
 $combat=$null-ne$Door.PSObject.Properties['requiredCombatUsable']
 Assert-KmcExactProperties $Door $(if($legacy){@('applicable','reason','candidatesScanned','radius')}else{@('applicable','reason','candidatesScanned','radius','mounts','truncated','rows')+$(if($combat){@('requiredCombatUsable')}else{@()})}) 'not-applicable native door'
 if($combat){Assert-KmcChunk7Boolean $Door.requiredCombatUsable $true;if($legacy){throw 'A combat-usability scan requires its rows.'}}
 Assert-KmcChunk7Boolean $Door.applicable $false
 if($Door.reason-isnot[string]-or[string]::IsNullOrWhiteSpace($Door.reason)-or$Door.reason.Length-gt512){throw 'Not-applicable door lacks its observed reason.'}
 Assert-KmcOrdinaryInteger $Door.candidatesScanned 0 100000
 if(-not(Test-KmcChunk7FiniteNumber $Door.radius)-or[double]$Door.radius-ne28.0){throw 'Not-applicable door scan radius differs from the exact probe radius.'}
 if($legacy){if($Door.candidatesScanned-ne0){throw 'A not-applicable door with scanned candidates requires its scan rows.'};return}
 Assert-KmcChunk7Boolean $Door.truncated ($Door.candidatesScanned-gt32)
 # The scan is taken at movement-complete: each mount is its own pair's owner mount, standing
 # where its own native movement ended.
 if($Door.mounts-isnot[Array]-or$Door.mounts.Count-ne2-or@($Owners).Count-ne2-or@($Movements).Count-lt2){throw 'Not-applicable door scan lacks both mounted actor positions.'}
 for($i=0;$i-lt2;$i++){
  $mount=$Door.mounts[$i];$move=$Movements[$i]
  Assert-KmcExactProperties $mount @('id','position') 'not-applicable door mount'
  Assert-KmcOrdinaryGuid $mount.id
  if($mount.id-cne$move.executorId-or@($Owners|Where-Object{Test-KmcChunk7OwnerActorMatch $_.mountId $mount.id}).Count-ne1){throw 'Not-applicable door scan names another mount.'}
  foreach($axis in @('x','y','z')){if(-not(Test-KmcChunk7FiniteNumber $mount.position.$axis)){throw 'Not-applicable door mount position is nonfinite.'}}
  $drift=[Math]::Sqrt([Math]::Pow([double]$mount.position.x-[double]$move.end.x,2)+[Math]::Pow([double]$mount.position.z-[double]$move.end.z,2))
  if($drift-gt0.5){throw 'Not-applicable door scan was not taken where the pair movement ended.'}
 }
 Assert-KmcChunk7NativeDoorRows $Door.rows $Door.mounts ([int]$Door.candidatesScanned) 'not-applicable door scan' -CurrentOnly
 if($combat){if(@($Door.rows|Where-Object{$null-eq$_.PSObject.Properties['notInCombat']}).Count-ne0){throw 'A combat-usability scan row lacks the native flag.'}
  if(@($Door.rows|Where-Object{$_.eligible-and-not$_.notInCombat}).Count-ne0){throw 'A not-applicable combat-usability scan contains a combat-usable qualifying door.'}}
 elseif(@($Door.rows|Where-Object{$_.eligible}).Count-ne0){throw 'A not-applicable door scan contains a qualifying door.'}
}
function Assert-KmcChunk7OwnerSeedCleanup($Cleanup,[bool]$Manual=$false){
 foreach($field in @('pairResidueAbsent','controlsSettled','settingsAndSelectionRestored','nativeProcessesSettled','cleanupCustodySettled','setupCompleted','ownerSeedSetupPetsPreserved','setupStateUnchangedAfterBoundary','setupRetainedInMemoryOnly')){Assert-KmcChunk7Boolean $Cleanup.$field $true}
 foreach($field in @('horseRemoved','inheritedPetsPreserved','nativeProgressionRequiresExternalWorkingRestoration','ordinaryRespecProven')){Assert-KmcChunk7Boolean $Cleanup.$field $false}
 Assert-KmcChunk7Boolean $Cleanup.nativeSaveWritten $Manual
 Assert-KmcOrdinaryInteger $Cleanup.setupMutationsAfterBoundary 0 0
 # Exploration: zero native writes after SETUP-COMPLETE. Manual producer: exactly its one measured
 # Manual. None unauthorized; the owned projection released.
 $after=if($Manual){1}else{0};Assert-KmcOrdinaryInteger $Cleanup.writesAfterBoundary $after $after;Assert-KmcOrdinaryInteger $Cleanup.unauthorizedWrites 0 0;Assert-KmcChunk7Boolean $Cleanup.slotProjectionReleased $true
}
# Runner final-root check for the Manual producer: exactly the immutable seed copy and its one
# fresh owner-seed-derived Manual remain.
function Assert-KmcChunk7OwnerSeedManualFinalSaveRoot($Request,[string[]]$Leaves,[string]$OutputLeaf){
 $all=@($Leaves|Sort-Object -CaseSensitive);$expected=@(@($Request.persistenceLoad.fileName,$OutputLeaf)|Sort-Object -CaseSensitive)
 if(-not(Test-KmcChunk7OwnedPairsSeedManual $Request)-or(Get-KmcChunk7OwnedWriteCount $Request)-ne1-or[string]::IsNullOrEmpty($OutputLeaf)-or$OutputLeaf-ceq$Request.persistenceLoad.fileName-or($all-join'|')-cne($expected-join'|')){throw 'Owner-seed Manual save root must contain only the seed copy and its one fresh owner-seed-derived Manual.'}
}
# Runner final-root check: owner-seed setup makes zero writes (the installed game registers
# no LevelUpAutoSaveController), so only the immutable seed copy may remain: no Auto_1.
function Assert-KmcChunk7OwnerSeedFinalSaveRoot($Request,[string[]]$Leaves){
 $all=@($Leaves);if((Get-KmcChunk7OwnedWriteCount $Request)-ne0-or$all.Count-ne1-or$all[0]-cne$Request.persistenceLoad.fileName){throw 'Owner-seed isolated save root must contain only the seed copy (no Auto_1): the native game has no level-up autosave.'}
}
# Owner-seed-derived Manual producer evidence. The disclosed setup and two native Mounts reuse the
# owner-seed shape; after SETUP-COMPLETE exactly one native Manual was requested, prepared, staged
# by the KMC serialization barrier, written by the worker and completed into the run root. Its read-
# back schema-3 graph must match the live runtime owners, generations, profiles, control slots and
# actor expenditure at the save boundary. Ancestry is owner-seed-derived with disclosed assistance.
function Get-KmcChunk7OwnerSeedManualFields {@('contract','ancestry','disclosedAssistance','assistanceCount','acquisitionProof','ordinaryProducerAncestry','levelUpSave','restorationProof','setupCompletedBeforeSave','setupMutationsAfterBoundary','seedId','seedSha256','seedCopyUnchanged','processId','boundary','hotbar','headerStarting','headerStaged','workerObservedRunning','completionSequence','fieldWorld','twoOwners','arrangement','arrangementAfterSave')}
function Test-KmcChunk7DebtWithinClock($Before,$After,[double]$Elapsed){
 if($Before.Id-cne$After.Id-or$Before.ReactionsRemaining-ne$After.ReactionsRemaining-or$Before.LastSurpriseTicks-ne$After.LastSurpriseTicks){return $false}
 $slack=0.001+$Elapsed*0.1
 foreach($field in @('Standard','Move','Swift','Initiative','Reaction')){$a=[double]$Before.$field;$b=[double]$After.$field;if($b-gt$a+0.001-or$b+$Elapsed+$slack-lt$a){return $false}}
 return $true
}
function Assert-KmcChunk7OwnerSeedManualArchive($Request,$Archive,[string[]]$Roles){
 # PR #70 R13-F2 (round 16): a writer graph (shared versioned field set); the caller binds it to the write's version.
 [void](Assert-KmcChunk7WriterArchive $Archive 'owner-seed Manual native archive')
 $d=$Request.persistenceLoad
 if($Archive.CampaignId-cne$d.gameId-or$Archive.AreaId-cne$d.area-or
    -not(Test-KmcExactJsonInteger $Archive.GameTimeTicks)-or$Archive.GameTimeTicks-lt0-or$Archive.Policy-cne'rider-principal-distinct-native-v1'-or$Archive.RulesId-cne'crpg-transport-v1'-or
    $Archive.Pairs-isnot[Array]-or$Archive.Pairs.Count-ne2-or$Archive.Participations-isnot[Array]-or$Archive.Participations.Count-ne0-or$null-ne$Archive.Combat-or
    $Archive.Slots-isnot[Array]-or$Archive.Slots.Count-ne4){throw 'Owner-seed Manual read-back omitted a pair, invented combat/retained state or changed version/policy/slots.'}
 $owners=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
 for($i=0;$i-lt2;$i++){
  $pair=@($Archive.Pairs|Where-Object{$_.Rider.Id-ceq$Roles[$i*2]});if($pair.Count-ne1){throw 'Owner-seed Manual read-back substituted a rider role.'};$p=$pair[0]
  Assert-KmcExactProperties $p @('PairId','Generation','ProfileId','Rider','Mount') 'owner-seed Manual pair'
  $owner=[Guid]::Empty;if(-not[Guid]::TryParse([string]$p.PairId,[ref]$owner)-or$owner-eq[Guid]::Empty-or-not$owners.Add($owner.ToString('N'))-or-not(Test-KmcExactJsonInteger $p.Generation)-or$p.Generation-le0){throw 'Owner-seed Manual owner identity or generation invalid.'}
  if($p.Mount.Id-cne$Roles[$i*2+1]-or$p.ProfileId-cne'medium-humanoid-horse-v1'){throw 'Owner-seed Manual read-back substituted a mount role or profile.'}
  foreach($actor in @($p.Rider,$p.Mount)){Assert-KmcChunk7PersistenceNativeActor $actor}
 }
 $seen=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
 foreach($slot in $Archive.Slots){
  Assert-KmcExactProperties $slot @('ActorId','Index','Kind') 'owner-seed Manual slot'
  if($slot.ActorId-cnotin@($Roles[0],$Roles[2])-or-not(Test-KmcExactJsonInteger $slot.Index)-or$slot.Index-lt0-or$slot.Index-gt127-or-not(Test-KmcExactJsonInteger $slot.Kind)-or$slot.Kind-cnotin@(2,3)-or-not$seen.Add($slot.ActorId+':'+$slot.Index)){throw 'Owner-seed Manual control slot invalid or duplicated.'}
 }
 foreach($rider in @($Roles[0],$Roles[2])){if((@($Archive.Slots|Where-Object ActorId -CEQ $rider|ForEach-Object{$_.Kind}|Sort-Object)-join',')-cne'2,3'){throw 'Each owner-seed pair must retain its exact two native controls.'}}
}
function Assert-KmcChunk7OwnerSeedManualWorldEvidence($Request,$Observations){
 if(-not(Test-KmcChunk7OwnedPairsSeedManual $Request)){throw 'Owner-seed Manual evidence belongs only to its producer kind.'}
 $o=$Observations;$roles=[string[]](Assert-KmcChunk7OwnerSeedWorldSetup $Request $o);$actors=@($roles);$s=$Request.ownedPairs
 # The mounted6 rider A Horse is already a member of the selected field roster; each actor appears once.
 $original=@(@(@($s.partyIds)+@($roles[1],$roles[3]))|Select-Object -Unique);$preOwnedA=Test-KmcChunk7Mounted6Selection $s
 foreach($snapshot in @($o.snapshots)){foreach($owner in $snapshot.owners){Assert-KmcChunk7WorldCounters $owner @('generation')}}
 # Only the two native Mounts precede the save: no move, door, cycle or matched-pool step.
 foreach($key in @('movements','groundInputs','cycleInputs','cycles')){$step=$o.PSObject.Properties[$key];if($null-eq$step-or$step.Value-isnot[Array]-or@($step.Value).Count-ne0){throw ('Owner-seed Manual producer carries an undeclared '+$key+' step.')}}
 if($null-ne$o.PSObject.Properties['door']){throw 'Owner-seed Manual producer carries an undeclared door step.'}
 $specs=@(@('mount-mammoth',$roles[0],$roles[1],'f053faad986631688defa003cd7bda0e'),@('mount-horse',$roles[2],$roles[3],'f053faad986631688defa003cd7bda0e'))
 $commands=New-Object 'Collections.Generic.HashSet[long]';$shells=New-Object 'Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
 Assert-KmcChunk7InputSequence $o.inputs $specs $actors $commands $shells
 if(@($o.measurements).Count-ne2-or$o.measurements[0].label-cne'unmounted-0'-or$o.measurements[1].label-cne'mounted-1'){throw 'Owner-seed Manual producer measurement windows differ.'}
 $both=@($o.snapshots|Where-Object label -CEQ 'both-mounted');$complete=@($o.snapshots|Where-Object label -CEQ 'native-manual-complete')
 if($both.Count-ne1-or$complete.Count-ne1){throw 'Owner-seed Manual both-mounted or completion window missing.'}
 $owners=@($both[0].owners|Where-Object state -CEQ 'Active')
 if($owners.Count-ne2-or$owners[0].ownerId-ceq$owners[1].ownerId){throw 'Two distinct active native owners required.'}
 Assert-KmcChunk7ExactIds $owners @($roles[0],$roles[2]) 'riderId' -GuidValue;Assert-KmcChunk7ExactIds $owners @($roles[1],$roles[3]) 'mountId' -GuidValue
 foreach($owner in $owners){$same=@($complete[0].owners|Where-Object{(ConvertTo-KmcChunk7PairIdN $_.ownerId)-ceq(ConvertTo-KmcChunk7PairIdN $owner.ownerId)});if($same.Count-ne1-or$same[0].generation-ne$owner.generation-or$same[0].state-cne'Active'-or$same[0].relationshipState-cne'Mounted'){throw 'The native Manual changed live pair ownership or generation.'}}
 $q=$o.saveRequested;Assert-KmcExactProperties $q @('nativeType','nativeName','frame','gameTicks','snapshotCount','nativeSaveAllowed','newSlot','levelUpSave','api') 'owner-seed native Manual request'
 Assert-KmcBootstrapInventoryString $q.nativeType 'Manual';Assert-KmcBootstrapInventoryString $q.nativeName (Get-KmcChunk7OwnerSeedManualName);Assert-KmcOrdinaryInteger $q.snapshotCount 0 0
 foreach($key in @('nativeSaveAllowed','newSlot')){Assert-KmcChunk7Boolean $q.$key $true};Assert-KmcChunk7Boolean $q.levelUpSave $false
 Assert-KmcBootstrapInventoryString $q.api 'Game.SaveGame(SaveManager.CreateNewSave(name))'
 Assert-KmcChunk7OwnedOutputEvidence $Request $o
 $leaf=Get-KmcChunk7OwnedOutputLeaf $Request $o;$w=$o.nativeWrite;$d=$Request.persistenceLoad
 Assert-KmcExactProperties $w @('path','sha256','length','lastWriteTimeUtcTicks','fileName','nativeType','nativeName','gameId','gameName','area','nativeCallback','operation','snapshotCount','readKind','sourceSchema','archive') 'owner-seed native Manual write'
 if($w.sha256-isnot[string]-or$w.sha256-cnotmatch'^[a-f0-9]{64}$'-or$w.sha256-cin@($d.sha256,$s.seedSha256)){throw 'Owner-seed Manual write hash is malformed or aliases the immutable seed.'}
 Assert-KmcOrdinaryInteger $w.length 1 268435456;Assert-KmcOrdinaryInteger $w.lastWriteTimeUtcTicks 1 ([DateTime]::MaxValue.Ticks)
 foreach($pair in @(@('fileName',$leaf),@('gameId',$d.gameId),@('gameName',$d.gameName),@('area',$d.area),@('operation','None'),@('readKind','Current'))){Assert-KmcBootstrapInventoryString $w.($pair[0]) $pair[1]}
 $writer=Assert-KmcChunk7WriterSchema $w.sourceSchema 'Owner-seed Manual writer'
 Assert-KmcChunk7Boolean $w.nativeCallback $true;Assert-KmcOrdinaryInteger $w.snapshotCount 1 1
 Assert-KmcChunk7OwnerSeedManualArchive $Request $w.archive $roles
 if($w.archive.SchemaVersion-ne$writer){throw 'Owner-seed Manual archive differs from its writer schema.'}
 # R16-F5 (round 17): the advertised writer capability is the writer of this record's Manual.
 Assert-KmcChunk7ManualWriterCapability $o.capability $w 'Owner-seed world'
 $m=$o.ownerSeedManual;Assert-KmcExactProperties $m (Get-KmcChunk7OwnerSeedManualFields) 'owner-seed-derived Manual receipt'
 Assert-KmcBootstrapInventoryString $m.contract 'owner-seed-derived-manual-v1';Assert-KmcBootstrapInventoryString $m.ancestry 'owner-seed-derived'
 foreach($key in @('disclosedAssistance','setupCompletedBeforeSave','seedCopyUnchanged')){Assert-KmcChunk7Boolean $m.$key $true}
 foreach($key in @('acquisitionProof','ordinaryProducerAncestry','levelUpSave','restorationProof')){Assert-KmcChunk7Boolean $m.$key $false}
 $items=@($o.ownerSeedSetup.assistance).Count;Assert-KmcOrdinaryInteger $m.assistanceCount $items $items;Assert-KmcOrdinaryInteger $m.setupMutationsAfterBoundary 0 0
 Assert-KmcBootstrapInventoryString $m.seedId $s.seedId;Assert-KmcBootstrapInventoryString $m.seedSha256 $s.seedSha256
 Assert-KmcOrdinaryInteger $m.processId 1 ([int]::MaxValue);Assert-KmcOrdinaryInteger $m.completionSequence 1 1
 if($m.workerObservedRunning-isnot[bool]){throw 'Owner-seed native worker observation must be an observed boolean.'}
 foreach($h in @(@($m.headerStarting,'native-header-starting',0),@($m.headerStaged,'native-header-staged',1))){
  $v=$h[0];Assert-KmcExactProperties $v @('label','frame','requestedIsSelectedDescriptor','preparedIsCopy','preparedLeaf','preparedName','preparedType','preparedPath','snapshots','activeOwners','nativeWrites','serializationBusy') 'owner-seed native Manual header'
  Assert-KmcBootstrapInventoryString $v.label $h[1];Assert-KmcBootstrapInventoryString $v.preparedLeaf $leaf;Assert-KmcBootstrapInventoryString $v.preparedName (Get-KmcChunk7OwnerSeedManualName);Assert-KmcBootstrapInventoryString $v.preparedType 'Manual'
  # The prepared descriptor carries the engine's own spelling, which mixes separators under the engine-shaped isolated root; the written path is canonical. Same file, compared by identity.
  if($v.preparedPath-isnot[string]-or[string]::IsNullOrWhiteSpace($v.preparedPath)){throw 'Bootstrap inventory exact scalar identity differs.'}
  Assert-KmcBootstrapInventoryString ([IO.Path]::GetFullPath($v.preparedPath)) $w.path;Assert-KmcOrdinaryInteger $v.snapshots $h[2] $h[2];Assert-KmcOrdinaryInteger $v.activeOwners 2 2;Assert-KmcOrdinaryInteger $v.nativeWrites 0 1
  foreach($key in @('requestedIsSelectedDescriptor','preparedIsCopy')){Assert-KmcChunk7Boolean $v.$key $true};if($v.serializationBusy-isnot[bool]){throw 'Native header serialization state must be an observed boolean.'}
 }
 # The two pair records correspond to the actual runtime at the save boundary.
 $b=$m.boundary;Assert-KmcExactProperties $b @('label','frame','gameTicks','actorIds','pairs','slots','actors','unrelated','rosterIds','arrangement') 'owner-seed Manual save boundary'
 Assert-KmcBootstrapInventoryString $b.label 'save-boundary';Assert-KmcOrdinaryInteger $b.gameTicks 0 ([long]::MaxValue)
 # The measured save follows SETUP-COMPLETE: frames and game time, not only the setupCompletedBeforeSave flag.
 $setup=$o.setupComplete
 if($null-eq$setup-or[long]$setup.frame-ge[long]$b.frame-or[long]$b.frame-gt[long]$q.frame-or[long]$q.frame-gt[long]$m.headerStarting.frame-or
    [long]$m.headerStarting.frame-gt[long]$m.headerStaged.frame-or[long]$setup.gameTicks-gt[long]$b.gameTicks-or[long]$b.gameTicks-gt[long]$q.gameTicks){throw 'The owner-seed Manual save does not follow SETUP-COMPLETE in frame and game-time order.'}
 if((ConvertTo-KmcChunk7Canonical @($b.actorIds))-cne(ConvertTo-KmcChunk7Canonical @($roles))){throw 'Owner-seed Manual boundary actors differ from the four setup roles.'}
 if(@($b.pairs).Count-ne2){throw 'Owner-seed Manual boundary requires both pair owners.'}
 for($i=0;$i-lt2;$i++){
  $row=$b.pairs[$i];Assert-KmcExactProperties $row @('ownerId','generation','riderId','mountId','profileId','state','relationshipState') 'owner-seed Manual boundary owner'
  $live=@($owners|Where-Object{(ConvertTo-KmcChunk7PairIdN $_.ownerId)-ceq(ConvertTo-KmcChunk7PairIdN $row.ownerId)});$saved=@($w.archive.Pairs|Where-Object{(ConvertTo-KmcChunk7PairIdN $_.PairId)-ceq(ConvertTo-KmcChunk7PairIdN $row.ownerId)})
  if($row.riderId-cne$roles[$i*2]-or$row.mountId-cne$roles[$i*2+1]-or$row.profileId-cne'medium-humanoid-horse-v1'-or$row.state-cne'Active'-or$row.relationshipState-cne'Mounted'-or
     $live.Count-ne1-or$live[0].generation-ne$row.generation-or$saved.Count-ne1-or$saved[0].Generation-ne$row.generation-or$saved[0].Rider.Id-cne$row.riderId-or$saved[0].Mount.Id-cne$row.mountId){throw 'Owner-seed Manual read-back pair records differ from the live runtime owners, generations or actors.'}
 }
 if(@($b.slots).Count-ne4){throw 'Owner-seed Manual boundary requires its four bound controls.'}
 foreach($slot in $b.slots){if(@($w.archive.Slots|Where-Object{$_.ActorId-ceq$slot.actorId-and$_.Index-eq$slot.index-and$_.Kind-eq$slot.kind}).Count-ne1){throw 'Owner-seed Manual read-back slots differ from the bound native hotbar.'}}
 if(@($m.hotbar).Count-ne4){throw 'Owner-seed Manual hotbar binding must disclose its four controls.'}
 foreach($h in $m.hotbar){Assert-KmcExactProperties $h @('actorId','abilityGuid','index','nativeApi','afterSetupComplete') 'owner-seed hotbar binding';Assert-KmcChunk7Boolean $h.afterSetupComplete $true;if(@($b.slots|Where-Object{$_.actorId-ceq$h.actorId-and$_.index-eq$h.index}).Count-ne1){throw 'Owner-seed hotbar binding differs from the captured control slots.'}}
 Assert-KmcChunk7ExactIds @($b.actors) @($roles) 'Id'
 $elapsed=([double]$w.archive.GameTimeTicks-[double]$b.gameTicks)/10000000.0
 if($elapsed-lt0-or$elapsed-gt30){throw 'Owner-seed Manual snapshot escaped its bounded save-boundary window.'}
 foreach($actor in @($w.archive.Pairs|ForEach-Object{$_.Rider;$_.Mount})){$before=@($b.actors|Where-Object Id -CEQ $actor.Id);Assert-KmcChunk7PersistenceNativeActor $before[0];if(-not(Test-KmcChunk7DebtWithinClock $before[0] $actor $elapsed)){throw 'Owner-seed Manual read-back expenditure differs from the live runtime.'}}
 $unrelated=@($original|Where-Object{$_-cnotin$roles});Assert-KmcChunk7ExactIds @($b.unrelated) $unrelated 'actorId'
 foreach($row in $b.unrelated){Assert-KmcExactProperties $row @('actorId','native') 'owner-seed unrelated actor';Assert-KmcChunk7PersistenceNativeActor $row.native;Assert-KmcBootstrapInventoryString $row.native.Id $row.actorId}
 if((ConvertTo-KmcChunk7Canonical @($b.rosterIds|Sort-Object -CaseSensitive))-cne(ConvertTo-KmcChunk7Canonical @($original|Sort-Object -CaseSensitive))){throw 'Owner-seed Manual roster differs from the setup field.'}
 $f=$m.fieldWorld;Assert-KmcExactProperties $f @('gameId','gameName','area','mainActorId','party') 'owner-seed Manual field world'
 foreach($pair in @(@('gameId',$d.gameId),@('gameName',$d.gameName),@('area',$d.area))){Assert-KmcBootstrapInventoryString $f.($pair[0]) $pair[1]}
 if($f.mainActorId-cnotin@($s.partyIds)){throw 'Owner-seed Manual main actor is outside the selected party.'};Assert-KmcChunk7ExactIds @($f.party) $original
 if(@($m.twoOwners).Count-ne2){throw 'Owner-seed Manual requires its two owner rows.'}
 for($i=0;$i-lt2;$i++){
  $r=$m.twoOwners[$i];Assert-KmcExactProperties $r @('actorId','petId','sourceGuid','featureGuid','rank','profileId','presentation','acquisitionProof') 'owner-seed Manual owner'
  if($r.actorId-cne$roles[$i*2]-or$r.petId-cne$roles[$i*2+1]-or$r.sourceGuid-cne$o.ownerSeedSetup.riders[$i].horseFeatureSourceGuid-or$r.profileId-cne'medium-humanoid-horse-v1'-or$r.presentation-cne$(if($preOwnedA-and$i-eq0){'owner-pre-owned'}else{'fixture-setup'})-or
     $r.featureGuid-isnot[string]-or$r.featureGuid-cnotmatch'^[a-f0-9]{32}$'){throw 'Owner-seed Manual owner row differs from its disclosed setup pair.'}
  Assert-KmcOrdinaryInteger $r.rank 1 20;Assert-KmcChunk7Boolean $r.acquisitionProof $false
 }
 if((ConvertTo-KmcChunk7Canonical $m.arrangement)-cne(ConvertTo-KmcChunk7Canonical $m.arrangementAfterSave)-or(ConvertTo-KmcChunk7Canonical $m.arrangement)-cne(ConvertTo-KmcChunk7Canonical $b.arrangement)){throw 'Owner-seed Manual changed native class/XP/money state.'}
 Assert-KmcChunk7ExactIds @($m.arrangement.actors) $original 'actorId'
 $admission=$o.factRemovalAdmission
 foreach($field in @('owners','activePairs','frame','gameTicks')){if(-not(Test-KmcExactJsonInteger $admission.$field)-or$admission.$field-lt0){throw 'Fact-removal admission counter is missing or mistyped.'}}
 if($admission.owners-ne0-or$admission.activePairs-ne0){throw 'Owner-seed Manual cleanup admitted retained ownership.'}
 Assert-KmcChunk7ExactIds $admission.commands @(@($o.inputs)|ForEach-Object{[string]$_.commandObject}) 'commandObject'
 foreach($command in $admission.commands){Assert-KmcChunk7Boolean $command.finished $true;Assert-KmcChunk7Boolean $command.processEnded $true}
 $c=$o.cleanup;Assert-KmcChunk7OwnerSeedCleanup $c $true
 foreach($field in @('combatOrPersistenceProof','thirdUnrelatedActorProven')){Assert-KmcChunk7Boolean $o.$field $false}
 Assert-KmcChunk7ExactIds @($c.partyAfter) $original
 if(($c.selectionBefore-join'|')-cne($c.selectionAfter-join'|')-or$c.pauseBefore-ne$c.pauseAfter-or$c.movementBefore-ne$c.movementAfter-or$c.pairedBefore-ne$c.pairedAfter){throw 'Settings/selection restoration differs.'}
 if(@($c.world.owners|Where-Object state -CNE 'Retired').Count-ne0-or@($c.pairBoundaries).Count-lt2){throw 'World cleanup left retained ownership.'}
 foreach($pair in $c.pairBoundaries){if($pair.state-cne'Unmounted'-or$pair.residueAbsent-ne$true-or$pair.ownerPresent-ne$false){throw 'Pair cleanup incomplete.'}}
}
# Owner-seed-derived cold observation: the separate process compared its restored world with the
# producer runtime it was pinned to (graph, owners/generations, slots, unrelated expenditure).
function Assert-KmcChunk7OwnerSeedDerivedColdObservation($Request,$Observations,$Archive){
 if(-not((Test-KmcChunk7OwnedPairsSeedDerivedLoad $Request)-or(Test-KmcChunk7LoadRefusal $Request))){throw 'Owner-seed-derived cold proof belongs only to its exact consumer or refusal kind.'}
 if($null-eq$Observations.PSObject.Properties['ownerSeedDerivedCold']){throw 'Owner-seed-derived cold load lacks its comparison with the pinned producer runtime.'}
 $c=$Observations.ownerSeedDerivedCold;$s=$Request.ownedPairs
 Assert-KmcExactProperties $c @('contract','ancestry','sourceRunId','sourceArtifactSha256','sourceArchiveSha256','seedSha256','producerProcessId','loadedEqualsProducerReadback','elapsedSeconds','owners','slots','unrelated') 'owner-seed-derived cold proof'
 Assert-KmcBootstrapInventoryString $c.contract 'owner-seed-derived-cold-v1';Assert-KmcBootstrapInventoryString $c.ancestry 'owner-seed-derived'
 foreach($key in @('sourceRunId','sourceArtifactSha256','sourceArchiveSha256','seedSha256')){Assert-KmcBootstrapInventoryString $c.$key $s.$key}
 Assert-KmcOrdinaryInteger $c.producerProcessId 1 ([int]::MaxValue);if($c.producerProcessId-eq$Observations.processId){throw 'A same-process world cannot prove owner-seed-derived cold restoration.'}
 Assert-KmcChunk7Boolean $c.loadedEqualsProducerReadback $true
 if(-not(Test-KmcChunk7FiniteNumber $c.elapsedSeconds)-or$c.elapsedSeconds-lt0){throw 'Owner-seed-derived cold clock observation is invalid.'}
 if(@($c.owners).Count-ne2){throw 'Owner-seed-derived cold proof requires both restored owners.'}
 foreach($pair in $Archive.Pairs){$row=@($c.owners|Where-Object{(ConvertTo-KmcChunk7PairIdN $_.ownerId)-ceq(ConvertTo-KmcChunk7PairIdN $pair.PairId)});if($row.Count-ne1-or$row[0].generation-ne$pair.Generation-or$row[0].riderId-cne$pair.Rider.Id-or$row[0].mountId-cne$pair.Mount.Id){throw 'Restored owner identity or generation differs from the restored archive.'}}
 if(@($c.slots).Count-ne@($Archive.Slots).Count){throw 'Restored control bindings differ from the restored archive.'}
 foreach($slot in $c.slots){if(@($Archive.Slots|Where-Object{$_.ActorId-ceq$slot.actorId-and$_.Index-eq$slot.index-and$_.Kind-eq$slot.kind}).Count-ne1){throw 'Restored control bindings differ from the restored archive.'}}
 $roles=Get-KmcChunk7OwnedPairIds $Request;Assert-KmcChunk7ExactIds @($c.unrelated) @($s.partyIds|Where-Object{$_-cnotin$roles}) 'actorId'
 foreach($row in $c.unrelated){Assert-KmcExactProperties $row @('actorId','before','after') 'owner-seed-derived unrelated actor';Assert-KmcChunk7PersistenceNativeActor $row.before;Assert-KmcChunk7PersistenceNativeActor $row.after
  Assert-KmcBootstrapInventoryString $row.before.Id $row.actorId;if(-not(Test-KmcChunk7DebtWithinClock $row.before $row.after ([double]$c.elapsedSeconds))){throw 'Unrelated native actor expenditure changed across the owner-seed-derived cold load.'}}
}
# Runner post-run comparison with the exact pinned producer receipt.
# These explicitly cross-candidate readers keep the producer pin and compare the
# actual normalized graph. The same writer must still match field for field.
function Assert-KmcChunk7RestoredProducerArchive($Request,$ProducerArtifact,$ProducerArchive,$ProducerWriter,$RestoredArchive,$ConsumerWriter,[string]$Label){
 $sourceVersion=Assert-KmcChunk7WriterArchive $ProducerArchive ($Label+' producer archive')
 $restoredVersion=Assert-KmcChunk7WriterArchive $RestoredArchive ($Label+' restored archive')
 if($sourceVersion-ne(Assert-KmcChunk7WriterSchema $ProducerWriter ($Label+' producer writer'))-or
    $restoredVersion-ne(Assert-KmcChunk7WriterSchema $ConsumerWriter ($Label+' consumer writer'))){throw ($Label+' archive disagrees with its bound writer.')}
 if($sourceVersion-eq$restoredVersion){
  if((ConvertTo-KmcChunk7Canonical $ProducerArchive)-cne(ConvertTo-KmcChunk7Canonical $RestoredArchive)){throw ($Label+' restored graph differs from its producer.')}
  return
 }
 if($ProducerArtifact.commit-isnot[string]-or$ProducerArtifact.commit-cnotmatch'^[a-f0-9]{40}$'-or
    $ProducerArtifact.dllSha256-isnot[string]-or$ProducerArtifact.dllSha256-cnotmatch'^[a-f0-9]{64}$'){throw ($Label+' producer candidate identity is not recorded exactly.')}
 Assert-KmcOrdinaryGuid $ProducerArtifact.dllMvid
 if(($ProducerArtifact.commit-ceq$Request.commit-and$ProducerArtifact.dllSha256-ceq$Request.dllSha256-and$ProducerArtifact.dllMvid-ceq$Request.dllMvid)-or
    $sourceVersion-ne(Get-KmcChunk7PreviousWriterSchema)-or$restoredVersion-ne(Get-KmcChunk7CurrentWriterSchema)){throw ($Label+' requires an exact same-candidate writer or the supported previous-to-current migration.')}
 $codec=Get-KmcChunk7ProductArchiveCodec
 if($codec.writer-ne$restoredVersion){throw ($Label+' target writer does not match the bound codec.')}
 $raw=ConvertTo-Json -InputObject $ProducerArchive -Compress -Depth 100
 $read=$codec.decode.Invoke($null,@([string]$raw))
 if($codec.kind.GetValue($read).ToString()-cne'Current'-or$codec.source.GetValue($read)-ne$sourceVersion){throw ($Label+' producer archive is refused by the current codec.')}
 $normalized=$codec.encode.Invoke($null,@($codec.data.GetValue($read)))|ConvertFrom-Json
 if((ConvertTo-KmcChunk7NumericCanonical $normalized)-cne(ConvertTo-KmcChunk7NumericCanonical $RestoredArchive)){throw ($Label+' restored graph differs from the codec-normalized producer.')}
}

function Assert-KmcChunk7OwnerSeedDerivedColdSource($Request,$ProducerArtifact,$ColdArtifact){
 Assert-KmcChunk7OwnedPairsDescriptor $Request
 if(-not(Test-KmcChunk7OwnedPairsSeedDerivedLoad $Request)){throw 'Owner-seed-derived cold source belongs only to its consumer kind.'}
 $s=$Request.ownedPairs;$p=$ProducerArtifact.observations;$c=$ColdArtifact.observations;$m=$p.ownerSeedManual
 if($Request.persistenceCase-ceq'multi-exploration-three-loads-manual'){
  Assert-KmcChunk7RepeatedWorldObservation $Request $ColdArtifact
  Assert-KmcBootstrapInventoryString $ProducerArtifact.runId $s.sourceRunId;Assert-KmcBootstrapInventoryString $ProducerArtifact.status 'PASS'
  Assert-KmcBootstrapInventoryString $m.ancestry 'owner-seed-derived'
  Assert-KmcBootstrapInventoryString $m.seedId $s.seedId;Assert-KmcBootstrapInventoryString $m.seedSha256 $s.seedSha256
  Assert-KmcBootstrapInventoryString $p.nativeWrite.sha256 $s.sourceArchiveSha256;Assert-KmcBootstrapInventoryString $Request.persistenceLoad.sha256 $s.sourceArchiveSha256
  Assert-KmcOrdinaryInteger $m.processId 1 ([int]::MaxValue)
  if($m.processId-eq$c.processId){throw 'Repeated owner-seed loads substituted the original process.'}
  Assert-KmcChunk7RestoredProducerArchive $Request $ProducerArtifact $p.nativeWrite.archive $p.nativeWrite.sourceSchema $c.loadedArchive $c.nativeSchema 'Repeated owner-seed loads'
  if((ConvertTo-KmcChunk7Canonical $m.arrangement)-cne(ConvertTo-KmcChunk7Canonical $c.inheritedFixture.arrangement)-or(ConvertTo-KmcChunk7Canonical $m.arrangement)-cne(ConvertTo-KmcChunk7Canonical $c.inheritedCleanup.arrangement)){throw 'Repeated owner-seed loads changed the producer class/XP/money arrangement.'}
  if((ConvertTo-KmcChunk7Canonical @($m.fieldWorld.party|ForEach-Object{$_.id}|Sort-Object -CaseSensitive))-cne(ConvertTo-KmcChunk7Canonical @($s.partyIds|Sort-Object -CaseSensitive))){throw 'Repeated owner-seed field roster differs from the original producer field.'}
  return
 }
 foreach($key in @('commit','dllSha256','dllMvid')){Assert-KmcBootstrapInventoryString $ProducerArtifact.$key $Request.$key}
 Assert-KmcBootstrapInventoryString $ProducerArtifact.runId $s.sourceRunId;Assert-KmcBootstrapInventoryString $ProducerArtifact.status 'PASS';Assert-KmcBootstrapInventoryString $ColdArtifact.status 'PASS'
 Assert-KmcBootstrapInventoryString $m.ancestry 'owner-seed-derived';Assert-KmcBootstrapInventoryString $m.seedSha256 $s.seedSha256;Assert-KmcBootstrapInventoryString $m.seedId $s.seedId
 Assert-KmcBootstrapInventoryString $p.nativeWrite.sha256 $s.sourceArchiveSha256;Assert-KmcBootstrapInventoryString $Request.persistenceLoad.sha256 $s.sourceArchiveSha256
 if($m.processId-eq$c.processId-or$c.ownerSeedDerivedCold.producerProcessId-ne$m.processId){throw 'Owner-seed-derived cold proof did not run in a process separate from its producer.'}
 if((ConvertTo-KmcChunk7Canonical $p.nativeWrite.archive)-cne(ConvertTo-KmcChunk7Canonical $c.loadedArchive)){throw 'Cold process did not restore the exact producer read-back graph.'}
 $produced=@($m.boundary.pairs|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.ownerId)+'|'+$_.generation+'|'+$_.riderId+'|'+$_.mountId}|Sort-Object -CaseSensitive)
 $restored=@($c.ownerSeedDerivedCold.owners|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.ownerId)+'|'+$_.generation+'|'+$_.riderId+'|'+$_.mountId}|Sort-Object -CaseSensitive)
 if(($produced-join';')-cne($restored-join';')){throw 'Restored owners or generations differ from the producer runtime.'}
 $producedSlots=@($m.boundary.slots|ForEach-Object{$_.actorId+':'+$_.index+':'+$_.kind}|Sort-Object -CaseSensitive);$restoredSlots=@($c.ownerSeedDerivedCold.slots|ForEach-Object{$_.actorId+':'+$_.index+':'+$_.kind}|Sort-Object -CaseSensitive)
 if(($producedSlots-join';')-cne($restoredSlots-join';')){throw 'Restored control bindings differ from the producer runtime.'}
 foreach($row in $c.ownerSeedDerivedCold.unrelated){$before=@($m.boundary.unrelated|Where-Object actorId -CEQ $row.actorId);if($before.Count-ne1-or(ConvertTo-KmcChunk7Canonical $before[0].native)-cne(ConvertTo-KmcChunk7Canonical $row.before)){throw 'Cold unrelated-actor baseline differs from the producer runtime.'}}
 if(@($c.ownerSeedDerivedCold.unrelated).Count-ne@($m.boundary.unrelated).Count){throw 'Cold unrelated-actor custody differs from the producer runtime.'}
 if((ConvertTo-KmcChunk7Canonical $m.arrangement)-cne(ConvertTo-KmcChunk7Canonical $c.inheritedFixture.arrangement)-or(ConvertTo-KmcChunk7Canonical $m.arrangement)-cne(ConvertTo-KmcChunk7Canonical $c.inheritedCleanup.arrangement)){throw 'Cold process changed the producer class/XP/money arrangement.'}
 if((ConvertTo-KmcChunk7Canonical @($m.fieldWorld.party|ForEach-Object{$_.id}|Sort-Object -CaseSensitive))-cne(ConvertTo-KmcChunk7Canonical @($s.partyIds|Sort-Object -CaseSensitive))){throw 'Consumer field roster differs from the producer field.'}
}
# Distinct post-area Manual: batch54 reminted the owner identities. Its own
# saved boundary is authoritative; the older owner-seed Manual is ancestry only.
function Assert-KmcChunk7ManticoreManualColdObservation($Request,$Observations,$Archive){
 if(-not(Test-KmcChunk7ManticoreManualCold $Request)){throw 'Manticore cold proof requires its exact declared consumer.'}
 if($null-ne$Observations.PSObject.Properties['ownerSeedDerivedCold']){throw 'Manticore cold proof cannot masquerade as the original owner-seed Manual.'}
 $c=$Observations.manticoreManualCold;$s=$Request.ownedPairs
 Assert-KmcExactProperties $c @('contract','ancestry','sourceRunId','sourceArtifactSha256','sourceArchiveSha256','seedSha256','sourceArea','producerProcessId','loadedEqualsProducerReadback','owners','slots','unrelatedActorIds') 'Manticore Manual cold proof'
 Assert-KmcBootstrapInventoryString $c.contract 'manticore-native-manual-cold-v1'
 Assert-KmcBootstrapInventoryString $c.ancestry 'owner-seed-derived'
 foreach($key in @('sourceRunId','sourceArtifactSha256','sourceArchiveSha256','seedSha256','sourceArea')){Assert-KmcBootstrapInventoryString $c.$key $s.$key}
 Assert-KmcOrdinaryInteger $c.producerProcessId 1 ([int]::MaxValue)
 if($c.producerProcessId-eq$Observations.processId){throw 'Manticore cold proof reused the producer process.'}
 Assert-KmcChunk7Boolean $c.loadedEqualsProducerReadback $true
 if(@($c.owners).Count-ne2-or@($c.slots).Count-ne@($Archive.Slots).Count){throw 'Manticore cold owner or slot count differs from the archive.'}
 foreach($pair in $Archive.Pairs){$rows=@($c.owners|Where-Object{(ConvertTo-KmcChunk7PairIdN $_.ownerId)-ceq(ConvertTo-KmcChunk7PairIdN $pair.PairId)})
  if($rows.Count-ne1-or$rows[0].generation-ne$pair.Generation-or$rows[0].riderId-cne$pair.Rider.Id-or$rows[0].mountId-cne$pair.Mount.Id){throw 'Manticore cold owner identity differs from the saved pair.'}}
 foreach($slot in $c.slots){if(@($Archive.Slots|Where-Object{$_.ActorId-ceq$slot.actorId-and$_.Index-eq$slot.index-and$_.Kind-eq$slot.kind}).Count-ne1){throw 'Manticore cold slot differs from its saved graph.'}}
 $savedSlots=@($Archive.Slots|ForEach-Object{$_.ActorId+':'+$_.Index+':'+$_.Kind}|Sort-Object -CaseSensitive)
 $coldSlots=@($c.slots|ForEach-Object{$_.actorId+':'+$_.index+':'+$_.kind}|Sort-Object -CaseSensitive)
 if(($savedSlots-join';')-cne($coldSlots-join';')){throw 'Manticore cold slots omit or duplicate a saved binding.'}
 $roles=Get-KmcChunk7OwnedPairIds $Request
 foreach($id in $c.unrelatedActorIds){Assert-KmcOrdinaryGuid $id}
 Assert-KmcChunk7ExactIds @($c.unrelatedActorIds|ForEach-Object{[pscustomobject]@{id=$_}}) @($s.partyIds|Where-Object{$_-cnotin$roles})
}
function Assert-KmcChunk7ManticoreManualColdSource($Request,$ProducerArtifact,$ColdArtifact){
 Assert-KmcChunk7OwnedPairsDescriptor $Request
 if(-not(Test-KmcChunk7ManticoreManualCold $Request)){throw 'Manticore cold source requires its exact consumer.'}
 $s=$Request.ownedPairs;$p=$ProducerArtifact.observations;$c=$ColdArtifact.observations
 Assert-KmcBootstrapInventoryString $ProducerArtifact.runId $s.sourceRunId
 Assert-KmcBootstrapInventoryString $ProducerArtifact.status 'PASS'
 Assert-KmcBootstrapInventoryString $ProducerArtifact.evidenceKind 'chunk7-persistence-evidence'
 Assert-KmcBootstrapInventoryString $p.checkpoint 'owner-seed-manticore-fixture-manual'
 Assert-KmcBootstrapInventoryString $p.nativeWrite.sha256 $s.sourceArchiveSha256
 Assert-KmcBootstrapInventoryString $p.nativeWrite.archive.AreaId $s.sourceArea
 Assert-KmcBootstrapInventoryString $c.manticoreManualCold.sourceArchiveSha256 $s.sourceArchiveSha256
 Assert-KmcBootstrapInventoryString $Request.persistenceLoad.sha256 $s.sourceArchiveSha256
 if($p.processId-eq$c.processId-or$p.processId-ne$c.manticoreManualCold.producerProcessId){throw 'Manticore cold process did not restore the producer read-back in a separate process.'}
 Assert-KmcChunk7RestoredProducerArchive $Request $ProducerArtifact $p.nativeWrite.archive $p.nativeSchema $c.loadedArchive $c.nativeSchema 'Manticore cold load'
 $after=$p.manticoreFixturePreparation.afterSave
 $produced=@($after.native.owners|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.ownerId)+'|'+$_.generation+'|'+$_.riderId+'|'+$_.mountId}|Sort-Object -CaseSensitive)
 $restored=@($c.manticoreManualCold.owners|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.ownerId)+'|'+$_.generation+'|'+$_.riderId+'|'+$_.mountId}|Sort-Object -CaseSensitive)
 if(($produced-join';')-cne($restored-join';')){throw 'Manticore cold owner identities or generations differ from the actual post-area producer.'}
 $producedSlots=@($after.activeSlots|ForEach-Object{$_.ActorId+':'+$_.Index+':'+$_.Kind}|Sort-Object -CaseSensitive)
 $restoredSlots=@($c.manticoreManualCold.slots|ForEach-Object{$_.actorId+':'+$_.index+':'+$_.kind}|Sort-Object -CaseSensitive)
 if(($producedSlots-join';')-cne($restoredSlots-join';')){throw 'Manticore cold slots differ from the post-area producer.'}
 foreach($key in @('inheritedFixture','inheritedCleanup')){
  if((ConvertTo-KmcChunk7Canonical $after.field.custody.arrangement)-cne(ConvertTo-KmcChunk7Canonical $c.$key.arrangement)){throw 'Manticore cold load changed the post-area native progression arrangement.'}
 }
 if((ConvertTo-KmcChunk7Canonical @($after.field.actors|ForEach-Object{$_.id}|Sort-Object -CaseSensitive))-cne
    (ConvertTo-KmcChunk7Canonical @($c.inheritedFixture.partyIds|Sort-Object -CaseSensitive))){throw 'Manticore cold field roster differs from the producer.'}
}
# Owner-seed-derived combat selection (scenarios 3-5): the producer and seed pins of the cold
# consumer plus the ACCEPTED consumer receipt (checkpointSource*) and, for RT only, the companion.
function Assert-KmcChunk7OwnerSeedDerivedCombatSelection($Request,$Selection,$Checkpoint){
 $s=$Selection;$rt=$s.case-ceq'owner-seed-realtime-core'
 $fields=@('case','sourceRunId','sourceArtifactSha256','sourceArchiveSha256','checkpointSourceRunId','checkpointSourceArtifactSha256','seedId','seedSha256','riderAId','mountAId','riderBId','mountBId','partyIds','baseGameOnly','expectedNativeLoadCount','expectedNativeWriteCount');if($rt){$fields+='companionId'}
 Assert-KmcExactProperties $s $fields 'owner-seed-derived combat selection'
 if($Request.runId-isnot[string]-or$Request.runId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'){throw 'Owner-seed-derived combat run identity is malformed.'}
 foreach($key in @('sourceRunId','checkpointSourceRunId','seedId')){if($s.$key-isnot[string]-or$s.$key-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'){throw 'Owner-seed-derived combat requires exact producer, consumer and seed identities.'}}
 if(@(@($Request.runId,$s.sourceRunId,$s.checkpointSourceRunId,$s.seedId)|Select-Object -Unique).Count-ne4){throw 'Owner-seed-derived combat producer, consumer, seed and run identities must be distinct.'}
 foreach($key in @('sourceArtifactSha256','sourceArchiveSha256','checkpointSourceArtifactSha256','seedSha256')){if($s.$key-isnot[string]-or$s.$key-cnotmatch'^[a-f0-9]{64}$'){throw 'Owner-seed-derived combat requires exact SHA256 pins.'}}
 if(@(@($s.sourceArtifactSha256,$s.sourceArchiveSha256,$s.checkpointSourceArtifactSha256,$s.seedSha256)|Select-Object -Unique).Count-ne4){throw 'Owner-seed-derived combat pins alias one another or the immutable seed.'}
 $ids=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);foreach($key in @('riderAId','mountAId','riderBId','mountBId')){Assert-KmcOrdinaryGuid $s.$key;if(-not$ids.Add($s.$key)){throw 'Inherited role IDs collide.'}}
 if($s.partyIds-isnot[Array]-or$s.partyIds.Count-lt4-or$s.partyIds.Count-gt12){throw 'Complete inherited field roster must be bounded.'}
 $party=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);foreach($id in $s.partyIds){Assert-KmcOrdinaryGuid $id;if(-not$party.Add($id)){throw 'Inherited roster repeats an actor.'}}
 foreach($id in $ids){if(-not$party.Contains($id)){throw 'Inherited roster omits a selected pair role.'}}
 if($rt){Assert-KmcOrdinaryGuid $s.companionId;if(-not$party.Contains($s.companionId)-or$ids.Contains($s.companionId)){throw 'The RT companion must be one unrelated member of the selected party.'}}
 if($null-ne$Checkpoint){throw 'Owner-seed-derived combat selects no persistence checkpoint.'}
 Assert-KmcChunk7Boolean $s.baseGameOnly $true;Assert-KmcOrdinaryInteger $s.expectedNativeLoadCount 1 1;Assert-KmcOrdinaryInteger $s.expectedNativeWriteCount 0 0
}
# Owner-seed checkpoint pair. Producer: source* is the owner-seed Manual producer, checkpointSource*
# the ACCEPTED cold consumer (as derived combat), one load and one write. Consumer: source* keeps the
# Manual producer ancestry, checkpointSource* is the checkpoint producer run and its persistence
# evidence, one load and zero writes. Both select one connected checkpoint.
function Assert-KmcChunk7OwnerSeedCheckpointSelection($Request,$Selection,$Checkpoint){
 $s=$Selection;$save=$s.case-ceq'owner-seed-checkpoint-save';$area=$Checkpoint-ceq'multi-area-autosave'
 $fields=@('case','sourceRunId','sourceArtifactSha256','sourceArchiveSha256','checkpointSourceRunId','checkpointSourceArtifactSha256','seedId','seedSha256','riderAId','mountAId','riderBId','mountBId','partyIds','baseGameOnly','expectedNativeLoadCount','expectedNativeWriteCount');if($area){$fields+='sourceArea';if($s.PSObject.Properties['areaRoute']){$fields+='areaRoute'}}
 $overwrite=$area-and$save-and(Test-KmcChunk7OwnedAreaOverwriteSelection $s);if($overwrite){$fields+=@('existingAutoRunId','existingAutoArtifactSha256','existingAutoSha256')}
 Assert-KmcExactProperties $s $fields 'owner-seed checkpoint selection'
 if($overwrite){
  if($s.existingAutoRunId-isnot[string]-or$s.existingAutoRunId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'-or$s.existingAutoRunId-cin@($Request.runId,$s.sourceRunId,$s.checkpointSourceRunId,$s.seedId)){throw 'The pre-existing Auto slot requires its exact distinct accepted producer run.'}
  foreach($key in @('existingAutoArtifactSha256','existingAutoSha256')){if($s.$key-isnot[string]-or$s.$key-cnotmatch'^[a-f0-9]{64}$'){throw 'The pre-existing Auto slot requires exact SHA256 pins.'}}
  if(@(@($s.existingAutoArtifactSha256,$s.existingAutoSha256,$s.sourceArtifactSha256,$s.sourceArchiveSha256,$s.checkpointSourceArtifactSha256,$s.seedSha256)|Select-Object -Unique).Count-ne6){throw 'The pre-existing Auto slot pins alias one another or the lineage pins.'}
 }
 if($area){
  if($s.PSObject.Properties['areaRoute']){
   Assert-KmcBootstrapInventoryString $s.areaRoute 'manticore-to-spider-v1'
   Assert-KmcBootstrapInventoryString $s.sourceArea '314e8c3b15b896a4f847c85f9250f02b'
   Assert-KmcBootstrapInventoryString $s.sourceArchiveSha256 '86a5ff4bc18852f48388156f627ddebf1c9047ecf69f73a1b4b3b92b231f1b30'
  }else{Assert-KmcBootstrapInventoryString $s.sourceArea 'b10e86516b6437d45a629931c30936fe'}
 }
 if($Request.runId-isnot[string]-or$Request.runId-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'){throw 'Owner-seed checkpoint run identity is malformed.'}
 foreach($key in @('sourceRunId','checkpointSourceRunId','seedId')){if($s.$key-isnot[string]-or$s.$key-cnotmatch'^[A-Za-z0-9][A-Za-z0-9._-]{0,95}$'){throw 'Owner-seed checkpoint requires exact Manual producer, checkpoint parent and seed identities.'}}
 if(@(@($Request.runId,$s.sourceRunId,$s.checkpointSourceRunId,$s.seedId)|Select-Object -Unique).Count-ne4){throw $(if($save){'The owner-seed checkpoint producer requires the exact distinct accepted cold-consumer run.'}else{'The owner-seed checkpoint consumer requires the exact distinct checkpoint producer run.'})}
 foreach($key in @('sourceArtifactSha256','sourceArchiveSha256','checkpointSourceArtifactSha256','seedSha256')){if($s.$key-isnot[string]-or$s.$key-cnotmatch'^[a-f0-9]{64}$'){throw 'Owner-seed checkpoint requires exact SHA256 pins.'}}
 if(@(@($s.sourceArtifactSha256,$s.sourceArchiveSha256,$s.checkpointSourceArtifactSha256,$s.seedSha256)|Select-Object -Unique).Count-ne4){throw 'Owner-seed checkpoint pins alias one another or the immutable seed.'}
 $ids=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);foreach($key in @('riderAId','mountAId','riderBId','mountBId')){Assert-KmcOrdinaryGuid $s.$key;if(-not$ids.Add($s.$key)){throw 'Inherited role IDs collide.'}}
 if($s.partyIds-isnot[Array]-or$s.partyIds.Count-lt4-or$s.partyIds.Count-gt12){throw 'Complete inherited field roster must be bounded.'}
 $party=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);foreach($id in $s.partyIds){Assert-KmcOrdinaryGuid $id;if(-not$party.Add($id)){throw 'Inherited roster repeats an actor.'}}
 foreach($id in $ids){if(-not$party.Contains($id)){throw 'Inherited roster omits a selected pair role.'}}
 if($Checkpoint-isnot[string]-or($Checkpoint-cnotin(Get-KmcChunk7OwnerSeedCheckpoints)-and(-not$save-or$Checkpoint-cnotin(Get-KmcChunk7OwnerSeedSourceOnlyCheckpoints))-and($save-or$Checkpoint-cnotin(Get-KmcChunk7OwnerSeedLoadOnlyCheckpoints)))){throw ('The owner-seed checkpoint pair admits only its connected checkpoints in their exact source or load direction: '+((Get-KmcChunk7OwnerSeedCheckpoints)-join', ')+'.')}
 if($Checkpoint-ceq'owner-seed-manticore-fixture-manual'){Assert-KmcChunk7ManticoreSelection $Request}
 if($Checkpoint-ceq'owner-seed-tomb-door-fixture-manual'){Assert-KmcChunk7TombSelection $Request}
 if($Checkpoint-ceq'owner-seed-thorn-river-door-fixture-manual'){Assert-KmcChunk7ThornRiverSelection $Request}
 $writes=Get-KmcChunk7OwnedWriteCount $Request;Assert-KmcChunk7Boolean $s.baseGameOnly $true;Assert-KmcOrdinaryInteger $s.expectedNativeLoadCount 1 1;Assert-KmcOrdinaryInteger $s.expectedNativeWriteCount $writes $writes
}
function Assert-KmcChunk7OwnerSeedControlFacts($Value,[string[]]$Roles,[bool]$After,$Controls){
 Assert-KmcExactProperties $Value @('contract','rows','totalFacts','activeFacts') 'owner-seed native control facts'
 Assert-KmcBootstrapInventoryString $Value.contract 'owner-seed-control-facts-v1'
 if($Value.rows-isnot[Array]-or$Value.rows.Count-ne20){throw 'Native control facts must observe each of four actors and all five registered control kinds.'}
 $guids=@('f053faad986631688defa003cd7bda0e','3af2b81f4d72bbb30501fa730fcdf36e','27364df661b3c121eabb97a31aa73a83','f88a50d6fdbebbd709c3e323d2f52f5e','d79eaec224a7a832e738eb81baef9d49')
 $seen=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal);$total=0;$active=0
 foreach($row in $Value.rows){
  Assert-KmcExactProperties $row @('actorId','kind','blueprintGuid','totalFacts','activeFacts','facts') 'owner-seed actor control facts'
  if($row.actorId-isnot[string]-or$row.actorId-cnotin$Roles){throw 'Native control fact actor is outside the selected four roles.'}
  Assert-KmcOrdinaryInteger $row.kind 1 5
  if(-not$seen.Add($row.actorId+':'+$row.kind)){throw 'Native actor/control kind is repeated.'}
  Assert-KmcBootstrapInventoryString $row.blueprintGuid $guids[$row.kind-1]
  $expected=if($row.actorId-ceq$Roles[0]-and$row.kind-in@(2,3,4)){1}elseif($row.actorId-ceq$Roles[2]-and$(if($After){$row.kind-eq1}else{$row.kind-in@(2,3,4)})){1}else{0}
  foreach($field in @('totalFacts','activeFacts')){Assert-KmcOrdinaryInteger $row.$field $expected $expected}
  if($row.facts-isnot[Array]-or$row.facts.Count-ne$expected){throw 'Native actor/control fact inventory differs from its required mounted or unmounted role.'}
  foreach($fact in $row.facts){
   Assert-KmcExactProperties $fact @('active','factBlueprintExact','dataPresent','dataBlueprintExact','casterExact','nativeLookupExact') 'owner-seed exact native control fact'
   foreach($field in @('active','factBlueprintExact','dataPresent','dataBlueprintExact','casterExact','nativeLookupExact')){Assert-KmcChunk7Boolean $fact.$field $true}
  }
  $total+=$row.totalFacts;$active+=$row.activeFacts
 }
 foreach($field in @('totalFacts','activeFacts')){Assert-KmcOrdinaryInteger $Value.$field $(if($After){4}else{6}) $(if($After){4}else{6})}
 Assert-KmcChunk7NativeCounters $Controls @('ExactFactCount')
 if($total-ne$Value.totalFacts-or$active-ne$Value.activeFacts-or$total-ne$Controls.ExactFactCount){throw 'Native control fact matrix does not match its aggregate inventory.'}
}
function Assert-KmcChunk7OwnerSeedCheckpointPreparation($Request,$Observations,[string]$SourceCheckpoint=$Request.persistenceCase){
 $o=$Observations;$roles=Get-KmcChunk7OwnedPairIds $Request;$pending=$Request.persistenceCase-ceq'multi-nonselected-mount-unsettled-manual'
 $p=$o.ownerSeedCheckpointPreparation;$fields=@('contract','checkpoint','before','slotsBefore','controlFactsBefore','input','after','slotsAfter','controlFactsAfter');if($pending){$fields+='remountedSecondOwner'}
 Assert-KmcExactProperties $p $fields 'owner-seed native second-owner preparation'
 Assert-KmcBootstrapInventoryString $p.contract 'owner-seed-checkpoint-native-preparation-v1';Assert-KmcBootstrapInventoryString $p.checkpoint $SourceCheckpoint
 if($o.inputs-isnot[Array]-or$o.inputs.Count-ne$(if($pending){2}else{1})-or(ConvertTo-KmcChunk7Canonical $p.input)-cne(ConvertTo-KmcChunk7Canonical $o.inputs[0])){throw 'Native second-owner preparation lacks its exact recorded Dismount input.'}
 $input=$p.input
 foreach($spec in @(@('label','owner-seed-native-dismount-second-pair'),@('casterId',$roles[2]),@('targetId',$roles[2]),@('abilityGuid','3af2b81f4d72bbb30501fa730fcdf36e'),@('selectionAfterInput',$roles[0]))){Assert-KmcBootstrapInventoryString $input.($spec[0]) $spec[1]}
 Assert-KmcChunk7Boolean $input.clicked $true;Assert-KmcChunk7Boolean $input.terminal $true;Assert-KmcOrdinaryInteger $input.nativeCastDelta 1 1;Assert-KmcOrdinaryInteger $input.nativeRefusalDelta 0 0;Assert-KmcOrdinaryInteger $input.generationAtInit 1 ([long]::MaxValue)
 if($input.control-isnot[string]-or[string]::IsNullOrWhiteSpace($input.control)){throw 'Native second-owner Dismount has no exact control identity.'}
 $before=$p.before;$after=$p.after
 Assert-KmcBootstrapInventoryString $before.label 'owner-seed-before-dismount-second-pair';Assert-KmcBootstrapInventoryString $after.label 'owner-seed-after-dismount-second-pair'
 foreach($snapshot in @($before,$after)){
  Assert-KmcChunk7NativeCounters $snapshot @('frame','gameTicks','nativeCastRequests','snapshots','semanticRestores','presentationRestores','nativePostLoads')
  if($snapshot.actors-isnot[Array]-or$snapshot.actors.Count-ne4-or$snapshot.owners-isnot[Array]-or$snapshot.snapshots-ne0-or$snapshot.semanticRestores-ne4-or$snapshot.presentationRestores-ne2-or$snapshot.nativePostLoads-ne4){throw 'Native preparation omitted the restored actors or entered serialization/restoration again.'}
  Assert-KmcChunk7NativeCounters $snapshot.controls @('ManagedHotbarSlotCount','DuplicateFactCount');Assert-KmcChunk7Boolean $snapshot.controls.SerializationSuspended $false
  if($snapshot.controls.DuplicateFactCount-ne0){throw 'Native preparation duplicated owned controls.'}
 }
 Assert-KmcChunk7OwnerSeedControlFacts $p.controlFactsBefore $roles $false $before.controls
 Assert-KmcChunk7OwnerSeedControlFacts $p.controlFactsAfter $roles $true $after.controls
 # ManagedHotbarSlotCount also counts recognized stale UI templates. The exact live
 # bindings below must still contain only A's original two controls; B has Mount only.
 if($before.owners.Count-ne2-or$after.owners.Count-ne1-or$before.controls.ManagedHotbarSlotCount-ne4-or$after.controls.ManagedHotbarSlotCount-notin@(2,4)-or$before.nativeCastRequests-ne0-or$after.nativeCastRequests-ne1-or$after.frame-lt$before.frame){throw 'Native Dismount did not retire exactly the second owner and its controls.'}
 foreach($field in @('secondRiderOwnerAbsent','secondMountOwnerAbsent','secondPairUnmounted','secondPairNoPreparedResidue','secondPairCanRelease','actorsIdle')){Assert-KmcChunk7Boolean $after.$field $true}
 foreach($field in @('unsettledPreparation','unsettledTransition','secondPairCommandsRetained','worldSerializationBusy','saveBusy')){Assert-KmcChunk7Boolean $after.$field $false}
 $elapsed=([double]$after.gameTicks-[double]$before.gameTicks)/10000000.0;if($elapsed-lt0-or$elapsed-gt30){throw 'Native second-owner preparation escaped its bounded native clock.'}
 for($i=0;$i-lt2;$i++){
  $prior=@($before.owners|Where-Object riderId -CEQ $roles[$i*2]);$loaded=@($o.mountedStart.owners|Where-Object riderId -CEQ $roles[$i*2])
  if($prior.Count-ne1-or$loaded.Count-ne1-or$prior[0].ownerId-cne$loaded[0].ownerId-or$prior[0].generation-ne$loaded[0].generation-or$prior[0].mountId-cne$roles[$i*2+1]-or$prior[0].state-cne'Active'){throw 'Native preparation did not begin with the exact two restored owners.'}
  Assert-KmcExactProperties $prior[0] @('ownerId','generation','riderId','mountId','state') 'native preparation owner'
  foreach($spec in @(@('ownerId',$loaded[0].ownerId),@('riderId',$roles[$i*2]),@('mountId',$roles[$i*2+1]),@('state','Active'))){Assert-KmcBootstrapInventoryString $prior[0].($spec[0]) $spec[1]}
  Assert-KmcOrdinaryInteger $prior[0].generation 1 ([long]::MaxValue)
 }
 $a=$before.owners|Where-Object riderId -CEQ $roles[0];$b=$before.owners|Where-Object riderId -CEQ $roles[2]
 if((ConvertTo-KmcChunk7Canonical $after.owners[0])-cne(ConvertTo-KmcChunk7Canonical $a)-or$input.generationAtInit-ne$b.generation){throw 'Native Dismount changed the surviving owner or used another generation.'}
 foreach($id in $roles){
  $prior=@($before.actors|Where-Object{$_.native.Id-ceq$id});$current=@($after.actors|Where-Object{$_.native.Id-ceq$id})
  if($prior.Count-ne1-or$current.Count-ne1){throw 'Native preparation omitted or duplicated an actor.'};$prior=$prior[0];$current=$current[0]
  Assert-KmcChunk7PersistenceNativeActor $prior.native;Assert-KmcChunk7PersistenceNativeActor $current.native
  foreach($v in @($prior,$current)){Assert-KmcChunk7Boolean $v.inCombat $false;if($v.prepared-isnot[bool]){throw 'Native preparation flag is not Boolean.'}}
  if($prior.prepared-ne$current.prepared){throw 'Native Dismount manufactured preparation.'}
  foreach($field in @('Standard','Move','Swift','Initiative','Reaction')){if([double]$current.native.$field-gt[double]$prior.native.$field+0.001-or[double]$current.native.$field+$elapsed*1.1+0.001-lt[double]$prior.native.$field){throw 'Native second-owner Dismount changed actor debt beyond elapsed game time.'}}
  foreach($field in @('ReactionsRemaining','LastSurpriseTicks')){if($current.native.$field-ne$prior.native.$field){throw 'Native Dismount changed native reaction/surprise history.'}}
 }
 $loadedSlots=@($o.mountedStart.slots|ForEach-Object{$_.actorId+':'+$_.index+':'+$_.kind}|Sort-Object -CaseSensitive)
 $beforeSlots=@($p.slotsBefore|ForEach-Object{$_.ActorId+':'+$_.Index+':'+$_.Kind}|Sort-Object -CaseSensitive)
 $afterSlots=@($p.slotsAfter|ForEach-Object{$_.ActorId+':'+$_.Index+':'+$_.Kind}|Sort-Object -CaseSensitive)
 $expectedSlots=@($p.slotsBefore|Where-Object ActorId -CEQ $roles[0]|ForEach-Object{$_.ActorId+':'+$_.Index+':'+$_.Kind}|Sort-Object -CaseSensitive)
 foreach($slot in @($p.slotsBefore)+@($p.slotsAfter)){Assert-KmcExactProperties $slot @('ActorId','Index','Kind') 'native preparation control slot';Assert-KmcOrdinaryGuid $slot.ActorId;Assert-KmcOrdinaryInteger $slot.Index 0 127;Assert-KmcOrdinaryInteger $slot.Kind 2 3}
 if($p.slotsBefore-isnot[Array]-or$p.slotsBefore.Count-ne4-or$p.slotsAfter-isnot[Array]-or$p.slotsAfter.Count-ne2-or($beforeSlots-join';')-cne($loadedSlots-join';')-or($afterSlots-join';')-cne($expectedSlots-join';')){throw 'Native second-owner Dismount changed surviving controls or retained B bindings.'}
 foreach($pair in @(@($input.before,$before),@($input.after,$after))){foreach($field in @('frame','gameTicks','owners','actors','controls','semanticRestores','presentationRestores','nativePostLoads','snapshots','nativeCastRequests','archivePhase')){if((ConvertTo-KmcChunk7Canonical $pair[0].$field)-cne(ConvertTo-KmcChunk7Canonical $pair[1].$field)){throw 'Native preparation snapshots do not match its actual Dismount command boundary.'}}}
 $captured=Get-KmcChunk7OwnerSeedSnapshot $o 'before-native-save';foreach($field in @('owners','actors','controls','nativeCastRequests')){if((ConvertTo-KmcChunk7Canonical $captured.$field)-cne(ConvertTo-KmcChunk7Canonical $after.$field)){throw 'The one-owner before-save boundary differs from settled native preparation.'}}
 if($pending){
  $next=$p.remountedSecondOwner;Assert-KmcExactProperties $next @('ownerId','generation','riderId','mountId') 'native remounted second owner';Assert-KmcOrdinaryInteger $next.generation 1 ([long]::MaxValue)
  Assert-KmcBootstrapInventoryString $next.riderId $roles[2];Assert-KmcBootstrapInventoryString $next.mountId $roles[3]
  if($next.ownerId-isnot[string]-or$next.ownerId-cne(ConvertTo-KmcChunk7PairIdN $next.ownerId)-or$next.ownerId-cin@($a.ownerId,$b.ownerId)-or$next.riderId-cne$roles[2]-or$next.mountId-cne$roles[3]){throw 'Native remount did not acquire one distinct exact second owner.'}
  $mount=$o.inputs[1];foreach($spec in @(@('label','mount-horse'),@('casterId',$roles[2]),@('targetId',$roles[3]),@('abilityGuid','f053faad986631688defa003cd7bda0e'),@('selectionAfterInput',$roles[0]))){Assert-KmcBootstrapInventoryString $mount.($spec[0]) $spec[1]}
  Assert-KmcChunk7Boolean $mount.clicked $true;Assert-KmcChunk7Boolean $mount.terminal $true;Assert-KmcOrdinaryInteger $mount.nativeCastDelta 1 1;Assert-KmcOrdinaryInteger $mount.nativeRefusalDelta 0 0;Assert-KmcOrdinaryInteger $mount.generationAtInit 0 ([long]::MaxValue)
  if($mount.control-isnot[string]-or[string]::IsNullOrWhiteSpace($mount.control)-or$next.generation-ne$mount.generationAtInit+1){throw 'Native remount generation/control differs from its observed command.'}
 }
}
# Owner-seed checkpoint producer start: the restored mounted graph replaces the native Mount inputs
# and new bindings; the producer adopts the restored owners, generations and slots exactly.
function Assert-KmcChunk7OwnerSeedCheckpointStart($Request,$Observations,$Archive){
 if(-not(Test-KmcChunk7OwnedPairsSeedCheckpointSave $Request)){throw 'Restored-start evidence belongs only to the owner-seed checkpoint producer.'}
 $o=$Observations;$s=$Request.ownedPairs;$roles=Get-KmcChunk7OwnedPairIds $Request
 $combat=Test-KmcChunk7OwnerSeedCombatCheckpoint $Request.persistenceCase;$zero=$Request.persistenceCase-ceq'zero-mounted-tb-retained-manual'
 $legacy=$Request.persistenceCase-ceq'legacy-mounted-pending-tb-manual';$pending=$Request.persistenceCase-ceq'multi-nonselected-mount-unsettled-manual';$schema1=$Request.persistenceCase-ceq'owned-schema1-manual';$single=$legacy-or$pending-or$schema1
 $manticore=Test-KmcChunk7ManticoreFixture $Request;$tomb=Test-KmcChunk7TombFixture $Request;$thorn=Test-KmcChunk7ThornRiverFixture $Request;$areaFixture=$manticore-or$tomb-or$thorn
 if(-not$single-and-not$areaFixture-and@($o.inputs).Count-ne0){throw 'The owner-seed checkpoint producer restored its pairs mounted; a native Mount input is not admitted.'}
 if(-not$single-and$null-ne$o.PSObject.Properties['ownerSeedCheckpointPreparation']){throw 'Native second-owner preparation belongs only to its selected source cases.'}
 if($null-eq$o.PSObject.Properties['mountedStart']){throw 'The owner-seed checkpoint producer lacks its restored mounted-start admission.'}
 $m=$o.mountedStart
 Assert-KmcExactProperties $m @('contract','restoredFromColdLoad','nativeMountInputs','newSlotBindings','archivePhase','schemaVersion','semanticRestores','presentationRestores','nativePostLoads','nativeCastRequests','snapshots','profiles','owners','slots','loadedEqualsProducerReadback','producerProcessId','processId','debtRetained','loadedArchive') 'owner-seed checkpoint restored start'
 Assert-KmcBootstrapInventoryString $m.contract 'owner-seed-checkpoint-restored-start-v1';Assert-KmcBootstrapInventoryString $m.archivePhase 'all-pair-presentation-restored'
 foreach($key in @('restoredFromColdLoad','loadedEqualsProducerReadback','debtRetained')){Assert-KmcChunk7Boolean $m.$key $true}
 # R13-F2 (round 18): the restored start records its decoded (normalized) graph version: this build's writer.
 [void](Assert-KmcChunk7NormalizedGraphVersion $m.schemaVersion 'Owner-seed checkpoint restored start');if($m.schemaVersion-ne$o.nativeSchema){throw 'The restored start graph version differs from the producer''s writer schema.'}
 foreach($pair in @(@('nativeMountInputs',0),@('newSlotBindings',0),@('semanticRestores',4),@('presentationRestores',2),@('nativePostLoads',4),@('nativeCastRequests',0),@('snapshots',0))){Assert-KmcOrdinaryInteger $m.($pair[0]) $pair[1] $pair[1]}
 Assert-KmcOrdinaryInteger $m.producerProcessId 1 ([int]::MaxValue);Assert-KmcOrdinaryInteger $m.processId 1 ([int]::MaxValue);if($m.producerProcessId-eq$m.processId-or$m.processId-ne$o.processId){throw 'A same-process world cannot prove the restored mounted start.'}
 if(@($m.profiles).Count-ne2-or@($m.owners).Count-ne2){throw 'The owner-seed checkpoint producer requires both restored pairs.'}
 if($single){Assert-KmcChunk7OwnerSeedCheckpointPreparation $Request $o}
 $seen=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
 for($i=0;$i-lt2;$i++){
  $p=@($m.profiles|Where-Object riderId -CEQ $roles[$i*2]);if($p.Count-ne1-or$p[0].mountId-cne$roles[$i*2+1]-or$p[0].profileId-cne'medium-humanoid-horse-v1'){throw 'A restored pair lost its exact rider, mount or Horse profile.'}
  $w=@($m.owners|Where-Object riderId -CEQ $roles[$i*2]);if($w.Count-ne1-or$w[0].mountId-cne$roles[$i*2+1]){throw 'A restored owner is missing or bound to another actor.'}
  $n=ConvertTo-KmcChunk7PairIdN $w[0].ownerId;if($w[0].ownerId-cne$n-or-not$seen.Add($n)){throw 'Restored owner identity is not one exact archive (N) form.'};Assert-KmcOrdinaryInteger $w[0].generation 1 ([long]::MaxValue)
  # The selected preparation retired B natively; pending Mount acquires a new
  # B owner. All other owners retain their restored identity and generation.
  if($single-and$i-eq1){
   if($legacy-or$schema1){if(@($Archive.Pairs|Where-Object{$_.Rider.Id-ceq$roles[2]-or$_.Mount.Id-ceq$roles[3]}).Count-ne0-or@($Archive.Participations|Where-Object{(ConvertTo-KmcChunk7PairIdN $_.OwnerId)-ceq$n}).Count-ne0){throw 'The legacy source retained the natively released second owner.'};continue}
   $w=@($o.ownerSeedCheckpointPreparation.remountedSecondOwner);$n=$w[0].ownerId
  }
  $comparisonArchive=if($areaFixture-or(Test-KmcChunk7ManticoreReturnArea $Request.ownedPairs)){$m.loadedArchive}else{$Archive}
  $saved=@($comparisonArchive.Pairs|Where-Object{(ConvertTo-KmcChunk7PairIdN $_.PairId)-ceq$n})
  if($combat){
   $archiveOwner=$n
   $row=@($Archive.Participations|Where-Object{(ConvertTo-KmcChunk7PairIdN $_.OwnerId)-ceq$archiveOwner})
   $archiveGeneration=$w[0].generation
   if($row.Count-ne1-or$row[0].Generation-ne$archiveGeneration-or(-not$legacy-and($row[0].State.RiderId-cne$roles[$i*2]-or$row[0].State.MountId-cne$roles[$i*2+1]))-or($legacy-and($null-ne$row[0].State.RiderId-or$null-ne$row[0].State.MountId-or$null-ne$row[0].State.Activation-or$row[0].State.PendingSplitId-cne$roles[1]))){throw 'The written checkpoint changed its exact live or historically migrated owner participation.'}
  }
  if($zero){if($saved.Count-ne0){throw 'The zero-mounted checkpoint kept a mounted pair.'}}
  elseif($saved.Count-ne1-or$saved[0].Generation-ne$w[0].generation-or$saved[0].Rider.Id-cne$roles[$i*2]-or$saved[0].Mount.Id-cne$roles[$i*2+1]){throw 'The written checkpoint changed a restored owner or its original generation.'}
 }
 if($combat-and@($Archive.Participations).Count-ne$(if($legacy){1}else{2})){throw 'The written combat checkpoint lost or invented an owner participation.'}
 if(@($m.slots).Count-ne4){throw 'The owner-seed checkpoint producer requires its four restored controls.'}
 foreach($rider in @($roles[0],$roles[2])){if((@($m.slots|Where-Object actorId -CEQ $rider|ForEach-Object{$_.kind}|Sort-Object)-join',')-cne'2,3'){throw 'A restored pair lost its exact native controls.'}}
 # Native Dismounts release the mounted controls; every other checkpoint keeps the restored bindings.
 if($zero){if(@($Archive.Slots).Count-ne0){throw 'The zero-mounted checkpoint kept a mounted control.'}}else{
 if(@($Archive.Slots).Count-ne$(if($single){2}else{4})){throw 'The written checkpoint changed the restored control bindings.'}
 $comparisonSlots=if($areaFixture-or(Test-KmcChunk7ManticoreReturnArea $Request.ownedPairs)){$m.loadedArchive.Slots}else{$Archive.Slots}
 foreach($slot in @($m.slots|Where-Object{-not$single-or$_.actorId-ceq$roles[0]})){if(@($comparisonSlots|Where-Object{$_.ActorId-ceq$slot.actorId-and$_.Index-eq$slot.index-and$_.Kind-eq$slot.kind}).Count-ne1){throw 'The written checkpoint changed the restored control bindings.'}}}
 # R13-F2 (round 16): the restored start is this build's normalized graph: it carries the producer's writer version.
 $l=$m.loadedArchive;if($null-eq$l-or-not(Test-KmcChunk7WriterSchema $o.nativeSchema)-or$l.SchemaVersion-ne$o.nativeSchema-or@($l.Pairs).Count-ne2-or@($l.Participations).Count-ne0-or$null-ne$l.Combat-or$l.AreaId-cne$Request.persistenceLoad.area-or$l.CampaignId-cne$Request.persistenceLoad.gameId){throw 'The restored start is not the exact two-pair exploration graph of the selected Manual copy.'}
 [void](Get-KmcChunk7OwnerSeedSnapshot $o 'before-native-save')
 $src=$o.ownerSeedCheckpointSource
 Assert-KmcExactProperties $src @('contract','role','ancestry','acquisitionProof','ordinaryProducerAncestry','manualProducerRunId','manualProducerArtifactSha256','manualSha256','acceptedConsumerRunId','acceptedConsumerArtifactSha256','seedId','seedSha256','checkpoint','candidates') 'owner-seed checkpoint source'
 Assert-KmcBootstrapInventoryString $src.contract 'owner-seed-checkpoint-source-v1';Assert-KmcBootstrapInventoryString $src.role 'producer';Assert-KmcBootstrapInventoryString $src.ancestry 'owner-seed-derived'
 Assert-KmcChunk7Boolean $src.acquisitionProof $false;Assert-KmcChunk7Boolean $src.ordinaryProducerAncestry $false;Assert-KmcBootstrapInventoryString $src.checkpoint $Request.persistenceCase
 foreach($pair in @(@('manualProducerRunId','sourceRunId'),@('manualProducerArtifactSha256','sourceArtifactSha256'),@('manualSha256','sourceArchiveSha256'),@('acceptedConsumerRunId','checkpointSourceRunId'),@('acceptedConsumerArtifactSha256','checkpointSourceArtifactSha256'),@('seedId','seedId'),@('seedSha256','seedSha256'))){Assert-KmcBootstrapInventoryString $src.($pair[0]) $s.($pair[1])}
 Assert-KmcChunk7OwnerSeedCandidates $Request $src.candidates
 if($src.candidates.currentWriterSchema-ne$o.nativeSchema){throw 'The recorded current writer differs from the producer''s writer schema.'}
 if($areaFixture){Assert-KmcChunk7ManticoreFixtureObservation $Request $o $Archive}
}
function Get-KmcChunk7OwnerSeedSnapshot($Observations,[string]$Label){$rows=@($Observations.snapshots|Where-Object label -CEQ $Label);if($rows.Count-ne1){throw ('Exact '+$Label+' snapshot is missing or duplicated.')};$rows[0]}
# Both receipts' recorded candidate identities, as derived combat records them.
function Assert-KmcChunk7OwnerSeedCandidates($Request,$Candidates){
 $c=$Candidates;$s=$Request.ownedPairs;Assert-KmcExactProperties $c @('contract','sameCandidate','crossCandidateAllowed','producer','current','consumerRunId','consumerArtifactSha256','manualSchema','currentWriterSchema') 'owner-seed-derived candidate identities'
 Assert-KmcBootstrapInventoryString $c.contract 'owner-seed-derived-candidate-identity-v1';Assert-KmcChunk7Boolean $c.crossCandidateAllowed $true;if($c.sameCandidate-isnot[bool]){throw 'Cross-candidate fact must be an observed boolean.'}
 # R13-F2 (round 16): the Manual's version is its producer's writer; the current writer is this candidate's; one candidate has one writer.
 [void](Assert-KmcChunk7WriterSchema $c.manualSchema 'Owner-seed Manual schema');[void](Assert-KmcChunk7WriterSchema $c.currentWriterSchema 'Owner-seed current writer schema')
 foreach($key in @('commit','dllSha256','dllMvid')){Assert-KmcBootstrapInventoryString $c.current.$key $Request.$key}
 if($c.producer.commit-isnot[string]-or$c.producer.commit-cnotmatch'^[a-f0-9]{40}$'-or$c.producer.dllSha256-isnot[string]-or$c.producer.dllSha256-cnotmatch'^[a-f0-9]{64}$'){throw 'Producer candidate identity is not recorded exactly.'}
 $same=$c.producer.commit-ceq$Request.commit-and$c.producer.dllSha256-ceq$Request.dllSha256-and$c.producer.dllMvid-ceq$Request.dllMvid
 if($same-ne$c.sameCandidate){throw 'The recorded cross-candidate fact differs from the two candidate identities.'}
 if($same-and$c.manualSchema-ne$c.currentWriterSchema){throw 'One candidate recorded two writer schemas.'}
 Assert-KmcBootstrapInventoryString $c.producer.runId $s.sourceRunId;Assert-KmcBootstrapInventoryString $c.consumerRunId $s.checkpointSourceRunId;Assert-KmcBootstrapInventoryString $c.consumerArtifactSha256 $s.checkpointSourceArtifactSha256
}
# The selected checkpoint is a different native write from the inherited Manual.
function Get-KmcChunk7CheckpointProducerWriter($Observations,[string]$Checkpoint){
 $writer=Assert-KmcChunk7WriterSchema $Observations.nativeSchema 'Selected checkpoint producer writer'
 $declared=$Observations.nativeWrite.PSObject.Properties['sourceSchema']
 if((Test-KmcChunk7OwnerSeedCombatCheckpoint $Checkpoint)-or$null-ne$declared){Assert-KmcOrdinaryInteger $Observations.nativeWrite.sourceSchema $writer $writer}
 return $writer
}
function Test-KmcChunk7MigratableCombatCheckpointLoad($Request){
 (Test-KmcChunk7OwnedPairsSeedCheckpointLoad $Request)-and$Request.persistenceCase-cin@('multi-rt-debt-manual','multi-tb-debt-manual','zero-mounted-tb-retained-manual')
}
# Runner post-run comparison of the checkpoint consumer with its producer's OWN recorded read-back
# (never the Manual boundary): the exact written graph, owners, generations and slots, another process.
function Assert-KmcChunk7OwnerSeedCheckpointColdSource($Request,$ProducerArtifact,$ColdArtifact){
 Assert-KmcChunk7OwnedPairsDescriptor $Request
 if(-not(Test-KmcChunk7OwnedPairsSeedCheckpointLoad $Request)){throw 'Owner-seed checkpoint cold source belongs only to its consumer kind.'}
 if(Test-KmcChunk7OwnerSeedCurrentCheckpoint $Request.persistenceCase){Assert-KmcChunk7CurrentMigrationParent $Request $ProducerArtifact $ColdArtifact;return}
 $s=$Request.ownedPairs;$p=$ProducerArtifact.observations;$c=$ColdArtifact.observations
 Assert-KmcBootstrapInventoryString $ProducerArtifact.runId $s.checkpointSourceRunId;Assert-KmcBootstrapInventoryString $ProducerArtifact.status 'PASS';Assert-KmcBootstrapInventoryString $ColdArtifact.status 'PASS'
 Assert-KmcBootstrapInventoryString $p.checkpoint (Get-KmcChunk7PersistenceSourceCase $Request.persistenceCase);Assert-KmcChunk7Boolean $p.cold $false;Assert-KmcChunk7Boolean $c.cold $true
 $src=$p.ownerSeedCheckpointSource;foreach($pair in @(@('manualProducerRunId','sourceRunId'),@('manualProducerArtifactSha256','sourceArtifactSha256'),@('manualSha256','sourceArchiveSha256'),@('seedId','seedId'),@('seedSha256','seedSha256'))){Assert-KmcBootstrapInventoryString $src.($pair[0]) $s.($pair[1])}
 if($Request.persistenceCase-ceq'owned-schema1-resave-manual'){
  Assert-KmcOwnedSchema1Observation $Request $ColdArtifact
  Assert-KmcOrdinaryInteger $p.processId 1 ([int]::MaxValue);if($p.processId-eq$c.processId){throw 'Owner-seed schema-1 cold proof did not run in a process separate from its producer.'}
  Assert-KmcBootstrapInventoryString $c.ownedSchema1.originalNativeArchiveSha256 $p.nativeWrite.sha256
  if((ConvertTo-KmcChunk7Canonical $c.schema1Migration.nativeInputMetadata)-cne(ConvertTo-KmcChunk7Canonical (ConvertTo-KmcOwnedSchema1Metadata $p.nativeWrite.archive $Request))-or(ConvertTo-KmcChunk7Canonical $c.ownedSchema1.sourceField)-cne(ConvertTo-KmcChunk7Canonical $p.ownedSchema1.fields[1])){throw 'Owner-seed historical schema-1 input differs from its native producer graph or full field.'}
  return
 }
 $legacy=$Request.persistenceCase-ceq'legacy-mounted-pending-tb-manual';$control=$Request.persistenceCase-ceq'pending-schema3-control-manual';$pendingOnly=$legacy-or$control
 if($legacy){
  # R13-F2 (round 16): the source is the producer's write (c); the child's migrated graph (b) carries the child's writer.
  $sourceWriter=Assert-KmcChunk7WriterSchema $p.nativeSchema 'Checkpoint producer writer'
  Assert-KmcOwnedSchema2Migration $Request $c;Assert-KmcOrdinaryInteger $p.nativeWrite.sourceSchema $sourceWriter $sourceWriter
  Assert-KmcBootstrapInventoryString $p.nativeSourceContract 'owner-seed-current-pending-source-v1'
  Assert-KmcBootstrapInventoryString $c.schema2Migration.originalNativeArchiveSha256 $p.nativeWrite.sha256
  $projection=ConvertTo-KmcOwnedSchema2Metadata $p.nativeWrite.archive $Request
  if((ConvertTo-KmcChunk7Canonical $projection)-cne(ConvertTo-KmcChunk7Canonical $c.schema2Migration.nativeInputMetadata)){throw 'Historical schema2 input differs from its genuine current producer graph.'}
  $legacyImported=ConvertFrom-KmcOwnedSchema2Metadata $projection $Request (Assert-KmcChunk7WriterSchema $c.nativeSchema 'Schema-2 cold writer')
  if((ConvertTo-KmcChunk7Canonical $legacyImported)-cne(ConvertTo-KmcChunk7Canonical $c.loadedArchive)){throw 'Native schema2 migration changed more than deterministic historical owner custody.'}
 }else{Assert-KmcBootstrapInventoryString $p.nativeWrite.sha256 $Request.persistenceLoad.sha256;Assert-KmcOrdinaryInteger $p.nativeWrite.length $Request.persistenceLoad.length $Request.persistenceLoad.length}
 Assert-KmcOrdinaryInteger $p.processId 1 ([int]::MaxValue);Assert-KmcOrdinaryInteger $c.processId 1 ([int]::MaxValue);if($p.processId-eq$c.processId){throw 'Owner-seed checkpoint cold proof did not run in a process separate from its producer.'}
 if($control-and(ConvertTo-KmcChunk7Canonical $p.nativeWrite.archive)-cne(ConvertTo-KmcChunk7Canonical $c.loadedArchive)){throw 'Cold process did not restore the exact schema-3 control read-back graph.'}
 if(-not$pendingOnly){
  $writer=Get-KmcChunk7CheckpointProducerWriter $p $Request.persistenceCase
  Assert-KmcChunk7RestoredProducerArchive $Request $ProducerArtifact $p.nativeWrite.archive $writer $c.loadedArchive $c.nativeSchema 'Owner-seed checkpoint cold load'
  if(Test-KmcChunk7MigratableCombatCheckpointLoad $Request){
   Assert-KmcOrdinaryInteger $c.loadedSourceSchema $writer $writer
   $proof=$c.PSObject.Properties['checkpointProducer']
   if($null-ne$proof){
    Assert-KmcChunk7CombatColdWriter $Request $c $false
    foreach($key in @('commit','dllSha256','dllMvid')){Assert-KmcBootstrapInventoryString $proof.Value.$key $ProducerArtifact.$key}
    Assert-KmcOrdinaryInteger $proof.Value.processId $p.processId $p.processId
   }elseif($writer-ne$c.nativeSchema){throw 'Historical combat cold load lacks its selected checkpoint producer proof.'}
  }
 }
 $combat=Test-KmcChunk7OwnerSeedCombatCheckpoint $Request.persistenceCase;$zero=$Request.persistenceCase-ceq'zero-mounted-tb-retained-manual'
 $legacy=$Request.persistenceCase-ceq'legacy-mounted-pending-tb-manual'
 if($pendingOnly){Assert-KmcChunk7OwnerSeedCheckpointPreparation $Request $p (Get-KmcChunk7PersistenceSourceCase $Request.persistenceCase);Assert-KmcChunk7CombatArchive $c.loadedArchive $Request}
 if($legacy){Assert-KmcChunk7LegacyPendingMigration $projection $c.loadedArchive}
 if($control){$sourceWriter=Assert-KmcChunk7WriterSchema $p.nativeSchema 'Checkpoint producer writer';Assert-KmcOrdinaryInteger $p.nativeWrite.sourceSchema $sourceWriter $sourceWriter;Assert-KmcOrdinaryInteger $c.nativeSchema $sourceWriter $sourceWriter;Assert-KmcBootstrapInventoryString $p.nativeSourceContract 'owner-seed-current-pending-source-v1';if($null-ne$c.PSObject.Properties['schema2Migration']){throw 'Unconverted schema-3 control cannot claim schema-2 migration.'}}
 # Schema 2 stores no stable owner identity/generation: its explicit adapter
 # derives deterministic custody at generation one. Live preparation preserves
 # A; the cold process must restore this validated migrated graph exactly.
 $produced=@(if($legacy){$legacyImported.Pairs|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.PairId)+'|'+$_.Generation+'|'+$_.Rider.Id+'|'+$_.Mount.Id}}elseif($control){$p.nativeWrite.archive.Pairs|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.PairId)+'|'+$_.Generation+'|'+$_.Rider.Id+'|'+$_.Mount.Id}}else{$p.mountedStart.owners|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.ownerId)+'|'+$_.generation+'|'+$_.riderId+'|'+$_.mountId}})|Sort-Object -CaseSensitive
 $restored=@($c.loadedArchive.Pairs|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.PairId)+'|'+$_.Generation+'|'+$_.Rider.Id+'|'+$_.Mount.Id}|Sort-Object -CaseSensitive)
 # A combat checkpoint restores every owner through its participation; the zero-mounted one has no mounted pair.
 if($combat){
  $participating=@($c.loadedArchive.Participations|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.OwnerId)+'|'+$_.Generation+'|'+$(if($pendingOnly){$s.riderAId}else{$_.State.RiderId})+'|'+$(if($pendingOnly){$s.mountAId}else{$_.State.MountId})}|Sort-Object -CaseSensitive)
  if(($produced-join';')-cne($participating-join';')){throw 'Restored combat participations or generations differ from the checkpoint producer runtime.'}
  if($zero){$restored=$produced;if(@($c.loadedArchive.Pairs).Count-ne0){throw 'The zero-mounted checkpoint restored a mounted pair.'}}
  Assert-KmcChunk7Boolean $p.combatDebtProof $true;Assert-KmcChunk7Boolean $c.combatDebtProof $true
  if($p.combatCheckpoint.targetId-isnot[string]-or$p.combatCheckpoint.targetId-cne$c.combatContinuation.targetId-or$p.combatCheckpoint.targetGroupId-cne$c.combatContinuation.targetGroupId){throw 'Cold combat bound another target than the checkpoint producer saved.'}
 }
 if(($produced-join';')-cne($restored-join';')){throw 'Restored owners or generations differ from the checkpoint producer runtime.'}
 $producedSlots=@(if(-not$zero){$p.mountedStart.slots|Where-Object{-not$pendingOnly-or$_.actorId-ceq$s.riderAId}|ForEach-Object{$_.actorId+':'+$_.index+':'+$_.kind}|Sort-Object -CaseSensitive});$restoredSlots=@($c.loadedArchive.Slots|ForEach-Object{$_.ActorId+':'+$_.Index+':'+$_.Kind}|Sort-Object -CaseSensitive)
 if(($producedSlots-join';')-cne($restoredSlots-join';')){throw 'Restored control bindings differ from the checkpoint producer runtime.'}
 foreach($key in @('partyIds','currentCharacterIds','remoteCapturedIds','arrangement')){if((ConvertTo-KmcChunk7Canonical $p.inheritedCleanup.$key)-cne(ConvertTo-KmcChunk7Canonical $c.inheritedFixture.$key)){throw 'Checkpoint cold source changed full-field ancestry or progression.'}}
 for($i=0;$i-lt2;$i++){foreach($key in @('riderId','mountId','sourceGuid','rank','profileId')){if((ConvertTo-KmcChunk7Canonical $p.inheritedCleanup.pairs[$i].$key)-cne(ConvertTo-KmcChunk7Canonical $c.inheritedFixture.pairs[$i].$key)){throw 'Checkpoint cold source changed inherited role/fact provenance.'}}}
}
# Combat-reader mapping for the derived kinds: the restored mounted start replaces the native
# Mount inputs, the target authorization is the derived-copy basis and the source keeps its
# owner-seed-derived label with both receipts' recorded candidate identities.
function Assert-KmcChunk7OwnerSeedDerivedCombatStart($Request,$Observations){
 if(-not(Test-KmcChunk7OwnedPairsSeedDerivedCombat $Request)){throw 'Mounted-start evidence belongs only to owner-seed-derived combat.'}
 $o=$Observations;$s=$Request.ownedPairs;$roles=Get-KmcChunk7OwnedPairIds $Request
 if(@($o.inputs|Where-Object{$_.label-cin@('mount-a','mount-b')}).Count-ne0){throw 'Owner-seed-derived combat restored its pairs mounted; a native Mount input is not admitted.'}
 if($null-eq$o.PSObject.Properties['mountedStart']){throw 'Owner-seed-derived combat lacks its restored mounted-start admission.'}
 $m=$o.mountedStart
 Assert-KmcExactProperties $m @('contract','restoredFromColdLoad','nativeMountInputs','archivePhase','schemaVersion','semanticRestores','presentationRestores','nativePostLoads','nativeCastRequests','snapshots','profiles','owners','slots','loadedEqualsProducerReadback','producerProcessId','processId','debtRetained','elapsedSeconds','debt','world') 'owner-seed-derived mounted start'
 Assert-KmcBootstrapInventoryString $m.contract 'owner-seed-derived-mounted-start-v1';Assert-KmcBootstrapInventoryString $m.archivePhase 'all-pair-presentation-restored'
 foreach($key in @('restoredFromColdLoad','loadedEqualsProducerReadback','debtRetained')){Assert-KmcChunk7Boolean $m.$key $true}
 [void](Assert-KmcChunk7NormalizedGraphVersion $m.schemaVersion 'Owner-seed derived combat restored start') # R13-F2 (round 18): normalized graph version
 foreach($pair in @(@('nativeMountInputs',0),@('semanticRestores',4),@('presentationRestores',2),@('nativePostLoads',4),@('nativeCastRequests',0),@('snapshots',0))){Assert-KmcOrdinaryInteger $m.($pair[0]) $pair[1] $pair[1]}
 Assert-KmcOrdinaryInteger $m.producerProcessId 1 ([int]::MaxValue);Assert-KmcOrdinaryInteger $m.processId 1 ([int]::MaxValue);if($m.producerProcessId-eq$m.processId){throw 'A same-process world cannot prove the restored mounted start.'}
 if(-not(Test-KmcChunk7FiniteNumber $m.elapsedSeconds)-or$m.elapsedSeconds-lt0){throw 'Mounted-start clock observation is invalid.'}
 if(@($m.profiles).Count-ne2-or@($m.owners).Count-ne2){throw 'Owner-seed-derived combat requires both restored pairs.'}
 $seen=[Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
 for($i=0;$i-lt2;$i++){
  $p=@($m.profiles|Where-Object riderId -CEQ $roles[$i*2]);if($p.Count-ne1-or$p[0].mountId-cne$roles[$i*2+1]-or$p[0].profileId-cne'medium-humanoid-horse-v1'){throw 'A restored pair lost its exact rider, mount or Horse profile.'}
  $w=@($m.owners|Where-Object riderId -CEQ $roles[$i*2]);if($w.Count-ne1-or$w[0].mountId-cne$roles[$i*2+1]){throw 'A restored owner is missing or bound to another actor.'}
  $n=ConvertTo-KmcChunk7PairIdN $w[0].ownerId;if($w[0].ownerId-cne$n-or-not$seen.Add($n)){throw 'Restored owner identity is not one exact archive (N) form.'};Assert-KmcOrdinaryInteger $w[0].generation 1 ([long]::MaxValue)
  # The live world snapshot binds the restored owner (pair-owner record ids in N form) to the actor UniqueIds.
  $live=@($m.world.owners|Where-Object{$_.state-ceq'Active'-and(ConvertTo-KmcChunk7PairIdN $_.id)-ceq$n})
  if($live.Count-ne1-or-not(Test-KmcChunk7OwnerActorMatch $live[0].riderId $roles[$i*2])-or-not(Test-KmcChunk7OwnerActorMatch $live[0].mountId $roles[$i*2+1])-or$live[0].generation-ne$w[0].generation){throw 'Restored owner identity or generation differs from the live registry.'}
 }
 if(@($m.slots).Count-ne4){throw 'Owner-seed-derived combat requires its four restored controls.'}
 foreach($rider in @($roles[0],$roles[2])){if((@($m.slots|Where-Object actorId -CEQ $rider|ForEach-Object{$_.kind}|Sort-Object)-join',')-cne'2,3'){throw 'A restored pair lost its exact native controls.'}}
 if(@($m.debt).Count-ne4){throw 'Restored actor debt must be observed for all four actors.'}
 foreach($row in $m.debt){if($row.actorId-cnotin$roles){throw 'Restored debt names a foreign actor.'};Assert-KmcChunk7PersistenceNativeActor $row.saved;Assert-KmcChunk7PersistenceNativeActor $row.restored
  if(-not(Test-KmcChunk7DebtWithinClock $row.saved $row.restored ([double]$m.elapsedSeconds))){throw 'Restored debt was lost or regranted before combat.'}}
 $src=$o.ownerSeedDerivedSource
 Assert-KmcExactProperties $src @('contract','ancestry','acquisitionProof','ordinaryProducerAncestry','producerRunId','producerArtifactSha256','derivedManualSha256','consumerRunId','consumerArtifactSha256','seedId','seedSha256','candidates') 'owner-seed-derived combat source'
 Assert-KmcBootstrapInventoryString $src.contract 'owner-seed-derived-combat-source-v1';Assert-KmcBootstrapInventoryString $src.ancestry 'owner-seed-derived'
 Assert-KmcChunk7Boolean $src.acquisitionProof $false;Assert-KmcChunk7Boolean $src.ordinaryProducerAncestry $false
 foreach($pair in @(@('producerRunId','sourceRunId'),@('producerArtifactSha256','sourceArtifactSha256'),@('derivedManualSha256','sourceArchiveSha256'),@('consumerRunId','checkpointSourceRunId'),@('consumerArtifactSha256','checkpointSourceArtifactSha256'),@('seedId','seedId'),@('seedSha256','seedSha256'))){Assert-KmcBootstrapInventoryString $src.($pair[0]) $s.($pair[1])}
 Assert-KmcChunk7OwnerSeedCandidates $Request $src.candidates
 Assert-KmcChunk7OwnerSeedTargetAuthorization $Request $o.targetAuthorization
}
# The owner-approved runtime-only stock Mammoth target contract shared by derived combat and the
# owner-seed checkpoint producer's combat checkpoints: the derived-copy basis, never Working.
function Assert-KmcChunk7OwnerSeedTargetAuthorization($Request,$Target){
 $t=$Target;$s=$Request.ownedPairs
 if($null-eq$t){throw 'Owner-seed-derived combat lacks its target authorization.'}
 Assert-KmcExactProperties $t @('contract','basis','ownerApproval','workingSha256','seedSha256','derivedManualSha256','producerRunId','producerArtifactSha256','consumerRunId','consumerArtifactSha256','area','riderPosition','position','placementValidated') 'owner-seed-derived target authorization'
 Assert-KmcBootstrapInventoryString $t.contract 'chunk7-combat-target-authorization-v1';Assert-KmcBootstrapInventoryString $t.basis 'owner-seed-derived-disposable-copy'
 if($t.ownerApproval-isnot[string]-or-not$t.ownerApproval.StartsWith('docs/CHUNK7-OWNER-DIRECTIVES-2026-10-16.md',[StringComparison]::Ordinal)-or$null-ne$t.workingSha256){throw 'Derived target authorization must cite the owner approval and never the Working identity.'}
 foreach($pair in @(@('seedSha256','seedSha256'),@('derivedManualSha256','sourceArchiveSha256'),@('producerRunId','sourceRunId'),@('producerArtifactSha256','sourceArtifactSha256'),@('consumerRunId','checkpointSourceRunId'),@('consumerArtifactSha256','checkpointSourceArtifactSha256'))){Assert-KmcBootstrapInventoryString $t.($pair[0]) $s.($pair[1])}
 Assert-KmcBootstrapInventoryString $t.area $Request.persistenceLoad.area;Assert-KmcChunk7Boolean $t.placementValidated $true
}
# F2 r09: a pair actor already engaging the diagnostic target makes the native engagement-controller attack of
# opportunity when the target provokes inside a window. Derived independently of the producer, strictly: one closed stock
# UnitAttackOfOpportunity (Free) per identity with exactly admission-before, admission-after, cost-before, cost-after of
# one pair actor and no other row, aimed at the provoker, entered only through Run < UnitCombatState.AttackOfOpportunity <
# UnitCombatEngagementController (Tick, no KingmakerMountedCombat frame), finished, one reaction spent (n -> n-1, n >= 1),
# no Standard/Move/Swift rise, in no pair command slot.
# The actor must already engage the target in the window's before snapshot; the capped caller chain must reach Kingmaker.Runner.Update.
function Get-KmcChunk7NativeOpportunityAttacks($Window,[string[]]$PairIds,[string]$Provoker,$Slotted,[string[]]$EngagedBefore){
 $found=[Collections.Generic.List[object]]::new();$sequences=[Collections.Generic.HashSet[long]]::new()
 $type='Kingmaker.UnitLogic.Commands.UnitAttackOfOpportunity';$shape='admission-before|admission-after|cost-before|cost-after'
 foreach($group in @($Window|Where-Object{($_.command-is[long]-or$_.command-is[int])-and$_.commandType-ceq$type}|Group-Object{[long]$_.command})){
  $identity=[long]$group.Name;$rows=@($Window|Where-Object{($_.command-is[long]-or$_.command-is[int])-and[long]$_.command-eq$identity}|Sort-Object sequence);$actor=[string]$rows[0].state.actor
  if($rows.Count-ne4-or(@($rows|ForEach-Object boundary)-join'|')-cne$shape-or$actor-cnotin$PairIds-or$identity-in$Slotted-or$actor-cnotin@($EngagedBefore)){continue}
  $ok=$true
  foreach($row in $rows){if([string]$row.state.actor-cne$actor-or$row.commandType-cne$type-or$row.actionType-cne'Free'-or$row.commandTarget-cne$Provoker){$ok=$false}}
  $detail=[string]$rows[0].detail
  if(-not$detail.StartsWith('callers=',[StringComparison]::Ordinal)-or$detail.Contains('KingmakerMountedCombat')){$ok=$false}else{
   $frames=$detail.Substring(8)-split' < '
   if($frames.Count-lt3-or$frames[-1]-cne'Kingmaker.Runner.Update'-or-not$frames[0].Contains('Kingmaker.UnitLogic.Commands.UnitCommands.Run')-or-not$frames[1].Contains('Kingmaker.Controllers.Combat.UnitCombatState.AttackOfOpportunity')-or
      -not$frames[2].StartsWith('Kingmaker.Controllers.Combat.UnitCombatEngagementController',[StringComparison]::Ordinal)-or$frames-cnotcontains'Kingmaker.Controllers.Combat.UnitCombatEngagementController.Tick'){$ok=$false}}
  foreach($row in @($rows|Select-Object -Skip 1)){if($row.commandActor-cne$actor){$ok=$false}}
  foreach($row in @($rows|Select-Object -Skip 2)){if($row.started-ne$true-or$row.acted-ne$true-or$row.finished-ne$true-or$row.result-cne'Success'){$ok=$false}}
  $n=$rows[0].state.reactions;if(-not(Test-KmcExactJsonInteger $n)-or$n-lt1){$ok=$false}
  else{foreach($row in @($rows|Select-Object -Skip 2)){if($row.state.reactions-ne$n-1){$ok=$false}}
   foreach($row in $rows){foreach($f in @('standard','move','swift')){if([double]$row.state.$f-gt[double]$rows[0].state.$f+0.001){$ok=$false}}}}
  if(-not$ok){continue}
  foreach($row in $rows){[void]$sequences.Add([long]$row.sequence)}
  $found.Add([pscustomobject][ordered]@{actorId=$actor;command=$identity;provokerId=$Provoker;sequences=@($rows|ForEach-Object{[long]$_.sequence});reactionsBefore=[long]$n;reactionsAfter=[long]$n-1;costGameTicks=$rows[3].gameTicks;costReactionCooldown=$rows[3].state.reactionCooldown})}
 [pscustomobject]@{attacks=@($found);sequences=$sequences}
}
# Native RT contract: AttackOfOpportunity sets Cooldown.AttackOfOpportunity 5.4 s on first use; UnitCombatCooldownsController ticks it
# by game time and restores AttackOfOpportunityCount at zero. Restoration is admitted only after the cooldown recorded at the last
# attack fully elapsed by the after snapshot (0.1 s slack) and with no prepare or clear of the actor in the window.
# With no new attack, require the carried cooldown and unchanged native capacity in both snapshots.
function Test-KmcChunk7PreWindowReactionRenewed($Before,$After,[long]$BeforeTicks,[long]$AfterTicks,[bool]$ResetSeen){
 if($ResetSeen-or$BeforeTicks-lt0-or$AfterTicks-lt$BeforeTicks){return $false}
 foreach($o in @($Before,$After)){if($null-eq$o){return $false};foreach($f in @('reactions','reactionCooldown','native')){if($null-eq$o.PSObject.Properties[$f]){return $false}}}
 $bn=$Before.native;$an=$After.native
 foreach($o in @($bn,$an)){if($null-eq$o){return $false};foreach($f in @('reactions','reactionCooldown','reactionsPerRound','grantSequence')){if($null-eq$o.PSObject.Properties[$f]){return $false}}}
 foreach($v in @($Before.reactions,$After.reactions,$bn.reactions,$an.reactions,$bn.reactionsPerRound,$an.reactionsPerRound,$bn.grantSequence,$an.grantSequence)){if(-not(Test-KmcExactJsonInteger $v)){return $false}}
 foreach($v in @($Before.reactionCooldown,$After.reactionCooldown,$bn.reactionCooldown,$an.reactionCooldown)){if(-not(Test-KmcChunk7FiniteNumber $v)-or[double]$v-lt0){return $false}}
 $capacity=[long]$bn.reactionsPerRound;$count=[long]$Before.reactions
 $capacity-gt0-and$capacity-le[int]::MaxValue-and[long]$an.reactionsPerRound-eq$capacity-and$count-ge0-and$count-lt$capacity-and
  [long]$After.reactions-eq$capacity-and[long]$bn.reactions-eq$count-and[long]$an.reactions-eq$capacity-and
  [long]$bn.grantSequence-ge0-and[long]$an.grantSequence-eq[long]$bn.grantSequence-and
  [double]$Before.reactionCooldown-gt0-and[double]$After.reactionCooldown-le0.001-and
  [Math]::Abs([double]$Before.reactionCooldown-[double]$bn.reactionCooldown)-le1e-6-and
  [Math]::Abs([double]$After.reactionCooldown-[double]$an.reactionCooldown)-le1e-6-and
  (([double]$AfterTicks-[double]$BeforeTicks)/10000000.0)-ge([double]$Before.reactionCooldown-0.1)
}
function Test-KmcChunk7ReactionsAccounted($Before,$After,[int]$Attacks,[long]$BeforeTicks,[long]$AfterTicks,$Last,[bool]$ResetSeen){
 if([long]$After.reactions-eq[long]$Before.reactions-$Attacks){return $true}
 if($Attacks-eq0){return (Test-KmcChunk7PreWindowReactionRenewed $Before $After $BeforeTicks $AfterTicks $ResetSeen)}
 if($Attacks-le0-or$ResetSeen-or$null-eq$Last-or[long]$After.reactions-ne[long]$Before.reactions-or-not(Test-KmcChunk7FiniteNumber $After.reactionCooldown)-or[double]$After.reactionCooldown-gt0.001){return $false}
 if(-not(Test-KmcExactJsonInteger $Last.costGameTicks)-or-not(Test-KmcChunk7FiniteNumber $Last.costReactionCooldown)){return $false}
 (([double]$AfterTicks-[double]$Last.costGameTicks)/10000000.0)-ge([double]$Last.costReactionCooldown-0.1)
}
function Test-KmcChunk7ReactionResetSeen($Events,[string]$Actor){@($Events|Where-Object{$_.boundary-cin@('prepare-before','prepare-after','clear-before','clear-after','combat-clear-before','combat-clear-after')-and$_.state.actor-ceq$Actor}).Count-ne0}
# Scenario 3's unrelated companion: exactly one ordinary native command with its own single
# native cost, and no admission, cancellation, cost or command change on either pair.
function Assert-KmcChunk7OwnerSeedCompanionAction($Request,$Observations){
 $o=$Observations;$s=$Request.ownedPairs;$roles=Get-KmcChunk7OwnedPairIds $Request
 if($null-eq$o.PSObject.Properties['companionAction']){throw 'Owner-seed-derived RT lacks its unrelated companion action.'}
 $c=$o.companionAction
 Assert-KmcExactProperties $c @('contract','kind','justification','actorId','targetId','traceSequenceBefore','before','clicked','command','commandType','admitted','selectionAfterInput','after','traceSequenceAfter','accountedEvents','companionCommandCount','companionCostEvents','pairRefusedProposals','pairNativeOpportunityAttacks','pairAccountedEvents','foreignCompanionEvents','nativeStop','companionInputs','declaredLeaseCommands','terminal') 'owner-seed companion action'
 Assert-KmcBootstrapInventoryString $c.contract 'owner-seed-unrelated-companion-action-v1';Assert-KmcBootstrapInventoryString $c.kind 'ordinary-native-attack'
 Assert-KmcBootstrapInventoryString $c.actorId $s.companionId;Assert-KmcBootstrapInventoryString $c.targetId $o.targetId;Assert-KmcBootstrapInventoryString $c.commandType 'Kingmaker.UnitLogic.Commands.UnitAttack'
 if($c.actorId-cin$roles-or$c.selectionAfterInput-cnotin$roles-or[string]::IsNullOrWhiteSpace($c.justification)){throw 'The companion action escaped its unrelated actor or selection.'}
 foreach($key in @('clicked','terminal')){Assert-KmcChunk7Boolean $c.$key $true}
 Assert-KmcOrdinaryInteger $c.command ([int]::MinValue) ([int]::MaxValue);if($c.command-eq0){throw 'The companion command has the null identity.'};Assert-KmcOrdinaryInteger $c.declaredLeaseCommands 1 1
 Assert-KmcOrdinaryInteger $c.traceSequenceBefore 0 ([int]::MaxValue);Assert-KmcOrdinaryInteger $c.traceSequenceAfter ([int]$c.traceSequenceBefore) ([int]::MaxValue)
 $window=@($o.allocationTrace.events|Where-Object{$_.sequence-gt$c.traceSequenceBefore-and$_.sequence-le$c.traceSequenceAfter-and$_.boundary-cin@('admission-before','admission-after','cost-before','cost-after','actor-cost-before','actor-cost-after','command-interrupt-before','command-interrupt-after')})
 if((ConvertTo-KmcChunk7Canonical @($window))-cne(ConvertTo-KmcChunk7Canonical @($c.accountedEvents))){throw 'The companion window events differ from the native trace.'}
  # Native RT party brains keep proposing UnitAttacks on a pair actor's ManualTarget; KMC refuses each
 # before native Run. Only closed refused-before-Run pairs are tolerated, derived here independently.
 foreach($w in @($c.before,$c.admitted,$c.after)){if($null-eq$w.PSObject.Properties['pairCommands']){throw 'Companion window lacks the pair command custody.'}}
 # The window opens only on a settled diagnostic target: a native stand-up from prone provokes every engaging unit.
 $settled=$c.before.PSObject.Properties['target'];if($null-eq$settled){throw 'Companion window lacks the diagnostic target state.'};$settled=$settled.Value;Assert-KmcBootstrapInventoryString $settled.id $c.targetId
 foreach($key in @('prone','proneRequested')){Assert-KmcChunk7Boolean $settled.$key $false};foreach($key in @('conscious','commandsEmpty')){Assert-KmcChunk7Boolean $settled.$key $true}
 $slotted=@(foreach($w in @($c.before,$c.admitted,$c.after)){foreach($side in @('a','b')){foreach($slot in @($w.pairCommands.$side)){$slot.identity}}})
 $aoo=Get-KmcChunk7NativeOpportunityAttacks $window $roles $c.targetId $slotted @($c.before.target.engagedBy)
 $fullWindow=@($o.allocationTrace.events|Where-Object{$_.sequence-gt$c.traceSequenceBefore-and$_.sequence-le$c.traceSequenceAfter})
 if((ConvertTo-KmcChunk7Canonical @($aoo.attacks))-cne(ConvertTo-KmcChunk7Canonical @($c.pairNativeOpportunityAttacks))){throw 'The recorded native attacks of opportunity differ from the native trace.'}
 $pair=@($window|Where-Object{($_.commandActor-cin$roles-or$_.state.actor-cin$roles)-and-not$aoo.sequences.Contains([long]$_.sequence)});$refused=[Collections.Generic.List[object]]::new();$accepted=[Collections.Generic.HashSet[long]]::new()
 foreach($group in @($pair|Where-Object{$_.command-is[long]-or$_.command-is[int]}|Group-Object{[long]$_.command})){
  $rows=@($group.Group|Sort-Object sequence);$identity=[long]$group.Name;$all=@($window|Where-Object{$null-ne$_.command-and[long]$_.command-eq$identity});$actor=$rows[0].state.actor
  $closed=$rows.Count-eq2-and$all.Count-eq2-and$rows[0].boundary-ceq'admission-before'-and$rows[1].boundary-ceq'admission-after'-and$identity-ne[long]$c.command-and$identity-notin$slotted-and$actor-cin$roles
  foreach($row in $rows){if($row.state.actor-cne$actor-or$row.commandType-cne'Kingmaker.UnitLogic.Commands.UnitAttack'-or$null-ne$row.commandActor-or$row.started-ne$false-or$row.acted-ne$false-or$row.finished-ne$false-or$row.result-cne'None'){$closed=$false}}
  if(-not$closed){continue};foreach($row in $rows){[void]$accepted.Add([long]$row.sequence)}
  $refused.Add([pscustomobject][ordered]@{actorId=$actor;command=$identity;sequenceBefore=$rows[0].sequence;sequenceAfter=$rows[1].sequence})}
 $touched=@($pair|Where-Object{-not$accepted.Contains([long]$_.sequence)})
 if($touched.Count-ne0-or$c.pairAccountedEvents-ne0){throw 'A pair actor was admitted, cancelled or charged during the companion action.'}
 if((ConvertTo-KmcChunk7Canonical @($refused|Sort-Object sequenceBefore))-cne(ConvertTo-KmcChunk7Canonical @($c.pairRefusedProposals|Sort-Object sequenceBefore))){throw 'The recorded refused pair proposals differ from the native trace.'}
 $mine=@($window|Where-Object{$_.commandActor-ceq$c.actorId-or$_.state.actor-ceq$c.actorId})
 $admitted=@($mine|Where-Object boundary -CEQ 'admission-after');if($admitted.Count-ne1-or$admitted[0].command-ne$c.command-or$admitted[0].commandActor-cne$c.actorId-or$c.companionCommandCount-ne1){throw 'The companion did not take exactly one native command.'}
 if(@($mine|Where-Object{$_.command-ne$c.command}).Count-ne0-or$c.foreignCompanionEvents-ne0){throw 'The companion took a second native command.'}
 $before=@($mine|Where-Object{$_.boundary-ceq'cost-before'-and$_.command-eq$c.command});$after=@($mine|Where-Object{$_.boundary-ceq'cost-after'-and$_.command-eq$c.command})
 if($before.Count-ne1-or$after.Count-ne1-or$c.companionCostEvents-ne2){throw 'The companion action lacks its own single native cost event.'}
 if($after[0].sequence-le$before[0].sequence-or$after[0].state.standard-le$before[0].state.standard-or$after[0].commandType-cne'Kingmaker.UnitLogic.Commands.UnitAttack'){throw 'The companion cost was not her own native Standard spend.'}
 # Her only other input: one native Stop with only her selected, after her command finished natively.
 if((@($c.companionInputs)-join'|')-cne'ordinary-attack-click|native-stop'){throw 'The companion took an undeclared native input.'}
 $stop=$c.nativeStop;Assert-KmcExactProperties $stop @('selectedId','selectionAfterStop','traceSequenceBefore','traceSequenceAfter','companionManualTargetCleared','companionCommandsEmpty') 'owner-seed companion native Stop'
 Assert-KmcBootstrapInventoryString $stop.selectedId $c.actorId;Assert-KmcBootstrapInventoryString $stop.selectionAfterStop $s.riderAId
 foreach($key in @('companionManualTargetCleared','companionCommandsEmpty')){Assert-KmcChunk7Boolean $stop.$key $true}
 Assert-KmcOrdinaryInteger $stop.traceSequenceBefore ([int]$after[0].sequence) ([int]$c.traceSequenceAfter);Assert-KmcOrdinaryInteger $stop.traceSequenceAfter ([int]$stop.traceSequenceBefore) ([int]$c.traceSequenceAfter)
 if(@($mine|Where-Object{$_.sequence-gt$stop.traceSequenceBefore}).Count-ne0){throw 'The companion native Stop admitted, charged or interrupted a command.'} if((ConvertTo-KmcChunk7Canonical $c.before.pairCommands)-cne(ConvertTo-KmcChunk7Canonical $c.after.pairCommands)-or(ConvertTo-KmcChunk7Canonical $c.before.pairCommands)-cne(ConvertTo-KmcChunk7Canonical $c.admitted.pairCommands)){throw 'The companion action reassigned or cancelled a pair command.'}
 foreach($id in $roles){$a=Get-KmcChunk7CombatActor $c.before $id;$b=Get-KmcChunk7CombatActor $c.after $id
  foreach($field in @('standard','move','swift')){if([double]$b.$field-gt[double]$a.$field+0.001){throw 'A pair actor spent native resources during the companion action.'}};$mineAoo=@($aoo.attacks|Where-Object actorId -CEQ $id);$n=$mineAoo.Count;if($n-gt[long]$a.reactions-or-not(Test-KmcChunk7ReactionsAccounted $a $b $n ([long]$c.before.gameTicks) ([long]$c.after.gameTicks) $(if($n){$mineAoo[-1]}else{$null}) (Test-KmcChunk7ReactionResetSeen $fullWindow $id))){throw 'A pair actor spent a reaction during the companion action.'}}
 $ownersBefore=@($c.before.owners|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.id)+'|'+$_.generation+'|'+$_.state}|Sort-Object -CaseSensitive);$ownersAfter=@($c.after.owners|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.id)+'|'+$_.generation+'|'+$_.state}|Sort-Object -CaseSensitive)
 if(($ownersBefore-join';')-cne($ownersAfter-join';')-or@($c.after.owners|Where-Object state -CEQ 'Active').Count-ne2){throw 'The companion action changed pair custody.'}
}
# Directive 4 R3: after the first-action Dismount, Horse A spends its own native move on its independent
# turn, then rider A mounts as the first action of its next prepared turn while pair B stays owned. The
# roster decides the adoption: mount-first retains the Horse's participation (no preparation, its spent
# move stands); rider-first prepares it exactly once. Preparations are recounted from the trace.
# F3 r07/r08: a fixed 0.5 m click admitted a native UnitMoveTo whose consumed turn-based preview ended where the Horse
# stood (2.1.7b ClickGroundHandler.OnClick uses the PathVisualizer path end; UnitMoveTo(p, 0.3f) needs no approach inside
# 0.3 m), so it succeeded without moving. The click is issued only for the first destination whose own fresh, completed
# native preview ends within 0.3 m of it and at least 0.4 m from the Horse; every earlier candidate was refused.
function Assert-KmcChunk7HorseStepDestination($Move){
 $d=$Move.destinationSearch;Assert-KmcExactProperties $d @('contract','approachRadius','minimumNativeApproach','candidates') 'independent Horse step destination search'
 Assert-KmcBootstrapInventoryString $d.contract 'native-tb-ground-step-destination-v1'
 if(-not(Test-KmcChunk7FiniteNumber $d.approachRadius)-or[Math]::Abs([double]$d.approachRadius-0.3)-gt1e-6-or-not(Test-KmcChunk7FiniteNumber $d.minimumNativeApproach)-or[Math]::Abs([double]$d.minimumNativeApproach-0.1)-gt1e-6){throw 'The independent Horse step search constants differ.'}
 if($d.candidates-isnot[Array]){throw 'The independent Horse step search is malformed.'};$c=@($d.candidates)
 if($c.Count-lt1-or$c.Count-gt16){throw 'The independent Horse step search is empty or unbounded.'}
 for($i=0;$i-lt$c.Count-1;$i++){if($c[$i].reason-ceq'admitted'){throw 'The independent Horse step search passed over an admitted destination.'}}
 $x=$c[$c.Count-1];if($x.reason-cne'admitted'){throw 'The independent Horse step search chose no admitted destination.'}
 Assert-KmcChunk7Boolean $x.freshPreview $true;Assert-KmcBootstrapInventoryString $x.previewState 'Complete'
 foreach($k in @('endResidual','displacement','bearingOffset')){if(-not(Test-KmcChunk7FiniteNumber $x.$k)){throw 'The independent Horse step preview distances are not finite.'}}
 if([double]$x.endResidual-gt0.3-or[double]$x.displacement-lt0.4){throw 'The independent Horse step preview did not reach outside the native approach radius.'}
 if(-not(Test-KmcChunk7FiniteNumber $Move.bearingOffset)-or[double]$Move.bearingOffset-ne[double]$x.bearingOffset){throw 'The independent Horse move is not its admitted destination.'}
 Assert-KmcAssistedSame $Move.destination $x.destination 'independent Horse admitted destination'
}
# 2.1.7b GeometryUtils.MechanicsDistance: the 2D distance, or half the height difference when that exceeds 1.5 m and is larger.
function Get-KmcChunk7MechanicsDistance([double[]]$A,[double[]]$B){
 $dy=[Math]::Abs($A[1]-$B[1]);$flat=[Math]::Sqrt(($A[0]-$B[0])*($A[0]-$B[0])+($A[2]-$B[2])*($A[2]-$B[2]))
 if($dy-le1.5){$flat}else{[Math]::Max($flat,$dy/2.0)}
}
function ConvertTo-KmcChunk7HorseStepPoint($Value,[string]$Description){
 if($Value-isnot[Array]-or@($Value).Count-ne3){throw ($Description+' is not a native point.')}
 foreach($axis in @($Value)){if(-not(Test-KmcChunk7FiniteNumber $axis)){throw ($Description+' lacks finite coordinates.')}}
 [double[]]@([double]$Value[0],[double]$Value[1],[double]$Value[2])
}
# NativeGroundStepDestinationPolicy.Reason over the producer's own float32-derived values.
function Get-KmcChunk7HorseStepReason([bool]$Fresh,[bool]$Complete,[double]$Residual,[double]$Displacement){
 if(-not$Complete){'no-completed-native-preview'}elseif(-not$Fresh){'stale-native-preview'}elseif($Residual-gt0.3+1e-6){'preview-ends-away-from-destination'}
 elseif($Displacement-lt0.4-1e-6){'preview-ends-inside-approach-radius'}else{'admitted'}
}
# Contract v2 (F3 r07/r08 producers): the search is required and recomputed. Each candidate is the declared bearing offset in
# order, 0.5 m from the Horse's position in the paused before snapshot at its height; each completed preview's residual and
# displacement are recomputed from its end, the destination and that position (MechanicsDistance) and agree with the
# recorded float32 values within 1e-4; each reason follows from its data; the admitted bounds hold for the recomputed values.
function Assert-KmcChunk7HorseStepDestinationRecomputed($Move,[string]$MountId){
 Assert-KmcChunk7HorseStepDestination $Move
 $actor=Get-KmcChunk7CombatActor $Move.before $MountId
 Assert-KmcAssistedObjectValue $actor.position @('x','y','z') 'independent Horse start'
 $start=ConvertTo-KmcChunk7HorseStepPoint @($actor.position.x,$actor.position.y,$actor.position.z) 'The independent Horse start'
 if(-not(Test-KmcChunk7FiniteNumber $Move.requestedDistance)-or[Math]::Abs([double]$Move.requestedDistance-0.5)-gt1e-4){throw 'The independent Horse step is not its declared 0.5 m step.'}
 $offsets=@(0.0);for($i=1;$i-lt16;$i++){$offsets+=$(if($i%2-eq1){1.0}else{-1.0})*22.5*[Math]::Floor(($i+1)/2)};$offsets[15]=180.0
 $c=@($Move.destinationSearch.candidates)
 for($i=0;$i-lt$c.Count;$i++){
  $x=$c[$i]
  if(-not(Test-KmcChunk7FiniteNumber $x.bearingOffset)-or[double]$x.bearingOffset-ne$offsets[$i]){throw 'The independent Horse step search is not in its declared bearing order.'}
  $destination=ConvertTo-KmcChunk7HorseStepPoint $x.destination 'The independent Horse step destination'
  $flat=[Math]::Sqrt(($destination[0]-$start[0])*($destination[0]-$start[0])+($destination[2]-$start[2])*($destination[2]-$start[2]))
  if([Math]::Abs($flat-0.5)-gt1e-4-or[Math]::Abs($destination[1]-$start[1])-gt1e-4){throw 'The independent Horse step destination is not 0.5 m from the Horse.'}
  if($x.reason-ceq'native-handler-not-ground'){
   Assert-KmcExactProperties $x @('bearingOffset','destination','reason','detail') 'independent Horse refused step';if($x.detail-isnot[string]){throw 'The independent Horse step refusal lacks its native detail.'};continue}
  Assert-KmcExactProperties $x @('bearingOffset','destination','freshPreview','previewState','previewPoints','previewEnd','endResidual','displacement','reason') 'independent Horse step candidate'
  if($x.freshPreview-isnot[bool]){throw 'The independent Horse step preview freshness is not boolean.'}
  if($null-ne$x.previewState-and$x.previewState-isnot[string]){throw 'The independent Horse step preview state is malformed.'}
  if($null-ne$x.previewPoints){Assert-KmcOrdinaryInteger $x.previewPoints 0 ([int]::MaxValue)}
  $complete=$x.previewState-ceq'Complete'-and$null-ne$x.previewPoints-and[long]$x.previewPoints-gt0
  if(-not$complete){
   foreach($k in @('previewEnd','endResidual','displacement')){if($null-ne$x.$k){throw 'An incomplete independent Horse step preview carries an end.'}}
   if($x.reason-cne'no-completed-native-preview'){throw 'The independent Horse step reason differs from its preview.'};continue}
  $end=ConvertTo-KmcChunk7HorseStepPoint $x.previewEnd 'The independent Horse step preview end'
  foreach($k in @('endResidual','displacement')){if(-not(Test-KmcChunk7FiniteNumber $x.$k)){throw 'The independent Horse step preview distances are not finite.'}}
  $residual=Get-KmcChunk7MechanicsDistance $end $destination;$displacement=Get-KmcChunk7MechanicsDistance $end $start
  if([Math]::Abs($residual-[double]$x.endResidual)-gt1e-4-or[Math]::Abs($displacement-[double]$x.displacement)-gt1e-4){throw 'The independent Horse step preview distances differ from its recorded end, destination and start.'}
  if($x.reason-cne(Get-KmcChunk7HorseStepReason $x.freshPreview $true ([double]$x.endResidual) ([double]$x.displacement))){throw 'The independent Horse step reason differs from its preview.'}
  if($x.reason-ceq'admitted'-and($residual-gt0.3+1e-6-or$displacement-lt0.4-1e-6)){throw 'The independent Horse step preview did not reach outside the native approach radius.'}
 }
}
# Contract v3 (F6, rows 7/8): each full-activation paired move carries its searched step destination
# (native-tb-paired-step-destination-v1). The declared step stays 0.75 m for pair A and 0.5 m for pair B; candidates follow the
# bearing order from the mount's position in the move's paused before snapshot; residual and displacement are recomputed by
# MechanicsDistance within 1e-4 of the recorded float32 values; the consumed preview belongs to the moving pair; reasons follow
# from the data; only the last candidate is admitted and it is the clicked destination.
function Assert-KmcChunk7PairedStepDestinationRecomputed($Move,[string]$MountId,[string[]]$PairIds,[double]$Step){
 if($null-eq$Move.PSObject.Properties['destinationSearch']){throw 'The v3 full-activation move lacks its paired step destination search.'}
 $d=$Move.destinationSearch;Assert-KmcExactProperties $d @('contract','stepDistance','approachRadius','minimumNativeApproach','candidates') 'paired step destination search'
 Assert-KmcBootstrapInventoryString $d.contract 'native-tb-paired-step-destination-v1'
 foreach($p in @(@('stepDistance',$Step),@('approachRadius',0.3),@('minimumNativeApproach',0.1))){if(-not(Test-KmcChunk7FiniteNumber $d.($p[0]))-or[Math]::Abs([double]$d.($p[0])-[double]$p[1])-gt1e-6){throw 'The paired step search constants differ.'}}
 if($d.candidates-isnot[Array]){throw 'The paired step search is malformed.'};$c=@($d.candidates)
 if($c.Count-lt1-or$c.Count-gt16){throw 'The paired step search is empty or unbounded.'}
 $actor=Get-KmcChunk7CombatActor $Move.before $MountId
 Assert-KmcAssistedObjectValue $actor.position @('x','y','z') 'paired step start'
 $start=ConvertTo-KmcChunk7HorseStepPoint @($actor.position.x,$actor.position.y,$actor.position.z) 'The paired step start'
 $offsets=@(0.0);for($i=1;$i-lt16;$i++){$offsets+=$(if($i%2-eq1){1.0}else{-1.0})*22.5*[Math]::Floor(($i+1)/2)};$offsets[15]=180.0
 for($i=0;$i-lt$c.Count;$i++){
  $x=$c[$i];$last=$i-eq$c.Count-1
  if(-not(Test-KmcChunk7FiniteNumber $x.bearingOffset)-or[double]$x.bearingOffset-ne$offsets[$i]){throw 'The paired step search is not in its declared bearing order.'}
  $destination=ConvertTo-KmcChunk7HorseStepPoint $x.destination 'The paired step destination'
  $flat=[Math]::Sqrt(($destination[0]-$start[0])*($destination[0]-$start[0])+($destination[2]-$start[2])*($destination[2]-$start[2]))
  if([Math]::Abs($flat-$Step)-gt1e-4-or[Math]::Abs($destination[1]-$start[1])-gt1e-4){throw 'The paired step destination is not its declared step from the mount.'}
  if($x.reason-ceq'native-handler-not-ground'){Assert-KmcExactProperties $x @('bearingOffset','destination','reason','detail') 'paired refused step';if($x.detail-isnot[string]-or$last){throw 'The paired step refusal is malformed or was chosen.'};continue}
  Assert-KmcExactProperties $x @('bearingOffset','destination','previewUnitId','freshPreview','previewState','previewPoints','previewEnd','endResidual','displacement','reason') 'paired step candidate'
  if($x.previewUnitId-isnot[string]-or$x.previewUnitId-cnotin$PairIds){throw 'The paired step preview belongs to another unit.'}
  if($x.freshPreview-isnot[bool]){throw 'The paired step preview freshness is not boolean.'}
  if($null-ne$x.previewState-and$x.previewState-isnot[string]){throw 'The paired step preview state is malformed.'}
  if($null-ne$x.previewPoints){Assert-KmcOrdinaryInteger $x.previewPoints 0 ([int]::MaxValue)}
  $complete=$x.previewState-ceq'Complete'-and$null-ne$x.previewPoints-and[long]$x.previewPoints-gt0
  if(-not$complete){foreach($k in @('previewEnd','endResidual','displacement')){if($null-ne$x.$k){throw 'An incomplete paired step preview carries an end.'}};if($x.reason-cne'no-completed-native-preview'-or$last){throw 'The paired step reason differs from its preview.'};continue}
  $end=ConvertTo-KmcChunk7HorseStepPoint $x.previewEnd 'The paired step preview end'
  foreach($k in @('endResidual','displacement')){if(-not(Test-KmcChunk7FiniteNumber $x.$k)){throw 'The paired step preview distances are not finite.'}}
  $residual=Get-KmcChunk7MechanicsDistance $end $destination;$displacement=Get-KmcChunk7MechanicsDistance $end $start
  if([Math]::Abs($residual-[double]$x.endResidual)-gt1e-4-or[Math]::Abs($displacement-[double]$x.displacement)-gt1e-4){throw 'The paired step preview distances differ from its recorded end, destination and start.'}
  $reason=Get-KmcChunk7HorseStepReason $x.freshPreview $true ([double]$x.endResidual) ([double]$x.displacement)
  if($x.reason-cne$reason){throw 'The paired step reason differs from its preview.'}
  if(($reason-ceq'admitted')-ne$last){throw 'The paired step search passed over an admitted destination or chose none.'}
  if($last-and($residual-gt0.3+1e-6-or$displacement-lt0.4-1e-6)){throw 'The paired step preview did not reach outside the native approach radius.'}
 }
 $x=$c[$c.Count-1]
 if(-not(Test-KmcChunk7FiniteNumber $Move.bearingOffset)-or[double]$Move.bearingOffset-ne[double]$x.bearingOffset){throw 'The paired move is not its admitted destination.'}
 Assert-KmcAssistedSame $Move.destination $x.destination 'paired admitted destination'
 if(-not(Test-KmcChunk7FiniteNumber $Move.requestedDistance)-or[Math]::Abs([double]$Move.requestedDistance-$Step)-gt1e-4){throw 'The paired move is not its declared step.'}
}
# Contract v4 (F6 review): each searched paired move records what the mount travelled beside its admitted destination; the
# reader recomputes the MechanicsDistance from the move's before/after mount positions, the residual to the clicked destination
# and the bearing relative to the target position observed when the move finished (Quaternion.Euler(0, b, 0)
# convention). This is not an independent observation of the target direction at search time.
function Assert-KmcChunk7PairedStepTravelled($Move,[string]$MountId){
 $x=if($null-ne$Move.PSObject.Properties['travelled']){$Move.travelled}else{$null};if($null-eq$x){throw 'The v4 paired move lacks its travelled record.'}
 Assert-KmcExactProperties $x @('targetPosition','distance','bearingOffset','residualToDestination') 'paired step travelled'
 $b=Get-KmcChunk7CombatActor $Move.before $MountId;$a=Get-KmcChunk7CombatActor $Move.after $MountId
 $s=ConvertTo-KmcChunk7HorseStepPoint @($b.position.x,$b.position.y,$b.position.z) 'The paired step start';$e=ConvertTo-KmcChunk7HorseStepPoint @($a.position.x,$a.position.y,$a.position.z) 'The paired step end'
 $t=ConvertTo-KmcChunk7HorseStepPoint $x.targetPosition 'The paired step target';$d=ConvertTo-KmcChunk7HorseStepPoint $Move.destination 'The paired step destination'
 foreach($k in @('distance','residualToDestination')){if(-not(Test-KmcChunk7FiniteNumber $x.$k)){throw 'The paired step travelled values are not finite.'}}
 if([Math]::Abs((Get-KmcChunk7MechanicsDistance $s $e)-[double]$x.distance)-gt1e-3-or[Math]::Abs((Get-KmcChunk7MechanicsDistance $e $d)-[double]$x.residualToDestination)-gt1e-3){throw 'The paired step travelled distance or residual differs from the recorded positions.'}
 $tx=$t[0]-$s[0];$tz=$t[2]-$s[2];$vx=$e[0]-$s[0];$vz=$e[2]-$s[2]
 if($vx*$vx+$vz*$vz-lt1e-8){if($null-ne$x.bearingOffset){throw 'A paired step that did not move records a bearing.'};return}
 if(-not(Test-KmcChunk7FiniteNumber $x.bearingOffset)){throw 'The paired step travelled bearing is not finite.'}
 $bearing=[Math]::Atan2($tz*$vx-$tx*$vz,$tx*$vx+$tz*$vz)*180.0/[Math]::PI
 $delta=(($bearing-[double]$x.bearingOffset)%360.0+540.0)%360.0-180.0
 if([Math]::Abs($delta)-gt1e-2){throw 'The paired step travelled bearing differs from the recorded positions.'}
}function Assert-KmcChunk7OwnerSeedFirstActionMount($Request,$Observations){
 $o=$Observations;$s=$Request.ownedPairs;$ids=@($o.actorIds)
 if($null-eq$o.PSObject.Properties['firstActionMount']){throw 'Owner-seed-derived TB lacks its first-action Mount.'}
 # v1 (F2 and earlier, and the 4e6cd034-91437a41 producers) keeps its original verdict; v2 requires the recomputed search.
 $f=$o.firstActionMount;$v4=$f.contract-is[string]-and$f.contract-ceq'owner-seed-tb-first-action-mount-v4'
 # Preview .95 is the first final candidate that binds these diagnostics to its DLL-bound product version.
 # Earlier .94 producers legitimately emitted v1-v4; their immutable evidence keeps its own contract path.
 if((Get-KmcChunk7CheckpointProducerPreview $Request)-ge95-and-not$v4){throw 'Preview .95 or later requires first-action Mount v4; legacy evidence cannot omit the travelled record.'}
 $v3=$v4-or($f.contract-is[string]-and$f.contract-ceq'owner-seed-tb-first-action-mount-v3')
 $v2=$v3-or($f.contract-is[string]-and$f.contract-ceq'owner-seed-tb-first-action-mount-v2')
 Assert-KmcBootstrapInventoryString $f.contract $(if($v4){'owner-seed-tb-first-action-mount-v4'}elseif($v3){'owner-seed-tb-first-action-mount-v3'}elseif($v2){'owner-seed-tb-first-action-mount-v2'}else{'owner-seed-tb-first-action-mount-v1'})
 # v3 (F6): both full-activation paired moves carry their searched step; v1/v2 producers clicked a fixed point and keep their path.
 $acts=@($o.activations)
 for($p=0;$p-lt2;$p++){$act=@($acts|Where-Object pair -EQ $p);if($act.Count-ne1){throw 'Owner-seed first-action Mount lacks its full pair activation.'};$mv=$act[0].movement
  if($v3){$pairIds=if($p-eq0){@($s.riderAId,$s.mountAId)}else{@($s.riderBId,$s.mountBId)};Assert-KmcChunk7PairedStepDestinationRecomputed $mv $pairIds[1] $pairIds $(if($p-eq0){0.75}else{0.5})
   if($v4){Assert-KmcChunk7PairedStepTravelled $mv $pairIds[1]}elseif($null-ne$mv.PSObject.Properties['travelled']){throw 'A v3 first-action Mount carries a travelled record.'}}
  elseif($null-ne$mv.PSObject.Properties['destinationSearch']){throw 'A pre-v3 first-action Mount carries a paired step search.'}}
 Assert-KmcBootstrapInventoryString $f.riderId $s.riderAId;Assert-KmcBootstrapInventoryString $f.mountId $s.mountAId
 $m=$f.horseMove;foreach($key in @('clicked','terminal')){Assert-KmcChunk7Boolean $m.$key $true}
 if($m.round-ne$o.r1.independentRound-or-not(Test-KmcChunk7FiniteNumber $m.distance)-or[double]$m.distance-le0.02-or$m.command-eq0){throw 'The independent Horse did not take its own native move on its released turn.'}
 # F3 r07/r08 producers record the native step destination search; earlier accepted v1 evidence predates it.
 if($v2){if($null-eq$m.PSObject.Properties['destinationSearch']){throw 'The v2 first-action Mount lacks its independent Horse step destination search.'};Assert-KmcChunk7HorseStepDestinationRecomputed $m $s.mountAId}
 elseif($null-ne$m.PSObject.Properties['destinationSearch']){Assert-KmcChunk7HorseStepDestination $m}
 $hb=Get-KmcChunk7CombatActor $m.before $s.mountAId;$ha=Get-KmcChunk7CombatActor $m.after $s.mountAId
 if([double]$ha.move-le[double]$hb.move){throw 'The independent Horse move spent no movement.'}
 Assert-KmcChunk7SameCombatBudget $m.before $m.after @($s.riderBId,$s.mountBId)
 $t=$f.mountTurn;Assert-KmcChunk7Boolean $t.terminal $true
 if($t.turnStatus-cnotin@('Preparing','Acting')){throw 'The first-action Mount was not taken in the rider''s prepared turn.'}
 $retain=$Request.scenario-ceq'chunk7-two-pair-combat-mount-first'-or(Get-KmcChunk7SelectedScenario $Request)-ceq'chunk7-two-pair-combat-mount-first'
 $expected=if($retain){'RetainPartnerParticipation'}else{'PreparePartnerThisRound'};$calls=if($retain){0}else{1}
 if($t.expectedDisposition-cne$expected-or-not([string]$t.adoptionObservation).Contains('disposition='+$expected)-or-not([string]$t.adoptionObservation).Contains(';partnerPrepareCalls='+$calls)){throw 'First-action Mount did not take the roster''s adoption disposition.'}
 if(-not([string]$t.transactionObservation).StartsWith('committed;')){throw 'First-action Mount did not commit its adoption transaction.'}
 if($t.round-ne$m.round+$(if($retain){0}else{1})){throw 'The first-action Mount was not on the rider''s next prepared turn after the Horse moved.'}
 $prepares=@($o.allocationTrace.events|Where-Object{$_.boundary-ceq'prepare-after'-and$_.state.actor-ceq$s.mountAId-and$_.frame-ge$t.before.frame-and$_.frame-le$t.after.frame})
 if($prepares.Count-ne$calls-or$t.horseGrantsDuringMount-ne$calls){throw 'First-action Mount prepared the partner the wrong number of times.'}
 $before=Get-KmcChunk7CombatActor $t.before $s.mountAId;$after=Get-KmcChunk7CombatActor $t.after $s.mountAId
 if($retain){foreach($field in @('standard','move','swift')){if([double]$after.$field-lt[double]$before.$field-0.001){throw 'Retained participation replenished the Horse''s prior native spending.'}};if([double]$after.move-le0.001){throw 'Retained participation lost the Horse''s spent move.'}}
 if($retain-and@($o.allocationTrace.events|Where-Object{$_.state.actor-ceq$s.mountAId-and($_.boundary-clike'prepare-*'-or$_.boundary-clike'clear-*')-and$_.frame-ge$m.after.frame-and$_.frame-le$t.after.frame}).Count-ne0){throw 'Retained participation prepared or cleared the Horse between its move and the Mount.'}
 Assert-KmcChunk7SameCombatBudget $t.before $t.after @($s.riderBId,$s.mountBId)
 $ownersBefore=@($t.before.owners|Where-Object{(ConvertTo-KmcChunk7PairIdN $_.id)-ceq(ConvertTo-KmcChunk7PairIdN $f.neighbourOwnerId)});$ownersAfter=@($t.after.owners|Where-Object{(ConvertTo-KmcChunk7PairIdN $_.id)-ceq(ConvertTo-KmcChunk7PairIdN $f.neighbourOwnerId)})
 if($ownersBefore.Count-ne1-or$ownersAfter.Count-ne1-or$ownersBefore[0].generation-ne$f.neighbourGeneration-or$ownersAfter[0].generation-ne$f.neighbourGeneration-or$ownersAfter[0].state-cne'Active'){throw 'Pair B''s ownership changed during pair A''s first-action Mount.'}
}
# Directive 4 R1: one real ordinary player hostile click by rider A while native party-brain proposals
# continue. Re-derived from the trace: exactly one rider-A native attack on the target before the
# player's Stop, no KMC command on pair B, no player-facing warning, pair B unspent, custody unchanged.
function Assert-KmcChunk7OwnerSeedPlayerClick($Request,$Observations){
 $o=$Observations;$s=$Request.ownedPairs;$roles=Get-KmcChunk7OwnedPairIds $Request
 if($null-eq$o.PSObject.Properties['playerClick']){throw 'Owner-seed-derived RT lacks its player-click integrity window.'}
 $p=$o.playerClick;$pairAttack='KingmakerMountedCombat.Integration.MountedPairAttackCommand'
 Assert-KmcBootstrapInventoryString $p.contract 'owner-seed-rt-player-click-integrity-v1';Assert-KmcBootstrapInventoryString $p.actorId $s.riderAId;Assert-KmcBootstrapInventoryString $p.targetId $o.targetId
 foreach($key in @('clicked','terminal')){Assert-KmcChunk7Boolean $p.$key $true}
 foreach($w in @($p.before,$p.admitted,$p.after)){foreach($key in @('intent','manualTargets','pairCommands','target')){if($null-eq$w.PSObject.Properties[$key]){throw 'Player-click window lacks its intent, target or command custody.'}}}
 if([long]$p.admitted.intent.aStarts-ne[long]$p.before.intent.aStarts+1-or[long]$p.after.intent.bStarts-ne[long]$p.before.intent.bStarts-or$p.after.intent.bActive-ne$false){throw 'The player click did not start exactly one pair A stock intent, or touched pair B.'}
 Assert-KmcOrdinaryInteger $p.traceSequenceBefore 0 ([int]::MaxValue);Assert-KmcOrdinaryInteger $p.traceSequenceAfter ([int]$p.traceSequenceBefore) ([int]::MaxValue)
 $stop=$p.stop;Assert-KmcBootstrapInventoryString $stop.selectedId $s.riderAId;Assert-KmcChunk7Boolean $stop.intentAfterStop $false
 Assert-KmcOrdinaryInteger $stop.traceSequenceBefore ([int]$p.traceSequenceBefore) ([int]$p.traceSequenceAfter)
 $window=@($o.allocationTrace.events|Where-Object{$_.sequence-gt$p.traceSequenceBefore-and$_.sequence-le$p.traceSequenceAfter})
 $costs=@($window|Where-Object{$_.boundary-ceq'cost-after'-and$_.state.actor-ceq$s.riderAId-and$_.commandType-ceq$pairAttack-and$_.sequence-le$stop.traceSequenceBefore})
 if($costs.Count-ne1-or$costs[0].commandTarget-cne$o.targetId){throw 'The player click did not cause exactly one rider-A native attack on its target before Stop.'}
 if(@($p.riderAttackCosts).Count-ne1-or$p.riderAttackCosts[0].sequence-ne$costs[0].sequence){throw 'The recorded player-click attack differs from the native trace.'}
 if(@($window|Where-Object{$_.commandType-ceq$pairAttack-and$_.state.actor-cin@($s.riderBId,$s.mountBId)}).Count-ne0-or$p.pairBKmcCommandRows-ne0){throw 'Pair B received a KMC attack command during the player click.'}
 if(@($p.warnings).Count-ne0){throw 'A player-facing warning appeared while only native proposals were refused.'}
 if($null-eq$p.PSObject.Properties['pairBNativeOpportunityAttacks']){throw 'Player-click window lacks its pair B native attack-of-opportunity accounting.'}
 $pslotted=@(foreach($w in @($p.before,$p.admitted,$p.after)){foreach($side in @($w.pairCommands.PSObject.Properties)){foreach($slot in @($side.Value)){$slot.identity}}})
 $paoo=Get-KmcChunk7NativeOpportunityAttacks @($window|Where-Object{$_.boundary-cin@('admission-before','admission-after','cost-before','cost-after','actor-cost-before','actor-cost-after','command-interrupt-before','command-interrupt-after')}) @($s.riderBId,$s.mountBId) $o.targetId $pslotted @($p.before.target.engagedBy)
 if((ConvertTo-KmcChunk7Canonical @($paoo.attacks))-cne(ConvertTo-KmcChunk7Canonical @($p.pairBNativeOpportunityAttacks))){throw 'The recorded pair B native attacks of opportunity differ from the native trace.'}
 foreach($id in @($s.riderBId,$s.mountBId)){$a=Get-KmcChunk7CombatActor $p.before $id;$b=Get-KmcChunk7CombatActor $p.after $id
  foreach($field in @('standard','move','swift')){if([double]$b.$field-gt[double]$a.$field+0.001){throw 'Pair B spent native resources during the player click.'}};$mineAoo=@($paoo.attacks|Where-Object actorId -CEQ $id);$n=$mineAoo.Count;if($n-gt[long]$a.reactions-or-not(Test-KmcChunk7ReactionsAccounted $a $b $n ([long]$p.before.gameTicks) ([long]$p.after.gameTicks) $(if($n){$mineAoo[-1]}else{$null}) (Test-KmcChunk7ReactionResetSeen $window $id))){throw 'Pair B spent a reaction during the player click.'}}
 $ownersBefore=@($p.before.owners|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.id)+'|'+$_.generation+'|'+$_.state}|Sort-Object -CaseSensitive);$ownersAfter=@($p.after.owners|ForEach-Object{(ConvertTo-KmcChunk7PairIdN $_.id)+'|'+$_.generation+'|'+$_.state}|Sort-Object -CaseSensitive)
 if(($ownersBefore-join';')-cne($ownersAfter-join';')){throw 'The player click changed pair custody.'}
}

# The selected owner-seed destination is fixed and already visited. Other
# owner-seed families still forbid area targets rather than inheriting this grant.
function Assert-KmcChunk7OwnerSeedAreaTarget($Selection,[AllowNull()][string]$Checkpoint,$Target){
 if($Checkpoint-cne'multi-area-autosave'){
  if($null-ne$Target){throw 'Only the selected owner-seed area checkpoint carries an area target.'};return
 }
 if($Selection.case-cnotin@('owner-seed-checkpoint-save','owner-seed-checkpoint-load')){throw 'Owner-seed area target requires its exact checkpoint family.'}
 $return=Test-KmcChunk7ManticoreReturnArea $Selection
 Assert-KmcBootstrapInventoryString $Selection.sourceArea $(if($return){'314e8c3b15b896a4f847c85f9250f02b'}else{'b10e86516b6437d45a629931c30936fe'})
 Assert-KmcExactProperties $Target @('enterPoint','area','autoSaveMode') 'owner-seed controlled cross-entry target'
 foreach($spec in @(@('enterPoint',$(if($return){'00becd5302e6d1d4a8ad93b6c612b927'}else{'fd225a93828d26449803a4847947f8c1'})),@('area',$(if($return){'b10e86516b6437d45a629931c30936fe'}else{'ead426a6c23d39548a670ee515d77df4'})),@('autoSaveMode','AfterEntry'))){Assert-KmcBootstrapInventoryString $Target.($spec[0]) $spec[1]}
}

. (Join-Path $PSScriptRoot 'Chunk7LoadRefusalEvidence.ps1')
