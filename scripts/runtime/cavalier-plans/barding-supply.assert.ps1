param($Run)
# The smith of the capital with the mod's suits on his own table (BardingMerchants.cs), by a player's click, his own talk and his own window. The squares are the game's own test
# starts, and a chapter begins by the first task of its quest: this is no played campaign.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$light = '14a227093a21b7f73c8b5fe05329c937'; $breast = '290dad4a3d51c1b1b7a1226f6fccf2ad'; $plate = '9ed54d2df18439da00c29efdca719e9a'; $breast2 = 'b13fcc277e2441a5ffb36d003bf9ea1b'; $studded3 = 'b2f8995b1ea94be4f526dbb7b4ea383a'
$first = [ordered]@{ $light = 2; '1a933910cf6030989a79e3e27a467754' = 2; '78d27fca6e096596e89cf22056b5d743' = 2; $breast = 2; $plate = 2; '5be12256ce91e8322911a0c8d7a3d1b9' = 1; '140991e7f20188d0db5b06a721749c8d' = 1; '464f3a69800f5f1fc8ce193608eca1e1' = 1 }
$second = [ordered]@{ '53e859268b33afad169a1474b1aa0653' = 1; $breast2 = 1; 'db33640e24e63539be9ec990739c9dc5' = 1 }; $third = [ordered]@{ $studded3 = 1; 'da97c92b5073976ad9e2037611d7c348' = 1; '41578dd782d10d293291e378b8a222cc' = 1 }
# The shelf as it has to be: what came, less what was bought, and what was sold back.
function With($Shelf, $More, [hashtable]$Change = @{}) { $all = [ordered]@{}; foreach ($list in $Shelf, $More) { foreach ($k in $list.Keys) { $all[$k] = [int]$all[$k] + $list[$k] } }; foreach ($k in $Change.Keys) { $all[$k] = [int]$all[$k] + $Change[$k]; if ($all[$k] -eq 0) { $all.Remove($k) } }; return $all }
# One click, one order, his own talk, and out of it by its own buttons. A trade says that its window closed; after a mere look at the shelf it is the next click on him, or the way out of the square, that shows it.
function Talked([string]$Id) {
    $r = Bard $Id; $t = $r.talk; if ($t.clicked -ne $true -or $t.goods.reached -ne $true -or $t.end.reached -ne $true) { throw "$Id`: the talk was not had by its own buttons." }
    Same 1 $t.orders "$Id, orders"; Same '4a5fb1e37cf69544f8cdd6ae50a2972a' $t.dialog "$Id, the talk"; Same '1ee0a3b7fbb8c434c8e7c98e43849db0' $t.cue "$Id, his last line"; Same $t.smith $t.speaker "$Id, who speaks"; if ([double]$t.near -gt 5) { throw "$Id`: he talks over $($t.near) m." }
    # Every suit in the bags and on his table has the magic of its kind, and no other: nobody made one better or worse here.
    foreach ($look in $r.before, $r.after) { foreach ($x in @($look.suits) + @($look.stocked)) { if ($null -ne $x) { Same $KmcMagic[$KmcSuits[([string]$x.item -split ':')[-1]][3]] (Magic $x) "$Id, the magic of $($x.item)" } } }; return $r
}
# His shelf, his own sixteen kinds of goods, and the deliveries the campaign remembers for good.
function Stands([string]$Id, $Wanted, [int]$Deliveries) { $r = Talked $Id; Shelf $r $Wanted $Id 16
    # By identity, his and no other merchant's: which deliveries came, and every suit that ever stood here with its first number, bought out or not.
    $had = @($r.received | Where-Object { $null -ne $_ }); $smith = '7de959347266092448d8a72089ef9778'; $came = @('2b015e7e5f67cd3d5b51066fc4680123', 'bb35fb4b160eb2d7a8147609099ec8dc')[0..1] | Select-Object -First $Deliveries; $all = $first; foreach ($more in @($second, $third | Select-Object -First $Deliveries)) { $all = With $all $more }
    Same (@($came | ForEach-Object { "$smith had $_" } | Sort-Object) -join ', ') (@($had | Where-Object { $_ -clike '* had *' } | Sort-Object) -join ', ') "$Id, the deliveries he has had"
    Same (@($all.Keys | ForEach-Object { "$smith knows ${_}x$($all[$_])" } | Sort-Object) -join ', ') (@($had | Where-Object { $_ -clike "$smith knows *" } | Sort-Object) -join ', ') "$Id, what the campaign remembers of him"
}
function Bought([string]$Id, [string]$Guid, [bool]$Buy = $true) { $r = Talked $Id; Same $true $r.left "$Id, the window closed"; $price = $KmcSuits[$Guid][1]; Traded $r $(if ($Buy) { $price } else { [int][Math]::Floor($price / 4) }) $Buy; Same $KmcSuits[$Guid][0] $r.name "$Id, the suit" }
function Began([string]$Id) { Same 'None>Started' "$((Bard $Id).was)>$((Bard $Id).is)" "$Id, the quest" }
# Between two visits nothing comes or goes but a delivery.
function Rest([string]$From, [string]$To, $More = @{}) {
    $was = (Bard $From).after; $is = (Bard $To).before; Same (Suits $was) (Suits $is) "from $From to $To, suits"; Same (Armors $was) (Armors $is) "from $From to $To, other armor"
    $r = Bard $To; $price = $(if ($r.act -ceq 'buy') { [int]$r.price } else { 0 }); Purse (Bard $From) $r "from $From to $To" $price
    $shelf = { param($look) $h = [ordered]@{}; foreach ($x in @($look.stocked | Where-Object { $null -ne $_ })) { $g = ([string]$x.item -split ':')[-1]; $h[$g] = [int]$h[$g] + $x.count }; return $h }; $line = { param($h) @($h.Keys | Sort-Object | ForEach-Object { "$_ x$($h[$_])" }) -join ', ' }
    Same (& $line (With (& $shelf $was) $More)) (& $line (& $shelf $is)) "from $From to $To, his shelf"
    # And what stood there before is still the same pieces with the same magic, beside the delivery.
    $old = @($is.stocked | Where-Object { $null -ne $_ -and $More.Keys -cnotcontains ([string]$_.item -split ':')[-1] }); Same (Goods $was) (Goods @{ stocked = $old }) "from $From to $To, piece by piece"
}
$now = With $first @{}
Case 'the smith offers his first eight suits beside all of his own goods' { Stands 'first-shelf' $first 0 }
Case 'light, medium and heavy suits are bought for their price, the last one too' {
    Bought 'buy-light' $light; Bought 'buy-medium' $breast; Bought 'buy-heavy' $plate; Bought 'buy-last-one' $plate; Rest 'first-shelf' 'buy-light'; Rest 'buy-light' 'buy-medium'; Rest 'buy-medium' 'buy-heavy'; Rest 'buy-heavy' 'buy-last-one'
}
Case 'the third chapter brings three better suits once, and what was bought stays away' {
    Began 'third'; Rest 'buy-last-one' 'third-shelf' $second; Stands 'third-shelf' (With $first $second @{ $light = -1; $breast = -1; $plate = -2 }) 1; Bought 'buy-magic' $breast2; Bought 'sell-back' $light $false
    Rest 'third-shelf' 'buy-magic'; Rest 'buy-magic' 'sell-back'; Rest 'sell-back' 'village-shelf'; Stands 'village-shelf' (With $first $second @{ $breast = -1; $plate = -2; $breast2 = -1 }) 1
}
Case "the town's smith has the village's shelf, and the fourth chapter brings the last three" {
    $r = Bard 'stone'; Same '1544f37490679e4459c458199ed47240/None/0' "$($r.area)/$($r.autoSave)/$($r.writes)" 'the town'; Rest 'village-shelf' 'stone-shelf'; Stands 'stone-shelf' (With $first $second @{ $breast = -1; $plate = -2; $breast2 = -1 }) 1
    Began 'fourth'; Rest 'stone-shelf' 'fourth-shelf' $third; Stands 'fourth-shelf' (With (With $first $second) $third @{ $breast = -1; $plate = -2; $breast2 = -1 }) 2
    Rest 'fourth-shelf' 'buy-best'; Bought 'buy-best' $studded3; Rest 'buy-best' 'last-shelf'; Stands 'last-shelf' (With (With $first $second) $third @{ $breast = -1; $plate = -2; $breast2 = -1; $studded3 = -1 }) 2
}
Case 'every one of the fourteen stood on his shelf, and nothing else of the mod' {
    $seen = @('first-shelf','third-shelf','fourth-shelf' | ForEach-Object { (Bard $_).shelf } | ForEach-Object { ([string]$_.item -split ':')[-1] } | Sort-Object -Unique); Same (@($KmcSuits.Keys | Where-Object { $KmcSuits[$_][0] -clike "*Barding*" } | Sort-Object) -join ' ') ($seen -join ' ') 'the suits he offered'
}
Case 'the best suit comes home and goes on the Horse' {
    $r = Bard 'home'; Same 'c49315fe499f0e5468af6f19242499a2/None/0' "$($r.area)/$($r.autoSave)/$($r.writes)" 'home'; Same (Suits (Bard 'last-shelf').after) (Suits (Bard 'back').after) 'the suits at home'
    $last = Bard 'last-shelf'; foreach ($id in 'back','wear-light','off') { $r = Bard $id; Same $last.after.money $r.before.money "$id, the gold"; Same $r.before.money $r.after.money "$id, the gold after"; if ($id -cne 'back') { Same (Suits $last.after) (Suits $r.before) "$id, the suits" }; $last = $r }
    Same 5 (Pieces (Bard 'back').after.suits) 'suits in all'; $w = Bard 'wear-light'; Offered $w $KmcSuits[$studded3][0] 'the best suit'; Same ([int]$w.before.ac + 6) $w.after.ac 'armor class'; if ($w.done -ne $true -or (Worn $w.after 'item') -cnotlike "*:$studded3") { throw 'It did not go on.' }
    $mine = Brought (Bard 'buy-best'); Moved $w 'the best suit' $mine '' '6'; Moved (Bard 'off') 'taking it off' '' $mine ''; Same (Numbers (Bard 'leaving').after) (Numbers (Bard 'off').after) 'the bare Horse'
}
