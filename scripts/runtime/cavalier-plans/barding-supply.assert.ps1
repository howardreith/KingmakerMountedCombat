param($Run)
# The smith of the capital with the mod's suits on his own table (BardingMerchants.cs), by a player's click, his own talk and his own window. The squares are the game's own test
# starts, and a chapter begins by the first task of its quest: this is no played campaign.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
$talkId = '4a5fb1e37cf69544f8cdd6ae50a2972a'; $lastLine = '1ee0a3b7fbb8c434c8e7c98e43849db0'; . (Join-Path $PSScriptRoot '../BardingSeller.ps1')
function Bard([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$light = '14a227093a21b7f73c8b5fe05329c937'; $breast = '290dad4a3d51c1b1b7a1226f6fccf2ad'; $plate = '9ed54d2df18439da00c29efdca719e9a'; $breast2 = 'b13fcc277e2441a5ffb36d003bf9ea1b'; $studded5 = '6b2234dd3b0bf60c9b7c2c371f6c96a6'
$first = [ordered]@{ $light = 2; '1a933910cf6030989a79e3e27a467754' = 2; '78d27fca6e096596e89cf22056b5d743' = 2; $breast = 2; $plate = 2; '5be12256ce91e8322911a0c8d7a3d1b9' = 1; '140991e7f20188d0db5b06a721749c8d' = 1; '464f3a69800f5f1fc8ce193608eca1e1' = 1; '2093ef9a7dd679e8054f3ff4c7de02ee' = 1 }
$second = [ordered]@{ '53e859268b33afad169a1474b1aa0653' = 1; $breast2 = 1; 'db33640e24e63539be9ec990739c9dc5' = 1; '4e62cdaed22c203b2ab8f1c67f597e21' = 1 }; $third = [ordered]@{ 'b2f8995b1ea94be4f526dbb7b4ea383a' = 1; 'da97c92b5073976ad9e2037611d7c348' = 1; '41578dd782d10d293291e378b8a222cc' = 1; '5e2bfd4d6c9b09574cf967a5118ca7a0' = 1 }
$fourth = [ordered]@{ 'd272b21b7dfaa90f113d846e0587cd85' = 1; '3754e12f254eec709e10362e81bf24c2' = 1; '7182cea3c11ba7f27e4e99cba695c448' = 1; '4e68fc8c10049c05a963abaa47249a37' = 1 }; $fifth = [ordered]@{ $studded5 = 1; 'c262ab8edbd96f6839b62e477abbc3bd' = 1; '6643dc56cebf0d7aa26e2b613bbc5b7a' = 1; 'c8fbf93d233c3685fb7bb8c9feec6682' = 1 }
# His shelf, his own sixteen kinds of goods, and the deliveries the campaign remembers for good.
function Stands([string]$Id, $Wanted, [int]$Deliveries) { $r = Talked $Id; Shelf $r $Wanted $Id 16
    # By identity, his and no other merchant's: which deliveries came, and every suit that ever stood here with its first number, bought out or not.
    $had = @($r.received | Where-Object { $null -ne $_ }); $smith = '7de959347266092448d8a72089ef9778'; $came = @('2b015e7e5f67cd3d5b51066fc4680123', 'bb35fb4b160eb2d7a8147609099ec8dc', '775d57a3fbbe93b94beab5198968a3d6', '6b84bc7074f970567f411ce6babe02fc') | Select-Object -First $Deliveries; $all = $first; foreach ($more in @($second, $third, $fourth, $fifth | Select-Object -First $Deliveries)) { $all = With $all $more }
    Same (@($came | ForEach-Object { "$smith had $_" } | Sort-Object) -join ', ') (@($had | Where-Object { $_ -clike '* had *' } | Sort-Object) -join ', ') "$Id, the deliveries he has had"
    Same (@($all.Keys | ForEach-Object { "$smith knows ${_}x$($all[$_])" } | Sort-Object) -join ', ') (@($had | Where-Object { $_ -clike "$smith knows *" } | Sort-Object) -join ', ') "$Id, what the campaign remembers of him"
}
function Began([string]$Id) { Same 'None>Started' "$((Bard $Id).was)>$((Bard $Id).is)" "$Id, the quest" }
$now = With $first @{}
Case 'the smith offers his first nine suits beside all of his own goods' { Stands 'first-shelf' $first 0 }
Case 'light, medium and heavy suits are bought for their price, the last one too' {
    Bought 'buy-light' $light; Bought 'buy-medium' $breast; Bought 'buy-heavy' $plate; Bought 'buy-last-one' $plate; Rest 'first-shelf' 'buy-light'; Rest 'buy-light' 'buy-medium'; Rest 'buy-medium' 'buy-heavy'; Rest 'buy-heavy' 'buy-last-one'
}
Case 'the third chapter brings four better suits once, and what was bought stays away' {
    Began 'third'; Rest 'buy-last-one' 'third-shelf' $second; Stands 'third-shelf' (With $first $second @{ $light = -1; $breast = -1; $plate = -2 }) 1; Bought 'buy-magic' $breast2; Bought 'sell-back' $light $false
    Rest 'third-shelf' 'buy-magic'; Rest 'buy-magic' 'sell-back'; Rest 'sell-back' 'village-shelf'; Stands 'village-shelf' (With $first $second @{ $breast = -1; $plate = -2; $breast2 = -1 }) 1
}
Case "the town's smith has the village's shelf, and the fourth chapter brings four more" {
    $r = Bard 'stone'; Same '1544f37490679e4459c458199ed47240/None/0' "$($r.area)/$($r.autoSave)/$($r.writes)" 'the town'; Rest 'village-shelf' 'stone-shelf'; Stands 'stone-shelf' (With $first $second @{ $breast = -1; $plate = -2; $breast2 = -1 }) 1
    Began 'fourth'; Rest 'stone-shelf' 'fourth-shelf' $third; Stands 'fourth-shelf' (With (With $first $second) $third @{ $breast = -1; $plate = -2; $breast2 = -1 }) 2
}
Case 'the war brings four better ones, and only the victory over Irovetti the best four' {
    $sold = @{ $breast = -1; $plate = -2; $breast2 = -1 }; $four = With (With (With $first $second) $third) $fourth; Began 'war'; Rest 'fourth-shelf' 'war-shelf' $fourth; Stands 'war-shelf' (With $four @{} $sold) 3
    # The war still runs: it is the one task that counts.
    $v = Bard 'victory'; Same 'None>Completed/Started' "$($v.was)>$($v.is)/$($v.quest)" 'the task in the palace'; Rest 'war-shelf' 'victory-shelf' $fifth; Stands 'victory-shelf' (With $four $fifth $sold) 4
    Rest 'victory-shelf' 'buy-best'; Bought 'buy-best' $studded5; Rest 'buy-best' 'last-shelf'; $sold[$studded5] = -1; Stands 'last-shelf' (With $four $fifth $sold) 4
}
Case 'every one of the twenty-five stood on his shelf, and nothing else of the mod' {
    $seen = @('first-shelf','third-shelf','fourth-shelf','war-shelf','victory-shelf' | ForEach-Object { (Bard $_).shelf } | ForEach-Object { ([string]$_.item -split ':')[-1] } | Sort-Object -Unique); Same (@($KmcSuits.Keys | Where-Object { $KmcSuits[$_][0] -clike "*Barding*" } | Sort-Object) -join ' ') ($seen -join ' ') 'the suits he offered'
}
Case 'the best suit comes home and goes on the Horse' {
    $r = Bard 'home'; Same 'c49315fe499f0e5468af6f19242499a2/None/0' "$($r.area)/$($r.autoSave)/$($r.writes)" 'home'; Same (Suits (Bard 'last-shelf').after) (Suits (Bard 'back').after) 'the suits at home'
    $last = Bard 'last-shelf'; foreach ($id in 'back','wear-light','off') { $r = Bard $id; Same $last.after.money $r.before.money "$id, the gold"; Same $r.before.money $r.after.money "$id, the gold after"; if ($id -cne 'back') { Same (Suits $last.after) (Suits $r.before) "$id, the suits" }; $last = $r }
    Same 5 (Pieces (Bard 'back').after.suits) 'suits in all'; $w = Bard 'wear-light'; Offered $w $KmcSuits[$studded5][0] 'the best suit'; Same ([int]$w.before.ac + 8) $w.after.ac 'armor class'; if ($w.done -ne $true -or (Worn $w.after 'item') -cnotlike "*:$studded5") { throw 'It did not go on.' }
    $mine = Brought (Bard 'buy-best'); Moved $w 'the best suit' $mine '' '8'; Moved (Bard 'off') 'taking it off' '' $mine ''; Same (Numbers (Bard 'leaving').after) (Numbers (Bard 'off').after) 'the bare Horse'
}
