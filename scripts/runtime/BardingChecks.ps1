# Barding: what the plans that handle a suit in the game share (RuntimeAutomationHost.BardingPlan.cs), and the judgement of their save opened in a new process.
$KmcLeatherSuit = '14a227093a21b7f73c8b5fe05329c937'; $KmcBreastplateSuit = '290dad4a3d51c1b1b7a1226f6fccf2ad'
function Same($Wanted, $Found, [string]$What) { if ([string]$Wanted -cne [string]$Found) { throw "${What}: wanted $Wanted, found $Found." } }
# What an animal wears, as one word; nothing for nothing.
function Worn($Look, [string]$Field) { if ($null -eq $Look.worn) { return '' }; return [string]$Look.worn.$Field }
# Everything a suit can change on its wearer.
function Numbers($Look) { return ((@('ac','touch','flatFooted','dexterity','speed','mobility','athletics','stealth','attack') | ForEach-Object { "$_=$($Look.$_)" }) -join ' ') + ' attacks=' + (Attacks $Look) }
# Each weapon with its own attack bonus.
function Attacks($Look) { return (@($Look.attacks | ForEach-Object { "$($_.weapon)=$($_.bonus)" }) -join ',') }
# Suits on one side of a trade: a merchant's table stacks what the party's bags keep apart.
function Pieces($List) { return [int](@($List) | Where-Object { $null -ne $_ } | ForEach-Object { [int]$_.count } | Measure-Object -Sum).Sum }
function Suits($Look) { return (@($Look.suits | ForEach-Object { "$($_.id):$($_.item)x$($_.count):$($_.worn):$($_.on)" } | Sort-Object) -join ',') }
# What there is of the suits on one side, whole: kinds and pieces.
function Stand($List, [string]$Wanted, [string]$What) { Same $Wanted (@(@($List) | Where-Object { $null -ne $_ } | ForEach-Object { "$(([string]$_.item -split ':')[-1])x$($_.count)" } | Sort-Object) -join ',') $What }
function Unmoved($R, [string]$What) {
    Same (Numbers $R.before) (Numbers $R.after) "$What, numbers"; Same (Suits $R.before) (Suits $R.after) "$What, suits"
    Same $R.before.money $R.after.money "$What, gold"; Same (Worn $R.before 'id') (Worn $R.after 'id') "$What, worn"
}
function Pictures($R, [int]$Count) { $s = @($R.shots); if ($s.Count -ne $Count -or @($s | Where-Object { (Get-KmcPlanField $_ 'error') -or [string]$_.sha256 -cnotmatch '^[0-9a-f]{64}$' -or [string]$_.file -cnotlike 'movement-visuals/barding-*.png' }).Count) { throw "$($s.Count) of $Count pictures." } }
# Put on or taken off, or refused, by one click on the mod's list, while the drawing covers the game's own slot and stash.
function Listed($R, [string]$Text, [string]$What) {
    if ($R.route -cne 'panel' -or $R.click.reached -ne $true) { throw "$What was not done by a player's clicks on the list." }
    if ($R.place.reached -ne $false) { throw "$What`: the game's own slot can be reached, so the list has no business there." }
    if (@($R.rows | Where-Object { [string]$_ -clike $Text }).Count -lt 1) { throw "$What`: the list says $($R.rows -join ' / ')." }
    Written $R $What
}
# A suit offered to be put on, with what it changes; where it was put on, the sheet has changed by just that much.
function Offered($R, [string]$Name, [string]$What) {
    Listed $R "$Name`: put on: *" $What
    $text = @($R.rows | Where-Object { [string]$_ -clike "$Name`: put on: *" })[0]; $said = @{ AC = 0; speed = 0; attack = 0 }
    if ($text -cmatch 'effect shown once worn') { throw "$What`: the list cannot tell what the suit does." }
    foreach ($m in [regex]::Matches($text, '(AC|speed|attack) ([+-]\d+)')) { $said[$m.Groups[1].Value] = [int]$m.Groups[2].Value }
    if ($said.AC -eq 0 -and $text -cnotmatch 'no AC gain|no change') { throw "$What`: a suit without a gain does not say so: $text." }
    if ($R.done -eq $true) { Same ([int]$R.after.ac - [int]$R.before.ac) $said.AC "$What, the announced armor class"; Same ([int]$R.after.speed - [int]$R.before.speed) $said.speed "$What, the announced speed"; Same ([int]$R.after.attack - [int]$R.before.attack) $said.attack "$What, the announced attack" }
}
# The sheet beside the page says what is true after the click, not what was true before it.
function Written($R, [string]$What) { foreach ($n in 'ac','touch','flatFooted','speed') { Same $R.after.$n (([string]$R.sheet.$n) -replace '\D', '') "$What, $n on the sheet" } }
# One suit for another: asked first, with both names, and nothing moves before the answer.
function Asked($R, [string]$Old, [string]$New) {
    Offered $R $New 'the exchange'; Pictures $R 3; Question $R $Old $New
}
function Question($R, [string]$Old, [string]$New) {
    if ($R.heldWhileAsked -ne $true -or $R.answer.reached -ne $true -or -not @($R.asked | Where-Object { [string]$_ -clike "*$New*$Old*" }).Count) { throw "The question was $($R.asked -join ' / ')." }
    # The numbers in the question: what the sheet says now, and what it says once the answer was yes.
    if (($R.asked -join ' ') -cnotmatch 'Armor Class (\d+) to (\d+), speed (\d+) to (\d+)\.') { throw "The question names no numbers: $($R.asked -join ' / ')." }
    $n = @($Matches[1], $Matches[2], $Matches[3], $Matches[4]); Same $R.before.ac $n[0] 'the armor class in the question'; Same $R.before.speed $n[2] 'the speed in the question'
    if ($R.done -eq $true) { Same $R.after.ac $n[1] 'the promised armor class'; Same $R.after.speed $n[3] 'the promised speed' }
}
function Traded($R, [int]$Price, [bool]$Bought) {
    $sign = $(if ($Bought) { -1 } else { 1 })
    Same $Price $R.price 'the price'; Same ($sign * $Price) $R.deal 'the deal'; Same ([long]$R.before.money + $sign * $Price) $R.after.money 'the gold'
    Same $R.before.money (([string]$R.shownMoney) -replace '\D', '') 'the gold the window shows before'; Same $R.after.money (([string]$R.shownMoneyAfter) -replace '\D', '') 'the gold the window shows after'
    $from, $to = $(if ($Bought) { 'stocked','suits' } else { 'suits','stocked' }); $kind = { param($list, $item) @($list | Where-Object { $_.item -ceq $item }) }
    $gone = @($R.before.$from | Where-Object { $_.id -eq $R.thing }); Same 1 $gone.Count 'the traded suit before'; $item = $gone[0].item
    Same ((Pieces (& $kind $R.before.$from $item)) - 1) (Pieces (& $kind $R.after.$from $item)) "suits left ($from)"; Same ((Pieces (& $kind $R.before.$to $item)) + 1) (Pieces (& $kind $R.after.$to $item)) "suits arrived ($to)"
    Same ((Pieces $R.before.suits) + (Pieces $R.before.stocked)) ((Pieces $R.after.suits) + (Pieces $R.after.stocked)) 'suits in all'
    # The very item goes over; only a table that has one of its kind already may take it into that stack.
    if (@($R.after.$from | Where-Object { $_.id -eq $R.thing }).Count -and $gone[0].count -eq 1) { throw 'The traded suit is still where it was.' }
    if ((Pieces (& $kind $R.before.$to $item)) -eq 0 -and @($R.after.$to | Where-Object { $_.id -eq $R.thing }).Count -ne 1) { throw 'Another suit than the chosen one arrived.' }
    Same ($sign * $Price) (([string](@($R.shownDeal) -join '')) -replace '[^\d-]', '') 'the deal the window shows'
    if ($R.trader.ownTable -ne $true -or $R.pick.reached -ne $true -or $R.button.reached -ne $true) { throw 'The trade was not made at that table by its own buttons.' }
    Pictures $R 1
}
# The same animal as it was: numbers, suit and the party's gold and suits.
function Kept($Was, $Is, [string]$What) {
    Same (Numbers $Was) (Numbers $Is) "$What, numbers"; Same $Was.money $Is.money "$What, gold"; Same (@($Was.armor) -join ',') (@($Is.armor) -join ',') "$What, armor bonus"
    Same (Worn $Was 'item') (Worn $Is 'item') "$What, worn"; Same (@($Was.training) -join ',') (@($Is.training) -join ',') "$What, training"
    foreach ($list in 'suits','stocked') { Same (@($Was.$list | ForEach-Object { "$($_.item)x$($_.count):$(Get-KmcPlanField $_ 'worn'):$(Get-KmcPlanField $_ 'on')" } | Sort-Object) -join ',') (@($Is.$list | ForEach-Object { "$($_.item)x$($_.count):$(Get-KmcPlanField $_ 'worn'):$(Get-KmcPlanField $_ 'on')" } | Sort-Object) -join ',') "$What, $list" }
}
function Assert-KmcBardingCold([string]$Producer, $Rows, $Steps) {
    $said = { param($id) (@($Steps | Where-Object { $_.id -ceq $id }))[0].result }
    if ($null -eq $Rows) { throw 'The loading run says nothing of the suit.' }
    $horse = (& $said 'horse-at-save').after; $bear = (& $said 'bear-at-save').after
    Kept $horse $Rows.'loaded-horse'.after 'the loaded Horse'; Kept $bear $Rows.'loaded-bear'.after 'the loaded Bear'
    # Nothing was earned or spent between the last trade and the save.
    foreach ($look in $horse, $bear) { Same (& $said $(if ($Producer -clike '*-savesold-*') { 'sell' } else { 'buy' })).after.money $look.money 'the gold at the save' }
    $names = @($Rows.PSObject.Properties.Name) -join ','
    if ($Producer -clike '*-savesold-*') { if ($names -cne 'loaded-horse,loaded-bear' -or $null -ne $Rows.'loaded-horse'.after.worn -or @($Rows.'loaded-horse'.after.suits).Count) { throw 'The sold suit is back, or more was done.' }; Stand $Rows.'loaded-horse'.after.stocked "${KmcLeatherSuit}x1" 'the table after the load'; return }
    if ($names -cne 'loaded-horse,loaded-bear,cold-off-horse,cold-wear-bear,cold-off-bear,cold-sell') { throw "The loading run did $names." }
    $w = $Rows.'loaded-horse'.after.worn; if ($null -eq $w -or $w.wielder -ne $true -or $w.listed -ne $true) { throw 'The loaded Horse does not wear its suit.' }
    foreach ($id in 'cold-off-horse','cold-wear-bear','cold-off-bear') { $r = $Rows.$id; Listed $r $(if ($id -clike '*wear*') { 'Leather Barding: put on: AC +2' } else { 'Leather Barding: worn, take off' }) $id; if ($r.done -ne $true) { throw "$id did not happen." }; Same $w.id $r.thing "$id, the suit"; Pictures $r 2; Same 1 @($r.after.suits).Count "$id, suits"; Same $horse.money $r.after.money "$id, gold" }
    Same (Numbers (& $said 'bare').after) (Numbers $Rows.'cold-off-horse'.after) 'the Horse without its suit'
    $on = $Rows.'cold-wear-bear'; Same ([int]$on.before.ac + 2) $on.after.ac 'the Bear''s armor class'; Same '2' (@($on.after.armor) -join ',') 'the Bear''s armor bonus'
    foreach ($n in 'touch','speed','mobility','athletics','stealth','attack','weapon') { Same $on.before.$n $on.after.$n "the Bear's $n" }; Same (Attacks $on.before) (Attacks $on.after) 'the Bear''s attacks'
    Same (Numbers $on.before) (Numbers $Rows.'cold-off-bear'.after) 'the Bear without the suit'
    Same $w.id $Rows.'cold-sell'.thing 'the sold suit'; Traded $Rows.'cold-sell' 10 $false; Same 0 @($Rows.'cold-sell'.after.suits).Count 'suits left'; Same $horse.money $Rows.'cold-sell'.before.money 'the gold before the last sale'
    # Everywhere the one suit there is, and it is the one the Horse wears.
    foreach ($look in @(@($horse, $horse.worn.id, 'at the save'), @($bear, $horse.worn.id, 'at the save, beside the Bear'), @($Rows.'loaded-horse'.after, $w.id, 'after the load'), @($Rows.'loaded-bear'.after, $w.id, 'after the load, beside the Bear'))) {
        Stand $look[0].stocked '' "the table $($look[2])"; Stand $look[0].suits "${KmcLeatherSuit}x1" "the bags $($look[2])"; Same $look[1] $look[0].suits[0].id "the suit $($look[2])"
    }
    Stand $Rows.'cold-sell'.after.stocked "${KmcLeatherSuit}x1" 'the table after the sale'
}
