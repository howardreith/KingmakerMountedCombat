# Barding, Sprint 02: the list of suits in the inventory (docs/missions/barding/SPRINT-02-OWNERSHIP.md). Offline: the plan and its reader on made-up runs, and the
# orders with the installed game's own classes, given late and given wrong. Not a game run: that is the plan barding-fitting itself.
$ErrorActionPreference = 'Stop'; Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'runtime/CavalierPlan.ps1')
. (Join-Path $PSScriptRoot 'runtime/BardingModel.ps1')

Assert-KmcCavalierPlanDocument (ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-fitting.json"))); Pass 'barding-fitting is accepted as written'
foreach ($bad in @(@('a cancelled exchange that is not a refusal', 'nobody asks', { param($s) $s.PSObject.Properties.Remove('refuse') }), @('another answer', 'nobody asks', { param($s) $s.answer = 'maybe' }),
    @('a question before a purchase', 'nobody asks', { param($s) $s.act = 'buy'; $s.PSObject.Properties.Remove('refuse') }))) {
    $plan = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-fitting.json")); & $bad[2] (@($plan.steps | Where-Object { $_.id -ceq 'keep' })[0])
    $said = $null; try { Assert-KmcCavalierPlanDocument $plan } catch { $said = $_.Exception.Message }
    if ([string]$said -cnotlike "*$($bad[1])*") { throw "FAIL $($bad[0]): $said" }; Pass "refused: $($bad[0])"
}

function Page([string]$What, [string]$On, $Rows) {
    $rows = @($Rows); $suits = @($rows | Where-Object { $_ -clike '*Barding: *' }).Count
    return @{ what = $What; portrait = $true; on = $On; shown = $(if ($rows.Count) { $On } else { $null }); lists = [int]($rows.Count -gt 0); buttons = $rows.Count; pictures = $suits; openers = 0; rows = $rows }
}
New-World; $w.training.Horse = @('None','Light','Medium')
$steps = @((Act 'stock-one' 'Horse' 'stock' $L), (Act 'stock-plate' 'Horse' 'stock' $B), (Act 'buy-leather' 'Horse' 'buy' $L), (Act 'buy-plate' 'Horse' 'buy' $B), (Act 'wear' 'Horse' 'wear' $L), (Act 'keep' 'Horse' 'wear' $B 'no'), (Act 'late' 'Horse' 'wear' $B 'late'), (Act 'closing' 'Horse' 'wear' $B 'closing'), (Act 'swap' 'Horse' 'wear' $B))
$look = Act 'pages' 'Horse' 'look' $L; $own = @('Barding', 'Breastplate Barding: worn, take off', 'Leather Barding: put on: AC -4, speed +15, armor checks +4'); $again = 'Leather Barding: put on: AC -4, speed +15, armor checks +4'
$first = @($own[0], $own[1]) + @(1..6 | ForEach-Object { $again }) + 'More suits (1/2)'
$look.result.act = 'pages'; $look.result += @{ seen = @((Page 'rider0' 'Man' @()), (Page 'animal0' 'Horse' $own), (Page 'rider0-again' 'Man' @()), (Page 'animal0-again' 'Horse' $own), (Page 'rider1' 'Man' @()), (Page 'animal1' 'Horse' $own), (Page 'rider1-again' 'Man' @()), (Page 'animal1-again' 'Horse' $own), (Page 'long' 'Horse' $first), (Page 'turned' 'Horse' @('Barding', $again, $again, $again, 'More suits (2/2)')), (Page 'small' 'Horse' $first))
    tooltip = @('Breastplate Barding', 'Medium armor'); next = @{ reached = $true }; shots = Shots 'pages' 3 }
$steps += @($look, (Act 'young' 'Dog' 'wear' $L), (Act 'horse-still' 'Horse' 'look'), (Act 'young-off' 'Dog' 'off'), (Act 'off' 'Horse' 'off'))
$units = @{ rider = @{ id = 'Man' }; riderMount = @{ id = 'Horse' }; secondMount = @{ id = 'Dog' } }; $run0 = @{ units = $units; steps = $steps }
# One piece's number wherever it stands, as if another piece had been there.
function Renumber($Of, $From, $To) {
    foreach ($p in @($Of.PSObject.Properties)) {
        if ($p.Name -cin 'id','thing','wornRow','slotShows' -or ($p.Name -ceq 'slot' -and $p.Value -isnot [Management.Automation.PSCustomObject])) { if ([string]$p.Value -ceq [string]$From) { $p.Value = $To } }
        else { foreach ($part in @($p.Value)) { if ($part -is [Management.Automation.PSCustomObject]) { Renumber $part $From $To } } }
    }
}
function Set-Riding([bool]$On, $Step) { foreach ($k in $Step.result.before, $Step.result.after) { $k.mounted = $On }; return $Step }
function Seen([string]$What) { return @((Row 'pages').seen | Where-Object { $_.what -ceq $What })[0] }
Test-Plan 'barding-fitting' $run0 'a sound run' ''
Test-Plan 'barding-fitting' $run0 'a first suit nobody clicked on' 'was not done by a player' { (Row 'wear').click.reached = $false }
Test-Plan 'barding-fitting' $run0 'a first suit without its pictures' 'pictures' { (Row 'wear').shots = @() }
Test-Plan 'barding-fitting' $run0 'a second breastplate laid out unasked' 'stock-plate, the merchant' { $on = $false; foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'stock-plate' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($on) { $k.stocked = @($k.stocked) + @([pscustomobject]@{ item = "Suit:$B"; id = 97; count = 1; marks = @() }) } } } }
Test-Plan 'barding-fitting' $run0 'gold from nowhere while a suit is laid out' 'the plan''s gold' { $on = $false; foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'stock-plate' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($on) { $k.money += 50 } }; foreach ($shown in 'shownMoney','shownMoneyAfter') { if ($on -and $s.result.PSObject.Properties[$shown]) { $s.result.$shown = [string]([int]$s.result.$shown + 50) } } } }
Test-Plan 'barding-fitting' $run0 'a second suit with a purchase' 'suits in all' { $on = $false; foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'buy-plate' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($on) { $k.suits = @($k.suits) + @([pscustomobject]@{ item = "Suit:$L"; id = 98; worn = $false; count = 1; on = $null; onLives = $null; marks = @() }) } } } }
Test-Plan 'barding-fitting' $run0 'the leather suit gone with the next purchase' 'suits in all' { $on = $false; foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'buy-plate' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($on) { $k.suits = @($k.suits | Where-Object { $_.item -cnotlike "*:$L" }) } } } }
Test-Plan 'barding-fitting' $run0 'a merchant''s other suit exchanged during a purchase' 'the other stocked, piece by piece' { $was = (Row 'buy-plate').thing; $on = $false; foreach ($s in $run.steps) { if ($on) { Renumber $s.result $was 95 }; if ($s.id -ceq 'buy-leather') { Renumber $s.result.after $was 95; $on = $true } } }
Test-Plan 'barding-fitting' $run0 'a cancelled exchange that happened' 'the cancelled exchange' { $k = Row 'keep'; $k.after = Copy-Deep (Row 'swap').after; $k.sheet = Copy-Deep (Row 'swap').sheet }
Test-Plan 'barding-fitting' $run0 'a suit taken off before the answer' 'The question was' { (Row 'keep').heldWhileAsked = $false }
Test-Plan 'barding-fitting' $run0 'a question without the suit given up' 'The question was' { (Row 'swap').asked = @('Put Breastplate Barding on?') }
Test-Plan 'barding-fitting' $run0 'a promise the exchange does not keep' 'the promised speed' { (Row 'swap').asked = @((Row 'swap').asked | ForEach-Object { $_ -replace 'to 35', 'to 40' }) }
Test-Plan 'barding-fitting' $run0 'a row that promises too much' 'the announced armor class' { (Row 'swap').rows = @('Barding', 'Leather Barding: worn, take off', 'Breastplate Barding: put on: AC +6, speed -15, armor checks -4') }
Test-Plan 'barding-fitting' $run0 'a row that cannot tell' 'cannot tell' { (Row 'swap').rows = @('Barding', 'Leather Barding: worn, take off', 'Breastplate Barding: put on: effect shown once worn') }
Test-Plan 'barding-fitting' $run0 'an answer nobody could click' 'The question was' { (Row 'swap').answer.reached = $false }
Test-Plan 'barding-fitting' $run0 'the old suit lost' 'the pieces (suits)' { (Row 'swap').after.suits = @((Row 'swap').after.suits | Where-Object { $_.worn }) }
Test-Plan 'barding-fitting' $run0 'a list on the rider''s page' 'has a list' { (Seen 'rider1').lists = 1 }
Test-Plan 'barding-fitting' $run0 'a list on the rider''s page the second time' 'has a list' { (Seen 'rider1-again').lists = 1 }
Test-Plan 'barding-fitting' $run0 'a portrait the row does not have' 'The row of portraits lacks' { (Seen 'animal0-again').portrait = $false }
Test-Plan 'barding-fitting' $run0 'a page left out' 'the pages looked at' { (Row 'pages').seen = @((Row 'pages').seen | Where-Object { $_.what -cne 'rider1-again' }) }
Test-Plan 'barding-fitting' $run0 'a late answer that counts' 'the answer (late)' { $k = Row 'late'; $k.after = Copy-Deep (Row 'swap').after; $k.sheet = Copy-Deep (Row 'swap').sheet }
Test-Plan 'barding-fitting' $run0 'a question that promises something else' 'The question was' { $q = Row 'swap'; $q.asked = @($q.asked | ForEach-Object { ([string]$_).Replace("Leather Barding goes back to your inventory.", "Leather Barding will be destroyed.") }) }
Test-Plan 'barding-fitting' $run0 'a question with a word more' 'The question was' { $q = Row 'swap'; $q.asked = @($q.asked | ForEach-Object { ([string]$_).Replace("`nArmor Class", "`nYou lose your saddle.`nArmor Class") }) }
Test-Plan 'barding-fitting' $run0 'a question about another animal' 'The question was' { $q = Row 'swap'; $q.asked = @($q.asked | ForEach-Object { ([string]$_).Replace("on Horse instead", "on Bear instead") }) }
Test-Plan 'barding-fitting' $run0 'an answer behind a closing window that counts' 'the answer (closing)' { $k = Row 'closing'; $k.after = Copy-Deep (Row 'swap').after; $k.sheet = Copy-Deep (Row 'swap').sheet }
Test-Plan 'barding-fitting' $run0 'a window that did not close' 'was not closing' { (Row 'closing').closing.window = $true }
Test-Plan 'barding-fitting' $run0 'a list behind a closed window' 'outlived it' { (Row 'closing').shownThen.list = @('Barding') }
Test-Plan 'barding-fitting' $run0 'a list that is not there again after the late answer' 'late, the list afterwards' { (Row 'late').shownThen.list = $null }
Test-Plan 'barding-fitting' $run0 'leather gone between two steps' 'between' { $r = Row 'off'; foreach ($k in $r.before, $r.after) { $k.suits = @($k.suits | Where-Object { $_.item -cnotlike "*:$L" }) } }
Test-Plan 'barding-fitting' $run0 'a list of the party''s armor left out' 'does not say what the party has' { (Row 'horse-still').after.PSObject.Properties.Remove('armors') }
Test-Plan 'barding-fitting' $run0 'an armor bonus twice after a cancelled exchange' 'the armor bonus' { (Row 'keep').after.armor = @(1, 1) }
Test-Plan 'barding-fitting' $run0 'a suit that belongs to nobody after a cancelled exchange' 'how it is worn' { (Row 'keep').after.worn.wielder = $false }
Test-Plan 'barding-fitting' $run0 'a Bear in place of the young animal' 'the animal' { foreach ($id in 'young', 'young-off') { foreach ($k in (Row $id).before, (Row $id).after) { $k.unit = 'Bear'; foreach ($x in $k.suits) { if ($x.on -ceq 'Dog') { $x.on = 'Bear' } } } } }
Test-Plan 'barding-fitting' $run0 'a young animal with a rider' 'rides the young animal' { (Row 'young').after.mounted = $true }
Test-Plan 'barding-fitting' $run0 'a young animal without a portrait' 'the row of portraits' { (Row 'young').portrait = $false }
Test-Plan 'barding-fitting' $run0 'a third suit from nowhere' 'horse-still, looking, suits' { $new = @{ item = "Suit:$L"; id = 98; worn = $false; count = 1; on = $null; onLives = $null; marks = @() }; $on = $false; foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { if ($on) { $k.suits = @($k.suits) + (Copy-Deep $new) }; if ($s.id -ceq 'horse-still') { $on = $true } } } }
Test-Plan 'barding-fitting' $run0 'a merchant''s suit gone while putting on' 'the merchant and the gold' { foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'keep' -and [object]::ReferenceEquals($k, $s.result.after)) { return }; $k.stocked = @($k.stocked) + @{ item = 'Suit:0'; id = 97; count = 1; marks = @() } } } }
Test-Plan 'barding-fitting' $run0 'an armor bonus twice from before a refusal on' 'the armor bonus' { foreach ($k in (Row 'late').before, (Row 'late').after) { $k.armor = @(2, 2) } }
Test-Plan 'barding-fitting' $run0 'a suit on somebody who is gone after a cancelled exchange' 'somebody who is gone' { foreach ($x in (Row 'keep').after.suits) { if ($x.on) { $x.onLives = $false } } }
Test-Plan 'barding-fitting' $run0 'a closing window behind which another one is selected' 'whom the game shows' { (Row 'closing').closing.current = 'Man' }
Test-Plan 'barding-fitting' $run0 'the Dog''s page in place of the Horse''s' 'whose page animal1 is' { $p = Seen 'animal1'; $p.on = 'Dog'; $p.shown = 'Dog' }
Test-Plan 'barding-fitting' $run0 'a young animal ridden before its suit comes off' 'rides the young animal' { (Row 'young-off').before.mounted = $true }
Test-Plan 'barding-fitting' $run0 'a last click that reached nothing' 'was not done by a player' { (Row 'off').click.reached = $false }
Test-Plan 'barding-fitting' $run0 'a list that still names the old suit' 'the list afterwards' { (Row 'swap').shownThen.list = (Row 'keep').shownThen.list }
Test-Plan 'barding-fitting' $run0 'a sheet left behind at the end' 'ac on the sheet' { (Row 'off').sheet.ac = (Row 'off').before.ac }
Test-Plan 'barding-fitting' $run0 'a suit that did not come back at the end' 'not back in the bags' { (Row 'off').returned = $false }
Test-Plan 'barding-fitting' $run0 'no suit left at the end' 'the pieces (suits)' { (Row 'off').after.suits = @() }
Test-Plan 'barding-fitting' $run0 'another suit in place of the leather one' 'the pieces (suits)' { @((Row 'swap').after.suits | Where-Object { -not $_.worn })[0].id = 99 }
Test-Plan 'barding-fitting' $run0 'the suit on somebody else' 'where Suit' { @((Row 'young').after.suits | Where-Object { $_.on -ceq 'Dog' })[0].on = 'Bear' }
Test-Plan 'barding-fitting' $run0 'an armor bonus that is there twice' 'the armor bonus' { (Row 'swap').after.armor = @(6, 2) }
Test-Plan 'barding-fitting' $run0 'the rider''s own armor gone' 'the pieces (armors)' { (Row 'swap').after.armors = @() }
Test-Plan 'barding-fitting' $run0 'two lists after the window was opened again' 'has 2 lists' { (Seen 'animal1').lists = 2 }
Test-Plan 'barding-fitting' $run0 'a stale row' 'visit 1' { (Seen 'animal1').rows = @('Barding', 'Leather Barding: put on: AC +2', 'Breastplate Barding: put on: AC +6, speed -15, armor checks -4') }
Test-Plan 'barding-fitting' $run0 'a row without its picture' 'pictures' { (Seen 'animal0').pictures = 1 }
Test-Plan 'barding-fitting' $run0 'an empty tooltip' 'The tooltip says' { (Row 'pages').tooltip = @() }
Test-Plan 'barding-fitting' $run0 'a page that does not turn' 'the second page' { (Seen 'turned').buttons = 9 }
Test-Plan 'barding-fitting' $run0 'a suit left over from the long list' 'suits' { (Row 'pages').after.suits = @((Row 'pages').after.suits) + @((Row 'pages').after.suits)[0] }
Test-Plan 'barding-fitting' $run0 'a small interface with fewer rows' 'the small interface' { (Seen 'small').rows = @('Barding') }
Test-Plan 'barding-fitting' $run0 'the young animal''s suit on the Horse as well' 'the Horse beside it' { (Row 'horse-still').after.ac += 2 }

# ---- beside a mod that uncovers the page
$beside = ConvertFrom-Json -InputObject ([IO.File]::ReadAllText("$plans/barding-beside.json")); Assert-KmcCavalierPlanDocument $beside; Pass 'barding-beside is accepted as written'
(@($beside.steps | Where-Object { $_.id -ceq 'off' })[0]).by = 'drag'; $said = $null; try { Assert-KmcCavalierPlanDocument $beside } catch { $said = $_.Exception.Message }
if ([string]$said -cnotlike '*an unknown way*') { throw "FAIL a suit drawn off: $said" }; Pass 'refused: a suit drawn off'
New-World; $w.training.Horse = @('None','Light')
$run1 = @{ units = $units; steps = @((Act 'stock' 'Horse' 'stock' $L), (Act 'buy' 'Horse' 'buy' $L), (Act 'ordinary' 'Horse' 'ordinary' $O), (Act 'bare' 'Horse' 'look'), (Act 'wear-ordinary' 'Horse' 'wear' $O '' 'slot'), (Act 'keep' 'Horse' 'wear' $L 'no' 'list'), (Act 'locked' 'Horse' 'wear' $L 'locked' 'list'), (Act 'late' 'Horse' 'wear' $L 'late' 'list'), (Act 'swap' 'Horse' 'wear' $L '' 'list'),
    (Act 'return' 'Horse' 'wear' $O '' 'slot'), (Act 'not-ours' 'Horse' 'off' '' '' 'list'), (Act 'ordinary-off' 'Horse' 'off' '' '' 'slot'), (Act 'drag' 'Horse' 'wear' $L '' 'drag'), $(Set-Riding $true (Act 'ridden' 'Horse' 'look')), (Act 'off' 'Horse' 'off' '' '' 'slot')) }
# The other mod lets the Horse wear what it is not trained for, and takes the check penalty from its attacks.
$w.lax = $true; $run1.steps += @((Act 'stock-plate' 'Horse' 'stock' $B), (Act 'buy-plate' 'Horse' 'buy' $B), (Act 'plate' 'Horse' 'wear' $B '' 'slot')); $w.training.Horse = @('None','Light','Medium'); $w.ranks.Horse = 1; $run1.steps += @((Act 'learned' 'Horse' 'look'), (Act 'plate-off' 'Horse' 'off' '' '' 'slot'))
# Its weapons by their full names, and one full attack in the breastplate before the lesson and one after it: a stranger's blow in between belongs to no full attack.
$arms = @{ Bite = 'Bite1d4:35dfad6517f401145af54111be04d6cf'; Hoof = 'Hoof1d4:b0e472a49ff2a294f93faa3ab757a4a5' }
foreach ($s in $run1.steps) { foreach ($k in $s.result.before, $s.result.after) { foreach ($a in @($k.attacks)) { if ($arms.ContainsKey([string]$a.weapon)) { $a.weapon = $arms[[string]$a.weapon] } } } }
$run1.events = @(); $n = 0
foreach ($h in @(@('hit-raw', 'plate'), @('hit-taught', 'learned'))) {
    $now = @($run1.steps | Where-Object { $_.id -ceq $h[1] })[0].result.after
    $run1.steps = @($run1.steps | ForEach-Object { $_; if ($_.id -ceq $h[1]) { @{ id = $h[0]; do = 'attack'; result = @{ before = Copy-Deep $now; after = Copy-Deep $now } } } })
    foreach ($a in $now.attacks) {
        $n += 2; $run1.events += @{ step = $h[0]; k = 'attack'; id = $n; parent = 0; by = 'riderMount'; to = 't-foe'; weapon = $a.weapon; full = $true; order = $h[0].Length }
        $run1.events += @{ step = $h[0]; k = 'roll'; id = $n + 1; parent = $n; by = 'riderMount'; to = 't-foe'; bonus = $a.bonus; modifiers = @(@{ v = -1; d = 'Size'; s = $null }) + @(if ($h[1] -ceq 'plate') { @{ v = -4; d = 'None'; s = "Suit:$B" } }) }
    }
}
Test-Plan 'barding-beside' $run1 'a sound run' ''
Test-Plan 'barding-beside' $run1 'a Horse whose weapons nobody wrote down' 'the Horse''s weapons' { foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { $k.attacks = @() } } }
Test-Plan 'barding-beside' $run1 'a Horse with one hoof throughout' 'the Horse''s weapons' { foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { $k.attacks = @($k.attacks | Select-Object -First 2) } } }
Test-Plan 'barding-beside' $run1 'a full attack without a hoof' 'no full attack' { $run.events = @($run.events | Where-Object { $_.id -notin 6, 7 }) }
Test-Plan 'barding-beside' $run1 'a full attack with the bite twice' 'the weapons of one full attack' { @($run.events | Where-Object { $_.id -eq 4 })[0].weapon = $arms.Bite }
Test-Plan 'barding-beside' $run1 'a hoof that strikes without the penalty' 'the roll of Hoof' { @($run.events | Where-Object { $_.id -eq 5 })[0].bonus += 4 }
Test-Plan 'barding-beside' $run1 'a penalty that counts twice in the roll' 'penalties in the roll' { $x = @($run.events | Where-Object { $_.id -eq 5 })[0]; $x.modifiers = @($x.modifiers) + @([pscustomobject]@{ v = -4; d = 'None'; s = "Suit:$B" }) }
Test-Plan 'barding-beside' $run1 'a penalty that comes from something else' 'penalties in the roll' { @(@($run.events | Where-Object { $_.id -eq 5 })[0].modifiers | Where-Object { $_.v -eq -4 })[0].s = 'Fatigued:1' }
Test-Plan 'barding-beside' $run1 'a breastplate that costs the roll five' 'what the breastplate does' { @(@($run.events | Where-Object { $_.id -eq 5 })[0].modifiers | Where-Object { $_.v -eq -4 })[0].v = -5 }
Test-Plan 'barding-beside' $run1 'a Horse with one hoof while it wears leather' 'in leather' { foreach ($k in (Row 'drag').after, (Row 'ridden').before, (Row 'ridden').after, (Row 'off').before) { $k.attacks = @($k.attacks | Select-Object -First 2) } }
Test-Plan 'barding-beside' $run1 'leather that costs the Horse its attacks' 'in leather, the attacks' { foreach ($k in (Row 'drag').after, (Row 'ridden').before, (Row 'ridden').after, (Row 'off').before) { foreach ($a in $k.attacks) { $a.bonus -= 1 } } }
Test-Plan 'barding-beside' $run1 'a penalty in the roll after the feat' 'penalties in the roll' { $x = @($run.events | Where-Object { $_.id -eq 9 })[0]; $x.modifiers = @($x.modifiers) + @([pscustomobject]@{ v = -4; d = 'None'; s = "Suit:$B" }) }
Test-Plan 'barding-beside' $run1 'a second suit that came with the ordinary armor' 'ordinary, the party''s suits' { $on = $false; foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'ordinary' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($on) { $k.suits = @($k.suits) + @([pscustomobject]@{ item = "Suit:$L"; id = 98; worn = $false; count = 1; on = $null; onLives = $null; marks = @() }) } } } }
Test-Plan 'barding-beside' $run1 'two ordinary armors for one' 'ordinary, other armor' { $on = $false; foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'ordinary' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($on) { $k.armors = @($k.armors) + @([pscustomobject]@{ item = "Armor:$O"; id = 96; worn = $false; count = 1; on = $null; onLives = $null; marks = @() }) } } } }
Test-Plan 'barding-beside' $run1 'the rider''s armor gone with the purchase' 'buy, other armor' { $on = $false; foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'buy' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($on) { $k.armors = @($k.armors | Where-Object { $_.id -ne 77 }) } } } }
Test-Plan 'barding-beside' $run1 'gold gone with the ordinary armor' 'ordinary, the merchant and the gold' { $on = $false; foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { if ($s.id -ceq 'ordinary' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $true }; if ($s.id -ceq 'stock-plate' -and [object]::ReferenceEquals($k, $s.result.after)) { $on = $false }; if ($on) { $k.money -= 10 } } } }
Test-Plan 'barding-beside' $run1 'a locked list that still offers the exchange' 'locked, the list afterwards' { (Row 'locked').shownThen.list = (Row 'keep').shownThen.list }
Test-Plan 'barding-beside' $run1 'a list over the page without its way back' 'the list afterwards' { $s = Row 'keep'; $s.shownThen.list = @('Barding') + @($s.shownThen.list | Select-Object -Skip 1) }
Test-Plan 'barding-beside' $run1 'a purchase under another name' 'buy, what it does' { (Row 'buy').act = 'Buy' }
Test-Plan 'barding-beside' $run1 'an ordinary armor laid out under another name' 'ordinary, what it does' { (Row 'ordinary').act = 'wear' }
Test-Plan 'barding-beside' $run1 'a locked list nobody looked at' 'locked, the list afterwards' { (Row 'locked').shownThen.list = $null }
Test-Plan 'barding-beside' $run1 'a dismount that costs the Horse its speed' 'after the ride, numbers' { (Row 'off').before.speed -= 10 }
Test-Plan 'barding-beside' $run1 'a Horse nobody rode' 'the ridden Horse' { (Row 'ridden').after.mounted = $false }
Test-Plan 'barding-beside' $run1 'a suit that slows the ridden Horse' 'the ridden Horse, numbers' { foreach ($k in (Row 'ridden').before, (Row 'ridden').after) { $k.speed -= 10 } }
Test-Plan 'barding-beside' $run1 'a slot that shows the old armor after an exchange' 'the game''s own slot' { (Row 'swap').slotShows = (Row 'wear-ordinary').slotShows }
Test-Plan 'barding-beside' $run1 'a list that stays over the page' 'open and close' { (Row 'swap').closed = $false }
Test-Plan 'barding-beside' $run1 'a cancelled exchange that happened' 'the cancelled exchange' { $k = Row 'keep'; $s = Copy-Deep (Row 'swap'); $k.after = $s.after; $k.sheet = $s.sheet; $k.slotShows = $s.slotShows; $k.shownThen = $s.shownThen }
Test-Plan 'barding-beside' $run1 'a question that does not name the armor' 'The question was' { (Row 'swap').asked = @('Put Leather Barding on Horse?') }
Test-Plan 'barding-beside' $run1 'the ordinary armor lost in the exchange' 'the pieces (armors)' { (Row 'swap').after.armors = @((Row 'swap').after.armors | Where-Object { $_.id -eq 77 }) }
Test-Plan 'barding-beside' $run1 'ordinary armor the list takes off' 'the refusal' { $n = Row 'not-ours'; $n.after = Copy-Deep (Row 'ordinary-off').after; $n.sheet = Copy-Deep (Row 'ordinary-off').sheet; $n.slotShows = $null; $n.shownThen = Copy-Deep (Row 'ordinary-off').shownThen; $n.shownThen.wornRow = ''; $n.shownThen.list = @('Back to the equipment', 'Leather Barding: worn, take off') }
Test-Plan 'barding-beside' $run1 'a drawn suit that leaves its bonus' 'the bare Horse' { Truly (Row 'off') 'ac' 20 }
Test-Plan 'barding-beside' $run1 'a second piece out of nothing' 'count of' { @((Row 'off').after.suits)[0].count = 2 }
Test-Plan 'barding-beside' $run1 'another piece at the end' 'the pieces (suits)' { @((Row 'off').after.suits)[0].id = 99 }
Test-Plan 'barding-beside' $run1 'a lock the list released' 'the locks of the slots' { (Row 'locked').locksAfter = @('Belt=0', 'Armor=0', 'Head=1') }
Test-Plan 'barding-beside' $run1 'a belt the list unlocked' 'the locks of the slots' { (Row 'keep').locks = @('Belt=1', 'Armor=0', 'Head=1') }
Test-Plan 'barding-beside' $run1 'an untrained breastplate that costs nothing' 'untrained, attack' { (Row 'plate').after.attack += 4 }
Test-Plan 'barding-beside' $run1 'a penalty the hooves do not feel' 'untrained, the attacks' { (Row 'plate').after.attacks[1].bonus += 4 }
Test-Plan 'barding-beside' $run1 'the penalty that stays after the feat' 'trained, the attacks' { foreach ($k in (Row 'learned').before, (Row 'learned').after, (Row 'plate-off').before) { $k.attack -= 4; foreach ($a in $k.attacks) { $a.bonus -= 4 } }; foreach ($x in $run.events) { if ($x.step -ceq 'hit-taught' -and $x.k -ceq 'roll') { $x.bonus -= 4 } } }
Test-Plan 'barding-beside' $run1 'a feat that teaches nothing' 'with the feat, training' { (Row 'learned').after.training = @('None','Light') }
Test-Plan 'barding-beside' $run1 'armor counted twice after the lesson' 'the armor bonus' { foreach ($k in (Row 'learned').before, (Row 'learned').after) { $k.armor = @(6, 6) } }
Test-Plan 'barding-beside' $run1 'a list that lags behind the slot' 'the list beside the slot' { (Row 'swap').shownThen.wornRow = (Row 'wear-ordinary').slotShows }
Test-Plan 'barding-beside' $run1 'a slot that lags behind the list' 'the game''s own slot' { (Row 'swap').shownThen.slot = (Row 'wear-ordinary').slotShows }
Test-Plan 'barding-beside' $run1 'a slot that is wrong after the late answer' 'the game''s own slot' { (Row 'late').slotShows = (Row 'swap').slotShows }
Test-Plan 'barding-beside' $run1 'a slot out of reach after the late answer' 'could not be reached' { (Row 'late').slotReached = $false }
# What the loaded companion holds, for the runner's last check: beside Call of the Wild one feature of that mod more, exactly once, and alone nothing more.
$cotw = @{ fact = 'CavalierMountSelection'; feature = 'ShareFavoredEnemyPet'; featureGuid = 'cd7b831693c0f3947b019321c0510915'; claimsPet = $true; claimCount = 1; petHolds = $true; petRank = 1; petSource = $null; petEarns = $false; nativeGrants = $false }
# A cavalier's mount holds the bond's light armor training after every load, whether its save already had it or not.
$light = @{} + $cotw; $light.feature = 'LightArmorProficiency'; $light.featureGuid = '6d3728d4e9c9898458fe5e9532951132'
function Loaded([string]$What, [string]$Id, [bool]$Fits, [object[]]$Rows, [scriptblock]$Change = { }, [object[]]$Saved = @()) {
    $order = 'fact','feature','featureGuid','claimsPet','claimCount','petHolds','petRank','petSource','petEarns','nativeGrants'; $list = @(foreach ($r in $Rows) { $o = [ordered]@{}; foreach ($k in $order) { $o[$k] = $r[$k] }; & $Change $o; $o })
    $made = ConvertFrom-Json (ConvertTo-Json -Depth 6 -InputObject @{ r = @(foreach ($r in $Saved) { $o = [ordered]@{}; foreach ($k in $order) { $o[$k] = $r[$k] }; $o }) }); $got = ConvertFrom-Json (ConvertTo-Json -Depth 6 -InputObject @{ r = $list })
    if ((Test-KmcLoadedBenefits $Id $made.r $got.r) -ne $Fits) { throw "FAIL loaded companion: $What" }; Pass "loaded companion: $What"
}
Loaded 'the other mod''s one feature' 'cav08-plan-barding-beside-04' $true @($light, $cotw)
Loaded 'the other mod''s feature and no training' 'cav08-plan-barding-beside-04' $false @(,$cotw)
Loaded 'none beside the other mod' 'cav08-plan-barding-beside-04' $false @(,$light)
Loaded 'that feature twice' 'cav08-plan-barding-beside-04' $false @($light, $cotw, $cotw)
Loaded 'two claims to it' 'cav08-plan-barding-beside-04' $false @($light, $cotw) { param($o) if ($o.feature -ceq 'ShareFavoredEnemyPet') { $o.claimCount = 2 } }
Loaded 'a claim the companion does not hold' 'cav08-plan-barding-beside-04' $false @($light, $cotw) { param($o) if ($o.feature -ceq 'ShareFavoredEnemyPet') { $o.petHolds = $false } }
Loaded 'the training a save of an older release receives' 'cav08-plan-barding-fitting-04' $true @(,$light)
Loaded 'no training after the load' 'cav08-plan-barding-fitting-04' $false @()
Loaded 'the training twice' 'cav08-plan-barding-fitting-04' $false @($light, $light)
Loaded 'the training twice where the save had it' 'cav08-plan-barding-fitting-04' $false @($light, $light) { } @(,$light)
Loaded 'two claims to the training' 'cav08-plan-barding-fitting-04' $false @(,$light) { param($o) $o.claimCount = 2 }
Loaded 'the training a save already had' 'cav08-plan-barding-fitting-04' $true @(,$light) { } @(,$light)
Loaded 'the training a save had, lost by the load' 'cav08-plan-barding-fitting-04' $false @() { } @(,$light)
Loaded 'the feature without the other mod' 'cav08-plan-barding-fitting-04' $false @($light, $cotw)
Test-Plan 'barding-beside' $run1 'a list still there after the late answer' 'still over the page' { (Row 'late').shownThen.list = @('Barding') }
Test-Plan 'barding-beside' $run1 'the ordinary armor gone from the drag on' 'between' { foreach ($id in 'drag', 'off') { foreach ($k in (Row $id).before, (Row $id).after) { $k.armors = @($k.armors | Where-Object { $_.id -eq 77 }) } } }
Test-Plan 'barding-beside' $run1 'an armor bonus twice after the lock' 'the armor bonus' { (Row 'locked').after.armor = @(2, 2) }
Test-Plan 'barding-beside' $run1 'the rider''s armor gone from a look on' 'bare, looking, other armor' { $on = $false; foreach ($s in $run.steps) { foreach ($k in $s.result.before, $s.result.after) { if ($on) { $k.armors = @($k.armors | Where-Object { $_.id -ne 77 }) }; if ($s.id -ceq 'bare') { $on = $true } } } }
Test-Plan 'barding-beside' $run1 'a list that still names the ordinary armor' 'swap, the list afterwards' { (Row 'swap').shownThen.list = (Row 'keep').shownThen.list }
Test-Plan 'barding-beside' $run1 'a double click in place of the drag' 'the gesture' { (Row 'drag').gesture = 'double click' }
Test-Plan 'barding-beside' $run1 'a drag of nothing' 'held nothing' { (Row 'drag').drawn = $false }
Test-Plan 'barding-beside' $run1 'a covered slot' 'could not be reached' { (Row 'wear-ordinary').place.reached = $false }

& powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'Test-MountedInteractionBehavior.ps1') -Scenario Barding | Select-Object -Last 2
if ($LASTEXITCODE -ne 0) { throw 'The orders failed.' }
Write-Output "Barding fitting: $($script:passed) checks passed."
