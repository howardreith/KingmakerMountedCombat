param($Run)
# A party that walks on foot, two riders beside their animals. The recording itself is judged by Frames.ps1; how fast the build was is judged by nobody here.
. (Join-Path $PSScriptRoot 'Frames.ps1')
$held = @{}
Case 'the recorded window is whole and belongs to this run' { $held.file = Assert-KmcFrameWindow $Run 'walk' $false; "    $($held.file.Rows) frames in $([Math]::Round((($held.file.CloseAt - $held.file.Column('start')[0]) / $held.file.Frequency), 2)) s" }
Case 'the whole party walked on foot during the window' { if (-not $held.file) { throw 'There is no recording.' }; Assert-KmcFrameWalk $Run $held.file $false }
