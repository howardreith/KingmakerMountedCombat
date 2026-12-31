param($Run)
# One suit's life with a player (docs/missions/barding/SPRINT-06-PLAYABLE.md). The save and the load are in bearboar-bear-saveplay: no plan saves that fights or travels.
. (Join-Path $PSScriptRoot '../Assert-BardingLife.ps1') $Run
Case 'the Bear is ridden into a fight, and a real blow meets the suit' {
    if (@(Get-KmcPlanEvents $Run 'strike' 'attack' @{ by = 'rider'; to = 't-foe' }).Count -lt 1) { throw 'The rider struck nobody.' }
    $all = @(Get-KmcPlanEvents $Run 'struck' 'roll' @{ by = 't-foe'; to = 'riderMount' }); Same 1 $all.Count 'blows at the Bear'; $roll = $all[0]
    Same $on.$(if ($roll.flatFooted) { 'flatFooted' } else { 'ac' }) $roll.ac 'the armor class the blow met'; if ([bool]$roll.hit -ne (12 + [int]$roll.bonus -ge [int]$roll.ac)) { throw "12 and $($roll.bonus) against $($roll.ac) was $($roll.result)." }
    Same 1 @($roll.acModifiers | Where-Object { [string]$_.d -ceq 'Armor' }).Count 'armor in that armor class'; Same 3 @($roll.acModifiers | Where-Object { [string]$_.d -ceq 'Armor' })[0].v 'its bonus'; Same (Numbers $on) (Numbers (Bard 'fought').after) 'the Bear after the fight'
    "    12 and $($roll.bonus) against $($roll.ac): $($roll.result)"
}
Case 'the journey changes nothing' {
    foreach ($trip in @(@('village', '0eed7a8820af0c549a7eee0a6bd1feb9'), @('home', 'c49315fe499f0e5468af6f19242499a2'))) { $r = Bard $trip[0]; Same "$($trip[1])>$($trip[1])" "$($r.to)>$($r.area)" "$($trip[0]), the journey"; Same 'None/0' "$($r.autoSave)/$($r.writes)" "$($trip[0]), saves" }
    $l = (Bard 'travelled').after; Same (Numbers $on) (Numbers $l) 'the Bear at home again'; Same $on.unit $l.unit 'the same Bear'; Same $on.worn.id $l.worn.id 'the same suit'
}
Case 'another animal wears the same suit, and it is sold and bought back' {
    $id = [string]$on.worn.id; $o = Bard 'off-bear'; Moved $o 'off the Bear' '' $id ''; Same (Numbers (Bard 'bare').after) (Numbers $o.after) 'the Bear without the suit'
    $w = Bard 'wear-horse'; Offered $w 'Studded Leather Barding' 'on the Horse'; Moved $w 'on the Horse' $id '' '3'; Same ([int]$w.before.ac + 3) $w.after.ac 'the Horse, armor class'; Same (Attacks $w.before) (Attacks $w.after) 'the Horse, attacks'; if ($w.after.unit -ceq $on.unit) { throw 'The Horse is the Bear.' }
    $h = Bard 'off-horse'; Moved $h 'off the Horse' '' $id ''; Same (Numbers $w.before) (Numbers $h.after) 'the Horse without the suit'
    $s = Bard 'sell'; Traded $s 25 $false; Same $id $s.thing 'the suit that is sold'; Traded (Bard 'rebuy') 100 $true; Shelf (Bard 'shelf-end') @{ $KmcLeatherSuit = 1; $studded = 1 } 'the shelf at the end'
    $e = (Bard 'shelf-end').after; Stand $e.suits "${KmcLeatherSuit}x1,${studded}x1" 'the bags at the end'; Same ([long]$on.money + 25 - 100) $e.money 'the gold at the end'; Whole $Run; Steady $Run
}
