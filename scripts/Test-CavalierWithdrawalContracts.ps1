[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest

# Read the pinned Unity 2018 object and its MonoScript. No asset export.
$lab=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../../..'))
$layout=(Get-Content -Raw (Join-Path $lab 'environment-intake.json') | ConvertFrom-Json).requestedLayout
$data=Join-Path $layout.kingmakerInstallDir 'Kingmaker_Data'
$assets=Join-Path $data 'sharedassets1.assets'
$scripts=Join-Path $data 'globalgamemanagers.assets'
if ((Get-FileHash $assets).Hash -ne 'cc779caf2fef21d111856a57d40b510677b0c236ad2723d1849564626445f785' -or
    (Get-FileHash $scripts).Hash -ne '633c82b4869b8879556496b58efd1de78a5bee26ab5dd1d77643952913e574d2') {
    throw 'Unrecognized Kingmaker asset metadata.'
}
function Read-UnityString($Reader) {
    $length=$Reader.ReadInt32()
    if ($length -lt 1 -or $length -gt 128) { throw 'Unexpected metadata length.' }
    $value=[Text.Encoding]::UTF8.GetString($Reader.ReadBytes($length))
    [void]$Reader.BaseStream.Seek((4-$Reader.BaseStream.Position%4)%4,[IO.SeekOrigin]::Current)
    return $value
}
function Assert-AssetIdentity($Offset,$ScriptId,$ClassOffset,$Class,$Namespace,$Name,$GuidOffset,$Guid) {
    [void]$objectReader.BaseStream.Seek($Offset+16,[IO.SeekOrigin]::Begin)
    if ($objectReader.ReadInt32() -ne 1 -or $objectReader.ReadInt64() -ne $ScriptId -or
        (Read-UnityString $objectReader) -cne $Name) { throw "Wrong object or script pointer for $Name." }
    [void]$scriptReader.BaseStream.Seek($ClassOffset,[IO.SeekOrigin]::Begin)
    if ((Read-UnityString $scriptReader) -cne $Class -or (Read-UnityString $scriptReader) -cne $Namespace -or
        (Read-UnityString $scriptReader) -cne 'Assembly-CSharp.dll') { throw "Unexpected managed type for $Name." }
    [void]$objectReader.BaseStream.Seek($GuidOffset,[IO.SeekOrigin]::Begin)
    if ((Read-UnityString $objectReader) -cne $Guid) { throw "Wrong blueprint GUID for $Name." }
}
$old='5b77c4c031391294b920f5a1e119b959'
$expected='6e3318c9f3f1b044c8e72823ba2f9000'
$objectReader=[IO.BinaryReader]::new([IO.File]::OpenRead($assets))
try {
    $scriptReader=[IO.BinaryReader]::new([IO.File]::OpenRead($scripts))
    try {
        Assert-AssetIdentity 158308264 3470 599104 BlueprintUnitAsksList Kingmaker.Visual.Sound Zombie_Barks 158308336 $old
        Assert-AssetIdentity 153992040 4593 744248 BlueprintFaction Kingmaker.Blueprints TrueNeutrals 153992100 $expected
        # Serialized empty attack list, then four aligned booleans on this pinned faction.
        [void]$objectReader.BaseStream.Seek(153992144,[IO.SeekOrigin]::Begin)
        if ($objectReader.ReadInt32() -ne 0 -or $objectReader.ReadInt32() -ne 0 -or $objectReader.ReadInt32() -ne 0 -or
            $objectReader.ReadInt32() -ne 1 -or $objectReader.ReadInt32() -ne 0) { throw 'Withdrawal faction flags differ.' }
    } finally { $scriptReader.Dispose() }
} finally { $objectReader.Dispose() }
$source=Get-Content -Raw (Join-Path $PSScriptRoot '../src/KingmakerMountedCombat/Diagnostics/DiagnosticCombatTargetService.cs')
if ($source.Contains($old) -or !$source.Contains('const string withdrawalFaction = "'+$expected+'";') -or
    !$source.Contains('ResourcesLibrary.TryGetBlueprint(withdrawalFaction) as BlueprintFaction')) {
    throw 'Typed withdrawal must use the pinned faction and a checked cast.'
}
# Switching the descriptor and refreshing the group's hostility cache are separate events.
$managed=Join-Path $data 'Managed'
$assembly=Join-Path $managed 'Assembly-CSharp.dll'
if ((Get-FileHash $assembly).Hash -ne '3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb') {
    throw 'Unexpected withdrawal engine.'
}
[void][Reflection.Assembly]::LoadFrom((Join-Path $managed 'UnityModManager/dnlib.dll'))
$image=[dnlib.DotNet.ModuleDefMD]::Load($assembly,[dnlib.DotNet.ModuleCreationOptions]$null)
function Assert-WithdrawalSequence([int]$Token,[string]$Name,[string[]]$Expected) {
    $method=$image.ResolveToken($Token)
    if (($method.DeclaringType.Name.String+'.'+$method.Name.String) -cne $Name -or !$method.HasBody) { throw "Missing $Name." }
    $i=0
    foreach ($op in $method.Body.Instructions) {
        if ($op.OpCode.Name -cnotin @('call','callvirt','ldfld','stfld')) { continue }
        $id=$op.Operand.MDToken.ToString()
        if ($Name -ne 'UnitGroupsController.Tick' -and $id -ceq '06002423') { throw "Synchronous cache update in $Name." }
        if ($i -lt $Expected.Count -and $id -ceq $Expected[$i]) { $i++ }
    }
    if ($i -ne $Expected.Count) { throw "Changed withdrawal path in $Name at operand $i." }
}
try {
    Assert-WithdrawalSequence 0x06001EFE 'UnitDescriptor.SwitchFactions' @('06001EBC','06001ED3','2B0003F1')
    Assert-WithdrawalSequence 0x06001EBC 'UnitAttackFactions.Match' @('0A0011BD','06001EBB')
    Assert-WithdrawalSequence 0x06009147 'UnitGroupsController.HandleUnitChangeAttackFactions' @('04005D8C','060082F7','0A0033FC')
    Assert-WithdrawalSequence 0x0600914B 'UnitGroupsController.HandleFactionChanged' @('04005D8C','060082F7','0A0033FC')
    Assert-WithdrawalSequence 0x06009141 'UnitGroupsController.Tick' @('04005D8C','06002423','04005D8C','0A0033FB')
    Assert-WithdrawalSequence 0x06002423 'UnitGroup.UpdateAttackFactionsCache' @('040018EA','0A0013A9','040018E8','2B0004CB','0A0013AB')
    Assert-WithdrawalSequence 0x0600834C 'UnitEntityData.IsEnemy' @('060082F7','0600241C')
    Assert-WithdrawalSequence 0x0600241C 'UnitGroup.IsEnemy' @('060082F7','0600241B')
    Assert-WithdrawalSequence 0x0600241B 'UnitGroup.IsEnemy' @('0600241A','0600241A')
    Assert-WithdrawalSequence 0x0600241A 'UnitGroup.IsEnemy' @('040018EA','040018E9','0A0013A2')
    # Both effect branches must use the returned selector enumerator. The outer
    # branch applies the miss component and the inner branch schedules ordinary hits.
    Assert-WithdrawalSequence 0x0600926A 'Projectile.Tick' @('04005E13','06009267','04005E14','04005E11')
    Assert-WithdrawalSequence 0x06009267 'Projectile.CalculateMissTarget' @('06001D71','04005E14')
    Assert-WithdrawalSequence 0x0600AB93 '<Deliver>d__22.MoveNext' @('06009277','0600924B','06009258','04005E11','06002CA6','06002CA8')
    Assert-WithdrawalSequence 0x06008FDC 'AbilityExecutionProcess.ApplyEffect' @('06002CA5','0600716B','06008FDD','04001CDD','06002CAD','0A003388','0A000067','06002C96','0A00000C')
    Assert-WithdrawalSequence 0x06008FDD 'AbilityExecutionProcess.ApplyEffect' @('06002CAD','0A003388','0A000067','06008FDF','06008FDE','0A00000C')
    Assert-WithdrawalSequence 0x06002C4B 'AbilityTargetsAround.Select' @('06001D73','06001D71','06008302','06008556','2B0000DC','2B0005DD')
} finally { $image.Dispose() }
Write-Output 'PASS Cavalier withdrawal metadata, typed lookup, ten deferred hostility contracts and six flask delivery contracts. Native combat exit remains a separate check.'
