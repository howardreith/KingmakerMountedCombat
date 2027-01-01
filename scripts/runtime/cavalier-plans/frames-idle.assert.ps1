param($Run)
# The standing party of the recorder's control. The recording itself is judged by Frames.ps1; how fast the build was is judged by nobody here.
. (Join-Path $PSScriptRoot 'Frames.ps1')
$held = @{}
Case 'the recorded window is whole and belongs to this run' { $held.file = Assert-KmcFrameWindow $Run 'idle' $false; "    $($held.file.Rows) frames in $([Math]::Round((($held.file.CloseAt - $held.file.Column('start')[0]) / $held.file.Frequency), 2)) s" }
Case 'nobody moved and nobody was ordered anything' {
    if (-not $held.file) { throw 'There is no recording.' }
    $r = (Get-KmcPlanRow $Run 'window').result; if (@($r.legs).Count -or $held.file.Column('orders')[-1] -ne 0) { throw 'Somebody was ordered to walk.' }
    if ($held.file.Sum('moved_mm') -gt 1000) { throw "The party moved $($held.file.Sum('moved_mm')) mm." }
    $orders = @(Get-KmcPlanEvents $Run 'window' 'command'); if ($orders.Count) { throw "The window holds $($orders.Count) order(s)." }
}
