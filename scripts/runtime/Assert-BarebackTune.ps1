param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Fit tuning (cavalier-plans/bearboar-*-tune.json): the table is complete, sound and put back. It judges no fit.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
Case 'every body was measured under every setting' {
    $steps = @($Run.plan.steps | Where-Object { $_.do -ceq 'observe' })
    if ($steps.Count -lt 5) { throw "Only $($steps.Count) bodies were seated." }
    foreach ($step in $steps) {
        $row = Get-BarebackSeat $Run ([string]$step.id); $rows = @($row.tune)
        if ($row.mounted -ne $true -or $rows.Count -ne 7 -or $rows[-1].restored -ne $true) { throw "$($step.id) holds $($rows.Count) tuning rows, or did not put the profile back." }
        foreach ($one in @($rows | Select-Object -First 6)) {
            if ((Get-KmcPlanField $one.mesh 'fault') -or [int]$one.mesh.byNearest -ne 0 -or $null -eq $one.mesh.legThickness.shin) { throw "$($step.id) at clearance $($one.clearance) was not measured on the drawn legs." }
        }
    }
}
