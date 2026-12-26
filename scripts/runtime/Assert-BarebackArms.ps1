param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# The stock Bear or Boar in a fight (cavalier-plans/bearboar-*-arms, -ranged, -charge, -turns and -strikes.json): its own attacks on foot,
# and an armoured dwarf fighting from its back. The generic reader already binds every command, attack rule and delivery;
# these cases say which attacks each plan must show and that the seat held through them.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$own = Get-BarebackRider $Profile
# The natural weapons of each later companion, read from the installed game, and whether a landed bite trips. Bear and Boar bring attacks of their
# own beside these (rend, ferocity) and keep their older checks.
$natural = @{ 'Dog' = @('Bite'); 'Wolf' = @('Bite'); 'Elk' = @('Gore','Hoof','Hoof'); 'Smilodon' = @('Bite','Claw','Claw','Claw','Claw'); 'Leopard' = @('Bite','Claw','Claw'); 'Monitor Lizard' = @('Bite') }
$trips = 'Dog','Wolf','Leopard','Monitor Lizard'
function Get-WeaponKinds([string[]]$Names) {
    return (@(foreach ($name in $Names) { if ($name.Split(':')[0] -cnotmatch 'Bite|Claw|Gore|Hoof') { throw "Unknown natural weapon $name." }; $Matches[0] }) | Sort-Object) -join ','
}
# What the game itself says the companion bears, from the plan's first look at it: the same everywhere, whatever a mod gave the animal.
function Get-BarebackWeapons($Run) {
    foreach ($row in $Run.steps) {
        $companion = Get-KmcPlanField @(Get-KmcPlanField $row.result 'seat')[0] 'companion'; $held = Get-KmcPlanField $companion 'naturalWeapons'
        if ($null -ne $held) { if (@($held).Count -lt 1) { throw 'The companion bears no natural weapon.' }; return @($held | ForEach-Object { [string]$_ }) }
    }
    throw 'The plan does not say which natural weapons the companion bears.'
}
function Get-BarebackSwings($Run, [string[]]$Steps, [string]$By, [string]$To) {
    return @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and $Steps -ccontains [string]$_.step -and [string]$_.by -ceq $By -and [string]$_.to -ceq $To -and -not $_.opportunity })
}
# Approach: the turn-based plan's companion walks up first, which leaves it one attack; where it already stood in reach it has all of them.
function Assert-BarebackOwnAttack($Run, [string]$Step, [string]$Species, [switch]$Approach) {
    $row = Get-KmcPlanRow $Run $Step
    $own = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'riderMount' })
    if ($row.result.acted -ne $true -or $own.Count -lt 1 -or @($own | Where-Object { $_.to -cne 't-own' }).Count) { throw "On foot the $Species made $($own.Count) attack(s) on its target." }
    $has = @(Get-BarebackWeapons $Run); $swung = @($own | ForEach-Object { [string]$_.weapon })
    if (@($swung | Where-Object { $has -cnotcontains $_ }).Count) { throw "On foot the $Species attacked with $($swung -join ', '), but it bears $($has -join ', ')." }
    # A full attack of the companion: every natural weapon it bears, each once.
    if (-not ($Approach -and $own.Count -eq 1 -and $own[0].full -eq $false)) {
        if (@($own | Where-Object { $_.full -ne $true -or [int]$_.count -ne $has.Count }).Count -or (@($swung | Sort-Object) -join '|') -cne (@($has | Sort-Object) -join '|')) { throw "On foot the $Species swung $($swung -join ', ') (full $(@($own | ForEach-Object { $_.full }) -join ',')), not one full attack with $($has -join ', ')." }
    }
    if ($natural.ContainsKey($Species) -and [string]$Run.id -clike 'cav08-*') {
        $kinds = Get-WeaponKinds $has; if ($kinds -cne ((@($natural[$Species]) | Sort-Object) -join ',')) { throw "In the base game the $Species bears $kinds." }
    }
    Assert-BarebackTrips $Run @($Step) $Species
    if (@(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'rider' }).Count) { throw 'The rider on foot attacked in the companion''s own order.' }
}
# Each bite that hit, by its own attack roll, is followed by exactly one trip attempt of the same animal on the same target, which names that bite as
# its cause. Nothing else of the animal trips, and an animal without the tripping bite never does. Ridden or not.
function Assert-BarebackTrips($Run, [string[]]$Steps, [string]$Species) {
    if (-not $natural.ContainsKey($Species)) { return }
    $made = @($Run.events | Where-Object { [string]$_.k -ceq 'maneuver' -and $Steps -ccontains [string]$_.step -and [string]$_.by -ceq 'riderMount' -and [string]$_.type -ceq 'Trip' })
    $landed = 0
    foreach ($bite in @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and $Steps -ccontains [string]$_.step -and [string]$_.by -ceq 'riderMount' -and [string]$_.category -ceq 'Bite' })) {
        $roll = @($Run.events | Where-Object { [string]$_.k -ceq 'roll' -and $_.id -eq $bite.roll }); if ($roll.Count -ne 1 -or $roll[0].hit -isnot [bool]) { throw "A bite of the $Species holds no single attack roll." }
        $followed = @($made | Where-Object { $_.parent -eq $bite.id -and [string]$_.to -ceq [string]$bite.to }).Count
        $due = [int]($roll[0].hit -and $trips -ccontains $Species); $landed += $due
        if ($followed -ne $due) { throw "A bite of the $Species that $(if ($roll[0].hit) { 'hit' } else { 'missed' }) $($bite.to) made $followed trip attempt(s), not $due." }
    }
    if ($made.Count -ne $landed) { throw "The $Species made $($made.Count) trip attempt(s) for $landed landed bite(s)." }
}
function Assert-BarebackFought($Run, [string]$Step, [string]$Species, [string]$PetUnit, [string]$Profile) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit $own.size); Assert-BarebackSeated $row $Step $Profile
    if ([string]$row.rig.race -cnotlike "*$($own.race)*") { throw "The rider is not the plan's $($own.race)." }
    return $row
}
function Assert-BarebackReleased($Run, $Row) {
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true) { throw 'The ordinary dismount failed.' }
    if ((Get-KmcPlanRow $Run 'release').result.released -cne $Row.companion.id -or $Run.finish.mounted -ne 0) { throw 'The disposable companion was not released at the end.' }
}
switch -Regex ([string]$Run.plan.name) {
    '-arms$' {
        Case 'the companion attacks on foot with its own natural weapons' { Assert-BarebackOwnAttack $Run 'hit-own' $Species }
        Case 'the rider and the carried companion both attack in one order' {
            $span = @('hit-pair','own-pair','stop-pair')
            $rider = Get-BarebackSwings $Run $span 'rider' 't-pair'; $mount = Get-BarebackSwings $Run $span 'riderMount' 't-pair'
            if ((Get-KmcPlanRow $Run 'hit-pair').result.acted -ne $true -or $rider.Count -lt 1) { throw "Mounted, the rider made $($rider.Count) attack(s) on its target." }
            if ($mount.Count -lt 1) { throw "The carried $Species made no attack of its own in the kept order." }; Assert-BarebackTrips $Run $span $Species
            if (@($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and $span -ccontains [string]$_.step -and [string]$_.by -cin @('rider','riderMount') -and [string]$_.to -cne 't-pair' }).Count) { throw 'The pair attacked another target.' }
        }
        Case 'the seat through the approach and the attacks' {
            $row = Assert-BarebackFought $Run 'fought' $Species $PetUnit $Profile
            Assert-BarebackWatch $Run 'fought' 5 1
            if (@(Get-BarebackShots $Run 'fought' 8 | Where-Object { [string]$_.name -clike 'bareback-hit-pair-live*' -or [string]$_.name -clike 'bareback-own-pair-live*' }).Count -lt 1) { throw 'No render of the pair closing or striking.' }
            Assert-BarebackReleased $Run $row
        }
    }
    '-ranged$' {
        Case 'the rider shoots from the saddle' {
            $shots = Get-BarebackSwings $Run @('shot') 'rider' 't-far'
            if ((Get-KmcPlanRow $Run 'shot').result.acted -ne $true -or $shots.Count -lt 1 -or @($shots | Where-Object { [string]$_.weapon -cnotlike '*Longbow*' }).Count) { throw "From the saddle the rider made $($shots.Count) bow shot(s)." }
            [void](Assert-BarebackFought $Run 'shot-seat' $Species $PetUnit $Profile)
        }
        Case 'the rider casts from the saddle' {
            if ((Get-KmcPlanRow $Run 'cast').result.acted -ne $true) { throw 'The spell was not cast.' }
            $row = Assert-BarebackFought $Run 'cast-seat' $Species $PetUnit $Profile
            Assert-BarebackWatch $Run 'cast-seat' 2 0
            Assert-BarebackReleased $Run $row
        }
    }
    '-charge$' {
        Case 'the mounted pair charges' {
            $strike = @(Get-BarebackSwings $Run @('charge') 'rider' 't-charge' | Where-Object { $_.charge })
            if ((Get-KmcPlanRow $Run 'charge').result.acted -ne $true -or $strike.Count -lt 1) { throw "The charge made $($strike.Count) charging attack(s)." }
        }
        Case 'the seat through the charge' {
            $row = Assert-BarebackFought $Run 'charged' $Species $PetUnit $Profile
            Assert-BarebackWatch $Run 'charged' 5 3
            if (@(Get-BarebackShots $Run 'charged' 8 | Where-Object { [string]$_.name -clike 'bareback-charge-live*' }).Count -lt 1) { throw 'No render of the charge.' }
            Assert-BarebackReleased $Run $row
        }
    }
    '-turns$' {
        Case 'the companion attacks on foot on its own turn' { Assert-BarebackOwnAttack $Run 'hit-own' $Species -Approach }
        Case 'the rider attacks from the saddle on its turn' {
            $rider = Get-BarebackSwings $Run @('hit-pair') 'rider' 't-pair'
            if ((Get-KmcPlanRow $Run 'hit-pair').result.acted -ne $true -or $rider.Count -lt 1) { throw "On its turn the mounted rider made $($rider.Count) attack(s)." }
            [void](Assert-BarebackFought $Run 'fought' $Species $PetUnit $Profile)
        }
        Case 'the carried companion attacks in a kept order' {
            $span = @('hit-kept','own-kept','stop-kept')
            $mount = Get-BarebackSwings $Run $span 'riderMount' 't-pair'
            if ($mount.Count -lt 1) { throw "The carried $Species made no attack of its own in the kept order." }; Assert-BarebackTrips $Run $span $Species
            $row = Assert-BarebackFought $Run 'kept' $Species $PetUnit $Profile
            Assert-BarebackReleased $Run $row
        }
    }
    '-strikes$' {
        # Base game only: no stock companion has Pounce there, so nothing but standing beside the enemy earns the full attack.
        Case 'every natural weapon once beside the enemy' { Assert-BarebackOwnAttack $Run 'hit-beside' $Species }
        Case 'one attack after walking up' {
            $swings = @(Get-KmcPlanEvents $Run 'hit-moved' 'attack' @{ by = 'riderMount' })
            if ((Get-KmcPlanRow $Run 'hit-moved').result.acted -ne $true -or $swings.Count -ne 1 -or $swings[0].to -cne 't-own' -or $swings[0].full -or $swings[0].charge) { throw "After walking up the $Species made $($swings.Count) attack(s), full $(@($swings | ForEach-Object { $_.full }) -join ',')." }
            Assert-BarebackTrips $Run @('hit-moved') $Species
        }
        Case 'one attack in its own charge' {
            $swings = @(Get-KmcPlanEvents $Run 'rush' 'attack' @{ by = 'riderMount' })
            if ((Get-KmcPlanRow $Run 'rush').result.acted -ne $true -or $swings.Count -ne 1 -or $swings[0].to -cne 't-own' -or $swings[0].full -or -not $swings[0].charge) { throw "Its own charge brought the $Species $($swings.Count) attack(s), full $(@($swings | ForEach-Object { $_.full }) -join ',')." }
            Assert-BarebackTrips $Run @('rush') $Species
        }
        Case 'no free full attack behind a Mounted Charge' {
            $span = @('charge','after','charged'); $rider = Get-BarebackSwings $Run $span 'rider' 't-pair'; $mount = Get-BarebackSwings $Run $span 'riderMount' 't-pair'
            if ((Get-KmcPlanRow $Run 'charge').result.acted -ne $true -or $rider.Count -ne 1 -or -not $rider[0].charge) { throw "The Mounted Charge brought the rider $($rider.Count) attack(s)." }
            if ($mount.Count -gt 1 -or @($mount | Where-Object { $_.full -or $_.charge }).Count) { throw "Behind the Mounted Charge the $Species made $($mount.Count) attack(s), full $(@($mount | ForEach-Object { $_.full }) -join ',')." }
            Assert-BarebackTrips $Run $span $Species
            $row = Assert-BarebackFought $Run 'charged' $Species $PetUnit $Profile
            Assert-BarebackReleased $Run $row
        }
    }
    default { throw "No fight cases for the plan $($Run.plan.name)." }
}
