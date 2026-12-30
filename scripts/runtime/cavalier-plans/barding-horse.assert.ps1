param($Run)
# One suit from Oleg's table to the Horse and back (RuntimeAutomationHost.BardingPlan.cs). What a player sees is judged by eye from the pictures.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
Case 'a bare Horse has an open armor slot and no training' {
    $b = (Bard 'bare').after
    if ($b.pet -ne $true -or $null -ne $b.worn -or $b.slot.locked -ne $false -or $b.slot.active -ne $true -or $null -ne $b.wearer) { throw 'The slot is not open and empty, or the Horse may not wear a suit.' }
    if (@($b.training | Where-Object { $_ -cin @('Light','Medium','Heavy') }).Count -or @($b.suits).Count -or @($b.stocked).Count -or @($b.guarded).Count) { throw 'The Horse is trained already, or a suit is there already.' }
    # Its bite and two hooves.
    Same 3 @($b.attacks).Count 'natural attacks'
    "    $(Numbers $b)"
}
Case "one leather suit is bought from Oleg's table for the price shown" {
    $r = Bard 'buy-leather'; Traded $r 40 $true
    if (@($r.after.guarded).Count -ne 1) { throw 'The removal check does not name the carried suit.' }
    "    $($r.trader.name): $($r.name) for $($r.price); gold $($r.before.money) to $($r.after.money)"
}
Case 'an untrained Horse is refused and nothing moves' {
    $r = Bard 'untrained'; $a = $r.before.asks; Unmoved $r 'the refusal'; Pictures $r 2; Listed $r 'Leather Barding: not trained for light armor' 'the refusal'
    if ($r.done -ne $false -or $a.slotOpen -ne $true -or $a.slotTakesKind -ne $true -or $a.wearerRule -ne $true -or $a.trained -ne $false -or $a.all -ne $false) { throw "The refusal has another reason: $(ConvertTo-Json $a -Compress)." }
}
Case 'the trained Horse puts the bought suit on in the inventory window' {
    $r = Bard 'wear'; Pictures $r 2
    Listed $r 'Leather Barding: put on' 'the suit'; if ($r.portrait -ne $true -or $r.ownPlace -ne $true -or $r.done -ne $true) { throw 'The suit did not go on.' }
    Same (Bard 'buy-leather').after.suits[0].id $r.after.worn.id 'the bought suit'; Same 1 @($r.after.suits).Count 'suits'
    if ($r.after.worn.wielder -ne $true -or $r.after.worn.listed -ne $true) { throw 'The suit is not worn by the Horse out of the party inventory.' }
    Same ([int]$r.before.ac + 2) $r.after.ac 'armor class'; Same ([int]$r.before.flatFooted + 2) $r.after.flatFooted 'flat-footed armor class'; Same '2' (@($r.after.armor) -join ',') 'the armor bonus'
    foreach ($n in 'touch','dexterity','speed','mobility','athletics','stealth','attack','weapon') { Same $r.before.$n $r.after.$n $n }; Same (Attacks $r.before) (Attacks $r.after) 'attacks'
}
Case 'the suit counts the same on foot and ridden' {
    $worn = (Bard 'wear').after; $ridden = (Bard 'ridden').after; $foot = (Bard 'on-foot').after
    if ($ridden.mounted -ne $true -or $foot.mounted -ne $false) { throw 'The Horse was not ridden and then on foot.' }
    Same (Numbers $worn) (Numbers $foot) 'after the ride'; Same (Numbers $worn) (Numbers $ridden) 'numbers under the rider'; Same $worn.worn.id $ridden.worn.id 'the suit under the rider'; Same $worn.worn.id $foot.worn.id 'the suit after the ride'; Same '2' (@($ridden.armor) -join ',') 'the armor bonus under the rider'; Same '2' (@($foot.armor) -join ',') 'the armor bonus after the ride'
    "    ridden: $(Numbers $ridden)"
}
Case 'the breastplate is refused without its own training' {
    Traded (Bard 'buy-plate') 800 $true; $r = Bard 'no-medium'; Unmoved $r 'the refusal'; Listed $r 'Breastplate Barding: not trained for medium armor' 'the refusal'
    $a = $r.before.asks; if ($a.slotOpen -ne $true -or $a.slotTakesKind -ne $true -or $a.trained -ne $false -or $a.wearerRule -ne $true -or $a.all -ne $false -or $r.done -ne $false) { throw 'The refusal has another reason.' }
    Same (Bard 'wear').after.worn.id $r.after.worn.id 'the suit it keeps'
}
Case 'a human cannot wear a suit' {
    # The game's own window, uncovered: a double click on the suit in the stash.
    $r = Bard 'human'; Unmoved $r 'the refusal'
    $a = $r.before.asks; if ($r.route -cne 'native' -or $r.click.reached -ne $true -or $a.slotOpen -ne $true -or $a.slotTakesKind -ne $true -or $a.trained -ne $true -or $a.wearerRule -ne $false -or $a.all -ne $false -or $r.done -ne $false) { throw 'The refusal has another reason.' }
    if ($null -eq $r.before.worn -or $r.after.worn.item -clike 'KMC_*' -or @($r.after.armor).Count -eq 0) { throw 'The human wears no armor of their own that could have been lost.' }
}
Case 'the breastplate goes on over the leather suit, which comes back' {
    $r = Bard 'swap'; Asked $r 'Leather Barding' 'Breastplate Barding' ([string]$r.animal); Same 2 @($r.after.suits).Count 'suits'; Same 1 @($r.after.suits | Where-Object { $_.worn }).Count 'worn suits'
    if ($r.after.worn.item -cnotlike "*:$KmcBreastplateSuit" -or $r.done -ne $true) { throw 'The breastplate is not worn.' }
    Same '6' (@($r.after.armor) -join ',') 'the armor bonus'; Same ([int]$r.before.ac + 4) $r.after.ac 'armor class'; Same ([int]$r.before.speed - 10) $r.after.speed 'speed'
    foreach ($n in 'mobility','athletics','stealth') { Same ([int]$r.before.$n - 4) $r.after.$n $n }
    foreach ($n in 'dexterity','attack','weapon') { Same $r.before.$n $r.after.$n $n }; Same (Attacks $r.before) (Attacks $r.after) 'attacks'
}
Case 'the spare suit is sold for the price shown' { $r = Bard 'sell'; Traded $r 10 $false; Same (Bard 'wear').thing $r.thing 'the sold suit'; "    sold for $($r.price)" }
Case 'the suit comes off again in the inventory window' {
    $r = Bard 'take-off'; Pictures $r 2
    Listed $r 'Breastplate Barding: worn, take off' 'the suit'; if ($r.done -ne $true -or $r.returned -ne $true -or $null -ne $r.after.worn) { throw 'The suit did not come off.' }
    Same (Numbers (Bard 'bare').after) (Numbers $r.after) 'the bare Horse'; Same 1 @($r.after.suits).Count 'suits'
}
