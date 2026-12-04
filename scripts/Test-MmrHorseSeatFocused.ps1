[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Focused selection for PR-3 MMR-01 (Horse seating lifecycle) (child of the Mounted Melee Repair decomposition; see the mission under
# docs/missions/mmr-split/). It declares exactly these checks and nothing broader (docs/VALIDATION-POLICY.md 3):
#   1. Test-MmrHorseSeatNativeContract.ps1: the compiled profile-to-adapter seat path, and the installed members behind the
#      settle signals (Animator AlwaysAnimate culling at view attachment, the native PlayableGraph, CanRunIdleAction, the
#      animation Speed source, pause and Disabled).
#   2. Test-MountedAlpha2SeatAttachment.ps1: the actual runtime attach/restore/replacement and pose adapter calibration,
#      frame, qualification and deconfiguration members spliced into a Unity-hierarchy facade.
#   3. chunk7\Test-Chunk7AttachmentSlotRuntime.ps1: the pair attachment slot runtime around the changed adapter.
#   Regression neighbors (preserved behavior): Test-MountedShieldNativeContract.ps1 and Test-MountedShieldSelectionRollback.ps1
#   (Mounted Shield registration, amounts, AC/check writes, publication, embedded icon identity); Test-MountedArcheryFeatContract.ps1;
#   chunk7\Test-Chunk7RangerSelectionContract.ps1 (Horse/Riding Dog selection); chunk7\Test-Chunk7ReplaySubscriberContract.ps1
#   (subscriber inventory and version); Test-FinalizeF1LocalizationKeys.ps1; loader baseline (the pinned compile input),
#   Test-Chunk7NativeLoaderContracts.ps1, Test-FrozenProductSource.ps1, Test-UmmLoaderContracts.ps1 (genuine 0.31.1 reference,
#   installed 0.33.0 loader).
# Known baseline failures on main, not selected: Test-MountedAttackStallRepair.ps1 and Test-WorldOwnershipContracts.ps1.
# The Fast tier runs the component tests and Validate-Source itself. None of this is native gameplay or visual evidence.
$ErrorActionPreference='Stop'
$failed=New-Object 'System.Collections.Generic.List[string]'
# A PowerShell 7 parent leaves its own module directories in PSModulePath; a Windows PowerShell 5.1 grandchild then
# cannot autoload its built-in Get-FileHash. Each child computes its own default module path instead.
$env:PSModulePath=$null
$repoRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
# Main's UMM 0.31.1 baseline (PR #62, applied at the PR-6 integration): the genuine compile input the build verifies
# (scripts/loader-reference-pins.json); the separate restore helper Test-UmmBuildReference.ps1 no longer exists.
$reference=Join-Path $repoRoot 'obj\loader-references\UnityModManager.dll'
$children=@(
    @('Test-MmrHorseSeatNativeContract.ps1'),@('Test-MountedAlpha2SeatAttachment.ps1'),@('chunk7\Test-Chunk7AttachmentSlotRuntime.ps1'),
    @('Test-MountedShieldNativeContract.ps1'),@('Test-MountedShieldSelectionRollback.ps1'),@('Test-MountedArcheryFeatContract.ps1'),
    @('chunk7\Test-Chunk7RangerSelectionContract.ps1'),@('chunk7\Test-Chunk7ReplaySubscriberContract.ps1'),
    @('Test-FinalizeF1LocalizationKeys.ps1'),
    @('Test-Chunk7NativeLoaderContracts.ps1'),@('Test-FrozenProductSource.ps1'),
    @('Test-UmmLoaderContracts.ps1','-Reference',$reference,'-Profile','umm-0.31.1','-IgnoreLocalProfile'),
    @('Test-UmmLoaderContracts.ps1','-Profile','umm-0.33.0','-IgnoreLocalProfile'))
# The tier's Configuration reaches every child that declares one (the rule Test-Tiers applies to this wrapper); the forwarding is
# printed per child.
Write-Host ('MMR-HORSE-SEAT CONFIGURATION '+$Configuration)
foreach($child in $children){
    $label=($child -join ' ')
    $path=Join-Path $PSScriptRoot $child[0]
    $arguments=@('-NoLogo','-NoProfile','-ExecutionPolicy','Bypass','-File',$path)+@($child | Select-Object -Skip 1)
    $forwarded=(Get-Command $path).Parameters.ContainsKey('Configuration')
    if($forwarded){$arguments+=@('-Configuration',$Configuration)}
    Write-Host ('MMR-HORSE-SEAT CHILD '+$label+$(if($forwarded){' (-Configuration '+$Configuration+')'}else{''}))
    & powershell.exe @arguments
    if($LASTEXITCODE -ne 0){$failed.Add($label)}
}
if($failed.Count -ne 0){Write-Host ('MMR-HORSE-SEAT FOCUSED FAIL: '+($failed -join ', ')+' nativeProof=false');exit 1}
Write-Host ('MMR-HORSE-SEAT FOCUSED PASS ('+$children.Count+' of '+$children.Count+' children) nativeProof=false')
