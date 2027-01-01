param($Run)
# The same walk with one rider in the saddle. The recording itself is judged by Frames.ps1; how fast the build was is judged by nobody here.
. (Join-Path $PSScriptRoot 'Frames.ps1')
$held = @{}
Case 'the recorded window is whole and belongs to this run' { $held.file = Assert-KmcFrameWindow $Run 'walk' $true; "    $($held.file.Rows) frames in $([Math]::Round((($held.file.CloseAt - $held.file.Column('start')[0]) / $held.file.Frequency), 2)) s" }
Case 'the whole party walked during the window, one pair mounted' { if (-not $held.file) { throw 'There is no recording.' }; Assert-KmcFrameWalk $Run $held.file $true }
