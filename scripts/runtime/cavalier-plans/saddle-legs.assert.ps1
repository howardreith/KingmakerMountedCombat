param($Run)
# The drawn legs of Medium riders on the Horse and the Mammoth (cavalier-plans/saddle-legs.json). Nothing here judges the older
# seats' fit: only that each leg is drawn on its own bones and hangs on its own side of the mount.
. (Join-Path $PSScriptRoot '../BarebackSeatChecks.ps1')
$mounts = @{ horse = @('Horse', '4016c7db400ab721ff125aef9e65e202', 'medium-humanoid-horse-v1'); mammoth = @('Mammoth', 'e7aa96d15a45238438ae4cfb476f6bb9', 'medium-humanoid-mammoth-v1') }
foreach ($step in @($Run.plan.steps | Where-Object { $_.do -ceq 'observe' })) {
    $key = ([string]$step.id).Substring(5); $parts = $key.Split('-'); $of = $mounts[$parts[0]]
    Case "$($parts[1]) $($parts[2]) on the $($of[0])" {
        $row = Get-BarebackSeat $Run $step.id
        Assert-KmcPlanEqual $row.companion.blueprint $of[1] "$($step.id) mount"
        Assert-KmcPlanEqual $row.companion.species $of[0] "$($step.id) species"
        if ($row.mounted -ne $true -or $row.poseHealthy -ne $true -or $row.poseFailure -or $row.poseProfile -cne $of[2] -or $row.companion.pairProfile -cne $of[2]) { throw "$($step.id) is not a healthy seat on $($of[2]) (pose $($row.poseProfile), failure '$($row.poseFailure)')." }
        if ([string]$row.rig.race -notlike "*$($parts[1])*" -or ([string]$row.rig.gender).ToLowerInvariant() -cne $parts[2]) { throw "$($step.id) seats $($row.rig.race) $($row.rig.gender)." }
        $m = Get-KmcPlanField $row.seat 'riderMesh'; $fault = Get-KmcPlanField $m 'fault'
        if ($null -eq $m -or $fault -or [int](Get-KmcPlanField $m 'vertices') -lt 2000 -or [int](Get-KmcPlanField $m 'byNearest') -ne 0) { throw "$($step.id) holds no measurement of the drawn rider: $fault" }
        $body = Get-KmcPlanField $m 'bodyCheck'
        if ($null -eq $body -or $body.skinned -ne $true -or $null -eq $body.farthestFromBaked -or [double]$body.farthestFromBaked -gt 0.02) { throw "$($step.id) drawn body is not the merged one." }
        Assert-BarebackBothLegs $m $step.id
        # The Horse seat measures the rider's idle pose before it is final; the leg repair rebuilds the mesh in that time.
        if ($parts[0] -ceq 'horse' -and [string]$row.presentation -cnotlike '*seatCalibration=settled;*') { throw "$($step.id) seat has not settled." }
        if ([double]$row.seat.leftFoot.x * [double]$row.seat.rightFoot.x -ge 0) { throw "$($step.id) legs are on one side." }
        [void](Get-BarebackShots $Run $step.id 4)
        if ((Get-KmcPlanRow $Run ('off-' + $key)).result.dismounted -ne $true) { throw "$($step.id) did not dismount by the ordinary control." }
    }
}
if ((Get-KmcPlanRow $Run 'release').result.released -cnotmatch '^[0-9a-f-]{36}$' -or $Run.finish.mounted -ne 0) { throw 'The disposable companion was not released at the end.' }
