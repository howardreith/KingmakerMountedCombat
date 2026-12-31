param($Run)
# Every animal a cavalier can choose in the one leather suit of Oleg's own table (BardingWearerPolicy.cs, BardingMerchants.cs). Each comes by the game's own retraining.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
# The very animals of BardingWearerPolicy.cs, by the kind of unit they are.
$kinds = @{ Horse = '4016c7db400ab721ff125aef9e65e202'; RidingDog = 'b7a14f25d3c94e0d8e6f1a2c5d90e431'; Bear = 'a207eff7953731b44acf1a3fa4354c2d'; Boar = '3eb6ad60c8b9fe34fafa32e1f429ff5b'; Mammoth = 'e7aa96d15a45238438ae4cfb476f6bb9'; Dog = '918939943bf32ba4a95470ea696c2ba5'
    Wolf = 'eab864d9ca3415644a792792fd81bf87'; Elk = '8e43d402ca1a2ad44ac9d2c9fe99f32c'; Smilodon = '8a6986e17799d7d4b90f0c158b31c5b9'; Leopard = '54cf380dee486ff42b803174d1b9da1b'; MonitorLizard = '57381165c3f4b4740a872e54f62c3a14' }
$who = @('Horse','RidingDog','Bear','Boar','Mammoth','Dog','Wolf','Elk','Smilodon','Leopard','MonitorLizard'); $suit = [string](Bard 'buy').thing
Case 'one suit is bought of Oleg and is there at the end' {
    $b = Bard 'buy'; Traded $b 40 $true; $new = @($b.after.suits | ForEach-Object { [string]$_.id }); Same 1 $new.Count 'suits after the purchase'; Same 1 (Pieces @($b.after.stocked | Where-Object { [string]$_.item -clike "*:$KmcLeatherSuit" })) 'suits left with Oleg'
    foreach ($n in $who) { foreach ($k in 'bare','wear','off') { foreach ($look in (Bard "$k-$($n.ToLowerInvariant())").before, (Bard "$k-$($n.ToLowerInvariant())").after) { Same $new[0] (@($look.suits | ForEach-Object { $_.id }) -join ',') "the one suit, $k $n"; Seated $look "$k $n" } } }
    Whole $Run
}
Case 'each of the eleven animals is another one, and the rider''s own' {
    $seen = @{}; foreach ($n in $who) {
        $l = (Bard "bare-$($n.ToLowerInvariant())").after; if ($seen.ContainsKey([string]$l.unit)) { throw "The $n is the $($seen[[string]$l.unit])." }; $seen[[string]$l.unit] = $n
        Same $kinds[$n] ([string]$l.kind -split ':')[-1] "$n, its kind"; Same $true $l.pet "$n, a companion"; Same $Run.units.rider.id $l.owner "$n, its owner"; Same '' $l.wearer "$n, a reason not to wear a suit"
    }
}
Case 'the suit gives each animal its two points of armor and costs it nothing' {
    foreach ($n in $who) {
        $i = $n.ToLowerInvariant(); $r = Bard "wear-$i"; $b = $r.before; $a = $r.after; Offered $r 'Leather Barding' $n; Moved $r $n ([string]$r.thing) '' '2'; Pictures $r 2
        Same ([int]$b.ac + 2) $a.ac "$n, armor class"; Same ([int]$b.flatFooted + 2) $a.flatFooted "$n, flat-footed"; foreach ($f in 'touch','speed','mobility','athletics','stealth','attack') { Same $b.$f $a.$f "$n, $f" }; Same (Attacks $b) (Attacks $a) "$n, attacks"
        # The game's own question for a blow, a touch and a brilliant weapon, not only the sheet.
        Same ([int]$b.defense.blow + 2) $a.defense.blow "$n, a blow"; Same $b.defense.touch $a.defense.touch "$n, a touch"; Same $b.defense.brilliant $a.defense.brilliant "$n, a brilliant weapon"
        "    ${n}: $($a.size), armor class $($b.ac) to $($a.ac), $(@($a.attacks).Count) weapons"
    }
}
Case 'each animal attacks in it' {
    foreach ($n in $who) {
        $i = $n.ToLowerInvariant(); $all = @(Get-KmcPlanEvents $Run "hit-$i" 'attack' @{ by = 'riderMount'; to = "t-$i" }); if (-not $all.Count) { throw "The $n did not attack." }
        $own = @((Bard "wear-$i").after.attacks | ForEach-Object { [string]$_.weapon }); foreach ($blow in $all) { if ($own -cnotcontains [string]$blow.weapon -or -not $blow.roll) { throw "The $n attacked with $($blow.weapon), not with $($own -join ' or ')." } }
        Same (Numbers (Bard "wear-$i").after) (Numbers (Bard "off-$i").before) "$n, after its attack"
    }
}
Case 'taken off, it leaves nothing behind' { foreach ($n in $who) { $i = $n.ToLowerInvariant(); $r = Bard "off-$i"; Moved $r "$n without it" '' ([string]$r.thing) ''; Same (Numbers (Bard "bare-$i").after) (Numbers $r.after) "$n, as before" }; Steady $Run }
