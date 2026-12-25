param($Run)
# The live leg length of every Medium race (cavalier-plans/medium-legs.json) against the limit in MountedRiderPoseProfiles.ShortLegMetres:
# dwarves well below 0.70 m, everybody else well above, so no race stands near the limit.
. (Join-Path $PSScriptRoot '../BarebackSeatChecks.ps1')
foreach ($step in @($Run.plan.steps | Where-Object { $_.do -ceq 'observe' })) {
    $parts = ([string]$step.id).Substring(5).Split('-')
    Case "$($parts[0]) $($parts[1])" {
        $row = Get-BarebackSeat $Run $step.id; $rig = $row.rig
        if (([string]$rig.race -creplace '[^A-Za-z]', '') -notlike "*$($parts[0])*" -or ([string]$rig.gender).ToLowerInvariant() -cne $parts[1]) { throw "$($step.id) shows $($rig.race) $($rig.gender)." }
        Assert-KmcPlanEqual $row.riderSize 'Medium' "$($step.id) size"
        $leg = ([double]$rig.thigh + [double]$rig.shin) / [Math]::Abs([double]$rig.worldScale.y)
        if ($parts[0] -ceq 'dwarf') { if ($leg -lt 0.40 -or $leg -gt 0.60) { throw "$($step.id) leg is $leg m." } }
        elseif ($leg -lt 0.76 -or $leg -gt 1.10) { throw "$($step.id) leg is $leg m, near the short-leg limit." }
    }
}
