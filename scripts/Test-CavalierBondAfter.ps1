[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Synthetic fixture and reader checks only.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/RuntimeArtifactManifestEvidence.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')
. (Join-Path $PSScriptRoot 'cavalier/New-CavalierPlanSample.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCockatriceProbe.cs, CavalierChargeProbe.cs, CavalierPlanWorld.cs, CavalierOrderWorld.cs, CavalierOrderWorldSix.cs, CavalierOrderGround.cs, CavalierArcheryWorld.cs, CavalierFlameWorld.cs, CavalierBreadthWorld.cs, CavalierOwnWorld.cs, CavalierPlanProbe.cs
foreach ($id in '01','02','03','04') {
    $run = 'cav08-plan-bond-after-' + $id
    $selection = Get-KmcCavalierPlanSelection $run
    Check ($selection.name -ceq 'bond-after' -and (Get-KmcCavalierPlannedScenario $run) -ceq 'cavalier-plan' -and !(Test-KmcOwnWriter $run)) "$run is listed, read only"
}
Check ($null -ne (Reason { Get-KmcCavalierPlanSelection 'cav08-plan-bond-after-05' })) 'Unlisted run refused'
function Invalid-Step([string]$Name, [scriptblock]$Edit) {
    $doc = ConvertFrom-Json -InputObject $selection.text
    & $Edit $doc
    Check ($null -ne (Reason { Assert-KmcCavalierPlanDocument $doc })) "Refuse $Name"
}
Invalid-Step 'unrelated plan' { param($d) $d.name='lion-share' }
Invalid-Step 'different class' { param($d) $d.steps[1].class='Ranger' }
Invalid-Step 'unbounded advancement' { param($d) $d.steps[1].to=9 }
Invalid-Step 'missing class' { param($d) $d.steps[1].PSObject.Properties.Remove('class') }
Invalid-Step 'bench foundation owner' { param($d) $d.steps[2].actor='owner' }
Invalid-Step 'bench in turn-based mode' { param($d) $d.steps[0].turnBased=$true }

$sample = New-KmcPlanSample $kmc $run
# The built engine must accept the same exact plan and step properties as the launcher.
$flags = [Reflection.BindingFlags]'Static,NonPublic'
$engine = $kmc.GetType('KingmakerMountedCombat.Diagnostics.RuntimeAutomationHost',$true)
$delivery = [Activator]::CreateInstance($kmc.GetType('KingmakerMountedCombat.Diagnostics.CavalierPlanSelection',$true))
foreach ($key in $selection.Keys) { $delivery.$key = $selection[$key] }
$listed = $engine.GetMethod('PlanListed',$flags)
$document = $listed.Invoke($null,@($delivery.PSObject.BaseObject,$run))
$checked = 0
foreach ($step in $document.GetValue('steps')) {
    $engine.GetMethod('PlanCheckShape',$flags).Invoke($null,(,$step.PSObject.BaseObject))
    $checked++
}
Check ($checked -eq 5) 'Compiled engine accepts the five declared steps'
Check ($null -ne (Reason { $listed.Invoke($null,@($delivery.PSObject.BaseObject,'cav08-plan-bond-after-05')) })) 'Compiled engine refuses an unlisted run'
function Read-Bond([scriptblock]$Edit, [string]$Json=$sample) {
    $e = ConvertFrom-Json -InputObject $Json
    $p = $e.game.cavalierIsolatedCold.combatFixture.plan
    if ($e.reports.Count) { throw ($e.reports -join ',') }
    & $Edit $p.steps[1].result $p.steps[2].result $p
    return Reason { Assert-KmcCavalierPlanEvidence $e.request $e.game.cavalierIsolatedCold; Assert-KmcPlanFinalControls $e.game $e.request }
}
$why = Read-Bond {}
Check (!$why) "OFFLINE: manual levels at Paladin 5, HD plateau at 6, automatic at 7, return and ride. $why"
$why = Read-Bond {} (New-KmcPlanSample $kmc $run 'horse-stays')
Check ($why -and $why.Contains('Paladin 7 horseActive')) "OFFLINE: refuse a world where the Horse stayed. $why"
function Reject-Bond([string]$Name, [string]$Expected, [scriptblock]$Change) {
    $why = Read-Bond $Change
    Check ($why -and $why.Contains($Expected)) ("Refuse $Name" + $(if (!$why -or !$why.Contains($Expected)) { " ($why)" }))
}
Reject-Bond 'a later Cavalier level' 'Native builder 4' { param($d) $d.levels[3].class='CavalierClass' }
Reject-Bond 'weapon bond' 'DivineBondSelection choice' { param($d) $d.levels[4].choices[0]='DivineBondSelection=WeaponBondFeature' }
Reject-Bond 'new mount' 'DivineMountSelection choice' { param($d) $d.levels[4].choices[1]='DivineMountSelection=DivineMountHorseFeature' }
Reject-Bond 'duplicate grant' 'could be chosen twice' { param($d) $d.levels[4].DivineMountSelectionDuplicateAccepted=$true }
Reject-Bond 'accepted illegal mount' 'illegal choice' { param($d) $d.levels[4].DivineMountSelectionIllegalAttempts[0].accepted=$true }
Reject-Bond 'premature stacking' 'Paladin 4 rank' { param($d) $d.advancement[3].settled.rank=5 }
Reject-Bond 'lost Cavalier rank' 'Paladin 5 rank' { param($d) $d.advancement[4].settled.rank=5 }
Reject-Bond 'double advancement' 'Paladin 6 rank' { param($d) $d.advancement[5].settled.rank=8 }
Reject-Bond 'wrapped rank' 'Paladin 7 rank' { param($d) $d.advancement[6].settled.rank=@(8) }
Reject-Bond 'rank substituted for HD' 'Paladin 6 hd' { param($d) $d.advancement[5].settled.hd=7 }
Reject-Bond 'uncommitted pet level' 'Pet commit committed' { param($d) $d.advancement[4].petLevels[1].committed=$false }
Reject-Bond 'commit on other pet' 'Pet commit identity' { param($d,$b,$p) $d.advancement[4].petLevels[0].before.id=$p.units.ownerMount.id }
Reject-Bond 'pet commit on plateau' 'extra pet commit' { param($d) $d.advancement[5].petLevels=$d.advancement[4].petLevels }
Reject-Bond 'missing manual levels' 'manual handoff' { param($d) $d.advancement[4].petLevels=@() }
Reject-Bond 'extra pet' 'owned pets' { param($d,$b,$p) $d.advancement[4].settled.owned+=$p.units.ownerMount.id }
Reject-Bond 'a stray Horse without a master' 'Paladin 5 Horses in the world' { param($d) $d.advancement[4].settled.horses+='stray' }
Reject-Bond 'his Horse gone from the world' 'does not hold his Horse' { param($d,$b,$p) $b.returned.horses=@($p.units.ownerMount.id) }
Reject-Bond 'the owner''s Horse gone from the world' 'does not hold his Horse' { param($d,$b,$p) $b.away.horses=@($p.units.riderMount.id) }
Reject-Bond 'new pet source' 'single pet source' { param($d) $d.advancement[4].settled.sources+=$d.baseline.sources[0] }
Reject-Bond 'stale source' 'Paladin 7 source' { param($d,$b,$p) $d.second.sources[0].pet=$p.units.ownerMount.id }
Reject-Bond 'swapped pet with same blueprint' 'Paladin 5 linked' { param($d,$b,$p) $d.advancement[4].settled.linked=$p.units.ownerMount.id }
Reject-Bond 'swapped object with same id' 'Paladin 5 same' { param($d) $d.advancement[4].settled.same=$false }
Reject-Bond 'wrong XP rate' 'Level 6 XP' { param($d) $d.advancement[5].rate=150 }
Reject-Bond 'no second pass' 'delayed second' { param($d) $d.second.frame=$d.advancement[6].settled.frame }
Reject-Bond 'second grant' 'Second settlement' { param($d) $d.secondCommits=@($d.advancement[4].petLevels[0]) }
Reject-Bond 'missing remote hire' 'Paladin 7 remote' { param($d,$b) $b.away.remote=@() }
Reject-Bond 'unchanged field roster' 'Paladin 7 field' { param($d,$b) $b.away.party=$b.before.party }
Reject-Bond 'wrong master on return' 'Paladin 7 master' { param($d,$b,$p) $b.returned.master=$p.units.owner.id }
Reject-Bond 'XP drift on return' 'Bench returned' { param($d,$b) $b.returned.petExperience++ }
Reject-Bond 'rank drift on return' 'Paladin 7 rank' { param($d,$b) $b.returned.rank++ }
Reject-Bond 'stale roster observation' 'out of sequence' { param($d,$b) $b.away.frame=$b.before.frame }
Reject-Bond 'ride the wrong Horse' 'mounted pair' { param($d,$b,$p) $p.steps[3].result.pair.mount=$p.units.ownerMount.id }
Reject-Bond 'unfinished dismount' 'Dismount after return' { param($d,$b,$p) $p.steps[4].result.dismounted=$false }
Reject-Bond 'additional mount permitted' 'mount offer' { param($d) $d.levels[4].DivineMountSelectionOffered=@('AnimalCompanionEmptyCompanion','DivineMountHorseFeature') }
Reject-Bond 'missing refusal' 'new Horse refusal' { param($d) $d.levels[4].DivineMountSelectionIllegalAttempts=@() }
Reject-Bond 'different refusal' 'new Horse refusal' { param($d) $d.levels[4].DivineMountSelectionIllegalAttempts[0].name='Other' }
Reject-Bond 'unknown extra refusal' 'new Horse refusal' { param($d) $d.levels[4].DivineMountSelectionIllegalAttempts[1].name='Other' }
Reject-Bond 'no recorded offer' 'mount offer' { param($d) $d.levels[4].PSObject.Properties.Remove('DivineMountSelectionOffered') }
Reject-Bond 'bond opened on a later level' 'unexpected bond' { param($d) $d.levels[6]|Add-Member -NotePropertyName DivineMountSelectionIllegalAttempts -NotePropertyValue @() -Force }
$why = Read-Bond { param($d) $d.levels[4].DivineMountSelectionIllegalAttempts = @($d.levels[4].DivineMountSelectionIllegalAttempts[0]) }
Check (!$why) "OFFLINE: a registry without the Riding Dog refuses the Horse alone. $why"
Reject-Bond 'repeated bond' 'unexpected bond' { param($d) $d.levels[5]|Add-Member -NotePropertyName choices -NotePropertyValue @('DivineBondSelection=DivineMountSelection') -Force }
Reject-Bond 'repeated mount selection' 'unexpected bond' { param($d) $d.levels[6]|Add-Member -NotePropertyName choices -NotePropertyValue @('DivineMountSelection=AnimalCompanionEmptyCompanion') -Force }
Reject-Bond 'different rider' 'ride activation' { param($d,$b,$p) foreach ($e in $p.events) { if ($e.step -ceq 'ride') { $e.unit='owner' } } }
Reject-Bond 'different pet' 'ride activation' { param($d,$b,$p) $p.events[1].to='ownerMount' }
Reject-Bond 'wrong ability' 'down ability' { param($d,$b,$p) $p.events[4].ability=$p.events[1].ability }
Reject-Bond 'missing act' 'ride activation' { param($d,$b,$p) $p.events[1].phase='end' }
Reject-Bond 'repeated start' 'ride activation' { param($d,$b,$p) $p.events[1].phase='start' }
Reject-Bond 'duplicate command' 'down command' { param($d,$b,$p) foreach ($i in 3..5) { $p.events[$i].command=$p.events[0].command } }
Reject-Bond 'reversed commands' 'down command' { param($d,$b,$p) foreach ($i in 0..2) { $p.events[$i].command=$p.events[3].command + 1 } }
Reject-Bond 'dismount failure' 'down activation' { param($d,$b,$p) $p.events[5].result='Fail' }
Write-Output "TOTAL PASS=$script:pass FAIL=$script:fail"
if ($script:fail -or !$script:pass) { exit 1 }
