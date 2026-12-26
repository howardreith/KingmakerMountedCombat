param($Run)

# The game supplies the progression. The expected ranks and Hit Dice below
# are independent of the producer, including the flat step from rank 6 to 7.
function Assert-BondFields($Record, $Wanted, [string]$Where) {
    if ($Record -isnot [pscustomobject]) { throw "$Where is not a record." }
    foreach ($key in $Wanted.Keys) {
        $actual = $Record.PSObject.Properties[$key]
        $expected = $Wanted[$key]
        if ($null -eq $actual -or ((Test-KmcPlanInteger $expected) -and
            (!(Test-KmcPlanInteger $actual.Value) -or $actual.Value -ne $expected))) { throw "$Where $key differs." }
        Assert-KmcPlanEqual $actual.Value $expected "$Where $key"
    }
}
function Assert-BondList($Values, [object[]]$Expected, [string]$Where) {
    if ($Values -isnot [array] -or $Values.Count -ne $Expected.Count) { throw "$Where count differs." }
    for ($i = 0; $i -lt $Values.Count; $i++) { Assert-KmcPlanEqual $Values[$i] $Expected[$i] "$Where $i" }
}
function Assert-BondChoice($Level, [string]$Selection, [string]$Choice) {
    if ($Level.choices -isnot [array] -or @($Level.choices | Where-Object { $_ -isnot [string] }).Count -or
        $Level.("${Selection}DuplicateAccepted") -isnot [bool] -or $Level.("${Selection}DuplicateAccepted")) {
        throw "$Selection is missing or could be chosen twice."
    }
    $refusals = $Level.("${Selection}IllegalAttempts")
    if ($refusals -isnot [array]) { throw "$Selection lacks the native refusal list." }
    foreach ($attempt in $refusals) { Assert-BondFields $attempt @{ accepted=$false } "$Selection illegal choice" }
    $matches = @($Level.choices | Where-Object { $_ -is [string] -and $_.StartsWith($Selection + '=', [StringComparison]::Ordinal) })
    Assert-BondList $matches @("$Selection=$Choice") "$Selection choice"
}
# The existing animal is the only one he may take, and the native controller refused a new Horse. The
# Riding Dog is listed only where the small mounts are registered, and must then be refused as well.
function Assert-BondOffer($Level) {
    # Read the property itself: a helper's return would unroll its single entry.
    $entry = $Level.PSObject.Properties['DivineMountSelectionOffered']
    $offered = $null; if ($null -ne $entry) { $offered = $entry.Value }
    if ($offered -isnot [array] -or $offered.Count -ne 1 -or $offered[0] -isnot [string] -or $offered[0] -cne 'AnimalCompanionEmptyCompanion') {
        throw "The native mount offer is not the existing companion alone: $($offered -join ',')."
    }
    $refused = @($Level.DivineMountSelectionIllegalAttempts | ForEach-Object { Get-KmcPlanField $_ 'name' })
    if (@($refused | Where-Object { $_ -ceq 'DivineMountHorseFeature' }).Count -ne 1 -or
        @($refused | Where-Object { $_ -ceq 'DivineMountRidingDogFeature' }).Count -gt 1 -or
        @($refused | Where-Object { $_ -isnot [string] -or $_ -cnotin 'DivineMountHorseFeature','DivineMountRidingDogFeature' }).Count) {
        throw "No single new Horse refusal by the native controller: $($refused -join ',')."
    }
}
# No other level may open or answer either bond selection, not even with a refusal.
function Assert-BondClosed($Level, [string]$Where) {
    $answers = @(Get-KmcPlanField $Level 'choices') | Where-Object { [string]$_ -cmatch 'Divine(Bond|Mount)Selection' }
    if (@($answers).Count -or @($Level.PSObject.Properties | Where-Object { $_.Name -cmatch '^Divine(Bond|Mount)Selection' }).Count) { throw "$Where shows an unexpected bond selection." }
}
# The one ability order of a step, start to end by the declared unit on the declared target. Returns its command number.
function Assert-BondOrder([string]$Step, [string]$Target, [string]$Ability) {
    $events = @(Get-KmcPlanEvents $Run $Step 'command' @{ type = 'UnitUseAbility' })
    if (($events.phase -join ',') -cne 'start,act,end' -or ($events.result -join ',') -cne 'None,Success,Success') { throw "The $Step activation is not one successful order." }
    $before = -1
    foreach ($e in $events) {
        if (!(Test-KmcPlanInteger $e.command) -or $e.command -ne $events[0].command -or !(Test-KmcPlanInteger $e.n) -or $e.n -le $before -or
            $e.unit -isnot [string] -or $e.unit -cne 'rider' -or $e.to -isnot [string] -or $e.to -cne $Target) { throw "The $Step activation is not the rider's one order on $Target." }
        if ($e.ability -isnot [string] -or (Get-KmcPlanGuid $e.ability) -cne $Ability) { throw "The $Step ability is $($e.ability)." }
        $before = $e.n
    }
    return $events[0].command
}
function Assert-BondState($State, [int]$Paladin, [bool]$Active, $Row) {
    $rider = $Run.units.rider.id
    $horse = $Run.units.riderMount.id
    $where = "Paladin $Paladin"
    $rank = @(1,1,1,1,1,6,7,8)[$Paladin]
    $hd = @(2,2,2,2,2,6,6,7)[$Paladin]
    Assert-BondFields $State @{
        rider=$rider; horse=$horse; master=$rider; linked=$horse; same=$true; type='4016c7db400ab721ff125aef9e65e202'
        level=1+$Paladin; cavalier=1; paladin=$Paladin; sword=$true; divine=($Paladin -ge 5); weapon=$false
        rank=$rank; hd=$hd; classHd=$hd; pending=$false; riderActive=$Active; horseActive=$Active; mounted=$false; destroyed=$false
    } $where
    if (!(Test-KmcPlanInteger $State.frame) -or $State.frame -lt $Row.f -or $State.frame -gt $Row.done.f -or
        !(Test-KmcPlanInteger $State.experience) -or $State.experience -lt 0 -or
        !(Test-KmcPlanInteger $State.petExperience) -or $State.petExperience -lt 0) { throw "$where invalid frame or XP." }
    Assert-BondList $State.owned @($horse) "$where owned pets"
    # The fixture's other Horse stands beside his. The list itself must stay as it was before the Paladin levels.
    foreach ($known in $horse, $Run.units.ownerMount.id) { if (@($State.horses) -cnotcontains $known) { throw "$where does not hold his Horse and the owner's in the world." } }
    Assert-BondList $State.horses @((Get-KmcPlanRow $Run 'divine').result.baseline.horses) "$where Horses in the world"
    if ($State.sources -isnot [array] -or $State.sources.Count -ne 1) { throw "$where must have a single pet source." }
    Assert-BondFields $State.sources[0] @{ fact='b9cfcda10883b8e6a33f85f7ba829127'; pet=$horse; rank='1670990255e4fe948a863bafd5dbda5d' } "$where source"
    $base = (Get-KmcPlanRow $Run 'divine').result.baseline
    $party = @($base.party | Where-Object { $Active -or $_ -cne $rider })
    $remote = @($base.remote)
    if (!$Active) { $remote += $rider }
    Assert-BondList $State.party $party "$where field"
    Assert-BondList $State.remote $remote "$where remote"
}
Case "Q02.after Paladin levels advance the Cavalier's original Horse once at the joint rank" {
    $hire = $Run.actors.rider
    $row = Get-KmcPlanRow $Run 'divine'
    $result = $row.result
    $prior = $result.baseline
    if ($hire.levels -isnot [array] -or $hire.levels.Count -ne 1 -or $result.levels -isnot [array] -or $result.levels.Count -ne 7 -or
        $result.advancement -isnot [array] -or $result.advancement.Count -ne 7) { throw 'Expected one Cavalier and seven Paladin levels.' }
    Assert-BondFields $hire.levels[0] @{ nextLevel=1; class='CavalierClass' } 'Hire'
    Assert-BondChoice $hire.levels[0] 'CavalierOrderSelection' 'CavalierOrderSwordProgression'
    Assert-BondChoice $hire.levels[0] 'CavalierMountSelection' 'CavalierMountHorse'
    Assert-BondFields $result.sheet @{ level=8; cavalier=1 } 'Final classes'
    Assert-BondList $result.sheet.orders @('Sword') 'Final order'
    Assert-BondList $result.sheet.archetypes @() 'Final archetypes'
    Assert-KmcPlanEqual (Get-KmcPlanGuid $Run.units.riderMount.blueprint) '4016c7db400ab721ff125aef9e65e202' 'Original Horse'
    Assert-BondState $prior 0 $true $row
    $ids = @($prior.party) + @($prior.remote)
    if (@($ids | Where-Object { $_ -isnot [string] -or $_ -cnotmatch '^[a-f0-9-]{36}$' }).Count -or
        @($ids | Select-Object -Unique).Count -ne $ids.Count -or $ids -ccontains $Run.units.riderMount.id -or
        @('rider','owner','main' | Where-Object { $prior.party -cnotcontains $Run.units.$_.id }).Count) { throw 'Invalid initial party.' }
    for ($p = 1; $p -le 7; $p++) {
        $level = $result.levels[$p-1]
        $advance = $result.advancement[$p-1]
        $state = $advance.settled
        Assert-BondFields $level @{ nextLevel=1+$p; mode='LevelUp'; class='PaladinClass' } "Native builder $p"
        if ($p -eq 5) {
            Assert-BondChoice $level 'DivineBondSelection' 'DivineMountSelection'
            Assert-BondChoice $level 'DivineMountSelection' 'AnimalCompanionEmptyCompanion'
            Assert-BondOffer $level
        }
        else { Assert-BondClosed $level "Paladin $p" }
        Assert-BondState $state $p $true $row
        Assert-BondFields $advance @{ from=$prior.experience; rate=100; threshold=$state.experience } "Level $p XP"
        if ($state.experience -le $prior.experience -or $state.frame -le $prior.frame) { throw "Level $p did not advance." }
        # Native automatic settlement can precede a manual commit. Any such commit
        # must be the next level of this one animal and end at the observed HD.
        if ($advance.petLevels -isnot [array] -or $advance.petLevels.Count -gt $state.hd - $prior.hd) { throw "Level $p extra pet commit." }
        $hd = $state.hd - $advance.petLevels.Count
        Assert-BondFields $advance @{ readyHd=$hd } "Level $p manual handoff"
        foreach ($commit in $advance.petLevels) {
            Assert-BondFields $commit @{ canLevelUp=$true; complete=$true; committed=$true; nextLevel=1+$hd } 'Pet commit'
            Assert-BondFields $commit.before @{ id=$state.horse; master=$state.rider; characterLevel=$hd; classLevel=$hd } 'Pet commit identity or HD'
            $hd++
            Assert-BondFields $commit.after @{ id=$state.horse; master=$state.rider; characterLevel=$hd; classLevel=$hd } 'Pet commit identity or HD'
        }
        $prior = $state
    }
    Assert-BondList $result.secondCommits @() 'Second settlement'
    Assert-BondState $result.second 7 $true $row
    Assert-BondFields $result.second @{ experience=$prior.experience; petExperience=$prior.petExperience } 'Second settlement'
    if ($result.second.frame -lt $prior.frame + 30) { throw 'No delayed second settlement.' }
}
Case 'Q11.bench the same rider and Horse leave the party, return and mount' {
    $row = Get-KmcPlanRow $Run 'roster'
    $previous = (Get-KmcPlanRow $Run 'divine').result.second
    foreach ($phase in 'before','away','returned') {
        $current = $row.result.$phase
        Assert-BondState $current 7 ($phase -cne 'away') $row
        Assert-BondFields $current @{ experience=$previous.experience; petExperience=$previous.petExperience } "Bench $phase"
        if ($current.frame -lt $previous.frame -or ($phase -cne 'before' -and $current.frame -lt $previous.frame + 5)) { throw "Bench $phase is out of sequence." }
        $previous = $current
    }
    Assert-KmcPlanMountRecord (Get-KmcPlanRow $Run 'ride').result.pair $Run.units.rider.id $Run.units.riderMount.id
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run 'down').result.dismounted $true 'Dismount after return'
    $ride = Assert-BondOrder 'ride' 'riderMount' 'f053faad986631688defa003cd7bda0e'
    $down = Assert-BondOrder 'down' 'rider' '3af2b81f4d72bbb30501fa730fcdf36e'
    if ($down -le $ride) { throw "The down command $down does not follow the ride command $ride." }
}
