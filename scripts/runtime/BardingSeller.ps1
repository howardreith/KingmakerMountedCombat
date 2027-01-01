# What the plans that trade at a square have in common (barding-supply, barding-saddler): a visit by a click, the seller's own talk and the seller's own window, and what may change from
# one visit to the next. Whoever uses it has the run's rows (Bard), and says whose talk it has to be ($talkId) and with which line it ends ($lastLine).
# The shelf as it has to be: what came, less what was bought, and what was sold back.
function With($Shelf, $More, [hashtable]$Change = @{}) { $all = [ordered]@{}; foreach ($list in $Shelf, $More) { foreach ($k in $list.Keys) { $all[$k] = [int]$all[$k] + $list[$k] } }; foreach ($k in $Change.Keys) { $all[$k] = [int]$all[$k] + $Change[$k]; if ($all[$k] -eq 0) { $all.Remove($k) } }; return $all }
# One click, one order, his own talk, and out of it by its own buttons. A trade says that its window closed; after a mere look at the shelf it is the next click on him, or the way out of the square, that shows it.
function Talked([string]$Id) {
    $r = Bard $Id; $t = $r.talk; if ($t.clicked -ne $true -or $t.goods.reached -ne $true -or $t.end.reached -ne $true) { throw "$Id`: the talk was not had by its own buttons." }
    Same 1 $t.orders "$Id, orders"; Same $talkId $t.dialog "$Id, the talk"; Same $lastLine $t.cue "$Id, his last line"; Same $t.smith $t.speaker "$Id, who speaks"; if ([double]$t.near -gt 5) { throw "$Id`: he talks over $($t.near) m." }
    # Every suit in the bags and on his table has the magic of its kind, and no other: nobody made one better or worse here.
    foreach ($look in $r.before, $r.after) { foreach ($x in @($look.suits) + @($look.stocked)) { if ($null -ne $x) { Same $KmcMagic[$KmcSuits[([string]$x.item -split ':')[-1]][3]] (Magic $x) "$Id, the magic of $($x.item)" } } }; return $r
}
function Bought([string]$Id, [string]$Guid, [bool]$Buy = $true) { $r = Talked $Id; Same $true $r.left "$Id, the window closed"; $price = $KmcSuits[$Guid][1]; Traded $r $(if ($Buy) { $price } else { [int][Math]::Floor($price / 4) }) $Buy; Same $KmcSuits[$Guid][0] $r.name "$Id, the suit" }
# Between two visits nothing comes or goes but a delivery.
function Rest([string]$From, [string]$To, $More = @{}) {
    $was = (Bard $From).after; $is = (Bard $To).before; Same (Suits $was) (Suits $is) "from $From to $To, suits"; Same (Armors $was) (Armors $is) "from $From to $To, other armor"
    $r = Bard $To; $price = $(if ($r.act -ceq 'buy') { [int]$r.price } else { 0 }); Purse (Bard $From) $r "from $From to $To" $price
    $shelf = { param($look) $h = [ordered]@{}; foreach ($x in @($look.stocked | Where-Object { $null -ne $_ })) { $g = ([string]$x.item -split ':')[-1]; $h[$g] = [int]$h[$g] + $x.count }; return $h }; $line = { param($h) @($h.Keys | Sort-Object | ForEach-Object { "$_ x$($h[$_])" }) -join ', ' }
    Same (& $line (With (& $shelf $was) $More)) (& $line (& $shelf $is)) "from $From to $To, his shelf"
    # And what stood there before is still the same pieces with the same magic, beside the delivery.
    $old = @($is.stocked | Where-Object { $null -ne $_ -and $More.Keys -cnotcontains ([string]$_.item -split ':')[-1] }); Same (Goods $was) (Goods @{ stocked = $old }) "from $From to $To, piece by piece"
}
