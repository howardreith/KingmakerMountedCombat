param($Run)
# The list of suits where another mod uncovers the game's own equipment page (RuntimeAutomationHost.BardingPlan.cs). What a player sees is judged by eye from the pictures.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
$ordinary = '9f76e9a3353e914479c5ddb4b4a82fb4'; $suit = [string]((Get-KmcPlanRow $Run 'buy').result).thing; $plain = [string](Worn ((Get-KmcPlanRow $Run 'wear-ordinary').result).after 'id')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
# By the game's own slot, or through the list laid over that page and away again; afterwards the slot shows what is worn.
# The Horse's own weapons: one bite and two hooves, each named.
$bite = '35dfad6517f401145af54111be04d6cf'; $hoof = 'b0e472a49ff2a294f93faa3ab757a4a5'
function Weapons($Look, [string]$What) { Same "$bite,$hoof,$hoof" (@($Look.attacks | ForEach-Object { ([string]$_.weapon -split ':')[-1] } | Sort-Object) -join ',') "$What, the Horse's weapons" }
function Swung([string]$Step, $Look, [int]$Penalties) {
    $first = @(Get-KmcPlanEvents $Run $Step 'attack' @{ by = 'riderMount' } | Where-Object { $_.full -eq $true }); $whole = @($first | Where-Object { $_.order -eq $first[0].order }); if ($whole.Count -lt 3) { throw "${Step}: no full attack." }
    Same "$bite,$hoof,$hoof" (@($whole | ForEach-Object { ([string]$_.weapon -split ':')[-1] } | Sort-Object) -join ',') "$Step, the weapons of one full attack"
    $rolled = @(); foreach ($blow in $whole) {
        $roll = @(Get-KmcPlanEvents $Run $Step 'roll' @{ by = 'riderMount' } | Where-Object { $_.parent -eq $blow.id }); Same 1 $roll.Count "$Step, rolls of $($blow.weapon)"
        $rolled += @{ weapon = [string]$blow.weapon; bonus = [int]$roll[0].bonus }
        # The penalty is the breastplate's own: one entry of the armor before the lesson, and none of it afterwards.
        $own = @($roll[0].modifiers | Where-Object { [string]$_.s -clike '*:290dad4a3d51c1b1b7a1226f6fccf2ad' }); foreach ($entry in $own) { Same -4 $entry.v "$Step, what the breastplate does to the roll of $($blow.weapon)" }
        Same $Penalties $own.Count "$Step, penalties in the roll of $($blow.weapon)"
    }
    # Weapon by weapon, both hooves too: what is rolled is what the sheet says.
    foreach ($arm in @($whole | ForEach-Object { [string]$_.weapon } | Sort-Object -Unique)) { $says = @($Look.attacks | Where-Object { [string]$_.weapon -ceq $arm } | ForEach-Object { [int]$_.bonus } | Sort-Object) -join ','; Same $says (@($rolled | Where-Object { $_.weapon -ceq $arm } | ForEach-Object { $_.bonus } | Sort-Object) -join ',') "$Step, the roll of $arm" }
}
function Way([string]$Id, [string]$By, [int]$Count) {
    $r = Bard $Id; Pictures $r $Count; Written $r $Id
    if ($r.place.reached -ne $true -or $r.ownPlace -ne $true -or $r.click.reached -ne $true -or $r.slotReached -ne $true) { throw "$Id`: the game's own slot, or the click, could not be reached." }
    if ($r.route -cne $(if ($By -ceq 'list') { 'panel' } else { 'native' })) { throw "$Id went by the $($r.route)." }
    if ($By -ceq 'list' -and $Id -ceq 'late') {
        # The page was filled again for the other portrait and back: the list laid over it is gone and has no button to go back by.
        if ($r.open.reached -ne $true -or $r.closed -ne $true -or $null -ne $r.shownThen.list -or [string]$r.shownThen.wornRow -cne '0') { throw 'late: the list is still over the page.' }
    }
    elseif ($By -ceq 'list' -and ($r.open.reached -ne $true -or $r.back.reached -ne $true -or $r.closed -ne $true)) { throw "$Id`: the list did not open and close by its buttons." }
    Same $(if ($By -ceq 'list') { 'one click' } elseif ($By -ceq 'drag') { 'drag' } else { 'double click' }) $r.gesture "$Id, the gesture"
    if ($By -ceq 'drag' -and $r.drawn -ne $true) { throw "$Id`: the game held nothing at the pointer." }
    # Both views at once (a list that is not there has the worn row 0), and the slot again on the page the player goes back to.
    foreach ($seen in $r.shownThen.slot, $r.slotShows) { Same (Worn $r.after 'id') $seen "$Id, the game's own slot" }
    if ($By -ceq 'list' -and $Id -cne 'late') { Same (Worn $r.after 'id') $r.shownThen.wornRow "$Id, the list beside the slot"
        # Everything the list says once the answer is through: no order it would refuse.
        Settled $r $(if ((Worn $r.after 'item') -cnotlike "*:$ordinary") { 'Back to the equipment / Leather Barding: worn, take off' } else { "Back to the equipment / Leather Armor: worn; not barding / Leather Barding: $(if ($Id -ceq 'locked') { 'its armor cannot be changed now' } else { 'put on: no change' })" }) $Id }
    # The list leaves every lock as it was; the page itself, filled again for another portrait, is the game's and the other mod's affair.
    if ($By -ceq 'list' -and $Id -cne 'late') { Same (@($r.locks) -join ' ') (@($r.locksAfter) -join ' ') "$Id, the locks of the slots" }
    return $r
}
$horse = [string](Bard 'keep').animal
Case "ordinary armor goes on in the game's own slot" {
    Traded (Bard 'buy') 40 $true; $r = Way 'wear-ordinary' 'slot' 2; Moved $r 'the ordinary armor' $plain '' '2'; if ([string]$r.after.worn.item -cnotlike "*:$ordinary") { throw 'The ordinary armor is not worn.' }
    Same ([int]$r.before.ac + 2) $r.after.ac 'armor class'; Same (Numbers (Bard 'bare').after) (Numbers $r.before) 'the Horse before'
}
Case 'the list on the same page names it, and a cancelled exchange leaves it on' {
    $r = Way 'keep' 'list' 4; Question $r 'Leather Armor' 'Leather Barding' $horse; Unmoved $r 'the cancelled exchange'
    if ($r.done -ne $false -or [string]$r.after.worn.item -cnotlike "*:$ordinary") { throw 'The ordinary armor did not stay on.' }
    Same 'cancelled' $r.outcome 'the answer'
    foreach ($text in 'Leather Armor: worn; not barding','Leather Barding: put on: no change') { if (@($r.rows) -cnotcontains $text) { throw "The list says $($r.rows -join ' / ')." } }
}
Case 'a lock that came with the question holds, and one asked before another portrait was shown is void' {
    $r = Way 'locked' 'list' 4; Question $r 'Leather Armor' 'Leather Barding' $horse; Unmoved $r 'the locked slot'; Same 'its armor cannot be changed now' $r.outcome 'the answer'
    if ($r.done -ne $false -or @($r.locksAfter) -cnotcontains 'Armor=1') { throw "The slot's lock is gone: $(@($r.locksAfter) -join ' ')." }
    $r = Way 'late' 'list' 4; Question $r 'Leather Armor' 'Leather Barding' $horse; Unmoved $r 'the late answer'; Same 'the list has changed' $r.outcome 'the answer'; if ($r.done -ne $false) { throw 'A question of a list that is gone still counted.' }
}
Case 'the confirmed exchange gives the ordinary armor back, and both views agree' {
    $r = Way 'swap' 'list' 4; Question $r 'Leather Armor' 'Leather Barding' $horse; Moved $r 'the exchange' $suit $plain '2'
    Same (Numbers $r.before) (Numbers $r.after) 'one +2 for the other'; Same '2' (@($r.after.armor) -join ',') 'the armor bonus'
}
Case "the ordinary armor goes on again in the game's own slot, and the list will not take it off" {
    $r = Way 'return' 'slot' 2; Moved $r 'the way back' $plain $suit '2'; if ([string]$r.after.worn.item -cnotlike "*:$ordinary") { throw 'The ordinary armor is not worn again.' }
    $n = Way 'not-ours' 'list' 3; Unmoved $n 'the refusal'; if ($n.done -ne $false -or @($n.rows) -cnotcontains 'Leather Armor: worn; not barding') { throw "The list says $($n.rows -join ' / ')." }
}
Case 'a suit drawn onto the slot goes on, stays on under a rider, and a double click takes it off' {
    $o = Way 'ordinary-off' 'slot' 2; Same (Numbers (Bard 'bare').after) (Numbers $o.after) 'the Horse without the ordinary armor'; Moved $o 'taking the ordinary armor off' '' $plain ''
    $r = Way 'drag' 'drag' 2; Moved $r 'the drawn suit' $suit '' '2'; Same ([int]$r.before.ac + 2) $r.after.ac 'armor class'
    # Leather costs nothing: every weapon, the attack and the skills are those of the bare Horse.
    Weapons $r.after 'in leather'; Same (Attacks (Bard 'bare').after) (Attacks $r.after) 'in leather, the attacks'; foreach ($n in 'attack','mobility','athletics','stealth') { Same (Bard 'bare').after.$n $r.after.$n "in leather, $n" }
    $m = Bard 'ridden'; Same $true $m.after.mounted 'the ridden Horse'; Same (Numbers $r.after) (Numbers $m.after) 'the ridden Horse, numbers'; Same $false (Bard 'off').before.mounted 'the Horse after the ride'; Same (Numbers $r.after) (Numbers (Bard 'off').before) 'the Horse after the ride, numbers'
    $f = Way 'off' 'slot' 2; Moved $f 'taking the suit off' '' $suit ''; Same (Numbers (Bard 'bare').after) (Numbers $f.after) 'the bare Horse'
}
# Call of the Wild lets an untrained animal wear any suit and takes the check penalty from its attacks. The Horse learns while the suit is on.
Case 'a breastplate without the training costs the Horse its attacks, once, until its owner takes the feat' {
    Traded (Bard 'buy-plate') 800 $true; $plate = [string](Bard 'buy-plate').thing; $p = Way 'plate' 'slot' 2; Moved $p 'the untrained breastplate' $plate '' '6'; Trained $p.before 'Light' 0 'before'; Same ([int]$p.before.ac + 6) $p.after.ac 'armor class'
    foreach ($n in 'attack','mobility','athletics','stealth') { Same ([int]$p.before.$n - 4) $p.after.$n "untrained, $n" }; Same (@($p.before.attacks | ForEach-Object { "$($_.weapon)=$([int]$_.bonus - 4)" }) -join ',') (Attacks $p.after) 'untrained, the attacks'
    # A full attack of the bite and both hooves, before and after: every weapon rolls what the sheet says, and the penalty is one entry in the roll itself.
    foreach ($x in @(@('bare', (Bard 'bare').after), @('untrained', $p.after), @('trained', (Bard 'learned').after), @('without it', (Bard 'plate-off').after))) { Weapons $x[1] $x[0] }
    Swung 'hit-raw' $p.after 1; Swung 'hit-taught' (Bard 'learned').after 0
    $l = (Bard 'learned').after; $o = Way 'plate-off' 'slot' 2; Trained $l 'Light,Medium' 1 'with the feat'; Same $plate (Worn $l 'id') 'the suit that stayed on'; Moved $o 'taking the breastplate off' '' $plate ''
    Same (Attacks $o.after) (Attacks $l) 'trained, the attacks'; Same $o.after.attack $l.attack 'trained, attack'; Same ([int]$o.after.ac + 6) $l.ac 'trained, armor class'; foreach ($n in 'mobility','athletics','stealth') { Same ([int]$o.after.$n - 4) $l.$n "trained, $n" }
    Unbroken $Run @{}
}
