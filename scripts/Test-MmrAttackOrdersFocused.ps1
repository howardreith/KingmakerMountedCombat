[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Focused selection for PR-1 MMR-03/04/05 (attack orders and real-time melee) (child of the Mounted Melee Repair decomposition; see the mission under
# docs/missions/mmr-split/). It declares exactly these checks and nothing broader (docs/VALIDATION-POLICY.md 3):
#   1. Test-MmrAttackOrdersNativeContract.ps1: the installed CanActInCombat readiness members and the native brain target
#      choice (DecisionContext.Enemies, TargetInfo.Sort/FillWeight) the real-time engagement binds.
#   2. Test-MountedAlpha2LifecycleContract.ps1: native slot/queue acceptance and promotion, the carrier Hold write and Hold
#      input, the pre-start approach hook with the untouched native start gate, the installed Character_Brain bytes and the
#      ranking reader, perception guards, retirement and ledger release.
#   3. Test-MountedAlpha2AttackPathHarness.ps1: reviews R3-F1/R4-F2 on the ACTUAL MountedPairAttackCommand approach/start
#      members, MountedPairSingleAttack and the approach prefix (counterexamples and controls).
#   4. Test-MountedPresentationContracts.ps1: the paired prediction/action-slot presentation seams.
#   5. Test-MountedRangedProvocationNativeContract.ps1 (owner report 2026-12-09): the installed ranged-provocation chain (the roll
#      handler's one queueing call, the engagement tick's one EngagedBy read and one queue Clear) and the product's rewrites on
#      synthetic methods and, through the installed Harmony12, on the real installed methods. The behavior is in check 3's harness.
#   6. Test-ProperFlankingCoverCompatibility.ps1 (owner report 2026-12-11, Wolf Lair): the optional Proper Flanking 2 cover
#      compatibility on the installed Proper Flanking 2 assembly through the installed Harmony12 (its own methods run with the
#      rewrite unbound and bound; absent, incompatible, ambiguous and both load orders in child processes).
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
    @('Test-MmrAttackOrdersNativeContract.ps1'),@('Test-MountedAlpha2LifecycleContract.ps1'),@('Test-MountedAlpha2AttackPathHarness.ps1'),@('Test-MountedPresentationContracts.ps1'),
    @('Test-MountedRangedProvocationNativeContract.ps1'),@('Test-ProperFlankingCoverCompatibility.ps1'),
    @('Test-MountedShieldNativeContract.ps1'),@('Test-MountedShieldSelectionRollback.ps1'),@('Test-MountedArcheryFeatContract.ps1'),
    @('chunk7\Test-Chunk7RangerSelectionContract.ps1'),@('chunk7\Test-Chunk7ReplaySubscriberContract.ps1'),
    @('Test-FinalizeF1LocalizationKeys.ps1'),
    @('Test-Chunk7NativeLoaderContracts.ps1'),@('Test-FrozenProductSource.ps1'),
    @('Test-UmmLoaderContracts.ps1','-Reference',$reference,'-Profile','umm-0.31.1','-IgnoreLocalProfile'),
    @('Test-UmmLoaderContracts.ps1','-Profile','umm-0.33.0','-IgnoreLocalProfile'))
# The tier's Configuration reaches every child that declares one (the rule Test-Tiers applies to this wrapper); the forwarding is
# printed per child.
Write-Host ('MMR-ATTACK-ORDERS CONFIGURATION '+$Configuration)
foreach($child in $children){
    $label=($child -join ' ')
    $path=Join-Path $PSScriptRoot $child[0]
    $arguments=@('-NoLogo','-NoProfile','-ExecutionPolicy','Bypass','-File',$path)+@($child | Select-Object -Skip 1)
    $forwarded=(Get-Command $path).Parameters.ContainsKey('Configuration')
    if($forwarded){$arguments+=@('-Configuration',$Configuration)}
    Write-Host ('MMR-ATTACK-ORDERS CHILD '+$label+$(if($forwarded){' (-Configuration '+$Configuration+')'}else{''}))
    & powershell.exe @arguments
    if($LASTEXITCODE -ne 0){$failed.Add($label)}
}
if($failed.Count -ne 0){Write-Host ('MMR-ATTACK-ORDERS FOCUSED FAIL: '+($failed -join ', ')+' nativeProof=false');exit 1}
Write-Host ('MMR-ATTACK-ORDERS FOCUSED PASS ('+$children.Count+' of '+$children.Count+' children) nativeProof=false')
