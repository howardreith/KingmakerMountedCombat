[CmdletBinding()]
param([ValidateSet('Debug','Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'cavalier\Start-CavalierGate.ps1')
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
# The two modes have identical setup, placements and orders apart from turn waits.
$common = $null
foreach ($mode in 'tb','rt') {
    $selection = Get-KmcCavalierPlanSelection "cav08-plan-crowded-$mode-03"
    $plan = ConvertFrom-Json -InputObject $selection.text
    $hits = @($plan.steps | Where-Object do -ceq 'attack')
    if (@($plan.steps | Where-Object do -ceq 'mount').Count -ne 1 -or @($plan.steps | Where-Object do -ceq 'dismount').Count -ne 0 -or
        $hits[-1].id -cne 'hit-beyond') { throw "Crowded $mode must keep the mounted pair and defer the approach control." }
    if ($plan.steps[0].turnBased -ne ($mode -ceq 'tb') -or $hits.Count -ne 5 -or $plan.cases.Count -ne 5) { throw "Crowded $mode controls changed." }
    foreach ($hit in $hits) {
        if ($hit.actor -cne 'rider' -or $hit.target -cne ($hit.id -creplace '^hit-', 't-') -or
            ($hit.PSObject.Properties.Name -join ',') -cne 'id,do,actor,target') { throw "Unexpected attack $($hit.id)." }
    }
    $shape = ConvertTo-Json -Compress -Depth 8 -InputObject @($plan.actors,$plan.targets,$plan.cases,@($plan.steps | Where-Object { $_.do -cnotin 'wait','mode' }))
    if ($null -ne $common -and $common -cne $shape) { throw 'Crowded setups differ.' }
    $common = $shape
}
Write-Output 'PASS crowded modes and ordinary orders match'
& (Join-Path $PSScriptRoot 'Test-CrowdedTrajectory.ps1')
if (!$?) { throw 'Crowded trajectory controls failed.' }
& (Join-Path $PSScriptRoot 'Test-CavalierPlan.ps1') -Configuration $Configuration -EngineContracts
if (!$?) { throw 'Crowded engine contracts failed.' }
