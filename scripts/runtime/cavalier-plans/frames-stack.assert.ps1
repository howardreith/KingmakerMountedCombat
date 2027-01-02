param($Run)
# The walk of frames-mounted, beside no other mod (cav08) or beside the machine's whole list (cav07). The recording itself is judged by Frames.ps1; how fast the build was is judged by nobody here.
. (Join-Path $PSScriptRoot 'Frames.ps1')
$held = @{}
Case 'the recorded window is whole and belongs to this run' { $held.file = Assert-KmcFrameWindow $Run 'walk' $true; "    $($held.file.Rows) frames in $([Math]::Round((($held.file.CloseAt - $held.file.Column('start')[0]) / $held.file.Frequency), 2)) s" }
Case 'the whole party walked during the window, one pair mounted' { if (-not $held.file) { throw 'There is no recording.' }; Assert-KmcFrameWalk $Run $held.file $true }
Case 'the mods are those of this side of the comparison' { $id = [string]$Run.request.runId; $c = (Get-KmcPlanRow $Run 'window').result.conditions; Assert-KmcFrameStack $id $c; Assert-KmcFrameLoaded $id $c ([string]$Run.request.evidenceRoot) }
