[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$Managed,
    [Parameter(Mandatory=$true)][string]$ReferenceDll
)
# The installed assembly is pinned by bytes and tokens. Resolve product calls
# by their owner and name on the Release DLL under test, since its tokens move.
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$native=Join-Path $Managed 'Assembly-CSharp.dll'
if ((Get-FileHash -LiteralPath $native).Hash -ne '3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb') {
    throw 'The installed 2.1.7b assembly changed.'
}
[void][Reflection.Assembly]::LoadFrom((Join-Path $Managed 'UnityModManager/dnlib.dll'))
$game=[dnlib.DotNet.ModuleDefMD]::Load($native,[dnlib.DotNet.ModuleCreationOptions]$null)
$kmc=[dnlib.DotNet.ModuleDefMD]::Load($ReferenceDll,[dnlib.DotNet.ModuleCreationOptions]$null)
$checks=0
function Get-ContractOperands($Image,[int]$Token,[string]$Identity) {
    $m=$Image.ResolveToken($Token)
    if (($m.DeclaringType.Name.String+'.'+$m.Name.String) -cne $Identity -or !$m.HasBody) { throw "Contract missing: $Identity" }
    foreach($instruction in $m.Body.Instructions) {
        if ($instruction.OpCode.Name -cin @('call','callvirt','newobj','stfld','ldfld')) {
            $instruction.Operand.MDToken.ToString()
        }
    }
}
function Get-ProductOperands([string]$TypeName,[string]$MethodName) {
    $type=$kmc.Find(('KingmakerMountedCombat.Integration.'+$TypeName),$false)
    $members=@($type.Methods | Where-Object { $_.Name.String -ceq $MethodName })
    if ($members.Count -ne 1 -or !$members[0].HasBody) { throw "Missing or ambiguous product method $TypeName.$MethodName." }
    foreach ($op in $members[0].Body.Instructions) {
        if ($op.OpCode.Name -cin @('call','callvirt','newobj','stfld','ldfld')) {
            $op.Operand.DeclaringType.Name.String+'.'+$op.Operand.Name.String
        }
    }
}
function Assert-ContractOrder([string]$Label,[string[]]$Actual,[string[]]$Expected) {
    $at=0
    foreach($operand in $Actual) {
        if($at -lt $Expected.Count -and $operand -ceq $Expected[$at]) { $at++ }
    }
    if($at -ne $Expected.Count) { throw "$Label missing or reversed at $($Expected[$at])" }
    $script:checks++
}
function Assert-OperandCount([string]$Label,[string[]]$Actual,[string]$Token,[int]$Count) {
    if (@($Actual | Where-Object {$_ -ceq $Token}).Count -ne $Count) { throw "Unexpected call count for $Label" }
    $script:checks++
}
try {
    if ($game.Mvid.ToString() -cne '07fa1e4d-8618-41b3-9b8d-faa17d3b26f7') { throw 'Unexpected installed MVID.' }
    $admission=@(Get-ProductOperands 'MountedCombatController' 'TryExecuteMountedCharge')
    Assert-ContractOrder 'queue fault precedes scheduler confirmation and publication' $admission @('UnitCommands.AddToQueueFirst','MountedChargeAdmissionFault.FireAfterQueue','MountedPairCommandScheduler.ConfirmAdmission','MountedCombatController.set_MountedChargeAdmittedCount')
    Assert-OperandCount 'admission compensation sites' $admission 'MountedCombatController.CompensateMountedChargeAdmission' 3
    $action=@(Get-ProductOperands 'MountedPairAttackCommand' 'OnAction')
    Assert-OperandCount 'mounted strike delegates to native UnitAttack' $action 'UnitAttack.OnAction' 1
    $nativeAction=@(Get-ContractOperands $game 0x06002681 'UnitAttack.OnAction')
    Assert-OperandCount 'attack rule invocation' $nativeAction '06002686' 1
    $attack=@(Get-ContractOperands $game 0x06002686 'UnitAttack.TriggerAttackRule')
    Assert-ContractOrder 'last weapon rule set and read before trigger' $attack @('06002667','06002666','2B0003BB')
    $weapon=@(Get-ContractOperands $game 0x0600719D 'RuleAttackWithWeapon.OnTrigger')
    Assert-ContractOrder 'roll backlink available before weapon.AttackRoll' $weapon @('06007120','2B000C9E','06007198')
    $roll=@(Get-ContractOperands $game 0x06007173 'RuleAttackRoll.OnTrigger')
    Assert-ContractOrder 'AC then attack bonus, attack d20, confirmation reuses total' $roll @(
        '2B000C9A','0600715C','2B000C9B','0600715A','06007136','06007134','0600713E','06007135','06007123')
    Assert-OperandCount 'attack bonus dispatch sites in roll' $roll '2B000C9B' 1
    Assert-OperandCount 'AC dispatch sites including confirmation' $roll '2B000C9A' 2
    $stock=@(Get-ContractOperands $game 0x060086B9 'AttackOfOpportunityAttackBonus.OnEventAboutToTrigger')
    Assert-ContractOrder 'stock attack stat then modifier' $stock @('04005344','06007F07')
    $on=@(Get-ContractOperands $game 0x0600254E 'AddStatBonus.OnTurnOn')
    $off=@(Get-ContractOperands $game 0x0600254F 'AddStatBonus.OnTurnOff')
    Assert-ContractOrder 'create and retain AC modifier' $on @('06007F07','040019A5')
    Assert-ContractOrder 'remove then clear same modifier' $off @('040019A5','0600BE68','040019A5')
    $end=@(Get-ProductOperands 'MountedPairAttackCommand' 'OnEnded')
    Assert-ContractOrder 'strike handoff before command exit' $end @('UnitAttack.get_LastAttackRule','MountedChargeLease.HandBuffToNativeDuration','UnitCommand.OnEnded')
    $handoff=@(Get-ProductOperands 'MountedChargeLease' 'HandBuffToNativeDuration')
    Assert-ContractOrder 'handoff checks lifecycle before recording it' $handoff @('MountedChargeLease.get_BuffHandedToNative','MountedChargeLease.BuffLifecycleSettled','MountedChargeLease.set_BuffHandedToNative')
    # Preserve the 14 previously frozen contracts and additionally distinguish
    # the outer temporary stat modifier from the target-independent rule sources.
    $outer=@(Get-ContractOperands $game 0x060086B9 'AttackOfOpportunityAttackBonus.OnEventAboutToTrigger')
    $inner=@(Get-ContractOperands $game 0x060071DC 'RuleCalculateAttackBonus.get_BonusSources')
    if (($outer -join ',') -cnotmatch '04004A39,060082EC,04005344,060096B1,06009A54,04005761,06007F07,060070E0' -or
        ($inner -join ',') -cne '04004AC0,04004ABF') { throw 'Native charge contribution channels changed.' }
    if ($checks -ne 14) { throw 'Charge metadata coverage changed.' }
    Write-Output "PASS $checks charge contracts on the installed engine and current Release DLL."
    $context=@(Get-ContractOperands $game 0x060021BA 'MechanicsContext..ctor')
    Assert-ContractOrder 'native context holds owner, origin and direct parent' $context @('04001702','04001701','04001706','04001707')
    $issue=@(Get-ProductOperands 'CavalierChargeEffects' 'CreateArmorOrigin')
    Assert-ContractOrder 'eligible source before origin' $issue @('CavalierChargeEffects.Current','Fact.Blueprint','MechanicsContext..ctor')
    $apply=@(Get-ProductOperands 'MountedChargeLease' 'ApplyChargeBuff')
    Assert-ContractOrder 'one conditioned parent before native acquisition' $apply @('CavalierChargeEffects.CreateArmorOrigin','MountedChargeLease.buffAcquisitionContext')
    Assert-OperandCount 'single origin site' $apply 'CavalierChargeEffects.CreateArmorOrigin' 1
    Write-Output 'PASS 4 additional charge armor origin contracts.'
} finally {
    $kmc.Dispose()
    $game.Dispose()
}
