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
Write-Output 'PASS Cavalier withdrawal metadata and typed lookup. Native combat exit remains a separate check.'
