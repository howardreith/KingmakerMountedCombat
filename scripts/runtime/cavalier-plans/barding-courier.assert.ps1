param($Run)
# The fourth named suit on a Horse, beside the ordinary chain shirt of its enhancement (BardingSuits.cs): the game's own lasting freedom of movement, as long as it is worn. The same spell, the same failed
# save, in both suits; and the one for people on the rider, who has no part in it.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Named-In($R) { if (($R.asked -join ' ') -cnotmatch ' on (.+?) instead of ') { throw "The question was $($R.asked -join ' / ')." }; return ($Matches[1] -replace '<[^>]*>', '').Trim() }
# The moment after the spell, in the middle of the fight: the unit's own state, and the hostile caster still there.
function Mid([string]$Id) { $row = Get-KmcPlanRow $Run $Id; if ($row.do -cne 'condition') { throw "$Id is no look at a unit in a fight." }; Same $Run.units.((Declared $Run $Id 'unit')).id $row.result.unit "$Id, the unit"; Same $true $row.result.fighting "$Id, in the fight"; return $row.result }
function Gifts($Look) { return (@($Look.gifts) -join ',') }
function Held($Look) { if ($null -eq $Look.PSObject.Properties['hindered']) { throw 'Nobody looked whether it can move.' }; if ($Look.hindered -isnot [array] -or @($Look.hindered | Where-Object { $_ -isnot [string] -or -not $_ }).Count) { throw 'Whether it can move was not told.' }; return (@($Look.hindered | Where-Object { $_ } | Sort-Object) -join ',') }
$courier = 'a8655d77220e123dfc042b590a242ac2'; $like = 'c262ab8edbd96f6839b62e477abbc3bd'; $free = $KmcGiftFacts[$courier]; $rider = @('rider-beside-courier'); $bare = (Bard 'bare').after
Unbroken $Run @{ 'rider-beside-courier' = 'rider' }
# In the fight it wears the very piece it put on, with that suit's gift once or with none.
function Worn-Mid([string]$Id, [string]$Put, [string]$Suit, [string]$Gift) { $look = Mid $Id; $piece = (Bard $Put).after.worn.id; if (-not $piece) { throw "$Put does not say which piece was put on." }; Same $Suit (Suit-Of $look) "$Id, the suit"; Same (@((Bard $Put).after.worn.marks) -join ',') (@($look.worn.marks) -join ',') "$Id, its magic"; Same $piece $look.worn.id "$Id, the piece"; Same $Gift (Gifts $look) "$Id, the gift in the fight" }
# One cast of this spell by that caster at one target, with one save that fails on a one.
function Failed([string]$Id, [string]$Unit, [string]$Spell, [string]$Caster) {
    $all = @(Get-KmcPlanEvents $Run $Id 'save' @{ by = $Unit }); if ($all.Count -ne 1 -or $all[0].type -cne 'Will' -or [string]$all[0].source -cne "${Spell}:$(Declared $Run $Id 'ability')" -or [string]$all[0].caster -cne $Caster -or $all[0].auto -or [int]$all[0].total - [int]$all[0].stat -ne 1 -or $all[0].passed -ne $false) { throw "$Id is not one failed Will save of $Unit against $Spell of $Caster`: $(ConvertTo-Json @($all) -Compress -Depth 4)" }; return $all[0]
}
Case "The King's Courier has the numbers of its like, its own picture and price, and one gift more" {
    Same '' (Gifts $bare) 'the gifts of the bare Horse'; Same '' (Held $bare) 'the bare Horse'
    foreach ($n in 'courier','chain') {
        $guid = Declared $Run "wear-$n" 'item'; Same $(if ($n -ceq 'courier') { $courier } else { $like }) $guid "$n, which suit"; $suit = $KmcSuits[$guid]; Traded (Bard "buy-$n") $suit[1] $true; $r = Bard "wear-$n"; $a = $r.after; Offered $r $suit[0] $suit[0]; if ($r.done -ne $true) { throw "$($suit[0]) did not go on." }
        $was = Suit-Of $r.before; if ($was) { Question $r $KmcSuits[$was][0] $suit[0] (Named-In $r) }
        Same $(if ($n -ceq 'courier') { $free } else { '' }) (Gifts $a) "$($suit[0]), its gift"; Same $(if ($n -ceq 'courier') { 2 } else { 1 }) @($a.worn.marks).Count "$($suit[0]), its magic"
        foreach ($p in @('ac', 9), @('flatFooted', 9), @('touch', 0), @('speed', 0), @('mobility', -1), @('athletics', -1), @('stealth', -1)) { Same ([int]$bare.($p[0]) + $p[1]) $a.($p[0]) "$($suit[0]), $($p[0])" }; Same (Attacks $bare) (Attacks $a) "$($suit[0]), attacks"
    }
}
Case 'a spell that holds animals does not hold the Horse in it and holds it in the ordinary suit' {
    $one = Failed 'hold-courier' 'riderMount' 'HoldAnimal' 't-courier'; $two = Failed 'hold-chain' 'riderMount' 'HoldAnimal' 't-chain'; Same $one.dc $two.dc 'the same spell'; Same $one.stat $two.stat 'the same will'
    Worn-Mid 'held-courier' 'wear-courier' $courier $free; Worn-Mid 'held-chain' 'wear-chain' $like ''
    Same '' (Held (Mid 'held-courier')) "the Horse in The King's Courier"; Same 'HoldAnimalBuff,Paralyzed' (Held (Mid 'held-chain')) 'the Horse in the ordinary suit'; "    save 1 + $($one.stat) against $($one.dc), both times"
}
Case 'its rider can be held all the same' { $null = Failed 'hold-rider' 'rider' 'HoldPerson' 't-courier'; Same '' (Gifts (Mid 'held-rider')) 'the gifts of the rider'; Same 'HoldPersonBuff,Paralyzed' (Held (Mid 'held-rider')) 'the rider' }
Case 'the gift goes and comes with the suit, in the saddle too' {
    $r = Bard 'courier-again'; Offered $r "The King's Courier" 'on again'; if ($r.done -ne $true) { throw 'It did not go on again.' }; Question $r $KmcSuits[$like][0] "The King's Courier" (Named-In $r); $on = $r.after; Same (Numbers (Bard 'wear-courier').after) (Numbers $on) 'on again, the numbers'
    Same $true (Bard 'ridden').after.mounted 'riding'; Same $on.speed (Bard 'ridden').after.speed 'the speed in the saddle'; Same '' (Gifts (Bard 'rider-beside-courier').after) 'the gifts of the rider in the saddle'
    # At every look the Horse has the gift once in this suit and not at all without it.
    foreach ($row in @($Run.steps | Where-Object { $_.do -ceq 'barding' -and $rider -cnotcontains $_.id })) { foreach ($look in $row.result.before, $row.result.after) { Gifted $look $row.id } }
}
Case 'nothing is left behind' { Moved (Bard 'off') 'taking it off' '' ([string](Bard 'off').before.worn.id) ''; $end = (Bard 'off').after; Same (Numbers $bare) (Numbers $end) 'the bare Horse'; Same '' (Gifts $end) 'the gifts of the bare Horse'; Same '' (Held $end) 'what holds the bare Horse'; Same 2 @($end.suits).Count 'suits'; Accounted $Run }
