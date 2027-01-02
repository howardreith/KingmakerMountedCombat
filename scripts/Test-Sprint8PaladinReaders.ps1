# Sprint 8 reader: synthetic positive and negative checks. No game, no build. A reader-only assertion is never native evidence.
param()
$ErrorActionPreference='Stop'
. (Join-Path $PSScriptRoot 'runtime\RuntimeHarness.Common.ps1')
$script:pass=0;$script:fail=0
function Check([bool]$Condition,[string]$Name){ if($Condition){$script:pass++;Write-Output ('    PASS '+$Name)}else{$script:fail++;Write-Output ('    FAIL '+$Name)} }
function Copy-S8($Value){ $Value | ConvertTo-Json -Depth 30 | ConvertFrom-Json }
function New-S8Pet([int]$Rank,[int]$Celestial=0,[int]$Greater=0,[int]$Sr=0,[string[]]$Reduction=@()){
 $levels=@(0,2,3,3,4,5,6,6,7,8,9,9,10,11,12,12,13,14,15,15,16)
 [pscustomobject]@{id='pet';blueprint='4016c7db400ab721ff125aef9e65e202';master='owner';characterLevel=$levels[$Rank];canLevelUp=$false;intelligence=6;intelligenceBond=1;upgrade=$true;celestial=$Celestial;greaterCelestial=$Greater;spellResistance=$Sr;reductionSources=@($Reduction);smiteFact=[int]($Celestial+$Greater);smiteAbility=($Celestial+$Greater -gt 0);smiteUses=[int]($Celestial+$Greater)} }
function New-S8Mount([int]$Level,[int]$Uses,$Pet){ [pscustomobject]@{id='owner';paladinLevel=$Level;rank=$Level;size='Medium';weaponBond=$false;weaponUpgradeRanks=0;weaponAbilities=0;weaponResources=0;mountBond=$true;mountChoice='Horse';addPetFacts=1;ownedPets=1;callAbility=$true;callUses=1;callMax=$Uses;pet=$Pet;bondSelectionFact=$false} }
function New-S8Weapon([int]$Upgrades){ [pscustomobject]@{id='owner';paladinLevel=9;rank=0;weaponBond=$true;weaponUpgradeRanks=$Upgrades;weaponAbilities=2;weaponResources=2;mountBond=$false;mountChoice=$null;addPetFacts=0;ownedPets=0;callAbility=$false;callUses=0;pet=$null;bondSelectionFact=$true} }
function New-S8Offer([hashtable]$Items){ [pscustomobject]@{level=5;completeBeforeChoice=$false;items=@($Items.Keys|ForEach-Object{[pscustomobject]@{guid=$_;canSelect=$Items[$_]}})} }
$refusal=@([pscustomobject]@{name='x';accepted=$false})
$bond=New-S8Offer @{'1c7cdc1605554954f838d85bbdd22d90'=$true;'b14c9d27e6a3480fa97e03d5c18f6a42'=$true}
$medium=New-S8Offer @{'d97c20e5a84b4f16b3e87a1604cd2f95'=$true;'47ea1f96b0c24d38a6f5d2c83e917b04'=$false;'472091361cf118049a2b4339c4ea836a'=$false}
function New-S8MountRow(){ [pscustomobject]@{levels=@([pscustomobject]@{nextLevel=5;DivineBondSelection=$bond;DivineMountSelection=$medium;DivineMountSelectionIllegalAttempts=$refusal;DivineMountSelectionDuplicateAccepted=$false;DivineBondSelectionIllegalAttempts=@();DivineBondSelectionDuplicateAccepted=$false;after=(New-S8Mount 5 1 (New-S8Pet 5))});
 petCommits=@(1..8|ForEach-Object{[pscustomobject]@{committed=$true}});
 boundaries=[pscustomobject]@{'8'=[pscustomobject]@{after=New-S8Mount 8 1 (New-S8Pet 8)};'9'=[pscustomobject]@{after=New-S8Mount 9 2 (New-S8Pet 9)};
  '11'=[pscustomobject]@{after=New-S8Mount 11 2 (New-S8Pet 11 1 0 0 @('AddDamageResistancePhysical=5','AddDamageResistanceEnergy=10','AddDamageResistanceEnergy=10','AddDamageResistanceEnergy=10'))};'13'=[pscustomobject]@{after=New-S8Mount 13 3 (New-S8Pet 13 0 1 0 @('AddDamageResistancePhysical=10','AddDamageResistanceEnergy=15','AddDamageResistanceEnergy=15','AddDamageResistanceEnergy=15'))};
  '15'=[pscustomobject]@{after=New-S8Mount 15 3 (New-S8Pet 15 0 1 26 @('AddDamageResistancePhysical=10','AddDamageResistanceEnergy=15','AddDamageResistanceEnergy=15','AddDamageResistanceEnergy=15'))};'17'=[pscustomobject]@{after=New-S8Mount 17 4 (New-S8Pet 17 0 1 28 @('AddDamageResistancePhysical=10','AddDamageResistanceEnergy=15','AddDamageResistanceEnergy=15','AddDamageResistanceEnergy=15'))}}} }
function Accepts([scriptblock]$Check,$Value){ try{ & $Check $Value; $true }catch{ Write-Output ('      '+$_.Exception.Message); $false } }
function Refuses([scriptblock]$Check,$Value,[string]$Name){ try{ & $Check $Value; Check $false ('refused: '+$Name) }catch{ Check $true ('refused: '+$Name) } }
# A number that was not measured is refused by the message that names it, never by a later sum that happens not to fit. Absent, null, an empty text and a text are tried.
function Unmeasured([scriptblock]$Check,[scriptblock]$New,[scriptblock]$Where,[string]$Field,[string]$Name){
 foreach($kind in 'without','null','empty text','text'){
  $value=Copy-S8 (& $New); $record=& $Where $value; $was=$record.$Field
  if($kind -ceq 'without'){ $record.PSObject.Properties.Remove($Field) }else{ $record.$Field=$(switch($kind){ 'null' {$null} 'empty text' {''} 'text' {[string]$was} }) }
  $said=''; try{ & $Check $value }catch{ $said=$_.Exception.Message }
  Check ($said -clike ('*measured no '+$Field)) ('refused by name: '+$Name+', '+$Field+' '+$kind+$(if($said -cnotlike '*measured no*'){' (said: '+$said+')'}))
 }
}
$row=New-S8MountRow
Check (Accepts ${function:Assert-KmcS8MountCase} $row) 'a complete mount progression is accepted'
$r=Copy-S8 $row; $r.levels[0].after.weaponBond=$true; Refuses ${function:Assert-KmcS8MountCase} $r 'a hidden weapon bond on the mount path'
$r=Copy-S8 $row; $r.levels[0].after.weaponUpgradeRanks=1; Refuses ${function:Assert-KmcS8MountCase} $r 'a weapon upgrade regranted on the mount path'
$r=Copy-S8 $row; $r.boundaries.'8'.after.ownedPets=2; Refuses ${function:Assert-KmcS8MountCase} $r 'a second animal'
$r=Copy-S8 $row; $r.boundaries.'9'.after.rank=2; Refuses ${function:Assert-KmcS8MountCase} $r 'the Ranger''s reduced rate'
$r=Copy-S8 $row; $r.boundaries.'11'.after.pet.characterLevel=2; Refuses ${function:Assert-KmcS8MountCase} $r 'available experience without an actual pet level'
$r=Copy-S8 $row; $r.boundaries.'15'.after.pet.spellResistance=0; Refuses ${function:Assert-KmcS8MountCase} $r 'no spell resistance at 15'
$r=Copy-S8 $row; $r.boundaries.'11'.after.pet.celestial=0; Refuses ${function:Assert-KmcS8MountCase} $r 'no celestial facts at 11'
$r=Copy-S8 $row; $r.boundaries.'13'.after.pet.celestial=1; Refuses ${function:Assert-KmcS8MountCase} $r 'both celestial tiers at once'
$r=Copy-S8 $row; $r.boundaries.'9'.after.callMax=1; Refuses ${function:Assert-KmcS8MountCase} $r 'a missing call use'
$r=Copy-S8 $row; $r.levels[0].DivineMountSelection.items=@($r.levels[0].DivineMountSelection.items|ForEach-Object{$_.canSelect=$true;$_}); Refuses ${function:Assert-KmcS8MountCase} $r 'a Medium rider offered the Riding Dog'
$r=Copy-S8 $row; $r.levels[0].DivineMountSelectionIllegalAttempts[0].accepted=$true; Refuses ${function:Assert-KmcS8MountCase} $r 'an illegal choice the controller accepted'
$r=Copy-S8 $row; $r.levels[0].DivineMountSelectionIllegalAttempts=@(); Refuses ${function:Assert-KmcS8MountCase} $r 'a Medium choice with no illegal attempt'
$r=Copy-S8 $row; $r.levels[0].DivineMountSelectionDuplicateAccepted=$true; Refuses ${function:Assert-KmcS8MountCase} $r 'a duplicate selection'
$r=Copy-S8 $row; $r.boundaries.PSObject.Properties.Remove('15'); Refuses ${function:Assert-KmcS8MountCase} $r 'a missing observation is not a PASS'
$w=[pscustomobject]@{levels=@([pscustomobject]@{nextLevel=5;DivineBondSelection=$bond;after=(New-S8Weapon 0)});final=(New-S8Weapon 2)}
$w.final.paladinLevel=9
Check (Accepts ${function:Assert-KmcS8WeaponCase} $w) 'a complete weapon path is accepted'
$r=Copy-S8 $w; $r.final.ownedPets=1; Refuses ${function:Assert-KmcS8WeaponCase} $r 'an animal on the weapon path'
$r=Copy-S8 $w; $r.final.weaponUpgradeRanks=0; Refuses ${function:Assert-KmcS8WeaponCase} $r 'lost weapon upgrades'
$r=Copy-S8 $w; $r.levels[0].DivineBondSelection.completeBeforeChoice=$true; Refuses ${function:Assert-KmcS8WeaponCase} $r 'a level that never waited for the choice'
Check ((Get-KmcPhase3dEvidenceDispatch 52 'sprint8-paladin-mount-rt').validator -ceq 'Assert-KmcSprint8PaladinEvidence') 'schema 52 dispatches to the Sprint 8 reader'
foreach($s in 'sprint8-paladin-choice-rt','sprint8-paladin-mount-rt','sprint8-paladin-dog-rt','sprint8-paladin-mixed-rt','sprint8-paladin-celestial-rt'){ Check (Test-KmcPhase3dSchemaRegistration 52 $s) ($s+' registers schema 52'); Check (Test-KmcCompoundRuntimeScenario $s) ($s+' is a compound scenario') }
Check (-not (Test-KmcPhase3dSchemaRegistration 51 'sprint8-paladin-mount-rt')) 'a Sprint 7 schema is refused for a Sprint 8 scenario'
Check (-not (Test-KmcPhase3dSchemaRegistration 52 'sprint7-charge-rt')) 'the Sprint 8 schema is refused for a Sprint 7 scenario'
Check ('paladin-bond-exploration-manual' -cin (Get-KmcChunk7PersistenceCases)) 'the Paladin save case is registered'
$tbPet=[pscustomobject]@{blueprint=$script:KmcS8HorseUnit;master='o';intelligenceBond=1;intelligence=6;characterLevel=9}
$tbOwner=[pscustomobject]@{id='o';weaponBond=$false;weaponUpgradeRanks=0;weaponAbilities=0;weaponResources=0;mountBond=$true;mountChoice='Horse';addPetFacts=1;callAbility=$true;ownedPets=1;rank=11;paladinLevel=11;pet=$tbPet}
function New-S8Far([bool]$Clicked,[int]$Dummy,[switch]$Empty){ $st={[pscustomobject]@{marked=$false;uses=1;mountSwift=0;riderStandard=0;turnStatus='Preparing';commands=@()}}; [pscustomobject]@{canTarget=$false;needsApproach=$true;clicked=$Clicked;refusals=1;feedback='Celestial Smite: move the pair into range first.';mountMoved=0;before=(& $st);after=(& $st)} }
function New-S8Tb { [pscustomobject]@{before=$tbOwner;final=$tbOwner;removalReferences=@('unit X [1] is the KMC Horse','character O [2] has the KMC Divine Mount bond');
 call=[pscustomobject]@{availableAfterSelect=$true;clicked=$true;usesBefore=2;usesAfter=1;distanceBefore=12;distanceAfter=1.6;standard=6};mounted=$true;
 callWhileMounted=[pscustomobject]@{available=$false;clicked=$false;reason='Your mount is already with you.';usesBefore=1;usesAfter=1};
 smite=[pscustomobject]@{clicked=$true;usesBefore=1;usesAfter=0;marked=$true;mountSwiftAfter=6;riderStandardBefore=0;riderStandardAfter=0;canEndTurnAfter=$true;nextTurnReached=$true;markOnNextTurn=$true;usesOnNextTurn=0;charismaBonus=2;additionalDamageUnmarked=0;additionalDamageMarked=9;attackBonusUnmarked=8;attackBonusMarked=10};
 charge=[pscustomobject]@{clicked=$true;result='Success';sequenceLawful=$true;chargeRules=1;riderStandard=6;riderMove=3;buffCount=1;stillMarked=$true};
 mountAttack=[pscustomobject]@{clicked=$true;rules=1;additionalDamage=9};targetDestroyed=$true;combatCleared=$true;dismounted=$true;unmountedFar=[pscustomobject]@{needsApproach=$false;canTarget=$true};
 smiteFarPreparing=(New-S8Far $false -1);smiteMovedAway=(New-S8Far $true 1 -Empty);
 smiteFarWhileMoving=[pscustomobject]@{movingAtClick=$true;canTarget=$false;clicked=$false;refusals=1;feedback='Celestial Smite: move the pair into range first.';sameMoveCommand=$true;movingAfterClick=$true;travelled=4;before=[pscustomobject]@{uses=1;mountSwift=0;riderStandard=0;turnStatus='Acting'};after=[pscustomobject]@{uses=1;mountSwift=0;riderStandard=0;marked=$false}};
 smiteActing=[pscustomobject]@{turnStatus='Acting';clicked=$true;marked=$true;usesAfter=0;mountSwiftAfter=6;riderStandardAfter=0;firstTargetMarkRetired=$true;before=[pscustomobject]@{uses=1;riderStandard=0}}} }
Check (Accepts ${function:Assert-KmcS8TurnBasedCase} (New-S8Tb)) 'the turn-based Paladin neighbor is accepted'
foreach($name in 'additionalDamageUnmarked','additionalDamageMarked','attackBonusUnmarked','attackBonusMarked','charismaBonus','usesBefore','usesAfter','usesOnNextTurn'){ Unmeasured ${function:Assert-KmcS8TurnBasedCase} ${function:New-S8Tb} { param($v) $v.smite } $name 'the turn-based Smite' }
foreach($name in 'rules','additionalDamage'){ Unmeasured ${function:Assert-KmcS8TurnBasedCase} ${function:New-S8Tb} { param($v) $v.mountAttack } $name 'the mount''s clicked attack' }
Unmeasured ${function:Assert-KmcS8TurnBasedCase} ${function:New-S8Tb} { param($v) $v.final.pet } 'characterLevel' 'the mount at the end'
$r=Copy-S8 (New-S8Tb); $r.mountAttack.additionalDamage=$null; $r.final.pet.characterLevel=$null; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a clicked attack and a last level that nobody measured, equal as two zeros'
$r=Copy-S8 (New-S8Tb); $r.mountAttack.additionalDamage=0; $r.final.pet.characterLevel=0; $r.smite.additionalDamageMarked=0; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a mount with no Hit Dice at the end'
$r=New-S8Tb; $r.call.usesAfter=2; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a Call that spent nothing'
$r=New-S8Tb; $r.callWhileMounted.available=$true; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a Call offered while mounted'
$r=New-S8Tb; $r.smite.riderStandardAfter=6; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a Smite paid from the rider''s Standard'
$r=New-S8Tb; $r.charge.chargeRules=2; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'two charge attacks'
$r=New-S8Tb; $r.mountAttack.additionalDamage=0; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a mount attack without the mark''s damage'
$r=New-S8Tb; $r.callWhileMounted.reason='You have no mount to call.'; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a mounted refusal for another reason'
$r=New-S8Tb; $r.smite.usesOnNextTurn=1; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a Smite use returned by the next turn'
$r=New-S8Tb; $r.smiteFarPreparing.clicked=$true; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a far click that was accepted'
$r=New-S8Tb; $r.smiteFarPreparing.mountMoved=2; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a mount that moved after a refusal'
$r=New-S8Tb; $r.smiteFarPreparing.after.uses=0; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a refusal that spent the use'
$r=New-S8Tb; $r.smiteFarPreparing.feedback=''; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a silent refusal'
$r=New-S8Tb; $r.smiteMovedAway.after.commands=@('UnitUseAbility'); Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a resident request after its target moved away'
$r=New-S8Tb; $r.smiteMovedAway.after.marked=$true; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a stale mark after the target moved away'
$r=New-S8Tb; $r.smiteFarWhileMoving.sameMoveCommand=$false; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a refusal that replaced the pair move'
$r=New-S8Tb; $r.smiteFarWhileMoving.refusals=0; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a silent refusal while Acting'
$rtFar=[pscustomobject]@{needsApproach=$true;canTarget=$false;clicked=$false;refusals=1;feedback='Celestial Smite: move the pair into range first.';before=[pscustomobject]@{uses=1};after=[pscustomobject]@{uses=1;marked=$false;commands=@('UnitMoveTo')}}
Check (Accepts ${function:Assert-KmcS8RealTimeFar} $rtFar) 'the real-time far refusal is accepted beside the brain''s own move'
$rtFar.after.commands=@('UnitUseAbility'); Refuses ${function:Assert-KmcS8RealTimeFar} $rtFar 'a far Smite command that survives in real time'
Unmeasured ${function:Assert-KmcS8TurnBasedCase} ${function:New-S8Tb} { param($v) $v.smiteActing } 'usesAfter' 'the Smite while Acting'
Unmeasured ${function:Assert-KmcS8TurnBasedCase} ${function:New-S8Tb} { param($v) $v.smiteActing.before } 'uses' 'before the Smite while Acting'
$r=New-S8Tb; $r.smiteActing.marked=$false; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'no effect while Acting'
$r=New-S8Tb; $r.unmountedFar.canTarget=$false; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'an unmounted Smite that lost its approach'
$r=New-S8Tb; $r.smite.marked=$false; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a Smite never delivered (the a02 defect)'
$r=New-S8Tb; $r.smite.attackBonusMarked=8; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a mark with no Charisma to hit'
$r=New-S8Tb; $r.targetDestroyed=$false; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'an unverified target'
$r=New-S8Tb; $r.removalReferences=@(); Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'a removal scan that missed the owner'
Check (((Get-KmcSprint8Cases 'sprint8-paladin-tb') -join ',') -ceq 'S8-tb') 'the turn-based selection is registered'
Check (Test-KmcPhase3dSchemaRegistration 52 'sprint8-paladin-tb') 'schema 52 registers the turn-based selection'
function New-S8TierPet([int]$Hd){ $t=if($Hd -ge 11){@(0,0,1,15,'AddDamageResistancePhysical=10')}elseif($Hd -ge 5){@(0,1,0,10,'AddDamageResistancePhysical=5')}else{@(1,0,0,5,$null)}; $s=@(1..3|ForEach-Object{'AddDamageResistanceEnergy='+$t[3]}); if($t[4]){$s+=$t[4]}; [pscustomobject]@{characterLevel=$Hd;lesserCelestial=$t[0];celestial=$t[1];greaterCelestial=$t[2];reductionSources=$s} }
foreach($hd in 1,4,5,10,11,14){ Check (Accepts { param($p) Assert-KmcS8Tier $p 'test' } (New-S8TierPet $hd)) (''+$hd+' Hit Dice takes its table row') }
$p=New-S8TierPet 9; $p.celestial=0; $p.greaterCelestial=1; Refuses { param($v) Assert-KmcS8Tier $v 'test' } $p 'a tier from the owner level above the pet''s Hit Dice'
$p=New-S8TierPet 11; $p.celestial=1; Refuses { param($v) Assert-KmcS8Tier $v 'test' } $p 'two tiers at once'
$p=New-S8TierPet 11; $p.reductionSources=@($p.reductionSources)+'AddDamageResistancePhysical=5'; Refuses { param($v) Assert-KmcS8Tier $v 'test' } $p 'a duplicated DR'
$p=New-S8TierPet 4; $p.reductionSources=@($p.reductionSources)+'AddDamageResistancePhysical=5'; Refuses { param($v) Assert-KmcS8Tier $v 'test' } $p 'DR below 5 Hit Dice'
function New-S8Read([string]$L,[int]$D,[int]$H,[string[]]$S,[int]$U){ [pscustomobject]@{label=$L;additionalDamage=$D;hitDice=$H;sources=@($S);uses=$U} }
function New-S8Smite(){ [pscustomobject]@{mountA='a';mountB='b';targetX='x';targetY='y';usesAtStart=[pscustomobject]@{a=1;b=1};bMayMarkX=[pscustomobject]@{canTarget=$true};aMayRemarkX=[pscustomobject]@{canTarget=$false};aMayMarkYAfterExpiry=[pscustomobject]@{canTarget=$true};aMarkHoursLeft=24.0;usesAtEnd=[pscustomobject]@{a=0;b=0};aRested=[pscustomobject]@{uses=1;sourcesOnX=@('a','b')};
 reads=@((New-S8Read 'a-x-unmarked' 0 1 @() 1),(New-S8Read 'a-x-own-mark' 1 1 @('a') 0),(New-S8Read 'b-x-a-mark-only' 0 12 @('a') 1),(New-S8Read 'a-x-both-marks' 1 1 @('a','b') 0),(New-S8Read 'b-x-both-marks' 12 12 @('a','b') 0),(New-S8Read 'a-x-after-rest' 1 1 @('a','b') 1),(New-S8Read 'a-x-after-changing-target' 0 1 @('b') 0),(New-S8Read 'a-y-current' 1 1 @('a') 0),(New-S8Read 'b-x-keeps-its-mark' 12 12 @('b') 0),(New-S8Read 'b-y-a-mark-only' 0 12 @('a') 0),(New-S8Read 'b-x-removed' 0 12 @() 0),(New-S8Read 'a-y-expired' 0 1 @() 0)) } }
Check (Accepts ${function:Assert-KmcS8SmiteCase} (New-S8Smite)) 'complete smite ownership evidence is accepted'
$s=Copy-S8 (New-S8Smite); ($s.reads|Where-Object label -ceq 'b-x-a-mark-only').additionalDamage=12; Refuses ${function:Assert-KmcS8SmiteCase} $s 'B taking a bonus from A''s mark'
foreach($label in 'a-x-unmarked','b-x-a-mark-only','a-x-own-mark'){ foreach($name in 'additionalDamage','hitDice','uses'){ Unmeasured ${function:Assert-KmcS8SmiteCase} ${function:New-S8Smite} { param($v) $v.reads|Where-Object label -ceq $label } $name $label } }
$s=Copy-S8 (New-S8Smite); $s.bMayMarkX.canTarget=$false; Refuses ${function:Assert-KmcS8SmiteCase} $s 'A''s mark blocking B'
$s=Copy-S8 (New-S8Smite); ($s.reads|Where-Object label -ceq 'a-x-after-changing-target').sources=@('a','b'); Refuses ${function:Assert-KmcS8SmiteCase} $s 'two current targets for one mount'
$s=Copy-S8 (New-S8Smite); ($s.reads|Where-Object label -ceq 'b-x-keeps-its-mark').sources=@(); Refuses ${function:Assert-KmcS8SmiteCase} $s 'A changing target erasing B''s mark'
foreach($name in 'a','b'){ Unmeasured ${function:Assert-KmcS8SmiteCase} ${function:New-S8Smite} { param($v) $v.usesAtEnd } $name 'the uses at the end' }
$s=Copy-S8 (New-S8Smite); $s.usesAtEnd.b=1; Refuses ${function:Assert-KmcS8SmiteCase} $s 'a use refunded without a rest'
# A number that nobody measured is no zero, in the real-time control and after a cold load as in the two readers above.
function New-S8Control { [pscustomobject]@{inField=[pscustomobject]@{owner=$true;pet=$true;profile='medium-humanoid-horse-v1'};call=[pscustomobject]@{available=$true;distanceBefore=12;distanceAfter=1.6;usesBefore=2;usesAfter=1};
 mounted=$true;mountedProfile='medium-humanoid-horse-v1';callWhileMounted=[pscustomobject]@{available=$false};movedMetres=6;riderWithMount=0.1;attack=[pscustomobject]@{clicked=$true;riderAttacks=2;mounted=$true};dismounted=$true;
 outsideParty=[pscustomobject]@{playerFaction=$false;entry=@('WeaponBondFeature')};fallen=[pscustomobject]@{conscious=$false;callAvailable=$false;consciousAfter=$true;callAvailableAfter=$true;petBefore='p';petAfter='p'};
 whileDisabled=[pscustomobject]@{applied=$false;entry=@()};
 smite=[pscustomobject]@{marked=$true;canTarget=$true;usesBefore=1;usesAfter=0;markExpires=$true;charismaBonus=2;petHitDice=9;attackBonusUnmarked=8;attackBonusMarked=10;additionalDamageUnmarked=0;additionalDamageMarked=9}} }
Check (Accepts ${function:Assert-KmcS8ControlCase} (New-S8Control)) 'the real-time control is accepted, its unmarked attack with a measured zero'
foreach($name in 'additionalDamageUnmarked','additionalDamageMarked','attackBonusUnmarked','attackBonusMarked','charismaBonus','petHitDice','usesBefore','usesAfter'){
 Unmeasured ${function:Assert-KmcS8ControlCase} ${function:New-S8Control} { param($v) $v.smite } $name 'the real-time control'
}
# An attack bonus may lawfully end at zero (-2 and a Charisma bonus of 2): only the measurement itself tells such a zero from a missing one.
$r=Copy-S8 (New-S8Control); $r.smite.attackBonusUnmarked=-2; $r.smite.attackBonusMarked=0; Check (Accepts ${function:Assert-KmcS8ControlCase} $r) 'a real-time control from -2 to a measured 0 is accepted'
foreach($none in $null,''){ $r.smite.attackBonusMarked=$none; Refuses ${function:Assert-KmcS8ControlCase} $r 'the same control when that 0 was never measured' }
$r=Copy-S8 (New-S8Tb); $r.smite.attackBonusUnmarked=-2; $r.smite.attackBonusMarked=0; Check (Accepts ${function:Assert-KmcS8TurnBasedCase} $r) 'a turn-based Smite from -2 to a measured 0 is accepted'
foreach($none in $null,''){ $r.smite.attackBonusMarked=$none; Refuses ${function:Assert-KmcS8TurnBasedCase} $r 'the same Smite when that 0 was never measured' }
# The case that used to pass: nothing measured at all for the two damages, and a mount that adds nothing.
$r=Copy-S8 (New-S8Control); $r.smite.additionalDamageMarked=$null; $r.smite.additionalDamageUnmarked=$null; $r.smite.petHitDice=0; Refuses ${function:Assert-KmcS8ControlCase} $r 'a real-time control in which no damage was measured'
$r=Copy-S8 (New-S8Control); $r.smite.additionalDamageUnmarked=9; Refuses ${function:Assert-KmcS8ControlCase} $r 'a bonus on the unmarked attack as well'
function New-S8Cold { $owner=New-S8Mount 5 0 (New-S8Pet 5); $high=New-S8Mount 15 0 (New-S8Pet 15 0 1 26 @('AddDamageResistanceEnergy=15','AddDamageResistanceEnergy=15','AddDamageResistanceEnergy=15','AddDamageResistancePhysical=10')); $high.pet|Add-Member lesserCelestial 0; $high.pet.smiteUses=0
 $old=New-S8Weapon 1; $after=New-S8Weapon 2; $after.paladinLevel=10; $old.bondSelectionFact=$false
 [pscustomobject]@{paladinBondCold=[pscustomobject]@{oldWeaponFound=$true;owner=$owner;ownerPetIsPairMount=$true;restoredProfile='medium-humanoid-horse-v1';resolvedProfile='medium-humanoid-horse-v1';highOwner=$high;
  smite=[pscustomobject]@{markedUnits=@('x');sources=@('pet');additionalDamage=12;petHitDice=12};oldWeapon=$old;oldWeaponAfter=$after;oldWeaponNextLevel=[pscustomobject]@{level=10}}} }
$cold={param($o) Assert-KmcSprint8PaladinPersistence $o $true}
Check (Accepts $cold (New-S8Cold)) 'a cold load with its mark is accepted'
foreach($name in 'additionalDamage','petHitDice'){ Unmeasured $cold ${function:New-S8Cold} { param($v) $v.paladinBondCold.smite } $name 'the cold load' }
Unmeasured $cold ${function:New-S8Cold} { param($v) $v.paladinBondCold.highOwner.pet } 'smiteUses' 'the cold load'
$r=Copy-S8 (New-S8Cold); $r.paladinBondCold.smite.additionalDamage=$null; $r.paladinBondCold.smite.petHitDice=$null; Refuses $cold $r 'a cold load in which neither was measured'
Write-Output ('TOTAL PASS='+$script:pass+' FAIL='+$script:fail)
if($script:fail -ne 0){ throw 'Sprint 8 reader checks failed.' }
