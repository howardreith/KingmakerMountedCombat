# What the plans of a Cavalier's own choice of an animal share (cavalier-plans/chosen-*.json, bearboar-elk-savechosen.json): the list the game offered,
# the animal that was taken, the one feature that grants it, and what a refused, a ridden and a continued companion must show.
# The animals and their identities are the reader's own table (CavalierPlan.ps1), written apart from the product.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
$script:ChosenNames = @($script:KmcPlanMounts.Keys)
function Assert-ChosenList($Names, [string]$What) {
    $have = @($Names | ForEach-Object { ([string]$_) -creplace '^CavalierMount', '' }); $extra = @($have | Where-Object { $script:ChosenNames -cnotcontains $_ }); $missing = @($script:ChosenNames | Where-Object { $have -cnotcontains $_ })
    if ($have.Count -ne 11 -or $extra.Count -or $missing.Count) { throw "$What offers $($have.Count) animals: missing '$($missing -join ', ')', not among the eleven '$($extra -join ', ')'." }
}
# The first level of a hire: his order's mount choice offered the eleven animals and nothing else, and he took the declared one.
function Assert-ChosenHire($Run, [string]$Who) {
    $want = $Run.plan.actors.$Who; $list = $(if ([string]$want.order -ceq 'Paw') { 'CavalierPawMountSelection' } else { 'CavalierMountSelection' }); $first = @($Run.actors.$Who.levels)[0]
    Assert-ChosenList @(Get-KmcPlanField $first ($list + 'Offered')) "$Who $list"
    if (@($first.choices | Where-Object { [string]$_ -clike 'Cavalier*MountSelection=*' }) -join ',' -cne "$list=CavalierMount$($want.mount)") { throw "$Who chose $(@($first.choices) -join ', ')." }
    # What continues a companion he does not have was refused when it was tried all the same.
    $refused = @(Get-KmcPlanField $first ($list + 'IllegalAttempts')); $rows = @('CavalierMountContinue') + $(if ([string]$want.order -ceq 'Paw') { 'CavalierMountContinueRidingDog' })
    if ((@($refused | ForEach-Object { [string]$_.name } | Sort-Object) -join ',') -cne (@($rows | Sort-Object) -join ',') -or @($refused | Where-Object { $_.accepted -isnot [bool] -or $_.accepted }).Count) { throw "$Who could continue a companion he does not have." }
    Assert-ChosenGrant $Run.actors.$Who.granted ([string]$want.mount) ([int]$want.level) ([string]$Run.units.($Who + 'Mount').id) "hire $Who"
}
# The companion rank an animal grows at: beside Call of the Wild (runs called cav07) the Boar and the Dog grow at 4 too.
function Get-ChosenGrowth([string]$Mount) {
    $wild = [string]$Request.runId -clike 'cav07-*'; if (-not $wild -and [string]$Request.runId -cnotlike 'cav08-*') { throw "Unknown run $($Request.runId)." }
    if ($Mount -cin 'Horse','RidingDog','Leopard' -or ($wild -and $Mount -cin 'Boar','Dog')) { return 4 }; return 7
}
function Assert-ChosenGrant($Row, [string]$Mount, [int]$Rank, [string]$Id, [string]$What) {
    if ($null -eq $Row) { throw "$What has not exactly one companion from one feature." }
    $own = $script:KmcPlanMounts[$Mount]
    if ([string]$Row.feature -cne $own[0] -or [string]$Row.blueprint -cne $own[1]) { throw "$What has $($Row.blueprint) from $($Row.feature), not the $Mount." }
    if (-not (Test-KmcPlanInteger $Row.rank) -or $Row.rank -ne $Rank -or [string]$Row.id -cne $Id) { throw "$What has companion $($Row.id) at rank $($Row.rank), not $Id at $Rank." }
    $grows = Get-ChosenGrowth $Mount
    if (-not (Test-KmcPlanInteger $Row.upgradeAt) -or $Row.upgradeAt -ne $grows -or $Row.upgraded -isnot [bool] -or $Row.upgraded -ne ($Rank -ge $grows)) { throw "$What shows the growth $($Row.upgraded) at rank $Rank, set for $($Row.upgradeAt); the $Mount grows at $grows." }
}
# Orders and animals taken and taken back on the first page: every one offered the same eleven, and its preview held that order, that animal's feature
# and no other. The last one is the declared build.
function Assert-ChosenTries($Run, [string]$Who) {
    $want = $Run.plan.actors.$Who; $rows = @(Get-KmcPlanField @($Run.actors.$Who.levels)[0] 'tries'); $all = @($want.tries) + @([pscustomobject]@{ order = $want.order; mount = $want.mount })
    if ($rows.Count -ne $all.Count) { throw "$Who tried $($rows.Count) builds, not $($all.Count)." }
    for ($i = 0; $i -lt $rows.Count; $i++) {
        $row = $rows[$i]; $what = "$Who try $($i + 1)"
        if ([string]$row.order -cne [string]$all[$i].order -or [string]$row.mount -cne [string]$all[$i].mount) { throw "$what took $($row.order) with $($row.mount)." }
        Assert-ChosenList @($row.offered | ForEach-Object { $_.name }) $what
        foreach ($offer in $row.offered) { if ([string]$offer.feature -cne $script:KmcPlanMounts[([string]$offer.name) -creplace '^CavalierMount', ''][0]) { throw "$what offers $($offer.name) by another feature." } }
        if ((@($row.preview.orders) -join ',') -cne [string]$row.order -or (@($row.preview.bonds) -join ',') -cne [string]$row.mount -or $row.preview.complete -ne $true) { throw "$what previews the orders $(@($row.preview.orders) -join ',') with $(@($row.preview.bonds) -join ',')." }
    }
}
# Who has whom: the owner's stored link, the spawned animal of his one active source and that animal's stored and found master all name this one pair, and
# the game holds no other living animal of the owner's, nor a second one of this kind that anybody has.
function Assert-ChosenOwnership($Row, [string]$Id, [string]$Owner, [string]$What) {
    $o = Get-KmcPlanField $Row 'ownership'; if ($null -eq $o) { throw "$What does not show who has the companion." }
    foreach ($want in @('owner',$Owner,'the owner'), @('petId',$Id,'the owner''s stored companion'), @('spawnedId',$Id,'the companion its source spawned'), @('masterId',$Owner,'the companion''s stored master'), @('master',$Owner,'the companion''s master')) {
        $have = Get-KmcPlanField $o $want[0]; if ($have -isnot [string] -or $have -cne $want[1]) { throw "$What $($want[2]) is '$have', not '$($want[1])'." }
    }
    if ($o.sources -isnot [int] -and $o.sources -isnot [long] -or $o.sources -ne 1) { throw "$What the owner has $($o.sources) sources of a companion." }
    if ($o.active -isnot [bool] -or -not $o.active) { throw "$What the one source is not active." }
    foreach ($list in 'ofOwner','ofKind') { $have = @(Get-KmcPlanField $o $list | Where-Object { $null -ne $_ }); if ($have.Count -ne 1 -or [string]$have[0] -cne $Id) { throw "$What the game holds $($have.Count) animals ($list): $($have -join ', ')." } }
}
# The companion of another class before and after the first level of Cavalier: the same animal from the same source, one rank and one level higher (rank 1
# makes level 2, rank 2 level 3). The game alone gives both levels at once; beside Call of the Wild (cav07) the player takes them, one before and one after.
function Assert-ChosenContinued($Step, [string]$Mount, [string]$Feature, [string]$Id, [string]$Owner) {
    $by = $(if ([string]$Request.runId -clike 'cav07-*') { 2 } elseif ([string]$Request.runId -clike 'cav08-*') { 0 } else { throw "Unknown run $($Request.runId)." }); $rank = 0
    foreach ($row in $Step.companionBefore,$Step.companionAfter) {
        $rank++
        if ([string]$row.feature -cne $Feature -or [string]$row.blueprint -cne $script:KmcPlanMounts[$Mount][1] -or [string]$row.id -cne $Id) { throw 'The companion or its source is another one.' }
        Assert-ChosenOwnership $row $Id $Owner $(if ($rank -eq 1) { 'before Continue' } else { 'after Continue' })
        if (-not (Test-KmcPlanInteger $row.rank) -or -not (Test-KmcPlanInteger $row.level) -or $row.rank -ne $rank -or $row.level -ne $rank + 1) { throw "The companion has rank $($row.rank) and level $($row.level), not $rank and $($rank + 1)." }
    }
    if ($null -eq $Step.granted) { throw 'The companion has not exactly this one source.' }
    Assert-ChosenOwnership $Step.granted $Id $Owner 'at the end'
    foreach ($field in 'feature','blueprint','id','rank','level') { if ([string]$Step.granted.$field -cne [string]$Step.companionAfter.$field) { throw "The one source at the end shows another $field." } }
    $taken = @($Step.petLevels); if ($taken.Count -ne $by -or @($taken | Where-Object { $_.committed -isnot [bool] -or -not $_.committed }).Count) { throw "The player took $($taken.Count) levels of the companion, not $by." }
    # Each was this animal's own next level: 1 to 2 before the owner's level, 2 to 3 after it.
    $level = 1
    foreach ($record in $taken) {
        foreach ($side in $record.before,$record.after) { if ([string]$side.id -cne $Id -or [string]$side.master -cne $Owner) { throw 'A level was taken for another companion.' } }
        if (-not (Test-KmcPlanInteger $record.before.characterLevel) -or -not (Test-KmcPlanInteger $record.after.characterLevel) -or $record.before.characterLevel -ne $level -or $record.after.characterLevel -ne $level + 1) { throw "The companion's own level went from $($record.before.characterLevel) to $($record.after.characterLevel), not from $level to $($level + 1)." }
        $level++
    }
}
# An animal that has just grown is drawn larger frame by frame, and its saddle with it. A look during that short time is held to the later look at the same
# animal, fully grown: the same size and the same saddle, everything drawn smaller by one common factor. Returned is the row as it stands at full growth.
function Get-ChosenGrownRow($Row, $Later, [string]$Step) {
    $a = $Row.companion; $b = $Later.companion; $from = [double]$a.viewScale.y; $to = [double]$b.viewScale.y
    if (-not ($from -gt 0) -or -not ($to -gt 0) -or $from -gt $to * 1.005) { throw "$Step shows its animal at scale $from, later at $to." }
    if ($from -ge $to * 0.995) { return $Row }
    if ([string]$a.id -cne [string]$b.id -or [string]$a.size -cne [string]$b.size -or [string]$a.size -ceq [string]$a.originalSize) { throw "$Step shows its animal smaller than later without a growth." }
    $f = $to / $from; $near = { param($Have, $Want, [string]$What) if (-not ([Math]::Abs([double]$Have * $f / [double]$Want - 1) -le 0.01)) { throw "$Step $What does not grow with its animal: $Have at scale $from, $Want at $to." } }
    if ([string]$a.saddle.key -cne [string]$b.saddle.key) { throw "$Step shows another saddle than later." }
    & $near $a.viewScale.x $b.viewScale.x 'width of the animal'; & $near $a.viewScale.z $b.viewScale.z 'length of the animal'; & $near $a.saddle.drawn.mountScale $b.saddle.drawn.mountScale 'drawn scale'
    foreach ($part in 'length','width','seatHeight','coat','blanket','mountScale') { foreach ($drawn in $a.saddle.drawn,$b.saddle.drawn) { if (-not (Test-KmcPlanNumber (Get-KmcPlanField $drawn $part))) { throw "$Step does not show the drawn saddle's $part." } } }
    & $near $a.saddle.size $b.saddle.size 'saddle size'; & $near $a.saddle.drawn.length $b.saddle.drawn.length 'drawn saddle'
    & $near $a.saddle.drawn.width $b.saddle.drawn.width "drawn saddle's width"; & $near $a.saddle.drawn.seatHeight $b.saddle.drawn.seatHeight "drawn seat's height"; & $near $a.saddle.drawn.blanket $b.saddle.drawn.blanket 'place of the blanket'
    $grown = ConvertFrom-Json (ConvertTo-Json -Depth 30 -Compress -InputObject $Row); foreach ($part in 'length','seatHeight','coat','blanket','mountScale') { $grown.companion.saddle.drawn.$part = [double]$grown.companion.saddle.drawn.$part * $f }
    $grown.companion.saddle.size = [double]$grown.companion.saddle.size * $f
    return $grown
}
# The click of Mount that the size forbids: the reader of the step itself holds it to one refusal and nothing spent.
function Assert-ChosenRefusal($Run, [string]$Step, [string]$Rider, [string]$Mount, [bool]$Fight) {
    $r = (Get-KmcPlanRow $Run $Step).result
    Assert-KmcPlanEqual $r.riderSize $Rider "$Step rider's size"; Assert-KmcPlanEqual $r.mountSize $Mount "$Step companion's size"; Assert-KmcPlanEqual $r.inCombat $Fight "$Step in a fight"
    if ([string]$r.reason -cnotlike '*at least one size category larger*') { throw "$Step was refused with: $($r.reason)" }
}
# One ordinary attack from the saddle cost its rider exactly one standard action: the order his step gave is the one command that began, struck and was
# paid, at its first swing and never again. The shared rule of the orders (CavalierPlan.ps1) holds only a command of several swings to that. What his
# mount does in the same step, and a strike of opportunity, are not his order and are left alone.
function Assert-ChosenPaidAttack($Run, [string]$Id, [string]$Actor, [string]$Target) {
    $step = Get-KmcPlanRow $Run $Id; $order = Get-KmcPlanField $step.result 'order'
    if ($step.result.acted -ne $true -or -not (Test-KmcPlanInteger $order)) { throw "$Id shows no order that struck." }
    $mine = @($Run.events | Where-Object { $_.step -ceq $Id -and $_.k -ceq 'command' -and $_.unit -ceq $Actor -and $_.type -cne 'UnitAttackOfOpportunity' })
    $start = @($mine | Where-Object { $_.phase -ceq 'start' -and $_.command -eq $order }); $acts = @($mine | Where-Object { $_.phase -ceq 'act' -and $_.command -eq $order } | Sort-Object n)
    $swings = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq $Id -and $_.by -ceq $Actor -and -not $_.opportunity } | Sort-Object n)
    if ($start.Count -ne 1) { throw "$Id began its order $($start.Count) times." }
    if ($acts.Count -lt 1 -or $swings.Count -ne $acts.Count) { throw "$Id has $($acts.Count) acts for $($swings.Count) swings." }
    # Nothing else of his struck or cost him an action.
    if (@($mine | Where-Object { $_.command -ne $order -and ($_.phase -ceq 'act' -or $_.type -ceq 'MountedPairAttackCommand' -or $_.type -ceq 'UnitAttack') }).Count) { throw "$Id shows another order of its rider." }
    foreach ($e in @($start) + $acts) {
        if ([string]$e.type -cne 'MountedPairAttackCommand' -or [string]$e.to -cne $Target) { throw "$Id is a $($e.type) on $($e.to)." }
        if ($e.free -isnot [bool] -or $e.free -or [string]$e.action -cne 'Standard') { throw "$Id was a free attack or another kind of action." }
    }
    $before = @(@($step.before | Where-Object { $_.unit -ceq $Actor })[0].actions); $after = @(@($step.after | Where-Object { $_.unit -ceq $Actor })[0].actions)
    if ($before.Count -lt 3 -or $after.Count -lt 3 -or @(@($before)[0..2] + @($after)[0..2] | Where-Object { -not (Test-KmcPlanNumber $_) }).Count) { throw "$Id does not show its rider's actions before and after." }
    if ([double]$before[0] -ne 0) { throw "$Id began with a standard action already spent." }
    $turn = $null -ne (Get-KmcPlanField $start[0] 'turn'); $first = $null; $kept = @([double]$before[0], [double]$before[1], [double]$before[2])
    # His other two actions: in turn-based combat the game charges a full attack its move action too; nothing else is ever added to them.
    $move = [double]$before[1] + $(if ($turn -and $swings[0].full -eq $true) { 3 } else { 0 }) + 0.01; $swift = [double]$before[2] + 0.01
    for ($i = 0; $i -lt $acts.Count; $i++) {
        $act = $acts[$i]; $swing = $swings[$i]; $paid = @(Get-KmcPlanField $act 'paid' | Where-Object { $null -ne $_ })
        if ($swing.order -ne $order -or [string]$swing.to -cne $Target -or $swing.charge -or $swing.number -ne $i -or $swing.n -lt $start[0].n -or $swing.n -gt $act.n -or ($i -gt 0 -and $swing.n -lt $acts[$i - 1].n)) { throw "$Id swing $i is not this order's own on $Target." }
        if ($paid.Count -ne 3 -or @($paid | Where-Object { -not (Test-KmcPlanNumber $_) }).Count) { throw "$Id does not show what it paid." }
        # What stood against him as this swing fell: nothing before the first one, and later no more than what the first one left.
        $stood = @(Get-KmcPlanField (Get-KmcPlanField $swing 'standing') $Actor | Where-Object { $null -ne $_ }); if ($stood.Count -lt 5 -or @($stood[2..4] | Where-Object { -not (Test-KmcPlanNumber $_) }).Count) { throw "$Id does not show its rider's actions at swing $i." }
        if ([double]$stood[2] -gt $(if ($i -eq 0) { 0.01 } elseif ($turn) { $first + 0.01 } else { [Math]::Max(0.0, $first - ([double]$swing.t - [double]$acts[0].t)) + 0.3 })) { throw "$Id had $($stood[2]) of a standard action spent as swing $i fell." }
        if ([double]$stood[3] -gt $(if ($i -eq 0) { [double]$before[1] + 0.01 } else { $move }) -or [double]$paid[1] -gt $move) { throw "$Id also paid a move action at swing $i." }
        if ([double]$stood[4] -gt $swift -or [double]$paid[2] -gt $swift) { throw "$Id also paid a swift action at swing $i." }
        # In turn-based combat nothing that was charged comes back within the turn, not even for a moment: each sight of his actions is held to the highest charge before it.
        if ($turn) { foreach ($sight in @(,@($stood[2..4])) + @(,@($paid))) { foreach ($k in 0..2) { if ([double]$sight[$k] -lt $kept[$k] - 0.01) { throw "$Id got an action back at swing $i." }; $kept[$k] = [Math]::Max($kept[$k], [double]$sight[$k]) } } }
        if ($i -eq 0) {
            if (-not (Test-KmcPlanFirstSwing $start[0] $act $paid[0]) -or ($turn -and [Math]::Abs([double]$paid[0] - 6) -gt 0.01) -or [double]$paid[0] -gt 6.01) { throw "$Id paid $($paid[0]) at its first swing, not one standard action." }
            $first = [double]$paid[0]
        }
        elseif ([double]$paid[0] -gt $(if ($turn) { $first + 0.01 } else { [Math]::Max(0.0, $first - ([double]$act.t - [double]$acts[0].t)) + 0.3 })) { throw "$Id paid again at swing $i." }
    }
    # Afterwards he has spent that one action, no second one, and nothing was given back.
    $due = $(if ($turn) { $first } else { [Math]::Max(0.0, $first - ([double]$step.done.t - [double]$acts[0].t)) })
    if ([Math]::Abs([double]$after[0] - $due) -gt $(if ($turn) { 0.01 } else { 0.3 })) { throw "$Id left its rider with $($after[0]) of his standard action spent, not $due." }
    if ($turn -and ([double]$after[1] -lt $kept[1] - 0.01 -or [double]$after[2] -lt $kept[2] - 0.01)) { throw "$Id got a move or a swift action back." }
    if ([double]$after[1] -gt $move -or [double]$after[2] -gt $swift) { throw "$Id left its rider with another action spent: $($after[1]) of a move, $($after[2]) of a swift one." }
}
