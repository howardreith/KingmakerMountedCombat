param($Run)
# A saddler of the mod's own (RuntimeAutomationHost.BardingSaddler.cs), made by this plan and by nothing else. The squares are the game's own test starts: two separate layouts. It
# shows that such a seller works in each; it does not show that one person, or her stock, lives through a capital that is built up in a campaign.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
$talkId = 'ac28c9be28a239d0993aba4224b472e6'; $lastLine = 'bffd7aeb1b889aa309d18701ca526b24'; . (Join-Path $PSScriptRoot '../BardingSeller.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$KmcTables[0] = Digest @(); $plate = '9ed54d2df18439da00c29efdca719e9a'; $studded1 = '5be12256ce91e8322911a0c8d7a3d1b9'
$first = [ordered]@{ '14a227093a21b7f73c8b5fe05329c937' = 2; '1a933910cf6030989a79e3e27a467754' = 2; '78d27fca6e096596e89cf22056b5d743' = 2; '290dad4a3d51c1b1b7a1226f6fccf2ad' = 2; $plate = 2; $studded1 = 1; '140991e7f20188d0db5b06a721749c8d' = 1; '464f3a69800f5f1fc8ce193608eca1e1' = 1; '2093ef9a7dd679e8054f3ff4c7de02ee' = 1 }
# Her shelf has the mod's suits and nothing else, and nobody else's table has any.
function Hers([string]$Id, $Wanted) { Shelf (Talked $Id) $Wanted $Id 0 }
# One of her, to be spoken to, in reach, on free ground, nobody closer than a metre and a half, and the horses in sight of her.
function Came([string]$Name, [string]$Area) {
    Same "$Area/None/0" "$((Bard $Name).area)/$((Bard $Name).autoSave)/$((Bard $Name).writes)" "$Name, the square"; $r = Bard "$Name-saddler"; $s = $r.saddler; Same 1 $r.count "$Name, saddlers"; Same $true $r.ownTable "$Name, her own table"
    if ($s.name -cne 'Mara Venn' -or $s.conscious -ne $true -or $s.hostile -ne $false -or $s.dialog -ne $true -or $s.joined -ne $true) { throw "$Name`: she is not to be spoken to: $(ConvertTo-Json $s -Compress)" }
    if ([double]$r.spot.nearest -lt 1.5 -or [double]$r.spot.horse -gt 9) { throw "$Name`: $($r.spot.nearest) m from somebody, $($r.spot.horse) m from a horse." }; "    $Name`: at $(@($s.at) -join ', '), $($r.spot.horse) m from a horse, $($r.spot.irlene) m from Irlene's place"
}
$left = @{ $plate = -2 }
Case 'the saddler stands once near the horses of the village, with a table of her own' { Came 'village' '0eed7a8820af0c549a7eee0a6bd1feb9'; Hers 'first-shelf' $first }
Case 'her goods are looked at, bought, sold back and bought again by her own talk and window' {
    Bought 'buy-heavy' $plate; Bought 'buy-last-one' $plate; Bought 'buy-magic' $studded1; Bought 'sell-back' $studded1 $false; Bought 'buy-again' $studded1; Bought 'sell-again' $studded1 $false
    $was = 'first-shelf'; foreach ($id in 'buy-heavy','buy-last-one','buy-magic','sell-back','buy-again','sell-again','village-shelf') { Rest $was $id; $was = $id }; Hers 'village-shelf' (With $first @{} $left)
}
Case "she and Irlene are not in each other's way" {
    foreach ($n in 'village','stone') { Same 1 @((Bard "$n-irlene").square.irlene).Count "$n, Irlene" }; Rest 'village-shelf' 'beside-irlene'; Hers 'beside-irlene' (With $first @{} $left)
}
Case "in the town she stands once as well and has the village's shelf" {
    Came 'stone' '1544f37490679e4459c458199ed47240'; Rest 'beside-irlene' 'stone-shelf'; Hers 'stone-shelf' (With $first @{} $left); Rest 'stone-shelf' 'buy-sold'; Bought 'buy-sold' $studded1; Rest 'buy-sold' 'last-shelf'; $left[$studded1] = -1; Hers 'last-shelf' (With $first @{} $left)
}
Case 'a suit bought from her comes home and goes on the Horse' {
    $r = Bard 'home'; Same 'c49315fe499f0e5468af6f19242499a2/None/0' "$($r.area)/$($r.autoSave)/$($r.writes)" 'home'; Same (Suits (Bard 'last-shelf').after) (Suits (Bard 'back').after) 'the suits at home'; Same (Bard 'last-shelf').after.money (Bard 'back').before.money 'the gold at home'
    Same 3 (Pieces (Bard 'back').after.suits) 'suits in all'; $mine = Brought (Bard 'buy-sold'); Moved (Bard 'wear') 'her suit' $mine '' '4'; Moved (Bard 'off') 'taking it off' '' $mine ''; Same (Numbers (Bard 'leaving').after) (Numbers (Bard 'off').after) 'the bare Horse'
}
