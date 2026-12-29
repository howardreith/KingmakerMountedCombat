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
# The companion of another class before and after the first level of Cavalier: the same animal from the same source, one rank and one level higher (rank 1
# makes level 2, rank 2 level 3). The game alone gives both levels at once; beside Call of the Wild (cav07) the player takes them, one before and one after.
function Assert-ChosenContinued($Step, [string]$Mount, [string]$Feature, [string]$Id, [string]$Owner) {
    $by = $(if ([string]$Request.runId -clike 'cav07-*') { 2 } elseif ([string]$Request.runId -clike 'cav08-*') { 0 } else { throw "Unknown run $($Request.runId)." }); $rank = 0
    foreach ($row in $Step.companionBefore,$Step.companionAfter) {
        $rank++
        if ([string]$row.feature -cne $Feature -or [string]$row.blueprint -cne $script:KmcPlanMounts[$Mount][1] -or [string]$row.id -cne $Id) { throw 'The companion or its source is another one.' }
        if (-not (Test-KmcPlanInteger $row.rank) -or -not (Test-KmcPlanInteger $row.level) -or $row.rank -ne $rank -or $row.level -ne $rank + 1) { throw "The companion has rank $($row.rank) and level $($row.level), not $rank and $($rank + 1)." }
    }
    if ($null -eq $Step.granted) { throw 'The companion has not exactly this one source.' }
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
# The click of Mount that the size forbids: the reader of the step itself holds it to one refusal and nothing spent.
function Assert-ChosenRefusal($Run, [string]$Step, [string]$Rider, [string]$Mount, [bool]$Fight) {
    $r = (Get-KmcPlanRow $Run $Step).result
    Assert-KmcPlanEqual $r.riderSize $Rider "$Step rider's size"; Assert-KmcPlanEqual $r.mountSize $Mount "$Step companion's size"; Assert-KmcPlanEqual $r.inCombat $Fight "$Step in a fight"
    if ([string]$r.reason -cnotlike '*at least one size category larger*') { throw "$Step was refused with: $($r.reason)" }
}
