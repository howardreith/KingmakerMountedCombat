param($Run)
# Oleg's own table with the mod's rows on it (BardingMerchants.cs), in the game's own trade window, and the suits of the catalog on the Horse.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$leather = '14a227093a21b7f73c8b5fe05329c937'; $studded = '1a933910cf6030989a79e3e27a467754'
Case 'Oleg offers two leather and two studded suits beside all of his own goods' { Shelf (Bard 'first-shelf') @{ $leather = 2; $studded = 2 } 'the first shelf' }
Case 'a suit is bought for its price and is gone from his table' {
    Traded (Bard 'buy-one') 40 $true; Traded (Bard 'buy-two') 40 $true; Traded (Bard 'buy-studded') 100 $true; Shelf (Bard 'sold-out') @{ $studded = 1 } 'the shelf without leather'
}
Case 'a suit sold back stands on his table and nothing is filled up again' {
    Traded (Bard 'sell-one') 10 $false; Shelf (Bard 'last-shelf') @{ $leather = 1; $studded = 1 } 'the last shelf'
    # And no gold and no suit came or went between the visits.
    $was = 'first-shelf'; foreach ($is in 'buy-one','buy-two','buy-studded','sold-out','sell-one','last-shelf','bare') { Purse (Bard $was) (Bard $is) $is; Onward (Bard $was) (Bard $is) $is; $was = $is }
}
Case 'each class and each enhancement goes on with its own numbers' {
    $bare = (Bard 'bare').after; $worn = ''
    foreach ($row in @(@('studded', $studded, 3, 0, -1), @('chain', '78d27fca6e096596e89cf22056b5d743', 4, 0, -2), @('studded1', '5be12256ce91e8322911a0c8d7a3d1b9', 4, 0, 0), @('studded3', 'b2f8995b1ea94be4f526dbb7b4ea383a', 6, 0, 0),
        @('breast2', 'b13fcc277e2441a5ffb36d003bf9ea1b', 8, -15, -3), @('plate3', '41578dd782d10d293291e378b8a222cc', 12, -15, -5))) {
        $suit = $KmcSuits[$row[1]]; if ($row[0] -cne 'studded') { Traded (Bard "buy-$($row[0])") $suit[1] $true }
        $r = Bard "wear-$($row[0])"; $a = $r.after; Offered $r $suit[0] $suit[0]; $mine = Brought (Bard "buy-$($row[0])"); Moved $r $suit[0] $mine $worn ([string]$row[2]); $worn = $mine
        Same ([int]$bare.ac + $row[2]) $a.ac "$($suit[0]), armor class"; Same ([int]$bare.flatFooted + $row[2]) $a.flatFooted "$($suit[0]), flat-footed"; Same $bare.touch $a.touch "$($suit[0]), touch"; Same ([int]$bare.speed + $row[3]) $a.speed "$($suit[0]), speed"
        foreach ($n in 'mobility','athletics','stealth') { Same ([int]$bare.$n + $row[4]) $a.$n "$($suit[0]), $n" }; Same (Attacks $bare) (Attacks $a) "$($suit[0]), attacks"
        Same $KmcMagic[$suit[3]] (Magic $a.worn) "$($suit[0]), its magic"
    }
}
Case 'nothing is left on the Horse' { Moved (Bard 'off') 'taking it off' '' ([string](Bard 'wear-plate3').after.worn.id) ''; Same (Numbers (Bard 'bare').after) (Numbers (Bard 'off').after) 'the bare Horse'; Same 7 @((Bard 'off').after.suits).Count 'suits in the bags'; Accounted $Run }
