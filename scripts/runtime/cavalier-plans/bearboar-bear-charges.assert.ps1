param($Run)
# The charge ends its run as soon as the rider can strike, up to 5 cm beyond the ordinary reach. Up to 0.3.2 the mount had no part in those 5 cm and
# stood there without an attack. Where one run ends is chance (its last step is about 20 cm), hence eight of them.
$charges = @(1..8 | ForEach-Object { "charge-$_" })
Case 'every charge brings one strike of the rider and one of the Bear' {
    $bear = (Get-KmcPlanRow $Run 'companion').result.companion
    if ($bear.blueprint -cne 'a207eff7953731b44acf1a3fa4354c2d') { throw 'The animal is not the stock Bear.' }
    if ([string]::IsNullOrEmpty([string]$bear.id) -or [string]$Run.units.riderMount.id -cne [string]$bear.id) { throw 'The animal that struck is not the Bear of this plan.' }
    foreach ($step in $charges) {
        $row = (Get-KmcPlanRow $Run $step).result
        $rider = @(Get-KmcPlanEvents $Run $step 'attack' @{ by = 'rider' } | Where-Object { -not $_.opportunity }); $mount = @(Get-KmcPlanEvents $Run $step 'attack' @{ by = 'riderMount' } | Where-Object { -not $_.opportunity })
        if ($row.acted -ne $true -or $rider.Count -ne 1 -or $mount.Count -ne 1) { throw "$step brought $($rider.Count) strike(s) of the rider and $($mount.Count) of the Bear." }
        # The recorded reach is that of the Bear's first weapon, its claw: the strike must be the charge's own, on the charged enemy, with that claw.
        $foe = 't-' + $step.Substring(7)
        if ([string]$row.follow.strike -cin @('skipped','not-delivered') -or $row.follow.measured -cne 'mount strike') { throw "$step does not measure a strike of the Bear." }
        if ($mount[0].to -cne $foe -or $mount[0].weapon -cnotlike '*:118fdd03e569a66459ab01a20af6811a') { throw "In $step the Bear struck $($mount[0].to) with $($mount[0].weapon), not $foe with its claw." }
    }
}
Case 'at least one run ended in the last five centimetres beyond the ordinary reach' {
    $ends = @($charges | ForEach-Object { (Get-KmcPlanRow $Run $_).result.follow })
    foreach ($end in $ends) { if (-not (Test-KmcPlanAllowance $end 'A charge')) { throw 'A charge records no allowance.' } }
    # A Large Bear and this enemy: both bodies and the claw. Another number means that the reach was not that of this strike.
    foreach ($end in $ends) { if ([Math]::Abs([double]$end.reach - [double]$end.allowance - 2.3702) -gt 0.0005) { throw "The Bear's ordinary reach is recorded as $([double]$end.reach - [double]$end.allowance) m, not 2.3702." } }
    foreach ($end in $ends) { if ([double]$end.distance - ([double]$end.reach - [double]$end.allowance) -gt 0.05) { throw "The Bear struck at $($end.distance) m, more than 5 cm beyond its ordinary reach." } }
    # More than 1 mm beyond it, to stand clear of rounding.
    if (@($ends | Where-Object { [double]$_.distance -gt [double]$_.reach - [double]$_.allowance + 0.001 -and [double]$_.distance -le [double]$_.reach }).Count -lt 1) { throw "Not exercised: the eight runs ended at $(@($ends | ForEach-Object { [Math]::Round([double]$_.distance, 3) }) -join ', ') m, none in the last five centimetres of $([Math]::Round([double]$ends[0].reach, 3)) m." }
}
