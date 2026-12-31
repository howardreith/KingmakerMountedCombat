param($Run)
# One mounted pair whose held attack goes on. The recording itself is judged by Frames.ps1; how fast the build was is judged by nobody here.
. (Join-Path $PSScriptRoot 'Frames.ps1')
$held = @{}
Case 'the recorded window is whole and belongs to this run' { $held.file = Assert-KmcFrameWindow $Run 'fight' $true; "    $($held.file.Rows) frames in $([Math]::Round((($held.file.CloseAt - $held.file.Column('start')[0]) / $held.file.Frequency), 2)) s" }
Case 'the mounted pair fought during the whole window' {
    if (-not $held.file) { throw 'There is no recording.' }
    $frame = $held.file.Column('frame'); $start = $held.file.Column('start')
    $orders = @(Get-KmcPlanEvents $Run 'window' 'command' | Where-Object { $_.type -ceq 'MountedPairAttackCommand' -and $_.phase -ceq 'act' -and $_.to -ceq 't-long' } | ForEach-Object { "$($_.unit) $($_.command)" })
    if ((@((Get-KmcPlanRow $Run 'window').result.order)[0]) -cne 't-long') { throw 'The held order was at somebody else.' }
    # Each ordinary strike of the two in a recorded frame has to be a swing of that order; an answer to somebody else's move is counted by nobody.
    $ours = @(Get-KmcPlanEvents $Run 'window' 'attack' | Where-Object { $_.by -cin 'rider','riderMount' -and -not $_.opportunity -and $_.f -ge $frame[0] -and $_.f -lt $held.file.CloseFrame })
    $strange = @($ours | Where-Object { $_.to -cne 't-long' -or $orders -cnotcontains "$($_.by) $($_.order)" }); if ($strange.Count) { throw "$($strange[0].by) struck $($strange[0].to) by another order at frame $($strange[0].f)." }
    # The engine tells one act for each swing of a command.
    foreach ($group in $ours | Group-Object { "$($_.by) $($_.order)" }) { if ($group.Count -gt @($orders | Where-Object { $_ -ceq $group.Name }).Count) { throw "The order $($group.Name) has $($group.Count) strikes and fewer swings." } }
    foreach ($unit in 'rider', 'riderMount') {
        # Strikes of the held order in recorded frames only; the clock is the frame file's own, and the window's two ends count as borders.
        $at = @($ours | Where-Object { $_.by -ceq $unit } | ForEach-Object { $start[$_.f - $frame[0]] / $held.file.Frequency })
        $times = @($start[0] / $held.file.Frequency) + $at + @($held.file.CloseAt / $held.file.Frequency); $longest = 0.0
        for ($i = 1; $i -lt $times.Count; $i++) { $longest = [Math]::Max($longest, $times[$i] - $times[$i - 1]) }
        if ($at.Count -lt 15 -or $longest -gt 15) { throw "$unit struck $($at.Count) times, with up to $([Math]::Round($longest, 1)) s between two strikes." }
        "    $unit struck $($at.Count) times, at most $([Math]::Round($longest, 1)) s apart"
    }
    $lost = @($Run.events | Where-Object { $_.step -ceq 'window' -and $_.k -cin 'life','prone' }); if ($lost.Count) { throw 'Somebody fell during the window.' }
}
