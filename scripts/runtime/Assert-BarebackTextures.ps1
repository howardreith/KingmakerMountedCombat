param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# The saddle under the game's texture qualities (cavalier-plans/bearboar-*-textures.json): 2 is Low, 1 Medium, 0 High. The numbers prove the
# saddle, its first making at Low and the changes; whether it looks right at each is for the eye, on the renders each step must hold.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$own = Get-BarebackRider $Profile
function Assert-Quality([string]$Step, [int]$Before, [int]$Limit, [bool]$Made) {
    $r = (Get-KmcPlanRow $Run $Step).result
    if ($null -eq $r.before -or $null -eq $r.limit -or $r.limit -ne $Limit -or ($Before -ge 0 -and $r.before -ne $Before) -or $r.saddleMade -ne $Made) { throw "$Step went from $($r.before) to $($r.limit), saddle made $($r.saddleMade)." }
}
# The animal's saddle, or the Riding Dog's tack that shows the same one.
$worn = if ($Species -ceq 'Riding Dog') { 'tack' } else { 'saddle' }; $renders = if ($Species -ceq 'Bear') { 8 } else { 4 }
function Assert-Drawn([string]$Step) {
    $row = Get-BarebackSeat $Run $Step
    if ($worn -ceq 'tack') { Assert-SmallSaddle $row $Step 'RidingDog'; if ([int](Get-KmcPlanField $row.companion.tack 'count') -ne 1) { throw "$Step dog wears $($row.companion.tack.count) saddles." } }
    else { [void](Test-BarebackRule $row $Step $Species $PetUnit $own.size); Assert-BarebackSeated $row $Step $Profile }
    foreach ($has in 'texture','textureMade','made','brightness') { if (-not (Get-KmcPlanField $row.companion.$worn $has)) { throw "$Step does not show the saddle's own ${has}." } }
    # Its own pictures of this very quality, not one of a step before.
    $quality = switch ($Step) { 'made-low' { 'made-low' } 'made-medium' { 'made-medium' } 'at-low' { 'low' } 'at-medium' { 'medium' } 'at-high' { 'high' } 'low-after-high' { 'low-again' } 'medium-after-high' { 'medium-again' } }
    if (@(Get-BarebackShots $Run $Step $renders | Where-Object { [string]$_.file -cmatch "-textures-$quality(-quick)?-rider-" } | ForEach-Object { [string]$_.sha256 } | Sort-Object -Unique).Count -lt $renders) { throw "$Step does not hold $renders pictures of its own." }
    if ($worn -ceq 'tack' -and $row.companion.tack.shown -ne $true) { throw "$Step dog's saddle is not drawn." }
    return $row
}
# The Bear's and the Riding Dog's saddle is first made at Low, the Boar's at Medium; each then goes through both other qualities and back.
$boar = $Species -ceq 'Boar'; $low = 'the same saddle at Medium, High and Low again'
$way = if ($boar) { @(@('medium',-1,1,'made-medium'),@('low',1,2,'at-low'),@('high',2,0,'at-high'),@('medium-again',0,1,'medium-after-high')) } else { @(@('low',-1,2,'made-low'),@('medium',2,1,'at-medium'),@('high',1,0,'at-high'),@('low-again',0,2,'low-after-high')) }
Case $(if ($boar) { 'a saddle first made at Medium' } else { 'a saddle first made at Low' }) { Assert-Quality $way[0][0] $way[0][1] $way[0][2] $false; [void](Assert-Drawn $way[0][3]) }
Case $(if ($boar) { 'the same saddle at Low, High and Medium again' } else { $low }) {
    $first = Get-BarebackSeat $Run $way[0][3]
    foreach ($leg in $way[1..3]) {
        Assert-Quality $leg[0] $leg[1] $leg[2] $true; $row = Assert-Drawn $leg[3]
        foreach ($same in @('brightness','made','textureMade') + @(if ($worn -ceq 'tack') { 'meshMade' })) { if ($row.companion.$worn.$same -ne $first.companion.$worn.$same) { throw "$($leg[3]) wears a saddle made anew ($same)." } }
    }
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or (Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id -or $Run.finish.mounted -ne 0) { throw 'The disposable companion was not released at the end.' }
}
