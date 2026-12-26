param($Run)
# The charge ends its run as soon as the rider can strike, up to 5 cm beyond the ordinary reach. Up to 0.3.1 the mount had no part in those 5 cm and
# stood there without an attack. Where one run ends is chance (its last step is about 20 cm), hence eight of them.
$charges = @(1..8 | ForEach-Object { "charge-$_" })
Case 'every charge brings one strike of the rider and one of the Bear' {
    foreach ($step in $charges) {
        $row = (Get-KmcPlanRow $Run $step).result
        $rider = @(Get-KmcPlanEvents $Run $step 'attack' @{ by = 'rider' } | Where-Object { -not $_.opportunity }); $mount = @(Get-KmcPlanEvents $Run $step 'attack' @{ by = 'riderMount' } | Where-Object { -not $_.opportunity })
        if ($row.acted -ne $true -or $rider.Count -ne 1 -or $mount.Count -ne 1) { throw "$step brought $($rider.Count) strike(s) of the rider and $($mount.Count) of the Bear." }
    }
}
Case 'at least one run ended in the last five centimetres beyond the ordinary reach' {
    $ends = @($charges | ForEach-Object { (Get-KmcPlanRow $Run $_).result.follow })
    foreach ($end in $ends) {
        if ([double]$end.allowance -ne 0.05 -and [Math]::Abs([double]$end.allowance - 0.05) -gt 0.0001) { throw "The run records an allowance of $($end.allowance) m." }
        $used = [double]$end.distance -le [double]$end.reach -and [double]$end.distance -gt [double]$end.reach - [double]$end.allowance
        if ($end.allowanceUsed -isnot [bool] -or $end.allowanceUsed -ne $used) { throw "A run that ended at $($end.distance) m of $($end.reach) m does not say so." }
    }
    if (@($ends | Where-Object { $_.allowanceUsed }).Count -lt 1) { throw "Not exercised: the eight runs ended at $(@($ends | ForEach-Object { [Math]::Round([double]$_.distance, 3) }) -join ', ') m, none in the last five centimetres of $([Math]::Round([double]$ends[0].reach, 3)) m." }
}
