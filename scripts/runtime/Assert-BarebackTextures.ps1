param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# The saddle under the game's texture qualities (cavalier-plans/bearboar-bear-textures.json): 2 is Low, 1 Medium, 0 High. The numbers prove the
# saddle, its first making at Low and the changes; whether it looks right at each is for the eye, on the renders each step must hold.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$own = Get-BarebackRider $Profile
function Assert-Quality([string]$Step, [int]$Before, [int]$Limit, [bool]$Made) {
    $r = (Get-KmcPlanRow $Run $Step).result
    if ($null -eq $r.before -or $null -eq $r.limit -or $r.limit -ne $Limit -or ($Before -ge 0 -and $r.before -ne $Before) -or $r.saddleMade -ne $Made) { throw "$Step went from $($r.before) to $($r.limit), saddle made $($r.saddleMade)." }
}
function Assert-Drawn([string]$Step) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit $own.size); Assert-BarebackSeated $row $Step $Profile
    $saddle = $row.companion.saddle; foreach ($has in 'texture','textureMade','made') { if (-not (Get-KmcPlanField $saddle $has)) { throw "$Step does not show the saddle's own ${has}." } }
    [void](Get-BarebackShots $Run $Step 8); return $row
}
Case 'a saddle first made at Low' { Assert-Quality 'low' -1 2 $false; [void](Assert-Drawn 'made-low') }
Case 'the same saddle at Medium, High and Low again' {
    Assert-Quality 'medium' 2 1 $true; Assert-Quality 'high' 1 0 $true; Assert-Quality 'low-again' 0 2 $true
    $first = Get-BarebackSeat $Run 'made-low'; foreach ($step in 'at-medium','at-high','low-after-high') { $row = Assert-Drawn $step; foreach ($same in 'brightness','made','textureMade') { if ($row.companion.saddle.$same -ne $first.companion.saddle.$same) { throw "$step wears a saddle made anew ($same)." } } }
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or (Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id -or $Run.finish.mounted -ne 0) { throw 'The disposable companion was not released at the end.' }
}
