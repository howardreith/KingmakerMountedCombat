param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# The stock Bear or Boar brought down under its rider (cavalier-plans/bearboar-*-falls.json): the existing rider fall, once for
# each fall of the mount, and none while a ferocious mount fights on below zero hit points.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$own = Get-BarebackRider $Profile
function Get-BarebackFallState($Run, [string]$Step, [string]$Unit) {
    $state = @((Get-KmcPlanRow $Run $Step).after | Where-Object { $_.unit -ceq $Unit })
    if ($state.Count -ne 1) { throw "$Step did not record $Unit." }
    return $state[0]
}
function Assert-BarebackOneFall($Run, [string]$Step, [string]$Seen, [string]$Life) {
    if ((Get-KmcPlanRow $Run $Step).result.unseated -ne $true) { throw "$Step did not end the mounted pair." }
    $mount = Get-BarebackFallState $Run $Step 'riderMount'
    # What the trace saw in the step decides. Out of combat the game wakes every unconscious unit on its next tick
    # (UnitReturnToConsciousController), at one hit point or its level, so the state after the step may already be the woken one.
    # The same tick wakes one that died into Death's Door, which is not yet finally dead: only where the trace shows that condition.
    $lives = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'life' -and [string]$_.unit -ceq 'riderMount' })
    if ($lives.Count -lt 1 -or [string]$lives[0].state -cne $Life -or [int]$lives[0].hp -ge 0) { throw "$Step did not bring the companion down as $Life`: $(@($lives | ForEach-Object { "$($_.state) at $($_.hp)" }) -join ', ')." }
    $door = @($Run.events | Where-Object { [string]$_.step -ceq $Step -and [string]$_.k -ceq 'cond' -and [string]$_.unit -ceq 'riderMount' -and [string]$_.condition -ceq 'DeathDoor' -and $_.on -eq $true }).Count -eq 1
    $woken = ($Life -ceq 'Unconscious' -or $door) -and $lives.Count -eq 2 -and [string]$lives[1].state -ceq 'Conscious' -and [int]$lives[1].hp -ge 1 -and $mount.combat -ne $true
    if (-not $woken -and ($lives.Count -ne 1 -or [string]$mount.life -cne $Life)) { throw "$Step left the companion $($mount.life), not $Life." }
    # One landing check of the rider for this fall and no second one afterwards; it landed safely, so nothing was dealt to it.
    $checks = @($Run.events | Where-Object { [string]$_.step -cin @($Step, $Seen) -and [string]$_.k -ceq 'skill' -and [string]$_.by -ceq 'rider' })
    if ($checks.Count -ne 1) { throw "$Step raised $($checks.Count) landing checks of the rider, not one." }
    if (@($Run.events | Where-Object { [string]$_.step -cin @($Step, $Seen) -and [string]$_.k -ceq 'deal' -and [string]$_.to -ceq 'rider' }).Count) { throw "$Step hurt a rider who landed safely." }
    $row = Get-BarebackSeat $Run $Seen
    if ($row.mounted -ne $false -or [string]$row.riderSize -cne $own.size) { throw "$Seen still shows a mounted rider." }
    $before = @((Get-KmcPlanRow $Run $Step).before | Where-Object { $_.unit -ceq 'rider' })[0]; $rider = Get-BarebackFallState $Run $Step 'rider'
    if ($rider.hp -ne $before.hp -or $rider.prone -ne $false -or [string]$rider.life -cne 'Conscious') { throw "$Step cost the rider hit points, its footing or its consciousness." }
}
if ($Species -ceq 'Boar') {
    Case 'the ridden companion fights on below zero hit points' {
        $row = Get-BarebackSeat $Run 'below-zero'; $mount = Get-BarebackFallState $Run 'wounded' 'riderMount'
        if ([int]$mount.hp -ge 0 -or [string]$mount.life -cne 'Conscious') { throw "The wounded Boar has $($mount.hp) hit points and is $($mount.life)." }
        # Negative hit points alone throw nobody: seated, healthy, no landing check.
        Assert-BarebackSeated $row 'below-zero' $Profile
        if (@($Run.events | Where-Object { [string]$_.step -cin @('wounded','fighting-on','below-zero') -and [string]$_.k -cin @('skill','prone') }).Count) { throw 'The rider of a conscious Boar was thrown or checked.' }
    }
    Case 'the healed companion carries its rider on' {
        $row = Get-BarebackSeat $Run 'reseat'; [void](Test-BarebackRule $row 'reseat' $Species $PetUnit $own.size); Assert-BarebackSeated $row 'reseat' $Profile
        # It never went down before its death, and nobody mounted a second time.
        if (@($Run.events | Where-Object { [string]$_.k -ceq 'life' -and [string]$_.unit -ceq 'riderMount' -and [string]$_.step -cne 'death' }).Count) { throw 'The Boar lost consciousness before it was killed.' }
        if (@($Run.steps | Where-Object { [string]$_.do -ceq 'mount' }).Count -ne 1) { throw 'The rider did not stay on one ride.' }
    }
}
else {
    Case 'the collapse of the ridden companion throws the rider once' { Assert-BarebackOneFall $Run 'collapse' 'collapsed' 'Unconscious' }
    Case 'the recovered companion is ridden again' {
        $row = Get-BarebackSeat $Run 'reseat'; [void](Test-BarebackRule $row 'reseat' $Species $PetUnit $own.size); Assert-BarebackSeated $row 'reseat' $Profile
    }
}
Case 'its death throws the rider once' {
    Assert-BarebackOneFall $Run 'death' 'dead' 'Dead'
    if ($Run.finish.mounted -ne 0) { throw 'The plan did not end with the rider on foot.' }
}
