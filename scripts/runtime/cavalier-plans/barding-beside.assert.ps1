param($Run)
# The list of suits where another mod uncovers the game's own equipment page (RuntimeAutomationHost.BardingPlan.cs). What a player sees is judged by eye from the pictures.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
$ordinary = '9f76e9a3353e914479c5ddb4b4a82fb4'
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
# By the game's own slot, or through the list laid over that page and away again; afterwards the slot shows what is worn.
function Way([string]$Id, [string]$By, [int]$Count) {
    $r = Bard $Id; Pictures $r $Count; Written $r $Id
    if ($r.place.reached -ne $true -or $r.ownPlace -ne $true -or $r.click.reached -ne $true -or $r.slotReached -ne $true) { throw "$Id`: the game's own slot, or the click, could not be reached." }
    if ($r.route -cne $(if ($By -ceq 'list') { 'panel' } else { 'native' })) { throw "$Id went by the $($r.route)." }
    if ($By -ceq 'list' -and ($r.open.reached -ne $true -or $r.back.reached -ne $true -or $r.closed -ne $true)) { throw "$Id`: the list did not open and close by its buttons." }
    Same (Worn $r.after 'id') $r.slotShows "$Id, the game's own slot"; Same 1 @($r.after.suits).Count "$Id, suits"
    if ($null -ne $r.after.worn -and ($r.after.worn.wielder -ne $true -or $r.after.worn.listed -ne $true)) { throw "$Id`: the armor is not worn out of the party inventory." }
    return $r
}
Case "ordinary armor goes on in the game's own slot" {
    Traded (Bard 'buy') 40 $true; $r = Way 'wear-ordinary' 'slot' 2; Same 1 $r.after.pieces 'ordinary armor'; if ($r.done -ne $true -or [string]$r.after.worn.item -cnotlike "*:$ordinary") { throw 'The ordinary armor is not worn.' }
    Same ([int]$r.before.ac + 2) $r.after.ac 'armor class'; Same (Numbers (Bard 'bare').after) (Numbers $r.before) 'the Horse before'
}
Case 'the list on the same page names it, and a cancelled exchange leaves it on' {
    $r = Way 'keep' 'list' 4; Question $r 'Leather Armor' 'Leather Barding'; Unmoved $r 'the cancelled exchange'
    if ($r.done -ne $false -or [string]$r.after.worn.item -cnotlike "*:$ordinary") { throw 'The ordinary armor did not stay on.' }
    foreach ($text in 'Leather Armor: worn; not barding','Leather Barding: put on: no change') { if (@($r.rows) -cnotcontains $text) { throw "The list says $($r.rows -join ' / ')." } }
}
Case 'the confirmed exchange gives the ordinary armor back, and both views agree' {
    $r = Way 'swap' 'list' 4; Question $r 'Leather Armor' 'Leather Barding'; Same (Bard 'buy').after.suits[0].id (Worn $r.after 'id') 'the bought suit'; if ($r.done -ne $true) { throw 'The suit did not go on.' }
    Same (Numbers $r.before) (Numbers $r.after) 'one +2 for the other'; Same '2' (@($r.after.armor) -join ',') 'the armor bonus'
}
Case "the ordinary armor goes on again in the game's own slot, and the list will not take it off" {
    $r = Way 'return' 'slot' 2; Same 1 $r.before.pieces 'ordinary armor kept'; Same 1 $r.after.pieces 'ordinary armor'; if ($r.done -ne $true -or [string]$r.after.worn.item -cnotlike "*:$ordinary") { throw 'The ordinary armor is not worn again.' }
    Same (Worn (Bard 'wear-ordinary').after 'id') (Worn $r.after 'id') 'the same armor'; Same $false $r.after.suits[0].worn 'the suit in the bags'
    $n = Way 'not-ours' 'list' 3; Unmoved $n 'the refusal'; if ($n.done -ne $false -or @($n.rows) -cnotcontains 'Leather Armor: worn; not barding') { throw "The list says $($n.rows -join ' / ')." }
}
Case 'a suit drawn onto the slot goes on, and a double click takes it off' {
    $o = Way 'ordinary-off' 'slot' 2; Same (Numbers (Bard 'bare').after) (Numbers $o.after) 'the Horse without the ordinary armor'; Same $true $o.returned 'the ordinary armor returned'
    $r = Way 'drag' 'drag' 2; if ($r.done -ne $true) { throw 'The suit did not go on.' }; Same (Bard 'buy').after.suits[0].id (Worn $r.after 'id') 'the bought suit'; Same ([int]$r.before.ac + 2) $r.after.ac 'armor class'
    $f = Way 'off' 'slot' 2; Same $true $f.returned 'the suit returned'; Same (Numbers (Bard 'bare').after) (Numbers $f.after) 'the bare Horse'; Same $false $f.after.suits[0].worn 'the suit in the bags'
}
