param($Run, [string]$Species, [string]$PetUnit, [string]$Profile)
# The stock Bear or Boar in a fight (cavalier-plans/bearboar-*-arms, -ranged, -charge, -turns and -strikes.json): its own attacks on foot,
# and an armoured dwarf fighting from its back. The generic reader already binds every command, attack rule and delivery;
# these cases say which attacks each plan must show and that the seat held through them.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1'); . (Join-Path $PSScriptRoot 'MountedPounceChecks.ps1')
$own = Get-BarebackRider $Profile
# The natural weapons of each later companion, read from the installed game, and whether a landed bite trips. Bear and Boar bring attacks of their
# own beside these (rend, ferocity) and keep their older checks.
$natural = @{ 'Dog' = @('Bite'); 'Wolf' = @('Bite'); 'Elk' = @('Gore','Hoof','Hoof'); 'Smilodon' = @('Bite','Claw','Claw','Claw','Claw'); 'Leopard' = @('Bite','Claw','Claw'); 'Monitor Lizard' = @('Bite') }
$trips = 'Dog','Wolf','Leopard','Monitor Lizard'
function Get-WeaponKinds([string[]]$Names) {
    return (@(foreach ($name in $Names) { if ($name.Split(':')[0] -cnotmatch 'Bite|Claw|Gore|Hoof') { throw "Unknown natural weapon $name." }; $Matches[0] }) | Sort-Object) -join ','
}
# What the game itself says the companion bears at the moment of this order, whatever a mod gave the animal before or after it.
function Get-BarebackWeapons($Run, [string]$Step) {
    $held = Get-KmcPlanField (Get-KmcPlanRow $Run $Step).result 'weapons'
    if (@($held | Where-Object { $_ }).Count -lt 1) { throw "$Step does not say which natural weapons the companion bears." }
    return @($held | ForEach-Object { [string]$_ })
}
# How far the animal itself went during the order, in metres over the ground.
function Get-BarebackWay($Run, [string]$Step) {
    $from = Get-KmcPlanState $Run $Step 'riderMount' -Before; $to = Get-KmcPlanState $Run $Step 'riderMount'
    return [Math]::Sqrt([Math]::Pow([double]$to.at[0] - [double]$from.at[0], 2) + [Math]::Pow([double]$to.at[2] - [double]$from.at[2], 2))
}
# How far the animal stood from its enemy when the order was given.
function Get-BarebackGap($Run, [string]$Step) {
    $one = Get-KmcPlanState $Run $Step 'riderMount' -Before; $two = Get-KmcPlanState $Run $Step 't-own' -Before
    return [Math]::Sqrt([Math]::Pow([double]$one.at[0] - [double]$two.at[0], 2) + [Math]::Pow([double]$one.at[2] - [double]$two.at[2], 2))
}
function Get-BarebackSwings($Run, [string[]]$Steps, [string]$By, [string]$To) {
    return @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and $Steps -ccontains [string]$_.step -and [string]$_.by -ceq $By -and [string]$_.to -ceq $To -and -not $_.opportunity })
}
# One: the order is for a single attack. In turn-based combat the game makes a full one only in the attack mode the player's cursor chose for the turn
# (TurnController.EnabledFullAttack), which no plan touches; the full attack is proved in real time.
function Assert-BarebackOwnAttack($Run, [string]$Step, [string]$Species, [switch]$One) {
    $row = Get-KmcPlanRow $Run $Step
    # What the order itself swung, by its own command. An attack of opportunity in the same seconds is the game's and proves nothing here either way.
    $order = Get-KmcPlanField $row.result 'command'; if ($null -eq $order) { throw "$Step does not name its order." }
    $all = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'riderMount' } | Where-Object { -not $_.opportunity }); $own = @($all | Where-Object { $_.order -eq $order })
    if ($own.Count -ne $all.Count) { throw "In $Step the $Species made $($all.Count - $own.Count) attack(s) outside its order." }
    if (@($own | Where-Object { $_.charge }).Count) { throw "In $Step the $Species charged." }
    if ($row.result.acted -ne $true -or $own.Count -lt 1 -or @($own | Where-Object { $_.to -cne 't-own' }).Count) { throw "On foot the $Species made $($own.Count) attack(s) on its target." }
    $has = @(Get-BarebackWeapons $Run $Step); $swung = @($own | ForEach-Object { [string]$_.weapon })
    if (@($swung | Where-Object { $has -cnotcontains $_ }).Count) { throw "On foot the $Species attacked with $($swung -join ', '), but it bears $($has -join ', ')." }
    if ($One) { if ($own.Count -ne 1 -or $own[0].full -ne $false -or $own[0].count -ne 1) { throw "Ordered to attack once on foot, the $Species made $($own.Count) attack(s), full $(@($own | ForEach-Object { $_.full }) -join ',')." } }
    # A full attack of the companion: every natural weapon it bears, each once.
    else {
        if (@($own | Where-Object { $_.full -ne $true -or [int]$_.count -ne $has.Count }).Count -or (@($swung | Sort-Object) -join '|') -cne (@($has | Sort-Object) -join '|')) { throw "On foot the $Species swung $($swung -join ', ') (full $(@($own | ForEach-Object { $_.full }) -join ',')), not one full attack with $($has -join ', ')." }
    }
    if ($natural.ContainsKey($Species) -and [string]$Run.id -clike 'cav08-*') {
        $kinds = Get-WeaponKinds $has; if ($kinds -cne ((@($natural[$Species]) | Sort-Object) -join ',')) { throw "In the base game the $Species bears $kinds." }
    }
    Assert-BarebackTrips $Run @($Step) $Species
    if (@(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'rider' } | Where-Object { -not $_.opportunity }).Count) { throw 'The rider on foot attacked in the companion''s own order.' }
}
# The game's own charge of the companion on foot, in real time. The grown Smilodon and Leopard have Pounce (AddMechanicsFeature 11 in
# AnimalCompanionUpgradeSmilodon and -Leopard), so theirs brings every natural weapon once; any other animal's brings one attack.
$pounces = 'Smilodon','Leopard'
function Assert-BarebackRush($Run, [string]$Step, [string]$Species, [string[]]$Has) {
    $swings = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'riderMount' } | Where-Object { -not $_.opportunity }); $swung = @($swings | ForEach-Object { [string]$_.weapon })
    if (@($swung | Where-Object { $Has -cnotcontains $_ }).Count) { throw "In its charge the $Species attacked with $($swung -join ', '), but it bears $($Has -join ', ')." }
    $all = $pounces -ccontains $Species; $said = "Its own charge brought the $Species $($swings.Count) attack(s), full $(@($swings | ForEach-Object { $_.full }) -join ',')."
    if ((Get-KmcPlanRow $Run $Step).result.acted -ne $true -or $swings.Count -ne $(if ($all) { $Has.Count } else { 1 }) -or @($swings | Where-Object { $_.to -cne 't-own' -or [bool]$_.full -ne $all -or -not $_.charge }).Count) { throw $said }
    if ($all -and (@($swung | Sort-Object) -join '|') -cne (@($Has | Sort-Object) -join '|')) { throw "$said It swung $($swung -join ', '), not each weapon once." }
}
# The mount's part in its rider's charge: with a weapon the game says it bears at that order, and its bite trips as any other bite of it.
function Assert-BarebackStrike($Run, [string]$Step, [string]$Species) {
    $has = @(Get-BarebackWeapons $Run $Step)
    if ($natural.ContainsKey($Species) -and [string]$Run.id -clike 'cav08-*') {
        $kinds = Get-WeaponKinds $has; if ($kinds -cne ((@($natural[$Species]) | Sort-Object) -join ',')) { throw "In the base game the $Species bears $kinds." }
    }
    foreach ($swing in @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'riderMount' })) {
        if ($has -cnotcontains [string]$swing.weapon) { throw "In its rider's charge the $Species struck with $($swing.weapon), but it bears $($has -join ', ')." }
    }
    # The rider may strike up to 5 cm beyond the reach. So may the mount in the same charge; up to 0.3.1 it could not, and a run that ended inside those
    # 5 cm robbed it of its attack. A record with the allowance in it holds the whole reach already.
    $follow = Get-KmcPlanField (Get-KmcPlanRow $Run $Step).result 'follow'
    $short = $null -ne $follow -and [string]$follow.strike -ceq 'skipped' -and $(if (Test-KmcPlanAllowance $follow $Step) { [double]$follow.distance -le [double]$follow.reach } else { [double]$follow.distance -le [double]$follow.reach + 0.051 })
    if ($short) { throw "The charge stopped the $Species $($follow.distance) m from its target, just short of its reach of $($follow.reach) m, and it made no attack." }
    Assert-BarebackTrips $Run @($Step) $Species
}
# The one turn the ordered attacks of a step were made in, and whose it was: by the game's own round, turn owner and start.
function Get-BarebackTurn($Run, [string[]]$Steps, [string]$By, [string[]]$Owners) {
    $turns = @(Get-BarebackSwings $Run $Steps $By 't-own') + @(Get-BarebackSwings $Run $Steps $By 't-pair')
    $turns = @($turns | ForEach-Object { $t = @(Get-KmcPlanField $_ 'turn'); if ($t.Count -ne 3) { 'none' } else { $t -join '/' } } | Select-Object -Unique)
    if ($turns.Count -ne 1 -or $Owners -cnotcontains $turns[0].Split('/')[1]) { throw "The $By attacked in the turn(s) $($turns -join ', '), not in one turn of $($Owners -join ' or ')." }
    return $turns[0]
}
# The pair's very next turn after the one its rider struck in: one round later, and later by the game's clock.
function Assert-BarebackNextTurn([string]$First, [string]$Second) {
    $a = $First.Split('/'); $b = $Second.Split('/'); $culture = [Globalization.CultureInfo]::InvariantCulture
    if ([int]$b[0] -ne [int]$a[0] + 1 -or [double]::Parse($b[2], $culture) -le [double]::Parse($a[2], $culture)) { throw "The kept order's attack was in the turn $Second, not in the pair's next one after $First." }
}
# Each bite that hit, by its own attack roll, is followed by exactly one trip attempt of the same animal on the same target, which names that bite as
# its cause. Nothing else of the animal trips, and an animal without the tripping bite never does. Ridden or not.
function Assert-BarebackTrips($Run, [string[]]$Steps, [string]$Species) {
    if (-not $natural.ContainsKey($Species)) { return }
    $made = @($Run.events | Where-Object { [string]$_.k -ceq 'maneuver' -and $Steps -ccontains [string]$_.step -and [string]$_.by -ceq 'riderMount' -and [string]$_.type -ceq 'Trip' })
    $landed = 0
    foreach ($bite in @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and $Steps -ccontains [string]$_.step -and [string]$_.by -ceq 'riderMount' -and [string]$_.category -ceq 'Bite' })) {
        $roll = @($Run.events | Where-Object { [string]$_.k -ceq 'roll' -and $_.id -eq $bite.roll }); if ($roll.Count -ne 1 -or $roll[0].hit -isnot [bool] -or $roll[0].attack -ne $bite.id) { throw "A bite of the $Species holds no single attack roll of its own." }
        $followed = @($made | Where-Object { $_.parent -eq $bite.id -and [string]$_.to -ceq [string]$bite.to }).Count
        # The game's own exception: nobody is tripped who lies already or is getting up.
        $due = [int]($roll[0].hit -and $trips -ccontains $Species -and (Get-KmcPlanField $bite 'down') -ne $true); $landed += $due
        if ($followed -ne $due) { throw "A bite of the $Species that $(if ($roll[0].hit) { 'hit' } else { 'missed' }) $($bite.to) made $followed trip attempt(s), not $due." }
    }
    if ($made.Count -ne $landed) { throw "The $Species made $($made.Count) trip attempt(s) for $landed landed bite(s)." }
}
# A declared 19 can still miss: without a trip that followed a bite, the plan has not shown what it is for, however soundly the animal fought.
function Assert-BarebackTripShown($Run, [string[]]$Steps, [string]$Species) {
    if ($trips -cnotcontains $Species) { return }
    # Of the ordered attack: a bite in reaction trips as well and shows nothing of the order.
    # And of an order that a step recorded and the animal itself began: another ordinary bite in the same span shows nothing of it either.
    $began = @($Run.events | Where-Object { [string]$_.k -ceq 'command' -and [string]$_.unit -ceq 'riderMount' -and [string]$_.phase -ceq 'start' } | ForEach-Object { $_.command })
    $orders = @($Steps | ForEach-Object { Get-KmcPlanField (Get-KmcPlanRow $Run $_).result 'order' } | Where-Object { $null -ne $_ -and $began -contains $_ })
    $ordered = @($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and $Steps -ccontains [string]$_.step -and [string]$_.by -ceq 'riderMount' -and -not $_.opportunity -and $null -ne (Get-KmcPlanField $_ 'order') -and $orders -contains $_.order } | ForEach-Object { $_.id })
    if (@($Run.events | Where-Object { [string]$_.k -ceq 'maneuver' -and $Steps -ccontains [string]$_.step -and [string]$_.by -ceq 'riderMount' -and [string]$_.type -ceq 'Trip' -and $ordered -contains $_.parent }).Count -lt 1) { throw "Not exercised: no bite of the $Species landed on a standing target in $($Steps -join ', '), so nothing shows its trip." }
}
function Assert-BarebackFought($Run, [string]$Step, [string]$Species, [string]$PetUnit, [string]$Profile) {
    $row = Get-BarebackSeat $Run $Step; [void](Test-BarebackRule $row $Step $Species $PetUnit $own.size); Assert-BarebackSeated $row $Step $Profile
    if ([string]$row.rig.race -cnotlike "*$($own.race)*") { throw "The rider is not the plan's $($own.race)." }
    # Wherever the plan also measured the way there, a leg swung over to the other's side is a fault, however sound the seat is at its end.
    $watch = Get-KmcPlanField (Get-KmcPlanRow $Run $Step).result 'sinceLast'
    if ($null -ne $watch -and ($watch.fault -or $null -eq (Get-KmcPlanField $watch 'framesLegsOnOneSide') -or $watch.framesLegsOnOneSide -ne 0)) { throw "Before $Step both legs were on one side in $(Get-KmcPlanField $watch 'framesLegsOnOneSide') frames: $($watch.fault)" }
    return $row
}
function Assert-BarebackReleased($Run, $Row) {
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true) { throw 'The ordinary dismount failed.' }
    if ((Get-KmcPlanRow $Run 'release').result.released -cne $Row.companion.id -or $Run.finish.mounted -ne 0) { throw 'The disposable companion was not released at the end.' }
}
switch -Regex ([string]$Run.plan.name) {
    '-arms$' {
        Case 'the companion attacks on foot with its own natural weapons' { Assert-BarebackOwnAttack $Run 'hit-own' $Species; Assert-BarebackTripShown $Run @('hit-own') $Species }
        Case 'the rider and the carried companion both attack in one order' {
            $span = @('hit-pair','own-pair','stop-pair')
            $rider = Get-BarebackSwings $Run $span 'rider' 't-pair'; $mount = Get-BarebackSwings $Run $span 'riderMount' 't-pair'
            if ((Get-KmcPlanRow $Run 'hit-pair').result.acted -ne $true -or $rider.Count -lt 1) { throw "Mounted, the rider made $($rider.Count) attack(s) on its target." }
            if ($mount.Count -lt 1) { throw "The carried $Species made no attack of its own in the kept order." }; Assert-BarebackTrips $Run $span $Species
            # The Leopard's first swing may be a claw: its plan declares no die here and shows the trip on foot only.
            if ($Species -cne 'Leopard') { Assert-BarebackTripShown $Run $span $Species }
            if (@($Run.events | Where-Object { [string]$_.k -ceq 'attack' -and $span -ccontains [string]$_.step -and [string]$_.by -cin @('rider','riderMount') -and [string]$_.to -cne 't-pair' -and -not $_.opportunity }).Count) { throw 'The pair attacked another target.' }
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
            [void](Assert-BarebackFought $Run 'shot-seat' $Species $PetUnit $Profile); Assert-BarebackWatch $Run 'shot-seat' 2 0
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
            # The generic reader checks each charged swing and its payment. In the base game the grown cats must actually pounce.
            Assert-BarebackStrike $Run 'charge' $Species
            if ([string]$Run.id -clike 'cav08-*' -and ($pounces -ccontains $Species -or $Species -ceq 'Elk')) {
                $pounce = Get-KmcPlanField (Get-KmcPlanRow $Run 'charge').result 'mountPounce'
                if ($pounce -isnot [bool] -or $pounce -ne ($pounces -ccontains $Species)) { throw "Unexpected or missing Pounce for the grown $Species." }
                $expected = if ($pounce) { $natural[$Species].Count } else { 1 }
                $swings = @(Get-BarebackSwings $Run @('charge') 'riderMount' 't-charge')
                if ($swings.Count -ne $expected -or (Get-KmcPlanState $Run 'charge' 't-charge').life -cne 'Conscious') { throw "Expected $expected attacks by the $Species against a surviving foe, saw $($swings.Count)." }
                # Each natural weapon once, or the first of the list: an Elk gores.
                $kinds = Get-WeaponKinds @($swings | ForEach-Object { [string]$_.weapon }); $due = (@($natural[$Species] | Select-Object -First $expected) | Sort-Object) -join ','; if ($kinds -cne $due) { throw "The $Species struck with $kinds, not $due." }
            }
        }
        Case 'the seat through the charge' {
            $row = Assert-BarebackFought $Run 'charged' $Species $PetUnit $Profile
            Assert-BarebackWatch $Run 'charged' 5 3
            if (@(Get-BarebackShots $Run 'charged' 8 | Where-Object { [string]$_.name -clike 'bareback-charge-moving*' }).Count -lt 1) { throw 'No render of the running charge.' }
            Assert-BarebackReleased $Run $row
        }
        if (@($Run.plan.steps | Where-Object { $_.id -ceq 'rested' }).Count) { Case 'left alone beside the living foe until its action is back it does not strike again' { Assert-PounceQuiet $Run 'charge' 'rested' 't-charge' } }
    }
    '-turns$' {
        Case 'the companion attacks on foot on its own turn' { Assert-BarebackOwnAttack $Run 'hit-own' $Species -One; [void](Get-BarebackTurn $Run @('hit-own') 'riderMount' @('riderMount')) }
        Case 'the rider attacks from the saddle on its turn' {
            $rider = Get-BarebackSwings $Run @('hit-pair') 'rider' 't-pair'
            if ((Get-KmcPlanRow $Run 'hit-pair').result.acted -ne $true -or $rider.Count -lt 1) { throw "On its turn the mounted rider made $($rider.Count) attack(s)." }
            [void](Get-BarebackTurn $Run @('hit-pair') 'rider' @('rider'))   # a pair acts in its rider's turn
            [void](Assert-BarebackFought $Run 'fought' $Species $PetUnit $Profile); Assert-BarebackWatch $Run 'fought' 2 0
        }
        Case 'the carried companion attacks in a kept order' {
            $span = @('hit-kept','own-kept','stop-kept')
            $mount = Get-BarebackSwings $Run $span 'riderMount' 't-pair'
            if ($mount.Count -lt 1) { throw "The carried $Species made no attack of its own in the kept order." }; Assert-BarebackTrips $Run $span $Species
            $now = Get-BarebackTurn $Run $span 'riderMount' @('rider'); Assert-BarebackNextTurn (Get-BarebackTurn $Run @('hit-pair') 'rider' @('rider')) $now
            $with = Get-BarebackTurn $Run $span 'rider' @('rider'); if ($with -cne $now) { throw "In the kept order the rider struck in the turn $with, the $Species in $now." }
            $row = Assert-BarebackFought $Run 'kept' $Species $PetUnit $Profile; Assert-BarebackWatch $Run 'kept' 2 0
            Assert-BarebackReleased $Run $row
        }
    }
    '-strikes$' {
        # Base game only, in real time, each order asking for as much as the game will give. Walking up costs nothing there: the game holds a full attack
        # back only for three seconds after a move action that is not an ordinary walk (UnitCombatState.HandleUnitCommandDidAct leaves UnitMoveTo out).
        Case 'every natural weapon once beside the enemy' {
            Assert-BarebackOwnAttack $Run 'hit-beside' $Species
            $far = Get-BarebackGap $Run 'hit-beside'; if ($far -gt 3) { throw "The $Species began $([Math]::Round($far, 2)) m from its enemy, not beside it." }
            $way = Get-BarebackWay $Run 'hit-beside'; if ($way -gt 1) { throw "The $Species went $([Math]::Round($way, 2)) m although it stood beside its enemy." }
        }
        Case 'every natural weapon once after walking up' {
            Assert-BarebackOwnAttack $Run 'hit-moved' $Species
            $way = Get-BarebackWay $Run 'hit-moved'; if ($way -lt 2) { throw "The $Species went only $([Math]::Round($way, 2)) m before its attack: nothing here shows a walk." }
        }
        Case 'every natural weapon once in its own charge, by Pounce' {
            Assert-BarebackRush $Run 'rush' $Species @(Get-BarebackWeapons $Run 'rush')
            $way = Get-BarebackWay $Run 'rush'; if ($way -lt 3) { throw "The $Species went only $([Math]::Round($way, 2)) m in its charge." }
            Assert-BarebackTrips $Run @('rush') $Species
            $first = Get-KmcPlanState $Run 'hit-beside' 'riderMount'; if ((Get-KmcPlanRow $Run 'release').result.released -cne (Get-BarebackSeat $Run 'end').companion.id -or $Run.finish.mounted -ne 0 -or $first.life -cne 'Conscious') { throw 'The disposable companion was not released at the end.' }
        }
    }
    default { throw "No fight cases for the plan $($Run.plan.name)." }
}
