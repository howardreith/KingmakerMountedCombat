param($Run)
# The three named suits on a Horse, beside the ordinary suits of the same kind and enhancement (BardingSuits.cs): the gifts are enchantments of the game's own.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
# The animal's own name, as the question has it.
function Named-In($R) { if (($R.asked -join ' ') -cnotmatch ' on (.+?) instead of ') { throw "The question was $($R.asked -join ' / ')." }; return ($Matches[1] -replace '<[^>]*>', '').Trim() }
function Gifts($Look) { return (@($Look.gifts) -join ',') }
$stealthy = 'Stealth 5'; $brave = 'KingsHeartFeature'; $warm = 'ColdResistance10Feature'
# Each suit: its step, its like, the gift, armor class, speed and check penalty over the bare Horse.
$suits = @(@('stag', 'studded', $stealthy, 4, 0, 0), @('cart', 'breast', $brave, 7, -15, -3), @('outrider', 'plate', $warm, 12, -15, -5))
Unbroken $Run @{ 'rider-beside-stag' = 'rider' }
# At every look the Horse has the gift of the suit it wears and no other, and that suit has the game's own magic: the enhancement of its number, and its gift.
$gift = @{ '9f02805c56462ebf2ee3a783439e6c66' = @($stealthy, 'd64d7aa52626bc24da3906dce17dbc7d'); '9b5900e0cc020332de6430ac46ee0509' = @($brave, '35c2191e8fb0e1749b79fdb5a4b5e5ed'); 'df4f8d2cd280e075d5b3c6e307d66731' = @($warm, 'c872314ecfab32949ad2e0eebd834919') }
function At-Every-Look {
    foreach ($row in @($Run.steps | Where-Object { $_.do -ceq 'barding' -and $_.id -cne 'rider-beside-stag' })) {
        foreach ($look in $row.result.before, $row.result.after) {
            $on = Suit-Of $look; $has = $(if ($on) { $gift[$on] }); Same $(if ($has) { $has[0] } else { '' }) (Gifts $look) "$($row.id), the gift at every look"
            if ($on) { Same (@($KmcMagic[$KmcSuits[$on][3]], $(if ($has) { $has[1] }) | Where-Object { $_ } | Sort-Object) -join '+') (Magic $look.worn) "$($row.id), the magic of the worn suit" }
        }
    }
}
Case 'each named suit has the numbers of its like, its own picture and price, and one gift more' {
    $bare = (Bard 'bare').after; Same '' (Gifts $bare) 'the gifts of the bare Horse'
    foreach ($s in $suits) {
        foreach ($n in $s[0], $s[1]) {
            $guid = Declared $Run "wear-$n" 'item'; $suit = $KmcSuits[$guid]; Traded (Bard "buy-$n") $suit[1] $true; $r = Bard "wear-$n"; $a = $r.after; Offered $r $suit[0] $suit[0]; if ($r.done -ne $true) { throw "$($suit[0]) did not go on." }
            # The question of the exchange names what is lost with the old suit as well.
            $was = Suit-Of $r.before; if ($was) { Question $r $KmcSuits[$was][0] $suit[0] (Named-In $r) }
            $more = $(if ($n -ceq 'stag') { 5 } else { 0 }); Same $(if ($n -ceq $s[0]) { $s[2] } else { '' }) (Gifts $a) "$($suit[0]), its gift"
            Same ([int]$bare.ac + $s[3]) $a.ac "$($suit[0]), armor class"; Same $bare.touch $a.touch "$($suit[0]), touch"; Same ([int]$bare.speed + $s[4]) $a.speed "$($suit[0]), speed"; Same (Attacks $bare) (Attacks $a) "$($suit[0]), attacks"
            foreach ($k in 'mobility','athletics') { Same ([int]$bare.$k + $s[5]) $a.$k "$($suit[0]), $k" }; Same ([int]$bare.stealth + $s[5] + $more) $a.stealth "$($suit[0]), stealth"
            Same $(if ($n -ceq $s[0]) { 2 } else { 1 }) @($a.worn.marks).Count "$($suit[0]), its magic"
        }
    }
}
Case 'a hidden Horse in Stagrunner is harder to notice by five' {
    # The game asks an enemy whether it notices: its die and Perception against the Horse's own die and Stealth, and one more for every ten feet.
    foreach ($n in 'stag','studded') {
        $h = (Bard "hide-$n").hidden; $rows = @((Bard "show-$n").watched | Where-Object { $_.by -ceq (Get-KmcPlanRow $Run "spawn-look-$n").result.target.id }); if ($rows.Count -lt 1) { throw "Nobody looked for the Horse in $n." }
        Same (Bard "wear-$n").after.stealth $h.stealth "$n, the stealth it hides with"
        foreach ($q in $rows) {
            Same $h.roll $q.roll "$n, the die it hid with"; Same $h.stealth $q.stealth "$n, its stealth when it was looked for"; $far = [int][Math]::Round([double]$q.metres / [double]$q.increment)
            Same ([int]$q.roll + [int]$q.stealth + $far - [int]$q.penalty) $q.dc "$n, how hard it is to notice"; Same ([int]$q.d20 + [int]$q.perception -ge [int]$q.dc) $q.passed "$n, whether it was noticed"
        }
        "    in ${n}: $($rows[0].dc) (die $($rows[0].roll), stealth $($rows[0].stealth), $([Math]::Round([double]$rows[0].metres, 1)) m); the enemy had $([int]$rows[0].d20 + [int]$rows[0].perception)"
    }
    Same ([int](Bard 'hide-studded').hidden.stealth + 5) (Bard 'hide-stag').hidden.stealth 'the difference'
}
# The one save of a step: of whom, of which kind, and the morale bonus in it.
function Saved([string]$Id, [string]$Unit, [string]$Type, [string]$Source) {
    $all = @(Get-KmcPlanEvents $Run $Id 'save' @{ by = $Unit }); if ($all.Count -ne 1 -or $all[0].type -cne $Type -or [string]$all[0].source -cnotlike "$Source*") { throw "$Id is not one $Type save of $Unit against $Source." }
    if (@($all[0].modifiers | Where-Object { [string]$_.s -clike 'Shaken*' -or [string]$_.s -clike 'Frightened*' }).Count) { throw "$Unit was still frightened in $Id." }; return $all[0]
}
function Morale($Save) { return (@($Save.modifiers | Where-Object { $_.d -ceq 'Morale' } | ForEach-Object { "$(([string]$_.s -split ':')[0]) $($_.v)" }) -join ',') }
Case 'a Horse in Cartguard saves better against fear and against nothing else' {
    $with = Saved 'fright-cart' 'riderMount' 'Will' 'CauseFear'; $without = Saved 'fright-breast' 'riderMount' 'Will' 'CauseFear'
    Same "$brave 4" (Morale $with) 'the bonus against fear'; Same '' (Morale $without) 'the bonus of a plain suit'; Same ([int]$without.stat + 4) $with.stat 'the save against fear'
    $flare = Saved 'flare-cart' 'riderMount' 'Fortitude' 'Flare'; Same '' (Morale $flare) 'the bonus against a flare'; Same (Saved 'flare-breast' 'riderMount' 'Fortitude' 'Flare').stat $flare.stat 'the save against a flare'
    "    against fear $($with.stat) and $($without.stat), against a flare $($flare.stat)"
}
# The one hit of a cast: what kind of damage, how much of it, and what was kept off. It lands with what flies, before or after the caster is done, and names the cast's own attack roll.
function Struck([string]$Id, [string]$Unit, [string]$Type) {
    $roll = @(Get-KmcPlanEvents $Run $Id 'roll' @{ to = $Unit }); if ($roll.Count -ne 1 -or $roll[0].hit -ne $true) { throw "$Id is not one hit on $Unit." }
    $deal = @($Run.events | Where-Object { $_.k -ceq 'deal' -and $_.roll -eq $roll[0].id }); if ($deal.Count -ne 1 -or $deal[0].step -cnotin $Id, "land-$Id") { throw "$Id did not land once, before the next step." }
    $all = @($Run.events | Where-Object { $_.k -ceq 'calc' -and $_.deal -eq $deal[0].id -and $_.to -ceq $Unit }); if ($all.Count -ne 1 -or @($all[0].chunks).Count -ne 1) { throw "$Id is not one hit on $Unit." }
    $c = @($all[0].chunks)[0]; Same $Type $c.type "$Id, the damage"; if ([int]$c.before -lt 1) { throw "$Id did no damage." }; return $c
}
function Kept-Off([string]$Id, [string]$Unit, [string]$Type, [int]$Less, [int]$Beside = 0) {
    # The game keeps off no more than there is: only a hit of more than both resistances together tells one from their sum.
    $c = Struck $Id $Unit $Type; if ($Less -and [int]$c.before -le [Math]::Max(10, $Less + $Beside)) { throw "$Id did $($c.before) damage: too little to tell the resistance by." }
    Same ([Math]::Min($Less, [int]$c.before)) $c.reduction "$Id, what is kept off"; Same ([Math]::Max(0, [int]$c.before - $Less)) $c.after "$Id, what goes through"; return "    ${Id}: $($c.before) $Type, $($c.after) through" }
Case 'a Horse in The Last Outrider takes ten less from cold and no less from acid' {
    Kept-Off 'snow-outrider' 'riderMount' 'Cold' 10; Kept-Off 'snow-plate' 'riderMount' 'Cold' 0; Kept-Off 'acid-outrider' 'riderMount' 'Acid' 0
}
Case 'a stronger resistance counts alone' { Kept-Off 'snow-warmer' 'riderMount' 'Cold' 15 10 }
Case 'the gift is the wearer''s and not its rider''s' {
    foreach ($look in 'before','after') { Same '' (Gifts (Bard 'rider-beside-stag').$look) 'the gifts of the rider' }; Same '' (Morale (Saved 'fright-rider' 'rider' 'Will' 'CauseFear')) 'the rider against fear'; Kept-Off 'snow-rider' 'rider' 'Cold' 0
}
Case 'riding changes nothing about it' {
    # From the second time it went on: the gift again, with the numbers of the first time, and the suit before it left nothing.
    $r = Bard 'stag-again'; Offered $r 'Stagrunner' 'Stagrunner again'; if ($r.done -ne $true) { throw 'Stagrunner did not go on again.' }; Question $r $KmcSuits[(Suit-Of $r.before)][0] 'Stagrunner' (Named-In $r)
    $on = (Bard 'stag-again').after; Same $stealthy (Gifts $on) 'on again, the gift'; Same (Numbers (Bard 'wear-stag').after) (Numbers $on) 'on again, the numbers'; foreach ($id in 'ridden','on-foot') { Same (Gifts $on) (Gifts (Bard $id).after) "$id, the gift"; Same $on.stealth (Bard $id).after.stealth "$id, stealth"; Same $on.ac (Bard $id).after.ac "$id, armor class" }
    Same $true (Bard 'ridden').after.mounted 'riding'
}
Case 'nothing is left behind' { At-Every-Look; Moved (Bard 'off') 'taking the last one off' '' ([string](Bard 'off').before.worn.id) ''; $end = (Bard 'off').after; Same (Numbers (Bard 'bare').after) (Numbers $end) 'the bare Horse'; Same '' (Gifts $end) 'the gifts of the bare Horse'; Same 6 @($end.suits).Count 'suits'; Same 0 @($end.suits | Where-Object { $_.worn }).Count 'worn suits'; Accounted $Run }
