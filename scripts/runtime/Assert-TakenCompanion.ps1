param($Run, [string]$Owner, [int]$TakenAt, [string]$Species, [string]$Feature, [string]$PetUnit, [string]$Profile)
# A Druid or a Ranger takes a stock companion the way a player does (cavalier-plans/taken-*.json): by the class's own bond and list at an ordinary
# level, and it grows by the next one. Nothing here was given by the plan: no companion feature, no upgrade.
. (Join-Path $PSScriptRoot 'BarebackSeatChecks.ps1')
# The ten animals of the game's own list; Ekundayo's wolf is his alone.
$script:StockAnimals = 'Bear','Boar','Centipede','Dog','Elk','Leopard','Mammoth','Monitor','Smilodon','Wolf' | ForEach-Object { "AnimalCompanionFeature$_" }
function Get-TakenLevels($Run, [string]$Step, [int]$From, [int]$To) {
    $levels = @((Get-KmcPlanRow $Run $Step).result.levels)
    if ($levels.Count -ne $To - $From + 1) { throw "$Step committed $($levels.Count) levels, not $From to $To." }
    for ($n = 0; $n -lt $levels.Count; $n++) { if ($levels[$n].nextLevel -ne $From + $n -or [string]$levels[$n].class -cne "${Owner}Class") { throw "$Step level $($levels[$n].nextLevel) was taken as $($levels[$n].class)." } }
    return $levels
}
# The companion as the game made it: from the chosen feature alone, its rank the owner's class level less what the class lags behind.
function Assert-TakenRow($Row, [int]$Level, [bool]$Grown, [string]$Step) {
    $lag = $(if ($Owner -ceq 'Ranger') { 3 } else { 0 })
    if ($Row.ownerLevel -ne $Level -or [string]$Row.feature -cne $Feature -or [string]$Row.blueprint -cne $PetUnit -or $Row.rank -ne $Level - $lag) { throw "$Step shows rank $($Row.rank) of $($Row.feature) with $($Row.blueprint) at level $($Row.ownerLevel)." }
    if ($Row.upgraded -isnot [bool] -or $Row.upgraded -ne $Grown -or $Grown -ne ($Row.rank -ge $Row.upgradeAt)) { throw "$Step shows the growth $($Row.upgraded) at rank $($Row.rank); the game's own is at $($Row.upgradeAt)." }
}
$take = Get-KmcPlanRow $Run 'take'; $more = Get-KmcPlanRow $Run 'level'; $last = [int]$Run.plan.actors.rider.level
if (@($Run.plan.steps | Where-Object { $_.do -ceq 'inject' -and ($null -ne (Get-KmcPlanField $_ 'fact') -or $_.unit -cne 'rider') }).Count) { throw 'The plan itself gives something.' }
Case "the $Owner's own list offers every stock companion and the $Species is taken" {
    $levels = Get-TakenLevels $Run 'take' 1 $last; $choice = $levels[$TakenAt - 1]
    $offers = @($choice.PSObject.Properties | Where-Object { $_.Name -clike 'AnimalCompanionSelection*Offered' }); if ($offers.Count -ne 1) { throw "Level $TakenAt opened $($offers.Count) lists of companions." }
    $list = $offers[0].Name -creplace 'Offered$', ''; $names = @($offers[0].Value | ForEach-Object { [string]$_ })
    if ($list -cne "AnimalCompanionSelection$Owner") { throw "The companion came from $list." }
    $missing = @($script:StockAnimals | Where-Object { $names -cnotcontains $_ }); if ($missing.Count) { throw "$list does not offer $($missing -join ', ')." }
    if ($names -ccontains 'AnimalCompanionFeatureEkun') { throw "$list offers Ekundayo's own wolf." }
    if (@($choice.choices) -cnotcontains "$list=AnimalCompanionFeature$Species") { throw "Level $TakenAt chose $(@($choice.choices) -join ', ')." }
    foreach ($level in $levels) { if ($level.nextLevel -ne $TakenAt -and @($level.PSObject.Properties | Where-Object { $_.Name -clike 'AnimalCompanionSelection*Offered' }).Count) { throw "Level $($level.nextLevel) opened a list of companions as well." } }
    "    $list offers $($names.Count): $((@($names | ForEach-Object { $_ -creplace '^AnimalCompanionFeature', '' }) | Sort-Object) -join ', ')"
    $rows = @($take.result.companionLevels); if ($rows.Count -ne 1) { throw 'The first look at the companion is missing.' }
    Assert-TakenRow $rows[0] $last $false 'take'
    if ($take.result.companion.id -cne $rows[0].id -or $Run.units.riderMount.id -cne $rows[0].id) { throw 'The plan names another companion than the one that was taken.' }
}
Case 'the owner is refused before the level that makes it grow' {
    $row = Get-BarebackSeat $Run 'young'; $size = Test-BarebackRule $row 'young' $Species $PetUnit 'Medium'
    if ($size.legal -or $size.mount -ne $size.rider -or $row.mounted -ne $false) { throw "At level $last the $Species is $($row.companion.size)." }
    Assert-BarebackSizeRefusal $row 'young' $Species $true
}
Case 'the next ordinary level makes the same companion larger' {
    [void](Get-TakenLevels $Run 'level' ($last + 1) ($last + 1)); $rows = @($more.result.companionLevels); if ($rows.Count -ne 1) { throw 'The level does not show the companion.' }
    Assert-TakenRow $rows[0] ($last + 1) $true 'level'
    $before = Get-BarebackSeat $Run 'young'; $row = Get-BarebackSeat $Run 'larger'; $size = Test-BarebackRule $row 'larger' $Species $PetUnit 'Medium'
    if (-not $size.legal) { throw "One level later the $Species is $($row.companion.size)." }
    foreach ($id in $rows[0].id, $row.companion.id) { if ($id -cne $before.companion.id) { throw 'The level brought another companion.' } }
    Assert-KmcPlanEqual $row.companion.pairProfile $Profile 'the pair profile'
}
Case 'mounted, ridden and fought from' {
    $pair = (Get-KmcPlanRow $Run 'mount').result.pair; $id = (Get-BarebackSeat $Run 'young').companion.id
    if ($pair.rider -cne $Run.units.rider.id -or $pair.mount -cne $id) { throw 'The mount step attached another pair.' }
    foreach ($step in 'rest','rode','fought') {
        $row = Get-BarebackSeat $Run $step; [void](Test-BarebackRule $row $step $Species $PetUnit 'Medium'); Assert-BarebackSeated $row $step $Profile
        if ([string]$row.rig.race -cne 'HumanRace' -or $row.companion.id -cne $id) { throw "$step shows another pair." }
    }
    Assert-BarebackWatch $Run 'rode' 10 5
    $swings = @($Run.events | Where-Object { $_.k -ceq 'attack' -and $_.step -ceq 'hit' -and $_.by -ceq 'rider' -and $_.to -ceq 't-taken' })
    if ((Get-KmcPlanRow $Run 'hit').result.acted -ne $true -or $swings.Count -lt 1) { throw 'The owner made no attack from the saddle.' }
    [void](Get-BarebackShots $Run 'rest' 8)
}
Case 'on foot and released' {
    $row = Get-BarebackSeat $Run 'end'
    if ((Get-KmcPlanRow $Run 'off').result.dismounted -ne $true -or $row.mounted -ne $false -or $Run.finish.mounted -ne 0) { throw 'The owner did not end on foot.' }
    if ((Get-KmcPlanRow $Run 'release').result.released -cne $row.companion.id) { throw 'The disposable companion was not released at the end.' }
}
