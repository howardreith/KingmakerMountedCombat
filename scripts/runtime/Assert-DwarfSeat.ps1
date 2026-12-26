param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# Riders with short legs on the Horse or the Mammoth (cavalier-plans/dwarf-horse.json and dwarf-mammoth.json). A dwarf sits on the
# animal's measured back; a human keeps the older fixed seat, which these plans only recognise and record.
. (Join-Path $PSScriptRoot 'ShortLegSeatChecks.ps1')
foreach ($step in @($Run.plan.steps | Where-Object { $_.do -ceq 'observe' -and [string]$_.id -clike 'seat-*' })) {
    $key = ([string]$step.id).Substring(5); $parts = $key.Split('-'); $left = $parts.Count -gt 3
    Case ("$($parts[0]) $($parts[1]) preset $($parts[2])" + $(if ($left) { ' left-handed' })) {
        $row = Get-BarebackSeat $Run $step.id
        if ([string]$row.rig.race -notlike "*$($parts[0])*" -or ([string]$row.rig.gender).ToLowerInvariant() -cne $parts[1] -or [bool]$row.rig.mirror -ne $left) { throw "$($step.id) seats $($row.rig.race) $($row.rig.gender), mirror $($row.rig.mirror)." }
        if ($parts[0] -ceq 'dwarf') { Assert-DwarfSeated $row $step.id }
        else {
            Assert-ShortLegPair $row $step.id
            if ($null -ne (Get-KmcPlanField $row.seat 'declaredSeatTop')) { throw "$($step.id) human left the older seat." }
        }
        [void](Get-BarebackShots $Run $step.id 4)
        if ((Get-KmcPlanRow $Run ('off-' + $key)).result.dismounted -ne $true) { throw "$($step.id) did not dismount by the ordinary control." }
    }
    # The first dwarf rides and fights before the next body mounts, and the plan declares its cases in that order.
    if ($key -cne 'dwarf-male-0') { continue }
    Case 'the seat through a ride' {
        Assert-DwarfSeated (Get-BarebackSeat $Run 'rode') 'rode'
        Assert-BarebackWatch $Run 'rode' 8 5
    }
    Case 'the seat through an attack' {
        $swings = @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and [string]$_.step -ceq 'hit-pair' -and [string]$_.by -ceq 'rider' -and [string]$_.to -ceq 't-pair' })
        if ((Get-KmcPlanRow $Run 'hit-pair').result.acted -ne $true -or $swings.Count -lt 1) { throw "Mounted, the dwarf made $($swings.Count) attack(s)." }
        Assert-DwarfSeated (Get-BarebackSeat $Run 'fought') 'fought'
        Assert-BarebackWatch $Run 'fought' 5 1
    }
}
if ($Run.finish.mounted -ne 0) { throw 'The rider was still mounted at the end.' }
if ($Species -ceq 'Mammoth' -and (Get-KmcPlanRow $Run 'release').result.released -cnotmatch '^[0-9a-f-]{36}$') { throw 'The disposable companion was not released at the end.' }
