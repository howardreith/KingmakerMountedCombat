param($Run)
# One mounted pair whose held attack goes on. The recording itself is judged by Frames.ps1; how fast the build was is judged by nobody here.
. (Join-Path $PSScriptRoot 'Frames.ps1')
$held = @{}
Case 'the recorded window is whole and belongs to this run' { $held.file = Assert-KmcFrameWindow $Run 'fight' $true; "    $($held.file.Rows) frames in $([Math]::Round((($held.file.CloseAt - $held.file.Column('start')[0]) / $held.file.Frequency), 2)) s" }
Case 'the mounted pair fought during the whole window' {
    if (-not $held.file) { throw 'There is no recording.' }
    $row = Get-KmcPlanRow $Run 'window'
    foreach ($unit in 'rider', 'riderMount') {
        $times = @($row.t) + @(Get-KmcPlanEvents $Run 'window' 'attack' @{ by = $unit; to = 't-long' } | ForEach-Object { [double]$_.t }) + @($row.done.t); $longest = 0.0
        for ($i = 1; $i -lt $times.Count; $i++) { $longest = [Math]::Max($longest, $times[$i] - $times[$i - 1]) }
        if ($times.Count -lt 20 -or $longest -gt 15) { throw "$unit struck $($times.Count - 2) times, with up to $([Math]::Round($longest, 1)) s between two strikes." }
        "    $unit struck $($times.Count - 2) times, at most $([Math]::Round($longest, 1)) s apart"
    }
    $lost = @($Run.events | Where-Object { $_.step -ceq 'window' -and $_.k -cin 'life','prone' }); if ($lost.Count) { throw 'Somebody fell during the window.' }
}
