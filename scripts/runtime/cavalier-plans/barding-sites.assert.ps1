param($Run)
# The three places of the named suits (BardingFinds.cs, BardingSites.cs), entered by the game's own test starts and with their enemies put out of the game (RuntimeAutomationHost.BardingSites.cs).
# What it proves is the container: which one, what lies in it, how it opens, who takes it, and that no second suit ever comes. The road there and the fights are no part of it.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Got([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$fort = @{ suit = '9f02805c56462ebf2ee3a783439e6c66'; name = 'Stagrunner'; list = '666567493e164a441abe48a38f06957b'; area = '083fa331576e43047b3159d32c3474e5'; box = 'ef1ca02a-1fc3-4a2c-a3c6-b5197e038469'; place = "the Stag Lord's Fort"; locks = 'DisableDeviceRestriction 22' }
$hodag = @{ suit = '9b5900e0cc020332de6430ac46ee0509'; name = 'Cartguard'; list = 'da9b19f85f722ea41bf67489b01c35ed'; area = 'b73e04776eac5e7499b1dbfd1690f4cd'; box = '9dc89475-b413-4bde-8811-651e7fe8e32c'; place = "the Hodag's lair"; locks = '' }
$armag = @{ suit = 'df4f8d2cd280e075d5b3c6e307d66731'; name = 'The Last Outrider'; list = '2d63e87d70f79884ab344b2487ff511a'; area = 'f0e41714d8f2bc14bb604bc0d4cfe40d'; box = '904f4210-574a-44b1-8dbf-4e62b13c886f'; place = "Armag's Tomb"; locks = 'DisableDeviceRestriction 33' }
$fresh = 'empty','take-outrider','take-cloak' # the first opening on foot of a visit
$cloak = '4aea6773c1da01c42bd382c1b7c384bc'; $cure = 'd52566ae8cbe8dc4dae977ef51c27d91'; $heroism = '42f01c3ad12d4f84c93f89e165384780'; $all = @($fort.suit, $hodag.suit, $armag.suit)
# The tomb's chest as the game's own list has it (Barbarians_PoorLootLockedRoot): the gold, its powder, two scale mails, two wooden plates and a tongi.
$tomb = @('f2bc0997c24e573448c6c91d2be88afax589', 'c114efc6d19807646ab34a069303c019x1', 'd7963e1fcf260c148877afd3252dbc91x2', '9d0287136fe35344e855ff111cbb824dx2', 'b47455bac4f039747ad5e4ddc4e981a4x1' | Sort-Object) -join ','
# What lies in a container beside the suits, as text; and the suits in it.
# (The game keeps two of a thing that does not stack as two pieces.)
function Rest($Items) { return (@($Items | Where-Object { $null -ne $_ -and $all -cnotcontains $_.item } | Group-Object item | ForEach-Object { "$($_.Name)x$(Pieces $_.Group)" } | Sort-Object) -join ',') }
function Named($Items) { return (@($Items | Where-Object { $null -ne $_ -and $all -ccontains $_.item } | ForEach-Object { "$($_.item)x$($_.count)" } | Sort-Object) -join ',') }
# The same piece by piece.
function Single($Items) { return (@($Items | Where-Object { $null -ne $_ -and $all -cnotcontains $_.item } | ForEach-Object { "$($_.id):$($_.item)x$($_.count)" } | Sort-Object) -join ',') }
# The container of that place, and nothing of the mod in any other there.
function Box($Look, $Of, [string]$What) {
    Same $Of.area $Look.area "$What, the area"; Same $Of.box $Look.container "$What, the container"; Same $Of.list (@($Look.lists) -join ',') "$What, its lists"; Same 0 @($Look.elsewhere).Count "$What, suits elsewhere in the place"
    Same $Of.locks (@($Look.locks | Where-Object { $_ } | ForEach-Object { "$($_.kind) $($_.dc)" }) -join ', ') "$What, its locks"
    foreach ($n in @($Look.neighbours)) { if ($n.id -ceq $Of.box -or (Named $n.items)) { throw "$What`: a neighbour has a suit." } }; return $Look
}
# Whether the plan has the member in the saddle at that step.
function Rides([string]$Id) { $on = $false; foreach ($s in $Run.plan.steps) { if ($s.id -ceq $Id) { return $on }; if ($s.do -ceq 'mount') { $on = $true } elseif ($s.do -ceq 'dismount') { $on = $false } }; throw "The plan has no $Id." }
function Apart-From($A, $B) { return [Math]::Sqrt([Math]::Pow([double]$A[0] - [double]$B[0], 2) + [Math]::Pow([double]$A[2] - [double]$B[2], 2)) }
function Seen([string]$Id, $Of, [string]$Suits) { $l = Box (Got $Id).before $Of $Id; Same $Suits (Named $l.items) "$Id, suits in the container"; return $l }
# A member of the party opens it by the game's own click and takes the one suit by one click in the game's own window.
function Opened([string]$Id, $Of, [bool]$Takes = $true) {
    $r = Got $Id; $b = Box $r.before $Of "$Id, before"; $a = Box $r.after $Of "$Id, after"
    if ($r.available -ne $true -or $r.clicked -ne $true -or $r.window.own -ne $true -or $r.window.containers -ne 1 -or $r.window.bags -ne $false -or ($Takes -and $r.pick.reached -ne $true)) { throw "$Id`: not opened by a player: $(ConvertTo-Json $r.window -Compress)" }
    Same (Rides $Id) $r.mounted "$Id, riding"; if ($r.mounted -ne $true -and ($r.walk.joined -ne $true -or $r.walk.result -cne 'Success' -or $r.walk.arrived -ne $true)) { throw "$Id`: nobody walked there: $(ConvertTo-Json $r.walk -Compress)" }
    # Only the Fort's gate, which the story opens, may lie between: then the walk begins at one of the game's own entry points inside, and is a walk.
    if ($r.mounted -ne $true) { $in = Get-KmcPlanField $r.walk 'entry'; $go = Apart-From $r.walk.goal $r.walk.from
        if ($in) { $way = @((Get-KmcPlanField $r.walk 'entries') | Where-Object { $null -ne $_ -and $_.name -ceq $in.name -and $_.joined -eq $true })
            if ($Of.box -cne $fort.box -or $way.Count -ne 1 -or [Math]::Sqrt([Math]::Pow($way[0].at[0] - $r.walk.from[0], 2) + [Math]::Pow($way[0].at[2] - $r.walk.from[2], 2)) -gt 1.5) { throw "$Id`: the walk did not begin at an entry of the Fort: $(ConvertTo-Json $r.walk -Compress -Depth 5)" } }
        # Who has only just come to the place comes from some way off; who has opened it already stands there.
        if ($Id -cin $fresh -and ($go -lt 5 -or [double]$r.walk.seconds -le 0 -or ($Of.box -ceq $fort.box) -ne ($null -ne $in))) { throw "$Id`: nobody came walking: $(ConvertTo-Json $r.walk -Compress -Depth 5)" }
        # The goal is beside the container, the walk ended there, and it began where the member stood, or at the entry.
        if ((Apart-From $r.walk.goal $b.at) -gt 3 -or [double]$r.walk.left -gt 1 -or (Apart-From $a.player $r.walk.goal) -gt 3 -or (-not $in -and (Apart-From $b.player $r.walk.from) -gt 1.5)) { throw "$Id`: the walk did not end beside the container: $(ConvertTo-Json $r.walk -Compress -Depth 5)" } }
    # From the saddle too the pair comes from some way off and ends beside it.
    if ($r.mounted -eq $true -and ((Apart-From $b.player $b.at) -lt 5 -or (Apart-From $a.player $b.at) -gt 4.5)) { throw "$Id`: nobody came riding: $(ConvertTo-Json @($b.player, $a.player, $b.at) -Compress -Depth 3)" }
    # One order, of the one who was sent, for this very container, from beside it; and a lock gives way to a check of theirs and to nothing else.
    $done = @($r.orders | Where-Object { $_.result -ceq 'Success' }); if ($done.Count -ne 1) { throw "$Id`: no order of the game opened it." }
    $man = [string]$Run.units.rider.id; if ($done[0].by -cne $man -or $done[0].on -cne $Of.box) { throw "$Id`: somebody else opened something else: $(ConvertTo-Json $done[0] -Compress)" }
    Same $b.money $a.money "$Id, the gold"; if ([double]$r.near -gt 4.5) { throw "$Id`: opened from $($r.near) m away." }
    $checks = @($r.checks | Where-Object { $null -ne $_ }); if (@($checks | Where-Object { $_.passed -ne $true -or $_.by -cne $man -or [int]$_.d20 -notin 1..20 }).Count) { throw "$Id`: a check that failed, or of another: $(ConvertTo-Json $checks -Compress)" }
    if (@($b.locks | Where-Object { $_ }).Count -and $b.unlocked -ne $true -and (@($checks | Where-Object { $_.stat -ceq 'SkillThievery' -and "DisableDeviceRestriction $($_.dc)" -ceq $Of.locks -and [int]$_.d20 -in 1..20 -and [int]$_.d20 + [int]$_.value -ge [int]$_.dc }).Count -ne 1 -or $a.unlocked -ne $true)) { throw "$Id`: the lock did not give way to a check." }
    if (-not $Takes) { Same (Single $b.items) (Single $a.items) "$Id, every piece in it" }
    # Every suit of the mod is one thing in one place, before and after, and none came or went.
    $were, $are = @($b, $a | ForEach-Object { $look = $_; , @(@($look.items) + @($look.bags) | Where-Object { $null -ne $_ -and $all -ccontains $_.item } | ForEach-Object { "$($_.id):$($_.item)x$($_.count)" } | Sort-Object) })
    Same ($were -join ',') ($are -join ',') "$Id, all suits"; Same $are.Count @($are | ForEach-Object { ($_ -split ':')[0] } | Sort-Object -Unique).Count "$Id, suits in one place each"; if (@($are | Where-Object { $_ -cnotlike '*x1' }).Count) { throw "$Id`: a stack of suits." }
    # The game closes the window by itself when nothing is left in it: then there is no second picture.
    $shots = @($r.shots).Count; if ($shots -notin 1, 2 -or ($shots -eq 1 -and @($a.items).Count)) { throw "$Id has $shots pictures." }; Pictures $r $shots; return $r
}
function Took([string]$Id, $Of) {
    $r = Opened $Id $Of; $b = $r.before; $a = $r.after; Same "$($Of.suit)x1" (Named $b.items) "$Id, suits in the container before"; Same '' (Named $a.items) "$Id, suits in the container after"; Same (Rest $b.items) (Rest $a.items) "$Id, the rest of the container"; Same (Single $b.items) (Single $a.items) "$Id, every piece of the rest"
    $new = @($a.bags | Where-Object { $_.id -eq $r.thing }); if ($new.Count -ne 1 -or $new[0].item -cne $Of.suit -or $new[0].count -ne 1 -or @($b.bags | Where-Object { $_.id -eq $r.thing }).Count) { throw "$Id`: the suit did not come into the bags." }
    Same (@($b.bags).Count + 1) @($a.bags).Count "$Id, suits in the bags"; Same $b.money $a.money "$Id, the gold"; Same $Of.name $r.shown "$Id, its name"; Same $Of.name $r.shownAfter "$Id, its name in the bags"; Same $false $r.identifiedBefore "$Id, identified in the container"; Same $true $r.identified "$Id, identified in the bags"
    if ($Of.locks) { Same $false $b.unlocked "$Id, the lock nobody has opened yet" }
    $lock = @($r.checks | ForEach-Object { "$($_.stat) $($_.value)+$($_.d20) against $($_.dc)" }) -join '; '
    return "    ${Id}: $(if ($r.mounted -eq $true) { 'from the saddle' } else { "walked in $($r.walk.seconds) s$(if (Get-KmcPlanField $r.walk 'entry') { " from $($r.walk.entry.name)" })" })$(if ($lock) { "; $lock" }); $(@($b.items).Count) things in it"
}
function Came([string]$Id, [string]$To) { $r = Got $Id; Same "$To>$To" "$($r.to)>$($r.area)" "$Id, the journey"; Same 'None/0' "$($r.autoSave)/$($r.writes)" "$Id, saves" }
# From one look to the next nothing comes into the bags or leaves them, no gold either, and a container holds what it held: the same pieces while the party stays, and as much of each when it is back.
# Only the offer puts a suit into one, and only the place that was thrown away is made anew.
function From-Look-To-Look {
    $last = $null; $held = @{}; $open = @{}; $offered = $false
    $anew = $false; foreach ($row in @($Run.steps | Where-Object { $_.do -cin 'site','travel' })) {
        if ($row.do -ceq 'travel') { $stay = $false; continue }; $r = $row.result; if ($r.act -ceq 'retire') { $held.Remove($armag.box); $open.Remove($armag.box); $anew = $true }; if ($r.act -ceq 'offer') { $offered = $true }; if ($r.act -cnotin 'look','open') { continue }
        $b = $r.before; $end = $(if ($r.act -ceq 'open') { $r.after } else { $b }); $pieces = { param($items) (@($items | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.id):$($_.item)x$($_.count)" } | Sort-Object) -join ',') }
        if ($last) { Same (& $pieces $last.bags) (& $pieces $b.bags) "$($row.id), the suits in the bags since the last look"; Same $last.money $b.money "$($row.id), the gold since the last look" }
        if ($held.ContainsKey($b.container)) { Same (Rest $held[$b.container]) (Rest $b.items) "$($row.id), what is in it since the last look"; if ($stay) { Same (& $pieces $held[$b.container]) (& $pieces $b.items) "$($row.id), every piece since the last look" } }
        # A lock that was opened stays open and one that was shut stays shut, but for the one who opens it. What a container once had it goes on remembering. From the offer on each has it, but for the one made anew; and the campaign notes both.
        $box = [string]$b.container; if ($open.ContainsKey($box)) { Same $open[$box] $b.unlocked "$($row.id), its lock since the last look" }; $open[$box] = $end.unlocked; $of = @($fort, $hodag, $armag | Where-Object { $_.box -ceq $box })[0]
        foreach ($k in $b, $end) { $knows = @($k.remembers) -ccontains "remembers $($of.name)"; $again = $anew -and $box -ceq $armag.box; Same ($offered -and -not $again) $k.had "$($row.id), whether the container got its suit out of its list"; Same ($offered -and -not $again) $knows "$($row.id), whether the container remembers its suit"; Same $offered $k.noted "$($row.id), whether the campaign knows that this place had its suit" }
        $held[$box] = @($end.items); $last = $end; $stay = $true
    }
}
foreach ($trip in @(@('fort-before', $fort), @('hodag-before', $hodag), @('fort', $fort), @('armag', $armag), @('hodag', $hodag), @('fort-again', $fort), @('armag-again', $armag), @('hodag-again', $hodag), @('fort-last', $fort), @('armag-anew', $armag))) { Came $trip[0] $trip[1].area }
Case 'before the offer no container has a suit, and what the game put there is there' {
    $l = Seen 'look-fort-before' $fort ''; Same "${cloak}x1" (Rest $l.items) 'the chest in the Fort'; $c = Seen 'look-hodag-before' $hodag ''
    Same "${heroism}x1,${cure}x4" (Rest $c.items) 'the cart'; foreach ($x in $l, $c) { Same 0 (@($x.remembers).Count + @($x.references).Count) 'names of the mod' }
    $e = Opened 'empty' $hodag; Same 0 @($e.after.items).Count 'the emptied cart'
    foreach ($x in $l, $c) { "    $($x.name): $($x.kind), locks $(@($x.locks | ForEach-Object { "$($_.kind) $($_.dc)" }) -join '; '), trap $($x.trap), $($x.foes) enemies in the place" }
}
Case 'from the offer on each of the three lists has one suit, once' {
    $o = Got 'offer'; Same 0 @($o.before).Count 'rows before the offer'; Same (@($fort, $hodag, $armag | ForEach-Object { "$($_.list) $($_.suit) 1" } | Sort-Object) -join ',') (@($o.after | Sort-Object) -join ',') 'rows after it'
}
Case 'the boxes before the chest in the Fort give way to a check, and only then can anybody get to it' {
    $r = Got 'clear-boxes'; $man = [string]$Run.units.rider.id; Same '16f9b2b9-f291-4b31-9c6a-dc6eaa0f7846' $r.pile.id 'the boxes'; Same 'False/False' "$($r.pile.used)/$($r.pile.passed)" 'the boxes before'; Same $true $r.passed 'the check'
    # From one of the game's own entry points behind the gate, on foot to the boxes. From that one spot there is no way to the chest before the check, and one after it. The game's own scene, which takes the
    # boxes away, then sets the party somewhere else: the way to the chest begins there.
    $in = Get-KmcPlanField $r.walk 'entry'; $way = @($r.walk.entries | Where-Object { $null -ne $_ -and $in -and $_.name -ceq $in.name -and $_.joined -eq $true })
    if ($way.Count -ne 1 -or (Apart-From $way[0].at $r.walk.from) -gt 1.5 -or $r.walk.joined -ne $true -or $r.walk.result -cne 'Success' -or $r.walk.arrived -ne $true -or [double]$r.walk.left -gt 1 -or (Apart-From $r.walk.goal $r.walk.from) -lt 5 -or (Apart-From $r.walk.goal $r.pile.at) -gt 3) { throw "Nobody walked to the boxes: $(ConvertTo-Json $r.walk -Compress -Depth 5)" }
    if ((Apart-From $r.stood $r.walk.goal) -gt 1.5) { throw 'The ways were not counted from the boxes.' }; Same 0 $r.reach 'ways to the chest before'; if ($r.reachAfter -lt 1 -or $r.reachThere -lt 1) { throw 'The boxes still bar the way.' }
    $next = Get-KmcPlanField (Got 'take-stag') 'walk'; if ($next -and (Apart-From $r.playerAfter $next.from) -gt 1.5) { throw 'The walk to the chest did not begin where the scene left the member.' }
    $done = @($r.orders | Where-Object { $null -ne $_ }); if ($r.clicked -ne $true -or $r.available -ne $true -or $done.Count -ne 1 -or $done[0].result -cne 'Success' -or $done[0].by -cne $man -or $done[0].on -cne $r.pile.id) { throw "The boxes were not cleared by the member who was sent: $(ConvertTo-Json $done -Compress)" }
    $c = @($r.checks | Where-Object { $null -ne $_ }); if ($c.Count -ne 1 -or $c[0].passed -ne $true -or $c[0].by -cne $man -or $c[0].stat -cne 'SkillAthletics' -or $c[0].stat -cne $r.pile.skill -or $c[0].dc -ne $r.pile.dc -or [int]$c[0].d20 -notin 1..20 -or [int]$c[0].d20 + [int]$c[0].value -lt [int]$c[0].dc) { throw "Not one check that passed: $(ConvertTo-Json $c -Compress)" }
    if (Get-KmcPlanField (Get-KmcPlanField (Got 'take-stag') 'walk') 'entry') { throw 'The way to the chest did not begin at the boxes.' }
    "    $($c[0].stat) $($c[0].value)+$($c[0].d20) against $($c[0].dc); ways to the chest $($r.reach) and then $($r.reachAfter)"
}
Case 'a chest seen before the offer has the one suit beside its cloak, and a player opens it and takes it' { $l = Seen 'look-fort' $fort "$($fort.suit)x1"; Same "${cloak}x1" (Rest $l.items) 'the cloak'; Took 'take-stag' $fort }
Case 'a cart emptied before the offer has the one suit, and a rider takes it from the saddle' { $l = Seen 'look-hodag' $hodag "$($hodag.suit)x1"; Same '' (Rest $l.items) 'the rest of the emptied cart'; Same $true $l.usable 'the emptied cart can be opened'; Same $true (Got 'take-cart').mounted 'riding'; Took 'take-cart' $hodag }
Case 'a chest never seen before has the one suit beside its gold, and a player opens it and takes it' { $l = Seen 'look-armag' $armag "$($armag.suit)x1"; Same $tomb (Rest $l.items) 'the goods of the tomb'; Took 'take-outrider' $armag; "    $($l.name): $($l.kind), locks $(@($l.locks | ForEach-Object { "$($_.kind) $($_.dc)" }) -join '; '), trap $($l.trap)" }
Case 'such a chest takes nothing back, and one that was emptied stays empty' {
    # The window has no side for the bags at any of the three (Opened asks each time). Opened and shut it stays as it is.
    $r = Opened 'shut-again' $fort $false; Same 'nothing' (Declared $Run 'shut-again' 'take') 'what the player takes'; Same "${cloak}x1" (Rest $r.after.items) 'the chest that was shut again'; Same '' (Named $r.after.items) 'its suits'
    $l = Seen 'look-fort-again' $fort ''; Same "${cloak}x1" (Rest $l.items) 'the cloak'; $t = Opened 'take-cloak' $fort; Same 0 @($t.after.items).Count 'the emptied chest'
}
Case 'no place has a second suit, and nothing else in it was touched' {
    foreach ($q in @(@('look-armag-again', $armag, 'take-outrider'), @('look-hodag-again', $hodag, 'take-cart'), @('look-fort-last', $fort, 'take-cloak'))) { $l = Seen $q[0] $q[1] ''; Same (Rest (Got $q[2]).after.items) (Rest $l.items) "$($q[0]), the rest"; Same (@($all | Sort-Object | ForEach-Object { "${_}x1" }) -join ',') (Named $l.bags) "$($q[0]), the suits in the bags" }
    From-Look-To-Look
}
Case 'the check before removing the mod names each place the game keeps' {
    # Here, before it is taken; then the places left behind, by their areas.
    if (@((Got 'look-armag').before.references | Where-Object { $_ -clike "*$($armag.box)*holds $($armag.name)*" }).Count -ne 1) { throw 'The suit that lies here is not named.' }
    $last = @((Got 'look-fort-last').before.references); foreach ($p in $hodag, $armag) { if (@($last | Where-Object { $_ -ceq "$($p.place) [$($p.area)] remembers $($p.name)" }).Count -ne 1) { throw "$($p.place) is not named: $($last -join ' / ')" } }
    if (@($last | Where-Object { $_ -clike "*$($fort.box)*remembers $($fort.name)*" }).Count -ne 1) { throw "The chest of this place is not named: $($last -join ' / ')" }
}
Case 'a place that was thrown away and made again has no second suit' {
    $r = Got 'retire'; $line = "$($armag.place) [$($armag.area)] remembers $($armag.name)"; if (@($r.named | Where-Object { $_ -ceq $line }).Count -ne 1 -or @($r.namedAfter | Where-Object { [string]$_ -clike "*$($armag.area)*" }).Count) { throw "Named before and after: $(ConvertTo-Json @(@($r.named), @($r.namedAfter)) -Compress)" }
    Same (@($r.named | Where-Object { $_ -cne $line }) -join ' / ') (@($r.namedAfter) -join ' / ') 'the other places'
    # Made again: its lock is shut once more, its own goods are there, the suit is not, and the container names nothing of the mod: that the tomb had its suit is noted with the campaign.
    Same $true (Got 'look-armag-again').before.unlocked 'the lock that was opened'; $l = Seen 'look-armag-anew' $armag ''; Same $false $l.unlocked 'the lock of the new chest'; Same $tomb (Rest $l.items) 'the goods of the new chest'
    Same $true $l.noted 'the campaign knows that the tomb had its suit'; Same 0 (@($l.remembers).Count + @($l.references | Where-Object { [string]$_ -clike "*$($armag.name)*" }).Count) 'names of the mod in the new chest'; Same (@($all | Sort-Object | ForEach-Object { "${_}x1" }) -join ',') (Named $l.bags) 'the suits in the bags'
}
Case 'the found suit is worn at home' {
    # The three the party had at its last look are the three it has at home, with their own magic, until the end.
    Same (@((Got 'look-armag-anew').before.bags | ForEach-Object { "$($_.id):$($_.item)" } | Sort-Object) -join ',') (@((Got 'wear').before.suits | ForEach-Object { "$($_.id):$(([string]$_.item -split ':')[-1])" } | Sort-Object) -join ',') 'the suits on the way home'
    Same (Got 'look-armag-anew').before.money (Got 'wear').before.money 'the gold on the way home'
    # No find is ordinary armor and none goes into the capital's chest: both are what they were before the first journey.
    Same (Elsewhere (Got 'bare').after) (Elsewhere (Got 'wear').before) 'other armor and the chest over all the journeys'
    Accounted ([pscustomobject]@{ plan = $Run.plan; units = $Run.units; steps = @($Run.steps | Where-Object { $_.id -cin 'wear','worn','off' }) })
    Same 'c49315fe499f0e5468af6f19242499a2' (Got 'home').area 'home'; $w = Got 'wear'; $thing = [string](Got 'take-stag').thing; Offered $w 'Stagrunner' 'Stagrunner'; Pictures $w 2; Moved $w 'the suit' $thing '' (@($w.after.armor) -join ','); Same 4 ((@($w.after.armor) | Measure-Object -Sum).Sum) 'its armor bonus'; Same 3 @($w.after.suits).Count 'suits'
    Same $thing (Worn (Got 'worn').after 'id') 'the worn suit'; Moved (Got 'off') 'taking it off' '' $thing ''; Same (Numbers (Got 'bare').after) (Numbers (Got 'off').after) 'the Horse without it'
}
