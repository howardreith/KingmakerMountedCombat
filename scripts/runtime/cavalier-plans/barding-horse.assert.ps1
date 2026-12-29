param($Run)
# One suit from Oleg's table to the Horse and back (RuntimeAutomationHost.BardingPlan.cs). What a player sees is judged by eye from the pictures.
$L = '14a227093a21b7f73c8b5fe05329c937'; $B = '290dad4a3d51c1b1b7a1226f6fccf2ad'
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
function Same($Wanted, $Found, [string]$What) { if ([string]$Wanted -cne [string]$Found) { throw "${What}: wanted $Wanted, found $Found." } }
# Everything a suit can change on its wearer.
function Numbers($Look) { return (@('ac','touch','flatFooted','speed','mobility','athletics','stealth','attack') | ForEach-Object { "$_=$($Look.$_)" }) -join ' ' }
function Suits($Look) { return (@($Look.suits | ForEach-Object { "$($_.id):$($_.worn)" } | Sort-Object) -join ',') }
function Unmoved($R, [string]$What) {
    Same (Numbers $R.before) (Numbers $R.after) "$What, numbers"; Same (Suits $R.before) (Suits $R.after) "$What, suits"
    Same $R.before.money $R.after.money "$What, gold"; Same ([string]$R.before.worn.id) ([string]$R.after.worn.id) "$What, worn"
}
function Pictures($R, [int]$Count) { $s = @($R.shots); if ($s.Count -ne $Count -or @($s | Where-Object { (Get-KmcPlanField $_ 'error') -or [string]$_.sha256 -cnotmatch '^[0-9a-f]{64}$' -or [string]$_.file -cnotlike 'movement-visuals/barding-*.png' }).Count) { throw "$($s.Count) of $Count pictures." } }
function Traded($R, [int]$Price, [bool]$Bought) {
    $sign = $(if ($Bought) { -1 } else { 1 })
    Same $Price $R.price 'the price'; Same ($sign * $Price) $R.deal 'the deal'; Same ([long]$R.before.money + $sign * $Price) $R.after.money 'the gold'
    Same $R.before.money (([string]$R.shownMoney) -replace '\D', '') 'the gold the window shows before'; Same $R.after.money (([string]$R.shownMoneyAfter) -replace '\D', '') 'the gold the window shows after'
    Same (@($R.before.suits).Count - $sign) @($R.after.suits).Count 'suits with the party'; Same (@($R.before.stocked).Count + $sign) @($R.after.stocked).Count 'suits with the merchant'
    if ($R.trader.ownTable -ne $true -or $R.pick.reached -ne $true -or $R.button.reached -ne $true) { throw 'The trade was not made at that table by its own buttons.' }
    Pictures $R 1
}
Case 'a bare Horse has an open armor slot and no training' {
    $b = (Bard 'bare').after
    if ($b.pet -ne $true -or $null -ne $b.worn -or $b.slot.locked -ne $false -or $b.slot.active -ne $true -or $null -ne $b.wearer) { throw 'The slot is not open and empty, or the Horse may not wear a suit.' }
    if (@($b.training | Where-Object { $_ -cin @('Light','Medium','Heavy') }).Count -or @($b.suits).Count -or @($b.stocked).Count -or @($b.guarded).Count) { throw 'The Horse is trained already, or a suit is there already.' }
    "    $(Numbers $b)"
}
Case "one leather suit is bought from Oleg's table for the price shown" {
    $r = Bard 'buy-leather'; Traded $r 40 $true
    if (@($r.after.guarded).Count -ne 1) { throw 'The removal check does not name the carried suit.' }
    "    $($r.trader.name): $($r.name) for $($r.price); gold $($r.before.money) to $($r.after.money)"
}
Case 'an untrained Horse is refused and nothing moves' {
    $r = Bard 'untrained'; $a = $r.before.asks; Unmoved $r 'the refusal'; Pictures $r 2
    if ($r.click.reached -ne $true -or $r.done -ne $false -or $a.slotOpen -ne $true -or $a.slotTakesKind -ne $true -or $a.wearerRule -ne $true -or $a.trained -ne $false -or $a.all -ne $false) { throw "The refusal has another reason: $(ConvertTo-Json $a -Compress)." }
}
Case 'the trained Horse puts the bought suit on in the inventory window' {
    $r = Bard 'wear'; Pictures $r 2
    if ($r.portrait -ne $true -or $r.ownPlace -ne $true -or $r.click.reached -ne $true -or $r.done -ne $true) { throw 'The suit did not go on by a player''s clicks.' }
    Same (Bard 'buy-leather').after.suits[0].id $r.after.worn.id 'the bought suit'; Same 1 @($r.after.suits).Count 'suits'
    if ($r.after.worn.wielder -ne $true -or $r.after.worn.listed -ne $true) { throw 'The suit is not worn by the Horse out of the party inventory.' }
    Same ([int]$r.before.ac + 2) $r.after.ac 'armor class'; Same ([int]$r.before.flatFooted + 2) $r.after.flatFooted 'flat-footed armor class'; Same '2' (@($r.after.armor) -join ',') 'the armor bonus'
    foreach ($n in 'touch','speed','mobility','athletics','stealth','attack','weapon') { Same $r.before.$n $r.after.$n $n }
}
Case 'the suit counts the same on foot and ridden' {
    $worn = (Bard 'wear').after; $ridden = (Bard 'ridden').after; $foot = (Bard 'on-foot').after
    if ($ridden.mounted -ne $true -or $foot.mounted -ne $false) { throw 'The Horse was not ridden and then on foot.' }
    Same (Numbers $worn) (Numbers $foot) 'after the ride'; Same $worn.worn.id $ridden.worn.id 'the suit under the rider'; Same '2' (@($ridden.armor) -join ',') 'the armor bonus under the rider'
    "    ridden: $(Numbers $ridden)"
}
Case 'the breastplate is refused without its own training' {
    Traded (Bard 'buy-plate') 800 $true; $r = Bard 'no-medium'; Unmoved $r 'the refusal'
    if ($r.click.reached -ne $true -or $r.before.asks.trained -ne $false -or $r.before.asks.wearerRule -ne $true -or $r.done -ne $false) { throw 'The refusal has another reason.' }
}
Case 'a human cannot wear a suit' {
    $r = Bard 'human'; Unmoved $r 'the refusal'
    if ($r.click.reached -ne $true -or $r.before.asks.trained -ne $true -or $r.before.asks.wearerRule -ne $false -or $r.done -ne $false) { throw 'The refusal has another reason.' }
}
Case 'the breastplate goes on over the leather suit, which comes back' {
    $r = Bard 'swap'; Pictures $r 2; Same 2 @($r.after.suits).Count 'suits'; Same 1 @($r.after.suits | Where-Object { $_.worn }).Count 'worn suits'
    if ($r.after.worn.item -cnotlike "*:$B" -or $r.done -ne $true) { throw 'The breastplate is not worn.' }
    Same '6' (@($r.after.armor) -join ',') 'the armor bonus'; Same ([int]$r.before.ac + 4) $r.after.ac 'armor class'; Same ([int]$r.before.speed - 10) $r.after.speed 'speed'
    foreach ($n in 'mobility','athletics','stealth') { Same ([int]$r.before.$n - 4) $r.after.$n $n }
    foreach ($n in 'attack','weapon') { Same $r.before.$n $r.after.$n $n }
}
Case 'the spare suit is sold for the price shown' { $r = Bard 'sell'; Traded $r ([int]$r.price) $false; Same (Bard 'wear').thing $r.thing 'the sold suit'; "    sold for $($r.price)" }
Case 'the suit comes off again in the inventory window' {
    $r = Bard 'take-off'; Pictures $r 2
    if ($r.click.reached -ne $true -or $r.done -ne $true -or $r.returned -ne $true -or $null -ne $r.after.worn) { throw 'The suit did not come off by a player''s clicks.' }
    Same (Numbers (Bard 'bare').after) (Numbers $r.after) 'the bare Horse'; Same 1 @($r.after.suits).Count 'suits'
}
