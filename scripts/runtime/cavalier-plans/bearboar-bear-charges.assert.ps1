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
    foreach ($end in $ends) { if (-not (Test-KmcPlanAllowance $end 'A charge')) { throw 'A charge records no allowance.' } }
    if (@($ends | Where-Object { [double]$_.distance -gt [double]$_.reach - [double]$_.allowance + 0.001 -and [double]$_.distance -le [double]$_.reach }).Count -lt 1) { throw "Not exercised: the eight runs ended at $(@($ends | ForEach-Object { [Math]::Round([double]$_.distance, 3) }) -join ', ') m, none in the last five centimetres of $([Math]::Round([double]$ends[0].reach, 3)) m." }
}
