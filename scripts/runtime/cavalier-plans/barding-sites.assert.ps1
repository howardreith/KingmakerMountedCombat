param($Run)
# The four places of the named suits (BardingFinds.cs, BardingSites.cs), entered by the game's own test starts and with their enemies put out of the game (RuntimeAutomationHost.BardingSites.cs).
# What it proves is the container: which one, what lies in it, how it opens, who takes it, and that no second suit ever comes. The road there and the fights are no part of it.
. (Join-Path $PSScriptRoot '../BardingChecks.ps1')
function Got([string]$Id) { return (Get-KmcPlanRow $Run $Id).result }
$fort = @{ suit = '9f02805c56462ebf2ee3a783439e6c66'; name = 'Stagrunner'; list = 'ba2429d0f5b0f7043af90e00ee9d34a1'; area = '083fa331576e43047b3159d32c3474e5'; box = '8c4b6427-8cbf-489e-89a2-ff7b018cd71b'; locks = ''; gate = 'StagLordFort_StagFortOut'
    goods = 'f2bc0997c24e573448c6c91d2be88afax19', '0e0a31aaffda6464d9dd7fe97a14d267x1', 'bc93a78d71bef084fa155e529660ed0dx1', 'aa514dbf4c3d61f4e9c0738bd4d373cbx2' }
$hodag = @{ suit = '9b5900e0cc020332de6430ac46ee0509'; name = 'Cartguard'; list = 'da9b19f85f722ea41bf67489b01c35ed'; area = 'b73e04776eac5e7499b1dbfd1690f4cd'; box = '9dc89475-b413-4bde-8811-651e7fe8e32c'; locks = ''; gate = ''
    goods = 'd52566ae8cbe8dc4dae977ef51c27d91x4', '42f01c3ad12d4f84c93f89e165384780x1' }
$grass = @{ suit = 'df4f8d2cd280e075d5b3c6e307d66731'; name = 'The Last Outrider'; list = '9e0182371c1285c4a92bd82505a52bdb'; area = '609170613556500419cc6e051db1dc0a'; box = 'a623aa52-91d8-4017-9219-da489fc832c3'; locks = ''; gate = 'BrevoyBorderlandsOutdoor_BattleStart'
    goods = '539d7b188db4a24449cdffa46171f8bfx1', 'efa6c2ee9e630384188a50b1ce6600fex17' }
$harbor = @{ suit = 'a8655d77220e123dfc042b590a242ac2'; name = "The King's Courier"; list = '1b319e91ea2c9a343920fe60291bcb55'; area = '87eb9e17e4d796741960c48b0226e124'; box = '31696a9e-937e-4ef6-bf4f-c9f27de8c424'; locks = ''; gate = 'PitaxTownPort_Enter'
    goods = 'f4cef3ba1a15b0f4fa7fd66b602ff32bx2', 'd784ca4606b0e534786a140c1debf7d7x2', 'f59bd0c7c1f32074aa898b7cdcc563a3x1', '550aee738b3c3fc40b7be5dba9d152c0x1', 'f2bc0997c24e573448c6c91d2be88afax344' }
# Where Stagrunner lay in the review builds: behind the boxes at the Fort, with a cloak.
$former = @{ suit = $fort.suit; name = $fort.name; list = '666567493e164a441abe48a38f06957b'; area = $fort.area; box = 'ef1ca02a-1fc3-4a2c-a3c6-b5197e038469'; locks = 'DisableDeviceRestriction 22'; gate = 'StagLordFort_StagFortOut'; goods = @('4aea6773c1da01c42bd382c1b7c384bcx1') }
$places = $fort, $hodag, $grass, $harbor; $all = @($places | ForEach-Object { $_.suit })
$fresh = 'empty','take-stag','take-courier','take-outrider' # the first opening on foot of a visit
function Lay-In($Of) { return (@($Of.goods | Sort-Object) -join ',') }
# What lies in a container beside the suits, as text; and the suits in it.
# (The game keeps two of a thing that does not stack as two pieces.)
function Rest($Items) { return (@($Items | Where-Object { $null -ne $_ -and $all -cnotcontains $_.item } | Group-Object item | ForEach-Object { "$($_.Name)x$(Pieces $_.Group)" } | Sort-Object) -join ',') }
function Named($Items) { return (@($Items | Where-Object { $null -ne $_ -and $all -ccontains $_.item } | ForEach-Object { "$($_.item)x$($_.count)" } | Sort-Object) -join ',') }
# The same piece by piece.
function Single($Items) { return (@($Items | Where-Object { $null -ne $_ -and $all -cnotcontains $_.item } | ForEach-Object { "$($_.id):$($_.item)x$($_.count)" } | Sort-Object) -join ',') }
# The container of that place, and nothing of the mod in any other there but the one named.
function Box($Look, $Of, [string]$What, [string]$But = '') {
    Same $Of.area $Look.area "$What, the area"; Same $Of.box $Look.container "$What, the container"; Same $Of.list (@($Look.lists) -join ',') "$What, its lists"; Same $But (@($Look.elsewhere) -join ',') "$What, suits elsewhere in the place"
    Same $Of.locks (@($Look.locks | Where-Object { $_ } | ForEach-Object { "$($_.kind) $($_.dc)" }) -join ', ') "$What, its locks"
    foreach ($n in @($Look.neighbours)) { if ($n.id -ceq $Of.box -or ((Named $n.items) -and $n.id -cne $But)) { throw "$What`: a neighbour has a suit." } }; return $Look
}
# Whether the plan has the member in the saddle at that step.
function Rides([string]$Id) { $on = $false; foreach ($s in $Run.plan.steps) { if ($s.id -ceq $Id) { return $on }; if ($s.do -ceq 'mount') { $on = $true } elseif ($s.do -ceq 'dismount') { $on = $false } }; throw "The plan has no $Id." }
function Apart-From($A, $B) { return [Math]::Sqrt([Math]::Pow([double]$A[0] - [double]$B[0], 2) + [Math]::Pow([double]$A[2] - [double]$B[2], 2)) }
function Seen([string]$Id, $Of, [string]$Suits, [string]$But = '') { $l = Box (Got $Id).before $Of $Id $But; Same $Suits (Named $l.items) "$Id, suits in the container"; return $l }
# A member of the party opens it by the game's own click and takes the one suit by one click in the game's own window.
function Opened([string]$Id, $Of, [bool]$Takes = $true, [switch]$Empties) {
    $r = Got $Id; $b = Box $r.before $Of "$Id, before"; $a = Box $r.after $Of "$Id, after"
    if ($r.available -ne $true -or $r.clicked -ne $true -or $r.window.own -ne $true -or $r.window.containers -ne 1 -or $r.window.bags -ne $false -or (($Takes -or $Empties) -and $r.pick.reached -ne $true)) { throw "$Id`: not opened by a player: $(ConvertTo-Json $r.window -Compress)" }
    # The game calls a walk interrupted also when it came to its end a little beside the spot, more than the 0.3 m asked for (UnitMovementAgent.CompleteMovement): that is there, if it is beside the container in truth, which is asked below.
    Same (Rides $Id) $r.mounted "$Id, riding"; if ($r.mounted -ne $true -and ($r.walk.joined -ne $true -or $r.walk.result -cnotin 'Success','Interrupt' -or -not ($r.walk.left -is [double] -or $r.walk.left -is [decimal] -or $r.walk.left -is [int] -or $r.walk.left -is [long]) -or [double]$r.walk.left -lt 0 -or ($r.walk.result -ceq 'Interrupt' -and [double]$r.walk.left -gt 1) -or $r.walk.arrived -ne $true)) { throw "$Id`: nobody walked there: $(ConvertTo-Json $r.walk -Compress)" }
    # Only three ways of the game's own may lie between: the Fort's gate, which the story opens; the passage between the town of Pitax and its harbor; and the ledge above the Flintrock Grassland, from which the story itself takes the party to
    # the edge of the battlefield whichever plan it chose. Then the walk begins at that one entry point of the game, and is a walk.
    if ($r.mounted -ne $true) { $in = Get-KmcPlanField $r.walk 'entry'; $go = Apart-From $r.walk.goal $r.walk.from
        if ($in) { $way = @((Get-KmcPlanField $r.walk 'entries') | Where-Object { $null -ne $_ -and $_.name -ceq $in.name -and $_.joined -eq $true })
            if (-not $Of.gate -or $in.name -cne $Of.gate -or $way.Count -ne 1 -or [Math]::Sqrt([Math]::Pow($way[0].at[0] - $r.walk.from[0], 2) + [Math]::Pow($way[0].at[2] - $r.walk.from[2], 2)) -gt 1.5) { throw "$Id`: the walk did not begin at an entry of the place: $(ConvertTo-Json $r.walk -Compress -Depth 5)" } }
        # Who has only just come to the place comes from some way off; who has opened it already stands there.
        if ($Id -cin $fresh -and ($go -lt 5 -or [double]$r.walk.seconds -le 0 -or [bool]$Of.gate -ne ($null -ne $in))) { throw "$Id`: nobody came walking: $(ConvertTo-Json $r.walk -Compress -Depth 5)" }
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
    if (-not $Takes -and -not $Empties) { Same (Single $b.items) (Single $a.items) "$Id, every piece in it" }
    # Every suit of the mod is one thing in one place, before and after, and none came or went.
    $were, $are = @($b, $a | ForEach-Object { $look = $_; , @(@($look.items) + @($look.bags) | Where-Object { $null -ne $_ -and $all -ccontains $_.item } | ForEach-Object { "$($_.id):$($_.item)x$($_.count)" } | Sort-Object) })
    Same ($were -join ',') ($are -join ',') "$Id, all suits"; Same $are.Count @($are | ForEach-Object { ($_ -split ':')[0] } | Sort-Object -Unique).Count "$Id, suits in one place each"; if (@($are | Where-Object { $_ -cnotlike '*x1' }).Count) { throw "$Id`: a stack of suits." }
    # The game closes the window by itself when nothing is left in it: then there is no second picture.
    $shots = @($r.shots).Count; if ($shots -notin 1, 2 -or ($shots -eq 1 -and @($a.items).Count)) { throw "$Id has $shots pictures." }; Pictures $r $shots
    # And one of the place itself, for eyes.
    Pictures ([pscustomobject]@{ shots = @(Get-KmcPlanField $r 'there') }) 1; return $r
}
function Took([string]$Id, $Of) {
    $r = Opened $Id $Of; $b = $r.before; $a = $r.after; Same "$($Of.suit)x1" (Named $b.items) "$Id, suits in the container before"; Same '' (Named $a.items) "$Id, suits in the container after"; Same (Rest $b.items) (Rest $a.items) "$Id, the rest of the container"; Same (Single $b.items) (Single $a.items) "$Id, every piece of the rest"
    $new = @($a.bags | Where-Object { $_.id -eq $r.thing }); if ($new.Count -ne 1 -or $new[0].item -cne $Of.suit -or $new[0].count -ne 1 -or @($b.bags | Where-Object { $_.id -eq $r.thing }).Count) { throw "$Id`: the suit did not come into the bags." }
    Same (@($b.bags).Count + 1) @($a.bags).Count "$Id, suits in the bags"; Same $b.money $a.money "$Id, the gold"; Same $Of.name $r.shown "$Id, its name"; Same $Of.name $r.shownAfter "$Id, its name in the bags"; Same $false $r.identifiedBefore "$Id, identified in the container"; # Whether it is known in the bags is the game's own roll for a member with a rank in Knowledge (Arcana) (RuleIdentifyItem); its name is there either way.
    if ($r.identified -isnot [bool]) { throw "$Id`: nobody says whether the suit is identified in the bags." }
    if ($Of.locks) { Same $false $b.unlocked "$Id, the lock nobody has opened yet" }
    $lock = @($r.checks | ForEach-Object { "$($_.stat) $($_.value)+$($_.d20) against $($_.dc)" }) -join '; '
    return "    ${Id}: $(if ($r.mounted -eq $true) { 'from the saddle' } else { "walked in $($r.walk.seconds) s$(if (Get-KmcPlanField $r.walk 'entry') { " from $($r.walk.entry.name)" })" })$(if ($lock) { "; $lock" }); $(@($b.items).Count) things in it"
}
function Came([string]$Id, [string]$To) { $r = Got $Id; Same "$To>$To" "$($r.to)>$($r.area)" "$Id, the journey"; Same 'None/0' "$($r.autoSave)/$($r.writes)" "$Id, saves" }
# From one look to the next nothing comes into the bags or leaves them, no gold either, and a container holds what it held: the same pieces while the party stays, and as much of each when it is back.
# Only the offer puts a suit into one, and only the place that was thrown away is made anew.
function From-Look-To-Look {
    $last = $null; $held = @{}; $open = @{}; $taken = @{}; $offered = $false
    foreach ($row in @($Run.steps | Where-Object { $_.do -cin 'site','travel' })) {
        if ($row.do -ceq 'travel') { $stay = $false; continue }; $r = $row.result; if ($r.act -ceq 'retire') { $held.Remove($grass.box); $open.Remove($grass.box) }; if ($r.act -ceq 'offer') { $offered = $true }; if ($r.act -cnotin 'look','open') { continue }
        $b = $r.before; $end = $(if ($r.act -ceq 'open') { $r.after } else { $b }); $pieces = { param($items) (@($items | Where-Object { $null -ne $_ } | ForEach-Object { "$($_.id):$($_.item)x$($_.count)" } | Sort-Object) -join ',') }
        if ($last) { Same (& $pieces $last.bags) (& $pieces $b.bags) "$($row.id), the suits in the bags since the last look"; Same $last.money $b.money "$($row.id), the gold since the last look" }
        $box = [string]$b.container; $of = @(@($places) + $former | Where-Object { $_.box -ceq $box })[0]; $new = $of.box -cne $former.box
        if ($held.ContainsKey($box)) { Same (Rest $held[$box]) (Rest $b.items) "$($row.id), what is in it since the last look"; if ($stay -and $box -ceq $at) { Same (& $pieces $held[$box]) (& $pieces $b.items) "$($row.id), every piece since the last look" } }
        # A lock that was opened stays open and one that was shut stays shut, but for the one who opens it. From the offer on each has its suit until somebody takes it: as long as it lies there the container knows it,
        # as the game itself keeps it, and the campaign does not; once it is taken the campaign knows, and the container names nothing of the mod any more. A former place never has or names any.
        if ($open.ContainsKey($box)) { Same $open[$box] $b.unlocked "$($row.id), its lock since the last look" }; $open[$box] = $end.unlocked
        foreach ($k in $b, $end) {
            $lies = $offered -and $new -and -not $taken[$box]; if ($r.act -ceq 'open' -and [object]::ReferenceEquals($k, $end) -and (Declared $Run $row.id 'take') -ceq 'suit') { $lies = $false; $taken[$box] = $true }
            Same $(if ($lies) { "$($of.suit)x1" } else { '' }) (Named $k.items) "$($row.id), suits in the container at that time"; Same $lies $k.had "$($row.id), whether the container got its suit out of its list"
            Same $(if ($lies) { "holds $($of.name),remembers $($of.name)" } else { '' }) (@($k.remembers | Where-Object { $_ }) -join ',') "$($row.id), whether the container remembers its suit"; Same ([bool]$taken[$box]) $k.noted "$($row.id), whether the campaign knows that this place had its suit"
        }
        $held[$box] = @($end.items); $last = $end; $stay = $true; $at = $box
    }
}
foreach ($trip in @(@('fort-before', $fort), @('hodag-before', $hodag), @('fort', $fort), @('grass', $grass), @('harbor', $harbor), @('grass-again', $grass), @('hodag', $hodag), @('fort-last', $fort), @('grass-anew', $grass))) { Came $trip[0] $trip[1].area }
Case 'before the offer no container has a suit, and what the game put there is there' {
    $l = Seen 'look-fort-before' $fort ''; Same (Lay-In $fort) (Rest $l.items) 'the chest in the Fort'; $c = Seen 'look-hodag-before' $hodag ''
    Same (Lay-In $hodag) (Rest $c.items) 'the cart'; foreach ($x in $l, $c) { Same 0 (@($x.remembers).Count + @($x.references).Count) 'names of the mod' }
    $e = Opened 'empty' $hodag $false -Empties; Same 0 @($e.after.items).Count 'the emptied cart'
    foreach ($x in $l, $c) { "    $($x.name): $($x.kind), locks $(@($x.locks | ForEach-Object { "$($_.kind) $($_.dc)" }) -join '; '), trap $($x.trap), $($x.foes) enemies in the place" }
}
Case 'from the offer on each of the four lists has one suit, once, and no former place has any' {
    $o = Got 'offer'; Same 0 @($o.before).Count 'rows before the offer'; Same (@($places | ForEach-Object { "$($_.list) $($_.suit) 1" } | Sort-Object) -join ',') (@($o.after | Sort-Object) -join ',') 'rows after it'
    # Its new chest, in the same yard, has the one suit at that moment.
    $l = Seen 'look-former' $former '' $fort.box; Same (Lay-In $former) (Rest $l.items) 'the chest behind the boxes'
}
Case 'a chest seen before the offer has the one suit beside its goods, and a player opens it and takes it' { $l = Seen 'look-fort' $fort "$($fort.suit)x1"; Same (Lay-In $fort) (Rest $l.items) 'the goods of the chest'; Took 'take-stag' $fort }
Case 'a cart emptied before the offer has the one suit, and a rider takes it from the saddle' { $l = Seen 'look-hodag' $hodag "$($hodag.suit)x1"; Same '' (Rest $l.items) 'the rest of the emptied cart'; Same $true $l.usable 'the emptied cart can be opened'; Same $true (Got 'take-cart').mounted 'riding'; Took 'take-cart' $hodag }
Case 'a chest that was only passed by has its one suit again at the next visit, and a player takes it' {
    $l = Seen 'look-grass' $grass "$($grass.suit)x1"; Same (Lay-In $grass) (Rest $l.items) 'the goods of the chest'; $l = Seen 'look-grass-again' $grass "$($grass.suit)x1"; Same (Lay-In $grass) (Rest $l.items) 'the goods at the second visit'; Took 'take-outrider' $grass
}
Case 'the goods in the harbor have the one suit, and a player opens them and takes it' { $l = Seen 'look-harbor' $harbor "$($harbor.suit)x1"; Same (Lay-In $harbor) (Rest $l.items) 'the other goods'; Took 'take-courier' $harbor }
Case 'such a chest takes nothing back' {
    # The window has no side for the bags at any of the four (Opened asks each time). Opened and shut it stays as it is.
    $r = Opened 'shut-again' $fort $false; Same 'nothing' (Declared $Run 'shut-again' 'take') 'what the player takes'; Same (Lay-In $fort) (Rest $r.after.items) 'the chest that was shut again'; Same '' (Named $r.after.items) 'its suits'
}
Case 'no place has a second suit, and nothing else in it was touched' {
    $l = Seen 'look-fort-last' $fort ''; Same (Rest (Got 'take-stag').after.items) (Rest $l.items) 'look-fort-last, the rest'; Same (@($all | Sort-Object | ForEach-Object { "${_}x1" }) -join ',') (Named $l.bags) 'look-fort-last, the suits in the bags'
    From-Look-To-Look
}
Case 'no place the party left binds the campaign to the mod' {
    # Neither where the suit was taken nor where it was passed by; and what lies untouched in the place the party is in belongs to nobody yet.
    foreach ($row in @($Run.steps | Where-Object { $_.do -ceq 'site' })) { foreach ($k in 'before','after') { $look = Get-KmcPlanField $row.result $k; $names = @(Get-KmcPlanField $look 'references' | Where-Object { $_ }); if ($row.result.act -cin 'look','open' -and $null -ne $look -and $names.Count) { throw "$($row.id): still named: $($names -join ' / ')" } } }
}
Case 'a place that was thrown away and made again has no second suit' {
    $r = Got 'retire'; Same 0 (@($r.named | Where-Object { $_ }).Count + @($r.namedAfter | Where-Object { $_ }).Count) 'what names the mod before and after'
    # Made again: the goods that the party had emptied out of it are there once more, the suit is not, and the container names nothing of the mod: that the place had its suit is noted with the campaign.
    $e = Opened 'rest-outrider' $grass $false -Empties; Same 0 @($e.after.items).Count 'the emptied chest'; $l = Seen 'look-grass-anew' $grass ''; Same (Lay-In $grass) (Rest $l.items) 'the goods of the new chest'
    Same $true $l.noted 'the campaign knows that the place had its suit'; Same 0 (@($l.remembers | Where-Object { $_ }).Count + @($l.references | Where-Object { $_ }).Count) 'names of the mod in the new chest'; Same (@($all | Sort-Object | ForEach-Object { "${_}x1" }) -join ',') (Named $l.bags) 'the suits in the bags'
}
Case 'the found suits come home, and one is worn' {
    # The four the party had at its last look are the four it has at home, with their own magic, until the end.
    Same (@((Got 'look-grass-anew').before.bags | ForEach-Object { "$($_.id):$($_.item)" } | Sort-Object) -join ',') (@((Got 'wear').before.suits | ForEach-Object { "$($_.id):$(([string]$_.item -split ':')[-1])" } | Sort-Object) -join ',') 'the suits on the way home'
    Same (Got 'look-grass-anew').before.money (Got 'wear').before.money 'the gold on the way home'
    # No find is ordinary armor and none goes into the capital's chest: both are what they were before the first journey.
    Same (Elsewhere (Got 'bare').after) (Elsewhere (Got 'wear').before) 'other armor and the chest over all the journeys'
    Accounted ([pscustomobject]@{ plan = $Run.plan; units = $Run.units; steps = @($Run.steps | Where-Object { $_.id -cin 'wear','worn','off' }) })
    Same 'c49315fe499f0e5468af6f19242499a2' (Got 'home').area 'home'; $w = Got 'wear'; $thing = [string](Got 'take-stag').thing; Offered $w 'Stagrunner' 'Stagrunner'; Pictures $w 2; Moved $w 'the suit' $thing '' (@($w.after.armor) -join ','); Same 4 ((@($w.after.armor) | Measure-Object -Sum).Sum) 'its armor bonus'; Same 4 @($w.after.suits).Count 'suits'
    Same $thing (Worn (Got 'worn').after 'id') 'the worn suit'; Moved (Got 'off') 'taking it off' '' $thing ''; Same (Numbers (Got 'bare').after) (Numbers (Got 'off').after) 'the Horse without it'
}
