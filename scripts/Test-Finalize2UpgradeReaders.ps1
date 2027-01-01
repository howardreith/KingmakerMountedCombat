# F2 upgrade-chain reader: synthetic producer and consumer evidence (archives and screenshots written to a temporary
# root) and targeted negatives, plus the source contracts the route depends on. No game, no build. A reader-only
# assertion is never native evidence.
# Round 19 (R18-F3): the retained resaves are versioned ZIP saves with the required kmc-mounted-state member (offline fixtures, not native
# saves): schema-3 members as the previous writer wrote them, schema-4 members written by the candidate's production serializer
# (MountedArchiveCodec.Encode, compiled from src/ by the shared reader helper). The reader decodes each member with that product codec.
param([switch]$SkipRetainedBridge)
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'runtime\RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime\Finalize2UpgradeEvidence.ps1')
$script:pass=0;$script:fail=0
function Check([bool]$Condition,[string]$Name){ if($Condition){$script:pass++;Write-Output ('    PASS '+$Name)}else{$script:fail++;Write-Output ('    FAIL '+$Name)} }
function Copy-F2($Value){ $Value | ConvertTo-Json -Depth 40 | ConvertFrom-Json }
$repo=Split-Path -Parent $PSScriptRoot
$ids=Get-KmcFinalize2UpgradeIdentities
$R='11111111-1111-1111-1111-111111111111'; $M='22222222-2222-2222-2222-222222222222'; $P=$ids.publicControl
function A([int]$i){ ('{0:x32}' -f ($i+1)) }
function Bar([hashtable]$Change){ $k=@(); for($i=0;$i -lt 22;$i++){ $k+=$(if($Change.ContainsKey($i)){$Change[$i]}elseif($i -lt 14){A $i}else{''}) }; ,$k }
function Vis($Bar){ $e=@(); for($i=0;$i -lt 18;$i++){ $e+=[ordered]@{active=$true;key=$Bar[$i];settingsIndex=$i} }; [ordered]@{manager=$true;managerActive=$true;selectedIsRider=$true;mainBar=$e} }
function Row([string]$Kind,$Detail,[string]$Relation='Mounted'){ [ordered]@{runId=$script:runId;scenario='persistence-p05-load';processId=$script:procId;kind=$Kind;checkpoint=$script:case;source=('c'*40);dll=('d'*64);
 relationship=$Relation;rider=[ordered]@{Id=$R};mount=[ordered]@{Id=$M};controls=[ordered]@{DuplicateFactCount=0};detail=$Detail} }
function Counters([int]$Placed,[int]$Legacy,[int]$Observed){ [ordered]@{initialPlacement=$Placed;legacySlotRepair=$Legacy;initialPlacementObservations=$Observed} }
function Actor($Bar,$Indices,$Counters,[string]$Relation='Mounted',$Placements=@()){ [ordered]@{relationship=$Relation;placementRecorded=$true;factActive=$true;indices=@($Indices);bar=$Bar;placements=@($Placements);exposure=[ordered]@{hiddenExposed=@()};counters=$Counters} }
function W([int]$Frames,[bool]$Removed=$false){ [ordered]@{frames=$Frames;removed=$Removed;movedFrames=0;notLiveFrames=0;factReplacedFrames=0;reinsertedFrames=0} }
function S([string]$A,[int]$I,[int]$K){ [ordered]@{ActorId=$A;Index=$I;Kind=$K} }
function Click([bool]$Mounting,[string]$Route){ $c=[ordered]@{route=$Route;mounting=$Mounting;slotAbilityBefore=$P;slotAbilityAfter=$P;slotHeldLiveFact=$true;slotDataRestored=$true;caster=$R;refusalDelta=0;possible=$true;readyFrames=0;waitStart=$null}
 if($Mounting){ $c.handlerAfterSlot=$ids.mountShell;$c.targetClicked=$true;$c.target=$M;$c.commandBlueprint=$ids.mountShell;$c.castDelta=1 } else { $c.handlerAfterSlot=$null;$c.target=$R;$c.commandBlueprint=$ids.dismountShell;$c.castDelta=0 }; $c }
function Strings{ [ordered]@{tableFound=$true;packPresent=$true;keys=@([ordered]@{key='k1';expected='Mount / Dismount';present=$true;actual='Mount / Dismount'});
 controls=@([ordered]@{guid=$P;name='Mount / Dismount';hidden=$false},[ordered]@{guid=$ids.mountShell;name='Mount Companion';hidden=$true},[ordered]@{guid=$ids.dismountShell;name='Dismount';hidden=$true},[ordered]@{guid=$ids.mountedChargeShell;name='Charge';hidden=$true})} }
function Shot([string]$Name,[string]$Root,$Umm=$null){ $file='movement-visuals/finalize-f2-p05-'+$Name+'.png'; $full=Join-Path $Root ($file.Replace('/','\')); [void](New-Item -ItemType Directory -Force (Split-Path -Parent $full))
 [IO.File]::WriteAllBytes($full,[Text.Encoding]::ASCII.GetBytes('png:'+$Name)); $s=[ordered]@{name=$Name;file=$file;sha256=(Get-KmcSha256 $full)}; if($null -ne $Umm){ $s.ummOpenAtCapture=$Umm }; $s }
$codec=Get-KmcChunk7ProductArchiveCodec
$G='44444444-4444-4444-8444-444444444444'
function Nat([string]$Id){ [ordered]@{Id=$Id;Standard=0.0;Move=0.5;Swift=0.0;Initiative=0.0;Reaction=0.0;ReactionsRemaining=1;LastSurpriseTicks=0} }
# A schema-3 mounted member as the previous writer (the pinned bridge's format) wrote it.
function Graph3($Slots,[string]$Area){ [ordered]@{SchemaVersion=3;CampaignId=$G;AreaId=$Area;GameTimeTicks=10000000;Policy='rider-principal-distinct-native-v1';RulesId='crpg-transport-v1'
 Pairs=@([ordered]@{PairId='11111111111141118111111111111111';Generation=1;ProfileId='medium-humanoid-horse-v1';Rider=(Nat $R);Mount=(Nat $M)});Participations=@();Slots=@($Slots);Combat=$null} }
# The member text of one writer version: 3 is the previous writer's graph; 4 is the candidate's production serializer over the codec's
# own decoding of that graph (what the current writer writes for that state).
function Member([int]$Version,$Slots,[string]$Area=('a'*32)){ $j=(Graph3 $Slots $Area)|ConvertTo-Json -Depth 20 -Compress; if($Version -eq 3){ return $j }
 $r=$codec.decode.Invoke($null,@([string]$j)); if($codec.kind.GetValue($r).ToString() -cne 'Current'){ throw ('fixture graph refused by the product codec: '+$codec.feedback.GetValue($r)) }
 [string]$codec.encode.Invoke($null,@($codec.data.GetValue($r))) }
# A versioned native save fixture: a header member and the mounted member. The tag only makes each fixture's bytes distinct.
function Write-Zip([string]$Path,[string]$Json,[string]$Tag,[string]$Encoding='utf8'){ Add-Type -AssemblyName System.IO.Compression; $s=[IO.File]::Open($Path,[IO.FileMode]::CreateNew,[IO.FileAccess]::ReadWrite,[IO.FileShare]::None); $z=$null
 try { $z=[IO.Compression.ZipArchive]::new($s,[IO.Compression.ZipArchiveMode]::Create,$false); foreach($m in @(@('header.json',('{"Name":"fixture","Type":"Manual","Tag":"'+$Tag+'"}')),@('kmc-mounted-state',$Json))){ $data=[Text.UTF8Encoding]::new($false).GetBytes($m[1]); if($m[0] -ceq 'kmc-mounted-state' -and $Encoding -ceq 'utf16'){ $data=[byte[]]([Text.Encoding]::Unicode.GetPreamble()+[Text.Encoding]::Unicode.GetBytes($m[1])) } elseif($m[0] -ceq 'kmc-mounted-state' -and $Encoding -ceq 'utf8bom'){ $data=[byte[]](@(0xEF,0xBB,0xBF)+$data) }; $w=$z.CreateEntry($m[0]).Open(); try { $w.Write($data,0,$data.Length) } finally { $w.Dispose() } } } finally { if($z){ $z.Dispose() }; $s.Dispose() }
 [ordered]@{sha=(Get-KmcSha256 $Path);length=(Get-Item -LiteralPath $Path).Length} }
# One retained resave: the written member (version, slots, area) and the producer's snapshot of its own write, which is its normalized read
# of a correct member at the CLAIMED version (default: the written one) and the expected area.
function Resave([string]$Root,[string]$Leaf,[int]$Version,$Slots,[string]$Tag,[string]$Area=('a'*32),[int]$Claim=0,[string]$Json=$null,[string]$Encoding='utf8'){
 if([string]::IsNullOrEmpty($Json)){ $Json=Member $Version $Slots $Area }; $a=Write-Zip (Join-Path $Root $Leaf) $Json $Tag $Encoding; $a.snapshot=((Member $(if($Claim){$Claim}else{$Version}) $Slots) | ConvertFrom-Json); $a }
function Write-Archive([string]$Path,[string]$Text){ [IO.File]::WriteAllBytes($Path,[Text.Encoding]::ASCII.GetBytes($Text)); [ordered]@{sha=(Get-KmcSha256 $Path);length=(Get-Item -LiteralPath $Path).Length} }
function Accept($Request,$Rows,$Game,$SaveRoot,$Parent){ try { Assert-KmcFinalize2UpgradeEvidence -Request $Request -Rows $Rows -GameResult $Game -SaveRoot $SaveRoot -EvidenceParent $Parent -LegacyInputSha256 $script:legacy; $true } catch { Write-Output ('      reader: '+$_.Exception.Message); $false } }
function Refuse($Request,$Rows,$Game,$SaveRoot,$Parent,[string]$Name){ try { Assert-KmcFinalize2UpgradeEvidence -Request $Request -Rows $Rows -GameResult $Game -SaveRoot $SaveRoot -EvidenceParent $Parent -LegacyInputSha256 $script:legacy; Check $false $Name } catch { Check $true $Name } }
function Kind($Rows,[string]$K){ @($Rows | Where-Object kind -CEQ $K)[0] }

$temp=Join-Path ([IO.Path]::GetTempPath()) ('kmc-f2-upgrade-'+[Guid]::NewGuid().ToString('N'))
try {
 # ---- producer -------------------------------------------------------------------------------------------------------
 $parent=Join-Path $temp 'runtime-evidence'; $pEv=Join-Path $parent '20991231-finalize-f2-test-p'; $pSave=Join-Path $temp 'p-saves'
 [void](New-Item -ItemType Directory -Force $pEv); [void](New-Item -ItemType Directory -Force $pSave)
 $quick=Write-Archive (Join-Path $pSave 'Quick_1.zks') 'legacy'; $script:legacy=$quick.sha
 $script:runId='20991231-finalize-f2-test-p'; $script:procId=100; $script:case='quick'
 $pRequest=[pscustomobject][ordered]@{runId=$script:runId;scenario='persistence-p05-load';persistenceCase='quick';upgradeChain=$true;finalize2Controls=$true;commit=('c'*40);dllSha256=('d'*64);evidenceRoot=$pEv
  persistenceLoad=[pscustomobject]@{fileName='Quick_1.zks';sha256=$quick.sha;area=('a'*32);gameId=$G}}
 $loaded=Bar @{14=$P}; $before=Bar @{13=''}; $placed=Bar @{13=$P}; $swapped=Bar @{9=$P;13=(A 9)}; $removedBar=Bar @{9='';13=(A 9)}
 $keptSlots=@((S $R 9 6),(S $R 0 7)); $goneSlots=@((S $R 0 7))
 # The historical base case: two schema-3 ZIP resaves (the previous writer's format, the pinned bridge's).
 $kept=Resave $pSave $ids.keptLeaf 3 $keptSlots 'base'; $gone=Resave $pSave $ids.removedLeaf 3 $goneSlots 'base'
 function Written([int]$O,[string]$Name,[string]$Leaf,$Arch,[int]$Index,$Bar,$Slots){ Row 'native-write-complete' ([ordered]@{ordinal=$O;name=$Name;path=(Join-Path $pSave $Leaf);sha256=$Arch.sha;length=$Arch.length;nativeType='Manual';
  nativeCallback=$true;operation='None';sourceSha256=$quick.sha;controlIndex=$Index;barBeforeSave=$Bar;scan=[ordered]@{publicHits=0;hitCount=0;members=5};snapshot=$Arch.snapshot}) }
 $pRows=@(
  (Row 'f2-cold-observed' ([ordered]@{contract='finalize-f2-upgrade-public-control-v1';role='producer';sourceSchema=2;savedRows=@((S $R 14 2),(S $R 15 3));liveRows=@((S $R 14 6),(S $R 0 7));
   actor=(Actor $loaded @(14) (Counters 0 1 0));retiredHelpersSelected=$false;identities=[ordered]@{publicControl=$P;mountShell=$ids.mountShell;dismountShell=$ids.dismountShell};legacyIndex=14;
   retiredRows=@([ordered]@{index=15;kind=3;now=''})})),
  (Row 'initial' $null),(Row 'movement-dispatched' $null),(Row 'movement-completed' $null),(Row 'attack-dispatched' $null),(Row 'attack-delivered' ([ordered]@{rules=1;rolls=1})),(Row 'usable-continuation-complete' $null),
  (Row 'f2-setup-removed-in-place' ([ordered]@{visibleBefore=(Vis $loaded);actor=(Actor $loaded @(14) (Counters 0 1 0))})),
  (Row 'f2-setup-freed-slot' ([ordered]@{watch=(W 30 $true);freedIndex=13;freedHeld=(A 13)})),
  (Row 'f2-placement-armed' ([ordered]@{autofill=$true;visibleBefore=(Vis $before);actor=(Actor $before @() (Counters 0 1 0))})),
  (Row 'f2-placement-visible' ([ordered]@{shown=$true;framesObserved=2;visible=(Vis $placed);actor=(Actor $placed @(13) (Counters 1 1 1) 'Mounted' @([ordered]@{index=13;frame=50;mainBarBefore=@($before | Select-Object -First 14)}))})),
  (Row 'f2-cycle-dismount-click' (Click $false 'bar-slot')),
  (Row 'f2-cycle-dismounted' (Actor $placed @(13) (Counters 1 1 1) 'Unmounted') 'Unmounted'),
  (Row 'f2-cycle-mount-click' (Click $true 'bar-slot') 'Unmounted'),
  (Row 'f2-cycle-mounted' ([ordered]@{watch=(W 12);actor=(Actor $placed @(13) (Counters 1 1 1))})),
  (Row 'f2-setup-swapped' ([ordered]@{from=13;to=9;movedKey=(A 9);barBefore=@($placed | Select-Object -First 14);barAfter=@($swapped | Select-Object -First 14)})),
  (Row 'f2-kept-before-save' ([ordered]@{watch=(W 30);rows=@((S $R 9 6),(S $R 0 7))})),
  (Row 'f2-write-requested' $null),
  (Written 1 'KMC_P01' $ids.keptLeaf $kept 9 $swapped @((S $R 9 6),(S $R 0 7))),
  (Row 'f2-setup-removed' $null),
  (Row 'f2-removed-before-save' ([ordered]@{watch=(W 30 $true);rows=@((S $R 0 7))})),
  (Row 'f2-write-requested' $null),
  (Written 2 $ids.removedName $ids.removedLeaf $gone -1 $removedBar @((S $R 0 7))),
  (Row 'f2-complete' ([ordered]@{disclosedSetup=@(1..5 | ForEach-Object { [ordered]@{action=$(if($_ -eq 3){'NativeMountedControlService.BeginLoadedWorld'}else{'edit '+$_})} });shots=@((Shot 'placed' $pEv),(Shot 'removed' $pEv))}))
 )
 $pRows=Copy-F2 $pRows; $pGame=[pscustomobject]@{processId=100}
 Check (Accept $pRequest $pRows $pGame $pSave $parent) 'producer: authentic old row, drawn first placement, cycle, swapped and removed archives accepted'
 function PNeg([scriptblock]$Mutate,[string]$Name){ $r=Copy-F2 $pRows; & $Mutate $r; Refuse $pRequest $r $pGame $pSave $parent $Name }
 PNeg { param($r) (Kind $r 'f2-placement-visible').detail.shown=$false } 'producer: a placement the bar did not draw refuses'
 PNeg { param($r) (Kind $r 'f2-placement-armed').detail.autofill=$false } 'producer: a placement event without the native autofill setting refuses'
 PNeg { param($r) (Kind $r 'movement-completed').relationship='Unmounted' } 'producer: an unmounted continuation row refuses'
 PNeg { param($r) (Kind $r 'f2-setup-swapped').relationship='Unmounted' } 'producer: an unmounted setup row refuses'
 $saved=$script:legacy; $script:legacy=$null; Refuse $pRequest (Copy-F2 $pRows) $pGame $pSave $parent 'producer: an input other than the authentic preview.211 Quick refuses'; $script:legacy=$saved
 PNeg { param($r) $v=(Kind $r 'f2-placement-visible').detail.visible.mainBar[13]; $v.key=(A 13); $v.settingsIndex=-1 } 'producer: the stale slot r03 saw refuses'
 $order=[Collections.ArrayList]::new(); $order.AddRange(@(Copy-F2 $pRows | ForEach-Object { $_ })); $ai=[array]::IndexOf(@($order|ForEach-Object{$_.kind}),'f2-placement-armed'); $x=Copy-F2 $order[$ai]; $x.kind='f2-interloper'; $order.Insert($ai+1,$x)
 Refuse $pRequest $order.ToArray() $pGame $pSave $parent 'producer: any observation between the placement event and the drawn bar refuses'
 PNeg { param($r) (Kind $r 'f2-cold-observed').detail.liveRows=@((S $R 14 2),(S $R 0 7)) } 'producer: an unmigrated old row refuses'
 PNeg { param($r) (Kind $r 'f2-cold-observed').detail.retiredRows[0].now=(A 1) } 'producer: a restored retired primary refuses'
 PNeg { param($r) (Kind $r 'f2-cold-observed').detail.retiredHelpersSelected=$true } 'producer: a run on the retired helpers refuses'
 PNeg { param($r) (Kind $r 'f2-kept-before-save').detail.watch.movedFrames=1 } 'producer: a control that moved before the kept save refuses'
 PNeg { param($r) @($r | Where-Object kind -CEQ 'native-write-complete')[0].detail.snapshot.Slots+=(S $R 3 6) } 'producer: an extra row in the kept archive refuses'
 PNeg { param($r) @($r | Where-Object kind -CEQ 'native-write-complete')[0].detail.scan.publicHits=1 } 'producer: a native member naming the public control refuses'
 PNeg { param($r) @($r | Where-Object kind -CEQ 'native-write-complete')[1].detail.snapshot.Slots=@((S $R 9 6),(S $R 0 7)) } 'producer: a removed archive that still holds the control refuses'
 PNeg { param($r) @($r | Where-Object kind -CEQ 'native-write-complete')[0].detail.sha256=('e'*64) } 'producer: archive bytes that differ from the observation refuse'
 PNeg { param($r) (Kind $r 'f2-setup-swapped').detail.barAfter[2]=(A 7) } 'producer: a swap that changed another slot refuses'
 PNeg { param($r) (Kind $r 'f2-complete').detail.disclosedSetup+=[pscustomobject]@{action='extra'} } 'producer: an undisclosed-count setup refuses'
 PNeg { param($r) (Kind $r 'f2-cycle-mount-click').detail.castDelta=0 } 'producer: a mount click without its admitted cast refuses'
 PNeg { param($r) (Kind $r 'f2-cycle-mount-click').detail.possible=$false } 'producer: a click the native slot did not admit refuses'
 PNeg { param($r) $c=(Kind $r 'f2-cycle-dismount-click').detail; $c.readyFrames=40; $c.waitStart=[pscustomobject]@{riderMoveCooldown=0.0} } 'producer: a wait with no native cooldown to explain it refuses'
 $waited=Copy-F2 $pRows; $c=(Kind $waited 'f2-cycle-mount-click').detail; $c.readyFrames=170; $c.waitStart=[pscustomobject]@{riderMoveCooldown=2.82}; Check (Accept $pRequest $waited $pGame $pSave $parent) 'producer: a mount click after the native Move cooldown returned is accepted'
 PNeg { param($r) (Kind $r 'f2-cycle-dismount-click').detail.commandBlueprint=$ids.mountShell } 'producer: a dismount click that queued the opposite shell refuses'
 PNeg { param($r) (Kind $r 'attack-delivered').detail.rules=0 } 'producer: a continuation without its native attack refuses'
 PNeg { param($r) (Kind $r 'f2-complete').detail.shots[0].sha256=('f'*64) } 'producer: a screenshot whose bytes differ refuses'
 $failed=@((Copy-F2 $pRows)+@((Copy-F2 (Row 'assertion-failed' $null)))); Refuse $pRequest $failed $pGame $pSave $parent 'producer: a recorded observer failure refuses'
 [IO.File]::WriteAllBytes((Join-Path $pSave 'stray.zks'),[byte[]](1)); Refuse $pRequest (Copy-F2 $pRows) $pGame $pSave $parent 'producer: an extra archive in the producer root refuses'; Remove-Item -LiteralPath (Join-Path $pSave 'stray.zks')
 # The producer's evidence, as the consumer's reader finds it.
 $pRequest | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $pEv 'runtime-request.json') -Encoding UTF8
 @($pRows | ForEach-Object { $_ | ConvertTo-Json -Depth 40 -Compress }) | Set-Content -LiteralPath (Join-Path $pEv 'persistence-observations.jsonl') -Encoding UTF8
 [ordered]@{status='PASS'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $pEv 'runtime-result.json') -Encoding UTF8

 # ---- consumer -------------------------------------------------------------------------------------------------------
 $cEv=Join-Path $parent '20991231-finalize-f2-test-c'; $cSave=Join-Path $temp 'c-saves'
 [void](New-Item -ItemType Directory -Force $cEv); [void](New-Item -ItemType Directory -Force $cSave)
 Copy-Item -LiteralPath (Join-Path $pSave $ids.keptLeaf) -Destination $cSave; Copy-Item -LiteralPath (Join-Path $pSave $ids.removedLeaf) -Destination $cSave
 $script:runId='20991231-finalize-f2-test-c'; $script:procId=200; $script:case='manual'
 $cRequest=[pscustomobject][ordered]@{runId=$script:runId;scenario='persistence-p05-load';persistenceCase='manual';upgradeChain=$true;finalize2Controls=$true;commit=('c'*40);dllSha256=('d'*64);evidenceRoot=$cEv
  persistenceLoad=[pscustomobject]@{fileName=$ids.keptLeaf;internalName='KMC_P01';sha256=$kept.sha;length=$kept.length;area=('a'*32);gameId=$G;gameName='cvb'};persistenceAlternate=[pscustomobject]@{fileName=$ids.removedLeaf;internalName='KMC_F2_REMOVED';sha256=$gone.sha;length=$gone.length;area=('a'*32);gameId=$G;gameName='cvb'}}
 $cRows=@(
  (Row 'initial' $null),
  (Row 'f2-cold-observed' ([ordered]@{contract='finalize-f2-upgrade-public-control-v1';role='consumer';sourceSchema=3;savedRows=@((S $R 9 6),(S $R 0 7));liveRows=@((S $R 0 7),(S $R 9 6));
   actor=(Actor $swapped @(9) (Counters 0 0 0));retiredHelpersSelected=$false;identities=[ordered]@{publicControl=$P;mountShell=$ids.mountShell;dismountShell=$ids.dismountShell}})),
  (Row 'movement-dispatched' $null),(Row 'movement-completed' $null),(Row 'attack-dispatched' $null),(Row 'attack-delivered' ([ordered]@{rules=1;rolls=1})),(Row 'usable-continuation-complete' $null),
  (Row 'f2-cold-visible' ([ordered]@{visible=(Vis $swapped);strings=(Strings)})),
  (Row 'f2-cycle-dismount-click' (Click $false 'bar-slot')),
  (Row 'f2-cycle-dismounted' (Actor $swapped @(9) (Counters 0 0 0) 'Unmounted') 'Unmounted'),
  (Row 'f2-cycle-mount-click' (Click $true 'bar-slot') 'Unmounted'),
  (Row 'f2-cycle-mounted' ([ordered]@{watch=(W 12);actor=(Actor $swapped @(9) (Counters 0 0 0));strings=(Strings)})),
  (Row 'f2-load-requested' $null),
  (Row 'f2-removed-loaded' ([ordered]@{settled=$true;savedRows=@((S $R 0 7));liveRows=@((S $R 0 7));actor=(Actor $removedBar @() (Counters 0 0 0))})),
  (Row 'f2-removed-ticks' ([ordered]@{watch=(W 60 $true);reselectVia='33333333-3333-3333-3333-333333333333'})),
  (Row 'f2-removed-reselected' ([ordered]@{visible=(Vis $removedBar);watch=(W 80 $true)})),
  (Row 'f2-removed-dismount-click' (Click $false 'drawer-entry')),
  (Row 'f2-removed-mount-click' (Click $true 'drawer-entry') 'Unmounted'),
  (Row 'f2-removed-cycled' ([ordered]@{watch=(W 110 $true);actor=(Actor $removedBar @() (Counters 0 0 0));strings=(Strings)})),
  (Row 'f2-complete' ([ordered]@{disclosedSetup=@();shots=@((Shot 'cold-kept' $cEv $false),(Shot 'cold-removed' $cEv $false))}))
 )
 $cRows=Copy-F2 $cRows; $cGame=[pscustomobject]@{processId=200}
 Check (Accept $cRequest $cRows $cGame $cSave $parent) 'consumer: restored and drawn slot, cycle, removed control remembered across load, reselection and a control cycle accepted'
 function CNeg([scriptblock]$Mutate,[string]$Name){ $r=Copy-F2 $cRows; & $Mutate $r; Refuse $cRequest $r $cGame $cSave $parent $Name }
 CNeg { param($r) (Kind $r 'f2-removed-loaded').detail.actor.indices=@(13) } 'consumer: a removed control the load put back refuses'
 CNeg { param($r) (Kind $r 'f2-removed-loaded').detail.actor.counters.initialPlacementObservations=1 } 'consumer: a first-acquisition attempt on the removed load refuses'
 CNeg { param($r) (Kind $r 'f2-cold-observed').detail.actor.counters.initialPlacementObservations=1 } 'consumer: a placement attempt on the kept load refuses'
 CNeg { param($r) (Kind $r 'f2-cold-observed').detail.actor.bar[3]=(A 7) } 'consumer: a restored bar that differs from the saved one refuses'
 CNeg { param($r) (Kind $r 'f2-cold-observed').detail.actor.indices=@(13) } 'consumer: a control restored away from its saved slot refuses'
 CNeg { param($r) $e=(Kind $r 'f2-cold-visible').detail.visible.mainBar[9]; $e.key='' } 'consumer: a restored control the bar does not draw refuses'
 CNeg { param($r) (Kind $r 'f2-cycle-mounted').detail.strings.keys[0].present=$false } 'consumer: an unresolved key after the cold load refuses'
 CNeg { param($r) (Kind $r 'f2-cold-visible').detail.strings.controls[2].hidden=$false } 'consumer: an exposed delivery shell refuses'
 CNeg { param($r) $e=(Kind $r 'f2-removed-reselected').detail.visible.mainBar[9]; $e.key=$P } 'consumer: a reselected bar drawing the removed control refuses'
 CNeg { param($r) (Kind $r 'f2-removed-ticks').detail.watch.reinsertedFrames=1 } 'consumer: a reinsertion during update ticks refuses'
 CNeg { param($r) (Kind $r 'f2-removed-ticks').detail.reselectVia=$null } 'consumer: a reselection that never left the rider refuses'
 CNeg { param($r) (Kind $r 'f2-removed-loaded').relationship='Unmounted' } 'consumer: an unmounted removed-archive load refuses'
 [ordered]@{status='FAIL'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $pEv 'runtime-result.json') -Encoding UTF8; Refuse $cRequest (Copy-F2 $cRows) $cGame $cSave $parent 'consumer: a producer that did not pass refuses'; [ordered]@{status='PASS'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $pEv 'runtime-result.json') -Encoding UTF8
 CNeg { param($r) (Kind $r 'f2-removed-mount-click').detail.route='bar-slot' } 'consumer: a removed-control cycle that claims a bar slot refuses'
 CNeg { param($r) (Kind $r 'f2-complete').detail.disclosedSetup=@([pscustomobject]@{action='repair'}) } 'consumer: any consumer setup edit refuses'
 $wrote=@((Copy-F2 $cRows)+@((Copy-F2 (Row 'native-write-complete' $null)))); Refuse $cRequest $wrote $cGame $cSave $parent 'consumer: a consumer that wrote a save refuses'
 Refuse $cRequest (Copy-F2 $cRows) ([pscustomobject]@{processId=100}) $cSave $parent 'consumer: the producer''s own process refuses'
 $other=Copy-F2 $cRequest; $other.persistenceAlternate.sha256=('0'*64); Refuse $other (Copy-F2 $cRows) $cGame $cSave $parent 'consumer: inputs that no recorded producer wrote refuse'
 $cand=Copy-F2 $cRequest; $cand.dllSha256=('9'*64); $cr=Copy-F2 $cRows; foreach($x in $cr){ $x.dll=('9'*64) }; Refuse $cand $cr $cGame $cSave $parent 'consumer: a consumer on another candidate than its producer refuses'
 CNeg { param($r) (Kind $r 'f2-complete').detail.shots[0].ummOpenAtCapture=$true } 'consumer: a view captured under the mod-manager overlay refuses'

 # ---- R13-F2 (round 18), R18-F3 (round 19): the actual mounted member of BOTH retained resaves, through the same-candidate producer and consumer -
 # Each chain is a complete synthetic producer (its own save root, retained Quick and two ZIP resaves, its recorded evidence) and the consumer
 # that staged its two files. Every refusal below keeps the file identity consistent: the recorded and selected SHA-256 and length are the
 # bytes on disk, so only the archive member can refuse. Offline fixtures; none of this is a native save or load.
 function New-Chain([string]$Tag,[scriptblock]$Make){
  $ps=Join-Path $temp ('p-'+$Tag); $cs=Join-Path $temp ('c-'+$Tag); $ev=Join-Path $parent ('20991231-finalize-f2-test-p-'+$Tag)
  foreach($d in @($ps,$cs,$ev)){ [void](New-Item -ItemType Directory -Force $d) }; Copy-Item -LiteralPath (Join-Path $pSave 'Quick_1.zks') -Destination $ps
  $made=@(& $Make $ps); $rows=Copy-F2 $pRows; $w=@($rows | Where-Object kind -CEQ 'native-write-complete')
  foreach($i in 0,1){ $leaf=@($ids.keptLeaf,$ids.removedLeaf)[$i]; $w[$i].detail.path=(Join-Path $ps $leaf); $w[$i].detail.sha256=$made[$i].sha; $w[$i].detail.length=$made[$i].length; $w[$i].detail.snapshot=(Copy-F2 $made[$i].snapshot); Copy-Item -LiteralPath (Join-Path $ps $leaf) -Destination $cs }
  $pRequest | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $ev 'runtime-request.json') -Encoding UTF8
  @($rows | ForEach-Object { $_ | ConvertTo-Json -Depth 40 -Compress }) | Set-Content -LiteralPath (Join-Path $ev 'persistence-observations.jsonl') -Encoding UTF8
  [ordered]@{status='PASS'} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $ev 'runtime-result.json') -Encoding UTF8
  $q=Copy-F2 $cRequest; $q.persistenceLoad.sha256=$made[0].sha; $q.persistenceLoad.length=$made[0].length; $q.persistenceAlternate.sha256=$made[1].sha; $q.persistenceAlternate.length=$made[1].length
  [pscustomobject]@{pRows=$rows;pSave=$ps;cSave=$cs;cRequest=$q}
 }
 function Normalized([int]$V){ $r=Copy-F2 $cRows; (Kind $r 'f2-cold-observed').detail.sourceSchema=$V; ,$r }
 function RefuseWith($Request,$Rows,$Game,$SaveRoot,[string]$Expect,[string]$Name){
  try { Assert-KmcFinalize2UpgradeEvidence -Request $Request -Rows $Rows -GameResult $Game -SaveRoot $SaveRoot -EvidenceParent $parent -LegacyInputSha256 $script:legacy; Check $false $Name }
  catch { $ok=$_.Exception.Message -match $Expect; if(-not $ok){ Write-Output ('      reader: '+$_.Exception.Message) }; Check $ok ($Name+' ('+$_.Exception.Message+')') } }
 $hist=New-Chain 'historical' { param($dir) (Resave $dir $ids.keptLeaf 3 $keptSlots 'h'),(Resave $dir $ids.removedLeaf 3 $goneSlots 'h') }
 $curr=New-Chain 'current' { param($dir) (Resave $dir $ids.keptLeaf 4 $keptSlots 'c'),(Resave $dir $ids.removedLeaf 4 $goneSlots 'c') }
 Check (Accept $pRequest $hist.pRows $pGame $hist.pSave $parent) 'producer: historical schema-3 ZIP resaves (members decoded by the product codec, snapshots the decoded graphs) accepted'
 Check (Accept $hist.cRequest (Normalized 3) $cGame $hist.cSave $parent) 'consumer: the historical schema-3 resaves consumed by a build normalizing to 3 accepted'
 Check (Accept $pRequest $curr.pRows $pGame $curr.pSave $parent) 'producer: same-candidate schema-4 ZIP resaves (production serializer members, StepTravel) accepted'
 Check (Accept $curr.cRequest (Normalized 4) $cGame $curr.cSave $parent) 'consumer: same-candidate schema-4 resaves consumed with normalized graph 4 accepted'
 RefuseWith $curr.cRequest (Normalized 3) $cGame $curr.cSave 'normalized graph version differs' 'consumer: normalized graph 3 over schema-4 resave bytes refuses'
 RefuseWith $hist.cRequest (Normalized 4) $cGame $hist.cSave 'normalized graph version differs' 'consumer: normalized graph 4 over schema-3 resave bytes refuses'
 $p5=Copy-F2 $curr.pRows; (Kind $p5 'native-write-complete').detail.snapshot.SchemaVersion=5; Refuse $pRequest $p5 $pGame $curr.pSave $parent 'producer: an unsupported resave schema 5 refuses'
 $plain=New-Chain 'plain' { param($dir) foreach($x in @(@($ids.keptLeaf,$keptSlots,'kept'),@($ids.removedLeaf,$goneSlots,'removed'))){ $a=Write-Archive (Join-Path $dir $x[0]) ($x[2]+' plain text'); $a.snapshot=((Member 4 $x[1]) | ConvertFrom-Json); $a } }
 RefuseWith $pRequest $plain.pRows $pGame $plain.pSave 'is not a ZIP save archive' 'producer: plain-text resaves refuse despite matching recorded hash and length'
 RefuseWith $plain.cRequest (Normalized 4) $cGame $plain.cSave 'is not a ZIP save archive' 'consumer: plain-text inputs refuse despite matching selected and recorded hash and length'
 $crossed=New-Chain 'crossed' { param($dir) (Resave $dir $ids.keptLeaf 3 $keptSlots 'x' -Claim 4),(Resave $dir $ids.removedLeaf 3 $goneSlots 'x' -Claim 4) }
 RefuseWith $pRequest $crossed.pRows $pGame $crossed.pSave 'written as schema 3' 'producer: schema-3 bytes attributed to a schema-4 write refuse (hash and length match)'
 RefuseWith $crossed.cRequest (Normalized 4) $cGame $crossed.cSave 'written as schema 3' 'consumer: schema-3 bytes attributed to schema-4 producer writes refuse (hash and length match)'
 function NoStep($Slots){ $graph=(Member 4 $Slots) | ConvertFrom-Json; $graph.PSObject.Properties.Remove('StepTravel'); $graph | ConvertTo-Json -Depth 20 -Compress }
 $missing=New-Chain 'missing' { param($dir) (Resave $dir $ids.keptLeaf 4 $keptSlots 'm' -Json (NoStep $keptSlots)),(Resave $dir $ids.removedLeaf 4 $goneSlots 'm' -Json (NoStep $goneSlots)) }
 RefuseWith $pRequest $missing.pRows $pGame $missing.pSave 'refused by the product codec' 'producer: schema-4 members missing required StepTravel refuse (hash and length match)'
 RefuseWith $missing.cRequest (Normalized 4) $cGame $missing.cSave 'refused by the product codec' 'consumer: schema-4 members missing required StepTravel refuse (hash and length match)'
 $other=New-Chain 'area' { param($dir) (Resave $dir $ids.keptLeaf 4 $keptSlots 'a' ('b'*32)),(Resave $dir $ids.removedLeaf 4 $goneSlots 'a' ('b'*32)) }
 RefuseWith $pRequest $other.pRows $pGame $other.pSave 'retained area and campaign' 'producer: valid schema-4 members of another area under the expected snapshots refuse'
 RefuseWith $other.cRequest (Normalized 4) $cGame $other.cSave 'differs from the decoded archive member' 'consumer: valid schema-4 inputs of another area under their producer snapshots refuse'
 $rowsDiffer=New-Chain 'slots' { param($dir) (Resave $dir $ids.keptLeaf 4 $keptSlots 'r' -Json (Member 4 @((S $R 8 6),(S $R 0 7)))),(Resave $dir $ids.removedLeaf 4 $goneSlots 'r') }
 RefuseWith $pRequest $rowsDiffer.pRows $pGame $rowsDiffer.pSave 'archive member: rows are' 'producer: a kept member whose slot rows differ from the observed rows refuses'

 # R19-F3 (round 20): the production byte semantics. The UTF-8 chains above are the positives; the same graphs encoded as UTF-16LE with
 # its byte-order mark, with matching recorded and selected descriptors, are refused by the strict UTF-8 conversion before the codec runs.
 $utf16=New-Chain 'utf16' { param($dir) (Resave $dir $ids.keptLeaf 4 $keptSlots 'u' -Encoding 'utf16'),(Resave $dir $ids.removedLeaf 4 $goneSlots 'u' -Encoding 'utf16') }
 RefuseWith $pRequest $utf16.pRows $pGame $utf16.pSave 'not valid UTF-8' 'producer: the same schema-4 graphs encoded as UTF-16LE with a byte-order mark refuse (hash and length match)'
 RefuseWith $utf16.cRequest (Normalized 4) $cGame $utf16.cSave 'not valid UTF-8' 'consumer: the same schema-4 graphs encoded as UTF-16LE with a byte-order mark refuse (hash and length match)'
 $bom=New-Chain 'utf8bom' { param($dir) (Resave $dir $ids.keptLeaf 4 $keptSlots 'b' -Encoding 'utf8bom'),(Resave $dir $ids.removedLeaf 4 $goneSlots 'b' -Encoding 'utf8bom') }
 RefuseWith $pRequest $bom.pRows $pGame $bom.pSave 'refused by the product codec \(Invalid\)' 'producer: UTF-8 members preceded by a byte-order mark refuse as the product refuses them (U+FEFF kept)'
 RefuseWith $bom.cRequest (Normalized 4) $cGame $bom.cSave 'refused by the product codec \(Invalid\)' 'consumer: UTF-8 members preceded by a byte-order mark refuse as the product refuses them (U+FEFF kept)'

 # ---- the declared producer/consumer bridge: real git commits and source trees, a synthetic producer and suite ----------
 $head=(git -C $repo rev-parse HEAD).Trim(); $tree=(git -C $repo rev-parse 'HEAD:src').Trim()
 $suites=Join-Path $temp 'suites'; [void](New-Item -ItemType Directory -Force $suites)
 [ordered]@{repository=[ordered]@{commit='ff1f2e5a1200b3f2ecfe3be04304a08768e9e280'};package=[ordered]@{sha256=('4'*64);dllSha256=('5'*64);dllMvid='m-producer'}} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $suites 'p-suite.json') -Encoding UTF8; $pSuiteSha=Get-KmcSha256 (Join-Path $suites 'p-suite.json')
 [ordered]@{commit='ff1f2e5a1200b3f2ecfe3be04304a08768e9e280';dllSha256=('5'*64);dllMvid='m-producer';persistenceCase='quick';scenario='persistence-p05-load';upgradeChain=$true;finalize2Controls=$true;qualificationSuite=[ordered]@{suiteId='p-suite';snapshotSha256=$pSuiteSha};persistenceLoad=$pRequest.persistenceLoad} | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath (Join-Path $pEv 'runtime-request.json') -Encoding UTF8
 [ordered]@{status='PASS';modsRestored=$true;workingRestored=$true;baselineImmutable=$true;saveProtectionPassed=$true;saveWriteAllowlistPassed=$true} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $pEv 'runtime-result.json') -Encoding UTF8
 [ordered]@{repository=[ordered]@{commit=$head};package=[ordered]@{dllSha256=('d'*64);dllMvid='m-consumer'}} | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath (Join-Path $suites 'c-suite.json') -Encoding UTF8
 $bRequest=Copy-F2 $cRequest; $bRequest.commit=$head; $bRequest | Add-Member -NotePropertyName dllMvid -NotePropertyValue 'm-consumer'; $bRequest | Add-Member -NotePropertyName qualificationSuite -NotePropertyValue ([pscustomobject]@{suiteId='c-suite';snapshotSha256=(Get-KmcSha256 (Join-Path $suites 'c-suite.json'))})
 $bRows=Copy-F2 $cRows; foreach($x in $bRows){ $x.source=$head }
 function NewBridge(){ [pscustomobject][ordered]@{producerRunId='20991231-finalize-f2-test-p';producerCommit='ff1f2e5a1200b3f2ecfe3be04304a08768e9e280';producerDllSha256=('5'*64);producerDllMvid='m-producer';producerSuiteId='p-suite';producerSuiteSha256=$pSuiteSha;producerPackageSha256=('4'*64)
   riderId=$R;mountId=$M;gameId=$G;gameName='cvb';area=('a'*32)
   kept=[pscustomobject]@{fileName=$ids.keptLeaf;internalName='KMC_P01';sha256=$kept.sha;length=$kept.length};removed=[pscustomobject]@{fileName=$ids.removedLeaf;internalName='KMC_F2_REMOVED';sha256=$gone.sha;length=$gone.length}
   consumerSourceTree=$tree;changedSourceFiles=@(git -C $repo diff --name-only ff1f2e5a1200b3f2ecfe3be04304a08768e9e280 $head -- src)} }
 function BAccept($Req,$Rows,$B){ try { Assert-KmcFinalize2UpgradeEvidence -Request $Req -Rows $Rows -GameResult $cGame -SaveRoot $cSave -EvidenceParent $parent -Bridge $B -RepoRoot $repo -SuiteRoot $suites; $true } catch { Write-Output ('      reader: '+$_.Exception.Message); $false } }
 function BRefuse($Req,$Rows,$B,[string]$Name){ try { Assert-KmcFinalize2UpgradeEvidence -Request $Req -Rows $Rows -GameResult $cGame -SaveRoot $cSave -EvidenceParent $parent -Bridge $B -RepoRoot $repo -SuiteRoot $suites; Check $false $Name } catch { Check $true $Name } }
 Check (BAccept $bRequest $bRows (NewBridge)) 'bridge: the declared producer, archives, consumer src tree and suite admit a corrected diagnostic consumer'
 $x=NewBridge; $x.producerRunId='20991231-finalize-f2-other'; BRefuse $bRequest $bRows $x 'bridge: an unlisted producer refuses'
 $x=NewBridge; $x.consumerSourceTree=('0'*40); BRefuse $bRequest $bRows $x 'bridge: an unlisted consumer source refuses'
 $x=NewBridge; $x.changedSourceFiles=@($x.changedSourceFiles | Select-Object -First 1); BRefuse $bRequest $bRows $x 'bridge: a source change outside the declared files refuses'
 $x=NewBridge; $x.producerDllSha256=('7'*64); BRefuse $bRequest $bRows $x 'bridge: a wrong producer identity refuses'
 $x=NewBridge; $x.producerPackageSha256=('3'*64); BRefuse $bRequest $bRows $x 'bridge: a producer package its suite does not freeze refuses'
 $x=NewBridge; $x.kept.sha256=('8'*64); BRefuse $bRequest $bRows $x 'bridge: a changed kept archive refuses'
 $x=NewBridge; $k0=$x.kept; $x.kept=$x.removed; $x.removed=$k0; BRefuse $bRequest $bRows $x 'bridge: swapped archives refuse'
 $q=Copy-F2 $bRequest; $q.persistenceAlternate.length=1; BRefuse $q $bRows (NewBridge) 'bridge: a consumer input of another length refuses'
 $q=Copy-F2 $bRequest; $q.dllMvid='m-other'; BRefuse $q $bRows (NewBridge) 'bridge: a consumer DLL the suite does not freeze refuses'
 $cGameSaved=$cGame; $cGame=[pscustomobject]@{processId=100}; BRefuse $bRequest $bRows (NewBridge) 'bridge: the bridged consumer in the producer''s own process refuses'; $cGame=$cGameSaved
 [ordered]@{status='FAIL';modsRestored=$true;workingRestored=$true;baselineImmutable=$true;saveProtectionPassed=$true;saveWriteAllowlistPassed=$true} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $pEv 'runtime-result.json') -Encoding UTF8; BRefuse $bRequest $bRows (NewBridge) 'bridge: a producer that did not pass refuses'
 [ordered]@{status='PASS';modsRestored=$true;workingRestored=$false;baselineImmutable=$true;saveProtectionPassed=$true;saveWriteAllowlistPassed=$true} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $pEv 'runtime-result.json') -Encoding UTF8; BRefuse $bRequest $bRows (NewBridge) 'bridge: a producer without exact restoration refuses'
 [ordered]@{status='PASS';modsRestored=$true;workingRestored=$true;baselineImmutable=$true;saveProtectionPassed=$true;saveWriteAllowlistPassed=$true} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $pEv 'runtime-result.json') -Encoding UTF8
 $pRequest | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $pEv 'runtime-request.json') -Encoding UTF8
 [IO.File]::WriteAllBytes((Join-Path $cSave $ids.keptLeaf),[Text.Encoding]::ASCII.GetBytes('changed')); Refuse $cRequest (Copy-F2 $cRows) $cGame $cSave $parent 'consumer: a changed input archive refuses'
} finally { if(Test-Path -LiteralPath $temp){ Remove-Item -LiteralPath $temp -Recurse -Force } }

# ---- source contracts the route depends on ------------------------------------------------------------------------------
function Src([string]$Relative){ [IO.File]::ReadAllText((Join-Path $repo $Relative)) }
$controls=Src 'src/KingmakerMountedCombat/Integration/NativeMountedControlService.cs'
$composition=Src 'src/KingmakerMountedCombat/CompositionRoot.cs'
$removal=Src 'src/KingmakerMountedCombat/Integration/MountedRemovalPreparation.cs'
$protocol=Src 'src/KingmakerMountedCombat/Diagnostics/RuntimeProtocol.cs'
$isolation=Src 'src/KingmakerMountedCombat/Diagnostics/PersistenceIsolationBootstrap.cs'
$gameResult=Src 'scripts/runtime/Test-RuntimeGameResult.ps1'
$requestValidator=Src 'scripts/runtime/Test-RuntimeRequest.ps1'
$runner=Src 'scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1'
# The capture implementation lives in the service's toolbar partial since the toolbar lifecycle was extracted.
$controlsToolbar=Src 'src/KingmakerMountedCombat/Integration/NativeMountedControlService.Toolbar.cs'
$captureAt=$controlsToolbar.IndexOf('internal SavedMountedSlot[] CapturePersistentSlots(bool legacySchema = false')
Check ($captureAt-ge0) 'removal safeguard: the slot capture implementation is found'
$capture=if($captureAt-ge0){$controlsToolbar.Substring($captureAt)}else{''}
Check ($capture.Length-ge400-and$capture.Substring(0,400).Contains('if (PersistentRowsSuppressed != null && PersistentRowsSuppressed()) return result.ToArray();')) 'removal safeguard: the slot capture emits no control or placement row while suppressed, before any row is built'
Check ($composition.Contains('nativeControls.PersistentRowsSuppressed = () => removalPreparation.CleanupSaveInFlight;')) 'removal safeguard: suppression is bound to the removal cleanup save'
Check ($removal.Contains('internal bool CleanupPending => pendingSave != null;') -and $removal.Contains('internal bool CleanupSaveInFlight => CleanupPending &&') -and $removal.Contains('ReferenceEquals(persistence.ActiveSaveRequested, pendingSave);')) 'removal safeguard: only the exact cleanup save in flight suppresses rows, including after a timeout'
Check ($protocol.Contains('if (Finalize2Controls.HasValue && (Finalize2Controls != true || UpgradeChain != true))') -and $protocol.Contains('else if (IsFinalize2UpgradeConsumer)')) 'the compiled request admits F2 only beside the upgrade chain, with its consumer''s second archive'
Check ($isolation.Contains('if (request.IsFinalize2UpgradeProducer)') -and $isolation.Contains('InitialSha256 = removed.Sha256, Writable = false')) 'the isolated save root declares the producer''s second output writable and the consumer''s copy read-only'
Check ($isolation.Contains("request.OwnedPairs?.IsAreaOverwrite(request.PersistenceCase) == true ||") -and $isolation.Contains('request.IsFinalize2UpgradeConsumer ? 2 : 1;')) 'the consumer''s isolated enumeration expects its two archives (r06 refused a single-archive expectation)'
Check ($gameResult.Contains("elseif(`$f2Upgrade-and`$request.persistenceCase-ceq'quick'){2}") -and $gameResult.Contains("elseif(`$f2Upgrade-and`$request.persistenceCase-ceq'manual'){2}")) 'the game-result quotas are two writes for the producer and two loads for the consumer'
Check ($requestValidator.Contains("throw 'The F2 public-control chain is an explicit true opt-in beside the upgrade chain only.'") -and $requestValidator.Contains("elseif(`$second-and`$f2Consumer){'Manual_2_KMC_F2_REMOVED.zks'}")) 'the external request validator pins the F2 flag and the removed archive leaf'
Check ($runner.Contains("-ArtifactRole upgrade-removed-manual") -and $runner.Contains("if(-not`$UpgradeChain){throw 'The F2 public-control chain runs only on the upgrade chain.'}")) 'the runner stages the removed archive only from its exact role, on the upgrade chain'
# -SkipRetainedBridge (round 18, used by the focused candidate gate): the section below reads the frozen r05 run's retained receipts
# and archives from the lab and pins the consumer source tree of that bridge; it is lab- and tree-specific, not candidate-bound.
if($SkipRetainedBridge){ Write-Output '    SKIP the retained r05 bridge declaration (frozen lab receipts and pinned bridge source tree)' } else {
# ---- the real declaration against r05's retained receipts and archives, and the frozen consumer source ----------------
$rb=Get-KmcFinalize2ProducerBridge; $lab=Get-KmcLabRoot
$r5=Join-Path $lab ('runtime-evidence\'+$rb.producerRunId)
# The run is a recording of the game: nothing else can stand in for it. Without it the result is neither a pass nor a fault of the reader.
if(-not(Test-Path -LiteralPath (Join-Path $r5 'runtime-request.json') -PathType Leaf)){
    Write-Output ('F2 upgrade readers: PASS='+$script:pass+' FAIL='+$script:fail+'; MISSING INPUT: the recorded run '+$rb.producerRunId+' is not in runtime-evidence. Its bridge declaration was not judged. -SkipRetainedBridge runs the rest alone.')
    exit $(if($script:fail-ne0){1}else{2})
}
$r5req=Get-Content -LiteralPath (Join-Path $r5 'runtime-request.json') -Raw | ConvertFrom-Json
$r5res=Get-Content -LiteralPath (Join-Path $r5 'runtime-result.json') -Raw | ConvertFrom-Json
$r5rows=@(Get-Content -LiteralPath (Join-Path $r5 'persistence-observations.jsonl') | ForEach-Object { $_ | ConvertFrom-Json }); $r5w=@($r5rows | Where-Object kind -CEQ 'native-write-complete')
Check ($r5req.commit -ceq $rb.producerCommit -and $r5req.dllSha256 -ceq $rb.producerDllSha256 -and $r5req.dllMvid -ceq $rb.producerDllMvid -and $r5req.qualificationSuite.suiteId -ceq $rb.producerSuiteId -and $r5req.qualificationSuite.snapshotSha256 -ceq $rb.producerSuiteSha256) 'real bridge: the declared producer identity is r05''s own request'
Check ($r5res.status -ceq 'PASS' -and $r5res.modsRestored -and $r5res.workingRestored -and $r5res.baselineImmutable -and $r5res.saveProtectionPassed -and $r5res.saveWriteAllowlistPassed) 'real bridge: r05 passed with exact restoration'
Check ($r5w.Count -eq 2 -and $r5w[0].detail.sha256 -ceq $rb.kept.sha256 -and $r5w[1].detail.sha256 -ceq $rb.removed.sha256 -and [long]$r5w[0].detail.length -eq $rb.kept.length -and [long]$r5w[1].detail.length -eq $rb.removed.length -and $r5rows[0].rider.Id -ceq $rb.riderId -and $r5rows[0].mount.Id -ceq $rb.mountId) 'real bridge: the declared archives and actors are r05''s two native outputs'
$r5saves=Join-Path $lab ('runtime-staging\persistence-'+$rb.producerRunId+'\Saved Games')
Check ((Get-KmcSha256 (Join-Path $r5saves $rb.kept.fileName)) -ceq $rb.kept.sha256 -and (Get-KmcSha256 (Join-Path $r5saves $rb.removed.fileName)) -ceq $rb.removed.sha256 -and (Get-Item -LiteralPath (Join-Path $r5saves $rb.kept.fileName)).Length -eq $rb.kept.length -and (Get-Item -LiteralPath (Join-Path $r5saves $rb.removed.fileName)).Length -eq $rb.removed.length) 'real bridge: r05''s retained archives still hold exactly the declared bytes'
Check ((git -C $repo rev-parse 'HEAD:src').Trim() -ceq $rb.consumerSourceTree -and ((@(git -C $repo diff --name-only $rb.producerCommit HEAD -- src) | Sort-Object) -join '|') -ceq ((@($rb.changedSourceFiles) | Sort-Object) -join '|')) 'real bridge: the checked-out src is the declared consumer tree, differing from F2f only in the two diagnostics files'
$fixtures=[IO.File]::ReadAllText((Join-Path $repo 'scripts\runtime\PersistenceSaveFixtures.ps1'))
$call=@($fixtures -split "`n" | Where-Object { $_ -match 'Assert-KmcFinalize2UpgradeEvidence ' })
Check ($call.Count -eq 1 -and $call[0] -notmatch '-Bridge|-RepoRoot|-SuiteRoot|-LegacyInputSha256') 'the acceptance call passes no declaration, root or input override: only the one exact bridge and the real repository/suites apply'
}
Write-Output ('F2 upgrade readers: PASS='+$script:pass+' FAIL='+$script:fail)
if($script:fail -ne 0){ exit 1 }
