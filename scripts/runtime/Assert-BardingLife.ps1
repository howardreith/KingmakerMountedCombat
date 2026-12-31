param($Run)
# Two suits bought of Oleg, compared and exchanged on the Bear: shared by barding-life and bearboar-bear-saveplay.
. (Join-Path $PSScriptRoot 'BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$studded = '1a933910cf6030989a79e3e27a467754'; $on = (Bard 'wear-studded').after
Case 'two suits are bought of Oleg at their price' {
    Shelf (Bard 'shelf') @{ $KmcLeatherSuit = 2; $studded = 2 } 'the shelf'; Traded (Bard 'buy-leather') 40 $true; Traded (Bard 'buy-studded') 100 $true
    Same ([long](Bard 'purse').after.money - 140) (Bard 'wear-studded').after.money 'the gold after both'
}
Case 'the comparison foretells both changes, and the better suit goes on after the question' {
    $a = Bard 'wear-leather'; $b = Bard 'wear-studded'; Offered $a 'Leather Barding' 'the leather'; Offered $b 'Studded Leather Barding' 'the studded leather'; Moved $a 'the leather' ([string]$a.thing) '' '2'; Moved $b 'the studded leather' ([string]$b.thing) ([string]$a.thing) '3'
    Asked $b 'Leather Barding' 'Studded Leather Barding' ([string]$b.animal); Pictures $a 2; Pictures $b 3; $bare = (Bard 'bare').after
    foreach ($row in @(@($a, 2, 0), @($b, 3, -1))) { Same ([int]$bare.ac + $row[1]) $row[0].after.ac 'armor class'; Same $bare.touch $row[0].after.touch 'touch'; Same $bare.speed $row[0].after.speed 'speed'; foreach ($n in 'mobility','athletics','stealth') { Same ([int]$bare.$n + $row[2]) $row[0].after.$n $n } }
}
