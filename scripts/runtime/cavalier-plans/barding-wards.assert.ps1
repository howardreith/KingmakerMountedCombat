param($Run)
# What else counts beside a suit (SPRINT-03-RULES.md, "Combat"): everything but the speed and the list's sums is the game's own work.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function On([string]$Id, [string]$Name, [int]$ArmorClass, [int]$Speed) {
    $r = Bard $Id; Offered $r $Name $Id; if ($r.done -ne $true) { throw "$Id did not go on." }
    Same ([int]$r.before.ac + $ArmorClass) $r.after.ac "$Id, armor class"; Same ([int]$r.before.speed + $Speed) $r.after.speed "$Id, speed"
}
$bare = (Bard 'bare').after; $worn = (Bard 'breast').after
Case 'a suit''s own magic and a spell on it count as they do for a person' {
    On 'breast' 'Breastplate Barding' 7 -15; $vested = (Bard 'vested').after
    # The suit gives +6 and its own +1 as one armor bonus. The game adds the spell's +5 beside it for everybody, though the rules would take the larger of the two.
    Same 20 (Bard 'vest').level 'the level the spell was cast at'; Same ([int]$worn.ac + 5) $vested.ac 'the spell of +5 on a suit of +1'; Same $worn.touch $vested.touch 'touch under the spell'; Same $bare.defense.brilliant $vested.defense.brilliant 'a brilliant weapon against both'
    Same (Numbers $worn) (Numbers (Bard 'unvested').after) 'the suit after the spell'
}
Case 'a suit goes with growth and with its end' {
    $big = (Bard 'big').after; $off = (Bard 'big-off').after; if ([string]$big.size -ceq [string]$worn.size) { throw "The Horse did not grow: $($big.size)." }; Same $big.size $off.size 'the size without the suit'
    # The game's +1 eases the breastplate's check penalty of 4 by one.
    Same $worn.worn.id $big.worn.id 'the suit through the growth'; Given $big 7 -15 -3 'the suit on the grown Horse'; Given $off 0 0 0 'the grown Horse without it'; Given (Bard 'small').after 7 -15 -3 'the suit after the growth'; Same $big.speed $worn.speed 'speed of the grown Horse in the suit'; Same $bare.speed $off.speed 'speed of the grown Horse without it'
    Same (Numbers $big) (Numbers (Bard 'big-on').after) 'the suit put on by the grown Horse'; Offered (Bard 'big-on') 'Breastplate Barding' 'big-on'
    Same (Numbers $worn) (Numbers (Bard 'small').after) 'the suit after the growth'; Same $worn.size (Bard 'small').after.size 'the size after it'; Same (Numbers $bare) (Numbers (Bard 'small-off').after) 'the bare Horse after it'
}
Case 'a suit too heavy for its wearer slows it, and the list says so' {
    Same 'Light' (Bard 'weak').after.load 'the bare weak Horse'; Same $bare.speed (Bard 'weak').after.speed 'its speed'
    On 'weak-leather' 'Leather Barding' 2 -10; Same 'Medium' (Bard 'weak-leather').after.load 'the weak Horse in leather'; foreach ($n in 'mobility','stealth') { Same ([int](Bard 'weak').after.$n - 3) (Bard 'weak-leather').after.$n "leather as a burden, $n" }
    # The load is counted a moment after the suit is on; the open list follows it, and says at once what the next look says.
    Same (@((Bard 'weak-breast').rows) -join ' / ') (@((Bard 'weak-leather').shownThen.list) -join ' / ') 'the list after the load has come'
    # A burden and the armor's own penalty never add up: the larger one counts.
    On 'weak-breast' 'Breastplate Barding' 5 -5; Same 'Heavy' (Bard 'weak-breast').after.load 'the weak Horse in a breastplate'
    foreach ($n in 'mobility','stealth') { Same ([int](Bard 'weak').after.$n - 6) (Bard 'weak-breast').after.$n "the breastplate as a burden, $n" }
    Same 'Light' (Bard 'strong').after.load 'the bare Horse'; Same (Numbers $bare) (Numbers (Bard 'strong').after) 'the Horse with its strength back'
}
Case 'the rider''s shield protects the mount as much with a suit as without' {
    $gain = [int](Bard 'guard-bare').after.ac - [int]$bare.ac; if ($gain -lt 1) { throw "The shield gives $gain." }
    Same ([int]$worn.ac + $gain) (Bard 'guarded').after.ac 'suit and shield'; Same $worn.ac (Bard 'alone').after.ac 'the suit without the rider'; "    shield $gain"
}
Case 'the five-foot step is as long as ever in a suit' {
    $r = Bard 'step'; Same $true $r.stepping 'the step mode'; Same 1 $r.orders 'orders of the step'; $m = [double]$r.stepped[0]; if ($m -lt 0.9 -or $m -gt 1.75) { throw "The step covered $m m." }
    if ([Math]::Abs([double]$r.stepped[1] - [double]$r.stepped[2]) -gt 0.001 -or [double]$r.stepped[1] -le 0) { throw 'The pair also moved otherwise than by its step.' }
    $now = Get-KmcPlanState $Run 'turn-step' 'riderMount'; $next = Get-KmcPlanState $Run 'turn-near' 'riderMount'; Same ($now.actions -join '/') ($next.actions -join '/') 'the turn after the step'; "    $([Math]::Round($m, 2)) m"
}
Case 'the way to an attack costs what the slower pace costs' {
    $r = Bard 'approach'; $a = Get-KmcPlanState $Run 'approach' 'riderMount' -Before; $z = Get-KmcPlanState $Run 'approach' 'riderMount'
    if (@(Get-KmcPlanEvents $Run 'approach' 'roll' @{ by = 'rider'; to = 't-foe' }).Count -lt 1) { throw 'The rider made no attack.' }
    $m = [Math]::Sqrt([Math]::Pow([double]$z.at[0] - [double]$a.at[0], 2) + [Math]::Pow([double]$z.at[2] - [double]$a.at[2], 2)); $cost = [double]$z.actions[1] - [double]$a.actions[1]
    if ($m -lt 1 -or $cost -le 0) { throw "The way of $m m cost $cost." }
    # A move action of three seconds carries the mount as far as its sheet says: 35 feet in the breastplate.
    $feet = $m / $cost * 3 / 0.3048; if ([Math]::Abs($feet / [int]$worn.speed - 1) -gt 0.12) { throw "The way went at $feet feet, the sheet says $($worn.speed)." }; "    $([Math]::Round($m, 2)) m at $([Math]::Round($feet, 1)) feet"
}
Case 'nothing is left behind' { Same (Numbers $worn) (Numbers (Bard 'alone').after) 'the suit at the end'; Same (Numbers $bare) (Numbers (Bard 'off').after) 'the bare Horse at the end'; Unbroken $Run @{} }
