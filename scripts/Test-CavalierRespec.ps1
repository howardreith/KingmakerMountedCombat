[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
# Synthetic fixture and reader checks only.
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
$script:pass = 0; $script:fail = 0
function Check([bool]$Condition, [string]$Name) { if ($Condition) { $script:pass++; Write-Output ('    PASS ' + $Name) } else { $script:fail++; Write-Output ('    FAIL ' + $Name) } }
function Reason([scriptblock]$Body) { try { $null = & $Body; return $null } catch { return $_.Exception.Message } }
$root = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'runtime/RuntimeHarness.Common.ps1')
. (Join-Path $PSScriptRoot 'runtime/RuntimeArtifactManifestEvidence.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierCombatFixture.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierDisplay.ps1')
. (Join-Path $PSScriptRoot 'cavalier/New-CavalierPlanSample.ps1')
. (Join-Path $PSScriptRoot 'cavalier/Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCockatriceProbe.cs, CavalierChargeProbe.cs, CavalierPlanWorld.cs, CavalierOrderWorld.cs, CavalierOrderWorldSix.cs, CavalierOrderGround.cs, CavalierFlameWorld.cs, CavalierBreadthWorld.cs, CavalierOwnWorld.cs, CavalierPlanProbe.cs
$sample = New-KmcPlanSample $kmc 'cav08-plan-lion-share-03'
function Read-Lion([scriptblock]$Edit) {
    $e = ConvertFrom-Json -InputObject $sample
    $p = $e.game.cavalierIsolatedCold.combatFixture.plan
    $r = @($p.steps | Where-Object id -ceq 'retrain')[0].result
    & $Edit $p $r
    return Reason { Assert-KmcCavalierPlanEvidence $e.request $e.game.cavalierIsolatedCold; Assert-KmcPlanFinalControls $e.game $e.request }
}
$got = Read-Lion {}
Check (!$got) "OFFLINE the rebuilt Lion can mount, ride and dismount after losing Tactician. $got"
function Reject-Lion([string]$Name, [string]$Expected, [scriptblock]$Change) {
    $why = Read-Lion $Change
    Check ($why -and $why.Contains($Expected)) ("Refuse $Name" + $(if (!$why -or !$why.Contains($Expected)) { " ($why)" }))
}
Reject-Lion 'missing next frame' 'Incomplete Lion' { param($p,$r) $r.bondTrace = @($r.bondTrace | Where-Object phase -cne 'next-frame') }
Reject-Lion 'preview replacing live descriptor' 'Unbound Lion' { param($p,$r) $r.bondTrace[2].live.ref = 22 }
Reject-Lion 'regressed commit time' 'No post-commit' { param($p,$r) $r.bondTrace[4].frame = $r.bondTrace[3].frame }
Reject-Lion 'old claim kept' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].live.claims[0][1] = $r.mount[0] }
Reject-Lion 'live link gone' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].live.pet = $null }
Reject-Lion 'wrong source' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-2].live.sources[0][3] = $r.mount[0] }
Reject-Lion 'another surviving pet' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].animals += $r.bondTrace[0].old }
Reject-Lion 'master missing' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].animals[0].master = $null }
Reject-Lion 'pending destruction' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].animals[0].pendingDestroy = $true }
Reject-Lion 'old attachment retained' 'old Lion horse' { param($p,$r) $r.bondTrace[-2].old.master = $r.bondTrace[0].live.unit }
Reject-Lion 'duplicate control' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].live.controls += $r.bondTrace[-1].live.controls[0] }
Reject-Lion 'mounting the old horse' 'mounted movement' { param($p,$r) @($p.steps|Where-Object id -ceq 'mount-rebuilt')[0].result.pair.mount = $r.mount[0] }
Reject-Lion 'unreached ground order' 'mounted movement' { param($p,$r) @($p.steps|Where-Object id -ceq 'ride-rebuilt')[0].result.gap = 9 }
Write-Output "LION PASS=$script:pass FAIL=$script:fail"
if ($script:fail) { exit 1 }
