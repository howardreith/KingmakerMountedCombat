# What the readers of the ally plans share (cavalier-plans/ally-*.assert.ps1): a Wizard takes Call of the Wild's feat Animal Ally and a companion from its own list, by
# the native level-up alone. The shared rank is the character's level less 3,
# or the whole level with Boon Companion (Call of the Wild's own rule, SetAnimalCompanionRankToCharacterLevel).
# Every option of the feat in order: Call of the Wild's five, then this mod's two.
$script:AllyOptions = '472091361cf118049a2b4339c4ea836a','f894e003d31461f48a02f5caec4e3359','e992949eba096644784592dc7f51a5c7','2ee2ba60850dd064e8b98bf5c2c946ba','67a9dc42b15d0954ca4689b13e8dedea',
    '5c8e2b9a417f4d63a1d07e3bf26c9184','7db7c50677e39f09feef56f3831fc723'
$script:AllySkillFocus = '6507d2da389ed55448e0e1e5b871c013'; $script:AllyBoon = '8fc01f06eab4dd946baa5bc658cac556'; $script:AllyShield = 'ef768022b0785eb43a18969903c537c4'; $script:AllyShieldBuff = '9c0fa9b438ada3f43864be8dd8b3e741'; $script:AllyHorseGrowth = '98e651899e6278d938de77af1d69bd32'

function Test-AllyFeature($Sheet, [string]$Guid) { return @($Sheet.features | Where-Object { @(([string]$_).Split(':')) -ccontains $Guid }).Count -eq 1 }
function Get-AllyLevel($Levels, [int]$Level) { $row = @($Levels | Where-Object { $_.nextLevel -eq $Level }); if ($row.Count -ne 1) { throw "Level $Level was committed $($row.Count) times." }; return $row[0] }
# What the feat asked at one level, just before the level was committed: each rule by its type, and the feat's whole answer.
function Get-AllyRules($Row, [string]$When) {
    $rules = @($Row.ally | Where-Object { $_.when -ceq $When }); if ($rules.Count -ne 1) { throw "Level $($Row.nextLevel) shows the feat's rules $($rules.Count) times ($When)." }
    Assert-KmcPlanEqual $rules[0].level $Row.nextLevel "the character level the feat was asked at"
    return $rules[0]
}
function Assert-AllyRule($Rules, [string]$Type, [bool]$Met, [string]$What) {
    $named = @($Rules.rules | Where-Object { $_[0] -ceq $Type }); if ($named.Count -ne 1) { throw "$What shows $($named.Count) rules of the type $Type." }
    Assert-KmcPlanEqual $named[0][1] $Met "$What $Type"
}
# Every rule of the feat but the named ones is met, whatever other rules the installed Call of the Wild adds.
function Assert-AllyRest($Rules, [string[]]$But, [string]$What) {
    if (@($Rules.rules).Count -lt 3) { throw "$What shows $(@($Rules.rules).Count) rules of the feat." }
    $open = @($Rules.rules | Where-Object { $But -cnotcontains [string]$_[0] -and $_[1] -ne $true }); if ($open.Count) { throw "$What fails another rule as well: $(@($open | ForEach-Object { $_[0] }) -join ', ')." }
}
function Assert-AllyOptions($Rules, [string]$What) {
    foreach ($key in 'options','items') { if ((@($Rules.$key) -join ',') -cne ($script:AllyOptions -join ',')) { throw "$What lists as its ${key}: $(@($Rules.$key) -join ', ')." } }
}
# The level predicate by itself: not at 3, although the level has a feat; at 4, although it has none.
function Assert-AllyLevelRule($Record, [string]$Name) {
    $third = Get-AllyRules (Get-AllyLevel $Record.levels 3) 'filled'; Assert-AllyRule $third 'PrerequisiteCharacterLevel' $false "$Name at 3"; Assert-AllyRest $third 'PrerequisiteCharacterLevel' "$Name at 3"; Assert-KmcPlanEqual $third.meets $false "$Name qualifies at 3"
    $fourth = Get-AllyRules (Get-AllyLevel $Record.levels 4) 'filled'; Assert-AllyRule $fourth 'PrerequisiteCharacterLevel' $true "$Name at 4"; Assert-AllyRest $fourth @() "$Name at 4"
    return $fourth
}
# The level that takes the feat: what the player's list held, what was taken, and the one animal that came.
function Assert-AllyTaken($Run, [string]$Step, [string]$Name, [string]$Kind, [string]$Option) {
    $result = (Get-KmcPlanRow $Run $Step).result; $level = Get-AllyLevel $result.levels 5; $want = $script:KmcAllyKinds[$Kind]; $pet = $Run.units.($Name + 'Mount').id
    $rules = Get-AllyRules $level 'feat'; Assert-AllyOptions $rules "$Name at 5"; Assert-KmcPlanEqual $rules.meets $true "$Name qualifies at 5"; Assert-KmcPlanEqual $rules.slot $true "the feat in $Name's own feat slot at 5"; Assert-AllyRest $rules @() "$Name at 5"
    foreach ($type in 'PrerequisiteCharacterLevel','PrerequisiteFeature','PrerequisitePet') { Assert-AllyRule $rules $type $true "$Name at 5" }
    if (@($level.BasicFeatSelectionOffered) -cnotcontains 'AnimalAllyFeatureSelection') { throw "The feat list of level 5 does not offer Animal Ally to $Name." }
    $offered = @($level.AnimalAllyFeatureSelectionOffered); foreach ($must in 'AnimalCompanionFeatureHorse','AnimalCompanionFeatureRidingDog','AnimalCompanionFeatureDog') { if (@($offered | Where-Object { $_ -ceq $must }).Count -ne 1) { throw "$Name could select: $($offered -join ', ')." } }
    if ((@(@($level.choices) | Where-Object { $_ -clike 'BasicFeatSelection=*' -or $_ -clike 'AnimalAlly*' }) -join ';') -cne "BasicFeatSelection=AnimalAllyFeatureSelection;AnimalAllyFeatureSelection=$Option") { throw "$Name chose $(@($level.choices) -join ', ')." }
    Assert-KmcPlanEqual $result.companion.id $pet "$Name companion"; Assert-KmcPlanEqual $result.companion.blueprint $want[1] "$Name animal"; Assert-KmcPlanEqual $result.companion.master $Run.units.$Name.id "$Name as the animal's master"
    Assert-AllyRow $Run $Step $Name $Kind 5 2 3 0
    "    offered to ${Name}: $($offered -join ', ')"
}
# One level of the owner: first what the level itself gave, then what the animal's own level-ups made of it. Always one animal, one source, one owner.
# After the first one, a level begins with the companion exactly as the owner's level before ($After) left it.
function Assert-AllyRow($Run, [string]$Step, [string]$Name, [string]$Kind, [int]$Level, [int]$Rank, [int]$PetLevel, [int]$Upgrades, [string]$After = '') {
    $result = (Get-KmcPlanRow $Run $Step).result; $want = $script:KmcAllyKinds[$Kind]; $owner = $Run.units.$Name.id; $pet = $Run.units.($Name + 'Mount').id
    $rows = @($result.companionLevels | Where-Object { $_.ownerLevel -eq $Level }); if ((@($rows | ForEach-Object { $_.when }) -join ',') -cne 'granted,advanced') { throw "$Step shows the companion of $Name at level $Level as $(@($rows | ForEach-Object { $_.when }) -join ',')." }
    foreach ($row in $rows) {
        $what = "$Name at $Level ($($row.when))"; $tie = $row.ownership
        Assert-KmcPlanEqual $row.feature $want[0] "$what granting feature"; Assert-KmcPlanEqual $row.blueprint $want[1] "$what animal"; Assert-KmcPlanEqual $row.id $pet "$what companion"; Assert-KmcPlanEqual $row.rank $Rank "$what shared rank"
        foreach ($key in 'petId','spawnedId') { Assert-KmcPlanEqual $tie.$key $pet "$what $key" }; foreach ($key in 'owner','masterId','master') { Assert-KmcPlanEqual $tie.$key $owner "$what $key" }
        Assert-KmcPlanEqual $tie.sources 1 "$what companion features"; Assert-KmcPlanEqual $tie.active $true "$what active feature"; if ((@($tie.ofOwner) -join ',') -cne $pet) { throw "$what has the animals $(@($tie.ofOwner) -join ', ')." }
    }
    $done = $rows[1]; $what = "$Name at $Level"
    Assert-KmcPlanEqual $done.level $PetLevel "$what companion level"; Assert-KmcPlanEqual $done.canLevelUp $false "$what companion still due"; Assert-KmcPlanEqual $done.upgradeRank $Upgrades "$what upgrades"; Assert-KmcPlanEqual $done.upgraded ($Upgrades -gt 0) "$what grown"
    if ($After) {
        $left = @((Get-KmcPlanRow $Run $After).result.companionLevels | Where-Object { $_.ownerLevel -eq $Level - 1 -and $_.when -ceq 'advanced' }); if ($left.Count -ne 1) { throw "$After does not show the companion of $Name after level $($Level - 1)." }
        Assert-KmcPlanEqual $rows[0].id $left[0].id "$what companion since $After"; Assert-KmcPlanEqual $rows[0].level $left[0].level "$what companion level since $After"; if ($rows[0].experience -lt $left[0].experience) { throw "$what lost experience since $After." }
    }
    elseif ($Level -ne 5) { throw "$what is not compared with the level before." }
    else {
        # The first time: from the level it had when it came, which its rank makes it leave by level-ups on record.
        Assert-KmcPlanEqual $result.companion.id $pet "$what companion that came"; Assert-KmcPlanEqual $rows[0].level $result.companion.level "$what companion level since it came"
        if ($result.companion.level -lt 1 -or $result.companion.level -ge $done.level) { throw "$what came at companion level $($result.companion.level), so no first level-up shows." }
    }
    Assert-KmcPlanEqual $rows[0].experience $done.experience "$what experience of its rank"; Assert-KmcPlanEqual $rows[0].canLevelUp ($rows[0].level -lt $done.level) "$what companion due for a level"
    # The animal's levels are the native level-ups on record, one by one, and its experience is that of its level.
    $ups = @($result.petLevels); $from = $rows[0].level; if ($ups.Count -ne $done.level - $from) { throw "$what went from companion level $from to $($done.level) by $($ups.Count) recorded level-ups." }
    foreach ($up in $ups) {
        foreach ($key in 'canLevelUp','committed','complete') { Assert-KmcPlanEqual $up.$key $true "$what level-up $key" }; Assert-KmcPlanEqual $up.nextLevel ($from + 1) "$what level-up for"; foreach ($end in 'before','after') { Assert-KmcPlanEqual $up.$end.experience $done.experience "$what level-up $end experience" }
        foreach ($end in 'before','after') { Assert-KmcPlanEqual $up.$end.id $pet "$what level-up of"; Assert-KmcPlanEqual $up.$end.master $owner "$what level-up master" }
        Assert-KmcPlanEqual $up.before.characterLevel $from "$what level-up from"; $from++; Assert-KmcPlanEqual $up.after.characterLevel $from "$what level-up to"
    }
    foreach ($row in $rows) { foreach ($key in 'experience','levelAt','nextAt') { if (-not (Test-KmcPlanInteger $row.$key)) { throw "$what shows no $key." } } }
    if ($done.experience -lt $done.levelAt -or $done.experience -ge $done.nextAt) { throw "$what has $($done.experience) experience at companion level $($done.level) ($($done.levelAt) to $($done.nextAt))." }
    if ($Kind -ceq 'Horse') {
        Assert-KmcPlanEqual $done.size 'Large' "$what size"; Assert-KmcPlanEqual $done.upgrade $script:AllyHorseGrowth "$what growth"
        foreach ($stat in 'Strength','Constitution') { if ((@($done.$stat.upgrade) -join ',') -cne $(if ($Upgrades) { '2' } else { '' })) { throw "$what gains $stat from its growth: $(@($done.$stat.upgrade) -join ',')." } }
    }
    "    ${what}: rank $($done.rank), companion level $($rows[0].level) then $($done.level), growth $($done.upgradeRank)"
}
function Get-AllyGap($From, $To) { return [Math]::Sqrt([Math]::Pow($To[0] - $From[0], 2) + [Math]::Pow($To[2] - $From[2], 2)) }
# Mounted, moved and on foot again, with the one animal the feat gave.
function Assert-AllyRide($Run, [string]$Name, [string]$Mount, [string[]]$Moves, [string]$Dismount, [double]$Way) {
    $pair = (Get-KmcPlanRow $Run $Mount).result.pair; if ($pair.rider -cne $Run.units.$Name.id -or $pair.mount -cne $Run.units.($Name + 'Mount').id) { throw "$Mount attached another pair." }
    foreach ($Move in $Moves) { Assert-AllyCarried $Run $Name $pair $Move $Way }
    Assert-KmcPlanEqual (Get-KmcPlanRow $Run $Dismount).result.dismounted $true "$Name dismounted"
}
function Assert-AllyCarried($Run, [string]$Name, $Pair, [string]$Move, [double]$Way) {
    # Both are carried: the rider's own place moves as the animal's does, and the two are never further apart than a seat (0.5 m in 474 states of earlier runs).
    $row = Get-KmcPlanRow $Run $Move; $at = @{}
    foreach ($when in 'before','after') { foreach ($unit in $Name, ($Name + 'Mount')) { $state = @($row.$when | Where-Object { $_.unit -ceq $unit }); if ($state.Count -ne 1) { throw "$Move shows $unit $($state.Count) times $when the ride." }; $at["$when $unit"] = $state[0].at } }
    foreach ($unit in $Name, ($Name + 'Mount')) { $rode = Get-AllyGap $at["before $unit"] $at["after $unit"]; if ($rode -lt $Way) { throw "$unit was carried $([Math]::Round($rode, 2)) m, not $Way." } }
    foreach ($when in 'before','after') { $gap = Get-AllyGap $at["$when $Name"] $at["$when ${Name}Mount"]; if ($gap -gt 1) { throw "$Name is $([Math]::Round($gap, 2)) m from the mount $when the ride." } }
    $far = 0.0; $moved = 0; $onPath = 0; $took = 0.0; foreach ($order in @($row.result.walks)) { foreach ($part in @($order)) {
        # Each part for itself, so that a jump borrows nothing from a walk before or after it: only ground covered on the path counts, at no more
        # than four times the listed speed in feet a round (223 rides of earlier runs stayed under 2.5 times, five more under 3.4).
        if ($part[3] -lt 5 -or $part[4] -lt $part[3] - 2 -or $part[1] -le 0 -or $part[0] / $part[1] -gt 4 * $part[2] * 0.3048 / 6) { continue }
        $far += $part[0]; $took += $part[1]; $moved += $part[3]; $onPath += $part[4] } }
    if ($far -lt $Way -or $moved -lt 10 -or $onPath -lt 9) { throw "$Name rode $([Math]::Round($far, 2)) m in $moved moving frames ($onPath on the path) and $([Math]::Round($took, 2)) s, which is no ordinary ride." }
    $ride = $row.result.ride; Assert-KmcPlanEqual $ride.pair $pair.id "$Move pair"; Assert-KmcPlanEqual $ride.rider $pair.rider "$Move rider"; Assert-KmcPlanEqual $ride.mount $pair.mount "$Move mount"; Assert-KmcPlanEqual $ride.held $true "$Name mounted in every frame of the ride"
    if ($ride.frames -lt 10 -or $ride.apart -gt 1 -or $ride.riderWay -lt $Way -or $ride.mountWay -lt $Way) { throw "$Name was watched $($ride.frames) frames, up to $($ride.apart) m from the mount, $($ride.riderWay) m carried and $($ride.mountWay) m walked." }
}
# The spell is the caster's own: it may go to himself and to his own animal, never to another ally. Its effect came once, from him by that spell, on the one it was cast on.
function Assert-AllyShared($Run, [string]$Prepare, [string]$Cast, [string]$Name, [string]$On, [string]$Other) {
    $ready = (Get-KmcPlanRow $Run $Prepare).result; Assert-KmcPlanEqual $ready.prepared $true 'the prepared spell'; if ($ready.slots -lt 1) { throw 'No slot holds the spell.' }
    $row = (Get-KmcPlanRow $Run $Cast).result; $may = @{}; foreach ($pair in @($row.allowed)) { $may[[string]$pair[0]] = $pair[1] }
    $asked = @($Name, $On, $Other | Select-Object -Unique); if ($may.Count -ne $asked.Count -or @($asked | Where-Object { -not $may.ContainsKey($_) }).Count) { throw "The spell was asked of $(@($may.Keys) -join ', ')." }
    Assert-KmcPlanEqual $may[$Name] $true 'the spell on its caster'; Assert-KmcPlanEqual $may[$On] $true "the spell on $On"; Assert-KmcPlanEqual $may[$Other] $false 'the spell on another ally'
    Assert-KmcPlanEqual $row.acted $true 'the cast'
    $came = @(Get-KmcPlanEvents $Run $Cast 'buff+' | Where-Object { (Get-KmcPlanGuid $_.buff) -ceq $script:AllyShieldBuff })
    if ($came.Count -ne 1) { throw "The spell's effect came $($came.Count) times: $(@($came | ForEach-Object { $_.unit }) -join ', ')." }
    if (-not (Test-KmcPlanInteger $came[0].instance) -or $came[0].instance -le 0) { throw 'The effect has no identity.' }
    Assert-KmcPlanEqual $came[0].unit $On 'who has the effect'; Assert-KmcPlanEqual $came[0].caster $Name 'whose effect it is'; Assert-KmcPlanEqual (Get-KmcPlanGuid $came[0].source) $script:AllyShield 'the spell it came from'
    # It stayed: nothing took it away within the step, and the same effect is on him at its end.
    $gone = @(Get-KmcPlanEvents $Run $Cast 'buff-' | Where-Object { (Get-KmcPlanGuid $_.buff) -ceq $script:AllyShieldBuff }); if ($gone.Count) { throw 'The effect was taken away at once.' }
    $end = @((Get-KmcPlanRow $Run $Cast).after | Where-Object { $_.unit -ceq $On }); $stays = @(if ($end.Count -eq 1) { $end[0].buffs | Where-Object { (Get-KmcPlanGuid $_.buff) -ceq $script:AllyShieldBuff -and (Test-KmcPlanInteger $_.instance) -and $_.instance -eq $came[0].instance } }); if ($stays.Count -ne 1) { throw "$On does not have the effect at the end of the cast." }
}
function Assert-AllyReleased($Run, [string]$Step, [string]$Name) { Assert-KmcPlanEqual (Get-KmcPlanRow $Run $Step).result.released $Run.units.($Name + 'Mount').id "$Name released companion" }
