param($Run)
# One suit's life with a player, up to the save (docs/missions/barding/SPRINT-06-PLAYABLE.md); what comes after the load is judged by Assert-KmcBardingCold.
. (Join-Path $PSScriptRoot '../Assert-BarebackSave.ps1') $Run 'Bear' 'a207eff7953731b44acf1a3fa4354c2d' 'medium-humanoid-bear-v1'
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$studded = '1a933910cf6030989a79e3e27a467754'; $on = (Bard 'wear-studded').after
Case 'two suits are bought of Oleg at their price' {
    Shelf (Bard 'shelf') @{ $KmcLeatherSuit = 2; $studded = 2 } 'the shelf'; Traded (Bard 'buy-leather') 40 $true; Traded (Bard 'buy-studded') 100 $true
    Same ([long](Bard 'purse').after.money - 140) (Bard 'bear-at-save').after.money 'the gold at the save'; Unbroken $Run @{ 'horse-at-save' = 'ownerMount' }
}
Case 'the comparison foretells both changes, and the better suit goes on after the question' {
    $a = Bard 'wear-leather'; $b = Bard 'wear-studded'; Offered $a 'Leather Barding' 'the leather'; Offered $b 'Studded Leather Barding' 'the studded leather'; Moved $a 'the leather' ([string]$a.thing) '' '2'; Moved $b 'the studded leather' ([string]$b.thing) ([string]$a.thing) '3'
    Asked $b 'Leather Barding' 'Studded Leather Barding' ([string]$b.animal); Pictures $a 2; Pictures $b 3; $bare = (Bard 'bare').after
    foreach ($row in @(@($a, 2, 0), @($b, 3, -1))) { Same ([int]$bare.ac + $row[1]) $row[0].after.ac 'armor class'; Same $bare.touch $row[0].after.touch 'touch'; Same $bare.speed $row[0].after.speed 'speed'; foreach ($n in 'mobility','athletics','stealth') { Same ([int]$bare.$n + $row[2]) $row[0].after.$n $n } }
}
Case 'the Bear is ridden into a fight, and a real blow meets the suit' {
    if (@(Get-KmcPlanEvents $Run 'strike' 'attack' @{ by = 'rider'; to = 't-foe' }).Count -lt 1) { throw 'The rider struck nobody.' }
    $all = @(Get-KmcPlanEvents $Run 'struck' 'roll' @{ by = 't-foe'; to = 'riderMount' }); Same 1 $all.Count 'blows at the Bear'; $roll = $all[0]
    Same $on.$(if ($roll.flatFooted) { 'flatFooted' } else { 'ac' }) $roll.ac 'the armor class the blow met'; if ([bool]$roll.hit -ne (12 + [int]$roll.bonus -ge [int]$roll.ac)) { throw "12 and $($roll.bonus) against $($roll.ac) was $($roll.result)." }
    Same 1 @($roll.acModifiers | Where-Object { [string]$_.d -ceq 'Armor' }).Count 'armor in that armor class'; Same 3 @($roll.acModifiers | Where-Object { [string]$_.d -ceq 'Armor' })[0].v 'its bonus'; Same (Numbers $on) (Numbers (Bard 'fought').after) 'the Bear after the fight'
    "    12 and $($roll.bonus) against $($roll.ac): $($roll.result)"
}
Case 'the journey changes nothing' {
    foreach ($trip in @(@('village', '0eed7a8820af0c549a7eee0a6bd1feb9'), @('home', 'c49315fe499f0e5468af6f19242499a2'))) { $r = Bard $trip[0]; Same "$($trip[1])>$($trip[1])" "$($r.to)>$($r.area)" "$($trip[0]), the journey"; Same 'None/0' "$($r.autoSave)/$($r.writes)" "$($trip[0]), saves" }
    Same (Numbers $on) (Numbers (Bard 'travelled').after) 'the Bear at home again'; Same $on.unit (Bard 'travelled').after.unit 'the same Bear'
}
