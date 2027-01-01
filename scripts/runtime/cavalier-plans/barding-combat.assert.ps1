param($Run)
# What each suit does to the Horse that wears it, in real time (BardingNumbers.cs; the rest is the game's own work).
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Goes([string]$Id, [string]$Name, [int]$ArmorClass, [int]$Speed) {
    $r = Bard $Id; Offered $r $Name $Id; if ($r.done -ne $true) { throw "$Id did not go on." }
    Same ([int]$r.before.ac + $ArmorClass) $r.after.ac "$Id, armor class"; Same ([int]$r.before.speed + $Speed) $r.after.speed "$Id, speed"; Same (Attacks $r.before) (Attacks $r.after) "$Id, attacks"; return
}
$bare = (Bard 'bare').after
Case 'each suit gives its own numbers once, and the list foretells them' {
    Goes 'leather' 'Leather Barding' 2 0; Goes 'breast' 'Breastplate Barding' 4 -15; Goes 'plate' 'Full Plate Barding' 3 0
    foreach ($row in @(@('leather', 2, 0, 0), @('breast', 6, -15, -4), @('plate', 9, -15, -6))) {
        $a = (Bard $row[0]).after; Given $a $row[1] $row[2] $row[3] $row[0]; Same "$($row[1])" (@($a.armor) -join ',') "$($row[0]), armor bonuses"; Same ([int]$bare.ac + $row[1]) $a.ac "$($row[0]), armor class"; Same ([int]$bare.flatFooted + $row[1]) $a.flatFooted "$($row[0]), flat-footed"; Same $bare.touch $a.touch "$($row[0]), touch"
        Same ([int]$bare.speed + $row[2]) $a.speed "$($row[0]), speed"; foreach ($n in 'mobility','athletics','stealth') { Same ([int]$bare.$n + $row[3]) $a.$n "$($row[0]), $n" }
        # Against a real rule of the game: a blow meets the suit, a touch and a brilliant weapon do not.
        Same ([int]$bare.defense.blow + $row[1]) $a.defense.blow "$($row[0]), a blow"; Same $bare.defense.touch $a.defense.touch "$($row[0]), a touch"; Same $bare.defense.brilliant $a.defense.brilliant "$($row[0]), a brilliant weapon"
    }
    Given $bare 0 0 0 'the bare Horse'; Given (Bard 'off').after 0 0 0 'the Horse without the suit'
    # Six seconds at the pace of the sheet: how far a charge would go, also at a speed the game itself would have slowed otherwise (50 to 40).
    foreach ($row in @(@('bare', 50), @('leather', 50), @('breast', 35), @('plate', 35))) { $a = (Bard $row[0]).after; Same $row[1] $a.speed "$($row[0]), speed"; if ([Math]::Abs([double]$a.chargeRange - $row[1] * 0.6096) -gt 0.002) { throw "$($row[0]): a charge would go $($a.chargeRange) m." } }
}
Case 'dexterity counts up to the limit of the suit' {
    Goes 'quick-plate' 'Full Plate Barding' 0 -15; Goes 'quick-breast' 'Breastplate Barding' -1 0; Goes 'slow-plate' 'Full Plate Barding' 9 -15
    if (-not @((Bard 'quick-plate').rows | Where-Object { [string]$_ -ceq 'Full Plate Barding: put on: no AC gain, speed -15, armor checks -6' }).Count) { throw "The list hides that plate gains nothing: $((Bard 'quick-plate').rows -join ' / ')." }
    # The score itself stays; what counts of it shows in the touch armor class, which no suit adds to.
    foreach ($id in 'quick-plate','quick-breast','quick-off') { Same 10 (Bard $id).after.dexterity "the dexterity of the quick Horse, $id" }; foreach ($id in 'slow-plate','slow-off') { Same -1 (Bard $id).after.dexterity "the dexterity of the slow Horse, $id" }
    $all = [int](Bard 'quick-off').after.touch - 10; Same ($all + 1) (Bard 'quick-plate').after.touch 'dexterity in plate'; Same ($all + 3) (Bard 'quick-breast').after.touch 'dexterity in the breastplate'; Same (Bard 'slow-off').after.touch (Bard 'slow-plate').after.touch 'the slow Horse in plate'
    Same ([int](Bard 'quick-plate').before.touch - 9) (Bard 'quick-plate').after.touch 'touch in plate'
}
Case 'mage armor does not add up with a suit, and natural armor does' {
    Goes 'warded-leather' 'Leather Barding' 0 0; Goes 'warded-plate' 'Full Plate Barding' 5 -15; Same ([int]$bare.ac + 4 + 2) (Bard 'warded-leather').before.ac 'the warded bare Horse'
    Same '2,4' (@((Bard 'warded-leather').after.armor | Sort-Object) -join ',') 'the two armor bonuses in leather'; Same '4,9' (@((Bard 'warded-plate').after.armor | Sort-Object) -join ',') 'the two armor bonuses in plate'
    Given (Bard 'warded-leather').after 2 0 0 'leather over mage armor'; Given (Bard 'warded-plate').after 9 -15 -6 'plate over mage armor'
    Same ([int]$bare.ac + 9 + 2) (Bard 'warded-plate').after.ac 'plate and natural armor'; Same (Numbers (Bard 'plate').after) (Numbers (Bard 'unwarded').after) 'plate after the wards'
    # The game takes every armor bonus off for a brilliant weapon, also the one that does not count: a fault of the game's own, for people as well. Natural armor stays, mage armor is taken off twice.
    Same ([int]$bare.defense.brilliant + 2 - 4) (Bard 'warded-plate').after.defense.brilliant 'a brilliant weapon against plate over mage armor'
    "    a brilliant weapon against plate over mage armor: $((Bard 'warded-plate').after.defense.brilliant), bare $($bare.defense.brilliant)"
}
Case 'a quicker pace is slowed by the same step' {
    $on = (Bard 'hasted-plate').after; $off = (Bard 'hasted-off').after; if ([int]$off.speed -le [int]$bare.speed) { throw 'The Horse was not hastened.' }
    Same ([int]$off.speed - 15) $on.speed 'the hastened Horse in plate'; Given $on 9 -15 -6 'plate under haste'; Given $off 0 0 0 'the hastened Horse without it'; Same (Numbers $bare) (Numbers (Bard 'settled').after) 'the Horse after the haste'
}
Case 'a real blow meets the armor class of the sheet' {
    $rolls = @{}; foreach ($n in 'plate','bare') { $all = @(Get-KmcPlanEvents $Run "hit-$n" 'roll' @{ by = "t-$n"; to = 'riderMount' }); if ($all.Count -ne 1) { throw "$($all.Count) blows at the $n Horse." }; $rolls[$n] = $all[0] }
    # Whether a foe's first blow finds the Horse flat-footed is the game's own matter, so each blow is held against the number that goes with it.
    Same $rolls.bare.bonus $rolls.plate.bonus 'the same blow'; $footing = { param($roll) $(if ($roll.flatFooted) { 'flatFooted' } else { 'ac' }) }
    Same $bare.(& $footing $rolls.bare) $rolls.bare.ac 'the bare Horse'; Same (Bard 'plate').after.(& $footing $rolls.plate) $rolls.plate.ac 'the Horse in plate'
    foreach ($r in $rolls.Values) { if ([bool]$r.hit -ne (12 + [int]$r.bonus -ge [int]$r.ac)) { throw "12 and $($r.bonus) against $($r.ac) was $($r.result)." } }
    "    12 and $($rolls.bare.bonus) against $($rolls.bare.ac) and $($rolls.plate.ac)"
}
Case 'the ride itself is slower' {
    # Metres over game seconds of the one ride, in a fight; the third number of a part is only what the sheet says.
    $pace = @{}; foreach ($n in 'bare','plate') { $parts = @(@((Get-KmcPlanRow $Run "ride-$n").result.walks)[0]); $m = 0.0; $t = 0.0; foreach ($part in $parts) { $m += [double]@($part)[0]; $t += [double]@($part)[1] }; if ($m -lt 4 -or $t -le 0) { throw "The $n ride covered $m m in $t s." }; $pace[$n] = $m / $t }
    if ([Math]::Abs($pace.plate / $pace.bare - 0.75) -gt 0.08) { throw "The pace went from $($pace.bare) to $($pace.plate) m/s, wanted three quarters." }
    "    $([Math]::Round($pace.bare, 2)) and $([Math]::Round($pace.plate, 2)) m/s"
}
Case 'a slower mount charges less far, and says so beyond it' {
    $free = Bard 'charge-bare'; $beyond = Bard 'charge-beyond'; $within = Bard 'charge-within'
    Same 15 (Bard 'short-plate').after.speed 'a speed of 20 in plate'; Given (Bard 'short-plate').after 9 -5 -6 'plate at a speed of 20'
    # Twice the speed in feet, and the circle drawn for the player is that and the mount's own breadth. The plan's targets stand where it put them.
    foreach ($x in @(@($free, 12.192, 10.5, 'without a suit'), @($beyond, 9.144, 10.5, 'in plate, beyond'), @($within, 9.144, 8.6, 'in plate, within'))) {
        if ([Math]::Abs([double]$x[0].range - $x[1]) -gt 0.002) { throw "The range $($x[3]) is $($x[0].range) m." }; if ([Math]::Abs([double]$x[0].circle - $x[1] - [double]$x[0].breadth) -gt 0.01 -or [double]$x[0].breadth -le 0) { throw "The circle $($x[3]) is $($x[0].circle) m." }
        if ($null -ne (Get-KmcPlanField $x[0] 'injectedLane') -or [Math]::Abs([double]$x[0].distance - $x[2]) -gt 0.15) { throw "The target $($x[3]) stands at $($x[0].distance) m." }
    }
    if ([string]$beyond.policy -cne 'The charge target is farther than the maximum charge distance of 9.14 m.') { throw "Beyond the range the charge was refused for: $($beyond.policy)" }
    if ($free.acted -ne $true -or [double]$free.distance -le [double]$beyond.range -or [double]$free.distance -gt [double]$free.range) { throw "The bare Horse charged over $($free.distance) of $($free.range) m." }
    if ($beyond.acted -eq $true -or [double]$beyond.distance -le [double]$beyond.range) { throw "Beyond $($beyond.range) m, over $($beyond.distance): $($beyond.policy)." }
    if ($within.acted -ne $true -or [double]$within.distance -gt [double]$within.range) { throw "Within $($within.range) m, over $($within.distance): $($within.policy)." }
    "    range $($free.range) and $($beyond.range) m; refused at $($beyond.distance) ($($beyond.policy)), done at $($within.distance)"
}
Case 'nothing is left behind' { Same (Numbers $bare) (Numbers (Bard 'end').after) 'the bare Horse'; Same 3 @((Bard 'end').after.suits).Count 'suits'; Same 0 @((Bard 'end').after.suits | Where-Object { $_.worn }).Count 'worn suits' }
