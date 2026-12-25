param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Left-handed riders on the Horse and the Mammoth (cavalier-plans/left-horse.json and left-mammoth.json): each left-handed human and elf is
# the mirror image of the same body right-handed, which comes first and keeps the released seat. A dwarf and a Halfling keep their own seats.
. (Join-Path $PSScriptRoot 'ShortLegSeatChecks.ps1')
. (Join-Path $PSScriptRoot 'MirroredSeatChecks.ps1')
$right = @{}; $deepest = @{}
# The deepest drawn shin and boot of one rider over its rest, ride and attack. The right-handed one's is the released seat's own depth.
function Get-Deepest([string]$Key, [string[]]$Rows, [string[]]$Watched) {
    $most = @{ shin = 0.0; boot = 0.0 }
    foreach ($part in @($most.Keys)) {
        foreach ($id in $Rows) { $most[$part] = [Math]::Max($most[$part], [double](Get-BarebackSeat $Run $id).seat.riderMesh.$part.deepest) }
        foreach ($id in $Watched) { $most[$part] = [Math]::Max($most[$part], [double](Get-KmcPlanField (Get-KmcPlanRow $Run $id).result.sinceLast.meshDeepest $part)) }
    }
    return $most
}
# Both hands are watched for the same time, and long: twenty seconds standing, and eight more after each strike. The animal's idle has rare
# deep moments: over eight seconds the same right-handed human's boot read 0.130 m in one run and 0.106 in the next (51810963076, 51822069482),
# and one strike took 2.6 s where the others took 7.6. A ride and an attack are sampled in other places of each stride: 2 cm there.
function Assert-NoDeeper([string]$Race, $Mine, $Theirs, [double]$Margin, [string]$When) {
    foreach ($part in 'shin','boot') { if ($Mine[$part] -gt $Theirs[$part] + $Margin) { throw "$Race left-handed $When has its $part $($Mine[$part]) m deep, right-handed $($Theirs[$part]) m." } }
}
foreach ($step in @($Run.plan.steps | Where-Object { $_.do -ceq 'observe' -and [string]$_.id -clike 'seat-*' })) {
    $key = ([string]$step.id).Substring(5); $race, $hand = $key.Split('-'); $left = $hand -ceq 'left'; $rides = $race -cin 'human','elf'
    $row = $null
    Case "$race $hand-handed at rest" {
        $row = Get-BarebackSeat $Run $step.id
        if ([string]$row.rig.race -notlike "*$race*" -or [bool]$row.rig.mirror -ne $left) { throw "$($step.id) seats $($row.rig.race), mirror $($row.rig.mirror)." }
        if ($race -ceq 'dwarf') { Assert-DwarfSeated $row $step.id }
        elseif ($race -ceq 'halfling') {
            if ($row.mounted -ne $true -or $row.poseHealthy -ne $true -or $row.poseFailure -or [string]$row.poseProfile -cnotmatch '^small-(default-halfling|halfling-male(-fat|-thin)?)-horse-v1$' -or $row.footClamps -ne 0) { throw "$($step.id) is not a healthy Small seat: $($row.poseProfile), '$($row.poseFailure)'." }
            Assert-BarebackMesh $row $step.id; Assert-Astride $row $Species $step.id
        }
        else {
            Assert-ShortLegPair $row $step.id
            if ($null -ne (Get-KmcPlanField $row.seat 'declaredSeatTop')) { throw "$($step.id) left the older seat." }
            Assert-Astride $row $Species $step.id
            if ($key -ceq 'human-right') { Assert-ReleasedHuman $row $Species $step.id }
        }
        if ($left -and $right.ContainsKey($race)) {
            Assert-MirrorOf $right[$race] $row $Species $step.id
        }
        if (-not $left) { $right[$race] = $row }
        if ($rides) {
            $still = Get-BarebackSeat $Run "still-$key"; Assert-ShortLegPair $still "still-$key"; Assert-Astride $still $Species "still-$key"
            $w = (Get-KmcPlanRow $Run "still-$key").result.sinceLast
            if ($null -eq $w -or $w.fault -or $w.meshFault -or $w.frames -lt 80 -or $w.meshFrames -lt 80 -or $w.moving -ne 0) { throw "still-$key was measured on $($w.frames) frames, $($w.moving) moving: $($w.fault) $($w.meshFault)" }
            if ($left) { Assert-NoDeeper $race (Get-Deepest $key @($step.id, "still-$key") @("still-$key")) (Get-Deepest "$race-right" @("seat-$race-right", "still-$race-right") @("still-$race-right")) 0.01 'at rest' }
        }
        [void](Get-BarebackShots $Run $step.id 4)
        if ((Get-KmcPlanRow $Run ('off-' + $key)).result.dismounted -ne $true) { throw "$($step.id) did not dismount by the ordinary control." }
    }
    if (-not $rides) { continue }
    Case "$race $hand-handed through a ride and an attack" {
        foreach ($part in @('rode', 8, 5), @('fought', 40, 0)) {
            $id = "$($part[0])-$key"; $row = Get-BarebackSeat $Run $id; Assert-ShortLegPair $row $id; Assert-Astride $row $Species $id
            $w = (Get-KmcPlanRow $Run $id).result.sinceLast
            if ($null -eq $w -or $w.fault -or $w.meshFault -or $w.frames -lt $part[1] -or $w.moving -lt $part[2] -or $w.meshFrames -lt 1) { throw "$id was measured on $($w.frames) frames, $($w.moving) moving: $($w.fault) $($w.meshFault)" }
            if ($null -eq (Get-KmcPlanField $w 'framesLegsOnOneSide') -or $w.framesLegsOnOneSide -ne 0) { throw "Before $id both legs were on one side in $($w.framesLegsOnOneSide) frames." }
            if ([double]$w.maximumHipsBesideCentre -gt 0.10) { throw "Before $id the hips were $($w.maximumHipsBesideCentre) beside the seat's own middle." }
        }
        $swings = @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and [string]$_.step -ceq "hit-$key" -and [string]$_.by -ceq 'rider' -and [string]$_.to -ceq "t-$key" })
        if ((Get-KmcPlanRow $Run "hit-$key").result.acted -ne $true -or $swings.Count -lt 1) { throw "Mounted, $key made $($swings.Count) attack(s)." }
        $deepest[$key] = Get-Deepest $key @("rode-$key", "fought-$key") @("rode-$key", "fought-$key")
        if ($left) { Assert-NoDeeper $race $deepest[$key] $deepest["$race-right"] 0.02 'in the ride and the attack' }
    }
}
if ($Run.finish.mounted -ne 0) { throw 'The rider was still mounted at the end.' }
if ($Species -ceq 'Mammoth' -and (Get-KmcPlanRow $Run 'release').result.released -cnotmatch '^[0-9a-f-]{36}$') { throw 'The disposable companion was not released at the end.' }
