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
. (Join-Path $PSScriptRoot 'cavalier/Load-CavalierProbe.ps1') -Configuration $Configuration -Sources CavalierProbe.cs, CavalierSwordProbe.cs, CavalierCockatriceProbe.cs, CavalierChargeProbe.cs, CavalierPlanWorld.cs, CavalierOrderWorld.cs, CavalierOrderWorldSix.cs, CavalierOrderGround.cs, CavalierArcheryWorld.cs, CavalierFlameWorld.cs, CavalierBreadthWorld.cs, CavalierOwnWorld.cs, CavalierPlanProbe.cs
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
Reject-Lion 'no original selection' 'Wrong initial Lion selection' { param($p) $p.actors.second.levels[0].choices = @() }
Reject-Lion 'missing initial training' 'Wrong initial Lion fact' { param($p) $p.actors.second.sheet.features = @() }
Reject-Lion 'lost ability before retrain' 'Missing initial Lion' { param($p,$r) $r.before.abilities = @() }
Reject-Lion 'renamed old ability retained' 'holds something of Tactician' { param($p,$r) $r.sheet.abilities += 'Unknown:f7b00160924a01a3b4abe63e91a3b2d4' }
Reject-Lion 'missing next frame' 'Incomplete Lion' { param($p,$r) $r.bondTrace = @($r.bondTrace | Where-Object phase -cne 'next-frame') }
Reject-Lion 'preview replacing live descriptor' 'Unbound Lion' { param($p,$r) $r.bondTrace[2].live.ref = 22 }
Reject-Lion 'regressed commit time' 'No post-commit' { param($p,$r) $r.bondTrace[4].frame = $r.bondTrace[3].frame }
Reject-Lion 'old claim kept' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].live.claims[0][1] = $r.mount[0] }
foreach ($flag in 'ambiguous','mounted','controlSettled') {
    Reject-Lion "an array instead of $flag" 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].$flag = @() }
    Reject-Lion "a string instead of $flag" 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].$flag = 'false' }
}
Reject-Lion 'live link gone' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].live.pet = $null }
Reject-Lion 'wrong source' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-2].live.sources[0][3] = $r.mount[0] }
Reject-Lion 'new Lion without Cavalier' 'rebuilt Lion level' { param($p,$r) $r.sheet.cavalier = 0 }
Reject-Lion 'another level after retraining' 'rebuilt Lion level' { param($p,$r) $r.sheet.level = 2 }
Reject-Lion 'a wrapped level' 'rebuilt Lion level' { param($p,$r) $r.sheet.level = @(1) }
Reject-Lion 'missing resolved animal' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-2].resolvedPet.id = @() }
Reject-Lion 'wrapped animal reference' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].animals[0].ref = @() }
Reject-Lion 'missing live pet' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].live.pet = @() }
Reject-Lion 'text source reference' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].live.sources[0][0] = '6' }
Reject-Lion 'wrapped claim' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].live.claims[0][1] = @($r.mount[1]) }
Reject-Lion 'another surviving pet' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].animals += $r.bondTrace[0].old }
Reject-Lion 'master missing' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].animals[0].master = $null }
Reject-Lion 'pending destruction' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].animals[0].pendingDestroy = $true }
Reject-Lion 'old attachment retained' 'old Lion horse' { param($p,$r) $r.bondTrace[-2].old.master = $r.bondTrace[0].live.unit }
Reject-Lion 'duplicate control' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].live.controls += $r.bondTrace[-1].live.controls[0] }
Reject-Lion 'mounting the old horse' 'mounted movement' { param($p,$r) @($p.steps|Where-Object id -ceq 'mount-rebuilt')[0].result.pair.mount = $r.mount[0] }
Reject-Lion 'unreached ground order' 'mounted movement' { param($p,$r) @($p.steps|Where-Object id -ceq 'ride-rebuilt')[0].result.gap = 9 }
Reject-Lion 'observations outside the retraining' 'Unbound Lion' { param($p,$r) $r.bondTrace[0].frame = 0 }
Reject-Lion 'different returned identity' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-3].target.id = $r.mount[0] }
Reject-Lion 'different returned reference' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-3].target.ref = 99 }
Reject-Lion 'early return' 'after cleanup' { param($p,$r) $r.bondTrace[-3].frame = $r.bondTrace[-4].frame }
Reject-Lion 'resolved pending destruction' 'Incoherent Lion' { param($p,$r) $r.bondTrace[-1].resolvedPet.pendingDestroy = $true }
Reject-Lion 'no horse on a foot move' 'Missing unique mounted' { param($p) $m = @($p.steps|Where-Object id -ceq 'ride-rebuilt')[0]; $m.after = @($m.after | Where-Object unit -cne 'secondMount') }
Reject-Lion 'horse does not move' 'mounted movement' { param($p) $m = @($p.steps|Where-Object id -ceq 'ride-rebuilt')[0]; @($m.after|Where-Object unit -ceq 'secondMount')[0].at = @($m.before|Where-Object unit -ceq 'secondMount')[0].at }
Reject-Lion 'empty path' 'Missing Lion path' { param($p) @($p.steps|Where-Object id -ceq 'ride-rebuilt')[0].result.walks = ,@() }
Reject-Lion 'no path frames' 'mounted movement' { param($p) @($p.steps|Where-Object id -ceq 'ride-rebuilt')[0].result.walks[0][0][4] = 0 }
Reject-Lion 'negative gap' 'mounted movement' { param($p) @($p.steps|Where-Object id -ceq 'ride-rebuilt')[0].result.gap = -1 }
Reject-Lion 'nonfinite gap' 'mounted movement' { param($p) @($p.steps|Where-Object id -ceq 'ride-rebuilt')[0].result.gap = [double]::NaN }
Write-Output "LION PASS=$script:pass FAIL=$script:fail"
if ($script:fail) { exit 1 }
